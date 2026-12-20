using Microsoft.AspNetCore.Mvc;
using Moq;
using Moq.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

using RobotStore.Api.Controllers;
using RobotStore.Api.Data;
using RobotStore.Api.Domain.Product;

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

    private void SetupProducts(params Product[] products)
    {
        _dbContextMock.Setup(db => db.Products).ReturnsDbSet(products);
    }

    private static IEnumerable<Product> GetProducts(ActionResult<IEnumerable<Product>> result)
    {
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        return Assert.IsAssignableFrom<IEnumerable<Product>>(ok.Value);
    }

    [Fact]
    public async Task Get_NoFilters_ReturnsAllProductsWithImageUrls()
    {
        SetupProducts(
            new Product { Id = 1, Name = "Product 1", ImageFileName = "product 1.png" },
            new Product { Id = 2, Name = "Product 2" },
            new Product { Id = 3, Name = "Product 3" });

        var result = GetProducts(await _controller.Get()).ToArray();

        Assert.Equal(3, result.Length);
        Assert.Equal("https://images.test/product-images/product%201.png", result[0].ImageUrl);
        Assert.Null(result[1].ImageUrl);
    }

    [Theory]
    [InlineData(true, new[] { "Product 1", "Product 3" })]
    [InlineData(false, new[] { "Product 2" })]
    public async Task Get_FiltersByFeatured(bool featured, string[] expectedNames)
    {
        SetupProducts(
            new Product { Id = 1, Name = "Product 1", IsFeatured = true },
            new Product { Id = 2, Name = "Product 2", IsFeatured = false },
            new Product { Id = 3, Name = "Product 3", IsFeatured = true });

        var result = GetProducts(await _controller.Get(featured));

        Assert.Equal(expectedNames, result.Select(p => p.Name));
    }

    [Fact]
    public async Task Get_WithIds_ReturnsOnlyMatchingProducts()
    {
        SetupProducts(
            new Product { Id = 1, Name = "Product 1" },
            new Product { Id = 2, Name = "Product 2" },
            new Product { Id = 3, Name = "Product 3" });

        var result = GetProducts(await _controller.Get(ids: [3, 1]));

        Assert.Equal([1, 3], result.Select(p => p.Id).Order());
    }

    [Fact]
    public async Task Get_WithUnknownId_IgnoresUnknownId()
    {
        SetupProducts(
            new Product { Id = 1, Name = "Product 1" },
            new Product { Id = 2, Name = "Product 2" });

        var result = GetProducts(await _controller.Get(ids: [2, 99]));

        var product = Assert.Single(result);
        Assert.Equal(2, product.Id);
    }

    [Fact]
    public async Task Get_WithEmptyIds_ReturnsAllProducts()
    {
        SetupProducts(
            new Product { Id = 1, Name = "Product 1" },
            new Product { Id = 2, Name = "Product 2" });

        var result = GetProducts(await _controller.Get(ids: []));

        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task Get_WithIdsAndFeatured_AppliesBothFilters()
    {
        SetupProducts(
            new Product { Id = 1, Name = "Product 1", IsFeatured = true },
            new Product { Id = 2, Name = "Product 2", IsFeatured = false },
            new Product { Id = 3, Name = "Product 3", IsFeatured = true });

        var result = GetProducts(await _controller.Get(featured: true, ids: [1, 2]));

        var product = Assert.Single(result);
        Assert.Equal(1, product.Id);
    }
}
