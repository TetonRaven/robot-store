using System.Net;

using RobotStore.Api.Domain.Product;

namespace RobotStore.Api.Tests.Security;

public class RateLimitingTests
{
    private static ApiFactory CreateFactory(int permitLimit) => new(settings: new Dictionary<string, string?>
    {
        ["Authentication:TenantId"] = TestTokens.TenantId,
        ["Authentication:Audience"] = TestTokens.Audience,
        ["OrderApi:Scope"] = ApiFactory.OrderApiScope,
        ["RateLimiting:Anonymous:PermitLimit"] = permitLimit.ToString(),
        ["RateLimiting:Anonymous:WindowSeconds"] = "3600"
    });

    [Fact]
    public async Task ProductCatalog_AnonymousRequestsExceedLimit_ReturnsTooManyRequests()
    {
        using var factory = CreateFactory(permitLimit: 2);
        factory.AddProducts(new Product { Id = 1, Name = "Rover", Price = 10m });
        var client = factory.CreateClient();

        var first = await client.GetAsync("/api/products");
        var second = await client.GetAsync("/api/products");
        var third = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    [Fact]
    public async Task ProductCatalog_CallerWithoutAccessRole_IsRateLimited()
    {
        using var factory = CreateFactory(permitLimit: 1);
        factory.AddProducts(new Product { Id = 1, Name = "Rover", Price = 10m });
        var client = factory.CreateClientWithToken(TestTokens.Create([]));

        var first = await client.GetAsync("/api/products");
        var second = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
    }

    [Fact]
    public async Task ProductCatalog_CallerWithAccessRole_IsNotRateLimited()
    {
        using var factory = CreateFactory(permitLimit: 1);
        factory.AddProducts(new Product { Id = 1, Name = "Rover", Price = 10m });
        var client = factory.CreateClientWithToken(TestTokens.Create([TestTokens.AccessRole]));

        var responses = new[]
        {
            await client.GetAsync("/api/products"),
            await client.GetAsync("/api/products"),
            await client.GetAsync("/api/products")
        };

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
    }

    [Fact]
    public async Task ProductCatalog_LimitDisabledInLocal_IsNotRateLimited()
    {
        using var factory = new ApiFactory("Local", settings: new Dictionary<string, string?>
        {
            // Blank values override any developer settings in appsettings.Local.json.
            ["Authentication:TenantId"] = "",
            ["Authentication:Audience"] = "",
            ["OrderApi:Scope"] = "",
            ["RateLimiting:Anonymous:Enabled"] = "false",
            ["RateLimiting:Anonymous:PermitLimit"] = "1"
        });
        factory.AddProducts(new Product { Id = 1, Name = "Rover", Price = 10m });
        var client = factory.CreateClient();

        var first = await client.GetAsync("/api/products");
        var second = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
    }

    [Fact]
    public void Startup_LimitDisabledOutsideLocal_Fails()
    {
        using var factory = new ApiFactory("Production", settings: new Dictionary<string, string?>
        {
            ["Authentication:TenantId"] = TestTokens.TenantId,
            ["Authentication:Audience"] = TestTokens.Audience,
            ["OrderApi:Scope"] = ApiFactory.OrderApiScope,
            ["RateLimiting:Anonymous:Enabled"] = "false"
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains("RateLimiting:Anonymous:Enabled", exception.Message);
    }
}
