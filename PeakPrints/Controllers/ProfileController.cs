using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Data;
using PeakPrints.Models;
using PeakPrints.ViewModels;

namespace PeakPrints.Controllers;

[Authorize]
public class ProfileController(ApplicationDbContext db, UserManager<ApplicationUser> users) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private async Task<CustomerProfile> GetProfile()
    {
        var p = await db.CustomerProfiles.Include(x => x.User).FirstOrDefaultAsync(x => x.UserId == UserId);
        if (p is null)
        {
            p = new CustomerProfile { UserId = UserId, FullName = User.Identity?.Name ?? "Customer" };
            db.CustomerProfiles.Add(p); await db.SaveChangesAsync();
            p = await db.CustomerProfiles.Include(x => x.User).FirstAsync(x => x.UserId == UserId);
        }
        return p;
    }

    public async Task<IActionResult> Index()
    {
        var p = await GetProfile();
        ViewBag.Addresses = await db.Addresses.Where(a => a.UserId == UserId).ToListAsync();
        ViewBag.OrderCount = await db.Orders.CountAsync(o => o.UserId == UserId);
        return View(p);
    }

    public async Task<IActionResult> Edit()
    {
        var p = await GetProfile();
        return View(new ProfileViewModel { FullName = p.FullName, PhoneNumber = p.PhoneNumber, City = p.City, Email = p.User.Email ?? "" });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProfileViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var p = await GetProfile();
        p.FullName = model.FullName; p.PhoneNumber = model.PhoneNumber; p.City = model.City;
        await db.SaveChangesAsync(); TempData["Success"] = "Profile updated.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.GetUserAsync(User);
        var result = await users.ChangePasswordAsync(user!, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
            return View(model);
        }
        TempData["Success"] = "Password changed.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Addresses() =>
        View(await db.Addresses.Where(a => a.UserId == UserId).OrderByDescending(a => a.IsDefault).ToListAsync());
    public IActionResult AddAddress() => View("AddressForm", new Address());
    public async Task<IActionResult> EditAddress(int id)
    {
        var a = await db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        return a is null ? NotFound() : View("AddressForm", a);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAddress(Address input)
    {
        ModelState.Remove(nameof(Address.UserId)); ModelState.Remove(nameof(Address.User));
        if (!ModelState.IsValid) return View("AddressForm", input);
        if (input.IsDefault)
            foreach (var a in await db.Addresses.Where(a => a.UserId == UserId).ToListAsync()) a.IsDefault = false;
        if (input.Id == 0) { input.UserId = UserId; db.Addresses.Add(input); }
        else
        {
            var a = await db.Addresses.FirstOrDefaultAsync(x => x.Id == input.Id && x.UserId == UserId);
            if (a is null) return NotFound();
            a.FullName = input.FullName; a.PhoneNumber = input.PhoneNumber; a.Line1 = input.Line1;
            a.City = input.City; a.Province = input.Province; a.PostalCode = input.PostalCode; a.IsDefault = input.IsDefault;
        }
        await db.SaveChangesAsync(); TempData["Success"] = "Address saved.";
        return RedirectToAction(nameof(Addresses));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAddress(int id)
    {
        var a = await db.Addresses.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (a is null) return NotFound();
        if (await db.Orders.AnyAsync(o => o.AddressId == id))
            TempData["Error"] = "This address is used by an order, so it cannot be deleted.";
        else { db.Addresses.Remove(a); await db.SaveChangesAsync(); TempData["Success"] = "Address deleted."; }
        return RedirectToAction(nameof(Addresses));
    }
}
