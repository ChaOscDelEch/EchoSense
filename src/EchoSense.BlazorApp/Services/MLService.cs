using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EchoSense.BlazorApp.Services;

public interface IMLService
{
    Task<AudioClassificationResult?> ClassifyAudioAsync(Stream audioStream, string fileName);
    Task<LegalAdviceResult?> GetLegalAdviceAsync(LegalAdviceRequest request);
    Task<bool> IsServiceAvailable();
}

public class MLService : IMLService
{
    private readonly HttpClient _httpClient;
    private const string MLApiBaseUrl = "http://localhost:8000";

    public MLService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(MLApiBaseUrl);
    }

    public async Task<AudioClassificationResult?> ClassifyAudioAsync(Stream audioStream, string fileName)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            using var streamContent = new StreamContent(audioStream);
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
        catch (Exception ex)
        {
            Console.WriteLine($"Audio classification error: {ex.Message}");
            return null;
        }
    }

    public async Task<LegalAdviceResult?> GetLegalAdviceAsync(LegalAdviceRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("/legal-advice", request);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<LegalAdviceResult>();
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Legal advice error: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> IsServiceAvailable()
    {
        try
        {
            var response = await _httpClient.GetAsync("/health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}

// DTOs for ML Service communication
public class AudioClassificationResult
{
    public string Classification { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string NoiseType { get; set; } = string.Empty;
    public double? DecibelEstimate { get; set; }
    public string Timestamp { get; set; } = string.Empty;
    public Dictionary<string, string> FileInfo { get; set; } = new();
}

public class LegalAdviceRequest
{
    [JsonPropertyName("noise_type")]
    public string NoiseType { get; set; } = string.Empty;

    [JsonPropertyName("time_of_day")]
    public string TimeOfDay { get; set; } = string.Empty;

    [JsonPropertyName("duration_minutes")]
    public int DurationMinutes { get; set; }

    [JsonPropertyName("location_type")]
    public string LocationType { get; set; } = "residential";

    [JsonPropertyName("previous_complaints")]
    public int PreviousComplaints { get; set; } = 0;
}

public class LegalAdviceResult
{
    [JsonPropertyName("advice")]
    public string Advice { get; set; } = string.Empty;

    [JsonPropertyName("legal_basis")]
    public string LegalBasis { get; set; } = string.Empty;

    [JsonPropertyName("next_steps")]
    public string NextSteps { get; set; } = string.Empty;

    [JsonPropertyName("urgency_level")]
    public string UrgencyLevel { get; set; } = string.Empty;

    [JsonPropertyName("tenant_rights")]
    public string TenantRights { get; set; } = string.Empty;

    [JsonPropertyName("estimated_case_strength")]
    public string EstimatedCaseStrength { get; set; } = string.Empty;
}