using Microsoft.Extensions.Logging;
using Moq;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Exceptions;
using RobotStore.Order.Api.Providers;
using RobotStore.Order.Api.Services;
using DomainOrder = RobotStore.Order.Api.Domain.Order;

namespace RobotStore.Order.Api.Tests.Services;

public class PlaceOrderServiceTests
{
    private readonly PlaceOrderService _service;
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly Mock<ICustomerProvider> _customerProvider = new();
    private readonly Mock<IProductProvider> _productProvider = new();
    private readonly Mock<ILogger<PlaceOrderService>> _logger = new();

    public PlaceOrderServiceTests()
    {
        _customerProvider
            .Setup(p => p.GetCustomerAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Models.Customer { Id = 42, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" });
        _service = new PlaceOrderService(_repository.Object, _customerProvider.Object, _productProvider.Object, _logger.Object);
    }

    [Fact]
    public async Task ExecuteAsync_NoItems_ThrowsBusinessValidationException()
    {
        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.ExecuteAsync(42, []));
    }

    [Fact]
    public async Task ExecuteAsync_ProviderReturnsNoProducts_ThrowsBusinessValidationException()
    {
        _productProvider
            .Setup(p => p.GetProductsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Empty<Models.Product>());
        var items = new[] { new ProductQuantity(1, 2) };

        await Assert.ThrowsAsync<BusinessValidationException>(() => _service.ExecuteAsync(42, items));
    }

    [Fact]
    public async Task ExecuteAsync_ProviderProductsMissingOrderProducts_ThrowsBusinessValidationException()
    {
        _productProvider
            .Setup(p => p.GetProductsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Models.Product { Id = 1, Name = "Robot" }]);
        var items = new[] { new ProductQuantity(1, 2), new ProductQuantity(2, 1) };

        var ex = await Assert.ThrowsAsync<BusinessValidationException>(() => _service.ExecuteAsync(42, items));
        Assert.Equal("One or more requested products were not found. Product ids: 2.", ex.Message);
    }

    [Fact]
    public async Task ExecuteAsync_ProviderReturnsNullCustomer_ThrowsBusinessValidationException()
    {
        _customerProvider
            .Setup(p => p.GetCustomerAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Models.Customer?)null);
        var items = new[] { new ProductQuantity(1, 2) };

        var ex = await Assert.ThrowsAsync<BusinessValidationException>(() => _service.ExecuteAsync(42, items));
        Assert.Equal("Customer 42 was not found.", ex.Message);
    }

    [Fact]
    public async Task ExecuteAsync_ValidItems_AddsOrderWithItemsPricedFromProducts()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m }, new Models.Product { Id = 2, Name = "Arm", Price = 4.5m });
        DomainOrder? added = null;
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .Callback<DomainOrder>(o => added = o)
            .ReturnsAsync((DomainOrder o) => o);

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2), new ProductQuantity(2, 1)]);

        _repository.Verify(r => r.AddAsync(It.IsAny<DomainOrder>()), Times.Once);
        Assert.NotNull(added);
        Assert.Equal(42, added.CustomerId);
        Assert.Equal(2, added.Items.Count);
        Assert.Contains(added.Items, i => i.ProductId == 1 && i.Quantity == 2 && i.UnitPrice == 10m);
        Assert.Contains(added.Items, i => i.ProductId == 2 && i.Quantity == 1 && i.UnitPrice == 4.5m);
    }

    [Fact]
    public async Task ExecuteAsync_DuplicateProductLines_MergesQuantitiesIntoSingleItem()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        DomainOrder? added = null;
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .Callback<DomainOrder>(o => added = o)
            .ReturnsAsync((DomainOrder o) => o);

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2), new ProductQuantity(1, 3)]);

        Assert.NotNull(added);
        var item = Assert.Single(added.Items);
        Assert.Equal(1, item.ProductId);
        Assert.Equal(5, item.Quantity);
        Assert.Equal(10m, item.UnitPrice);
    }

    [Fact]
    public async Task ExecuteAsync_ValidItems_ReturnsOrderFromRepository()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        var persisted = new DomainOrder(42, [new OrderItem(1, 2, 10m)]);
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(persisted);

        var result = await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        Assert.Same(persisted, result);
    }

    [Fact]
    public async Task ExecuteAsync_ValidItems_LogsCreatedOrder()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 });

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        _logger.Verify(
            l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("Order 7 created for customer 42")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private void SetupProducts(params Models.Product[] products)
    {
        _productProvider
            .Setup(p => p.GetProductsAsync(It.IsAny<IEnumerable<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(products);
    }
}
