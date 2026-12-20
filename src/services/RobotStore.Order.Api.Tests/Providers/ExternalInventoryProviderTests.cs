using System.Net;
using System.Text;

using RobotStore.Order.Api.Domain;
using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Tests.Providers;

public class ExternalInventoryProviderTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Bodies.Add(request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            return respond(request);
        }
    }

    private static ExternalInventoryProvider CreateProvider(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://monolith.test/api/") });

    private static HttpResponseMessage Conflict(string json) =>
        new(HttpStatusCode.Conflict)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/problem+json")
        };

    [Fact]
    public async Task ReserveAsync_ReservationCreated_PostsReservationAndReturnsTrue()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        var reserved = await CreateProvider(handler).ReserveAsync(7, [new ProductQuantity(3, 2), new ProductQuantity(4, 1)]);

        Assert.True(reserved);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://monolith.test/api/inventory/reservations", request.RequestUri?.ToString());
        Assert.Equal(
            """{"orderId":7,"products":[{"productId":3,"quantity":2},{"productId":4,"quantity":1}]}""",
            Assert.Single(handler.Bodies));
    }

    [Fact]
    public async Task ReserveAsync_InsufficientInventory_ReturnsFalse()
    {
        var handler = new StubHandler(_ => Conflict(
            """{"status":409,"title":"Insufficient inventory","detail":"Insufficient inventory to reserve 2 of product 3.","productId":3,"requestedQuantity":2,"errorCode":"InsufficientInventory"}"""));

        var reserved = await CreateProvider(handler).ReserveAsync(7, [new ProductQuantity(3, 2)]);

        Assert.False(reserved);
    }

    [Fact]
    public async Task ReserveAsync_ReservationAlreadyExists_Throws()
    {
        var handler = new StubHandler(_ => Conflict(
            """{"status":409,"title":"Reservation already exists","detail":"Inventory has already been reserved for order 7.","errorCode":"InventoryReservationAlreadyExists"}"""));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).ReserveAsync(7, [new ProductQuantity(3, 2)]));
    }

    [Theory]
    [InlineData("""{"status":409,"title":"Insufficient inventory","productId":3,"requestedQuantity":2}""")]
    [InlineData("""{"status":409,"title":"Insufficient inventory","productId":3,"requestedQuantity":2,"errorCode":"SomethingElse"}""")]
    [InlineData("""{"status":409,"title":"Insufficient inventory","productId":3,"requestedQuantity":2,"errorCode":null}""")]
    [InlineData("""{"status":409,"title":"Insufficient inventory","productId":3,"requestedQuantity":2,"errorCode":42}""")]
    public async Task ReserveAsync_ConflictWithoutInsufficientInventoryErrorCode_Throws(string problemJson)
    {
        var handler = new StubHandler(_ => Conflict(problemJson));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).ReserveAsync(7, [new ProductQuantity(3, 2)]));
    }

    [Fact]
    public async Task ReserveAsync_ConflictWithoutProblemDetails_Throws()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = new StringContent("<html>conflict</html>", Encoding.UTF8, "text/html")
        });

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).ReserveAsync(7, [new ProductQuantity(3, 2)]));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task ReserveAsync_UnexpectedFailure_Throws(HttpStatusCode statusCode)
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(statusCode));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).ReserveAsync(7, [new ProductQuantity(3, 2)]));
    }
}
