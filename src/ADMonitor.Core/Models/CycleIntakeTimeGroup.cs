namespace ADMonitor.Core.Models;

public sealed class CycleIntakeTimeGroup
{
    public required string Time { get; init; }
    public required IList<CycleIntakeItem> Items { get; init; }
}

public sealed class CycleIntakeItem
{
    public required string MedicationName { get; init; }
    public required string Dosage { get; init; }
    public required string ScheduledTime { get; init; }
    public bool IsTaken { get; init; }

    public string DisplayText =>
        string.IsNullOrWhiteSpace(Dosage) ? MedicationName : $"{MedicationName} — {Dosage}";
}
