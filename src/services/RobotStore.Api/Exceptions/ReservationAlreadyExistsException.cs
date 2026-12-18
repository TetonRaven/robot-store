namespace RobotStore.Api.Exceptions;

public class ReservationAlreadyExistsException : ArgumentException
{
    public int OrderId { get; }

    public ReservationAlreadyExistsException(int orderId)
        : base($"Inventory has already been reserved for order {orderId}.", nameof(orderId))
    {
        OrderId = orderId;
    }
}
