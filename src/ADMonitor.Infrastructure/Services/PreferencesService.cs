using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using ADMonitor.Infrastructure.Data;

namespace ADMonitor.Infrastructure.Services;

public sealed class PreferencesService(LocalDatabase database) : IPreferencesService
{
    public async Task<AppPreferences> GetAsync(CancellationToken cancellationToken = default)
    {
        var entity = await database.Connection.FindAsync<PreferencesEntity>(1);
        if (entity is null)
        {
            entity = new PreferencesEntity();
            await database.Connection.InsertAsync(entity);
        }

        return new AppPreferences
        {
            City = entity.City,
            PharmacyProvider = (PharmacyProvider)entity.PharmacyProvider,
            SpreadsheetId = entity.SpreadsheetId,
            GoogleClientId = entity.GoogleClientId,
            GoogleEmail = entity.GoogleEmail,
            IsGoogleConnected = entity.IsGoogleConnected
        };
    }

    public async Task SaveAsync(AppPreferences preferences, CancellationToken cancellationToken = default)
    {
        await database.Connection.InsertOrReplaceAsync(new PreferencesEntity
        {
            Id = 1,
            City = preferences.City,
            PharmacyProvider = (int)preferences.PharmacyProvider,
            SpreadsheetId = preferences.SpreadsheetId,
            GoogleClientId = preferences.GoogleClientId,
            GoogleEmail = preferences.GoogleEmail,
            IsGoogleConnected = preferences.IsGoogleConnected
        });
    }
}
