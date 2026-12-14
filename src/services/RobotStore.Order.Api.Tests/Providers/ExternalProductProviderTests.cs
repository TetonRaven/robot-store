using System.Net;
using System.Text;

using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Tests.Providers;

public class ExternalProductProviderTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }

    private static ExternalProductProvider CreateProvider(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://monolith.test/api/") });

    [Fact]
    public async Task GetProductsAsync_IdsProvided_RequestsProductsEndpointWithIdsAndReturnsProducts()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """[{"id":1,"name":"Robot","price":9.99,"imageFileName":"r.png","isFeatured":true},{"id":3,"name":"Arm","price":5}]""",
                Encoding.UTF8,
                "application/json")
        });

        var products = (await CreateProvider(handler).GetProductsAsync([1, 3])).ToArray();

        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://monolith.test/api/products?ids=1&ids=3", request.RequestUri?.ToString());
        Assert.Equal([1, 3], products.Select(p => p.Id));
        Assert.Equal("Robot", products[0].Name);
        Assert.Equal(9.99m, products[0].Price);
    }

    [Fact]
    public async Task GetProductsAsync_DuplicateIds_RequestsEachIdOnce()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("[]", Encoding.UTF8, "application/json")
        });

        await CreateProvider(handler).GetProductsAsync([2, 2, 5]);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://monolith.test/api/products?ids=2&ids=5", request.RequestUri?.ToString());
    }

    [Fact]
    public async Task GetProductsAsync_ServerError_Throws()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).GetProductsAsync([1]));
    }
}
