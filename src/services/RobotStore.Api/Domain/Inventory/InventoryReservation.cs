namespace RobotStore.Api.Domain.Inventory;

public class InventoryReservation
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int ProductId { get; init; }
    public int Quantity { get; private set; }

    private InventoryReservation() { }

    public InventoryReservation(int orderId, int productId, int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(orderId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        OrderId = orderId;
        ProductId = productId;
        Quantity = quantity;
    }
}
