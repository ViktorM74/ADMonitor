using ADMonitor.Core.Models;

namespace ADMonitor.Core.Abstractions;

public interface IPreferencesService
{
    Task<AppPreferences> GetAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppPreferences preferences, CancellationToken cancellationToken = default);
}
