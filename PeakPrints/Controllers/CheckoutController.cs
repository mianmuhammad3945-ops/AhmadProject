using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Data;
using PeakPrints.Models;
using PeakPrints.Services;
using PeakPrints.ViewModels;

namespace PeakPrints.Controllers;

[Authorize]
public class CheckoutController(ApplicationDbContext db, IOrderPricingService pricing) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<CheckoutViewModel?> BuildAsync()
    {
        var cart = await db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == UserId);
        if (cart is null || cart.Items.Count == 0) return null;
        var subtotal = cart.Items.Sum(i => i.Product.Price * i.Quantity);
        var addresses = await db.Addresses.Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ToListAsync();
        return new CheckoutViewModel
        {
            Items = cart.Items.ToList(), Addresses = addresses,
            AddressId = addresses.FirstOrDefault()?.Id,
            Subtotal = subtotal, DeliveryFee = pricing.DeliveryFee(subtotal), Total = pricing.Total(subtotal)
        };
    }

    public async Task<IActionResult> Index()
    {
        var model = await BuildAsync();
        return model is null ? RedirectToAction("Index", "Cart") : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PlaceOrder(CheckoutViewModel input)
    {
        var buyer = await db.Users.FindAsync(UserId);
        if (buyer?.IsBlocked == true)
        { TempData["Error"] = "Your account is blocked. Please contact PeakPrints support."; return RedirectToAction("Index", "Cart"); }

        var cart = await db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == UserId);
        if (cart is null || cart.Items.Count == 0) return RedirectToAction("Index", "Cart");

        // Re-check stock at checkout: another customer may have bought it.
        foreach (var item in cart.Items)
            if (!item.Product.IsAvailable || !pricing.HasEnoughStock(item.Product.Stock, item.Quantity))
            {
                TempData["Error"] = $"{item.Product.Name} no longer has enough stock.";
                return RedirectToAction("Index", "Cart");
            }

        Address? address;
        if (!string.IsNullOrWhiteSpace(input.NewLine1))
        {
            if (string.IsNullOrWhiteSpace(input.NewFullName) || string.IsNullOrWhiteSpace(input.NewPhone) ||
                string.IsNullOrWhiteSpace(input.NewCity) || string.IsNullOrWhiteSpace(input.NewProvince))
            { TempData["Error"] = "Please complete the new address."; return RedirectToAction(nameof(Index)); }
            address = new Address
            {
                UserId = UserId, FullName = input.NewFullName!, PhoneNumber = input.NewPhone!,
                Line1 = input.NewLine1!, City = input.NewCity!, Province = input.NewProvince!,
                PostalCode = input.NewPostalCode
            };
            db.Addresses.Add(address);
            await db.SaveChangesAsync();
        }
        else
        {
            address = await db.Addresses.FirstOrDefaultAsync(a => a.Id == input.AddressId && a.UserId == UserId);
            if (address is null) { TempData["Error"] = "Please choose or add a delivery address."; return RedirectToAction(nameof(Index)); }
        }

        var subtotal = cart.Items.Sum(i => i.Product.Price * i.Quantity);
        string number;
        do number = pricing.GenerateOrderNumber(DateTime.UtcNow, Guid.NewGuid().ToString("N"));
        while (await db.Orders.AnyAsync(o => o.OrderNumber == number));

        var order = new Order
        {
            OrderNumber = number, UserId = UserId, AddressId = address.Id,
            Subtotal = subtotal, DeliveryFee = pricing.DeliveryFee(subtotal), Total = pricing.Total(subtotal),
            Items = cart.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId, ProductName = i.Product.Name,
                UnitPrice = i.Product.Price, Quantity = i.Quantity
            }).ToList()
        };
        order.Payment = new Payment { Method = "Cash on Delivery", Amount = order.Total, Status = PaymentStatus.Pending };

        foreach (var item in cart.Items) item.Product.Stock -= item.Quantity; // inventory
        db.Orders.Add(order);
        db.CartItems.RemoveRange(cart.Items);
        await db.SaveChangesAsync(); // one SaveChanges = one database transaction
        return RedirectToAction("Confirmation", "Orders", new { id = order.Id });
    }
}
