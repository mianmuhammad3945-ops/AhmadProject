using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PeakPrints.Models;

namespace PeakPrints.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<CustomerProfile>().HasIndex(x => x.UserId).IsUnique();
        b.Entity<CustomerProfile>().HasOne(x => x.User).WithOne(x => x.Profile)
            .HasForeignKey<CustomerProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Product>().Property(x => x.Price).HasPrecision(18, 2);
        b.Entity<Product>().HasOne(x => x.Category).WithMany(x => x.Products)
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Product>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Product_Price", "[Price] > 0");
            t.HasCheckConstraint("CK_Product_Stock", "[Stock] >= 0");
        });
        b.Entity<Cart>().HasIndex(x => x.UserId).IsUnique();
        b.Entity<Cart>().HasOne(x => x.User).WithOne(x => x.Cart)
            .HasForeignKey<Cart>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CartItem>().HasIndex(x => new { x.CartId, x.ProductId }).IsUnique();
        b.Entity<CartItem>().HasOne(x => x.Product).WithMany()
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Order>().HasIndex(x => x.OrderNumber).IsUnique();
        foreach (var p in new[] { "Subtotal", "DeliveryFee", "Total" })
            b.Entity<Order>().Property(p).HasPrecision(18, 2);
        b.Entity<Order>().Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.Entity<Order>().HasOne(x => x.Address).WithMany()
            .HasForeignKey(x => x.AddressId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Order>().HasOne(x => x.User).WithMany(x => x.Orders)
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<OrderItem>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Entity<OrderItem>().HasOne(x => x.Product).WithMany()
            .HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Payment>().HasIndex(x => x.OrderId).IsUnique();
        b.Entity<Payment>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Payment>().Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.Entity<Payment>().HasOne(x => x.Order).WithOne(x => x.Payment)
            .HasForeignKey<Payment>(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Review>().HasIndex(x => new { x.ProductId, x.UserId }).IsUnique();
        b.Entity<Review>().ToTable(t => t.HasCheckConstraint("CK_Review_Rating", "[Rating] BETWEEN 1 AND 5"));
        b.Entity<Review>().HasOne(x => x.User).WithMany(x => x.Reviews)
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Address>().HasOne(x => x.User).WithMany(x => x.Addresses)
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
