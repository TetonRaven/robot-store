using System.Threading.RateLimiting;

namespace RobotStore.Api.Security;

public static class AnonymousRateLimiting
{
    /// <summary>Rate limiting policy for endpoints that allow anonymous access.</summary>
    public const string PolicyName = "Anonymous";

    /// <summary>
    /// Limits requests per client IP address using a fixed window. Callers holding
    /// <see cref="ApiAuthentication.AccessRole"/> (developers and services) are not limited.
    /// In the Local environment only, <c>RateLimiting:Anonymous:Enabled</c> can turn the limit off,
    /// because services calling without a token can't be told apart from anonymous callers.
    /// </summary>
    public static void AddAnonymousRateLimiting(this WebApplicationBuilder builder)
    {
        var enabled = builder.Configuration.GetValue("RateLimiting:Anonymous:Enabled", true);
        if (!enabled && !builder.Environment.IsEnvironment("Local"))
        {
            throw new InvalidOperationException(
                "RateLimiting:Anonymous:Enabled can only be false in the Local environment.");
        }

        var permitLimit = builder.Configuration.GetValue("RateLimiting:Anonymous:PermitLimit", 100);
        var window = TimeSpan.FromSeconds(builder.Configuration.GetValue("RateLimiting:Anonymous:WindowSeconds", 60));

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(PolicyName, httpContext =>
                !enabled || httpContext.User.IsInRole(ApiAuthentication.AccessRole)
                    ? RateLimitPartition.GetNoLimiter("unlimited")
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
