using RobotStore.Order.Api.Domain;

namespace RobotStore.Order.Api.Providers;

public interface IInventoryProvider
{
    /// <summary>
    /// Reserves inventory for an order. Returns <c>true</c> when the reservation was created and
    /// <c>false</c> when there is insufficient inventory. Any other failure throws.
    /// </summary>
    Task<bool> ReserveAsync(int orderId, IEnumerable<ProductQuantity> products, CancellationToken cancellationToken = default);
}
