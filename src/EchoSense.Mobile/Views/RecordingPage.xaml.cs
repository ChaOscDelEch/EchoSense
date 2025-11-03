using EchoSense.Mobile.ViewModels;

namespace EchoSense.Mobile.Views;

public partial class RecordingPage : ContentPage
{
    public RecordingPage(RecordingPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}