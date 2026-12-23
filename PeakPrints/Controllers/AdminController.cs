using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Data;
using PeakPrints.Models;
using PeakPrints.ViewModels;

namespace PeakPrints.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    public async Task<IActionResult> Index() => View(new DashboardViewModel
    {
        Customers = (await users.GetUsersInRoleAsync("Customer")).Count,
        Products = await db.Products.CountAsync(),
        Orders = await db.Orders.CountAsync(),
        PendingOrders = await db.Orders.CountAsync(o => o.Status == OrderStatus.Pending),
        TotalSales = await db.Orders.Where(o => o.Status != OrderStatus.Cancelled).SumAsync(o => (decimal?)o.Total) ?? 0,
        LowStock = await db.Products.CountAsync(p => p.IsAvailable && p.Stock <= 5),
        RecentOrders = await db.Orders.Include(o => o.User).ThenInclude(u => u.Profile)
            .OrderByDescending(o => o.CreatedAt).Take(8).ToListAsync()
    });

    public async Task<IActionResult> Orders(OrderStatus? status)
    {
        var q = db.Orders.Include(o => o.User).ThenInclude(u => u.Profile).Include(o => o.Payment).AsQueryable();
        if (status.HasValue) q = q.Where(o => o.Status == status);
        ViewBag.Status = status;
        return View(await q.OrderByDescending(o => o.CreatedAt).ToListAsync());
    }

    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Address).Include(o => o.Payment)
            .Include(o => o.User).ThenInclude(u => u.Profile).FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatus status)
    {
        var order = await db.Orders.Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Payment).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();
        if (!OrderStatusHelper.CanTransition(order.Status, status))
            TempData["Error"] = $"Order cannot move from {order.Status} to {status}. Steps cannot be skipped.";
        else if (status == OrderStatus.Cancelled) OrderStatusHelper.Cancel(order);
        else
        {
            order.Status = status;
            if (status == OrderStatus.Delivered && order.Payment != null)
            { order.Payment.Status = PaymentStatus.Paid; order.Payment.PaidAt = DateTime.UtcNow; }
            TempData["Success"] = $"Order moved to {status}.";
        }
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    public async Task<IActionResult> Customers()
    {
        var customers = await users.GetUsersInRoleAsync("Customer");
        var rows = new List<CustomerRowViewModel>();
        foreach (var c in customers)
        {
            c.Profile = await db.CustomerProfiles.FirstOrDefaultAsync(p => p.UserId == c.Id);
            var orders = db.Orders.Where(o => o.UserId == c.Id && o.Status != OrderStatus.Cancelled);
            rows.Add(new CustomerRowViewModel { User = c, OrderCount = await orders.CountAsync(),
                TotalSpent = await orders.SumAsync(o => (decimal?)o.Total) ?? 0 });
        }
        return View(rows);
    }

    public async Task<IActionResult> CustomerDetails(string id)
    {
        var user = await db.Users.Include(u => u.Profile).Include(u => u.Addresses)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        ViewBag.Orders = await db.Orders.Where(o => o.UserId == id).OrderByDescending(o => o.CreatedAt).ToListAsync();
        return View(user);
    }

    public async Task<IActionResult> Reviews() => View(await db.Reviews
        .Include(r => r.Product).Include(r => r.User).ThenInclude(u => u.Profile)
        .OrderByDescending(r => r.CreatedAt).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleReviewHidden(int id)
    {
        var review = await db.Reviews.FindAsync(id);
        if (review != null)
        {
            review.IsHidden = !review.IsHidden;
            await db.SaveChangesAsync();
            TempData["Success"] = review.IsHidden ? "Review hidden from the shop." : "Review is visible again.";
        }
        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCustomerBlocked(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        user.IsBlocked = !user.IsBlocked;
        await users.UpdateAsync(user);
        TempData["Success"] = user.IsBlocked ? "Customer blocked. They cannot place orders." : "Customer unblocked.";
        return RedirectToAction(nameof(Customers));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReview(int id)
    {
        var review = await db.Reviews.FindAsync(id);
        if (review != null) { db.Reviews.Remove(review); await db.SaveChangesAsync(); TempData["Success"] = "Review removed."; }
        return RedirectToAction(nameof(Reviews));
    }

    public async Task<IActionResult> Reports()
    {
        var orders = await db.Orders.Include(o => o.Items).ToListAsync();
        var valid = orders.Where(o => o.Status != OrderStatus.Cancelled).ToList();
        return View(new ReportsViewModel
        {
            TotalSales = valid.Sum(o => o.Total), TotalOrders = orders.Count,
            AverageOrder = valid.Count == 0 ? 0 : valid.Average(o => o.Total),
            ProductSales = valid.SelectMany(o => o.Items).GroupBy(i => i.ProductName)
                .Select(g => new ProductSalesRow(g.Key, g.Sum(i => i.Quantity), g.Sum(i => i.UnitPrice * i.Quantity)))
                .OrderByDescending(x => x.Revenue).ToList(),
            Statuses = Enum.GetValues<OrderStatus>().Select(s => new StatusRow(s.ToString(),
                orders.Count(o => o.Status == s), orders.Where(o => o.Status == s).Sum(o => o.Total))).ToList(),
            RecentOrders = orders.OrderByDescending(o => o.CreatedAt).Take(10).ToList()
        });
    }
}
