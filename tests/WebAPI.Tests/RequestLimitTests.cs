using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WebAPI.Controllers;
using Xunit;

namespace WebAPI.Tests;

public sealed class RequestLimitTests
{
    [Theory]
    [InlineData(typeof(AuthController), nameof(AuthController.Login), 10)]
    [InlineData(typeof(AnalyticsController), nameof(AnalyticsController.TrackEvent), 60)]
    [InlineData(typeof(UsageController), nameof(UsageController.TrackEvent), 60)]
    public async Task SensitiveRoutesHaveIndependentSourceBudgets(Type controller, string action, int limit)
    {
        await using var factory = new ApiFactory();
        var services = factory.Services;
        var options = services.GetRequiredService<IOptions<RateLimiterOptions>>().Value;
        var endpoint = Assert.Single(services.GetRequiredService<EndpointDataSource>().Endpoints, endpoint =>
            endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() is { } descriptor &&
            descriptor.ControllerTypeInfo.AsType() == controller && descriptor.ActionName == action);
        var context = new DefaultHttpContext();
        context.SetEndpoint(endpoint);
        Assert.Equal(StatusCodes.Status429TooManyRequests, options.RejectionStatusCode);
        var limiter = Assert.IsAssignableFrom<PartitionedRateLimiter<HttpContext>>(options.GlobalLimiter);

        context.Connection.RemoteIpAddress = IPAddress.Loopback;
        for (var index = 0; index < limit; index++)
        {
            using var permit = limiter.AttemptAcquire(context);
            Assert.True(permit.IsAcquired);
        }

        using var exhausted = limiter.AttemptAcquire(context);
        Assert.False(exhausted.IsAcquired);

        context.Connection.RemoteIpAddress = IPAddress.IPv6Loopback;
        using var otherSource = limiter.AttemptAcquire(context);
        Assert.True(otherSource.IsAcquired);
    }
}
