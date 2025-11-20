using EchoSense.Shared.DTOs;
using EchoSense.Shared.DTOs.Audio;

namespace EchoSense.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken);
    Task<bool> ValidateTokenAsync(string token);
    Task LogoutAsync(Guid userId);
    Task<UserProfileResponse> GetUserByIdAsync(Guid userId);
}

public interface IReportService
{
    Task<ReportResponse> CreateReportAsync(Guid userId, CreateReportRequest request);
    Task<ReportResponse> GetReportAsync(Guid reportId, Guid userId);
    Task<List<ReportResponse>> GetUserReportsAsync(Guid userId, int page = 1, int pageSize = 20);
    Task<bool> DeleteReportAsync(Guid reportId, Guid userId);
    Task UpdateReportClassificationAsync(Guid reportId, ClassificationResponse classification);
}

public interface IFileService
{
    Task<Guid> UploadFileAsync(Guid reportId, IFormFile file, string fileType);
    Task<Stream> DownloadFileAsync(Guid fileId);
    Task<string> GetFileHashAsync(Guid fileId);
    Task<bool> DeleteFileAsync(Guid fileId);
    Task<Guid> SaveReportDocumentAsync(Guid reportId, byte[] data, string fileName, string mimeType, string fileType = "document");
}

public interface IAuditService
{
    Task LogActionAsync(Guid? userId, Shared.Models.AuditAction action, string? description = null,
        Guid? reportId = null, string? ipAddress = null, string? userAgent = null);
}

public interface IClassificationService
{
    Task<ClassificationResponse> ClassifyAudioAsync(byte[] audioData, int sampleRate = 16000);
}

public interface IPdfService
{
    Task<byte[]> GenerateReportPdfAsync(Guid reportId);
}

public interface IAiService
{
    Task<AiChatResponse> ChatAsync(Guid userId, AiChatRequest request);
    Task<AiConversationDto?> GetConversationAsync(Guid conversationId, Guid userId);
    Task<List<AiConversationDto>> GetUserConversationsAsync(Guid userId, int page = 1, int pageSize = 20);
    Task<bool> RateConversationAsync(Guid conversationId, Guid userId, int rating, string? feedback = null);
    Task<bool> UpdateUserConsentAsync(Guid userId, bool hasConsent);
    Task<bool> HasUserConsentAsync(Guid userId);

    // Audio analysis AI methods
    Task<string> AnalyzeAudioClassificationAsync(Guid userId, AudioClassificationResult mlResult, AudioAnalysisContext? context = null);
}

public interface IPdfReportService
{
    Task<byte[]> GenerateAudioAnalysisReportAsync(EchoSense.Shared.Models.AudioFile audioFile, string language = "de");
    Task<byte[]> GenerateLegalAdviceReportAsync(EchoSense.Shared.DTOs.LegalAdviceReportRequest request, string language = "de");
}

public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string subject, string htmlBody, IEnumerable<string>? attachmentPaths = null);
}