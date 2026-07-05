namespace ADMonitor.Core.Models;

public sealed class AppPreferences
{
    public string City { get; set; } = "Минск";
    public PharmacyProvider PharmacyProvider { get; set; } = PharmacyProvider.TabletkaBy;
    public string? SpreadsheetId { get; set; }
    public string GoogleClientId { get; set; } = string.Empty;
    public string? GoogleEmail { get; set; }
    public bool IsGoogleConnected { get; set; }
}
