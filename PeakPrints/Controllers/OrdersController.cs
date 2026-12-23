using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Data;
using PeakPrints.Models;

namespace PeakPrints.Controllers;

[Authorize]
public class OrdersController(ApplicationDbContext db) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await db.Orders
        .Include(o => o.Items).Include(o => o.Payment)
        .Where(o => o.UserId == UserId).OrderByDescending(o => o.CreatedAt).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var order = await Load(id);
        return order is null ? NotFound() : View(order);
    }
    public async Task<IActionResult> Confirmation(int id)
    {
        var order = await Load(id);
        return order is null ? NotFound() : View(order);
    }
    private Task<Order?> Load(int id) => db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
        .Include(o => o.Address).Include(o => o.Payment)
        .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment).FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        if (order is null) return NotFound();
        if (order.Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
            TempData["Error"] = "This order can no longer be cancelled online. Please contact us.";
        else
        {
            OrderStatusHelper.Cancel(order);
            await db.SaveChangesAsync();
            TempData["Success"] = "Order cancelled and stock restored.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}

public static class OrderStatusHelper
{
    // Allowed path: Pending -> Confirmed -> Processing -> Shipped -> Delivered.
    // Cancelling is allowed before shipping. Steps cannot be skipped.
    public static bool CanTransition(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        (OrderStatus.Pending, OrderStatus.Confirmed) => true,
        (OrderStatus.Confirmed, OrderStatus.Processing) => true,
        (OrderStatus.Processing, OrderStatus.Shipped) => true,
        (OrderStatus.Shipped, OrderStatus.Delivered) => true,
        (OrderStatus.Pending, OrderStatus.Cancelled) => true,
        (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
        (OrderStatus.Processing, OrderStatus.Cancelled) => true,
        _ => false
    };

    public static void Cancel(Order order)
    {
        order.Status = OrderStatus.Cancelled;
        if (order.Payment != null) order.Payment.Status = PaymentStatus.Cancelled;
        if (order.StockRestored) return; // never restore the same stock twice
        foreach (var item in order.Items) item.Product.Stock += item.Quantity;
        order.StockRestored = true;
    }
}
