using System.Net.Http.Json;
using RobotStore.SystemTests.Models;

namespace RobotStore.SystemTests.Order;

public class OrderProcessingTests : IClassFixture<OrderProcessingFixture>, IAsyncLifetime
{
    private readonly OrderProcessingFixture _fixture;
    private readonly TestData _testData;
    private HttpClient _robotStoreApiClient;

    public OrderProcessingTests(OrderProcessingFixture fixture)
    {
        _fixture = fixture;
        _testData = new TestData(_fixture.RobotStoreConnectionString, _fixture.OrderConnectionString);
        _robotStoreApiClient = new HttpClient { BaseAddress = _fixture.RobotStoreApiBaseAddress };
    }


    public async Task InitializeAsync()
    {

    }

    public async Task DisposeAsync()
    {
        
    }

    [Fact(Skip = "Diagnostic")]
    public async Task SetupAndHealthCheck()
    {
        var response = await _robotStoreApiClient.GetAsync("/health");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_InventoryIsAvailable_OrderPlacedAsProcessingAndInventoryReserved()
    {
        // Set up customer, product, inventory
        var customerId = 
            (await _testData.CreateCustomersAsync([new() { FirstName = "Joe", LastName = "Strummer", Email = "joe@clash.com" }]))[0];
        var productId = 
            (await _testData.CreateProductsAsync([new() { Name = "Mr. Roboto", Price = 30 }]))[0];
        await _testData.CreateInventoryPoolsAsync([new() { ProductId = productId, AvailableQuantity = 10 }]);

        // Place order
        var order = new
        {
            CustomerId = customerId,
            Items = new[] { new { ProductId = productId, Quantity = 3 } }   
        };
        var response = await _robotStoreApiClient.PostAsJsonAsync("/api/orders", order);

        // Check order
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        var createdOrder = await response.Content.ReadFromJsonAsync<Models.Order>();
        Assert.NotNull(createdOrder);
        Assert.Equivalent(order, createdOrder);
        Assert.Equal("Received", createdOrder.Status);
        
        var orderUrl = response.Headers.Location;
        Assert.NotNull(orderUrl);
        var retrievedOrder = await _robotStoreApiClient.GetFromJsonAsync<Models.Order>(orderUrl.ToString());
        Assert.NotNull(retrievedOrder);
        Assert.Equivalent(createdOrder, retrievedOrder);

        // Check inventory
        var reservation = (await _testData.GetInventoryReservationsAsync())
            .Single(r => r.OrderId == createdOrder.Id);
        Assert.Equal(productId, reservation.ProductId);
        Assert.Equal(3, reservation.Quantity);
        var inventoryPool = (await _testData.GetInventoryPoolsAsync())
            .Single(p => p.ProductId == productId);
        Assert.Equal(7, inventoryPool.AvailableQuantity);
    }

    [Fact(Skip = "Not implemented")]
    public void OrderIsRejected_WhenInventoryIsInsufficient() { }

    [Fact(Skip = "Not implemented")]
    public void ConcurrentOrders_DoNotOversellInventory() { }

    [Fact(Skip = "Not implemented")]
    public void OrderIsNotConfirmed_WhenInventoryServiceIsUnavailable() { }

    [Fact(Skip = "Not implemented")]
    public void ReservationIsNotDuplicated_WhenResponseIsLost() { }

    [Fact(Skip = "Not implemented")]
    public void InventoryIsReleased_WhenOrderPersistenceFails() { }

    [Fact(Skip = "Not implemented")]
    public void InventoryIsRecovered_WhenOrderingServiceCrashes() { }

    [Fact(Skip = "Not implemented")]
    public void OrderIsNotDuplicated_WhenSubmissionIsRetried() { }

    [Fact(Skip = "Not implemented")]
    public void OrderIsNotConfirmed_WhenReservationHasExpired() { }
}
