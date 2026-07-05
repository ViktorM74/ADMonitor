using CommunityToolkit.Mvvm.ComponentModel;

namespace ADMonitor.ViewModels;

public partial class CycleIntakeItemViewModel : ObservableObject
{
    public required string MedicationName { get; init; }
    public required string Dosage { get; init; }
    public required string ScheduledTime { get; init; }

    public string DisplayText =>
        string.IsNullOrWhiteSpace(Dosage) ? MedicationName : $"{MedicationName} — {Dosage}";

    [ObservableProperty]
    private bool _isTaken;
}
