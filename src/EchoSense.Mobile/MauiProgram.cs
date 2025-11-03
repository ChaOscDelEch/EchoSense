using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using Plugin.Maui.Audio;
using EchoSense.Mobile.Services;
using EchoSense.Mobile.ViewModels;
using EchoSense.Mobile.Views;

namespace EchoSense.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Services
        builder.Services.AddSingleton(AudioManager.Current);
        builder.Services.AddSingleton<IApiService, ApiService>();
        builder.Services.AddSingleton<IAuthService, AuthService>();
        builder.Services.AddSingleton<ILocationService, LocationService>();
        builder.Services.AddTransient<IAudioRecordingService, AudioRecordingService>();

        // ViewModels
        builder.Services.AddTransient<MainPageViewModel>();
        builder.Services.AddTransient<RecordingPageViewModel>();
        builder.Services.AddTransient<ReportsPageViewModel>();
        builder.Services.AddTransient<ConsentPageViewModel>();

        // Pages
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<RecordingPage>();
        builder.Services.AddTransient<ReportsPage>();
        builder.Services.AddTransient<ConsentPage>();

        // HTTP Client
        builder.Services.AddHttpClient("EchoSenseAPI", client =>
        {
            client.BaseAddress = new Uri("https://localhost:7001"); // API base URL
            client.Timeout = TimeSpan.FromMinutes(5);
        });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}