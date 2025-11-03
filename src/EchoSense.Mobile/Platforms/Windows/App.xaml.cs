using Microsoft.UI.Xaml;

namespace EchoSense.Mobile.Platforms.Windows;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        // InitializeComponent is not needed for MAUI apps
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}