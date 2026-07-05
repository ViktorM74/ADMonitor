using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using ADMonitor.Infrastructure.Data;

namespace ADMonitor.Infrastructure.Repositories;

public sealed class LocalMeasurementRepository(LocalDatabase database) : IMeasurementRepository
{
    public async Task<IReadOnlyList<BloodPressureMeasurement>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await database.Connection
            .Table<BloodPressureMeasurementEntity>()
            .OrderByDescending(x => x.MeasuredAt)
            .ToListAsync();
        return rows.Select(x => x.ToModel()).ToList();
    }

    public async Task<IReadOnlyList<BloodPressureMeasurement>> GetByPeriodAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var rows = await database.Connection
            .Table<BloodPressureMeasurementEntity>()
            .Where(x => x.MeasuredAt >= from && x.MeasuredAt <= to)
            .OrderByDescending(x => x.MeasuredAt)
            .ToListAsync();
        return rows.Select(x => x.ToModel()).ToList();
    }

    public async Task SaveAsync(BloodPressureMeasurement measurement, CancellationToken cancellationToken = default)
    {
        await database.Connection.InsertOrReplaceAsync(BloodPressureMeasurementEntity.FromModel(measurement));
    }

    public async Task<IReadOnlyList<BloodPressureMeasurement>> GetPendingSyncAsync(CancellationToken cancellationToken = default)
    {
        var rows = await database.Connection
            .Table<BloodPressureMeasurementEntity>()
            .Where(x => x.PendingSync)
            .ToListAsync();
        return rows.Select(x => x.ToModel()).ToList();
    }

    public async Task MarkSyncedAsync(IEnumerable<string> ids, CancellationToken cancellationToken = default)
    {
        foreach (var id in ids)
        {
            var entity = await database.Connection.FindAsync<BloodPressureMeasurementEntity>(id);
            if (entity is null)
                continue;

            entity.PendingSync = false;
            await database.Connection.UpdateAsync(entity);
        }
    }
}
