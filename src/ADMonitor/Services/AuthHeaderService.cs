using ADMonitor.Core.Abstractions;

namespace ADMonitor.Services;

public sealed class AuthHeaderService
{
    public const string NotAuthorizedText = "не авторизировано";

    private readonly IGoogleAuthService _googleAuthService;

    public AuthHeaderService(IGoogleAuthService googleAuthService)
    {
        _googleAuthService = googleAuthService;
    }

    public async Task<string> GetTitleTextAsync(CancellationToken cancellationToken = default)
    {
        await _googleAuthService.InitializeAsync(cancellationToken);

        return _googleAuthService.IsAuthenticated &&
               !string.IsNullOrWhiteSpace(_googleAuthService.GoogleEmail)
            ? _googleAuthService.GoogleEmail!
            : NotAuthorizedText;
    }

    public async Task UpdateAsync(CancellationToken cancellationToken = default)
    {
        var title = await GetTitleTextAsync(cancellationToken);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (Application.Current?.Windows is null)
                return;

            foreach (var window in Application.Current.Windows)
                window.Title = title;
        });
    }
}
