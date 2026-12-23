using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Data;
using PeakPrints.Models;
using PeakPrints.Services;

namespace PeakPrints.Controllers;

// The cart is stored in the database, so it is still there after logging out.
[Authorize]
public class CartController(ApplicationDbContext db, IOrderPricingService pricing) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<Cart> GetCartAsync()
    {
        var cart = await db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == UserId);
        if (cart is null) { cart = new Cart { UserId = UserId }; db.Carts.Add(cart); await db.SaveChangesAsync(); }
        return cart;
    }

    public async Task<IActionResult> Index()
    {
        var cart = await GetCartAsync();
        var subtotal = cart.Items.Sum(i => pricing.LineTotal(i.Product.Price, i.Quantity));
        ViewBag.Subtotal = subtotal; ViewBag.DeliveryFee = pricing.DeliveryFee(subtotal);
        ViewBag.Total = pricing.Total(subtotal);
        return View(cart);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        var product = await db.Products.FindAsync(productId);
        if (product is null || !product.IsAvailable) return NotFound();
        var cart = await GetCartAsync();
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var wanted = (item?.Quantity ?? 0) + quantity;
        if (!pricing.HasEnoughStock(product.Stock, wanted))
        { TempData["Error"] = $"Only {product.Stock} in stock."; return RedirectToAction("Details", "Products", new { id = productId }); }
        if (item is null) db.CartItems.Add(new CartItem { CartId = cart.Id, ProductId = productId, Quantity = quantity });
        else item.Quantity = wanted;
        cart.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = $"{product.Name} added to your cart.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int itemId, int quantity)
    {
        var item = await db.CartItems.Include(i => i.Product).Include(i => i.Cart)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Cart.UserId == UserId);
        if (item is null) return NotFound();
        if (!pricing.HasEnoughStock(item.Product.Stock, quantity))
            TempData["Error"] = $"Quantity must be between 1 and {item.Product.Stock}.";
        else { item.Quantity = quantity; await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int itemId)
    {
        var item = await db.CartItems.Include(i => i.Cart)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.Cart.UserId == UserId);
        if (item != null) { db.CartItems.Remove(item); await db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Index));
    }
}
