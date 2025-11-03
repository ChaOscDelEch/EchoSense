using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Microsoft.EntityFrameworkCore;
using EchoSense.Shared.Data;
using EchoSense.Shared.Models;

namespace EchoSense.Api.Services;

public class PdfService : IPdfService
{
    private readonly EchoSenseDbContext _context;
    private readonly IAuditService _auditService;

    public PdfService(EchoSenseDbContext context, IAuditService auditService)
    {
        _context = context;
        _auditService = auditService;
        
        // Configure QuestPDF license
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GenerateReportPdfAsync(Guid reportId)
    {
        var report = await _context.Reports
            .Include(r => r.User)
            .Include(r => r.Files)
            .FirstOrDefaultAsync(r => r.Id == reportId);

        if (report == null)
        {
            throw new KeyNotFoundException("Report not found");
        }

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(12));

                page.Header()
                    .Text("EchoSense - Noise Incident Report")
                    .SemiBold().FontSize(20).FontColor(Colors.Blue.Medium);

                page.Content().PaddingVertical(1, Unit.Centimetre).Column(column =>
                {
                    column.Spacing(20);

                    // Report Information
                    column.Item().Text("Report Information").SemiBold().FontSize(16);
                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text($"Report ID: {report.Id}");
                            col.Item().Text($"Title: {report.Title}");
                            col.Item().Text($"Category: {report.Category}");
                            col.Item().Text($"Status: {report.Status}");
                        });
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text($"Date: {report.Timestamp:yyyy-MM-dd HH:mm:ss} UTC");
                            col.Item().Text($"Created: {report.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
                            if (report.Address != null)
                                col.Item().Text($"Location: {report.Address}");
                        });
                    });

                    if (!string.IsNullOrEmpty(report.Description))
                    {
                        column.Item().Text("Description").SemiBold().FontSize(14);
                        column.Item().Text(report.Description);
                    }

                    // Location Information
                    if (report.Latitude.HasValue && report.Longitude.HasValue)
                    {
                        column.Item().Text("Location Coordinates").SemiBold().FontSize(14);
                        column.Item().Text($"Latitude: {report.Latitude:F6}°");
                        column.Item().Text($"Longitude: {report.Longitude:F6}°");
                    }

                    // Classification Results
                    if (!string.IsNullOrEmpty(report.ClassifiedLabel))
                    {
                        column.Item().Text("AI Classification Results").SemiBold().FontSize(14);
                        column.Item().Text($"Classification: {report.ClassifiedLabel}");
                        if (report.ConfidenceScore.HasValue)
                            column.Item().Text($"Confidence Score: {report.ConfidenceScore:P2}");
                        if (report.ClassificationDate.HasValue)
                            column.Item().Text($"Classification Date: {report.ClassificationDate:yyyy-MM-dd HH:mm:ss} UTC");
                    }

                    // Files Information
                    if (report.Files.Any())
                    {
                        column.Item().Text("Attached Files").SemiBold().FontSize(14);
                        
                        foreach (var file in report.Files)
                        {
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Text($"• {file.FileName} ({file.FileType})");
                                row.ConstantItem(100).AlignRight().Text($"{file.FileSizeBytes / 1024.0:F1} KB");
                            });
                            
                            if (file.FileType == FileType.Audio && file.DurationSeconds.HasValue)
                            {
                                column.Item().Text($"  Duration: {file.DurationSeconds}s, Sample Rate: {file.SampleRate}Hz")
                                    .FontSize(10).FontColor(Colors.Grey.Darken2);
                            }
                            
                            column.Item().Text($"  SHA-256: {file.FileHash}")
                                .FontSize(8).FontColor(Colors.Grey.Medium);
                        }
                    }

                    // Legal Notice
                    column.Item().Text("Legal Notice").SemiBold().FontSize(14);
                    column.Item().Text("This report was generated by EchoSense, an automated noise reporting system. " +
                        "The audio classification results are provided by AI algorithms and should be considered as " +
                        "supplementary evidence. The SHA-256 hashes provided above can be used to verify the " +
                        "integrity of the associated files. This report complies with GDPR data protection requirements " +
                        "and will be automatically deleted after the retention period.")
                        .FontSize(10).FontColor(Colors.Grey.Darken1);

                    // Generation Information
                    column.Item().Text($"Report generated on: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC")
                        .FontSize(10).FontColor(Colors.Grey.Medium);
                });

                page.Footer()
                    .AlignCenter()
                    .Text(x =>
                    {
                        x.Span("EchoSense - Protecting Communities Through Technology - Page ");
                        x.CurrentPageNumber();
                    });
            });
        });

        var pdfBytes = document.GeneratePdf();

        await _auditService.LogActionAsync(report.UserId, AuditAction.PdfGenerated, 
            "PDF report generated", reportId);

        return pdfBytes;
    }
}