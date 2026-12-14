using RobotStore.Order.Api.Models;

namespace RobotStore.Order.Api.Providers;

public interface IProductProvider
{
    Task<IEnumerable<Product>> GetProductsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
}
