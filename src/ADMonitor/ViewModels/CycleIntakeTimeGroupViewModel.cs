using ADMonitor.Core.Models;

namespace ADMonitor.ViewModels;

public sealed class CycleIntakeTimeGroupViewModel
{
    public required string Time { get; init; }
    public required IList<CycleIntakeItemViewModel> Items { get; init; }
}
