namespace ADMonitor.Core.Abstractions;

public interface IGoogleAuthService
{
    bool IsAuthenticated { get; }
    string? GoogleEmail { get; }
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task<AuthSignInResult> SignInAsync(CancellationToken cancellationToken = default);
    Task SignOutAsync(CancellationToken cancellationToken = default);
    Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default);
}
