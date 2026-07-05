using ADMonitor.Core.Models;
using SQLite;

namespace ADMonitor.Infrastructure.Data;

public sealed class LocalDatabase
{
    private readonly Lazy<SQLiteAsyncConnection> _connection;

    public LocalDatabase(string databasePath)
    {
        SQLitePCL.Batteries_V2.Init();
        using (var sync = new SQLiteConnection(databasePath))
        {
            sync.CreateTable<BloodPressureMeasurementEntity>();
            sync.CreateTable<MedicationCatalogEntity>();
            sync.CreateTable<MedicationEntryEntity>();
            sync.CreateTable<MedicationDailyIntakeEntity>();
            sync.CreateTable<PreferencesEntity>();
            TryAddPreferencesColumn(sync, "GoogleEmail", "TEXT");
            TryAddColumn(sync, "med_catalog", "IntakeTimes", "TEXT NOT NULL DEFAULT ''");
            TryAddColumn(sync, "med_catalog", "Dosage", "TEXT NOT NULL DEFAULT ''");
            TryAddColumn(sync, "med_catalog", "IntakeType", "INTEGER NOT NULL DEFAULT 0");
        }

        _connection = new Lazy<SQLiteAsyncConnection>(() => new SQLiteAsyncConnection(databasePath));
    }

    public SQLiteAsyncConnection Connection => _connection.Value;

    private static void TryAddPreferencesColumn(SQLiteConnection connection, string column, string type)
    {
        TryAddColumn(connection, "preferences", column, type);
    }

    private static void TryAddColumn(SQLiteConnection connection, string table, string column, string type)
    {
        try
        {
            connection.Execute($"ALTER TABLE {table} ADD COLUMN {column} {type}");
        }
        catch (SQLiteException)
        {
        }
    }
}

[Table("measurements")]
public sealed class BloodPressureMeasurementEntity
{
    [PrimaryKey]
    public string Id { get; set; } = string.Empty;

    public DateTime MeasuredAt { get; set; }
    public int Systolic { get; set; }
    public int Diastolic { get; set; }
    public int Pulse { get; set; }
    public string Medications { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public bool PendingSync { get; set; }

    public static BloodPressureMeasurementEntity FromModel(BloodPressureMeasurement model) => new()
    {
        Id = model.Id,
        MeasuredAt = model.MeasuredAt,
        Systolic = model.Systolic,
        Diastolic = model.Diastolic,
        Pulse = model.Pulse,
        Medications = model.Medications,
        Notes = model.Notes,
        PendingSync = model.PendingSync
    };

    public BloodPressureMeasurement ToModel() => new()
    {
        Id = Id,
        MeasuredAt = MeasuredAt,
        Systolic = Systolic,
        Diastolic = Diastolic,
        Pulse = Pulse,
        Medications = Medications,
        Notes = Notes,
        PendingSync = PendingSync
    };
}

[Table("med_catalog")]
public sealed class MedicationCatalogEntity
{
    [PrimaryKey]
    public string Name { get; set; } = string.Empty;

    public DateTime LastUsed { get; set; }
    public int UseCount { get; set; }
    public string IntakeTimes { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public int IntakeType { get; set; }

    public static MedicationCatalogEntity FromModel(MedicationCatalogItem model) => new()
    {
        Name = model.Name.Trim(),
        LastUsed = model.LastUsed,
        UseCount = model.UseCount,
        IntakeTimes = MedicationIntakeTimes.FormatList(model.IntakeTimeList),
        Dosage = model.Dosage.Trim(),
        IntakeType = (int)model.IntakeType
    };

    public MedicationCatalogItem ToModel() => new()
    {
        Name = Name,
        LastUsed = LastUsed,
        UseCount = UseCount,
        IntakeTimes = IntakeTimes,
        Dosage = Dosage,
        IntakeType = (MedicationIntakeType)IntakeType
    };
}

[Table("med_daily_intake")]
public sealed class MedicationDailyIntakeEntity
{
    [PrimaryKey]
    public string Id { get; set; } = string.Empty;

    public string MedicationName { get; set; } = string.Empty;
    public string ScheduledTime { get; set; } = string.Empty;
    public DateTime IntakeDate { get; set; }
    public DateTime TakenAt { get; set; }

    public static string CreateId(DateTime date, string scheduledTime, string medicationName) =>
        $"{date:yyyyMMdd}|{scheduledTime}|{medicationName.Trim().ToLowerInvariant()}";
}

[Table("medications")]
public sealed class MedicationEntryEntity
{
    [PrimaryKey]
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public DateTime TakenAt { get; set; }
    public string? MeasurementId { get; set; }
    public bool PendingSync { get; set; }

    public static MedicationEntryEntity FromModel(MedicationEntry model) => new()
    {
        Id = model.Id,
        Name = model.Name,
        Dosage = model.Dosage,
        TakenAt = model.TakenAt,
        MeasurementId = model.MeasurementId,
        PendingSync = model.PendingSync
    };

    public MedicationEntry ToModel() => new()
    {
        Id = Id,
        Name = Name,
        Dosage = Dosage,
        TakenAt = TakenAt,
        MeasurementId = MeasurementId,
        PendingSync = PendingSync
    };
}

[Table("preferences")]
public sealed class PreferencesEntity
{
    [PrimaryKey]
    public int Id { get; set; } = 1;

    public string City { get; set; } = "Минск";
    public int PharmacyProvider { get; set; }
    public string? SpreadsheetId { get; set; }
    public string GoogleClientId { get; set; } = string.Empty;
    public string? GoogleEmail { get; set; }
    public bool IsGoogleConnected { get; set; }
}
