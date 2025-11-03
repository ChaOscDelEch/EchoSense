using System.ComponentModel;

namespace EchoSense.Mobile.ViewModels;

public class ReportsPageViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isLoading = false;
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            _isLoading = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(NoReports));
        }
    }

    public bool NoReports => !IsLoading && Reports.Count == 0;

    public List<object> Reports { get; set; } = new();

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}