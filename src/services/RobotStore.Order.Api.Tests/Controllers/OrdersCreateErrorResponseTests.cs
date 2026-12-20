using System.Net;
using System.Text;
using System.Text.Json;

using RobotStore.Order.Api.Tests.Security;

namespace RobotStore.Order.Api.Tests.Controllers;

/// <summary>Verifies the error responses of POST /api/orders through the real HTTP pipeline.</summary>
public class OrdersCreateErrorResponseTests
{
    // TODO: Move to system tests

    private static StringContent OrderRequest() =>
        new("""{"customerId":7,"items":[{"productId":1,"quantity":1}]}""", Encoding.UTF8, "application/json");

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    [Fact]
    public async Task Create_CustomerNotFound_ReturnsBadRequestWithInvalidOrderErrorCode()
    {
        using var factory = new OrderApiFactory();
        factory.RobotStoreApiHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = factory.CreateClientWithToken(TestTokens.Create([TestTokens.AccessRole]));

        var response = await client.PostAsync("/api/orders", OrderRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal("InvalidOrder", problem.GetProperty("errorCode").GetString());
        Assert.Equal("Customer 7 was not found.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Create_CustomerServiceFails_ReturnsBadGatewayWithDownstreamServiceFailureErrorCode()
    {
        using var factory = new OrderApiFactory();
        factory.RobotStoreApiHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = factory.CreateClientWithToken(TestTokens.Create([TestTokens.AccessRole]));

        var response = await client.PostAsync("/api/orders", OrderRequest());

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal("DownstreamServiceFailure", problem.GetProperty("errorCode").GetString());
    }
}
