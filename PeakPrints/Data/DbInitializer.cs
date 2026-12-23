using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Models;

namespace PeakPrints.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var config = services.GetRequiredService<IConfiguration>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();

        await db.Database.MigrateAsync();

        foreach (var role in new[] { "Admin", "Customer" })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        if (!await db.Categories.AnyAsync())
        {
            var mountain = new Category { Name = "Mountain Prints", Description = "Layered ridges, summits and alpine light." };
            var nature = new Category { Name = "Nature & Forest", Description = "Pines, mist, lakes and quiet valleys." };
            var abstractCat = new Category { Name = "Abstract Peaks", Description = "Silhouette mountains in bold, modern colour." };
            var framed = new Category { Name = "Framed Wall Art", Description = "Ready-to-hang framed prints for any room." };
            db.Categories.AddRange(mountain, nature, abstractCat, framed);
            await db.SaveChangesAsync();

            Product P(string n, string d, decimal price, int stock, string img, Category c, string size, string mat, bool f = false) =>
                new() { Name = n, Description = d, Price = price, Stock = stock, ImageUrl = $"/images/products/{img}.jpg", Category = c, Size = size, Material = mat, IsFeatured = f };

            db.Products.AddRange(
                P("Sunset Ridges Framed Print", "Layered mountain ridges in orange, purple and blue under a dramatic sunset sky, in a light oak frame with white mat.", 8499, 14, "sunset-ridges", framed, "A3 (30 x 42 cm)", "Matte art paper, oak frame", true),
                P("Layered Dawn Mountain Print", "Watercolour-style ridges fading from teal to warm orange, black frame with white mat.", 7499, 18, "layered-dawn", mountain, "A3 (30 x 42 cm)", "Matte art paper, black frame", true),
                P("Starry Peaks Abstract Print", "A star-speckled night sky over blue ridges and a red-orange slope with pine silhouettes.", 6999, 11, "starry-peaks", abstractCat, "A4 (21 x 30 cm)", "Matte art paper, oak frame"),
                P("Vintage Summit Poster", "Retro travel-poster style pointed summit with clouds, birds and pine foreground.", 5499, 22, "vintage-summit", mountain, "A3 (30 x 42 cm)", "Premium poster paper, unframed", true),
                P("Misty Pines Framed Print", "Snow peaks through mist with dark evergreen silhouettes, light wood frame.", 8999, 9, "misty-pines", nature, "50 x 70 cm", "Matte art paper, wood frame"),
                P("Mirrored Alps Print", "Symmetrical snow-capped peaks reflected below, wide white mat in a dark wood frame.", 9499, 7, "mirrored-alps", framed, "50 x 70 cm", "Photo paper, dark wood frame", true),
                P("Foggy Forest Valley Print", "Misty evergreen forest and hazy mountains at dawn, light natural wood frame.", 7999, 13, "foggy-forest", nature, "A3 (30 x 42 cm)", "Matte art paper, wood frame"),
                P("Valley Sun Landscape Print", "Orange sun over a misty valley of sage and teal hills, black frame with white mat.", 7299, 16, "valley-sun", abstractCat, "A3 (30 x 42 cm)", "Matte art paper, black frame"),
                P("Mountain Lake Reflection Print", "Warm orange peaks reflected in a calm lake, framed for a panelled wall.", 7799, 12, "lake-reflection", nature, "A4 (21 x 30 cm)", "Matte art paper, wood frame"),
                P("Alpine Lake Sunset Print", "Bold orange and blue alpine lake at sunset with birds, autumn foliage and a wide white mat.", 9999, 6, "alpine-lake", framed, "50 x 70 cm", "Photo paper, wood frame", true),
                P("Gradient Ridges Silhouette Print", "Layered ridges from peach sky to near-black foreground pines, black frame.", 6499, 20, "gradient-ridges", abstractCat, "A3 (30 x 42 cm)", "Matte art paper, black frame"),
                P("Mono Peaks Minimal Print", "Monochrome layered peaks and black pine forest, minimalist black frame with white mat.", 5999, 0, "mono-peaks", abstractCat, "A4 (21 x 30 cm)", "Matte art paper, black frame"));
            await db.SaveChangesAsync();
        }

        // Demo accounts are for Development only. Change these passwords and
        // never use them in production. Real values can come from environment
        // variables: Seed__AdminPassword and Seed__CustomerPassword.
        await EnsureUser(users, db, "admin@peakprints.pk", config["Seed:AdminPassword"] ?? "Admin12345", "PeakPrints Admin", "Admin", "Lahore");
        await EnsureUser(users, db, "customer@peakprints.pk", config["Seed:CustomerPassword"] ?? "Customer12345", "Demo Customer", "Customer", "Karachi");
    }

    private static async Task EnsureUser(UserManager<ApplicationUser> users, ApplicationDbContext db,
        string email, string password, string name, string role, string city)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded) return;
            db.CustomerProfiles.Add(new CustomerProfile { UserId = user.Id, FullName = name, City = city, PhoneNumber = "0300-0000000" });
            await db.SaveChangesAsync();
        }
        if (!await users.IsInRoleAsync(user, role)) await users.AddToRoleAsync(user, role);
    }
}
