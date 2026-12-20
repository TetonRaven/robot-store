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
}
