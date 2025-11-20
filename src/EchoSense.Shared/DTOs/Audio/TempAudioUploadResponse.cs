using System.Text.Json.Serialization;

namespace EchoSense.Shared.DTOs.Audio;

/// <summary>
/// Response for a staged (ephemeral) audio upload prior to commit.
/// </summary>
public class TempAudioUploadResponse
{
    public Guid TempId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public AudioClassificationResult? MlResult { get; set; }
    public string Message { get; set; } = "Audio file staged successfully";
}
