using System.Text;
using System.Text.Json;
using EchoSense.Shared.DTOs;

namespace EchoSense.Api.Services;

public class ClassificationService : IClassificationService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ClassificationService> _logger;

    public ClassificationService(IHttpClientFactory httpClientFactory, ILogger<ClassificationService> logger)
    {
        _httpClient = httpClientFactory.CreateClient("MLService");
        _logger = logger;
    }

    public async Task<ClassificationResponse> ClassifyAudioAsync(byte[] audioData, int sampleRate = 16000)
    {
        try
        {
            var request = new
            {
                audio_data = Convert.ToBase64String(audioData),
                sample_rate = sampleRate,
                format = "wav"
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/classify", content);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("ML service returned error: {StatusCode}", response.StatusCode);
                
                // Fallback classification
                return new ClassificationResponse
                {
                    Label = "Unknown",
                    Confidence = 0.0,
                    AllPredictions = new Dictionary<string, double> { { "Unknown", 1.0 } },
                    ModelVersion = "fallback-v1.0",
                    ProcessedAt = DateTime.UtcNow
                };
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<MLServiceResponse>(responseJson);

            return new ClassificationResponse
            {
                Label = result?.prediction ?? "Unknown",
                Confidence = result?.confidence ?? 0.0,
                AllPredictions = result?.all_predictions ?? new Dictionary<string, double>(),
                ModelVersion = result?.model_version ?? "unknown",
                ProcessedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during audio classification");
            
            // Fallback classification
            return new ClassificationResponse
            {
                Label = "Error",
                Confidence = 0.0,
                AllPredictions = new Dictionary<string, double> { { "Error", 1.0 } },
                ModelVersion = "error-fallback",
                ProcessedAt = DateTime.UtcNow
            };
        }
    }

    private class MLServiceResponse
    {
        public string? prediction { get; set; }
        public double confidence { get; set; }
        public Dictionary<string, double>? all_predictions { get; set; }
        public string? model_version { get; set; }
    }
}