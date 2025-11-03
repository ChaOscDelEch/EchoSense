using Microsoft.EntityFrameworkCore;
using EchoSense.Shared.Data;
using EchoSense.Shared.DTOs;
using EchoSense.Shared.Models;

namespace EchoSense.Api.Services;

public class ReportService : IReportService
{
    private readonly EchoSenseDbContext _context;
    private readonly IAuditService _auditService;

    public ReportService(EchoSenseDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
    }

    public async Task<ReportResponse> CreateReportAsync(Guid userId, CreateReportRequest request)
    {
        var report = new Report
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            Timestamp = request.Timestamp ?? DateTime.UtcNow,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Address = request.Address,
            Status = ReportStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(90)
        };

        _context.Reports.Add(report);
        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(userId, AuditAction.ReportCreated, 
            $"Report created: {report.Title}", report.Id);

        return await MapToReportResponse(report);
    }

    public async Task<ReportResponse> GetReportAsync(Guid reportId, Guid userId)
    {
        var report = await _context.Reports
            .Include(r => r.Files)
            .FirstOrDefaultAsync(r => r.Id == reportId && r.UserId == userId);

        if (report == null)
        {
            throw new KeyNotFoundException("Report not found");
        }

        return await MapToReportResponse(report);
    }

    public async Task<List<ReportResponse>> GetUserReportsAsync(Guid userId, int page = 1, int pageSize = 20)
    {
        var reports = await _context.Reports
            .Include(r => r.Files)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var responses = new List<ReportResponse>();
        foreach (var report in reports)
        {
            responses.Add(await MapToReportResponse(report));
        }

        return responses;
    }

    public async Task<bool> DeleteReportAsync(Guid reportId, Guid userId)
    {
        var report = await _context.Reports
            .FirstOrDefaultAsync(r => r.Id == reportId && r.UserId == userId);

        if (report == null)
        {
            return false;
        }

        _context.Reports.Remove(report);
        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(userId, AuditAction.ReportDeleted, 
            $"Report deleted: {report.Title}", reportId);

        return true;
    }

    public async Task UpdateReportClassificationAsync(Guid reportId, ClassificationResponse classification)
    {
        var report = await _context.Reports.FindAsync(reportId);
        if (report == null)
        {
            throw new KeyNotFoundException("Report not found");
        }

        report.ClassifiedLabel = classification.Label;
        report.ConfidenceScore = classification.Confidence;
        report.ClassificationDate = DateTime.UtcNow;
        report.Status = ReportStatus.Classified;
        report.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(report.UserId, AuditAction.ClassificationCompleted, 
            $"Audio classified as {classification.Label} with {classification.Confidence:P2} confidence", 
            reportId);
    }

    private async Task<ReportResponse> MapToReportResponse(Report report)
    {
        return new ReportResponse
        {
            Id = report.Id,
            Title = report.Title,
            Description = report.Description,
            Category = report.Category,
            Timestamp = report.Timestamp,
            Latitude = report.Latitude,
            Longitude = report.Longitude,
            Address = report.Address,
            ClassifiedLabel = report.ClassifiedLabel,
            ConfidenceScore = report.ConfidenceScore,
            ClassificationDate = report.ClassificationDate,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            Files = report.Files?.Select(f => new ReportFileResponse
            {
                Id = f.Id,
                FileName = f.FileName,
                FileType = f.FileType,
                MimeType = f.MimeType,
                FileSizeBytes = f.FileSizeBytes,
                CreatedAt = f.CreatedAt,
                DurationSeconds = f.DurationSeconds,
                SampleRate = f.SampleRate,
                Channels = f.Channels
            }).ToList() ?? new List<ReportFileResponse>()
        };
    }
}