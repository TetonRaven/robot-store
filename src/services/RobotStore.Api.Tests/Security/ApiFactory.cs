using System.Net;
using System.Net.Http.Headers;
using Azure.Core;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Moq;

using RobotStore.Api.Clients;
using RobotStore.Api.Data;
using RobotStore.Api.Domain.Product;

namespace RobotStore.Api.Tests.Security;

/// <summary>
/// Hosts the real API pipeline. Only Entra ID's signing keys, the database, and outbound
/// dependencies are substituted; token validation rules and authorization policies are unchanged.
/// </summary>
internal sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string OrderApiScope = "api://order-api-test/.default";

    private readonly string _environment;
    private readonly IReadOnlyDictionary<string, string?> _settings;
    private readonly string _databaseName = Guid.NewGuid().ToString();

    public ApiFactory(string environment = "Testing", IReadOnlyDictionary<string, string?>? settings = null)
    {
        _environment = environment;
        _settings = settings ?? new Dictionary<string, string?>
        {
            ["Authentication:TenantId"] = TestTokens.TenantId,
            ["Authentication:Audience"] = TestTokens.Audience,
            ["OrderApi:Scope"] = OrderApiScope
        };
    }

    public Mock<ICustomerRepository> CustomerRepository { get; } = new();

    public StubCredential Credential { get; } = new("managed-identity-token");

    public StubHandler OrderApiHandler { get; } = new(_ => new HttpResponseMessage(HttpStatusCode.Created));

    public HttpClient CreateClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public void AddProducts(params Product[] products)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<RobotStoreContext>();
        context.Products.AddRange(products);
        context.SaveChanges();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);

        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
            {
                var configuration = new OpenIdConnectConfiguration { Issuer = TestTokens.Issuer };
                configuration.SigningKeys.Add(TestTokens.SigningKey);
                options.Configuration = configuration;
            });

            services.RemoveAll<DbContextOptions<RobotStoreContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<RobotStoreContext>>();
            services.AddDbContext<RobotStoreContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddSingleton(CustomerRepository.Object);
            services.AddSingleton<TokenCredential>(Credential);
            services.AddHttpClient<OrderApiClient>().ConfigurePrimaryHttpMessageHandler(() => OrderApiHandler);
        });
    }
}

internal sealed class StubCredential(string token) : TokenCredential
{
    public List<string[]> RequestedScopes { get; } = [];

    public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
    {
        RequestedScopes.Add(requestContext.Scopes);
        return new AccessToken(token, DateTimeOffset.UtcNow.AddHours(1));
    }

    public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
        ValueTask.FromResult(GetToken(requestContext, cancellationToken));
}

internal sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public HttpRequestMessage? Request { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Request = request;
        return Task.FromResult(respond(request));
    }
}
