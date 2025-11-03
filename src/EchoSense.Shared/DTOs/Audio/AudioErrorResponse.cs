namespace EchoSense.Shared.DTOs.Audio;

/// <summary>
/// Error response for audio operations
/// </summary>
public class AudioErrorResponse
{
    public string Error { get; set; } = string.Empty;
    
    public string Message { get; set; } = string.Empty;
    
    public string? Details { get; set; }
    
    public int StatusCode { get; set; }
    
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Rate limit exceeded response
/// </summary>
public class RateLimitExceededResponse : AudioErrorResponse
{
    public int MaxUploadsPerDay { get; set; }
    
    public int UploadsToday { get; set; }
    
    public DateTime ResetTime { get; set; }
    
    public RateLimitExceededResponse()
    {
        Error = "RateLimitExceeded";
        Message = "Daily upload limit exceeded";
        StatusCode = 429;
    }
}
