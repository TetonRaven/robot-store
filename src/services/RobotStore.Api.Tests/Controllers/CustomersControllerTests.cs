using Microsoft.AspNetCore.Mvc;
using Moq;

using RobotStore.Api.Controllers;
using RobotStore.Api.Data;
using RobotStore.Api.Domain.Customer;

namespace RobotStore.Api.Tests.Controllers;

public class CustomersControllerTests
{
    private readonly Mock<ICustomerRepository> _repository = new();
    private readonly CustomersController _controller;

    public CustomersControllerTests()
    {
        _controller = new CustomersController(_repository.Object);
    }

    [Fact]
    public async Task Get_CustomerDoesNotExist_ReturnsNotFound()
    {
        _repository.Setup(r => r.GetByIdAsync(42)).ReturnsAsync((Customer?)null);

        var result = await _controller.GetById(42);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Get_CustomerExists_ReturnsCustomer()
    {
        var customer = new Customer { Id = 7, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" };
        _repository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(customer);

        var result = await _controller.GetById(7);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(customer, ok.Value);
    }

    [Fact]
    public async Task GetAll_ReturnsCustomersFromRepository()
    {
        var customers = new List<Customer>
        {
            new() { Id = 1, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" },
            new() { Id = 2, FirstName = "Grace", LastName = "Hopper", Email = "grace@example.com" }
        };
        _repository.Setup(r => r.GetAllAsync()).ReturnsAsync(customers);

        var result = await _controller.Get();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(customers, ok.Value);
    }
}
