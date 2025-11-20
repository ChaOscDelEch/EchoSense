using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Blazored.LocalStorage;
using EchoSense.Shared.DTOs;
using EchoSense.Shared.DTOs.Audio;
using EchoSense.Shared.Models;

namespace EchoSense.BlazorApp.Services;

public interface IApiService
{
    Task<bool> RegisterAsync(RegisterRequest request);
    Task<string?> LoginAsync(LoginRequest request);
    Task<bool> IsAuthenticated();
    Task LogoutAsync();
    Task<List<Report>> GetReportsAsync();
    Task<Report?> GetReportAsync(int id);
    Task<Report?> CreateReportAsync(CreateReportRequest request);
    Task<bool> UpdateReportAsync(int id, UpdateReportRequest request);
    Task<bool> DeleteReportAsync(int id);
    Task<UserProfileResponse?> GetCurrentUserAsync();
    Task<AudioFileListResponse?> GetAudioFilesAsync(int page = 1, int pageSize = 20);
    Task<byte[]?> DownloadAudioReportPdfAsync(Guid audioFileId, string language = "de");
}

public class ApiService : IApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILocalStorageService _localStorage;
    private const string ApiBaseUrl = "http://localhost:5000/api/";
    private const string TokenKey = "authToken";

    public ApiService(HttpClient httpClient, ILocalStorageService localStorage)
    {
        _httpClient = httpClient;
        _localStorage = localStorage;
        _httpClient.BaseAddress = new Uri(ApiBaseUrl);
    }

    public async Task<bool> RegisterAsync(RegisterRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("auth/register", request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Registration error: {ex.Message}");
            return false;
        }
    }

    public async Task<string?> LoginAsync(LoginRequest request)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("auth/login", request);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
                if (!string.IsNullOrEmpty(result?.AccessToken))
                {
                    await _localStorage.SetItemAsync(TokenKey, result.AccessToken);
                    SetAuthorizationHeader(result.AccessToken);
                    return result.AccessToken;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Login error: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> IsAuthenticated()
    {
        try
        {
            var token = await _localStorage.GetItemAsync<string>(TokenKey);
            if (!string.IsNullOrEmpty(token))
            {
                SetAuthorizationHeader(token);

                // Verify token is still valid by calling a protected endpoint
                var response = await _httpClient.GetAsync("auth/me");
                return response.IsSuccessStatusCode;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    public async Task LogoutAsync()
    {
        await _localStorage.RemoveItemAsync(TokenKey);
        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<List<Report>> GetReportsAsync()
    {
        try
        {
            await EnsureAuthenticated();
            var reports = await _httpClient.GetFromJsonAsync<List<Report>>("reports");
            return reports ?? new List<Report>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Get reports error: {ex.Message}");
            return new List<Report>();
        }
    }

    public async Task<Report?> GetReportAsync(int id)
    {
        try
        {
            await EnsureAuthenticated();
            return await _httpClient.GetFromJsonAsync<Report>($"reports/{id}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Get report error: {ex.Message}");
            return null;
        }
    }

    public async Task<Report?> CreateReportAsync(CreateReportRequest request)
    {
        try
        {
            await EnsureAuthenticated();
            var response = await _httpClient.PostAsJsonAsync("reports", request);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<Report>();
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Create report error: {ex.Message}");
            return null;
        }
    }

    public async Task<bool> UpdateReportAsync(int id, UpdateReportRequest request)
    {
        try
        {
            await EnsureAuthenticated();
            var response = await _httpClient.PutAsJsonAsync($"reports/{id}", request);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Update report error: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> DeleteReportAsync(int id)
    {
        try
        {
            await EnsureAuthenticated();
            var response = await _httpClient.DeleteAsync($"reports/{id}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Delete report error: {ex.Message}");
            return false;
        }
    }

    public async Task<UserProfileResponse?> GetCurrentUserAsync()
    {
        try
        {
            await EnsureAuthenticated();
            return await _httpClient.GetFromJsonAsync<UserProfileResponse>("auth/me");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Get current user error: {ex.Message}");
            return null;
        }
    }

    public async Task<AudioFileListResponse?> GetAudioFilesAsync(int page = 1, int pageSize = 20)
    {
        try
        {
            await EnsureAuthenticated();
            return await _httpClient.GetFromJsonAsync<AudioFileListResponse>($"audio?page={page}&pageSize={pageSize}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Get audio files error: {ex.Message}");
            return null;
        }
    }

    public async Task<byte[]?> DownloadAudioReportPdfAsync(Guid audioFileId, string language = "de")
    {
        try
        {
            await EnsureAuthenticated();
            var response = await _httpClient.GetAsync($"reports/audio/{audioFileId}/download?language={language}");

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadAsByteArrayAsync();
            }

            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Download PDF error: {ex.Message}");
            return null;
        }
    }

    private async Task EnsureAuthenticated()
    {
        var token = await _localStorage.GetItemAsync<string>(TokenKey);
        if (!string.IsNullOrEmpty(token))
        {
            SetAuthorizationHeader(token);
        }
    }

    private void SetAuthorizationHeader(string token)
    {
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }
}

// Additional DTOs for internal use
public class CreateReportRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string NoiseType { get; set; } = string.Empty;
    public DateTime IncidentDateTime { get; set; }
    public string? Location { get; set; }
    public double? DecibellLevel { get; set; }
    public int? Duration { get; set; }
}

public class UpdateReportRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Status { get; set; }
}