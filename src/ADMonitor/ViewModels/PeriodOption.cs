namespace ADMonitor.ViewModels;

public sealed class PeriodOption(int days, string label)
{
    public int Days { get; } = days;
    public string Label { get; } = label;
}
