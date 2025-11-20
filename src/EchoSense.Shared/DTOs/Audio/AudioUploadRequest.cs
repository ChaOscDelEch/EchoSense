using System.ComponentModel.DataAnnotations;

namespace EchoSense.Shared.DTOs.Audio;

/// <summary>
/// Request DTO for uploading audio files
/// </summary>
public class AudioUploadRequest
{
    [Required]
    public Stream AudioStream { get; set; } = null!;

    [Required]
    [MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    // Optional user context for AI analysis
    public AudioAnalysisContext? Context { get; set; }
}

/// <summary>
/// User context for audio analysis
/// </summary>
public class AudioAnalysisContext
{
    [MaxLength(200)]
    public string? Location { get; set; }

    public DateTime? IncidentTime { get; set; }

    [MaxLength(50)]
    public string? BuildingType { get; set; } // residential, mixed-use, commercial

    public string? AdditionalNotes { get; set; }

    /// <summary>
    /// User's preferred language for AI analysis (e.g., "en" or "de")
    /// </summary>
    [MaxLength(10)]
    public string? PreferredLanguage { get; set; }
}
