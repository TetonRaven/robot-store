using System.Net;
using System.Text;

using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Tests.Providers;

public class ExternalCustomerProviderTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(respond(request));
        }
    }

    private static ExternalCustomerProvider CreateProvider(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://monolith.test/api/") });

    [Fact]
    public async Task GetCustomerAsync_CustomerExists_RequestsCustomerEndpointAndReturnsCustomer()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"id":7,"firstName":"Ada","lastName":"Lovelace","email":"ada@example.com"}""",
                Encoding.UTF8,
                "application/json")
        });

        var customer = await CreateProvider(handler).GetCustomerAsync(7);

        Assert.Equal("https://monolith.test/api/customers/7", handler.Request?.RequestUri?.ToString());
        Assert.NotNull(customer);
        Assert.Equal(7, customer.Id);
        Assert.Equal("Ada", customer.FirstName);
        Assert.Equal("Lovelace", customer.LastName);
        Assert.Equal("ada@example.com", customer.Email);
    }

    [Fact]
    public async Task GetCustomerAsync_CustomerNotFound_ReturnsNull()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        var customer = await CreateProvider(handler).GetCustomerAsync(42);

        Assert.Null(customer);
    }

    [Fact]
    public async Task GetCustomerAsync_ServerError_Throws()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateProvider(handler).GetCustomerAsync(1));
    }
}
