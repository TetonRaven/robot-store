using System.Threading.RateLimiting;

namespace RobotStore.Api.Security;

public static class AnonymousRateLimiting
{
    /// <summary>Rate limiting policy for endpoints that allow anonymous access.</summary>
    public const string PolicyName = "Anonymous";

    /// <summary>
    /// Limits requests per client IP address using a fixed window. Callers holding
    /// <see cref="ApiAuthentication.AccessRole"/> (developers and services) are not limited.
    /// </summary>
    public static void AddAnonymousRateLimiting(this WebApplicationBuilder builder)
    {
        var permitLimit = builder.Configuration.GetValue("RateLimiting:Anonymous:PermitLimit", 100);
        var window = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimiting:Anonymous:WindowSeconds", 60));

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(PolicyName, httpContext =>
                httpContext.User.IsInRole(ApiAuthentication.AccessRole)
                    ? RateLimitPartition.GetNoLimiter("authorized")
                    : RateLimitPartition.GetFixedWindowLimiter(
                        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = window,
                            QueueLimit = 0
                        }));
        });
    }
}
