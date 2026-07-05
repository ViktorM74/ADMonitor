namespace ADMonitor.Core.Models;

public sealed class BloodPressureMeasurement
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime MeasuredAt { get; set; } = DateTime.Now;
    public int Systolic { get; set; }
    public int Diastolic { get; set; }
    public int Pulse { get; set; }
    public string Medications { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public bool PendingSync { get; set; } = true;
}
