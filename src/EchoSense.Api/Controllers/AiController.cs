using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EchoSense.Api.Services;
using EchoSense.Shared.DTOs;
using System.Security.Claims;

namespace EchoSense.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AiController : ControllerBase
{
    private readonly IAiService _aiService;

    public AiController(IAiService aiService)
    {
        _aiService = aiService;
    }

    [HttpPost("chat")]
    public async Task<ActionResult<AiChatResponse>> Chat([FromBody] AiChatRequest request)
    {
        try
        {
            var userId = GetUserId();
            var response = await _aiService.ChatAsync(userId, request);
            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while processing your message", error = ex.Message });
        }
    }

    [HttpGet("conversations")]
    public async Task<ActionResult<List<AiConversationDto>>> GetConversations([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        try
        {
            var userId = GetUserId();
            var conversations = await _aiService.GetUserConversationsAsync(userId, page, pageSize);
            return Ok(conversations);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while fetching conversations", error = ex.Message });
        }
    }

    [HttpGet("conversations/{id}")]
    public async Task<ActionResult<AiConversationDto>> GetConversation(Guid id)
    {
        try
        {
            var userId = GetUserId();
            var conversation = await _aiService.GetConversationAsync(id, userId);
            
            if (conversation == null)
            {
                return NotFound(new { message = "Conversation not found" });
            }
            
            return Ok(conversation);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while fetching the conversation", error = ex.Message });
        }
    }

    [HttpPost("conversations/{id}/rate")]
    public async Task<ActionResult> RateConversation(Guid id, [FromBody] RateConversationRequest request)
    {
        try
        {
            var userId = GetUserId();
            var success = await _aiService.RateConversationAsync(id, userId, request.Rating, request.Feedback);
            
            if (!success)
            {
                return NotFound(new { message = "Conversation not found" });
            }
            
            return Ok(new { message = "Thank you for your feedback!" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while rating the conversation", error = ex.Message });
        }
    }

    [HttpPost("consent")]
    public async Task<ActionResult> UpdateConsent([FromBody] UpdateConsentRequest request)
    {
        try
        {
            var userId = GetUserId();
            var success = await _aiService.UpdateUserConsentAsync(userId, request.HasConsentedToAiProcessing);
            
            if (!success)
            {
                return NotFound(new { message = "User not found" });
            }
            
            return Ok(new { message = "Consent updated successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while updating consent", error = ex.Message });
        }
    }

    [HttpGet("consent")]
    public async Task<ActionResult<bool>> GetConsent()
    {
        try
        {
            var userId = GetUserId();
            var hasConsent = await _aiService.HasUserConsentAsync(userId);
            return Ok(new { hasConsent });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "An error occurred while checking consent", error = ex.Message });
        }
    }

    private Guid GetUserId()
    {
        return Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                          User.FindFirst("sub")?.Value ??
                          throw new UnauthorizedAccessException("User ID not found"));
    }
}

public class RateConversationRequest
{
    public int Rating { get; set; } // 1-5
    public string? Feedback { get; set; }
}
