using System.Reflection;

namespace FoodGuideApp.Services;

public static class AppConfig
{
    public static string BaseUrl { get; } = typeof(AppConfig).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(attribute => attribute.Key == "ApiBaseUrl")?.Value?.TrimEnd('/')
        ?? throw new InvalidOperationException("Missing ApiBaseUrl assembly metadata.");

    public const string GuestSessionHeader = "X-Guest-Session-Id";
}
