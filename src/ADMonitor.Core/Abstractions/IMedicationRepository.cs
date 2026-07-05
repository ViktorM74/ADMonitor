using ADMonitor.Core.Models;

namespace ADMonitor.Core.Abstractions;

public interface IMedicationRepository
{
    Task<IReadOnlyList<MedicationCatalogItem>> GetCatalogAsync(CancellationToken cancellationToken = default);

    Task RememberMedicationAsync(string name, CancellationToken cancellationToken = default);

    Task SaveCatalogItemAsync(MedicationCatalogItem item, CancellationToken cancellationToken = default);

    Task UpdateIntakeTimesAsync(string name, string intakeTimes, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CycleIntakeTimeGroup>> GetCycleIntakeGroupsAsync(
        DateTime date,
        CancellationToken cancellationToken = default);

    Task SetCycleIntakeTakenAsync(
        DateTime date,
        string scheduledTime,
        string medicationName,
        bool taken,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MedicationEntry>> GetHistoryAsync(CancellationToken cancellationToken = default);

    Task SaveEntryAsync(MedicationEntry entry, CancellationToken cancellationToken = default);
}
