using Plugin.Maui.Audio;
using System.ComponentModel;

namespace EchoSense.Mobile.Services;

public interface IAudioRecordingService
{
    event EventHandler<RecordingProgressEventArgs>? RecordingProgress;
    event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;
    
    bool IsRecording { get; }
    TimeSpan RecordingDuration { get; }
    Task<bool> StartRecordingAsync();
    Task<string> StopRecordingAsync();
    Task<bool> HasPermissionAsync();
    Task<bool> RequestPermissionAsync();
}

public class RecordingProgressEventArgs : EventArgs
{
    public TimeSpan Duration { get; set; }
    public double VolumeLevel { get; set; }
}

public class RecordingCompletedEventArgs : EventArgs
{
    public string FilePath { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

public class AudioRecordingService : IAudioRecordingService, INotifyPropertyChanged
{
    private readonly IAudioManager _audioManager;
    private IAudioRecorder? _audioRecorder;
    private Timer? _progressTimer;
    private DateTime _recordingStartTime;
    private string _tempFilePath = string.Empty;

    public event EventHandler<RecordingProgressEventArgs>? RecordingProgress;
    public event EventHandler<RecordingCompletedEventArgs>? RecordingCompleted;
    public event PropertyChangedEventHandler? PropertyChanged;

    private bool _isRecording;
    public bool IsRecording
    {
        get => _isRecording;
        private set
        {
            _isRecording = value;
            OnPropertyChanged();
        }
    }

    private TimeSpan _recordingDuration;
    public TimeSpan RecordingDuration
    {
        get => _recordingDuration;
        private set
        {
            _recordingDuration = value;
            OnPropertyChanged();
        }
    }

    public AudioRecordingService(IAudioManager audioManager)
    {
        _audioManager = audioManager;
    }

    public async Task<bool> HasPermissionAsync()
    {
        try
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
            return status == PermissionStatus.Granted;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> RequestPermissionAsync()
    {
        try
        {
            var status = await Permissions.RequestAsync<Permissions.Microphone>();
            return status == PermissionStatus.Granted;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> StartRecordingAsync()
    {
        try
        {
            if (IsRecording)
                return false;

            if (!await HasPermissionAsync())
            {
                if (!await RequestPermissionAsync())
                    return false;
            }

            // Create temp file path
            _tempFilePath = Path.Combine(FileSystem.CacheDirectory, $"recording_{DateTime.Now:yyyyMMdd_HHmmss}.wav");

            // Plugin.Maui.Audio uses default options for now

            _audioRecorder = _audioManager.CreateRecorder();
            
            await _audioRecorder.StartAsync(_tempFilePath);
            
            IsRecording = true;
            _recordingStartTime = DateTime.Now;
            
            // Start progress timer
            _progressTimer = new Timer(OnProgressTimer, null, TimeSpan.Zero, TimeSpan.FromMilliseconds(100));
            
            return true;
        }
        catch (Exception)
        {
            IsRecording = false;
            return false;
        }
    }

    public async Task<string> StopRecordingAsync()
    {
        try
        {
            if (!IsRecording || _audioRecorder == null)
                return string.Empty;

            _progressTimer?.Dispose();
            _progressTimer = null;

            var recording = await _audioRecorder.StopAsync();
            IsRecording = false;

            var finalDuration = DateTime.Now - _recordingStartTime;
            RecordingDuration = finalDuration;

            RecordingCompleted?.Invoke(this, new RecordingCompletedEventArgs
            {
                FilePath = _tempFilePath,
                Duration = finalDuration,
                Success = true
            });

                // Plugin.Maui.Audio IAudioRecorder doesn't implement IDisposable
                _audioRecorder = null;            return _tempFilePath;
        }
        catch (Exception ex)
        {
            IsRecording = false;
            
            RecordingCompleted?.Invoke(this, new RecordingCompletedEventArgs
            {
                Success = false,
                ErrorMessage = ex.Message
            });

            return string.Empty;
        }
    }

    private void OnProgressTimer(object? state)
    {
        if (IsRecording)
        {
            var elapsed = DateTime.Now - _recordingStartTime;
            RecordingDuration = elapsed;

            // Simulate volume level (in real implementation, get from audio stream)
            var volumeLevel = Random.Shared.NextDouble();

            RecordingProgress?.Invoke(this, new RecordingProgressEventArgs
            {
                Duration = elapsed,
                VolumeLevel = volumeLevel
            });
        }
    }

    protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        _progressTimer?.Dispose();
                    // Plugin.Maui.Audio IAudioRecorder doesn't implement IDisposable
    }
}