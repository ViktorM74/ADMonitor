#if ANDROID
using ADMonitor.Core.Abstractions;

namespace ADMonitor.Services;

public sealed partial class GoogleAuthService
{
    private partial async Task<AuthSignInResult> SignInPlatformAsync(string clientId, CancellationToken cancellationToken)
    {
        var scope = Uri.EscapeDataString(string.Join(" ", Scopes));
        var authUrl =
            $"https://accounts.google.com/o/oauth2/v2/auth?response_type=code" +
            $"&client_id={Uri.EscapeDataString(clientId)}" +
            $"&redirect_uri={Uri.EscapeDataString(MobileRedirectUri)}" +
            $"&scope={scope}" +
            $"&access_type=offline" +
            $"&prompt=consent";

        WebAuthenticatorResult result;
        try
        {
            result = await WebAuthenticator.Default.AuthenticateAsync(
                new Uri(authUrl),
                new Uri(MobileRedirectUri));
        }
        catch (TaskCanceledException)
        {
            return AuthSignInResult.Fail("Вход отменён");
        }

        if (!result.Properties.TryGetValue("code", out var code) || string.IsNullOrWhiteSpace(code))
        {
            if (result.Properties.TryGetValue("error", out var error))
            {
                var description = result.Properties.TryGetValue("error_description", out var desc)
                    ? desc
                    : error;
                return AuthSignInResult.Fail(description ?? "Ошибка Google OAuth");
            }

            return AuthSignInResult.Fail("Google не вернул authorization code");
        }

        _clientId = clientId;
        return await ExchangeCodeAsync(clientId, code, MobileRedirectUri, cancellationToken);
    }
}
#endif
