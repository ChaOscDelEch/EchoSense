using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EchoSense.Shared.DTOs;

namespace EchoSense.Mobile.Services;

public interface IApiService
{
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<ReportResponse> CreateReportAsync(CreateReportRequest request);
    Task<List<ReportResponse>> GetReportsAsync(int page = 1, int pageSize = 20);
    Task<bool> UploadAudioFileAsync(Guid reportId, string filePath);
    Task<ClassificationResponse> GetClassificationAsync(Guid reportId);
    Task<byte[]> DownloadPdfAsync(Guid reportId);
    void SetAuthToken(string token);
}

public interface IAuthService
{
    Task<bool> LoginAsync(string email, string password);
    Task<bool> RegisterAsync(string name, string email, string password, bool acceptPrivacy);
    Task LogoutAsync();
    bool IsLoggedIn { get; }
    string? CurrentUserEmail { get; }
    string? CurrentUserName { get; }
}

public interface ILocationService
{
    Task<Location?> GetCurrentLocationAsync();
    Task<string?> GetAddressFromCoordinatesAsync(double latitude, double longitude);
}

public class ApiService : IApiService
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;
    
    public ApiService(IHttpClientFactory httpClientFactory)
    {
        _httpClient = httpClientFactory.CreateClient("EchoSenseAPI");
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public void SetAuthToken(string token)
    {
        _httpClient.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/login", request, _jsonOptions);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Login failed: {response.StatusCode} - {errorContent}");
        }

        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>(_jsonOptions);
        return authResponse ?? throw new InvalidOperationException("Invalid response from server");
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/auth/register", request, _jsonOptions);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Registration failed: {response.StatusCode} - {errorContent}");
        }

        var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>(_jsonOptions);
        return authResponse ?? throw new InvalidOperationException("Invalid response from server");
    }

    public async Task<ReportResponse> CreateReportAsync(CreateReportRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync("/api/reports", request, _jsonOptions);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to create report: {response.StatusCode} - {errorContent}");
        }

        var reportResponse = await response.Content.ReadFromJsonAsync<ReportResponse>(_jsonOptions);
        return reportResponse ?? throw new InvalidOperationException("Invalid response from server");
    }

    public async Task<List<ReportResponse>> GetReportsAsync(int page = 1, int pageSize = 20)
    {
        var response = await _httpClient.GetAsync($"/api/reports?page={page}&pageSize={pageSize}");
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Failed to get reports: {response.StatusCode} - {errorContent}");
        }

        var reports = await response.Content.ReadFromJsonAsync<List<ReportResponse>>(_jsonOptions);
        return reports ?? new List<ReportResponse>();
    }

    public async Task<bool> UploadAudioFileAsync(Guid reportId, string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return false;

            using var content = new MultipartFormDataContent();
            using var fileStream = File.OpenRead(filePath);
            using var fileContent = new StreamContent(fileStream);
            
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
            content.Add(fileContent, "file", Path.GetFileName(filePath));
            content.Add(new StringContent("audio"), "fileType");

            var response = await _httpClient.PostAsync($"/api/reports/{reportId}/files", content);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    public async Task<ClassificationResponse> GetClassificationAsync(Guid reportId)
    {
        var response = await _httpClient.PostAsync($"/api/reports/{reportId}/classify", null);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Classification failed: {response.StatusCode} - {errorContent}");
        }

        var classification = await response.Content.ReadFromJsonAsync<ClassificationResponse>(_jsonOptions);
        return classification ?? throw new InvalidOperationException("Invalid response from server");
    }

    public async Task<byte[]> DownloadPdfAsync(Guid reportId)
    {
        var response = await _httpClient.GetAsync($"/api/reports/{reportId}/pdf");
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"PDF download failed: {response.StatusCode} - {errorContent}");
        }

        return await response.Content.ReadAsByteArrayAsync();
    }
}