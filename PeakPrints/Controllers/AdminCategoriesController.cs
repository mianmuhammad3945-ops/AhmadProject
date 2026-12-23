using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Data;
using PeakPrints.Models;

namespace PeakPrints.Controllers;

[Authorize(Roles = "Admin")]
public class AdminCategoriesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Categories.Include(c => c.Products)
        .OrderBy(c => c.Name).ToListAsync());
    public IActionResult Create() => View("Form", new Category());
    public async Task<IActionResult> Edit(int id)
    {
        var c = await db.Categories.FindAsync(id);
        return c is null ? NotFound() : View("Form", c);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(Category input)
    {
        ModelState.Remove(nameof(Category.Products));
        if (!ModelState.IsValid) return View("Form", input);
        if (await db.Categories.AnyAsync(c => c.Name == input.Name && c.Id != input.Id))
        { ModelState.AddModelError(nameof(Category.Name), "That category already exists."); return View("Form", input); }
        if (input.Id == 0) db.Categories.Add(input);
        else
        {
            var c = await db.Categories.FindAsync(input.Id);
            if (c is null) return NotFound();
            c.Name = input.Name; c.Description = input.Description;
        }
        await db.SaveChangesAsync(); TempData["Success"] = "Category saved.";
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await db.Categories.Include(x => x.Products).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();
        if (c.Products.Count > 0) TempData["Error"] = "Move or delete its products first.";
        else { db.Categories.Remove(c); await db.SaveChangesAsync(); TempData["Success"] = "Category deleted."; }
        return RedirectToAction(nameof(Index));
    }
}
