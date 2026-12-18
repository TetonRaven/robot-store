using RobotStore.Api.Domain.Inventory;

namespace RobotStore.Api.Services.Inventory;

public interface IReserveInventoryService
{
    Task ExecuteAsync(int orderId, IEnumerable<ProductQuantity> products);
}
