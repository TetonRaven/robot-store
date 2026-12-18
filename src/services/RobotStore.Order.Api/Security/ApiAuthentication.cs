using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace RobotStore.Order.Api.Security;

public static class ApiAuthentication
{
    /// <summary>
    /// Entra ID app role, defined on this API's app registration, that an identity must be
    /// explicitly assigned to call any endpoint not marked [AllowAnonymous].
    /// </summary>
    public const string AccessRole = "Api.Access";

    /// <summary>
    /// Configures Entra ID bearer token authentication and requires <see cref="AccessRole"/>
    /// for every endpoint by default. Returns false only in the Local environment when no
    /// identity provider is configured, in which case endpoints are not protected, or when EF Core
    /// tooling (such as migration bundles) builds the host without serving requests.
    /// </summary>
    public static bool AddApiAuthentication(this WebApplicationBuilder builder)
    {
        var tenantId = builder.Configuration["Authentication:TenantId"];
        var audience = builder.Configuration["Authentication:Audience"];

        if (string.IsNullOrWhiteSpace(tenantId) || string.IsNullOrWhiteSpace(audience))
        {
            if (!builder.Environment.IsEnvironment("Local") && !EF.IsDesignTime)
            {
                throw new InvalidOperationException(
                    "Authentication:TenantId and Authentication:Audience must be configured.");
            }

            builder.Services.AddAuthentication();
            builder.Services.AddAuthorization();
            return false;
        }

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Tenant-specific v2.0 authority: only tokens issued by this tenant are accepted.
                options.Authority = $"https://login.microsoftonline.com/{tenantId}/v2.0";
                options.Audience = audience;
                options.MapInboundClaims = false;
                options.TokenValidationParameters.RoleClaimType = "roles";
            });

        var policy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
            .RequireAuthenticatedUser()
            .RequireRole(AccessRole)
            .Build();
            
        builder.Services.AddAuthorizationBuilder()
            .SetDefaultPolicy(policy)
            .SetFallbackPolicy(policy);

        return true;
    }
}
