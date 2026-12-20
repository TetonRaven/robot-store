using System.Net;
using System.Net.Http.Headers;
using Azure.Core;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Moq;

using RobotStore.Order.Api.Data;
using RobotStore.Order.Api.Providers;

namespace RobotStore.Order.Api.Tests.Security;

/// <summary>
/// Hosts the real API pipeline. Only Entra ID's signing keys, the repository, and outbound
/// dependencies are substituted; token validation rules and authorization policies are unchanged.
/// </summary>
internal sealed class OrderApiFactory : WebApplicationFactory<Program>
{
    public const string RobotStoreApiScope = "api://robot-store-api-test/.default";

    private readonly string _environment;
    private readonly IReadOnlyDictionary<string, string?> _settings;

    public OrderApiFactory(string environment = "Testing", IReadOnlyDictionary<string, string?>? settings = null)
    {
        _environment = environment;
        _settings = settings ?? new Dictionary<string, string?>
        {
            ["Authentication:TenantId"] = TestTokens.TenantId,
            ["Authentication:Audience"] = TestTokens.Audience,
            ["RobotStoreApi:Scope"] = RobotStoreApiScope
        };
    }

    public Mock<IOrderRepository> OrderRepository { get; } = new();

    public StubCredential Credential { get; } = new("managed-identity-token");

    public StubHandler RobotStoreApiHandler { get; set; } = new(_ => new HttpResponseMessage(HttpStatusCode.OK));

    public HttpClient CreateClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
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

            services.AddSingleton(OrderRepository.Object);
            services.AddSingleton<TokenCredential>(Credential);
            services.AddHttpClient<ICustomerProvider, ExternalCustomerProvider>()
                .ConfigurePrimaryHttpMessageHandler(() => RobotStoreApiHandler);
            services.AddHttpClient<IProductProvider, ExternalProductProvider>()
                .ConfigurePrimaryHttpMessageHandler(() => RobotStoreApiHandler);
            services.AddHttpClient<IInventoryProvider, ExternalInventoryProvider>()
                .ConfigurePrimaryHttpMessageHandler(() => RobotStoreApiHandler);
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
