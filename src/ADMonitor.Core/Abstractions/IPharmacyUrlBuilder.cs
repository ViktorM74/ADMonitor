using ADMonitor.Core.Models;

namespace ADMonitor.Core.Abstractions;

public interface IPharmacyUrlBuilder
{
    string BuildSearchUrl(PharmacyProvider provider, string medicationName, string city);
    string GetProviderDisplayName(PharmacyProvider provider);
}
