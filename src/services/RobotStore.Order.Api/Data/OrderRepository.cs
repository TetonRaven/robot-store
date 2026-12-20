using Microsoft.EntityFrameworkCore;

namespace RobotStore.Order.Api.Data;

public class OrderRepository : IOrderRepository
{
    private readonly OrderContext _context;

    public OrderRepository(OrderContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Domain.Order>> GetAllAsync()
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .OrderBy(o => o.Id)
            .ToListAsync();
    }

    public Task<Domain.Order?> GetByIdAsync(int id)
    {
        return _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    public async Task<Domain.Order> AddAsync(Domain.Order order)
    {
        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        return order;
    }

    public async Task UpdateAsync(Domain.Order order)
    {
        _context.Orders.Update(order);
        await _context.SaveChangesAsync();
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
