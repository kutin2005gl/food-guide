using FoodGuideApp.Services;

namespace FoodGuideApp;

public partial class AppShell : Shell
{
    public AppShell(IServiceProvider services)
    {
        InitializeComponent();

        var tabs = new TabBar();
        tabs.Items.Add(new ShellContent
        {
            Route = "home",
            Icon = "home_tab.png",
            Content = services.GetRequiredService<MainPage>()
        });
        tabs.Items.Add(new ShellContent
        {
            Route = "pois",
            Icon = "poi_tab.png",
            ContentTemplate = new DataTemplate(typeof(PoiListPage))
        });
        tabs.Items.Add(new ShellContent
        {
            Route = "tours",
            Icon = "tour_tab.png",
            ContentTemplate = new DataTemplate(typeof(TourPage))
        });
        tabs.Items.Add(new ShellContent
        {
            Route = "settings",
            Icon = "settings_tab.png",
            ContentTemplate = new DataTemplate(typeof(SettingsPage))
        });
        Items.Add(tabs);
        RefreshTabTitles();
    }

    public void RefreshTabTitles()
    {
        foreach (var content in Items.SelectMany(item => item.Items).SelectMany(tab => tab.Items))
        {
            content.Title = content.Route switch
            {
                "home" => LanguageManager.Get("Bản đồ", "Map", "地图", "지도", "地図", "Carte"),
                "pois" => LanguageManager.Get("Quán ăn", "Places", "餐馆", "식당", "飲食店", "Restaurants"),
                "tours" => LanguageManager.Get("Tour", "Tours", "旅游", "투어", "ツアー", "Circuits"),
                "settings" => LanguageManager.Get("Cài đặt", "Settings", "设置", "설정", "設定", "Paramètres"),
                _ => content.Title
            };
        }
    }
}
