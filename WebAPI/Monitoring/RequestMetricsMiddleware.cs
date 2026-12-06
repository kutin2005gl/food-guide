using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;

namespace WebAPI.Monitoring;

// Times every /api/* request and records it by route template, never by the raw path (no ids).
public sealed partial class RequestMetricsMiddleware(
    RequestDelegate next, RequestMetricsStore metrics, ErrorLogStore errors)
{
    public const string UnmatchedRoute = "(không khớp route)";

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;
        // The monitoring page polls these endpoints itself: leave them out of the numbers.
        if (!path.StartsWithSegments("/api") || path.StartsWithSegments("/api/monitoring", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        var started = Stopwatch.GetTimestamp();
        var status = 0;
        try
        {
            await next(context);
            status = context.Response.StatusCode;
        }
        catch (Exception ex)
        {
            status = StatusCodes.Status500InternalServerError;
            errors.Add(ErrorLogStore.ErrorLevel, $"{context.Request.Method} {RouteOf(context)}",
                $"{ex.GetType().Name}: {ex.Message}");
            throw;
        }
        finally
        {
            var route = RouteOf(context);
            metrics.Record(context.Request.Method, route, status, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            if (status >= 500 && context.Response.StatusCode >= 500)
                errors.Add(ErrorLogStore.ErrorLevel, $"{context.Request.Method} {route}", $"Máy chủ trả HTTP {status}");
        }
    }

    // "api/Poi/{id:int}" becomes "/api/Poi/{id}".
    public static string RouteOf(HttpContext context)
    {
        var raw = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        return string.IsNullOrEmpty(raw) ? UnmatchedRoute : "/" + Constraint().Replace(raw.TrimStart('/'), "{$1}");
    }

    [GeneratedRegex(@"\{\*?(\w+)[^}]*\}")]
    private static partial Regex Constraint();
}
