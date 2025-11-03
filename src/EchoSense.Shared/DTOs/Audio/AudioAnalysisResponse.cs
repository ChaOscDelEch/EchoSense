namespace EchoSense.Shared.DTOs.Audio;

/// <summary>
/// Complete audio analysis response including ML + AI results
/// </summary>
public class AudioAnalysisResponse
{
    public Guid AudioFileId { get; set; }
    
    public string FileName { get; set; } = string.Empty;
    
    public DateTime UploadedAt { get; set; }
    
    public DateTime? AnalyzedAt { get; set; }
    
    // ML Classification
    public AudioClassificationResult MlResult { get; set; } = null!;
    
    // AI Analysis
    public AiAnalysisResult? AiResult { get; set; }
    
    // User Context
    public AudioAnalysisContext? Context { get; set; }
    
    public string Status { get; set; } = "completed"; // pending, processing, completed, failed
}

/// <summary>
/// AI analysis result with legal recommendations
/// </summary>
public class AiAnalysisResult
{
    public Guid ConversationId { get; set; }
    
    public string Summary { get; set; } = string.Empty;
    
    public string LegalAssessment { get; set; } = string.Empty;
    
    public List<string> RelevantLaws { get; set; } = new();
    
    public List<string> RecommendedActions { get; set; } = new();
    
    public List<MeasurementToolRecommendation> MeasurementTools { get; set; } = new();
    
    public string? NextSteps { get; set; }
    
    public DateTime GeneratedAt { get; set; }
    
    public int TokensUsed { get; set; }
}

/// <summary>
/// Measurement tool recommendation
/// </summary>
public class MeasurementToolRecommendation
{
    public string Name { get; set; } = string.Empty;
    
    public string Type { get; set; } = string.Empty; // professional, budget
    
    public string Vendor { get; set; } = string.Empty; // Conrad, Amazon, AliExpress
    
    public string PriceRange { get; set; } = string.Empty;
    
    public string? Link { get; set; }
    
    public string? Disclaimer { get; set; } // For budget options
}
