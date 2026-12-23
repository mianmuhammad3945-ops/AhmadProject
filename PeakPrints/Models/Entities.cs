using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace PeakPrints.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)] public string? FullName { get; set; }
    public bool IsBlocked { get; set; }
    public CustomerProfile? Profile { get; set; }
    public ICollection<Address> Addresses { get; set; } = [];
    public ICollection<Order> Orders { get; set; } = [];
    public ICollection<Review> Reviews { get; set; } = [];
    public Cart? Cart { get; set; }
}

public class CustomerProfile
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [StringLength(20)] public string? PhoneNumber { get; set; }
    [StringLength(80)] public string? City { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Address
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, StringLength(20)] public string PhoneNumber { get; set; } = "";
    [Required, StringLength(250)] public string Line1 { get; set; } = "";
    [Required, StringLength(80)] public string City { get; set; } = "";
    [Required, StringLength(80)] public string Province { get; set; } = "";
    [StringLength(20)] public string? PostalCode { get; set; }
    public bool IsDefault { get; set; }
    public string Display => $"{Line1}, {City}, {Province} {PostalCode}";
}

public class Category
{
    public int Id { get; set; }
    [Required, StringLength(80)] public string Name { get; set; } = "";
    [StringLength(300)] public string? Description { get; set; }
    public ICollection<Product> Products { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }
    [Required, StringLength(140)] public string Name { get; set; } = "";
    [Required, StringLength(1200)] public string Description { get; set; } = "";
    [Range(0.01, 10000000)] public decimal Price { get; set; }
    [Range(0, 100000)] public int Stock { get; set; }
    [StringLength(300)] public string ImageUrl { get; set; } = "/images/products/placeholder.svg";
    public bool IsAvailable { get; set; } = true;
    public bool IsFeatured { get; set; }
    [Required, StringLength(40)] public string Size { get; set; } = "A3 (30 x 42 cm)";
    [StringLength(120)] public string? Material { get; set; }
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public ICollection<Review> Reviews { get; set; } = [];
    public bool InStock => IsAvailable && Stock > 0;
}

public class Cart
{
    public int Id { get; set; }
    [Required] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<CartItem> Items { get; set; } = [];
}

public class CartItem
{
    public int Id { get; set; }
    public int CartId { get; set; } public Cart Cart { get; set; } = null!;
    public int ProductId { get; set; } public Product Product { get; set; } = null!;
    [Range(1, 99)] public int Quantity { get; set; } = 1;
}

public enum OrderStatus { Pending, Confirmed, Processing, Shipped, Delivered, Cancelled }
public enum PaymentStatus { Pending, Paid, Cancelled }

public class Order
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string OrderNumber { get; set; } = "";
    [Required] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public int AddressId { get; set; } public Address Address { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }
    // Prevents stock being restored twice if an order is cancelled more than once.
    public bool StockRestored { get; set; }
    public ICollection<OrderItem> Items { get; set; } = [];
    public Payment? Payment { get; set; }
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; } public Order Order { get; set; } = null!;
    public int ProductId { get; set; } public Product Product { get; set; } = null!;
    // Price/name are copied at purchase time so old invoices never change.
    [StringLength(140)] public string ProductName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    [Range(1, 99)] public int Quantity { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; } public Order Order { get; set; } = null!;
    [StringLength(40)] public string Method { get; set; } = "Cash on Delivery";
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public DateTime? PaidAt { get; set; }
}

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; } public Product Product { get; set; } = null!;
    [Required] public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Range(1, 5)] public int Rating { get; set; }
    [Required, StringLength(600)] public string Comment { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsHidden { get; set; }
}
