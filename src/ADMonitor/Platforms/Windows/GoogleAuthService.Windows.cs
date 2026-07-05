#if WINDOWS
using ADMonitor.Core.Abstractions;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Requests;
using Google.Apis.Auth.OAuth2.Responses;

namespace ADMonitor.Services;

public sealed partial class GoogleAuthService
{
    private partial Task<AuthSignInResult> SignInPlatformAsync(string clientId, CancellationToken cancellationToken) =>
        Task.Run(async () => await SignInPlatformCoreAsync(clientId, cancellationToken), cancellationToken);

    private async Task<AuthSignInResult> SignInPlatformCoreAsync(string clientId, CancellationToken cancellationToken)
    {
        var receiver = new LocalServerCodeReceiver();
        var redirectUri = receiver.RedirectUri;

        var request = new AuthorizationCodeRequestUrl(new Uri("https://accounts.google.com/o/oauth2/v2/auth"))
        {
            ClientId = clientId,
            Scope = string.Join(" ", Scopes),
            RedirectUri = redirectUri,
            ResponseType = "code"
        };

        AuthorizationCodeResponseUrl response;
        try
        {
            response = await receiver.ReceiveCodeAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (TokenResponseException ex)
        {
            return AuthSignInResult.Fail(ex.Error?.ErrorDescription ?? ex.Message);
        }
        catch (TaskCanceledException)
        {
            return AuthSignInResult.Fail("Вход отменён");
        }
        catch (Exception ex)
        {
            return AuthSignInResult.Fail(ex.Message);
        }

        var code = response.Code;
        if (string.IsNullOrWhiteSpace(code))
        {
            var error = response.Error;
            if (!string.IsNullOrWhiteSpace(error))
                return AuthSignInResult.Fail(response.ErrorDescription ?? error);

            return AuthSignInResult.Fail("Google не вернул authorization code");
        }

        _clientId = clientId;
        return await ExchangeCodeAsync(clientId, code, redirectUri, cancellationToken).ConfigureAwait(false);
    }
}
#endif
