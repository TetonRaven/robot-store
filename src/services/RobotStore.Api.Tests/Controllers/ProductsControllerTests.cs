using Moq;
using Moq.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using RobotStore.Api.Controllers;
using RobotStore.Api.Data;
using RobotStore.Api.Models;

namespace RobotStore.Api.Tests.Controllers;

public class ProductsControllerTests
{
    private readonly ProductsController _controller;

    private readonly Mock<RobotStoreContext> _dbContextMock = 
        new Mock<RobotStoreContext>(new DbContextOptions<RobotStoreContext>());    

    public ProductsControllerTests()
    {
        _controller = new ProductsController(_dbContextMock.Object);
    }

    [Fact]
    public void Get_ReturnsProducts()
    {
        _dbContextMock.Setup(db => db.Products)
            .ReturnsDbSet(new List<Product>
            {
                new() { Name = "Product 1" },
                new() { Name = "Product 2" },
                new() { Name = "Product 3" }
            });

        var result = _controller.Get();

        Assert.NotNull(result);
        Assert.Equal(3, result.Count());
    }
}
