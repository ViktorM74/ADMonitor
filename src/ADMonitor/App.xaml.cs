namespace ADMonitor;

public partial class App : Application
{
    public App()
    {
        Services.LocalizationService.Initialize();
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell());
        Services.WindowStateService.Restore(window);
        Services.WindowStateService.Track(window);
        return window;
    }
}
