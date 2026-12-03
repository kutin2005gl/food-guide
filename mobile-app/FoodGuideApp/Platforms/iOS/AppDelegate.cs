using Foundation;
using UIKit;

namespace FoodGuideApp
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        public override bool OpenUrl(UIApplication application, NSUrl url, NSDictionary options)
        {
            if (Uri.TryCreate(url.AbsoluteString, UriKind.Absolute, out var uri) &&
                uri.Scheme == "foodguide" && uri.Host == "poi")
            {
                App.DispatchLink(uri);
                return true;
            }

            return base.OpenUrl(application, url, options);
        }
    }
}
