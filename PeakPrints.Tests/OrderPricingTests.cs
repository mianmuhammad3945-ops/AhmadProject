using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using PeakPrints.Controllers;
using PeakPrints.Models;
using PeakPrints.Services;
using PeakPrints.ViewModels;
using Xunit;

namespace PeakPrints.Tests;

public class OrderPricingTests
{
    private readonly OrderPricingService _s = new();

    [Fact] public void Delivery_is_500_below_free_threshold() => Assert.Equal(500m, _s.DeliveryFee(5000m));
    [Fact] public void Delivery_is_free_at_15000() => Assert.Equal(0m, _s.DeliveryFee(15000m));
    [Fact] public void Total_adds_delivery() => Assert.Equal(5500m, _s.Total(5000m));
    [Fact] public void Cart_line_total() => Assert.Equal(16998m, _s.LineTotal(8499m, 2));

    [Theory]
    [InlineData(5, 5, true)]
    [InlineData(5, 6, false)]
    [InlineData(5, 0, false)]
    public void Stock_validation(int stock, int qty, bool expected) =>
        Assert.Equal(expected, _s.HasEnoughStock(stock, qty));

    [Fact] public void Order_number_format() =>
        Assert.Equal("PP-20261222-ABCD1234", _s.GenerateOrderNumber(new DateTime(2026, 12, 22), "abcd1234ef"));

    [Fact] public void Negative_price_is_rejected() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => _s.LineTotal(-1, 1));

    [Fact]
    public void Cancelling_twice_restores_stock_once()
    {
        var p = new Product { Name = "Sunset Ridges", Size = "A3", Stock = 3 };
        var o = new Order { Payment = new Payment(), Items = [new OrderItem { Product = p, Quantity = 2 }] };
        OrderStatusHelper.Cancel(o);
        OrderStatusHelper.Cancel(o);
        Assert.Equal(5, p.Stock);
        Assert.Equal(OrderStatus.Cancelled, o.Status);
        Assert.Equal(PaymentStatus.Cancelled, o.Payment!.Status);
    }

    [Theory]
    [InlineData(OrderStatus.Pending, OrderStatus.Confirmed, true)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Processing, true)]
    [InlineData(OrderStatus.Processing, OrderStatus.Shipped, true)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Pending, OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Pending, OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Confirmed, false)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled, false)]
    public void Status_path_cannot_skip(OrderStatus from, OrderStatus to, bool expected) =>
        Assert.Equal(expected, OrderStatusHelper.CanTransition(from, to));

    [Fact]
    public void Invalid_product_price_and_stock_fail_validation()
    {
        var model = new ProductFormViewModel
        {
            Name = "Print", Description = "Desc", Size = "A3",
            Price = -5, Stock = -1, CategoryId = 1
        };
        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(model, new ValidationContext(model), results, true);
        Assert.False(valid);
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(ProductFormViewModel.Price)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(ProductFormViewModel.Stock)));
    }

    [Fact]
    public void Admin_controllers_require_admin_role()
    {
        foreach (var type in new[]
                 {
                     typeof(AdminController), typeof(AdminProductsController),
                     typeof(AdminCategoriesController)
                 })
        {
            var attr = type.GetCustomAttributes(typeof(AuthorizeAttribute), true)
                .Cast<AuthorizeAttribute>().Single();
            Assert.Equal("Admin", attr.Roles);
        }
    }
}
