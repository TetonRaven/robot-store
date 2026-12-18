namespace RobotStore.Api.Models.Inventory;

public class OrderInventoryReservation
{
    public int OrderId { get; set; }
    public IEnumerable<ProductQuantity> Products { get; set; } = [];
}