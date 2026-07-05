using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;

namespace ADMonitor.Infrastructure.Services;

public sealed class PharmacyUrlBuilder : IPharmacyUrlBuilder
{
    public string BuildSearchUrl(PharmacyProvider provider, string medicationName, string city)
    {
        var query = Uri.EscapeDataString(medicationName.Trim());
        var cityEncoded = Uri.EscapeDataString(city.Trim());

        return provider switch
        {
            PharmacyProvider.TabletkaBy =>
                $"https://tabletka.by/?search={query}",
            PharmacyProvider.Uteka =>
                $"https://uteka.ru/search/?query={query}&city={cityEncoded}",
            PharmacyProvider.Zdravcity =>
                $"https://zdravcity.ru/search/?q={query}",
            _ => $"https://tabletka.by/?search={query}"
        };
    }

    public string GetProviderDisplayName(PharmacyProvider provider) => provider switch
    {
        PharmacyProvider.TabletkaBy => "Tabletka.by",
        PharmacyProvider.Uteka => "Uteka",
        PharmacyProvider.Zdravcity => "Zdravcity",
        _ => provider.ToString()
    };
}
