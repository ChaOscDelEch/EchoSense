using Microsoft.AspNetCore.Components.Forms;

namespace EchoSense.BlazorApp.Services;

public interface IFileUploadService
{
    Task<bool> IsValidAudioFile(IBrowserFile file);
    Task<Stream> GetFileStreamAsync(IBrowserFile file);
    string GetFriendlyFileSize(long bytes);
    string GetFileExtension(string fileName);
    bool IsAudioFileType(string contentType);
    Task<byte[]> ConvertToByteArrayAsync(IBrowserFile file);
}

public class FileUploadService : IFileUploadService
{
    private readonly long _maxFileSize = 50 * 1024 * 1024; // 50MB
    private readonly string[] _allowedAudioTypes = 
    {
        "audio/wav",
        "audio/mp3", 
        "audio/mpeg",
        "audio/mp4",
        "audio/ogg",
        "audio/webm",
        "audio/x-wav",
        "audio/wave"
    };

    private readonly string[] _allowedExtensions =
    {
        ".wav",
        ".mp3",
        ".mp4",
        ".ogg",
        ".webm",
        ".m4a"
    };

    public Task<bool> IsValidAudioFile(IBrowserFile file)
    {
        try
        {
            // Check file size
            if (file.Size > _maxFileSize)
            {
                return Task.FromResult(false);
            }

            // Check content type
            if (!IsAudioFileType(file.ContentType))
            {
                return Task.FromResult(false);
            }

            // Check file extension
            var extension = GetFileExtension(file.Name).ToLowerInvariant();
            if (!_allowedExtensions.Contains(extension))
            {
                return Task.FromResult(false);
            }

            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"File validation error: {ex.Message}");
            return Task.FromResult(false);
        }
    }

    public Task<Stream> GetFileStreamAsync(IBrowserFile file)
    {
        try
        {
            return Task.FromResult<Stream>(file.OpenReadStream(_maxFileSize));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"File stream error: {ex.Message}");
            throw;
        }
    }

    public string GetFriendlyFileSize(long bytes)
    {
        const int unit = 1024;
        if (bytes < unit) return $"{bytes} B";
        
        int exp = (int)(Math.Log(bytes) / Math.Log(unit));
        string pre = "KMGTPE"[exp - 1].ToString();
        
        return $"{bytes / Math.Pow(unit, exp):F1} {pre}B";
    }

    public string GetFileExtension(string fileName)
    {
        return Path.GetExtension(fileName);
    }

    public bool IsAudioFileType(string contentType)
    {
        if (string.IsNullOrEmpty(contentType))
        {
            return false;
        }

        return _allowedAudioTypes.Contains(contentType.ToLowerInvariant());
    }

    public async Task<byte[]> ConvertToByteArrayAsync(IBrowserFile file)
    {
        try
        {
            using var stream = file.OpenReadStream(_maxFileSize);
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"File conversion error: {ex.Message}");
            throw;
        }
    }

    public string GetAudioDurationEstimate(long fileSize)
    {
        // Rough estimate: 1MB = ~1 minute for typical audio quality
        var estimatedMinutes = fileSize / (1024 * 1024);
        
        if (estimatedMinutes < 1)
        {
            return "< 1 Min.";
        }
        else if (estimatedMinutes < 60)
        {
            return $"~{estimatedMinutes} Min.";
        }
        else
        {
            var hours = estimatedMinutes / 60;
            var minutes = estimatedMinutes % 60;
            return $"~{hours}h {minutes}m";
        }
    }
}