using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EchoSense.Api.Services;
using EchoSense.Shared.DTOs;
using System.Security.Claims;

namespace EchoSense.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;
    private readonly IFileService _fileService;
    private readonly IClassificationService _classificationService;
    private readonly IPdfService _pdfService;

    public ReportsController(IReportService reportService, IFileService fileService, 
        IClassificationService classificationService, IPdfService pdfService)
    {
        _reportService = reportService;
        _fileService = fileService;
        _classificationService = classificationService;
        _pdfService = pdfService;
    }

    [HttpPost]
    public async Task<ActionResult<ReportResponse>> CreateReport([FromBody] CreateReportRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var userId = GetCurrentUserId();
            var report = await _reportService.CreateReportAsync(userId, request);
            
            return CreatedAtAction(nameof(GetReport), new { id = report.Id }, report);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred while creating the report" });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ReportResponse>> GetReport(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var report = await _reportService.GetReportAsync(id, userId);
            return Ok(report);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Report not found" });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred while retrieving the report" });
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<ReportResponse>>> GetUserReports([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        try
        {
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest(new { message = "Invalid pagination parameters" });
            }

            var userId = GetCurrentUserId();
            var reports = await _reportService.GetUserReportsAsync(userId, page, pageSize);
            return Ok(reports);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred while retrieving reports" });
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteReport(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var success = await _reportService.DeleteReportAsync(id, userId);
            
            if (!success)
            {
                return NotFound(new { message = "Report not found" });
            }

            return NoContent();
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred while deleting the report" });
        }
    }

    [HttpPost("{id}/files")]
    public async Task<ActionResult<Guid>> UploadFile(Guid id, IFormFile file, [FromForm] string fileType = "audio")
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "No file provided" });
            }

            // Validate file size (max 50MB)
            if (file.Length > 50 * 1024 * 1024)
            {
                return BadRequest(new { message = "File size exceeds 50MB limit" });
            }

            // Validate audio file types
            var allowedMimeTypes = new[] { "audio/wav", "audio/mpeg", "audio/mp4", "audio/x-wav" };
            if (fileType == "audio" && !allowedMimeTypes.Contains(file.ContentType))
            {
                return BadRequest(new { message = "Invalid audio file format. Supported: WAV, MP3, M4A" });
            }

            var userId = GetCurrentUserId();
            
            // Verify the user owns this report
            var report = await _reportService.GetReportAsync(id, userId);
            
            var fileId = await _fileService.UploadFileAsync(id, file, fileType);
            
            // If it's an audio file, trigger classification
            if (fileType == "audio")
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        using var fileStream = file.OpenReadStream();
                        var audioData = new byte[fileStream.Length];
                        await fileStream.ReadExactlyAsync(audioData, 0, audioData.Length);
                        
                        var classification = await _classificationService.ClassifyAudioAsync(audioData);
                        await _reportService.UpdateReportClassificationAsync(id, classification);
                    }
                    catch (Exception ex)
                    {
                        // Log error but don't fail the file upload
                        Console.WriteLine($"Classification failed for report {id}: {ex.Message}");
                    }
                });
            }

            return Ok(new { fileId });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Report not found" });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred while uploading the file" });
        }
    }

    [HttpPost("{id}/classify")]
    public async Task<ActionResult<ClassificationResponse>> ClassifyAudio(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var report = await _reportService.GetReportAsync(id, userId);
            
            // Find the first audio file
            var audioFile = report.Files.FirstOrDefault(f => f.FileType == Shared.Models.FileType.Audio);
            if (audioFile == null)
            {
                return BadRequest(new { message = "No audio file found for this report" });
            }

            // Download the audio file and classify it
            using var fileStream = await _fileService.DownloadFileAsync(audioFile.Id);
            var audioData = new byte[fileStream.Length];
            await fileStream.ReadExactlyAsync(audioData, 0, audioData.Length);
            
            var classification = await _classificationService.ClassifyAudioAsync(audioData, audioFile.SampleRate ?? 16000);
            await _reportService.UpdateReportClassificationAsync(id, classification);
            
            return Ok(classification);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Report not found" });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred during classification" });
        }
    }

    [HttpGet("{id}/pdf")]
    public async Task<ActionResult> DownloadPdf(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            
            // Verify the user owns this report
            var report = await _reportService.GetReportAsync(id, userId);
            
            var pdfData = await _pdfService.GenerateReportPdfAsync(id);
            
            return File(pdfData, "application/pdf", $"EchoSense_Report_{id}.pdf");
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Report not found" });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred while generating the PDF" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? 
                          User.FindFirst("sub")?.Value ?? 
                          throw new UnauthorizedAccessException("User ID not found");
        
        return Guid.Parse(userIdString);
    }
}