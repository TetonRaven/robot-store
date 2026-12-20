using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;

using RobotStore.Api.Controllers;
using RobotStore.Api.Data;
using RobotStore.Api.Domain.Product;

namespace RobotStore.Api.Tests.Controllers;

public class ProductsControllerTests
{
    private readonly Mock<IProductRepository> _repository = new();
    private readonly ProductsController _controller;

    public ProductsControllerTests()
    {
        _controller = new ProductsController(
            _repository.Object,
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ProductImages:BaseUrl"] = "https://images.test/product-images/"
                })
                .Build());
    }

    private static IEnumerable<Product> GetProducts(ActionResult<IEnumerable<Product>> result)
    {
        var ok = Assert.IsType<OkObjectResult>(result.Result);

        return Assert.IsAssignableFrom<IEnumerable<Product>>(ok.Value);
    }

    [Fact]
    public async Task Get_ProductWithImageFileName_SetsEncodedImageUrl()
    {
        _repository.Setup(r => r.GetAsync(null, null))
            .ReturnsAsync([new Product { Id = 1, Name = "Product 1", ImageFileName = "product 1.png" }]);

        var result = GetProducts(await _controller.Get()).ToArray();

        Assert.Equal("https://images.test/product-images/product%201.png", result[0].ImageUrl);
    }

    [Fact]
    public async Task Get_ProductWithoutImageFileName_LeavesImageUrlNull()
    {
        _repository.Setup(r => r.GetAsync(null, null))
            .ReturnsAsync([new Product { Id = 2, Name = "Product 2" }]);

        var result = GetProducts(await _controller.Get()).ToArray();

        Assert.Null(result[0].ImageUrl);
    }

    [Fact]
    public async Task Get_WithFeaturedAndIds_PassesFiltersToRepository()
    {
        _repository.Setup(r => r.GetAsync(true, It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync([]);

        await _controller.Get(featured: true, ids: [3, 1]);

        _repository.Verify(r => r.GetAsync(true, It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 3, 1 }))), Times.Once);
    }
}
