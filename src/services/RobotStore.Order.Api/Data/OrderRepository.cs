using Microsoft.EntityFrameworkCore;

namespace RobotStore.Order.Api.Data;

public class OrderRepository : IOrderRepository
{
    private readonly OrderContext _context;

    public OrderRepository(OrderContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Models.Order>> GetAllAsync()
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .OrderBy(o => o.Id)
            .ToListAsync();
    }

    public Task<Models.Order?> GetByIdAsync(int id)
    {
        return _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<Models.Order> AddAsync(Models.Order order)
    {
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return order;
    }

    public async Task<bool> UpdateAsync(int id, Models.Order order)
    {
        var existing = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (existing is null)
        {
            return false;
        }

        existing.Status = order.Status;

        existing.Items.Clear();
        foreach (var item in order.Items)
        {
            existing.Items.Add(new() 
            { 
                ProductId = item.ProductId, 
                Quantity = item.Quantity, 
                UnitPrice = item.UnitPrice 
            });
        }

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (existing is null)
        {
            return false;
        }

        _context.Orders.Remove(existing);
        await _context.SaveChangesAsync();
        
        return true;
    }
}
