using EchoSense.Shared.DTOs.Audio;

namespace EchoSense.Api.Services;

/// <summary>
/// Service for audio file upload, storage, and analysis orchestration
/// </summary>
public interface IAudioAnalysisService
{
    /// <summary>
    /// Upload audio file, run ML classification, and trigger AI analysis
    /// </summary>
    Task<AudioUploadResponse> UploadAndAnalyzeAsync(Guid userId, Stream audioStream, string fileName, string contentType, AudioAnalysisContext? context = null);
    
    /// <summary>
    /// Get complete analysis results for an audio file
    /// </summary>
    Task<AudioAnalysisResponse?> GetAnalysisAsync(Guid audioFileId, Guid userId);
    
    /// <summary>
    /// Re-analyze an existing audio file with AI (regenerates AI response)
    /// </summary>
    Task<AudioAnalysisResponse> ReAnalyzeAsync(Guid userId, ReAnalyzeAudioRequest request);
    
    /// <summary>
    /// Get list of user's audio files
    /// </summary>
    Task<AudioFileListResponse> GetUserAudioFilesAsync(Guid userId, int page = 1, int pageSize = 20);
    
    /// <summary>
    /// Download original audio file
    /// </summary>
    Task<(Stream stream, string fileName, string contentType)> DownloadAudioAsync(Guid audioFileId, Guid userId);
    
    /// <summary>
    /// Delete audio file (soft delete)
    /// </summary>
    Task<bool> DeleteAudioAsync(Guid audioFileId, Guid userId);
    
    /// <summary>
    /// Check if user can upload more files today (rate limiting)
    /// </summary>
    Task<(bool canUpload, int remaining, DateTime? resetTime)> CheckUploadLimitAsync(Guid userId);
}
