namespace ADMonitor.Core.Abstractions;

public sealed class AuthSignInResult
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }

    public static AuthSignInResult Ok() => new() { Success = true };

    public static AuthSignInResult Fail(string message) =>
        new() { Success = false, ErrorMessage = message };
}
