using System.Globalization;
using System.Resources;

namespace ADMonitor.Resources.Strings;

public static class AppResources
{
    private static ResourceManager? _resourceManager;

    public static CultureInfo? Culture { get; set; }

    private static ResourceManager ResourceManager =>
        _resourceManager ??= new ResourceManager(
            "ADMonitor.Resources.Strings.AppResources",
            typeof(AppResources).Assembly);

    public static string TabEntry => GetString(nameof(TabEntry));
    public static string TabHistory => GetString(nameof(TabHistory));
    public static string TabMeds => GetString(nameof(TabMeds));
    public static string TabSettings => GetString(nameof(TabSettings));

    private static string GetString(string name) =>
        ResourceManager.GetString(name, Culture) ?? name;
}
