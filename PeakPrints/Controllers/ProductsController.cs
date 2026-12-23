using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Data;
using PeakPrints.Models;
using PeakPrints.ViewModels;

namespace PeakPrints.Controllers;

public class ProductsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? search, int? categoryId, string sort = "newest", bool inStockOnly = false, int page = 1)
    {
        var query = db.Products.Include(p => p.Category).Where(p => p.IsAvailable);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Name.Contains(search) || p.Description.Contains(search) || p.Size.Contains(search));
        if (categoryId.HasValue) query = query.Where(p => p.CategoryId == categoryId);
        if (inStockOnly) query = query.Where(p => p.Stock > 0);
        query = sort switch
        {
            "price-low" => query.OrderBy(p => p.Price),
            "price-high" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.Id)
        };
        const int pageSize = 8;
        var total = await query.CountAsync();
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
        return View(new ProductListViewModel
        {
            Products = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            Page = page, TotalCount = total,
            TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)),
            Categories = await db.Categories.OrderBy(c => c.Name).ToListAsync(),
            Search = search, CategoryId = categoryId, Sort = sort, InStockOnly = inStockOnly
        });
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await db.Products.Include(p => p.Category).FirstOrDefaultAsync(p => p.Id == id && p.IsAvailable);
        if (product is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        // Rule: a customer can review after placing any non-cancelled order
        // containing the product (easy to demonstrate in a viva).
        var canReview = userId != null && await db.OrderItems.AnyAsync(i =>
            i.ProductId == id && i.Order.UserId == userId && i.Order.Status != OrderStatus.Cancelled);
        return View(new ProductDetailsViewModel
        {
            Product = product, CanReview = canReview,
            Reviews = await db.Reviews.Include(r => r.User).ThenInclude(u => u.Profile)
                .Where(r => r.ProductId == id && !r.IsHidden).OrderByDescending(r => r.CreatedAt).ToListAsync()
        });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int productId, int rating, string comment)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var purchased = await db.OrderItems.AnyAsync(i => i.ProductId == productId &&
            i.Order.UserId == userId && i.Order.Status != OrderStatus.Cancelled);
        if (!purchased) { TempData["Error"] = "You can review only products you have ordered."; return RedirectToAction(nameof(Details), new { id = productId }); }
        if (rating is < 1 or > 5 || string.IsNullOrWhiteSpace(comment))
        { TempData["Error"] = "Please give a rating from 1 to 5 and write a comment."; return RedirectToAction(nameof(Details), new { id = productId }); }
        var existing = await db.Reviews.FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId);
        if (existing is null)
            db.Reviews.Add(new Review { ProductId = productId, UserId = userId, Rating = rating, Comment = comment.Trim() });
        else { existing.Rating = rating; existing.Comment = comment.Trim(); existing.CreatedAt = DateTime.UtcNow; }
        await db.SaveChangesAsync();
        TempData["Success"] = "Thank you. Your review was saved.";
        return RedirectToAction(nameof(Details), new { id = productId });
    }
}
