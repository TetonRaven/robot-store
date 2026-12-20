using Microsoft.EntityFrameworkCore;

using RobotStore.Api.Domain.Product;

namespace RobotStore.Api.Data;

public class ProductRepository : IProductRepository
{
    private readonly RobotStoreContext _context;

    public ProductRepository(RobotStoreContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Product>> GetAsync(bool? featured = null, IReadOnlyCollection<int>? ids = null)
    {
        var query = _context.Products.AsNoTracking();

        if (featured.HasValue)
        {
            query = query.Where(p => p.IsFeatured == featured.Value);
        }

        if (ids is { Count: > 0 })
        {
            query = query.Where(p => ids.Contains(p.Id));
        }

        return await query
            .OrderBy(p => p.Id)
            .ToListAsync();
    }
}
