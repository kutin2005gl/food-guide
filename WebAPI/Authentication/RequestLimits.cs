using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace WebAPI.Authentication;

internal static class RequestLimits
{
    public const string Login = "login";
    public const string Analytics = "analytics-events";
    public const string Usage = "usage-events";

    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class PolicyAttribute(string name) : Attribute
    {
        public string Name { get; } = name;
    }

    // Limits come from the "RequestLimits" config section so test hosts can raise them.
    public static void Configure(RateLimiterOptions options, IConfiguration configuration)
    {
        var section = configuration.GetSection("RequestLimits");
        var loginPerSource = section.GetValue("LoginPerSourcePerMinute", 10);
        var loginTotal = section.GetValue("LoginTotalPerMinute", 120);
        var eventsPerSource = section.GetValue("EventsPerSourcePerMinute", 60);
        var eventsTotal = section.GetValue("EventsTotalPerMinute", 600);

        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        // Apply the per-source limit first so rejected requests don't spend the shared budget.
        options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
            PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var policy = context.GetEndpoint()?.Metadata.GetMetadata<PolicyAttribute>();
                return policy is null
                    ? RateLimitPartition.GetNoLimiter("unmetered")
                    : FixedWindow($"{policy.Name}:{context.Connection.RemoteIpAddress}", policy.Name == Login ? loginPerSource : eventsPerSource);
            }),
            PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var policy = context.GetEndpoint()?.Metadata.GetMetadata<PolicyAttribute>();
                return policy is null
                    ? RateLimitPartition.GetNoLimiter("unmetered")
                    : FixedWindow(policy.Name, policy.Name == Login ? loginTotal : eventsTotal);
            }));
    }

    private static RateLimitPartition<string> FixedWindow(string partition, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(partition, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
}
