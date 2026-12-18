using System.Net.Http.Headers;
using Azure.Core;
using Azure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace RobotStore.Order.Api.Security;

public static class ServiceAuthentication
{
    /// <summary>
    /// Authenticates the client's outgoing requests with an Entra ID access token for the scope
    /// in <paramref name="scopeConfigurationKey"/>, acquired through this app's managed identity.
    /// In the Local environment the developer's credentials are used instead, and the scope may be
    /// omitted to call a local service that has authentication disabled.
    /// </summary>
    public static IHttpClientBuilder AddServiceAuthentication(
        this IHttpClientBuilder clientBuilder,
        WebApplicationBuilder builder,
        string scopeConfigurationKey)
    {
        var isLocal = builder.Environment.IsEnvironment("Local");
        var scope = builder.Configuration[scopeConfigurationKey];

        if (string.IsNullOrWhiteSpace(scope))
        {
            return isLocal || EF.IsDesignTime
                ? clientBuilder
                : throw new InvalidOperationException($"{scopeConfigurationKey} is not configured.");
        }

        clientBuilder.Services.TryAddSingleton<TokenCredential>(_ => isLocal
            ? new DefaultAzureCredential()
            : new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned));

        return clientBuilder.AddHttpMessageHandler(services =>
            new AccessTokenHandler(services.GetRequiredService<TokenCredential>(), scope));
    }
}

/// <summary>Adds a bearer token for <paramref name="scope"/> to each outgoing request.</summary>
public sealed class AccessTokenHandler(TokenCredential credential, string scope) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await credential.GetTokenAsync(new TokenRequestContext([scope]), cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        return await base.SendAsync(request, cancellationToken);
    }
}
