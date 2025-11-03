using System.Text.Json.Serialization;

namespace EchoSense.Shared.DTOs.Audio;

/// <summary>
/// Response DTO for audio upload
/// </summary>
public class AudioUploadResponse
{
    public Guid AudioFileId { get; set; }
    
    public string FileName { get; set; } = string.Empty;
    
    public long FileSizeBytes { get; set; }
    
    public DateTime UploadedAt { get; set; }
    
    public string Message { get; set; } = "Audio file uploaded successfully";
    
    // ML Classification Results (returned immediately)
    public AudioClassificationResult? MlResult { get; set; }
    
    // AI Analysis ID (for tracking/retrieving later)
    public Guid? AiConversationId { get; set; }
}

/// <summary>
/// ML Classification result from Python service
/// Maps snake_case JSON from Python to PascalCase C# properties
/// </summary>
public class AudioClassificationResult
{
    [JsonPropertyName("classification")]
    public string Classification { get; set; } = string.Empty;
    
    [JsonPropertyName("confidence")]
    public double Confidence { get; set; }
    
    [JsonPropertyName("noise_type")]
    public string NoiseType { get; set; } = string.Empty;
    
    [JsonPropertyName("decibel_estimate")]
    public double? DecibelEstimate { get; set; }
    
    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = string.Empty;
    
    [JsonPropertyName("file_info")]
    public Dictionary<string, string> FileInfo { get; set; } = new();
}
