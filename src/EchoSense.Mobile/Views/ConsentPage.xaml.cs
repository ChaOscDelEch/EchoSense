using EchoSense.Mobile.ViewModels;

namespace EchoSense.Mobile.Views;

public partial class ConsentPage : ContentPage
{
    public ConsentPage(ConsentPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}