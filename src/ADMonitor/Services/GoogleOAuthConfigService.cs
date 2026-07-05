using System.Text.Json;
using ADMonitor.Core.Abstractions;

namespace ADMonitor.Services;

public sealed class GoogleOAuthConfigService : IGoogleOAuthConfig
{
    private const string ConfigFileName = "google-oauth.json";
    private readonly IPreferencesService _preferencesService;
    private string? _cachedClientId;
    private string? _cachedClientSecret;
    private bool _loaded;

    public GoogleOAuthConfigService(IPreferencesService preferencesService)
    {
        _preferencesService = preferencesService;
    }

    public async Task<string?> GetClientIdAsync(CancellationToken cancellationToken = default)
    {
        var prefs = await _preferencesService.GetAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(prefs.GoogleClientId))
            return prefs.GoogleClientId.Trim();

        await EnsureLoadedAsync();
        return string.IsNullOrWhiteSpace(_cachedClientId) ? null : _cachedClientId;
    }

    public async Task<string?> GetClientSecretAsync(CancellationToken cancellationToken = default)
    {
        await EnsureLoadedAsync();
        return string.IsNullOrWhiteSpace(_cachedClientSecret) ? null : _cachedClientSecret;
    }

    private async Task EnsureLoadedAsync()
    {
        if (_loaded)
            return;

        (_cachedClientId, _cachedClientSecret) = await LoadFromAppPackageAsync();
        _loaded = true;
    }

    private static async Task<(string? ClientId, string? ClientSecret)> LoadFromAppPackageAsync()
    {
        try
        {
            await using var stream = await FileSystem.OpenAppPackageFileAsync(ConfigFileName);
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string? clientId = null;
            string? clientSecret = null;

            if (root.TryGetProperty("clientId", out var clientIdElement))
                clientId = clientIdElement.GetString()?.Trim();

            if (root.TryGetProperty("clientSecret", out var clientSecretElement))
                clientSecret = clientSecretElement.GetString()?.Trim();

            return (clientId, clientSecret);
        }
        catch (FileNotFoundException)
        {
        }
        catch (Exception)
        {
        }

        return (null, null);
    }
}
