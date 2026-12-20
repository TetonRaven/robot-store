using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Moq;

using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Tests.Security;

public class AuthorizationTests
{
    private const string CustomerJson = """{"id":7,"firstName":"Ada","lastName":"Lovelace","email":"ada@example.com"}""";

    private static HttpRequestMessage CreateRequest(string method, string path) =>
        new(new HttpMethod(method), path)
        {
            Content = method == "POST"
                ? new StringContent("""{"customerId":7,"items":[{"productId":1,"quantity":1}]}""", Encoding.UTF8, "application/json")
                : null
        };

    [Theory]
    [InlineData("GET", "/api/orders")]
    [InlineData("GET", "/api/orders/1")]
    [InlineData("POST", "/api/orders")]
    [InlineData("DELETE", "/api/orders/1")]
    public async Task Endpoint_MissingToken_ReturnsUnauthorized(string method, string path)
    {
        using var factory = new OrderApiFactory();

        var response = await factory.CreateClient().SendAsync(CreateRequest(method, path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public static TheoryData<string, string> InvalidTokens => new()
    {
        { "malformed", "not-a-jwt" },
        { "untrusted signing key", TestTokens.Create([TestTokens.AccessRole], signingKey: TestTokens.UntrustedSigningKey) },
        { "other tenant", TestTokens.Create([TestTokens.AccessRole], issuer: TestTokens.IssuerFor(TestTokens.OtherTenantId)) },
        { "other audience", TestTokens.Create([TestTokens.AccessRole], audience: "33333333-3333-3333-3333-333333333333") },
        { "expired", TestTokens.Create([TestTokens.AccessRole], expires: DateTime.UtcNow.AddMinutes(-10)) }
    };

    [Theory]
    [MemberData(nameof(InvalidTokens))]
    public async Task Endpoint_InvalidToken_ReturnsUnauthorized(string reason, string token)
    {
        using var factory = new OrderApiFactory();

        var response = await factory.CreateClientWithToken(token).DeleteAsync("/api/orders/1");

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"Expected 401 for {reason} token, got {(int)response.StatusCode}.");
        factory.OrderRepository.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Some.Other.Role")]
    public async Task Endpoint_ValidTokenWithoutAccessRole_ReturnsForbidden(string? role)
    {
        using var factory = new OrderApiFactory();
        string[] roles = role is null ? [] : [role];

        var response = await factory.CreateClientWithToken(TestTokens.Create(roles)).DeleteAsync("/api/orders/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        factory.OrderRepository.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Endpoint_ValidTokenWithAccessRole_IsAuthorized()
    {
        using var factory = new OrderApiFactory();
        factory.OrderRepository.Setup(r => r.GetAllAsync()).ReturnsAsync([]);

        var response = await factory.CreateClientWithToken(TestTokens.Create([TestTokens.AccessRole])).GetAsync("/api/orders");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CustomerProvider_CallsRobotStoreApiWithManagedIdentityToken()
    {
        using var factory = new OrderApiFactory();
        factory.RobotStoreApiHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(CustomerJson, Encoding.UTF8, "application/json")
        });
        using var scope = factory.Services.CreateScope();

        await scope.ServiceProvider.GetRequiredService<ICustomerProvider>().GetCustomerAsync(7);

        var authorization = factory.RobotStoreApiHandler.Request?.Headers.Authorization;
        Assert.Equal("Bearer", authorization?.Scheme);
        Assert.Equal("managed-identity-token", authorization?.Parameter);
        Assert.Equal([OrderApiFactory.RobotStoreApiScope], Assert.Single(factory.Credential.RequestedScopes));
    }

    [Fact]
    public async Task ProductProvider_CallsRobotStoreApiWithManagedIdentityToken()
    {
        using var factory = new OrderApiFactory();
        factory.RobotStoreApiHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("[]", Encoding.UTF8, "application/json")
        });
        using var scope = factory.Services.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IProductProvider>().GetProductsAsync([1]);

        var authorization = factory.RobotStoreApiHandler.Request?.Headers.Authorization;
        Assert.Equal("Bearer", authorization?.Scheme);
        Assert.Equal("managed-identity-token", authorization?.Parameter);
        Assert.Equal([OrderApiFactory.RobotStoreApiScope], Assert.Single(factory.Credential.RequestedScopes));
    }

    [Fact]
    public async Task InventoryProvider_CallsRobotStoreApiWithManagedIdentityToken()
    {
        using var factory = new OrderApiFactory();
        factory.RobotStoreApiHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        using var scope = factory.Services.CreateScope();

        await scope.ServiceProvider.GetRequiredService<IInventoryProvider>().ReserveAsync(1, [new Api.Domain.ProductQuantity(1, 1)]);

        var authorization = factory.RobotStoreApiHandler.Request?.Headers.Authorization;
        Assert.Equal("Bearer", authorization?.Scheme);
        Assert.Equal("managed-identity-token", authorization?.Parameter);
        Assert.Equal([OrderApiFactory.RobotStoreApiScope], Assert.Single(factory.Credential.RequestedScopes));
    }

    [Fact]
    public void Startup_AuthenticationNotConfiguredOutsideLocal_Fails()
    {
        using var factory = new OrderApiFactory("Production", settings: new Dictionary<string, string?>());

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("Authentication:TenantId", exception.Message);
    }

    [Fact]
    public void Startup_RobotStoreApiScopeNotConfiguredOutsideLocal_Fails()
    {
        using var factory = new OrderApiFactory("Production", settings: new Dictionary<string, string?>
        {
            ["Authentication:TenantId"] = TestTokens.TenantId,
            ["Authentication:Audience"] = TestTokens.Audience
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("RobotStoreApi:Scope", exception.Message);
    }
}
