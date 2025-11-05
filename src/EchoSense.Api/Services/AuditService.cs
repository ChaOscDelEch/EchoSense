using Microsoft.EntityFrameworkCore;
using EchoSense.Shared.Data;
using EchoSense.Shared.Models;

namespace EchoSense.Api.Services;

public class AuditService : IAuditService
{
    private readonly EchoSenseDbContext _context;

    public AuditService(EchoSenseDbContext context)
    {
        _context = context;
    }

    public async Task LogActionAsync(Guid? userId, AuditAction action, string? description = null,
        Guid? reportId = null, string? ipAddress = null, string? userAgent = null)
    {
        // Skip audit logging for demo users (no foreign key constraints)
        if (userId == Guid.Parse("00000000-0000-0000-0000-000000000001"))
        {
            return; // No audit logs for demo users
        }

        var auditLog = new AuditLog
        {
            UserId = userId,
            ReportId = reportId,
            Action = action,
            Description = description,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            Timestamp = DateTime.UtcNow,
            Success = true
        };

        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();
    }
}