using System.Net;
using System.Text;
using Moq;

using RobotStore.Api.Domain.Customer;
using RobotStore.Api.Domain.Product;

namespace RobotStore.Api.Tests.Security;

public class AuthorizationTests
{
    private static readonly Customer Ada = new() { Id = 7, FirstName = "Ada", LastName = "Lovelace", Email = "ada@example.com" };

    private static HttpRequestMessage CreateRequest(string method, string path) =>
        new(new HttpMethod(method), path)
        {
            Content = method == "POST" ? new StringContent("{}", Encoding.UTF8, "application/json") : null
        };

    [Theory]
    [InlineData("GET", "/api/customers")]
    [InlineData("GET", "/api/customers/7")]
    [InlineData("GET", "/api/orders/5")]
    [InlineData("POST", "/api/orders")]
    public async Task ProtectedEndpoint_MissingToken_ReturnsUnauthorized(string method, string path)
    {
        using var factory = new ApiFactory();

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
    public async Task ProtectedEndpoint_InvalidToken_ReturnsUnauthorized(string reason, string token)
    {
        using var factory = new ApiFactory();
        factory.CustomerRepository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Ada);

        var response = await factory.CreateClientWithToken(token).GetAsync("/api/customers/7");

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"Expected 401 for {reason} token, got {(int)response.StatusCode}.");
        factory.CustomerRepository.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Some.Other.Role")]
    public async Task ProtectedEndpoint_ValidTokenWithoutAccessRole_ReturnsForbidden(string? role)
    {
        using var factory = new ApiFactory();
        factory.CustomerRepository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Ada);
        string[] roles = role is null ? [] : [role];

        var response = await factory.CreateClientWithToken(TestTokens.Create(roles)).GetAsync("/api/customers/7");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        factory.CustomerRepository.Verify(r => r.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task OrderEndpoint_ValidTokenWithoutAccessRole_ReturnsForbiddenWithoutCallingOrderApi()
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClientWithToken(TestTokens.Create([])).SendAsync(CreateRequest("POST", "/api/orders"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(factory.OrderApiHandler.Request);
    }

    [Fact]
    public async Task ProtectedEndpoint_ValidTokenWithAccessRole_ReturnsOk()
    {
        using var factory = new ApiFactory();
        factory.CustomerRepository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Ada);

        var response = await factory.CreateClientWithToken(TestTokens.Create([TestTokens.AccessRole])).GetAsync("/api/customers/7");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ProductCatalog_MissingToken_ReturnsOk()
    {
        using var factory = new ApiFactory();
        factory.AddProducts(new Product { Id = 1, Name = "Rover", Price = 10m });

        var response = await factory.CreateClient().GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Rover", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task CreateOrder_Authorized_CallsOrderApiWithManagedIdentityToken()
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClientWithToken(TestTokens.Create([TestTokens.AccessRole]))
            .SendAsync(CreateRequest("POST", "/api/orders"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var authorization = factory.OrderApiHandler.Request?.Headers.Authorization;
        Assert.Equal("Bearer", authorization?.Scheme);
        Assert.Equal("managed-identity-token", authorization?.Parameter);
        Assert.Equal([ApiFactory.OrderApiScope], Assert.Single(factory.Credential.RequestedScopes));
    }

    [Fact]
    public void Startup_AuthenticationNotConfiguredOutsideLocal_Fails()
    {
        using var factory = new ApiFactory("Production", settings: new Dictionary<string, string?>());

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("Authentication:TenantId", exception.Message);
    }

    [Fact]
    public void Startup_OrderApiScopeNotConfiguredOutsideLocal_Fails()
    {
        using var factory = new ApiFactory("Production", settings: new Dictionary<string, string?>
        {
            ["Authentication:TenantId"] = TestTokens.TenantId,
            ["Authentication:Audience"] = TestTokens.Audience
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("OrderApi:Scope", exception.Message);
    }

    [Fact]
    public async Task Local_AuthenticationNotConfigured_AllowsRequestsWithoutToken()
    {
        using var factory = new ApiFactory("Local", settings: new Dictionary<string, string?>
        {
            ["Authentication:TenantId"] = "",
            ["Authentication:Audience"] = "",
            ["OrderApi:Scope"] = ""
        });
        factory.CustomerRepository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(Ada);

        var response = await factory.CreateClient().GetAsync("/api/customers/7");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
