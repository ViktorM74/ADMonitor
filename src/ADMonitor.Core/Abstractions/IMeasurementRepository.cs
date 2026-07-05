using ADMonitor.Core.Models;

namespace ADMonitor.Core.Abstractions;

public interface IMeasurementRepository
{
    Task<IReadOnlyList<BloodPressureMeasurement>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BloodPressureMeasurement>> GetByPeriodAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
    Task SaveAsync(BloodPressureMeasurement measurement, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BloodPressureMeasurement>> GetPendingSyncAsync(CancellationToken cancellationToken = default);
    Task MarkSyncedAsync(IEnumerable<string> ids, CancellationToken cancellationToken = default);
}
