namespace RobotStore.Api.Domain.Inventory;

public class InventoryReservation
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int ProductId { get; init; }
    public int Quantity { get; private set; }
}
