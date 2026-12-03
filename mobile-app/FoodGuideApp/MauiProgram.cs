using Microsoft.Extensions.Logging;
using FoodGuideApp.Services;
using ZXing.Net.Maui.Controls;

namespace FoodGuideApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseBarcodeReader()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

#if ANDROID
            builder.Services.AddSingleton<IAudioFocusService, AndroidAudioFocusService>();
            builder.Services.AddSingleton<AndroidForegroundTrackingService>();
            builder.Services.AddSingleton<IForegroundTrackingService>(services =>
                services.GetRequiredService<AndroidForegroundTrackingService>());
#elif IOS
            builder.Services.AddSingleton<IAudioFocusService, IosAudioFocusService>();
            builder.Services.AddSingleton<IForegroundTrackingService, IosLocationTrackingService>();
#else
            builder.Services.AddSingleton<IAudioFocusService, NullAudioFocusService>();
            builder.Services.AddSingleton<IForegroundTrackingService, NullForegroundTrackingService>();
#endif

            builder.Services.AddSingleton<NarrationPlaybackService>();
            builder.Services.AddSingleton<AppShell>();
            builder.Services.AddSingleton<MainPage>();

            builder.Services.AddTransient<QrScannerPage>();
            builder.Services.AddSingleton<PoiService>();
            builder.Services.AddSingleton<TourApiService>();
            builder.Services.AddSingleton<UsageTrackingService>();

            return builder.Build();
        }
    }
}
