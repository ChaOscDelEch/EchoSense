using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using EchoSense.Mobile.Services;
using EchoSense.Shared.DTOs;
using EchoSense.Shared.Models;

namespace EchoSense.Mobile.ViewModels;

public class RecordingPageViewModel : INotifyPropertyChanged
{
    private readonly IAudioRecordingService _audioService;
    private readonly IApiService _apiService;
    private readonly ILocationService _locationService;

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isRecording;
    public bool IsRecording
    {
        get => _isRecording;
        set => SetProperty(ref _isRecording, value);
    }

    private bool _isProcessing;
    public bool IsProcessing
    {
        get => _isProcessing;
        set => SetProperty(ref _isProcessing, value);
    }

    private string _recordingDuration = "00:00";
    public string RecordingDuration
    {
        get => _recordingDuration;
        set => SetProperty(ref _recordingDuration, value);
    }

    private double _volumeLevel;
    public double VolumeLevel
    {
        get => _volumeLevel;
        set => SetProperty(ref _volumeLevel, value);
    }

    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    private string _description = string.Empty;
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    private NoiseCategory _selectedCategory = NoiseCategory.Other;
    public NoiseCategory SelectedCategory
    {
        get => _selectedCategory;
        set => SetProperty(ref _selectedCategory, value);
    }

    private string _location = "Getting location...";
    public string Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }

    private double? _latitude;
    private double? _longitude;

    private string _statusMessage = "Ready to record";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private string? _recordedFilePath;

    public ICommand StartRecordingCommand { get; }
    public ICommand StopRecordingCommand { get; }
    public ICommand SubmitReportCommand { get; }
    public ICommand RefreshLocationCommand { get; }

    public List<NoiseCategory> NoiseCategories { get; } = Enum.GetValues<NoiseCategory>().ToList();

    public RecordingPageViewModel(IAudioRecordingService audioService, IApiService apiService, ILocationService locationService)
    {
        _audioService = audioService;
        _apiService = apiService;
        _locationService = locationService;

        StartRecordingCommand = new Command(async () => await StartRecordingAsync(), CanStartRecording);
        StopRecordingCommand = new Command(async () => await StopRecordingAsync(), CanStopRecording);
        SubmitReportCommand = new Command(async () => await SubmitReportAsync(), CanSubmitReport);
        RefreshLocationCommand = new Command(async () => await RefreshLocationAsync());

        _audioService.RecordingProgress += OnRecordingProgress;
        _audioService.RecordingCompleted += OnRecordingCompleted;

        _ = Task.Run(RefreshLocationAsync);
    }

    private bool CanStartRecording() => !IsRecording && !IsProcessing;
    private bool CanStopRecording() => IsRecording && !IsProcessing;
    private bool CanSubmitReport() => !string.IsNullOrEmpty(_recordedFilePath) && !string.IsNullOrEmpty(Title) && !IsProcessing;

    private async Task StartRecordingAsync()
    {
        try
        {
            StatusMessage = "Starting recording...";
            var success = await _audioService.StartRecordingAsync();
            
            if (success)
            {
                IsRecording = true;
                StatusMessage = "Recording... Speak clearly for 10-60 seconds";
            }
            else
            {
                StatusMessage = "Failed to start recording. Check microphone permissions.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Recording error: {ex.Message}";
        }

        RefreshCommands();
    }

    private async Task StopRecordingAsync()
    {
        try
        {
            StatusMessage = "Stopping recording...";
            _recordedFilePath = await _audioService.StopRecordingAsync();
            
            if (!string.IsNullOrEmpty(_recordedFilePath))
            {
                IsRecording = false;
                StatusMessage = "Recording completed. Add details and submit your report.";
            }
            else
            {
                StatusMessage = "Failed to save recording.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error stopping recording: {ex.Message}";
            IsRecording = false;
        }

        RefreshCommands();
    }

    private async Task SubmitReportAsync()
    {
        if (string.IsNullOrEmpty(_recordedFilePath) || string.IsNullOrEmpty(Title))
            return;

        try
        {
            IsProcessing = true;
            StatusMessage = "Creating report...";

            var createRequest = new CreateReportRequest
            {
                Title = Title,
                Description = Description,
                Category = SelectedCategory,
                Latitude = _latitude,
                Longitude = _longitude,
                Timestamp = DateTime.UtcNow
            };

            var report = await _apiService.CreateReportAsync(createRequest);
            
            StatusMessage = "Uploading audio file...";
            var uploadSuccess = await _apiService.UploadAudioFileAsync(report.Id, _recordedFilePath);
            
            if (uploadSuccess)
            {
                StatusMessage = "Report submitted successfully! AI classification in progress...";
                
                // Clean up temporary file
                File.Delete(_recordedFilePath);
                _recordedFilePath = null;
                
                // Reset form
                Title = string.Empty;
                Description = string.Empty;
                SelectedCategory = NoiseCategory.Other;
                
                // Navigate back or show success message
                await Shell.Current.DisplayAlert("Success", "Your noise report has been submitted and is being processed.", "OK");
                
                // Optionally navigate to reports page
                await Shell.Current.GoToAsync("//Reports");
            }
            else
            {
                StatusMessage = "Failed to upload audio file. Please try again.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Submission error: {ex.Message}";
        }
        finally
        {
            IsProcessing = false;
            RefreshCommands();
        }
    }

    private async Task RefreshLocationAsync()
    {
        try
        {
            var location = await _locationService.GetCurrentLocationAsync();
            if (location != null)
            {
                _latitude = location.Latitude;
                _longitude = location.Longitude;
                
                var address = await _locationService.GetAddressFromCoordinatesAsync(
                    location.Latitude, location.Longitude);
                
                Location = address ?? $"{location.Latitude:F4}, {location.Longitude:F4}";
            }
            else
            {
                Location = "Location unavailable";
            }
        }
        catch
        {
            Location = "Location access denied";
        }
    }

    private void OnRecordingProgress(object? sender, RecordingProgressEventArgs e)
    {
        RecordingDuration = e.Duration.ToString(@"mm\:ss");
        VolumeLevel = e.VolumeLevel;

        // Auto-stop after 60 seconds
        if (e.Duration.TotalSeconds >= 60)
        {
            _ = Task.Run(StopRecordingAsync);
        }
    }

    private void OnRecordingCompleted(object? sender, RecordingCompletedEventArgs e)
    {
        if (e.Success)
        {
            _recordedFilePath = e.FilePath;
            StatusMessage = $"Recording saved ({e.Duration:mm\\:ss}). Add details and submit.";
        }
        else
        {
            StatusMessage = $"Recording failed: {e.ErrorMessage}";
        }
        
        IsRecording = false;
        RefreshCommands();
    }

    private void RefreshCommands()
    {
        ((Command)StartRecordingCommand).ChangeCanExecute();
        ((Command)StopRecordingCommand).ChangeCanExecute();
        ((Command)SubmitReportCommand).ChangeCanExecute();
    }

    protected bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
    {
        if (EqualityComparer<T>.Default.Equals(backingStore, value))
            return false;

        backingStore = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string propertyName = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}