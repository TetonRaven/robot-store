using Microsoft.EntityFrameworkCore;

using RobotStore.Api.Domain.Customer;

namespace RobotStore.Api.Data;

public class CustomerRepository : ICustomerRepository
{
    private readonly RobotStoreContext _context;

    public CustomerRepository(RobotStoreContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync()
    {
        return await _context.Customers
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .ToListAsync();
    }

    public Task<Customer?> GetByIdAsync(int id)
    {
        return _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }
}
