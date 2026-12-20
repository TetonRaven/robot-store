using RobotStore.Order.Api.Domain;

namespace RobotStore.Order.Api.Services;

public interface IPlaceOrderService
{
    Task<Domain.Order> ExecuteAsync(int customerId, IEnumerable<ProductQuantity> products);
}
