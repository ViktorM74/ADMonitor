namespace ADMonitor.Core.Models;

public sealed class MedicationCatalogItem
{
    public string Name { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public DateTime LastUsed { get; set; } = DateTime.UtcNow;
    public int UseCount { get; set; }
    public string IntakeTimes { get; set; } = string.Empty;
    public MedicationIntakeType IntakeType { get; set; } = MedicationIntakeType.AsNeeded;

    public bool IsCycle => IntakeType == MedicationIntakeType.Cycle;

    public IReadOnlyList<string> IntakeTimeList => MedicationIntakeTimes.ParseList(IntakeTimes);

    public IEnumerable<MedicationIntakeChip> IntakeTimeChips =>
        IntakeTimeList.Select(time => new MedicationIntakeChip
        {
            MedicationName = Name,
            Time = time
        });

    public string IntakeTimesDisplay => MedicationIntakeTimes.ToDisplay(IntakeTimes);

    public string IntakeTypeDisplay => IsCycle ? "Цикл" : "По необходимости";

    public string NameWithDosage =>
        string.IsNullOrWhiteSpace(Dosage) ? Name : $"{Name} {Dosage}";

    public string DisplayName
    {
        get
        {
            var label = NameWithDosage;
            if (IsCycle && IntakeTimeList.Count > 0)
                return $"{label} ({IntakeTimesDisplay})";
            return label;
        }
    }
}
