using ADMonitor.Services;
using ADMonitor.Views;

namespace ADMonitor;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("pharmacy", typeof(PharmacyPage));
        Navigated += OnShellNavigated;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await UpdateWindowTitleAsync();
    }

    private async void OnShellNavigated(object? sender, ShellNavigatedEventArgs e) =>
        await UpdateWindowTitleAsync();

    private static async Task UpdateWindowTitleAsync()
    {
        var service = Application.Current?.Handler?.MauiContext?.Services.GetService<AuthHeaderService>();
        if (service is not null)
            await service.UpdateAsync();
    }
}
