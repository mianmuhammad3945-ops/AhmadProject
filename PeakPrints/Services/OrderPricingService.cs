namespace PeakPrints.Services;

public interface IOrderPricingService
{
    decimal DeliveryFee(decimal subtotal);
    decimal Total(decimal subtotal);
    decimal LineTotal(decimal unitPrice, int quantity);
    bool HasEnoughStock(int stock, int requested);
    string GenerateOrderNumber(DateTime utcNow, string uniquePart);
}

public class OrderPricingService : IOrderPricingService
{
    public const decimal FreeDeliveryFrom = 15000m; // Rs 15,000
    public const decimal StandardDeliveryFee = 500m;

    public decimal DeliveryFee(decimal subtotal) =>
        subtotal <= 0 ? 0 : subtotal >= FreeDeliveryFrom ? 0 : StandardDeliveryFee;
    public decimal Total(decimal subtotal) => subtotal + DeliveryFee(subtotal);
    public decimal LineTotal(decimal unitPrice, int quantity)
    {
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (quantity < 1) throw new ArgumentOutOfRangeException(nameof(quantity));
        return unitPrice * quantity;
    }
    public bool HasEnoughStock(int stock, int requested) => requested >= 1 && requested <= stock;
    public string GenerateOrderNumber(DateTime utcNow, string uniquePart)
    {
        var clean = new string(uniquePart.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (clean.Length > 8) clean = clean[..8];
        return "PP-" + utcNow.ToString("yyyyMMdd") + "-" + clean.PadRight(8, '0');
    }
}
