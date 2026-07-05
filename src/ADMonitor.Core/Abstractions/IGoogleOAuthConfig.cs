namespace ADMonitor.Core.Abstractions;

public interface IGoogleOAuthConfig
{
    Task<string?> GetClientIdAsync(CancellationToken cancellationToken = default);

    Task<string?> GetClientSecretAsync(CancellationToken cancellationToken = default);
}
