namespace RobotStore.Order.Api.Models;

public class InventoryReservation
{
    public int OrderId { get; set; }
    public List<InventoryReservationProduct> Products { get; set; } = [];
}
