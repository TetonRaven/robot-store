using RobotStore.Api.Domain.Product;

namespace RobotStore.Api.Data;

public interface IProductRepository
{
    /// <summary>
    /// Returns products matching every supplied filter, ordered by ID. Omitted filters are not applied,
    /// and unknown IDs are ignored.
    /// </summary>
    Task<IReadOnlyList<Product>> GetAsync(bool? featured = null, IReadOnlyCollection<int>? ids = null);
}
