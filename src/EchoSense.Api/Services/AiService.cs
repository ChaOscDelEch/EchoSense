using Microsoft.EntityFrameworkCore;
using EchoSense.Shared.Data;
using EchoSense.Shared.DTOs;
using EchoSense.Shared.DTOs.Audio;
using EchoSense.Shared.Models;
using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;

namespace EchoSense.Api.Services;

public class AiService : IAiService
{
    private readonly EchoSenseDbContext _context;
    private readonly IAuditService _auditService;
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpClientFactory;

    // GitHub Models configuration
    private const string GitHubModelsEndpoint = "https://models.inference.ai.azure.com";
    private const string DefaultModel = "gpt-4o-mini"; // Cheap & fast
    private const int MaxTokens = 800; // Limit response length to control costs

    public AiService(
        EchoSenseDbContext context,
        IAuditService auditService,
        IConfiguration config,
        IHttpClientFactory httpClientFactory)
    {
        _context = context;
        _auditService = auditService;
        _config = config;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<AiChatResponse> ChatAsync(Guid userId, AiChatRequest request)
    {
        // Check user consent
        if (!await HasUserConsentAsync(userId))
        {
            throw new UnauthorizedAccessException("User has not consented to AI processing");
        }

        // Get or create conversation
        AiConversation conversation;
        if (request.ConversationId.HasValue)
        {
            conversation = await _context.AiConversations
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == request.ConversationId && c.UserId == userId)
                ?? throw new InvalidOperationException("Conversation not found");
        }
        else
        {
            conversation = new AiConversation
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ReportId = request.ReportId,
                ConversationType = "ReportCopilot",
                StartedAt = DateTime.UtcNow,
                ModelUsed = DefaultModel
            };
            _context.AiConversations.Add(conversation);

            await _auditService.LogActionAsync(userId, AuditAction.AiConversationStarted,
                $"Started AI conversation {conversation.Id}");
        }

        // Add user message
        var userMessage = new AiMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = "user",
            Content = request.Message,
            Timestamp = DateTime.UtcNow
        };
        _context.AiMessages.Add(userMessage);
        conversation.MessageCount++;

        // Get report context if provided
        string systemPrompt = await BuildSystemPromptAsync(request.ReportId);

        // Call GitHub Models API
        var (assistantResponse, tokensUsed) = await CallGitHubModelsAsync(
            systemPrompt,
            conversation.Messages.OrderBy(m => m.Timestamp).ToList(),
            request.Message
        );

        // Add assistant message
        var assistantMessage = new AiMessage
        {
            Id = Guid.NewGuid(),
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = assistantResponse,
            Timestamp = DateTime.UtcNow,
            TokensUsed = tokensUsed,
            ModelUsed = DefaultModel
        };
        _context.AiMessages.Add(assistantMessage);

        conversation.MessageCount++;
        conversation.TotalTokensUsed += tokensUsed;

        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(userId, AuditAction.AiMessageReceived,
            $"AI message in conversation {conversation.Id}, tokens: {tokensUsed}");

        return new AiChatResponse
        {
            ConversationId = conversation.Id,
            Message = assistantResponse,
            Model = DefaultModel,
            TokensUsed = tokensUsed,
            Timestamp = DateTime.UtcNow
        };
    }

    public async Task<AiConversationDto?> GetConversationAsync(Guid conversationId, Guid userId)
    {
        var conversation = await _context.AiConversations
            .Include(c => c.Messages)
            .Where(c => c.Id == conversationId && c.UserId == userId)
            .FirstOrDefaultAsync();

        if (conversation == null) return null;

        return new AiConversationDto
        {
            Id = conversation.Id,
            UserId = conversation.UserId,
            ReportId = conversation.ReportId,
            StartedAt = conversation.StartedAt,
            EndedAt = conversation.EndedAt,
            ConversationType = conversation.ConversationType,
            MessageCount = conversation.MessageCount,
            TotalTokensUsed = conversation.TotalTokensUsed,
            ModelUsed = conversation.ModelUsed,
            WasHelpful = conversation.WasHelpful,
            UserRating = conversation.UserRating,
            Messages = conversation.Messages.OrderBy(m => m.Timestamp).Select(m => new AiMessageDto
            {
                Id = m.Id,
                Role = m.Role,
                Content = m.Content,
                Timestamp = m.Timestamp,
                TokensUsed = m.TokensUsed
            }).ToList()
        };
    }

    public async Task<List<AiConversationDto>> GetUserConversationsAsync(Guid userId, int page = 1, int pageSize = 20)
    {
        var conversations = await _context.AiConversations
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.StartedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new AiConversationDto
            {
                Id = c.Id,
                UserId = c.UserId,
                ReportId = c.ReportId,
                StartedAt = c.StartedAt,
                EndedAt = c.EndedAt,
                ConversationType = c.ConversationType,
                MessageCount = c.MessageCount,
                TotalTokensUsed = c.TotalTokensUsed,
                ModelUsed = c.ModelUsed,
                WasHelpful = c.WasHelpful,
                UserRating = c.UserRating,
                Messages = new List<AiMessageDto>() // Don't load messages for list view
            })
            .ToListAsync();

        return conversations;
    }

    public async Task<bool> RateConversationAsync(Guid conversationId, Guid userId, int rating, string? feedback = null)
    {
        var conversation = await _context.AiConversations
            .FirstOrDefaultAsync(c => c.Id == conversationId && c.UserId == userId);

        if (conversation == null) return false;

        conversation.UserRating = rating;
        conversation.UserFeedback = feedback;
        conversation.WasHelpful = rating >= 3;
        conversation.EndedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdateUserConsentAsync(Guid userId, bool hasConsent)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return false;

        user.HasConsentedToAiProcessing = hasConsent;
        user.AiProcessingConsentDate = hasConsent ? DateTime.UtcNow : null;

        await _context.SaveChangesAsync();

        await _auditService.LogActionAsync(userId,
            hasConsent ? AuditAction.AiConsentGiven : AuditAction.AiConsentRevoked,
            $"AI processing consent {(hasConsent ? "granted" : "revoked")}");

        return true;
    }

    public async Task<bool> HasUserConsentAsync(Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        return user?.HasConsentedToAiProcessing ?? false;
    }

    public async Task<string> AnalyzeAudioClassificationAsync(Guid userId, AudioClassificationResult mlResult, AudioAnalysisContext? context = null)
    {
        // Check user consent
        if (!await HasUserConsentAsync(userId))
        {
            throw new UnauthorizedAccessException("User has not consented to AI processing");
        }

        // Determine language from context (default to English)
        var language = context?.PreferredLanguage?.ToLower() ?? "en";
        var isGerman = language == "de";

        // Build audio analysis prompt in appropriate language
        var prompt = BuildAudioAnalysisPrompt(mlResult, context, isGerman);

        // Call GitHub Models API with specialized system prompt for audio analysis
        var systemPrompt = isGerman
            ? GetGermanSystemPrompt()
            : GetEnglishSystemPrompt();

        var (response, tokensUsed) = await CallGitHubModelsAsync(
            systemPrompt,
            new List<AiMessage>(), // No conversation history for initial analysis
            prompt
        );

        await _auditService.LogActionAsync(userId, AuditAction.AiMessageReceived,
            $"Audio analysis completed, tokens: {tokensUsed}");

        return response;
    }

    private string GetEnglishSystemPrompt()
    {
        return @"You are EchoSense Audio Analysis AI, an expert in German noise regulations and tenant rights.

Your role:
- Analyze audio classification results and provide legal context under German law (TA Lärm, BImSchG)
- Explain technical measurements in simple terms
- Provide actionable recommendations for tenants dealing with noise issues
- Suggest appropriate measurement tools (professional and budget options)
- Guide users on next steps for documentation and complaints

Guidelines:
- Use clear, non-legal language suitable for tenants
- Explain German laws in English with brief German terms in parentheses
- Be specific about legal limits and thresholds
- Recommend both professional measurement tools (Conrad, Amazon) and budget alternatives (AliExpress with disclaimer)
- Keep responses focused and under 600 words
- Never guarantee legal outcomes - emphasize that this is informational guidance

Response Structure:
1. Summary of the noise situation
2. Relevant legal context (TA Lärm limits, times, etc.)
3. Recommended actions
4. Measurement tools (professional + budget)
5. Next steps";
    }

    private string GetGermanSystemPrompt()
    {
        return @"Du bist EchoSense Audio-Analyse-KI, ein Experte für deutsche Lärmschutzverordnungen und Mieterrechte.

Deine Rolle:
- Analysiere Audio-Klassifizierungsergebnisse und biete rechtlichen Kontext nach deutschem Recht (TA Lärm, BImSchG)
- Erkläre technische Messungen in einfachen Worten
- Gib praktische Empfehlungen für Mieter bei Lärmproblemen
- Schlage geeignete Messgeräte vor (professionell und preisgünstig)
- Unterstütze Nutzer bei den nächsten Schritten für Dokumentation und Beschwerden

Richtlinien:
- Verwende klare, verständliche Sprache für Mieter
- Erkläre deutsche Gesetze auf Deutsch
- Sei spezifisch bei gesetzlichen Grenzwerten und Schwellenwerten
- Empfehle professionelle Messgeräte (Conrad, Amazon) und preisgünstige Alternativen (AliExpress mit Hinweis)
- Halte Antworten fokussiert und unter 600 Wörtern
- Garantiere niemals rechtliche Ergebnisse - betone, dass dies informative Beratung ist

Antwortstruktur:
1. Zusammenfassung der Lärmsituation
2. Relevanter rechtlicher Kontext (TA Lärm-Grenzwerte, Zeiten, etc.)
3. Empfohlene Maßnahmen
4. Messgeräte (professionell + preisgünstig)
5. Nächste Schritte";
    }

    private string BuildAudioAnalysisPrompt(AudioClassificationResult mlResult, AudioAnalysisContext? context, bool isGerman)
    {
        var prompt = new StringBuilder();

        if (isGerman)
        {
            prompt.AppendLine("Bitte analysiere diese Audioaufnahme und gib Hinweise:");
            prompt.AppendLine();
            prompt.AppendLine("**ML-Klassifizierungsergebnisse:**");
            prompt.AppendLine($"- Klassifizierung: {mlResult.Classification}");
            prompt.AppendLine($"- Konfidenz: {mlResult.Confidence:P1}");
            prompt.AppendLine($"- Lärmtyp: {mlResult.NoiseType}");

            if (mlResult.DecibelEstimate.HasValue)
            {
                prompt.AppendLine($"- Geschätzter Pegel: {mlResult.DecibelEstimate:F1} dB");
            }

            prompt.AppendLine();

            if (context != null)
            {
                prompt.AppendLine("**Kontext:**");

                if (!string.IsNullOrEmpty(context.Location))
                {
                    prompt.AppendLine($"- Ort: {context.Location}");
                }

                if (context.IncidentTime.HasValue)
                {
                    var time = context.IncidentTime.Value;
                    var timeOfDay = time.Hour switch
                    {
                        >= 22 or < 6 => "Nacht (22:00-06:00) - Strenge Grenzwerte (Nachtruhe)",
                        >= 6 and < 7 => "Früher Morgen (06:00-07:00)",
                        >= 20 and < 22 => "Abend (20:00-22:00)",
                        _ => "Tagsüber (07:00-20:00)"
                    };
                    prompt.AppendLine($"- Zeit: {time:HH:mm} ({timeOfDay})");
                }

                if (!string.IsNullOrEmpty(context.BuildingType))
                {
                    var buildingDesc = context.BuildingType.ToLower() switch
                    {
                        "residential" => "Wohngebiet",
                        "mixed-use" => "Mischgebiet",
                        "commercial" => "Gewerbegebiet",
                        _ => context.BuildingType
                    };
                    prompt.AppendLine($"- Gebäudetyp: {buildingDesc}");
                }

                if (!string.IsNullOrEmpty(context.AdditionalNotes))
                {
                    prompt.AppendLine($"- Notizen: {context.AdditionalNotes}");
                }

                prompt.AppendLine();
            }

            prompt.AppendLine("Bitte gib an:");
            prompt.AppendLine("1. Eine kurze Zusammenfassung der Lärmsituation");
            prompt.AppendLine("2. Relevante deutsche gesetzliche Grenzwerte und Vorschriften (TA Lärm, BImSchG)");
            prompt.AppendLine("3. Beurteilung, ob dies wahrscheinlich gesetzliche Schwellenwerte überschreitet");
            prompt.AppendLine("4. Empfohlene Maßnahmen für den Mieter");
            prompt.AppendLine("5. Messgeräte-Empfehlungen:");
            prompt.AppendLine("   - Professionelle Optionen (Conrad Electronics, Amazon.de)");
            prompt.AppendLine("   - Preisgünstige Alternativen (AliExpress 15-35€ mit Qualitätshinweis)");
            prompt.AppendLine("6. Nächste Schritte für Dokumentation und Beschwerden");
        }
        else
        {
            prompt.AppendLine("Please analyze this audio recording and provide guidance:");
            prompt.AppendLine();
            prompt.AppendLine("**ML Classification Results:**");
            prompt.AppendLine($"- Classification: {mlResult.Classification}");
            prompt.AppendLine($"- Confidence: {mlResult.Confidence:P1}");
            prompt.AppendLine($"- Noise Type: {mlResult.NoiseType}");

            if (mlResult.DecibelEstimate.HasValue)
            {
                prompt.AppendLine($"- Estimated Level: {mlResult.DecibelEstimate:F1} dB");
            }

            prompt.AppendLine();

            if (context != null)
            {
                prompt.AppendLine("**Context:**");

                if (!string.IsNullOrEmpty(context.Location))
                {
                    prompt.AppendLine($"- Location: {context.Location}");
                }

                if (context.IncidentTime.HasValue)
                {
                    var time = context.IncidentTime.Value;
                    var timeOfDay = time.Hour switch
                    {
                        >= 22 or < 6 => "Night (22:00-06:00) - Strict limits apply (Nachtruhe)",
                        >= 6 and < 7 => "Early Morning (06:00-07:00)",
                        >= 20 and < 22 => "Evening (20:00-22:00)",
                        _ => "Daytime (07:00-20:00)"
                    };
                    prompt.AppendLine($"- Time: {time:HH:mm} ({timeOfDay})");
                }

                if (!string.IsNullOrEmpty(context.BuildingType))
                {
                    var buildingDesc = context.BuildingType.ToLower() switch
                    {
                        "residential" => "Residential (Wohngebiet)",
                        "mixed-use" => "Mixed-Use (Mischgebiet)",
                        "commercial" => "Commercial/Industrial (Gewerbegebiet)",
                        _ => context.BuildingType
                    };
                    prompt.AppendLine($"- Building Type: {buildingDesc}");
                }

                if (!string.IsNullOrEmpty(context.AdditionalNotes))
                {
                    prompt.AppendLine($"- Notes: {context.AdditionalNotes}");
                }

                prompt.AppendLine();
            }

            prompt.AppendLine("Please provide:");
            prompt.AppendLine("1. A brief summary of the noise situation");
            prompt.AppendLine("2. Relevant German legal limits and regulations (TA Lärm, BImSchG)");
            prompt.AppendLine("3. Assessment of whether this likely exceeds legal thresholds");
            prompt.AppendLine("4. Recommended actions for the tenant");
            prompt.AppendLine("5. Measurement tool recommendations:");
            prompt.AppendLine("   - Professional options (Conrad Electronics, Amazon.de)");
            prompt.AppendLine("   - Budget alternatives (AliExpress €15-35 with quality disclaimer)");
            prompt.AppendLine("6. Next steps for documentation and complaints");
        }

        return prompt.ToString();
    }

    private async Task<string> BuildSystemPromptAsync(Guid? reportId)
    {
        var basePrompt = @"You are EchoSense AI Copilot, a helpful assistant that explains audio analysis reports to users.

Your role:
- Explain technical audio classification results in simple terms
- Answer questions about report data clearly and concisely
- Provide insights about audio patterns when asked
- Be friendly, professional, and helpful

Guidelines:
- Keep responses under 150 words unless specifically asked for detail
- Use simple language, avoid jargon
- If you don't know something, say so
- Never make up information about the audio content
- Focus on facts from the report data";

        if (!reportId.HasValue)
        {
            return basePrompt;
        }

        var report = await _context.Reports
            .Include(r => r.Files)
            .FirstOrDefaultAsync(r => r.Id == reportId);

        if (report == null)
        {
            return basePrompt;
        }

        var reportContext = $@"

Current Report Context:
- Title: {report.Title}
- Category: {report.Category}
- Classification: {report.ClassifiedLabel ?? "Not yet classified"}
- Confidence: {(report.ConfidenceScore.HasValue ? $"{report.ConfidenceScore:P1}" : "N/A")}
- Created: {report.CreatedAt:g}
- Files: {report.Files.Count} audio file(s)";

        if (report.Files.Any())
        {
            var audioFile = report.Files.First();
            reportContext += $@"
- Audio Duration: {audioFile.DurationSeconds ?? 0} seconds
- Sample Rate: {audioFile.SampleRate ?? 0} Hz";
        }

        return basePrompt + reportContext;
    }

    private async Task<(string response, int tokensUsed)> CallGitHubModelsAsync(
        string systemPrompt,
        List<AiMessage> conversationHistory,
        string userMessage)
    {
        var githubToken = _config["GitHub:PersonalAccessToken"];

        if (string.IsNullOrEmpty(githubToken))
        {
            // Fallback to mock response for development
            return ("I'm currently in demo mode. Please configure your GitHub Personal Access Token to enable AI features.", 0);
        }

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(GitHubModelsEndpoint);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", githubToken);
            client.DefaultRequestHeaders.Add("User-Agent", "EchoSense/1.0");

            var messages = new List<object>
            {
                new { role = "system", content = systemPrompt }
            };

            // Add conversation history (last 5 messages to save tokens)
            foreach (var msg in conversationHistory.TakeLast(5))
            {
                messages.Add(new { role = msg.Role, content = msg.Content });
            }

            // Add current user message
            messages.Add(new { role = "user", content = userMessage });

            var requestBody = new
            {
                model = DefaultModel,
                messages,
                max_tokens = MaxTokens,
                temperature = 0.7
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("/chat/completions", content);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                throw new HttpRequestException($"GitHub Models API error: {response.StatusCode} - {error}");
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<JsonElement>(responseJson);

            var assistantMessage = result.GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? "Sorry, I couldn't generate a response.";

            var tokensUsed = result.GetProperty("usage")
                .GetProperty("total_tokens")
                .GetInt32();

            return (assistantMessage, tokensUsed);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"AI Service Error: {ex.Message}");
            return ("Sorry, I encountered an error. Please try again later.", 0);
        }
    }
}
