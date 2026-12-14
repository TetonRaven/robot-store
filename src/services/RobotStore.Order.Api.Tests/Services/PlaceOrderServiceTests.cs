using Moq;
using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Exceptions;
using RobotStore.Order.Api.Providers;
using RobotStore.Order.Api.Services;

namespace RobotStore.Order.Api.Tests.Services;

public class PlaceOrderServiceTests
{
    private readonly PlaceOrderService _service;
    private readonly Mock<IOrderRepository> _repository = new();
    private readonly Mock<ICustomerProvider> _customerProvider = new();
    private readonly Mock<IProductProvider> _productProvider = new();

    public PlaceOrderServiceTests()
    {
        _customerProvider
            .Setup(p => p.GetCustomerAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Models.Customer { Id = 42, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" });
        _service = new PlaceOrderService(_repository.Object, _customerProvider.Object, _productProvider.Object);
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
    public async Task ExecuteAsync_ProviderReturnsNullCustomer_Throws()
    {
        _customerProvider
            .Setup(p => p.GetCustomerAsync(42, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Models.Customer?)null);
        var items = new[] { new ProductQuantity(1, 2) };

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.ExecuteAsync(42, items));
    }
}
