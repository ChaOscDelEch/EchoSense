using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using EchoSense.Shared.Data;
using EchoSense.Shared.DTOs;
using EchoSense.Shared.DTOs.Audio;
using EchoSense.Shared.Models;

namespace EchoSense.Api.Services;

public class AudioAnalysisService : IAudioAnalysisService
{
    private readonly EchoSenseDbContext _context;
    private readonly IAiService _aiService;
    private readonly IAuditService _auditService;
    private readonly IAudioConversionService _audioConversionService;
    private readonly HttpClient _httpClient;
    private readonly string _uploadBasePath;

    private const int MaxFileSizeBytes = 50 * 1024 * 1024; // 50MB
    private const int MaxUploadsPerDay = 5; // Free tier limit
    private const int FileRetentionDays = 90;

    private static readonly string[] AllowedExtensions = { ".wav", ".mp3", ".ogg", ".m4a", ".flac" };
    private static readonly string[] AllowedMimeTypes =
    {
        "audio/wav", "audio/wave", "audio/x-wav",
        "audio/mpeg", "audio/mp3",
        "audio/ogg", "application/ogg",
        "audio/m4a", "audio/x-m4a", "audio/mp4",  // M4A can have different MIME types
        "audio/flac"
    };

    public AudioAnalysisService(
        EchoSenseDbContext context,
        IAiService aiService,
        IAuditService auditService,
        IAudioConversionService audioConversionService,
        IHttpClientFactory httpClientFactory,
        IConfiguration config)
    {
        _context = context;
        _aiService = aiService;
        _auditService = auditService;
        _audioConversionService = audioConversionService;
        // Use the named HttpClient configured in Program.cs with proper base URL
        _httpClient = httpClientFactory.CreateClient("MLService");
        _uploadBasePath = config["FileStorage:AudioUploadPath"] ?? "./uploads/audio";

        // Ensure upload directory exists
        Directory.CreateDirectory(_uploadBasePath);
    }

    public async Task<AudioUploadResponse> UploadAndAnalyzeAsync(
        Guid userId,
        Stream audioStream,
        string fileName,
        string contentType,
        AudioAnalysisContext? context = null)
    {
        // 1. Check rate limiting
        var (canUpload, remaining, resetTime) = await CheckUploadLimitAsync(userId);
        if (!canUpload)
        {
            throw new InvalidOperationException($"Daily upload limit exceeded. Resets at {resetTime:HH:mm}");
        }

        // 2. Validate file
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new ArgumentException($"File type not supported. Allowed: {string.Join(", ", AllowedExtensions)}");
        }

        if (!AllowedMimeTypes.Contains(contentType.ToLowerInvariant()))
        {
            throw new ArgumentException($"Invalid content type: {contentType}");
        }

        // 3. Read stream and compute hash
        using var memoryStream = new MemoryStream();
        await audioStream.CopyToAsync(memoryStream);
        var fileBytes = memoryStream.ToArray();

        if (fileBytes.Length > MaxFileSizeBytes)
        {
            throw new ArgumentException($"File size exceeds limit of {MaxFileSizeBytes / 1024 / 1024}MB");
        }

        var fileHash = ComputeFileHash(fileBytes);

        // 4. Check for duplicate
        var existingFile = await _context.AudioFiles
            .FirstOrDefaultAsync(f => f.UserId == userId && f.FileHash == fileHash && !f.IsDeleted);

        if (existingFile != null)
        {
            // Return existing analysis
            return await BuildUploadResponse(existingFile);
        }

        // 5. Save ORIGINAL file to disk (for legal evidence)
        var audioFileId = Guid.NewGuid();
        var userFolder = Path.Combine(_uploadBasePath, userId.ToString());
        Directory.CreateDirectory(userFolder);

        var filePath = Path.Combine(userFolder, $"{audioFileId}{extension}");
        await File.WriteAllBytesAsync(filePath, fileBytes);

        // 6. Convert to WAV for ML processing (keep original for legal purposes)
        byte[] wavDataForML;
        try
        {
            using var originalStream = new MemoryStream(fileBytes);
            var (wavData, wavHash) = await _audioConversionService.ConvertToWavAsync(originalStream, fileName);
            wavDataForML = wavData;

            // Note: wavHash is generated but we keep the original file hash for database
            // The WAV is temporary for ML processing only
        }
        catch (Exception ex)
        {
            // Clean up and fail
            File.Delete(filePath);
            throw new InvalidOperationException($"Failed to convert audio file: {ex.Message}", ex);
        }

        // 7. Run ML classification (using converted WAV)
        AudioClassificationResult? mlResult;
        try
        {
            mlResult = await CallMLServiceAsync(wavDataForML, fileName);
            if (mlResult == null)
            {
                // ML service is down - block upload as per design decision
                File.Delete(filePath);
                throw new InvalidOperationException("ML classification service is unavailable. Please try again later.");
            }
        }
        catch (Exception ex)
        {
            // Clean up file and re-throw
            File.Delete(filePath);
            await _auditService.LogActionAsync(userId, AuditAction.AiMessageReceived,
                $"ML service error: {ex.Message}");
            throw new InvalidOperationException("Failed to classify audio. ML service unavailable.", ex);
        }

        // 8. Create AudioFile record (stores ORIGINAL file info)
        var audioFile = new AudioFile
        {
            Id = audioFileId,
            UserId = userId,
            FileName = fileName,
            FilePath = filePath,
            FileType = extension.TrimStart('.'),
            MimeType = contentType,
            FileSizeBytes = fileBytes.Length,
            FileHash = fileHash, // Hash of ORIGINAL file for legal chain of custody
            UploadedAt = DateTime.UtcNow,
            MlClassificationJson = JsonSerializer.Serialize(mlResult),
            UploadLocation = context?.Location,
            IncidentTime = context?.IncidentTime,
            BuildingType = context?.BuildingType,
            ExpiresAt = DateTime.UtcNow.AddDays(FileRetentionDays)
        };

        // Always save to database (including demo users)
        _context.AudioFiles.Add(audioFile);

        // 9. Update user rate limit counter
        await IncrementUploadCountAsync(userId);

        // 10. Trigger AI analysis (async, don't wait)
        Guid? conversationId = null;
        try
        {
            var aiResponse = await _aiService.AnalyzeAudioClassificationAsync(userId, mlResult, context);

            // Create AI conversation record
            var conversation = new AiConversation
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                AudioFileId = audioFileId,
                ConversationType = "AudioAnalysis",
                StartedAt = DateTime.UtcNow,
                ModelUsed = "gpt-4o-mini",
                MlClassificationJson = JsonSerializer.Serialize(mlResult),
                AnalysisLocation = context?.Location,
                IncidentTime = context?.IncidentTime,
                BuildingType = context?.BuildingType,
                MessageCount = 2 // System + assistant
            };

            // Add system message
            _context.AiMessages.Add(new AiMessage
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                Role = "system",
                Content = "Audio analysis request",
                Timestamp = DateTime.UtcNow,
                TokensUsed = 0
            });

            // Add assistant response
            _context.AiMessages.Add(new AiMessage
            {
                Id = Guid.NewGuid(),
                ConversationId = conversation.Id,
                Role = "assistant",
                Content = aiResponse,
                Timestamp = DateTime.UtcNow,
                TokensUsed = 800 // Approximate
            });

            _context.AiConversations.Add(conversation);

            audioFile.AiConversationId = conversation.Id;
            audioFile.AnalyzedAt = DateTime.UtcNow;
            conversationId = conversation.Id;
        }
        catch (Exception ex)
        {
            // AI analysis failed, but upload succeeded
            await _auditService.LogActionAsync(userId, AuditAction.AiMessageReceived,
                $"AI analysis failed: {ex.Message}");
        }

        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(userId, AuditAction.AiMessageReceived,
            $"Audio file uploaded: {fileName}, ML: {mlResult.Classification}");

        return new AudioUploadResponse
        {
            AudioFileId = audioFileId,
            FileName = fileName,
            FileSizeBytes = fileBytes.Length,
            UploadedAt = audioFile.UploadedAt,
            MlResult = mlResult,
            AiConversationId = conversationId
        };
    }

    public async Task<AudioAnalysisResponse?> GetAnalysisAsync(Guid audioFileId, Guid userId)
    {
        var audioFile = await _context.AudioFiles
            .Include(f => f.AiConversation)
            .ThenInclude(c => c!.Messages)
            .FirstOrDefaultAsync(f => f.Id == audioFileId && f.UserId == userId && !f.IsDeleted);

        if (audioFile == null) return null;

        var mlResult = string.IsNullOrEmpty(audioFile.MlClassificationJson)
            ? null
            : JsonSerializer.Deserialize<AudioClassificationResult>(audioFile.MlClassificationJson);

        AiAnalysisResult? aiResult = null;
        if (audioFile.AiConversation != null)
        {
            var assistantMessage = audioFile.AiConversation.Messages
                .FirstOrDefault(m => m.Role == "assistant");

            if (assistantMessage != null)
            {
                aiResult = new AiAnalysisResult
                {
                    ConversationId = audioFile.AiConversation.Id,
                    Summary = assistantMessage.Content,
                    GeneratedAt = assistantMessage.Timestamp,
                    TokensUsed = assistantMessage.TokensUsed,
                    LegalAssessment = "", // Parsed from content
                    RelevantLaws = new List<string>(),
                    RecommendedActions = new List<string>(),
                    MeasurementTools = new List<MeasurementToolRecommendation>()
                };
            }
        }

        return new AudioAnalysisResponse
        {
            AudioFileId = audioFile.Id,
            FileName = audioFile.FileName,
            UploadedAt = audioFile.UploadedAt,
            AnalyzedAt = audioFile.AnalyzedAt,
            MlResult = mlResult!,
            AiResult = aiResult,
            Context = new AudioAnalysisContext
            {
                Location = audioFile.UploadLocation,
                IncidentTime = audioFile.IncidentTime,
                BuildingType = audioFile.BuildingType
            },
            Status = aiResult != null ? "completed" : "pending"
        };
    }

    public async Task<AudioAnalysisResponse> ReAnalyzeAsync(Guid userId, ReAnalyzeAudioRequest request)
    {
        var audioFile = await _context.AudioFiles
            .FirstOrDefaultAsync(f => f.Id == request.AudioFileId && f.UserId == userId && !f.IsDeleted);

        if (audioFile == null)
        {
            throw new InvalidOperationException("Audio file not found");
        }

        var mlResult = JsonSerializer.Deserialize<AudioClassificationResult>(audioFile.MlClassificationJson!);
        var context = request.NewContext ?? new AudioAnalysisContext
        {
            Location = audioFile.UploadLocation,
            IncidentTime = audioFile.IncidentTime,
            BuildingType = audioFile.BuildingType
        };

        // Call AI service for new analysis
        var aiResponse = await _aiService.AnalyzeAudioClassificationAsync(userId, mlResult!, context);

        // Check if conversation already exists (update) or create new one
        var existingConversation = await _context.AiConversations
            .FirstOrDefaultAsync(c => c.AudioFileId == audioFile.Id);

        AiConversation conversation;

        if (existingConversation != null)
        {
            // Update existing conversation
            conversation = existingConversation;
            conversation.ModelUsed = "gpt-4o-mini";
            conversation.MlClassificationJson = audioFile.MlClassificationJson;
        }
        else
        {
            // Create new conversation
            conversation = new AiConversation
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                AudioFileId = audioFile.Id,
                ConversationType = "AudioAnalysis",
                StartedAt = DateTime.UtcNow,
                ModelUsed = "gpt-4o-mini",
                MlClassificationJson = audioFile.MlClassificationJson
            };
            _context.AiConversations.Add(conversation);
            audioFile.AiConversationId = conversation.Id;
        }

        // Add new AI message to conversation
        _context.AiMessages.Add(new AiMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = aiResponse,
            Timestamp = DateTime.UtcNow,
            TokensUsed = 800
        });

        audioFile.AnalyzedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return (await GetAnalysisAsync(audioFile.Id, userId))!;
    }

    public async Task<AudioFileListResponse> GetUserAudioFilesAsync(Guid userId, int page = 1, int pageSize = 20)
    {
        var query = _context.AudioFiles
            .Include(f => f.AiConversation!)
                .ThenInclude(c => c.Messages.OrderBy(m => m.Timestamp))
            .Where(f => f.UserId == userId && !f.IsDeleted);

        var totalCount = await query.CountAsync();

        var audioFiles = await query
            .OrderByDescending(f => f.UploadedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var files = audioFiles.Select(f => new AudioFileDto
        {
            Id = f.Id,
            FileName = f.FileName,
            FileType = f.FileType,
            FileSizeBytes = f.FileSizeBytes,
            UploadedAt = f.UploadedAt,
            AnalyzedAt = f.AnalyzedAt,
            HasMlClassification = !string.IsNullOrEmpty(f.MlClassificationJson),
            HasAiAnalysis = f.AiConversationId.HasValue,
            ReportId = f.ReportId,
            Location = f.UploadLocation,
            IncidentTime = f.IncidentTime,
            AiConversationId = f.AiConversationId,
            MlClassification = !string.IsNullOrEmpty(f.MlClassificationJson)
                ? JsonSerializer.Deserialize<AudioClassificationResult>(f.MlClassificationJson)
                : null,
            AiConversation = f.AiConversation != null ? new AiConversationDto
            {
                Id = f.AiConversation.Id,
                UserId = f.AiConversation.UserId,
                StartedAt = f.AiConversation.StartedAt,
                EndedAt = f.AiConversation.EndedAt,
                ConversationType = f.AiConversation.ConversationType,
                MessageCount = f.AiConversation.MessageCount,
                TotalTokensUsed = f.AiConversation.TotalTokensUsed,
                ModelUsed = f.AiConversation.ModelUsed,
                WasHelpful = f.AiConversation.WasHelpful,
                UserRating = f.AiConversation.UserRating,
                Messages = f.AiConversation.Messages.Select(m => new AiMessageDto
                {
                    Id = m.Id,
                    Role = m.Role,
                    Content = m.Content,
                    Timestamp = m.Timestamp,
                    TokensUsed = m.TokensUsed
                }).ToList()
            } : null
        }).ToList();

        var (_, remaining, resetTime) = await CheckUploadLimitAsync(userId);

        return new AudioFileListResponse
        {
            Files = files,
            TotalCount = totalCount,
            RemainingUploadsToday = remaining,
            NextResetTime = resetTime
        };
    }

    public async Task<(Stream stream, string fileName, string contentType)> DownloadAudioAsync(Guid audioFileId, Guid userId)
    {
        var audioFile = await _context.AudioFiles
            .FirstOrDefaultAsync(f => f.Id == audioFileId && f.UserId == userId && !f.IsDeleted);

        if (audioFile == null)
        {
            throw new FileNotFoundException("Audio file not found");
        }

        if (!File.Exists(audioFile.FilePath))
        {
            throw new FileNotFoundException("Physical file not found on disk");
        }

        var stream = new FileStream(audioFile.FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return (stream, audioFile.FileName, audioFile.MimeType ?? "application/octet-stream");
    }

    public async Task<bool> DeleteAudioAsync(Guid audioFileId, Guid userId)
    {
        var audioFile = await _context.AudioFiles
            .FirstOrDefaultAsync(f => f.Id == audioFileId && f.UserId == userId && !f.IsDeleted);

        if (audioFile == null) return false;

        // Soft delete
        audioFile.IsDeleted = true;
        audioFile.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Optionally delete physical file (could be done by background job)
        try
        {
            if (File.Exists(audioFile.FilePath))
            {
                File.Delete(audioFile.FilePath);
            }
        }
        catch
        {
            // Log but don't fail if file deletion fails
        }

        await _auditService.LogActionAsync(userId, AuditAction.ReportDeleted,
            $"Audio file deleted: {audioFile.FileName}");

        return true;
    }

    public async Task<(bool canUpload, int remaining, DateTime? resetTime)> CheckUploadLimitAsync(Guid userId)
    {
        // Demo mode: Skip user check for demo GUID (unauthenticated users)
        if (userId == Guid.Parse("00000000-0000-0000-0000-000000000001"))
        {
            // Allow unlimited uploads in demo mode
            return (canUpload: true, remaining: MaxUploadsPerDay, resetTime: DateTime.UtcNow.Date.AddDays(1));
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        var today = DateTime.UtcNow.Date;
        var lastReset = user.LastUploadResetDate?.Date;

        // Reset counter if it's a new day
        if (lastReset != today)
        {
            user.DailyAudioUploadCount = 0;
            user.LastUploadResetDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        var remaining = MaxUploadsPerDay - user.DailyAudioUploadCount;
        var canUpload = remaining > 0;
        var resetTime = DateTime.UtcNow.Date.AddDays(1); // Midnight UTC

        return (canUpload, Math.Max(0, remaining), resetTime);
    }

    private async Task IncrementUploadCountAsync(Guid userId)
    {
        // Demo mode: Skip increment for demo GUID (unauthenticated users)
        if (userId == Guid.Parse("00000000-0000-0000-0000-000000000001"))
        {
            return; // No need to track upload count for demo users
        }

        var user = await _context.Users.FindAsync(userId);
        if (user != null)
        {
            user.DailyAudioUploadCount++;
            user.LastUploadResetDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }

    private async Task<AudioClassificationResult?> CallMLServiceAsync(byte[] audioData, string fileName)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            using var streamContent = new ByteArrayContent(audioData);
            streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
            content.Add(streamContent, "file", fileName);

            var response = await _httpClient.PostAsync("/classify-audio", content);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<AudioClassificationResult>();
                return result;
            }

            return null;
        }
        catch (HttpRequestException)
        {
            // ML service is down
            return null;
        }
    }

    private async Task<AudioUploadResponse> BuildUploadResponse(AudioFile audioFile)
    {
        var mlResult = JsonSerializer.Deserialize<AudioClassificationResult>(audioFile.MlClassificationJson!);

        return new AudioUploadResponse
        {
            AudioFileId = audioFile.Id,
            FileName = audioFile.FileName,
            FileSizeBytes = audioFile.FileSizeBytes,
            UploadedAt = audioFile.UploadedAt,
            MlResult = mlResult,
            AiConversationId = audioFile.AiConversationId,
            Message = "Duplicate file detected. Returning existing analysis."
        };
    }

    private string ComputeFileHash(byte[] fileBytes)
    {
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(fileBytes);
        return Convert.ToHexString(hashBytes);
    }
}
