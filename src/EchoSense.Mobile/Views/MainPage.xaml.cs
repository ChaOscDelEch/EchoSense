namespace EchoSense.Mobile.Views;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    private async void OnRecordClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//RecordingPage");
    }

    private async void OnViewReportsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//ReportsPage");
    }
}