using System.Collections.Concurrent;
using System.Text.Json;
using EchoSense.Shared.DTOs;
using EchoSense.Shared.DTOs.Audio;

namespace EchoSense.Api.Services;

public class TempAudioService : ITempAudioService
{
    private readonly ConcurrentDictionary<Guid, TempAudioItem> _items = new();
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _config;
    private readonly string _tempBasePath;
    private readonly int _expirationHours;
    private readonly ILogger<TempAudioService> _logger;

    private record TempAudioItem(
        Guid TempId,
        Guid UserId,
        string FileName,
        string ContentType,
        long FileSizeBytes,
        string FileHash,
        DateTime UploadedAt,
        DateTime ExpiresAt,
        string FilePath,
        AudioAnalysisContext? Context,
        AudioClassificationResult? MlResult
    );

    public TempAudioService(IWebHostEnvironment env, IConfiguration config, ILogger<TempAudioService> logger)
    {
        _env = env;
        _config = config;
        _logger = logger;
        _tempBasePath = _config["Staging:TempPath"] ?? Path.Combine(env.ContentRootPath, "uploads", "temp");
        _expirationHours = _config.GetValue<int>("Staging:ExpirationHours", 24);
        Directory.CreateDirectory(_tempBasePath);
    }

    public async Task<TempAudioUploadResponse> StageAsync(Guid userId, Stream stream, string fileName, string contentType, AudioAnalysisContext? context = null)
    {
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms);
        var bytes = ms.ToArray();
        var hash = ComputeFileHash(bytes);

        var tempId = Guid.NewGuid();
        var userDir = Path.Combine(_tempBasePath, userId.ToString());
        Directory.CreateDirectory(userDir);
        var extension = Path.GetExtension(fileName);
        var filePath = Path.Combine(userDir, $"{tempId}{extension}");
        await File.WriteAllBytesAsync(filePath, bytes);

        // ML classification will be integrated later; here placeholder null
        AudioClassificationResult? mlResult = null;

        var uploadedAt = DateTime.UtcNow;
        var expiresAt = uploadedAt.AddHours(_expirationHours);

        var item = new TempAudioItem(tempId, userId, fileName, contentType, bytes.Length, hash, uploadedAt, expiresAt, filePath, context, mlResult);
        _items[tempId] = item;

        _logger.LogInformation("Staged temp audio {TempId} for user {UserId} size={Size}", tempId, userId, bytes.Length);

        return new TempAudioUploadResponse
        {
            TempId = tempId,
            FileName = fileName,
            FileSizeBytes = bytes.Length,
            UploadedAt = uploadedAt,
            ExpiresAt = expiresAt,
            MlResult = mlResult,
            Message = "Audio file staged successfully"
        };
    }

    public Task<TempAudioUploadResponse?> GetAsync(Guid userId, Guid tempId)
    {
        if (_items.TryGetValue(tempId, out var item) && item.UserId == userId)
        {
            if (item.ExpiresAt < DateTime.UtcNow)
            {
                // Expired; remove
                _items.TryRemove(tempId, out _);
                TryDelete(item.FilePath);
                return Task.FromResult<TempAudioUploadResponse?>(null);
            }
            return Task.FromResult<TempAudioUploadResponse?>(new TempAudioUploadResponse
            {
                TempId = item.TempId,
                FileName = item.FileName,
                FileSizeBytes = item.FileSizeBytes,
                UploadedAt = item.UploadedAt,
                ExpiresAt = item.ExpiresAt,
                MlResult = item.MlResult,
                Message = "Audio file staged successfully"
            });
        }
        return Task.FromResult<TempAudioUploadResponse?>(null);
    }

    public Task<IEnumerable<TempAudioUploadResponse>> ListAsync(Guid userId)
    {
        var results = _items.Values
            .Where(i => i.UserId == userId && i.ExpiresAt >= DateTime.UtcNow)
            .Select(i => new TempAudioUploadResponse
            {
                TempId = i.TempId,
                FileName = i.FileName,
                FileSizeBytes = i.FileSizeBytes,
                UploadedAt = i.UploadedAt,
                ExpiresAt = i.ExpiresAt,
                MlResult = i.MlResult,
                Message = "Audio file staged successfully"
            });
        return Task.FromResult(results);
    }

    public Task<bool> DiscardAsync(Guid userId, Guid tempId)
    {
        if (_items.TryGetValue(tempId, out var item) && item.UserId == userId)
        {
            _items.TryRemove(tempId, out _);
            TryDelete(item.FilePath);
            _logger.LogInformation("Discarded staged audio {TempId} for user {UserId}", tempId, userId);
            return Task.FromResult(true);
        }
        return Task.FromResult(false);
    }

    public Task<int> PurgeExpiredAsync()
    {
        var now = DateTime.UtcNow;
        var expired = _items.Values.Where(i => i.ExpiresAt < now).ToList();
        foreach (var e in expired)
        {
            _items.TryRemove(e.TempId, out _);
            TryDelete(e.FilePath);
        }
        return Task.FromResult(expired.Count);
    }

    public Task<(Stream? stream, string? fileName, string? contentType, AudioAnalysisContext? context)> PrepareForCommitAsync(Guid userId, Guid tempId)
    {
        if (_items.TryGetValue(tempId, out var item) && item.UserId == userId)
        {
            if (item.ExpiresAt < DateTime.UtcNow)
            {
                _items.TryRemove(tempId, out _);
                TryDelete(item.FilePath);
                return Task.FromResult<(Stream?, string?, string?, AudioAnalysisContext?)>((null, null, null, null));
            }
            // Open read-only stream
            var fs = new FileStream(item.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return Task.FromResult<(Stream?, string?, string?, AudioAnalysisContext?)>((fs, item.FileName, item.ContentType, item.Context));
        }
        return Task.FromResult<(Stream?, string?, string?, AudioAnalysisContext?)>((null, null, null, null));
    }

    private void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete temp file {Path}", path);
        }
    }

    private string ComputeFileHash(byte[] fileBytes)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(fileBytes));
    }
}
