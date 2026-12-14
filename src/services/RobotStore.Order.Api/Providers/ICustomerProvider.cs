using RobotStore.Order.Api.Models;

namespace RobotStore.Order.Api.Providers;

public interface ICustomerProvider
{
    Task<Customer?> GetCustomerAsync(int id, CancellationToken cancellationToken = default);
}
