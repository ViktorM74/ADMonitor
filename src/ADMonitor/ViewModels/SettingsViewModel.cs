using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using ADMonitor.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ADMonitor.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private const string OAuthSetupMessage =
        "1. Откройте Google Cloud Console → Credentials\n" +
        "2. Create Credentials → OAuth client ID → Desktop app\n" +
        "3. Скопируйте Client ID (…apps.googleusercontent.com)\n" +
        "4. Вставьте в поле «Client ID» ниже\n\n" +
        "Либо создайте файл Resources/Raw/google-oauth.json и пересоберите приложение.";

    private readonly IPreferencesService _preferencesService;
    private readonly IGoogleAuthService _googleAuthService;
    private readonly IGoogleOAuthConfig _oauthConfig;
    private readonly ISyncService _syncService;
    private readonly AuthHeaderService _authHeaderService;

    [ObservableProperty]
    private string _city = "Минск";

    [ObservableProperty]
    private PharmacyProvider _pharmacyProvider = PharmacyProvider.TabletkaBy;

    [ObservableProperty]
    private string _googleClientId = string.Empty;

    [ObservableProperty]
    private string? _googleAccountEmail;

    [ObservableProperty]
    private bool _isGoogleConnected;

    [ObservableProperty]
    private bool _isOAuthConfigured;

    [ObservableProperty]
    private string _oauthSetupHint = string.Empty;

    [ObservableProperty]
    private bool _showClientIdField = true;

    [ObservableProperty]
    private bool _showAdvancedOAuth;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public SettingsViewModel(
        IPreferencesService preferencesService,
        IGoogleAuthService googleAuthService,
        IGoogleOAuthConfig oauthConfig,
        ISyncService syncService,
        AuthHeaderService authHeaderService)
    {
        _preferencesService = preferencesService;
        _googleAuthService = googleAuthService;
        _oauthConfig = oauthConfig;
        _syncService = syncService;
        _authHeaderService = authHeaderService;
    }

    public IReadOnlyList<PharmacyProvider> Providers { get; } =
        [PharmacyProvider.TabletkaBy, PharmacyProvider.Uteka, PharmacyProvider.Zdravcity];

    public IReadOnlyList<string> Cities { get; } =
    [
        "Минск", "Минск-Советский", "Минск-Центральный", "Гродно", "Брест", "Витебск",
        "Гомель", "Могилев", "Бобруйск", "Барановичи", "Пинск", "Орша", "Молодечно"
    ];

    public bool IsGoogleNotConnected => !IsGoogleConnected;

    public bool IsOAuthNotConfigured => !IsOAuthConfigured;

    public bool IsNotBusy => !IsBusy;

    [RelayCommand]
    private async Task LoadAsync()
    {
        await _googleAuthService.InitializeAsync();
        var prefs = await _preferencesService.GetAsync();
        City = prefs.City;
        PharmacyProvider = prefs.PharmacyProvider;
        GoogleClientId = prefs.GoogleClientId;
        GoogleAccountEmail = _googleAuthService.GoogleEmail ?? prefs.GoogleEmail;
        IsGoogleConnected = _googleAuthService.IsAuthenticated;
        ShowAdvancedOAuth = false;
        await UpdateOAuthConfiguredStateAsync();
        OnPropertyChanged(nameof(IsGoogleNotConnected));
        await _authHeaderService.UpdateAsync();
    }

    partial void OnIsGoogleConnectedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsGoogleNotConnected));
        ShowClientIdField = !value;
    }

    partial void OnIsBusyChanged(bool value) =>
        OnPropertyChanged(nameof(IsNotBusy));

    partial void OnIsOAuthConfiguredChanged(bool value) =>
        OnPropertyChanged(nameof(IsOAuthNotConfigured));

    partial void OnGoogleClientIdChanged(string value) =>
        _ = UpdateOAuthConfiguredStateAsync();

    [RelayCommand]
    private async Task SaveAsync()
    {
        await _preferencesService.SaveAsync(new AppPreferences
        {
            City = City,
            PharmacyProvider = PharmacyProvider,
            GoogleClientId = GoogleClientId,
            GoogleEmail = GoogleAccountEmail,
            IsGoogleConnected = _googleAuthService.IsAuthenticated
        });
        IsGoogleConnected = _googleAuthService.IsAuthenticated;
        await UpdateOAuthConfiguredStateAsync();
        StatusMessage = "Настройки сохранены";
    }

    [RelayCommand]
    private async Task SignInGoogleAsync()
    {
        IsBusy = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(GoogleClientId))
                await SaveAsync();

            await UpdateOAuthConfiguredStateAsync();

            if (!IsOAuthConfigured)
            {
                ShowClientIdField = true;
                StatusMessage = "Укажите Desktop Client ID для входа через Google";
                await ShowAlertAsync("Google OAuth не настроен", OAuthSetupMessage);
                return;
            }

            var result = await _googleAuthService.SignInAsync();
            IsGoogleConnected = result.Success;
            GoogleAccountEmail = _googleAuthService.GoogleEmail;
            StatusMessage = result.Success
                ? $"Вход выполнен: {GoogleAccountEmail}"
                : result.ErrorMessage ?? "Не удалось войти в Google";

            if (!result.Success)
                await ShowAlertAsync("Ошибка входа", StatusMessage);

            if (result.Success)
            {
                await SaveAsync();
                await UpdateOAuthConfiguredStateAsync();
            }

            await _authHeaderService.UpdateAsync();
        }
        catch (Exception ex)
        {
            IsGoogleConnected = false;
            StatusMessage = ex.Message;
            await ShowAlertAsync("Ошибка входа", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SignOutGoogleAsync()
    {
        await _googleAuthService.SignOutAsync();
        IsGoogleConnected = false;
        GoogleAccountEmail = null;
        ShowClientIdField = true;
        StatusMessage = "Выход выполнен";
        await SaveAsync();
        await UpdateOAuthConfiguredStateAsync();
        await _authHeaderService.UpdateAsync();
    }

    [RelayCommand]
    private async Task SyncNowAsync()
    {
        IsBusy = true;
        try
        {
            var ok = await _syncService.SyncAsync();
            StatusMessage = ok ? "Синхронизация завершена" : "Синхронизация недоступна";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ToggleAdvancedOAuth() => ShowAdvancedOAuth = !ShowAdvancedOAuth;

    private async Task UpdateOAuthConfiguredStateAsync()
    {
        IsOAuthConfigured = await HasValidClientIdAsync();
        OauthSetupHint = IsOAuthConfigured
            ? string.Empty
            : "Подключение Google не настроено — укажите Desktop Client ID";
        ShowClientIdField = !IsGoogleConnected;
        OnPropertyChanged(nameof(IsOAuthNotConfigured));
    }

    private async Task<bool> HasValidClientIdAsync()
    {
        if (GoogleOAuthClientIdValidator.Validate(GoogleClientId, out _) is null)
            return true;

        var fromConfig = await _oauthConfig.GetClientIdAsync();
        return fromConfig is not null &&
               GoogleOAuthClientIdValidator.Validate(fromConfig, out _) is null;
    }

    private static async Task ShowAlertAsync(string title, string message)
    {
        var page = Shell.Current?.CurrentPage;
        if (page is not null)
            await page.DisplayAlert(title, message, "OK");
    }
}
