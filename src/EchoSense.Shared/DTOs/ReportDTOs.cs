using System.ComponentModel.DataAnnotations;
using EchoSense.Shared.Models;

namespace EchoSense.Shared.DTOs;

public class CreateReportRequest
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    [Required]
    public NoiseCategory Category { get; set; }
    
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    
    [MaxLength(200)]
    public string? Address { get; set; }
    
    public DateTime? Timestamp { get; set; }
}

public class ReportResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public NoiseCategory Category { get; set; }
    public DateTime Timestamp { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Address { get; set; }
    public string? ClassifiedLabel { get; set; }
    public double? ConfidenceScore { get; set; }
    public DateTime? ClassificationDate { get; set; }
    public ReportStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ReportFileResponse> Files { get; set; } = new();
}

public class ReportFileResponse
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public FileType FileType { get; set; }
    public string? MimeType { get; set; }
    public long FileSizeBytes { get; set; }
    public DateTime CreatedAt { get; set; }
    public int? DurationSeconds { get; set; }
    public int? SampleRate { get; set; }
    public int? Channels { get; set; }
}

public class ClassificationRequest
{
    [Required]
    public Guid ReportId { get; set; }
    
    [Required]
    public byte[] AudioData { get; set; } = Array.Empty<byte>();
    
    public int SampleRate { get; set; } = 16000;
    public int Channels { get; set; } = 1;
}

public class ClassificationResponse
{
    public string Label { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public Dictionary<string, double> AllPredictions { get; set; } = new();
    public string ModelVersion { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}