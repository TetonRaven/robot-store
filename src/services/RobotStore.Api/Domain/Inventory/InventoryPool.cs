namespace RobotStore.Api.Domain.Inventory;

public class InventoryPool
{
    public int Id { get; init; }
    public int ProductId { get; private set; }
    public int AvailableQuantity { get; private set; }
}