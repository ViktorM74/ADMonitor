using Microsoft.Maui.Storage;

namespace ADMonitor.Services;

public static class WindowStateService
{
    private const string WidthKey = "window_width";
    private const string HeightKey = "window_height";
    private const string XKey = "window_x";
    private const string YKey = "window_y";

    private const double DefaultWidth = 400;
    private const double DefaultHeight = 720;
    private const double MinWidth = 360;
    private const double MinHeight = 500;

    public static void Restore(Window window)
    {
        if (!OperatingSystem.IsWindows())
            return;

        window.MinimumWidth = MinWidth;
        window.MinimumHeight = MinHeight;
        window.Width = Clamp(Preferences.Get(WidthKey, DefaultWidth), MinWidth, 3200);
        window.Height = Clamp(Preferences.Get(HeightKey, DefaultHeight), MinHeight, 2400);

        if (Preferences.ContainsKey(XKey) && Preferences.ContainsKey(YKey))
        {
            window.X = Preferences.Get(XKey, 100.0);
            window.Y = Preferences.Get(YKey, 100.0);
        }
    }

    public static void Track(Window window)
    {
        if (!OperatingSystem.IsWindows())
            return;

        window.SizeChanged += (_, _) => Persist(window);
        window.Destroying += (_, _) => Persist(window);
        window.HandlerChanged += (_, _) => HookNativeWindow(window);

        if (window.Handler is not null)
            HookNativeWindow(window);
    }

    private static void Persist(Window window)
    {
        if (window.Width > 0)
            Preferences.Set(WidthKey, window.Width);

        if (window.Height > 0)
            Preferences.Set(HeightKey, window.Height);

        Preferences.Set(XKey, window.X);
        Preferences.Set(YKey, window.Y);
    }

    private static double Clamp(double value, double min, double max) =>
        Math.Min(Math.Max(value, min), max);

#if WINDOWS
    private static void HookNativeWindow(Window window)
    {
        if (window.Handler?.PlatformView is not Microsoft.UI.Xaml.Window nativeWindow)
            return;

        var appWindow = nativeWindow.AppWindow;
        appWindow.Changed += (_, args) =>
        {
            if (args.DidSizeChange || args.DidPositionChange)
                Persist(window);
        };
    }
#else
    private static void HookNativeWindow(Window window)
    {
    }
#endif
}
