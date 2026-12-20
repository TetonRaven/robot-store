using Microsoft.EntityFrameworkCore;
using Moq;
using Moq.EntityFrameworkCore;

using RobotStore.Api.Data;
using RobotStore.Api.Domain.Product;

namespace RobotStore.Api.Tests.Data;

public class ProductRepositoryTests
{
    private static ProductRepository CreateRepository(params Product[] products)
    {
        var context = new Mock<RobotStoreContext>(new DbContextOptions<RobotStoreContext>());
        context.Setup(db => db.Products).ReturnsDbSet(products);

        return new ProductRepository(context.Object);
    }

    [Fact]
    public async Task GetAsync_NoFilters_ReturnsAllProductsOrderedById()
    {
        var repository = CreateRepository(
            new Product { Id = 3, Name = "Product 3", Price = 30m },
            new Product { Id = 1, Name = "Product 1", Price = 10m },
            new Product { Id = 2, Name = "Product 2", Price = 20m });

        var result = await repository.GetAsync();

        Assert.Equal([1, 2, 3], result.Select(p => p.Id));
    }

    [Theory]
    [InlineData(true, new[] { "Product 1", "Product 3" })]
    [InlineData(false, new[] { "Product 2" })]
    public async Task GetAsync_FilteredByFeatured_ReturnsMatchingProducts(bool featured, string[] expectedNames)
    {
        var repository = CreateRepository(
            new Product { Id = 1, Name = "Product 1", IsFeatured = true },
            new Product { Id = 2, Name = "Product 2", IsFeatured = false },
            new Product { Id = 3, Name = "Product 3", IsFeatured = true });

        var result = await repository.GetAsync(featured: featured);

        Assert.Equal(expectedNames, result.Select(p => p.Name));
    }

    [Fact]
    public async Task GetAsync_WithIds_ReturnsOnlyMatchingProducts()
    {
        var repository = CreateRepository(
            new Product { Id = 1, Name = "Product 1" },
            new Product { Id = 2, Name = "Product 2" },
            new Product { Id = 3, Name = "Product 3" });

        var result = await repository.GetAsync(ids: [3, 1]);

        Assert.Equal([1, 3], result.Select(p => p.Id));
    }

    [Fact]
    public async Task GetAsync_WithUnknownId_IgnoresUnknownId()
    {
        var repository = CreateRepository(
            new Product { Id = 1, Name = "Product 1" },
            new Product { Id = 2, Name = "Product 2" });

        var result = await repository.GetAsync(ids: [2, 99]);

        var product = Assert.Single(result);
        Assert.Equal(2, product.Id);
    }

    [Fact]
    public async Task GetAsync_WithEmptyIds_ReturnsAllProducts()
    {
        var repository = CreateRepository(
            new Product { Id = 1, Name = "Product 1" },
            new Product { Id = 2, Name = "Product 2" });

        var result = await repository.GetAsync(ids: []);

        Assert.Equal([1, 2], result.Select(p => p.Id));
    }

    [Fact]
    public async Task GetAsync_WithIdsAndFeatured_AppliesBothFilters()
    {
        var repository = CreateRepository(
            new Product { Id = 1, Name = "Product 1", IsFeatured = true },
            new Product { Id = 2, Name = "Product 2", IsFeatured = false },
            new Product { Id = 3, Name = "Product 3", IsFeatured = true });

        var result = await repository.GetAsync(featured: true, ids: [1, 2]);

        var product = Assert.Single(result);
        Assert.Equal(1, product.Id);
    }
}
