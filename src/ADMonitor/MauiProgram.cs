using ADMonitor.Core.Abstractions;
using ADMonitor.Infrastructure.Data;
using ADMonitor.Infrastructure.Repositories;
using ADMonitor.Infrastructure.Services;
using ADMonitor.Services;
using ADMonitor.ViewModels;
using ADMonitor.Views;
#if DEBUG
using Microsoft.Extensions.Logging;
#endif

namespace ADMonitor;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "admonitor.db3");
        builder.Services.AddSingleton(new LocalDatabase(dbPath));
        builder.Services.AddSingleton<IMeasurementRepository, LocalMeasurementRepository>();
        builder.Services.AddSingleton<IMedicationRepository, LocalMedicationRepository>();
        builder.Services.AddSingleton<IPreferencesService, PreferencesService>();
        builder.Services.AddSingleton<IGoogleAuthService, GoogleAuthService>();
        builder.Services.AddSingleton<GoogleSheetsService>();
        builder.Services.AddSingleton<ISyncService, SyncService>();
        builder.Services.AddSingleton<IPharmacyUrlBuilder, PharmacyUrlBuilder>();
        builder.Services.AddSingleton<IGoogleOAuthConfig, GoogleOAuthConfigService>();
        builder.Services.AddSingleton<IModalService, ModalService>();
        builder.Services.AddSingleton<AuthHeaderService>();

        builder.Services.AddTransient<EntryViewModel>();
        builder.Services.AddTransient<HistoryViewModel>();
        builder.Services.AddTransient<MedsViewModel>();
        builder.Services.AddTransient<PharmacyViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        builder.Services.AddTransient<EntryPage>();
        builder.Services.AddTransient<HistoryPage>();
        builder.Services.AddTransient<MedsPage>();
        builder.Services.AddTransient<PharmacyPage>();
        builder.Services.AddTransient<SettingsPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
