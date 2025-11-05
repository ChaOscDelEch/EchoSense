using FFMpegCore;
using FFMpegCore.Enums;
using System.Security.Cryptography;

namespace EchoSense.Api.Services;

public interface IAudioConversionService
{
    Task<(byte[] WavData, string FileHash)> ConvertToWavAsync(Stream inputStream, string originalFileName);
    string GenerateFileHash(byte[] fileData);
}

public class AudioConversionService : IAudioConversionService
{
    private readonly ILogger<AudioConversionService> _logger;

    public AudioConversionService(ILogger<AudioConversionService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Convert any audio format to WAV for ML processing
    /// </summary>
    public async Task<(byte[] WavData, string FileHash)> ConvertToWavAsync(Stream inputStream, string originalFileName)
    {
        try
        {
            var inputExtension = Path.GetExtension(originalFileName).ToLowerInvariant();

            // If already WAV, just read and return with hash
            if (inputExtension == ".wav")
            {
                using var memoryStream = new MemoryStream();
                await inputStream.CopyToAsync(memoryStream);
                var wavData = memoryStream.ToArray();
                var hash = GenerateFileHash(wavData);

                _logger.LogInformation("File is already WAV format, no conversion needed");
                return (wavData, hash);
            }

            // Create temp files for conversion
            var tempInputPath = Path.Combine(Path.GetTempPath(), $"input_{Guid.NewGuid()}{inputExtension}");
            var tempOutputPath = Path.Combine(Path.GetTempPath(), $"output_{Guid.NewGuid()}.wav");

            try
            {
                // Save input stream to temp file
                using (var fileStream = File.Create(tempInputPath))
                {
                    await inputStream.CopyToAsync(fileStream);
                }

                _logger.LogInformation("Converting {OriginalFormat} to WAV: {InputFile}",
                    inputExtension, originalFileName);

                // Convert to WAV using FFMpeg
                await FFMpegArguments
                    .FromFileInput(tempInputPath)
                    .OutputToFile(tempOutputPath, overwrite: true, options => options
                        .WithAudioCodec("pcm_s16le")  // 16-bit PCM little-endian (standard WAV)
                        .WithAudioSamplingRate(44100) // 44.1kHz (CD quality)
                        .ForceFormat("wav"))
                    .ProcessAsynchronously();

                // Read converted WAV file
                var wavData = await File.ReadAllBytesAsync(tempOutputPath);
                var hash = GenerateFileHash(wavData);

                _logger.LogInformation("Successfully converted to WAV. Size: {Size} bytes, Hash: {Hash}",
                    wavData.Length, hash.Substring(0, 16) + "...");

                return (wavData, hash);
            }
            finally
            {
                // Clean up temp files
                if (File.Exists(tempInputPath))
                    File.Delete(tempInputPath);
                if (File.Exists(tempOutputPath))
                    File.Delete(tempOutputPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting audio file to WAV: {FileName}", originalFileName);
            throw new InvalidOperationException($"Failed to convert audio file: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Generate SHA-256 hash for legal chain of custody
    /// </summary>
    public string GenerateFileHash(byte[] fileData)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(fileData);
        return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
    }
}
