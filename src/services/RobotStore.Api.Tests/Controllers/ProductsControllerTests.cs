using Moq;
using Moq.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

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
        _controller = new ProductsController(
            _dbContextMock.Object,
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ProductImages:BaseUrl"] = "https://images.test/product-images/"
                })
                .Build());
    }

    private void SetupProducts()
    {
        _dbContextMock.Setup(db => db.Products)
            .ReturnsDbSet(new List<Product>
            {
                new() { Name = "Product 1", ImageFileName = "product 1.png", IsFeatured = true },
                new() { Name = "Product 2" },
                new() { Name = "Product 3", IsFeatured = true }
            });
    }

    [Fact]
    public async Task Get_ReturnsProducts()
    {
        SetupProducts();

        var result = (await _controller.Get()).ToArray();

        Assert.NotNull(result);
        Assert.Equal(3, result.Length);
        Assert.Equal("https://images.test/product-images/product%201.png", result[0].ImageUrl);
        Assert.Null(result[1].ImageUrl);
    }

    [Theory]
    [InlineData(true, new[] { "Product 1", "Product 3" })]
    [InlineData(false, new[] { "Product 2" })]
    public async Task Get_FiltersByFeatured(bool featured, string[] expectedNames)
    {
        SetupProducts();

        var result = await _controller.Get(featured);

        Assert.Equal(expectedNames, result.Select(p => p.Name));
    }
}
