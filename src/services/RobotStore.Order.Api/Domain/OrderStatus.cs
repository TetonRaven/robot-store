namespace RobotStore.Order.Api.Domain;

public enum OrderStatus
{
    Pending,
    Received,
    HoldForInventory,
    Processing,
    Shipped,
    Delivered,
    Cancelled
}