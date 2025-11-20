using EchoSense.Shared.DTOs.Audio;
using EchoSense.Shared.DTOs;

namespace EchoSense.Api.Services;

public interface ITempAudioService
{
    Task<TempAudioUploadResponse> StageAsync(Guid userId, Stream stream, string fileName, string contentType, AudioAnalysisContext? context = null);
    Task<TempAudioUploadResponse?> GetAsync(Guid userId, Guid tempId);
    Task<bool> DiscardAsync(Guid userId, Guid tempId);
    Task<IEnumerable<TempAudioUploadResponse>> ListAsync(Guid userId);
    Task<int> PurgeExpiredAsync();
    /// <summary>
    /// Prepare a staged item for commit: returns stream and context if valid and not expired.
    /// </summary>
    Task<(Stream? stream, string? fileName, string? contentType, AudioAnalysisContext? context)> PrepareForCommitAsync(Guid userId, Guid tempId);
}
