using System.Threading.RateLimiting;
using Baken.Api.Security;

namespace Baken.Api.Hosting;

/// <summary>Limits how often one caller can knock on the door.</summary>
public static class RateLimiting
{
    /// <summary>For the questionnaire page, which anyone on the internet can reach.</summary>
    public const string AnonymousPolicy = "anonymous";

    private const int AnonymousRequestsPerMinute = 30;
    private const int UserRequestsPerMinute = 300;

    public static IServiceCollection AddCallerRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(PerUser);
            options.AddPolicy(AnonymousPolicy, PerAddress);
        });

    /// <summary>One busy or broken client shouldn't slow down everybody else.</summary>
    private static RateLimitPartition<string> PerUser(HttpContext context) =>
        context.User.FindObjectId() is { } userId
            ? FixedWindow($"{context.User.FindTenantId()}/{userId}", UserRequestsPerMinute)
            : RateLimitPartition.GetNoLimiter("not-signed-in");

    private static RateLimitPartition<string> PerAddress(HttpContext context) =>
        FixedWindow(context.Connection.RemoteIpAddress?.ToString() ?? "unknown", AnonymousRequestsPerMinute);

    private static RateLimitPartition<string> FixedWindow(string key, int requestsPerMinute) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = requestsPerMinute,
            Window = TimeSpan.FromMinutes(1),
        });
}
