namespace RobotStore.Order.Api.Domain;

public class OrderItem
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int ProductId { get; private set; }    
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Total => UnitPrice * Quantity;

    private OrderItem() { }

    public OrderItem(int productId, int quantity, decimal unitPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}