namespace ADMonitor.Core.Models;

public sealed class MedicationEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public DateTime TakenAt { get; set; } = DateTime.Now;
    public string? MeasurementId { get; set; }
    public bool PendingSync { get; set; } = true;

    public string DisplayText =>
        string.IsNullOrWhiteSpace(Dosage)
            ? Name
            : $"{Name} {Dosage}";

    public string JournalLine => $"{TakenAt:HH:mm} — {DisplayText}";
}
