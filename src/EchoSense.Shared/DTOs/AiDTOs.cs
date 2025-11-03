using System.ComponentModel.DataAnnotations;

namespace EchoSense.Shared.DTOs;

public class AiChatRequest
{
    [Required]
    public string Message { get; set; } = string.Empty;
    
    public Guid? ReportId { get; set; }
    
    public Guid? ConversationId { get; set; }
}

public class AiChatResponse
{
    public Guid ConversationId { get; set; }
    
    public string Message { get; set; } = string.Empty;
    
    public string Model { get; set; } = string.Empty;
    
    public int TokensUsed { get; set; }
    
    public DateTime Timestamp { get; set; }
}

public class AiConversationDto
{
    public Guid Id { get; set; }
    
    public Guid UserId { get; set; }
    
    public Guid? ReportId { get; set; }
    
    public DateTime StartedAt { get; set; }
    
    public DateTime? EndedAt { get; set; }
    
    public string ConversationType { get; set; } = string.Empty;
    
    public int MessageCount { get; set; }
    
    public int TotalTokensUsed { get; set; }
    
    public string ModelUsed { get; set; } = string.Empty;
    
    public bool WasHelpful { get; set; }
    
    public int? UserRating { get; set; }
    
    public List<AiMessageDto> Messages { get; set; } = new();
}

public class AiMessageDto
{
    public Guid Id { get; set; }
    
    public string Role { get; set; } = string.Empty;
    
    public string Content { get; set; } = string.Empty;
    
    public DateTime Timestamp { get; set; }
    
    public int TokensUsed { get; set; }
}

public class UpdateConsentRequest
{
    [Required]
    public bool HasConsentedToAiProcessing { get; set; }
}
