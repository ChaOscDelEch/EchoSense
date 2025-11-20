namespace EchoSense.Shared.DTOs.Audio;

using EchoSense.Shared.DTOs;

/// <summary>
/// Request to re-analyze an existing audio file with AI
/// </summary>
public class ReAnalyzeAudioRequest
{
    public Guid AudioFileId { get; set; }

    // Optional: Override context for re-analysis
    public AudioAnalysisContext? NewContext { get; set; }

    // Optional: Additional question/focus for AI
    public string? AdditionalQuestion { get; set; }
}

/// <summary>
/// Audio file info DTO
/// </summary>
public class AudioFileDto
{
    public Guid Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public DateTime UploadedAt { get; set; }

    public DateTime? AnalyzedAt { get; set; }

    public bool HasMlClassification { get; set; }

    public bool HasAiAnalysis { get; set; }

    public Guid? ReportId { get; set; }

    public string? Location { get; set; }

    public DateTime? IncidentTime { get; set; }

    /// <summary>
    /// ML Classification result (if available)
    /// </summary>
    public AudioClassificationResult? MlClassification { get; set; }

    /// <summary>
    /// AI Conversation ID (if analysis was performed)
    /// </summary>
    public Guid? AiConversationId { get; set; }

    /// <summary>
    /// AI Conversation with message history (loaded on demand)
    /// </summary>
    public AiConversationDto? AiConversation { get; set; }
}

/// <summary>
/// List of user's audio files
/// </summary>
public class AudioFileListResponse
{
    public List<AudioFileDto> Files { get; set; } = new();

    public int TotalCount { get; set; }

    public int RemainingUploadsToday { get; set; }

    public DateTime? NextResetTime { get; set; }
}
