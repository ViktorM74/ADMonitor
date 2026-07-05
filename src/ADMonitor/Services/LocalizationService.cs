using System.Globalization;
using ADMonitor.Resources.Strings;

namespace ADMonitor.Services;

public static class LocalizationService
{
    private static readonly string[] SupportedCultures = ["en-US", "ru-RU"];

    public static CultureInfo CurrentCulture { get; private set; } = new("en-US");

    public static void Initialize()
    {
        CurrentCulture = ResolveCulture(CultureInfo.CurrentUICulture);
        Apply(CurrentCulture);
    }

    public static void Apply(CultureInfo culture)
    {
        CurrentCulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        AppResources.Culture = culture;
    }

    private static CultureInfo ResolveCulture(CultureInfo systemCulture)
    {
        if (systemCulture.TwoLetterISOLanguageName.Equals("ru", StringComparison.OrdinalIgnoreCase))
            return new CultureInfo("ru-RU");

        return new CultureInfo("en-US");
    }

    public static bool IsSupported(CultureInfo culture) =>
        SupportedCultures.Any(c =>
            c.Equals(culture.Name, StringComparison.OrdinalIgnoreCase) ||
            c.StartsWith(culture.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase));
}
