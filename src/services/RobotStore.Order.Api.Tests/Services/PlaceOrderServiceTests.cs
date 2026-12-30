using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Logging;
using Moq;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Exceptions;
using RobotStore.Order.Api.Metrics;
using RobotStore.Order.Api.Providers;
using RobotStore.Order.Api.Services;
using DomainOrder = RobotStore.Order.Api.Domain.Order;

namespace RobotStore.Order.Api.Tests.Services;

public class PlaceOrderServiceTests : IDisposable
{
    private readonly PlaceOrderService _service;
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly Mock<ICustomerProvider> _customerProvider = new();
    private readonly Mock<IProductProvider> _productProvider = new();
    private readonly Mock<IInventoryProvider> _inventoryProvider = new();
    private readonly Mock<ILogger<PlaceOrderService>> _logger = new();
    private readonly ServiceProvider _metricsServices = new ServiceCollection().AddMetrics().BuildServiceProvider();
    private readonly IMeterFactory _meterFactory;

    public PlaceOrderServiceTests()
    {
        _meterFactory = _metricsServices.GetRequiredService<IMeterFactory>();
        _customerProvider
            .Setup(p => p.GetCustomerAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Models.Customer { Id = 42, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" });
        _service = new PlaceOrderService(_repository.Object, _customerProvider.Object, _productProvider.Object, _inventoryProvider.Object, _logger.Object, new OrderMetrics(_meterFactory));
    }

    public void Dispose() => _metricsServices.Dispose();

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

    [Fact]
    public async Task ExecuteAsync_ValidItems_ReservesInventoryAfterOrderIsPersistedAndPersistsAgainAfterReservation()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        var calls = new List<string>();
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .Callback(() => calls.Add("add"))
            .ReturnsAsync(new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 });
        _inventoryProvider
            .Setup(p => p.ReserveAsync(It.IsAny<int>(), It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .Callback(() => calls.Add("reserve"))
            .ReturnsAsync(true);
        _repository
            .Setup(r => r.UpdateAsync(It.IsAny<DomainOrder>()))
            .Callback(() => calls.Add("update"))
            .Returns(Task.CompletedTask);

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        Assert.Equal(["add", "reserve", "update"], calls);
    }

    [Fact]
    public async Task ExecuteAsync_DuplicateProductLines_ReservesMergedQuantitiesForPersistedOrderId()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m }, new Models.Product { Id = 2, Name = "Arm", Price = 4.5m });
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync((DomainOrder o) => new DomainOrder(42, o.Items) { Id = 7 });
        int? reservedOrderId = null;
        List<ProductQuantity>? reservedProducts = null;
        _inventoryProvider
            .Setup(p => p.ReserveAsync(It.IsAny<int>(), It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .Callback<int, IEnumerable<ProductQuantity>, CancellationToken>((id, products, _) =>
            {
                reservedOrderId = id;
                reservedProducts = products.ToList();
            })
            .ReturnsAsync(true);

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2), new ProductQuantity(2, 1), new ProductQuantity(1, 3)]);

        Assert.Equal(7, reservedOrderId);
        Assert.NotNull(reservedProducts);
        Assert.Equal(2, reservedProducts.Count);
        Assert.Contains(reservedProducts, p => p.ProductId == 1 && p.Quantity == 5);
        Assert.Contains(reservedProducts, p => p.ProductId == 2 && p.Quantity == 1);
    }

    [Fact]
    public async Task ExecuteAsync_InventoryReserved_OrderIsReceivedAndPersisted()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        var persisted = new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 };
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(persisted);
        _inventoryProvider
            .Setup(p => p.ReserveAsync(7, It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        OrderStatus? statusWhenUpdated = null;
        _repository
            .Setup(r => r.UpdateAsync(persisted))
            .Callback<DomainOrder>(o => statusWhenUpdated = o.Status)
            .Returns(Task.CompletedTask);

        var result = await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        Assert.Same(persisted, result);
        Assert.Equal(OrderStatus.Received, result.Status);
        Assert.Equal(OrderStatus.Received, statusWhenUpdated);
        _repository.Verify(r => r.UpdateAsync(persisted), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_InsufficientInventory_OrderIsHeldForInventoryAndPersisted()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        var persisted = new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 };
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(persisted);
        _inventoryProvider
            .Setup(p => p.ReserveAsync(7, It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        OrderStatus? statusWhenUpdated = null;
        _repository
            .Setup(r => r.UpdateAsync(persisted))
            .Callback<DomainOrder>(o => statusWhenUpdated = o.Status)
            .Returns(Task.CompletedTask);

        var result = await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        Assert.Same(persisted, result);
        Assert.Equal(OrderStatus.HoldForInventory, result.Status);
        Assert.Equal(OrderStatus.HoldForInventory, statusWhenUpdated);
        _repository.Verify(r => r.UpdateAsync(persisted), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_InventoryServiceFails_ThrowsAndLeavesOrderPending()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        var persisted = new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 };
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(persisted);
        _inventoryProvider
            .Setup(p => p.ReserveAsync(It.IsAny<int>(), It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Inventory unavailable"));

        await Assert.ThrowsAsync<HttpRequestException>(() => _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]));

        Assert.Equal(OrderStatus.Pending, persisted.Status);
        _repository.Verify(r => r.UpdateAsync(It.IsAny<DomainOrder>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_InventoryReserved_LogsReceivedOrder()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 });
        _inventoryProvider
            .Setup(p => p.ReserveAsync(7, It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        VerifyInformationLogged("Order 7 received");
    }

    [Fact]
    public async Task ExecuteAsync_InsufficientInventory_LogsHeldOrder()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 });
        _inventoryProvider
            .Setup(p => p.ReserveAsync(7, It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        VerifyInformationLogged("Order 7 held for inventory");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExecuteAsync_OrderPlaced_RecordsInventoryOutcomeOnceAfterFinalPersist(bool inventoryReserved)
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 });
        _inventoryProvider
            .Setup(p => p.ReserveAsync(7, It.IsAny<IEnumerable<ProductQuantity>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(inventoryReserved);
        using var collector = new MetricCollector<long>(_meterFactory, "RobotStore.Orders", "robotstore.orders.placed");
        int? measurementsWhenUpdated = null;
        _repository
            .Setup(r => r.UpdateAsync(It.IsAny<DomainOrder>()))
            .Callback(() => measurementsWhenUpdated = collector.GetMeasurementSnapshot().Count)
            .Returns(Task.CompletedTask);

        await _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]);

        Assert.Equal(0, measurementsWhenUpdated);
        var measurement = Assert.Single(collector.GetMeasurementSnapshot());
        Assert.Equal(1, measurement.Value);
        Assert.Equal(inventoryReserved, measurement.Tags["robotstore.inventory.reserved"]);
    }

    [Fact]
    public async Task ExecuteAsync_FinalPersistFails_DoesNotRecordOrderPlaced()
    {
        SetupProducts(new Models.Product { Id = 1, Name = "Robot", Price = 10m });
        _repository
            .Setup(r => r.AddAsync(It.IsAny<DomainOrder>()))
            .ReturnsAsync(new DomainOrder(42, [new OrderItem(1, 2, 10m)]) { Id = 7 });
        _repository
            .Setup(r => r.UpdateAsync(It.IsAny<DomainOrder>()))
            .ThrowsAsync(new InvalidOperationException("Database unavailable"));
        using var collector = new MetricCollector<long>(_meterFactory, "RobotStore.Orders", "robotstore.orders.placed");

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ExecuteAsync(42, [new ProductQuantity(1, 2)]));

        Assert.Empty(collector.GetMeasurementSnapshot());
    }

    private void VerifyInformationLogged(string message)
    {
        _logger.Verify(
            l => l.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains(message)),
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
