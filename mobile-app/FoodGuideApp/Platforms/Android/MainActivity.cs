using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace FoodGuideApp
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    // Deep link foodguide://poi/{id}. Khai báo bằng attribute để tên activity luôn khớp class được sinh ra.
    [IntentFilter(
        new[] { Intent.ActionView },
        Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
        DataScheme = "foodguide",
        DataHost = "poi")]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            HandleLink(Intent);
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            HandleLink(intent);
        }

        private static void HandleLink(Intent? intent)
        {
            var data = intent?.Data?.ToString();
            if (intent?.Action == Intent.ActionView &&
                Uri.TryCreate(data, UriKind.Absolute, out var uri))
            {
                App.DispatchLink(uri);
            }
        }
    }
}
