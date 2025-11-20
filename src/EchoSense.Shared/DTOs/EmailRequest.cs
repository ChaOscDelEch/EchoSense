using System.ComponentModel.DataAnnotations;

namespace EchoSense.Shared.DTOs;

public class ReportEmailRequest
{
    [Required]
    [EmailAddress]
    public string To { get; set; } = string.Empty;

    public string? Subject { get; set; }
    public string? Message { get; set; }

    // If true, generate a fresh PDF first and attach
    public bool GenerateNewPdf { get; set; } = true;

    // If true (and not generating new), attach latest existing document file
    public bool AttachLatest { get; set; } = false;
}

public class LegalAdviceEmailRequest : LegalAdviceReportRequest
{
    [Required]
    [EmailAddress]
    public string To { get; set; } = string.Empty;

    public string? Subject { get; set; }
    public string? Message { get; set; }
}
