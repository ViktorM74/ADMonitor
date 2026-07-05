using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ADMonitor.ViewModels;

public partial class PharmacyViewModel : ObservableObject
{
    private readonly IPharmacyUrlBuilder _urlBuilder;
    private readonly IPreferencesService _preferencesService;

    [ObservableProperty]
    private string _medicationName = string.Empty;

    [ObservableProperty]
    private PharmacyProvider _selectedProvider = PharmacyProvider.TabletkaBy;

    [ObservableProperty]
    private string _city = "Минск";

    [ObservableProperty]
    private string _currentUrl = "https://tabletka.by/";

    public PharmacyViewModel(IPharmacyUrlBuilder urlBuilder, IPreferencesService preferencesService)
    {
        _urlBuilder = urlBuilder;
        _preferencesService = preferencesService;
    }

    public IReadOnlyList<PharmacyProvider> Providers { get; } =
        [PharmacyProvider.TabletkaBy, PharmacyProvider.Uteka, PharmacyProvider.Zdravcity];

    public async Task InitializeAsync(string? medication = null)
    {
        var prefs = await _preferencesService.GetAsync();
        City = prefs.City;
        SelectedProvider = prefs.PharmacyProvider;
        if (!string.IsNullOrWhiteSpace(medication))
            MedicationName = medication;

        UpdateUrl();
    }

    partial void OnMedicationNameChanged(string value) => UpdateUrl();
    partial void OnSelectedProviderChanged(PharmacyProvider value) => UpdateUrl();
    partial void OnCityChanged(string value) => UpdateUrl();

    [RelayCommand]
    private void UpdateUrl()
    {
        CurrentUrl = string.IsNullOrWhiteSpace(MedicationName)
            ? SelectedProvider switch
            {
                PharmacyProvider.Uteka => "https://uteka.ru/",
                PharmacyProvider.Zdravcity => "https://zdravcity.ru/",
                _ => "https://tabletka.by/"
            }
            : _urlBuilder.BuildSearchUrl(SelectedProvider, MedicationName, City);
        OnPropertyChanged(nameof(CurrentUrl));
    }

    [RelayCommand]
    private async Task OpenInBrowserAsync()
    {
        await Browser.Default.OpenAsync(CurrentUrl, BrowserLaunchMode.SystemPreferred);
    }

    public string GetProviderName(PharmacyProvider provider) => _urlBuilder.GetProviderDisplayName(provider);
}
