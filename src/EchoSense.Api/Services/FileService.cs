using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using EchoSense.Shared.Data;
using EchoSense.Shared.Models;

namespace EchoSense.Api.Services;

public class FileService : IFileService
{
    private readonly EchoSenseDbContext _context;
    private readonly IConfiguration _config;
    private readonly IAuditService _auditService;
    private readonly string _uploadPath;

    public FileService(EchoSenseDbContext context, IConfiguration config, IAuditService auditService)
    {
        _context = context;
        _config = config;
        _auditService = auditService;
        _uploadPath = _config["FileStorage:LocalPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "uploads");

        // Ensure upload directory exists
        Directory.CreateDirectory(_uploadPath);
    }

    public async Task<Guid> UploadFileAsync(Guid reportId, IFormFile file, string fileType)
    {
        var report = await _context.Reports.FindAsync(reportId);
        if (report == null)
        {
            throw new KeyNotFoundException("Report not found");
        }

        var fileId = Guid.NewGuid();
        var fileName = $"{fileId}_{Path.GetFileName(file.FileName)}";
        var filePath = Path.Combine(_uploadPath, fileName);

        // Calculate SHA-256 hash while saving
        string fileHash;
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            using (var sha256 = SHA256.Create())
            {
                var buffer = new byte[8192];
                int bytesRead;
                var fileStream = file.OpenReadStream();

                while ((bytesRead = await fileStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await stream.WriteAsync(buffer, 0, bytesRead);
                    sha256.TransformBlock(buffer, 0, bytesRead, buffer, 0);
                }

                sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                fileHash = Convert.ToHexString(sha256.Hash!).ToLowerInvariant();
            }
        }

        // Extract audio metadata if it's an audio file
        int? durationSeconds = null, sampleRate = null, channels = null;
        if (fileType == "audio")
        {
            // In a real implementation, use a library like NAudio or FFMpegCore
            // For now, set defaults
            sampleRate = 16000;
            channels = 1;
            durationSeconds = (int)(file.Length / (sampleRate * channels * 2)); // Rough estimate for 16-bit
        }

        var reportFile = new ReportFile
        {
            Id = fileId,
            ReportId = reportId,
            FileName = file.FileName,
            FilePath = filePath,
            FileType = Enum.Parse<FileType>(fileType, true),
            MimeType = file.ContentType,
            FileSizeBytes = file.Length,
            FileHash = fileHash,
            IsEncrypted = false, // TODO: Implement encryption
            CreatedAt = DateTime.UtcNow,
            DurationSeconds = durationSeconds,
            SampleRate = sampleRate,
            Channels = channels
        };

        _context.ReportFiles.Add(reportFile);
        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(report.UserId, AuditAction.FileUploaded,
            $"File uploaded: {file.FileName}", reportId);

        return fileId;
    }

    public async Task<Stream> DownloadFileAsync(Guid fileId)
    {
        var file = await _context.ReportFiles.FindAsync(fileId);
        if (file == null)
        {
            throw new KeyNotFoundException("File not found");
        }

        if (!File.Exists(file.FilePath))
        {
            throw new FileNotFoundException("Physical file not found");
        }

        return new FileStream(file.FilePath, FileMode.Open, FileAccess.Read);
    }

    public async Task<string> GetFileHashAsync(Guid fileId)
    {
        var file = await _context.ReportFiles.FindAsync(fileId);
        return file?.FileHash ?? throw new KeyNotFoundException("File not found");
    }

    public async Task<bool> DeleteFileAsync(Guid fileId)
    {
        var file = await _context.ReportFiles.FindAsync(fileId);
        if (file == null)
        {
            return false;
        }

        // Delete physical file
        if (File.Exists(file.FilePath))
        {
            File.Delete(file.FilePath);
        }

        // Remove from database
        _context.ReportFiles.Remove(file);
        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(null, AuditAction.FileDeleted,
            $"File deleted: {file.FileName}", file.ReportId);

        return true;
    }

    public async Task<Guid> SaveReportDocumentAsync(Guid reportId, byte[] data, string fileName, string mimeType, string fileType = "document")
    {
        var report = await _context.Reports.FindAsync(reportId);
        if (report == null)
        {
            throw new KeyNotFoundException("Report not found");
        }

        var fileId = Guid.NewGuid();
        var safeName = string.IsNullOrWhiteSpace(fileName) ? $"document_{fileId}.pdf" : fileName;
        var fullName = $"{fileId}_{Path.GetFileName(safeName)}";
        var filePath = Path.Combine(_uploadPath, fullName);

        // Write bytes and compute SHA-256
        string fileHash;
        using (var sha256 = SHA256.Create())
        {
            await File.WriteAllBytesAsync(filePath, data);
            var hash = sha256.ComputeHash(data);
            fileHash = Convert.ToHexString(hash).ToLowerInvariant();
        }

        var reportFile = new ReportFile
        {
            Id = fileId,
            ReportId = reportId,
            FileName = safeName,
            FilePath = filePath,
            FileType = Enum.Parse<FileType>(fileType, true),
            MimeType = mimeType,
            FileSizeBytes = data.LongLength,
            FileHash = fileHash,
            IsEncrypted = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.ReportFiles.Add(reportFile);
        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(report.UserId, AuditAction.FileUploaded,
            $"Generated document saved: {safeName}", reportId);

        return fileId;
    }
}