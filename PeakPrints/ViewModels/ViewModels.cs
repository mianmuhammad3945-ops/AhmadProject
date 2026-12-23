using System.ComponentModel.DataAnnotations;
using PeakPrints.Models;

namespace PeakPrints.ViewModels;

public class RegisterViewModel
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [StringLength(20)] public string? PhoneNumber { get; set; }
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";
}
public class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public class ProfileViewModel
{
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [StringLength(20)] public string? PhoneNumber { get; set; }
    [StringLength(80)] public string? City { get; set; }
    public string Email { get; set; } = "";
}
public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = "";
    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [Required, DataType(DataType.Password), Compare(nameof(NewPassword))] public string ConfirmPassword { get; set; } = "";
}
public class ProductListViewModel
{
    public List<Product> Products { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
    public string? Search { get; set; } public int? CategoryId { get; set; }
    public string Sort { get; set; } = "newest"; public bool InStockOnly { get; set; }
    public int Page { get; set; } = 1; public int TotalPages { get; set; } = 1; public int TotalCount { get; set; }
}
public class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public List<Review> Reviews { get; set; } = [];
    public bool CanReview { get; set; }
    public double AverageRating => Reviews.Count == 0 ? 0 : Reviews.Average(r => r.Rating);
}
public class ProductFormViewModel
{
    public int Id { get; set; }
    [Required, StringLength(140)] public string Name { get; set; } = "";
    [Required, StringLength(1200)] public string Description { get; set; } = "";
    [Range(0.01, 10000000, ErrorMessage = "Price must be more than zero.")] public decimal Price { get; set; }
    [Range(0, 100000)] public int Stock { get; set; }
    [Required] public int CategoryId { get; set; }
    [Required, StringLength(40)] public string Size { get; set; } = "A3 (30 x 42 cm)";
    [StringLength(120)] public string? Material { get; set; }
    public bool IsAvailable { get; set; } = true; public bool IsFeatured { get; set; }
    public string? ExistingImageUrl { get; set; }
    public IFormFile? Image { get; set; }
    public List<Category> Categories { get; set; } = [];
}
public class CheckoutViewModel
{
    public List<CartItem> Items { get; set; } = [];
    public List<Address> Addresses { get; set; } = [];
    public int? AddressId { get; set; }
    public decimal Subtotal { get; set; } public decimal DeliveryFee { get; set; } public decimal Total { get; set; }
    // Optional new address (fill these instead of choosing a saved address)
    public string? NewFullName { get; set; } public string? NewPhone { get; set; }
    public string? NewLine1 { get; set; } public string? NewCity { get; set; }
    public string? NewProvince { get; set; } public string? NewPostalCode { get; set; }
}
public class DashboardViewModel
{
    public int Customers { get; set; } public int Products { get; set; }
    public int Orders { get; set; } public int PendingOrders { get; set; }
    public decimal TotalSales { get; set; } public int LowStock { get; set; }
    public List<Order> RecentOrders { get; set; } = [];
}
public record ProductSalesRow(string Product, int Quantity, decimal Revenue);
public record StatusRow(string Status, int Count, decimal Value);
public class ReportsViewModel
{
    public decimal TotalSales { get; set; } public int TotalOrders { get; set; }
    public decimal AverageOrder { get; set; }
    public List<ProductSalesRow> ProductSales { get; set; } = [];
    public List<StatusRow> Statuses { get; set; } = [];
    public List<Order> RecentOrders { get; set; } = [];
}
public class CustomerRowViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public int OrderCount { get; set; } public decimal TotalSpent { get; set; }
}
