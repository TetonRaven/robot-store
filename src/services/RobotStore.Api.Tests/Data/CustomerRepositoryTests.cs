using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.EntityFrameworkCore;

using RobotStore.Api.Data;
using RobotStore.Api.Domain.Customer;

namespace RobotStore.Api.Tests.Data;

public class CustomerRepositoryTests
{
    private static CustomerRepository CreateRepository(params Customer[] customers)
    {
        var context = new Mock<RobotStoreContext>(new DbContextOptions<RobotStoreContext>());
        context.Setup(db => db.Customers).ReturnsDbSet(customers);

        return new CustomerRepository(context.Object);
    }

    [Fact]
    public async Task GetAllAsync_CustomersStoredOutOfOrder_ReturnsCustomersOrderedById()
    {
        var repository = CreateRepository(
            new Customer { Id = 2, FirstName = "Grace", LastName = "Hopper", Email = "grace@example.com" },
            new Customer { Id = 3, FirstName = "Linus", LastName = "Torvalds", Email = "linus@example.com" },
            new Customer { Id = 1, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" });

        var result = await repository.GetAllAsync();

        Assert.Equal([1, 2, 3], result.Select(c => c.Id));
    }

    [Fact]
    public async Task GetAllAsync_NoCustomers_ReturnsEmpty()
    {
        var repository = CreateRepository();

        var result = await repository.GetAllAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByIdAsync_CustomerExists_ReturnsMatchingCustomer()
    {
        var repository = CreateRepository(
            new Customer { Id = 1, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" },
            new Customer { Id = 2, FirstName = "Grace", LastName = "Hopper", Email = "grace@example.com" });

        var result = await repository.GetByIdAsync(2);

        Assert.NotNull(result);
        Assert.Equal("Grace", result.FirstName);
        Assert.Equal("Hopper", result.LastName);
        Assert.Equal("grace@example.com", result.Email);
    }

    [Fact]
    public async Task GetByIdAsync_CustomerDoesNotExist_ReturnsNull()
    {
        var repository = CreateRepository(
            new Customer { Id = 1, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" });

        var result = await repository.GetByIdAsync(99);

        Assert.Null(result);
    }
}
