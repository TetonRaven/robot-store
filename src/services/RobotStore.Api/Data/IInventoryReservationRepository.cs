using RobotStore.Api.Domain.Inventory;

namespace RobotStore.Api.Data;

public interface IInventoryReservationRepository
{
    Task<IReadOnlyList<InventoryReservation>> GetByOrderIdAsync(int orderId);

    /// <summary>
    /// Atomically decrements available inventory and persists the reservations.
    /// Throws <see cref="Exceptions.InsufficientInventoryException"/> and changes nothing if any product lacks sufficient inventory.
    /// </summary>
    Task ReserveAsync(IReadOnlyList<InventoryReservation> reservations);
}
