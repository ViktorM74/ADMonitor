using System.Net.Http.Headers;
using System.Text.Json;
using ADMonitor.Core.Abstractions;

namespace ADMonitor.Services;

public sealed partial class GoogleAuthService : IGoogleAuthService
{
    internal const string MobileRedirectUri = "com.admonitor://oauth2redirect";

    private const string TokenKey = "google_access_token";
    private const string RefreshTokenKey = "google_refresh_token";
    private const string ExpiryKey = "google_token_expiry";
    private const string ClientIdKey = "google_client_id";
    private const string EmailKey = "google_email";

    internal static readonly string[] Scopes =
    [
        "https://www.googleapis.com/auth/spreadsheets",
        "https://www.googleapis.com/auth/drive.file",
        "https://www.googleapis.com/auth/userinfo.email"
    ];

    private readonly IGoogleOAuthConfig _oauthConfig;

    private string? _accessToken;
    private string? _refreshToken;
    private string? _clientId;
    private string? _clientSecret;
    private string? _googleEmail;
    private DateTime _expiryUtc;
    private bool _initialized;

    public GoogleAuthService(IGoogleOAuthConfig oauthConfig)
    {
        _oauthConfig = oauthConfig;
    }

    public string? GoogleEmail => _googleEmail;

    public bool IsAuthenticated =>
        _initialized &&
        ((!string.IsNullOrWhiteSpace(_accessToken) && _expiryUtc > DateTime.UtcNow) ||
         !string.IsNullOrWhiteSpace(_refreshToken));

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
            return;

        await LoadStoredCredentialsAsync();
        _initialized = true;
    }

    public async Task<AuthSignInResult> SignInAsync(CancellationToken cancellationToken = default)
    {
        var clientId = await _oauthConfig.GetClientIdAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return AuthSignInResult.Fail(
                "OAuth не настроен. Скопируйте google-oauth.sample.json в google-oauth.json и укажите Desktop Client ID");
        }

        var validationError = GoogleOAuthClientIdValidator.Validate(clientId, out var normalizedClientId);
        if (validationError is not null)
            return validationError;

        try
        {
            _clientSecret = await _oauthConfig.GetClientSecretAsync(cancellationToken);
            var result = await SignInPlatformAsync(normalizedClientId, cancellationToken);
            if (!result.Success)
                return result;

            _clientId = normalizedClientId;
            await SecureStorage.Default.SetAsync(ClientIdKey, _clientId);

            var emailResult = await FetchGoogleEmailAsync(cancellationToken);
            if (!emailResult.Success)
                return emailResult;

            _initialized = true;
            return AuthSignInResult.Ok();
        }
        catch (TaskCanceledException)
        {
            return AuthSignInResult.Fail("Вход отменён");
        }
        catch (Exception ex)
        {
            return AuthSignInResult.Fail(ex.Message);
        }
    }

    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        _accessToken = null;
        _refreshToken = null;
        _clientId = null;
        _clientSecret = null;
        _googleEmail = null;
        _expiryUtc = DateTime.MinValue;
        _initialized = true;

        SecureStorage.Default.Remove(TokenKey);
        SecureStorage.Default.Remove(RefreshTokenKey);
        SecureStorage.Default.Remove(ExpiryKey);
        SecureStorage.Default.Remove(ClientIdKey);
        SecureStorage.Default.Remove(EmailKey);
        await Task.CompletedTask;
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(_accessToken) && _expiryUtc > DateTime.UtcNow)
            return _accessToken;

        if (await TryRefreshTokenAsync(cancellationToken))
            return _accessToken;

        return null;
    }

    private partial Task<AuthSignInResult> SignInPlatformAsync(string clientId, CancellationToken cancellationToken);

    internal async Task<AuthSignInResult> StoreTokensFromJsonAsync(string json, CancellationToken cancellationToken)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.TryGetProperty("error", out var errorElement))
        {
            var description = root.TryGetProperty("error_description", out var desc)
                ? desc.GetString()
                : errorElement.GetString();
            return AuthSignInResult.Fail(description ?? "Ошибка Google OAuth");
        }

        if (!root.TryGetProperty("access_token", out var accessTokenElement))
            return AuthSignInResult.Fail("Google не вернул access token");

        _accessToken = accessTokenElement.GetString();
        var expiresIn = root.TryGetProperty("expires_in", out var exp) ? exp.GetInt32() : 3600;
        _expiryUtc = DateTime.UtcNow.AddSeconds(expiresIn - 60);

        await SecureStorage.Default.SetAsync(TokenKey, _accessToken ?? string.Empty);
        await SecureStorage.Default.SetAsync(ExpiryKey, _expiryUtc.ToString("O"));

        if (root.TryGetProperty("refresh_token", out var refresh))
        {
            _refreshToken = refresh.GetString();
            await SecureStorage.Default.SetAsync(RefreshTokenKey, _refreshToken ?? string.Empty);
        }

        if (string.IsNullOrWhiteSpace(_accessToken))
            return AuthSignInResult.Fail("Пустой access token");

        return AuthSignInResult.Ok();
    }

    internal async Task<AuthSignInResult> ExchangeCodeAsync(
        string clientId,
        string code,
        string redirectUri,
        CancellationToken cancellationToken)
    {
        using var http = new HttpClient();
        var form = new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = clientId,
            ["redirect_uri"] = redirectUri,
            ["grant_type"] = "authorization_code"
        };

        if (!string.IsNullOrWhiteSpace(_clientSecret))
            form["client_secret"] = _clientSecret;

        var tokenResponse = await http.PostAsync(
            "https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(form),
            cancellationToken);

        var json = await tokenResponse.Content.ReadAsStringAsync(cancellationToken);
        if (!tokenResponse.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("error_description", out var desc))
                return AuthSignInResult.Fail(desc.GetString() ?? "Не удалось получить token");
            if (root.TryGetProperty("error", out var err))
                return AuthSignInResult.Fail(err.GetString() ?? "Не удалось получить token");
            return AuthSignInResult.Fail($"HTTP {(int)tokenResponse.StatusCode}: не удалось получить token");
        }

        var result = await StoreTokensFromJsonAsync(json, cancellationToken);
        if (result.Success)
            await FetchGoogleEmailAsync(cancellationToken);

        return result;
    }

    private async Task<AuthSignInResult> FetchGoogleEmailAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_accessToken))
            return AuthSignInResult.Fail("Нет access token для получения email");

        using var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

        using var response = await http.GetAsync("https://www.googleapis.com/oauth2/v2/userinfo", cancellationToken);
        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            return AuthSignInResult.Fail("Не удалось получить email Google-аккаунта");

        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("email", out var emailElement))
            return AuthSignInResult.Fail("Google не вернул email");

        _googleEmail = emailElement.GetString();
        if (string.IsNullOrWhiteSpace(_googleEmail))
            return AuthSignInResult.Fail("Пустой email Google-аккаунта");

        await SecureStorage.Default.SetAsync(EmailKey, _googleEmail);
        return AuthSignInResult.Ok();
    }

    private async Task LoadStoredCredentialsAsync()
    {
        try
        {
            _accessToken = await SecureStorage.Default.GetAsync(TokenKey);
            _refreshToken = await SecureStorage.Default.GetAsync(RefreshTokenKey);
            _clientId = await SecureStorage.Default.GetAsync(ClientIdKey);
            _googleEmail = await SecureStorage.Default.GetAsync(EmailKey);
            var expiry = await SecureStorage.Default.GetAsync(ExpiryKey);
            if (DateTime.TryParse(expiry, out var parsed))
                _expiryUtc = parsed;
        }
        catch
        {
            _accessToken = null;
            _refreshToken = null;
            _googleEmail = null;
        }
    }

    private async Task<bool> TryRefreshTokenAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_refreshToken) || string.IsNullOrWhiteSpace(_clientId))
            return false;

        var clientSecret = _clientSecret ?? await _oauthConfig.GetClientSecretAsync(cancellationToken);

        using var http = new HttpClient();
        var form = new Dictionary<string, string>
        {
            ["client_id"] = _clientId,
            ["refresh_token"] = _refreshToken,
            ["grant_type"] = "refresh_token"
        };

        if (!string.IsNullOrWhiteSpace(clientSecret))
            form["client_secret"] = clientSecret;

        var response = await http.PostAsync(
            "https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(form),
            cancellationToken);

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            return false;

        var result = await StoreTokensFromJsonAsync(json, cancellationToken);
        return result.Success;
    }
}
