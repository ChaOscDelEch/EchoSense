using System.ComponentModel.DataAnnotations;

namespace EchoSense.Shared.DTOs;

public class LegalAdviceReportRequest
{
    // Context inputs
    [Required]
    public string NoiseType { get; set; } = string.Empty; // e.g., construction, music

    [Required]
    public string TimeOfDay { get; set; } = string.Empty; // HH:mm

    [Range(1, 10080)]
    public int DurationMinutes { get; set; } // 1..7 days

    [Required]
    public string LocationType { get; set; } = string.Empty; // residential/apartment/etc.

    [Range(0, 100)]
    public int PreviousComplaints { get; set; }

    // Generated legal advice sections
    [Required]
    public string Advice { get; set; } = string.Empty;

    [Required]
    public string LegalBasis { get; set; } = string.Empty;

    [Required]
    public string NextSteps { get; set; } = string.Empty;

    [Required]
    public string TenantRights { get; set; } = string.Empty;
}
