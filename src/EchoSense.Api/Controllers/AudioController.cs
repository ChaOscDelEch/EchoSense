using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using EchoSense.Api.Services;
using EchoSense.Shared.DTOs.Audio;

namespace EchoSense.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
// TODO: Re-enable when authentication is properly configured
// [Authorize]
public class AudioController : ControllerBase
{
    private readonly IAudioAnalysisService _audioAnalysisService;
    private readonly ITempAudioService _tempAudioService;
    private readonly ILogger<AudioController> _logger;

    public AudioController(
        IAudioAnalysisService audioAnalysisService,
        ITempAudioService tempAudioService,
        ILogger<AudioController> logger)
    {
        _audioAnalysisService = audioAnalysisService;
        _tempAudioService = tempAudioService;
        _logger = logger;
    }

    /// <summary>
    /// Upload and analyze an audio file
    /// </summary>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(AudioUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RateLimitExceededResponse), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(AudioErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(AudioErrorResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> UploadAudio(
        [FromForm] IFormFile file,
        [FromForm] string? location = null,
        [FromForm] DateTime? incidentTime = null,
        [FromForm] string? buildingType = null,
        [FromForm] string? additionalNotes = null,
        [FromForm] string? preferredLanguage = null)
    {
        var userId = GetUserId();

        try
        {
            // Check rate limit before processing
            var (canUpload, remaining, resetTime) = await _audioAnalysisService.CheckUploadLimitAsync(userId);
            if (!canUpload)
            {
                return StatusCode(StatusCodes.Status429TooManyRequests, new RateLimitExceededResponse
                {
                    MaxUploadsPerDay = 5,
                    UploadsToday = 5,
                    ResetTime = resetTime ?? DateTime.UtcNow.Date.AddDays(1),
                    Details = $"You have reached the maximum of 5 uploads per day. Please try again after {resetTime:HH:mm} UTC."
                });
            }

            if (file == null || file.Length == 0)
            {
                return BadRequest(new AudioErrorResponse
                {
                    Error = "InvalidFile",
                    Message = "No file provided or file is empty",
                    StatusCode = 400
                });
            }

            // Build context
            AudioAnalysisContext? context = null;
            if (!string.IsNullOrEmpty(location) || incidentTime.HasValue || !string.IsNullOrEmpty(buildingType) || !string.IsNullOrEmpty(preferredLanguage))
            {
                context = new AudioAnalysisContext
                {
                    Location = location,
                    IncidentTime = incidentTime,
                    BuildingType = buildingType,
                    AdditionalNotes = additionalNotes,
                    PreferredLanguage = preferredLanguage
                };
            }

            // Upload and analyze
            using var stream = file.OpenReadStream();
            var result = await _audioAnalysisService.UploadAndAnalyzeAsync(
                userId,
                stream,
                file.FileName,
                file.ContentType,
                context);

            _logger.LogInformation("Audio file uploaded successfully: {FileName} by user {UserId}",
                file.FileName, userId);

            return Ok(result);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("limit exceeded"))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new RateLimitExceededResponse
            {
                MaxUploadsPerDay = 5,
                UploadsToday = 5,
                ResetTime = DateTime.UtcNow.Date.AddDays(1),
                Message = ex.Message
            });
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("ML") || ex.Message.Contains("unavailable"))
        {
            _logger.LogError(ex, "ML service unavailable for user {UserId}", userId);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new AudioErrorResponse
            {
                Error = "ServiceUnavailable",
                Message = "Audio classification service is temporarily unavailable. Please try again later.",
                Details = ex.Message,
                StatusCode = 503
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new AudioErrorResponse
            {
                Error = "ValidationError",
                Message = ex.Message,
                StatusCode = 400
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading audio file for user {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while processing your audio file",
                Details = ex.Message,
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Stage (ephemeral) upload without persisting or counting against rate limit.
    /// </summary>
    [HttpPost("stage")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(TempAudioUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AudioErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> StageAudio(
        [FromForm] IFormFile file,
        [FromForm] string? location = null,
        [FromForm] DateTime? incidentTime = null,
        [FromForm] string? buildingType = null,
        [FromForm] string? additionalNotes = null,
        [FromForm] string? preferredLanguage = null)
    {
        var userId = GetUserId();
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new AudioErrorResponse
                {
                    Error = "InvalidFile",
                    Message = "No file provided or file is empty",
                    StatusCode = 400
                });
            }

            AudioAnalysisContext? context = null;
            if (!string.IsNullOrEmpty(location) || incidentTime.HasValue || !string.IsNullOrEmpty(buildingType) || !string.IsNullOrEmpty(preferredLanguage))
            {
                context = new AudioAnalysisContext
                {
                    Location = location,
                    IncidentTime = incidentTime,
                    BuildingType = buildingType,
                    AdditionalNotes = additionalNotes,
                    PreferredLanguage = preferredLanguage
                };
            }

            using var stream = file.OpenReadStream();
            var staged = await _tempAudioService.StageAsync(userId, stream, file.FileName, file.ContentType, context);
            _logger.LogInformation("Staged audio file {TempId} for user {UserId}", staged.TempId, userId);
            return Ok(staged);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new AudioErrorResponse
            {
                Error = "ValidationError",
                Message = ex.Message,
                StatusCode = 400
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error staging audio for user {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while staging your audio file",
                Details = ex.Message,
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Commit a staged upload into permanent storage (runs full analysis & rate limit check).
    /// </summary>
    [HttpPost("{tempId:guid}/commit")]
    [ProducesResponseType(typeof(AudioUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AudioErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CommitStaged(Guid tempId)
    {
        var userId = GetUserId();
        try
        {
            var (stream, fileName, contentType, context) = await _tempAudioService.PrepareForCommitAsync(userId, tempId);
            if (stream == null || fileName == null || contentType == null)
            {
                return NotFound(new AudioErrorResponse
                {
                    Error = "NotFound",
                    Message = "Staged audio not found or expired",
                    StatusCode = 404
                });
            }

            using (stream)
            {
                var result = await _audioAnalysisService.UploadAndAnalyzeAsync(userId, stream, fileName, contentType, context);
                result.IsEphemeral = false;
                result.TempId = tempId;
                result.Message = result.Message?.StartsWith("Duplicate") == true ? result.Message : "Staged audio committed successfully";
                await _tempAudioService.DiscardAsync(userId, tempId);
                _logger.LogInformation("Committed staged audio {TempId} -> {AudioFileId} for user {UserId}", tempId, result.AudioFileId, userId);
                return Ok(result);
            }
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("limit exceeded"))
        {
            return StatusCode(StatusCodes.Status429TooManyRequests, new AudioErrorResponse
            {
                Error = "RateLimit",
                Message = ex.Message,
                StatusCode = 429
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error committing staged audio {TempId} for user {UserId}", tempId, userId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while committing the staged audio",
                Details = ex.Message,
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Discard a staged (ephemeral) audio file.
    /// </summary>
    [HttpDelete("{tempId:guid}/discard")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DiscardStaged(Guid tempId)
    {
        var userId = GetUserId();
        var ok = await _tempAudioService.DiscardAsync(userId, tempId);
        if (!ok)
        {
            return NotFound(new AudioErrorResponse
            {
                Error = "NotFound",
                Message = "Staged audio not found or already discarded",
                StatusCode = 404
            });
        }
        return NoContent();
    }

    /// <summary>
    /// Get analysis results for an audio file
    /// </summary>
    [HttpGet("{audioFileId:guid}")]
    [ProducesResponseType(typeof(AudioAnalysisResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAnalysis(Guid audioFileId)
    {
        var userId = GetUserId();

        try
        {
            var result = await _audioAnalysisService.GetAnalysisAsync(audioFileId, userId);

            if (result == null)
            {
                return NotFound(new AudioErrorResponse
                {
                    Error = "NotFound",
                    Message = "Audio file not found",
                    StatusCode = 404
                });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting analysis for audio {AudioFileId}", audioFileId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while retrieving the analysis",
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Get list of user's audio files
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(AudioFileListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserAudioFiles(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var userId = GetUserId();

        try
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var result = await _audioAnalysisService.GetUserAudioFilesAsync(userId, page, pageSize);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting audio files for user {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while retrieving your audio files",
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Download original audio file
    /// </summary>
    [HttpGet("{audioFileId:guid}/download")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAudio(Guid audioFileId)
    {
        var userId = GetUserId();

        try
        {
            var (stream, fileName, contentType) = await _audioAnalysisService.DownloadAudioAsync(audioFileId, userId);

            return File(stream, contentType, fileName, enableRangeProcessing: true);
        }
        catch (FileNotFoundException)
        {
            return NotFound(new AudioErrorResponse
            {
                Error = "NotFound",
                Message = "Audio file not found",
                StatusCode = 404
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading audio {AudioFileId}", audioFileId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while downloading the file",
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Re-analyze an existing audio file with AI (regenerate AI response)
    /// </summary>
    [HttpPost("{audioFileId:guid}/re-analyze")]
    [ProducesResponseType(typeof(AudioAnalysisResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReAnalyzeAudio(
        Guid audioFileId,
        [FromBody] ReAnalyzeAudioRequest? request = null)
    {
        var userId = GetUserId();

        try
        {
            var reAnalyzeRequest = request ?? new ReAnalyzeAudioRequest { AudioFileId = audioFileId };
            reAnalyzeRequest.AudioFileId = audioFileId; // Ensure ID matches route

            var result = await _audioAnalysisService.ReAnalyzeAsync(userId, reAnalyzeRequest);

            _logger.LogInformation("Audio re-analyzed: {AudioFileId} by user {UserId}", audioFileId, userId);

            return Ok(result);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found"))
        {
            return NotFound(new AudioErrorResponse
            {
                Error = "NotFound",
                Message = "Audio file not found",
                StatusCode = 404
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new AudioErrorResponse
            {
                Error = "Forbidden",
                Message = ex.Message,
                StatusCode = 403
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error re-analyzing audio {AudioFileId}", audioFileId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while re-analyzing the audio file",
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Delete an audio file (soft delete)
    /// </summary>
    [HttpDelete("{audioFileId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAudio(Guid audioFileId)
    {
        var userId = GetUserId();

        try
        {
            var deleted = await _audioAnalysisService.DeleteAudioAsync(audioFileId, userId);

            if (!deleted)
            {
                return NotFound(new AudioErrorResponse
                {
                    Error = "NotFound",
                    Message = "Audio file not found",
                    StatusCode = 404
                });
            }

            _logger.LogInformation("Audio deleted: {AudioFileId} by user {UserId}", audioFileId, userId);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting audio {AudioFileId}", audioFileId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while deleting the audio file",
                StatusCode = 500
            });
        }
    }

    /// <summary>
    /// Check upload rate limit status
    /// </summary>
    [HttpGet("upload-limit")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckUploadLimit()
    {
        var userId = GetUserId();

        try
        {
            var (canUpload, remaining, resetTime) = await _audioAnalysisService.CheckUploadLimitAsync(userId);

            return Ok(new
            {
                canUpload,
                remainingUploads = remaining,
                maxUploadsPerDay = 5,
                resetTime,
                message = canUpload
                    ? $"You can upload {remaining} more file(s) today"
                    : $"Upload limit reached. Resets at {resetTime:HH:mm} UTC"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking upload limit for user {UserId}", userId);
            return StatusCode(StatusCodes.Status500InternalServerError, new AudioErrorResponse
            {
                Error = "InternalError",
                Message = "An error occurred while checking upload limit",
                StatusCode = 500
            });
        }
    }

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            // For demo purposes, use a default user ID when not authenticated
            return Guid.Parse("00000000-0000-0000-0000-000000000001");
        }
        return userId;
    }
}
