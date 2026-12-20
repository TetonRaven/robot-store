namespace RobotStore.Order.Api.Data;

public interface IOrderRepository
{
    Task<IReadOnlyList<Domain.Order>> GetAllAsync();
    Task<Domain.Order?> GetByIdAsync(int id);
    Task<Domain.Order> AddAsync(Domain.Order order);
    Task UpdateAsync(Domain.Order order);
    Task<bool> DeleteAsync(int id);
}
