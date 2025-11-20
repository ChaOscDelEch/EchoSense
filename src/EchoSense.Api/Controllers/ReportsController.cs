using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EchoSense.Api.Services;
using EchoSense.Shared.Data;
using EchoSense.Shared.DTOs;
using System.Security.Claims;
using EchoSense.Shared.Models;
using System.IO;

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
    private readonly EchoSenseDbContext _context;
    private readonly IPdfReportService _pdfReportService;
    private readonly IEmailService _emailService;
    private readonly ILogger<ReportsController> _logger;

    public ReportsController(
        IReportService reportService,
        IFileService fileService,
        IClassificationService classificationService,
        IPdfService pdfService,
        EchoSenseDbContext context,
        IPdfReportService pdfReportService,
        IEmailService emailService,
        ILogger<ReportsController> logger)
    {
        _reportService = reportService;
        _fileService = fileService;
        _classificationService = classificationService;
        _pdfService = pdfService;
        _context = context;
        _pdfReportService = pdfReportService;
        _emailService = emailService;
        _logger = logger;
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

            // Persist generated PDF into ReportFiles
            var fileName = $"EchoSense_Report_{id}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
            await _fileService.SaveReportDocumentAsync(id, pdfData, fileName, "application/pdf", "document");

            return File(pdfData, "application/pdf", fileName);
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

    /// <summary>
    /// Generate and download PDF report for an audio file (NEW - bypasses auth for demo)
    /// </summary>
    [AllowAnonymous]
    [HttpGet("audio/{audioFileId}/download")]
    public async Task<IActionResult> DownloadAudioReport(Guid audioFileId, [FromQuery] string language = "de")
    {
        try
        {
            // Load audio file with all related data
            var audioFile = await _context.AudioFiles
                .Include(a => a.AiConversation)
                    .ThenInclude(c => c!.Messages)
                .FirstOrDefaultAsync(a => a.Id == audioFileId);

            if (audioFile == null)
            {
                return NotFound(new { message = "Audio file not found" });
            }

            // Generate PDF
            _logger.LogInformation("Generating PDF report for audio file {AudioFileId}", audioFileId);
            var pdfBytes = await _pdfReportService.GenerateAudioAnalysisReportAsync(audioFile, language);

            // Ensure a report exists for this audio file
            Guid reportId;
            if (audioFile.ReportId.HasValue)
            {
                reportId = audioFile.ReportId.Value;
            }
            else
            {
                var createRequest = new CreateReportRequest
                {
                    Title = $"Audio Analysis - {audioFile.FileName}",
                    Category = NoiseCategory.Other,
                    Timestamp = DateTime.UtcNow,
                    Address = audioFile.UploadLocation
                };

                // For anonymous requests, associate with the AudioFile's user
                // Temporarily impersonate by setting HttpContext.User if needed; here we bypass by using service with user from audioFile
                var reportEntity = new Report
                {
                    Id = Guid.NewGuid(),
                    UserId = audioFile.UserId,
                    Title = createRequest.Title,
                    Description = null,
                    Category = createRequest.Category,
                    Timestamp = createRequest.Timestamp ?? DateTime.UtcNow,
                    Address = createRequest.Address,
                    Status = ReportStatus.Pending,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    ExpiresAt = DateTime.UtcNow.AddDays(90)
                };
                _context.Reports.Add(reportEntity);
                await _context.SaveChangesAsync();
                reportId = reportEntity.Id;

                // Link the audio to this report for future access
                audioFile.ReportId = reportId;
                _context.AudioFiles.Update(audioFile);
                await _context.SaveChangesAsync();
            }

            // Persist the generated PDF
            var fileName = $"EchoSense_Report_{Path.GetFileNameWithoutExtension(audioFile.FileName)}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
            await _fileService.SaveReportDocumentAsync(reportId, pdfBytes, fileName, "application/pdf", "document");

            // Return as downloadable file
            return File(pdfBytes, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating PDF report for audio file {AudioFileId}", audioFileId);
            return StatusCode(500, new { message = "Error generating report", error = ex.Message });
        }
    }

    [HttpGet("files/{fileId}/download")]
    public async Task<IActionResult> DownloadReportFile(Guid fileId)
    {
        try
        {
            // Verify access by ensuring file belongs to user's report
            var userId = GetCurrentUserId();
            var file = await _context.ReportFiles.Include(f => f.Report).FirstOrDefaultAsync(f => f.Id == fileId);
            if (file == null)
                return NotFound(new { message = "File not found" });

            if (file.Report.UserId != userId)
                return Forbid();

            using var stream = await _fileService.DownloadFileAsync(fileId);
            var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            memory.Position = 0;
            var name = string.IsNullOrWhiteSpace(file.FileName) ? $"file_{fileId}" : file.FileName;
            var mime = string.IsNullOrWhiteSpace(file.MimeType) ? "application/octet-stream" : file.MimeType;
            return File(memory.ToArray(), mime, name);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An error occurred while downloading the file" });
        }
    }

    [HttpPost("{id}/email")]
    public async Task<IActionResult> EmailReport(Guid id, [FromBody] ReportEmailRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var report = await _reportService.GetReportAsync(id, userId);

            string? attachmentPath = null;

            if (request.GenerateNewPdf)
            {
                var pdfData = await _pdfService.GenerateReportPdfAsync(id);
                var fileName = $"EchoSense_Report_{id}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                var fileId = await _fileService.SaveReportDocumentAsync(id, pdfData, fileName, "application/pdf", "document");
                var fileEntity = await _context.ReportFiles.FindAsync(fileId);
                attachmentPath = fileEntity?.FilePath;
            }
            else if (request.AttachLatest)
            {
                var latestDoc = await _context.ReportFiles
                    .Where(f => f.ReportId == id && f.FileType == FileType.Document)
                    .OrderByDescending(f => f.CreatedAt).FirstOrDefaultAsync();
                attachmentPath = latestDoc?.FilePath;
            }

            var subject = string.IsNullOrWhiteSpace(request.Subject) ? $"EchoSense Report {id}" : request.Subject!;
            var html = string.IsNullOrWhiteSpace(request.Message) ? "Your report is attached." : request.Message!;
            var attachments = attachmentPath != null ? new[] { attachmentPath } : Array.Empty<string>();

            await _emailService.SendEmailAsync(request.To, subject, html, attachments);
            return Ok(new { message = "Email queued (pickup directory)." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error emailing report {ReportId}", id);
            return StatusCode(500, new { message = "Error sending email" });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
                          User.FindFirst("sub")?.Value ??
                          throw new UnauthorizedAccessException("User ID not found");

        return Guid.Parse(userIdString);
    }

    [HttpPost("legal/pdf")]
    public async Task<IActionResult> GenerateLegalAdvicePdf([FromBody] EchoSense.Shared.DTOs.LegalAdviceReportRequest request, [FromQuery] string language = "de")
    {
        try
        {
            var userId = GetCurrentUserId();

            // Create a minimal report to attach the legal advice PDF
            var report = new Report
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Title = $"Legal Advice - {DateTime.UtcNow:yyyy-MM-dd HH:mm}",
                Category = NoiseCategory.Other,
                Timestamp = DateTime.UtcNow,
                Status = ReportStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(90)
            };
            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            var pdfBytes = await _pdfReportService.GenerateLegalAdviceReportAsync(request, language);
            var fileName = $"EchoSense_LegalAdvice_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
            await _fileService.SaveReportDocumentAsync(report.Id, pdfBytes, fileName, "application/pdf", "document");

            return File(pdfBytes, "application/pdf", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating legal advice PDF");
            return StatusCode(500, new { message = "Error generating legal advice PDF" });
        }
    }

    [HttpPost("legal/email")]
    public async Task<IActionResult> EmailLegalAdvice([FromBody] LegalAdviceEmailRequest request, [FromQuery] string language = "de")
    {
        try
        {
            var userId = GetCurrentUserId();

            // Create report, generate PDF, save, then email
            var report = new Report
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Title = $"Legal Advice - {DateTime.UtcNow:yyyy-MM-dd HH:mm}",
                Category = NoiseCategory.Other,
                Timestamp = DateTime.UtcNow,
                Status = ReportStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(90)
            };
            _context.Reports.Add(report);
            await _context.SaveChangesAsync();

            var pdfBytes = await _pdfReportService.GenerateLegalAdviceReportAsync(request, language);
            var fileName = $"EchoSense_LegalAdvice_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
            var fileId = await _fileService.SaveReportDocumentAsync(report.Id, pdfBytes, fileName, "application/pdf", "document");
            var fileEntity = await _context.ReportFiles.FindAsync(fileId);

            var subject = string.IsNullOrWhiteSpace(request.Subject) ? "EchoSense Legal Advice" : request.Subject!;
            var html = string.IsNullOrWhiteSpace(request.Message) ? "Your legal advice PDF is attached." : request.Message!;
            var attachments = fileEntity?.FilePath != null ? new[] { fileEntity.FilePath } : Array.Empty<string>();

            await _emailService.SendEmailAsync(request.To, subject, html, attachments);
            return Ok(new { message = "Email queued (pickup directory)." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error emailing legal advice PDF");
            return StatusCode(500, new { message = "Error sending legal advice email" });
        }
    }
}