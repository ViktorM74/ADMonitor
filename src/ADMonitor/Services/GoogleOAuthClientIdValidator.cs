using ADMonitor.Core.Abstractions;

namespace ADMonitor.Services;

internal static class GoogleOAuthClientIdValidator
{
    private const string Suffix = ".apps.googleusercontent.com";

    public static AuthSignInResult? Validate(string? clientId, out string normalized)
    {
        normalized = (clientId ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(normalized))
            return AuthSignInResult.Fail("Укажите Google Client ID");

        if (normalized.StartsWith('{') || normalized.Contains("\"client_id\"", StringComparison.Ordinal))
            return AuthSignInResult.Fail(
                "Вставьте только Client ID (строка вида 123456-abc.apps.googleusercontent.com), а не JSON-файл целиком");

        if (normalized.Contains('@'))
            return AuthSignInResult.Fail("Указан email, а нужен OAuth Client ID из Google Cloud Console");

        if (normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return AuthSignInResult.Fail("Client ID не должен начинаться с http:// — скопируйте только идентификатор");

        if (!normalized.EndsWith(Suffix, StringComparison.OrdinalIgnoreCase))
            return AuthSignInResult.Fail(
                $"Client ID должен заканчиваться на {Suffix}. Создайте OAuth client типа Desktop app в Google Cloud Console");

        if (normalized.Any(char.IsWhiteSpace))
            return AuthSignInResult.Fail("Client ID содержит пробелы или переносы строк — удалите их");

        if (normalized.Contains("YOUR_DESKTOP", StringComparison.OrdinalIgnoreCase))
            return AuthSignInResult.Fail("Замените placeholder YOUR_DESKTOP_CLIENT_ID на реальный Client ID");

        return null;
    }
}
