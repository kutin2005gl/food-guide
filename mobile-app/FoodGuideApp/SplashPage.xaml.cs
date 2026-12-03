namespace FoodGuideApp;

public partial class SplashPage : ContentPage
{
    public SplashPage()
    {
        InitializeComponent();
        splashVersion.Text = $"v{AppInfo.Current.VersionString}";
    }
}
