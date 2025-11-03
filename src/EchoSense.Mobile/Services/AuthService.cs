using EchoSense.Shared.DTOs;

namespace EchoSense.Mobile.Services;

public class AuthService : IAuthService
{
    private readonly IApiService _apiService;
    private AuthResponse? _currentAuth;

    public AuthService(IApiService apiService)
    {
        _apiService = apiService;
        LoadStoredAuth();
    }

    public bool IsLoggedIn => _currentAuth != null && _currentAuth.ExpiresAt > DateTime.UtcNow;
    public string? CurrentUserEmail => _currentAuth?.Email;
    public string? CurrentUserName => _currentAuth?.Name;

    public async Task<bool> LoginAsync(string email, string password)
    {
        try
        {
            var request = new LoginRequest
            {
                Email = email,
                Password = password
            };

            var response = await _apiService.LoginAsync(request);
            
            _currentAuth = response;
            _apiService.SetAuthToken(response.AccessToken);
            
            await StoreAuthAsync(response);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> RegisterAsync(string name, string email, string password, bool acceptPrivacy)
    {
        try
        {
            var request = new RegisterRequest
            {
                Name = name,
                Email = email,
                Password = password,
                AcceptPrivacyPolicy = acceptPrivacy
            };

            var response = await _apiService.RegisterAsync(request);
            
            _currentAuth = response;
            _apiService.SetAuthToken(response.AccessToken);
            
            await StoreAuthAsync(response);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task LogoutAsync()
    {
        _currentAuth = null;
        await ClearStoredAuthAsync();
    }

    private void LoadStoredAuth()
    {
        try
        {
            var tokenJson = Preferences.Get("auth_token", string.Empty);
            if (!string.IsNullOrEmpty(tokenJson))
            {
                var auth = System.Text.Json.JsonSerializer.Deserialize<AuthResponse>(tokenJson);
                if (auth != null && auth.ExpiresAt > DateTime.UtcNow)
                {
                    _currentAuth = auth;
                    _apiService.SetAuthToken(auth.AccessToken);
                }
            }
        }
        catch
        {
            // Ignore errors loading stored auth
        }
    }

    private async Task StoreAuthAsync(AuthResponse auth)
    {
        try
        {
            var tokenJson = System.Text.Json.JsonSerializer.Serialize(auth);
            Preferences.Set("auth_token", tokenJson);
        }
        catch
        {
            // Ignore storage errors
        }
    }

    private async Task ClearStoredAuthAsync()
    {
        try
        {
            Preferences.Remove("auth_token");
        }
        catch
        {
            // Ignore errors
        }
    }
}

public class LocationService : ILocationService
{
    public async Task<Location?> GetCurrentLocationAsync()
    {
        try
        {
            var location = await Geolocation.Default.GetLocationAsync(new GeolocationRequest
            {
                DesiredAccuracy = GeolocationAccuracy.Medium,
                Timeout = TimeSpan.FromSeconds(10)
            });

            return location;
        }
        catch
        {
            return null;
        }
    }

    public async Task<string?> GetAddressFromCoordinatesAsync(double latitude, double longitude)
    {
        try
        {
            var placemarks = await Geocoding.Default.GetPlacemarksAsync(latitude, longitude);
            var placemark = placemarks?.FirstOrDefault();
            
            if (placemark != null)
            {
                return $"{placemark.Thoroughfare} {placemark.SubThoroughfare}, {placemark.Locality}, {placemark.CountryName}";
            }
        }
        catch
        {
            // Ignore geocoding errors
        }

        return null;
    }
}