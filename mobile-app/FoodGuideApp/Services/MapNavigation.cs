using System.Diagnostics;

namespace FoodGuideApp.Services;

internal static class MapNavigation
{
    public static async void OpenExternalLink(object? sender, WebNavigatingEventArgs e)
    {
        // MAUI loads inline HTML from file:///android_asset/ on Android and
        // uses the virtual https://appdir/ base for inline HTML on Windows.
        if (!Uri.TryCreate(e.Url, UriKind.Absolute, out var url) ||
            url.Scheme is not ("http" or "https") ||
            (OperatingSystem.IsWindows() && url.Host == "appdir"))
            return;

        e.Cancel = true;
        try
        {
            await Browser.Default.OpenAsync(url, BrowserLaunchMode.External);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[MAP LINK] {ex.Message}");
        }
    }
}
