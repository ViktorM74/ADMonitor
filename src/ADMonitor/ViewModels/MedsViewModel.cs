using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ADMonitor.ViewModels;

public partial class MedsViewModel : ObservableObject
{
    private readonly IMedicationRepository _medicationRepository;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private MedicationCatalogItem? _selectedMedication;

    [ObservableProperty]
    private TimeSpan _pendingIntakeTime = new(8, 0, 0);

    [ObservableProperty]
    private string _newMedicationName = string.Empty;

    [ObservableProperty]
    private string _newMedicationDosage = string.Empty;

    [ObservableProperty]
    private bool _newMedicationIsCycle;

    public MedsViewModel(IMedicationRepository medicationRepository)
    {
        _medicationRepository = medicationRepository;
    }

    public IReadOnlyList<MedicationCatalogItem> Catalog { get; private set; } = [];
    public IReadOnlyList<MedicationEntry> History { get; private set; } = [];

    public IEnumerable<MedicationCatalogItem> FilteredCatalog =>
        string.IsNullOrWhiteSpace(SearchQuery)
            ? Catalog
            : Catalog.Where(x => x.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase));

    [RelayCommand]
    private async Task LoadAsync()
    {
        Catalog = await _medicationRepository.GetCatalogAsync();
        History = await _medicationRepository.GetHistoryAsync();
        OnPropertyChanged(nameof(Catalog));
        OnPropertyChanged(nameof(History));
        OnPropertyChanged(nameof(FilteredCatalog));
    }

    partial void OnSearchQueryChanged(string value) => OnPropertyChanged(nameof(FilteredCatalog));

    [RelayCommand]
    private async Task AddMedicationAsync()
    {
        if (string.IsNullOrWhiteSpace(NewMedicationName))
            return;

        var item = new MedicationCatalogItem
        {
            Name = NewMedicationName.Trim(),
            Dosage = NewMedicationDosage.Trim(),
            IntakeType = NewMedicationIsCycle ? MedicationIntakeType.Cycle : MedicationIntakeType.AsNeeded
        };

        await _medicationRepository.SaveCatalogItemAsync(item);
        NewMedicationName = string.Empty;
        NewMedicationDosage = string.Empty;
        NewMedicationIsCycle = false;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task SaveMedicationAsync(MedicationCatalogItem? item)
    {
        if (item is null)
            return;

        await _medicationRepository.SaveCatalogItemAsync(item);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ToggleCycleAsync(MedicationCatalogItem? item)
    {
        if (item is null)
            return;

        item.IntakeType = item.IsCycle ? MedicationIntakeType.AsNeeded : MedicationIntakeType.Cycle;
        await _medicationRepository.SaveCatalogItemAsync(item);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task AddIntakeTimeAsync(string? medicationName)
    {
        if (string.IsNullOrWhiteSpace(medicationName))
            return;

        var item = Catalog.FirstOrDefault(x =>
            x.Name.Equals(medicationName, StringComparison.OrdinalIgnoreCase));
        if (item is null || !item.IsCycle)
            return;

        item.IntakeTimes = MedicationIntakeTimes.AddTime(item.IntakeTimes, PendingIntakeTime);
        await _medicationRepository.SaveCatalogItemAsync(item);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task RemoveIntakeTimeAsync(MedicationIntakeChip? chip)
    {
        if (chip is null || string.IsNullOrWhiteSpace(chip.MedicationName))
            return;

        var item = Catalog.FirstOrDefault(x =>
            x.Name.Equals(chip.MedicationName, StringComparison.OrdinalIgnoreCase));
        if (item is null)
            return;

        item.IntakeTimes = MedicationIntakeTimes.RemoveTime(item.IntakeTimes, chip.Time);
        await _medicationRepository.SaveCatalogItemAsync(item);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task OpenPharmacyAsync(string? medicationName)
    {
        if (string.IsNullOrWhiteSpace(medicationName))
            medicationName = SelectedMedication?.Name ?? SearchQuery;

        if (string.IsNullOrWhiteSpace(medicationName))
            return;

        await Shell.Current.GoToAsync($"pharmacy?med={Uri.EscapeDataString(medicationName)}");
    }

    [RelayCommand]
    private Task FindInPharmacyAsync() => OpenPharmacyAsync(SearchQuery);
}
