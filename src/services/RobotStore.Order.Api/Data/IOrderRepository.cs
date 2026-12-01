namespace RobotStore.Order.Api.Data;

public interface IOrderRepository
{
    Task<IReadOnlyList<Models.Order>> GetAllAsync();
    Task<Models.Order?> GetByIdAsync(int id);
    Task<Models.Order> AddAsync(Models.Order order);
    Task<bool> UpdateAsync(int id, Models.Order order);
    Task<bool> DeleteAsync(int id);
}
