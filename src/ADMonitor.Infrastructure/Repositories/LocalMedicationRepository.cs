using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using ADMonitor.Infrastructure.Data;

namespace ADMonitor.Infrastructure.Repositories;

public sealed class LocalMedicationRepository(LocalDatabase database) : IMedicationRepository
{
    public async Task<IReadOnlyList<MedicationCatalogItem>> GetCatalogAsync(CancellationToken cancellationToken = default)
    {
        var rows = await database.Connection
            .Table<MedicationCatalogEntity>()
            .OrderByDescending(x => x.UseCount)
            .ThenByDescending(x => x.LastUsed)
            .ToListAsync();
        return rows.Select(x => x.ToModel()).ToList();
    }

    public async Task RememberMedicationAsync(string name, CancellationToken cancellationToken = default)
    {
        var trimmed = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return;

        var existing = await database.Connection.FindAsync<MedicationCatalogEntity>(trimmed);
        if (existing is null)
        {
            await database.Connection.InsertAsync(new MedicationCatalogEntity
            {
                Name = trimmed,
                LastUsed = DateTime.UtcNow,
                UseCount = 1
            });
            return;
        }

        existing.LastUsed = DateTime.UtcNow;
        existing.UseCount++;
        await database.Connection.UpdateAsync(existing);
    }

    public async Task SaveCatalogItemAsync(MedicationCatalogItem item, CancellationToken cancellationToken = default)
    {
        var trimmed = item.Name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return;

        item.Name = trimmed;
        item.IntakeTimes = MedicationIntakeTimes.FormatList(item.IntakeTimeList);

        var existing = await database.Connection.FindAsync<MedicationCatalogEntity>(trimmed);
        if (existing is null)
        {
            var entity = MedicationCatalogEntity.FromModel(item);
            if (entity.UseCount == 0)
                entity.UseCount = 0;
            entity.LastUsed = DateTime.UtcNow;
            await database.Connection.InsertAsync(entity);
            return;
        }

        existing.Dosage = item.Dosage.Trim();
        existing.IntakeTimes = item.IntakeTimes;
        existing.IntakeType = (int)item.IntakeType;
        existing.LastUsed = DateTime.UtcNow;
        await database.Connection.UpdateAsync(existing);
    }

    public async Task UpdateIntakeTimesAsync(
        string name,
        string intakeTimes,
        CancellationToken cancellationToken = default)
    {
        var trimmed = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return;

        var existing = await database.Connection.FindAsync<MedicationCatalogEntity>(trimmed);
        var item = existing?.ToModel() ?? new MedicationCatalogItem { Name = trimmed };
        item.IntakeTimes = MedicationIntakeTimes.FormatList(MedicationIntakeTimes.ParseList(intakeTimes));
        await SaveCatalogItemAsync(item, cancellationToken);
    }

    public async Task<IReadOnlyList<CycleIntakeTimeGroup>> GetCycleIntakeGroupsAsync(
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var catalog = await GetCatalogAsync(cancellationToken);
        var cycleMeds = catalog.Where(x => x.IsCycle && x.IntakeTimeList.Count > 0).ToList();
        if (cycleMeds.Count == 0)
            return [];

        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);
        var takenRows = await database.Connection
            .Table<MedicationDailyIntakeEntity>()
            .Where(x => x.IntakeDate >= dayStart && x.IntakeDate < dayEnd)
            .ToListAsync();
        var takenIds = takenRows.Select(x => x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var groups = new Dictionary<string, List<CycleIntakeItem>>(StringComparer.Ordinal);
        foreach (var med in cycleMeds)
        {
            foreach (var time in med.IntakeTimeList)
            {
                if (!groups.TryGetValue(time, out var items))
                {
                    items = [];
                    groups[time] = items;
                }

                var id = MedicationDailyIntakeEntity.CreateId(dayStart, time, med.Name);
                items.Add(new CycleIntakeItem
                {
                    MedicationName = med.Name,
                    Dosage = med.Dosage,
                    ScheduledTime = time,
                    IsTaken = takenIds.Contains(id)
                });
            }
        }

        return groups
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new CycleIntakeTimeGroup
            {
                Time = x.Key,
                Items = x.Value
                    .OrderBy(i => i.MedicationName, StringComparer.OrdinalIgnoreCase)
                    .ToList()
            })
            .ToList();
    }

    public async Task SetCycleIntakeTakenAsync(
        DateTime date,
        string scheduledTime,
        string medicationName,
        bool taken,
        CancellationToken cancellationToken = default)
    {
        var trimmedName = medicationName.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName) || string.IsNullOrWhiteSpace(scheduledTime))
            return;

        var day = date.Date;
        var id = MedicationDailyIntakeEntity.CreateId(day, scheduledTime, trimmedName);

        if (!taken)
        {
            await database.Connection.DeleteAsync<MedicationDailyIntakeEntity>(id);
            return;
        }

        await database.Connection.InsertOrReplaceAsync(new MedicationDailyIntakeEntity
        {
            Id = id,
            MedicationName = trimmedName,
            ScheduledTime = scheduledTime,
            IntakeDate = day,
            TakenAt = DateTime.Now
        });

        await RememberMedicationAsync(trimmedName, cancellationToken);

        var catalogItem = await database.Connection.FindAsync<MedicationCatalogEntity>(trimmedName);
        if (catalogItem is not null)
        {
            await SaveEntryAsync(new MedicationEntry
            {
                Name = trimmedName,
                Dosage = catalogItem.Dosage,
                TakenAt = DateTime.Now
            }, cancellationToken);
        }
    }

    public async Task<IReadOnlyList<MedicationEntry>> GetHistoryAsync(CancellationToken cancellationToken = default)
    {
        var rows = await database.Connection
            .Table<MedicationEntryEntity>()
            .OrderByDescending(x => x.TakenAt)
            .ToListAsync();
        return rows.Select(x => x.ToModel()).ToList();
    }

    public async Task SaveEntryAsync(MedicationEntry entry, CancellationToken cancellationToken = default)
    {
        await database.Connection.InsertOrReplaceAsync(MedicationEntryEntity.FromModel(entry));
        await RememberMedicationAsync(entry.Name, cancellationToken);
    }
}
