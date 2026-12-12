using RobotStore.Api.Models;

namespace RobotStore.Api.Data;

public interface ICustomerRepository
{
    Task<IReadOnlyList<Customer>> GetAllAsync();
    Task<Customer?> GetByIdAsync(int id);
}
