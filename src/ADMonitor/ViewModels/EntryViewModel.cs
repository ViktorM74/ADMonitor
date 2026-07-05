using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using ADMonitor.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ADMonitor.ViewModels;

public partial class EntryViewModel : ObservableObject
{
    private readonly IMeasurementRepository _measurementRepository;
    private readonly IMedicationRepository _medicationRepository;
    private readonly ISyncService _syncService;
    private readonly IModalService _modalService;
    private readonly AuthHeaderService _authHeaderService;
    private bool _loadingCycleIntakes;
    private bool _measuredAtIsManual;
    private IDispatcherTimer? _clockTimer;
    private DateTime _lastCycleRefreshDate = DateTime.MinValue;

    [ObservableProperty]
    private string _headerTitle = AuthHeaderService.NotAuthorizedText;

    [ObservableProperty]
    private string _systolicText = string.Empty;

    [ObservableProperty]
    private string _diastolicText = string.Empty;

    [ObservableProperty]
    private string _pulseText = string.Empty;

    [ObservableProperty]
    private string _medicationInput = string.Empty;

    [ObservableProperty]
    private string _medicationDosageInput = string.Empty;

    [ObservableProperty]
    private string _selectedMedications = string.Empty;

    [ObservableProperty]
    private DateTime _measuredAt = DateTime.Now;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public EntryViewModel(
        IMeasurementRepository measurementRepository,
        IMedicationRepository medicationRepository,
        ISyncService syncService,
        IModalService modalService,
        AuthHeaderService authHeaderService)
    {
        _measurementRepository = measurementRepository;
        _medicationRepository = medicationRepository;
        _syncService = syncService;
        _modalService = modalService;
        _authHeaderService = authHeaderService;
    }

    public ObservableCollection<CycleIntakeTimeGroupViewModel> CycleIntakeGroups { get; } = [];

    public IReadOnlyList<MedicationCatalogItem> MedicationSuggestions { get; private set; } = [];

    public IReadOnlyList<MedicationEntry> MedicationJournal { get; private set; } = [];

    public string MeasuredAtDisplay =>
        _measuredAtIsManual
            ? MeasuredAt.ToString("dd.MM.yyyy HH:mm")
            : MeasuredAt.ToString("dd.MM.yyyy HH:mm:ss");

    public bool HasSelectedMedications => !string.IsNullOrWhiteSpace(SelectedMedications);

    public bool HasCycleIntake => CycleIntakeGroups.Count > 0;

    public bool HasMedicationJournal => MedicationJournal.Count > 0;

    public async Task InitializeAsync()
    {
        MedicationSuggestions = await _medicationRepository.GetCatalogAsync();
        OnPropertyChanged(nameof(MedicationSuggestions));
        HeaderTitle = await _authHeaderService.GetTitleTextAsync();
        await LoadCycleIntakesAsync();
        await LoadMedicationJournalAsync();
        _lastCycleRefreshDate = DateTime.Today;
    }

    public void StartLiveClock()
    {
        _clockTimer ??= Application.Current!.Dispatcher.CreateTimer();
        _clockTimer.Interval = TimeSpan.FromSeconds(1);
        _clockTimer.Tick -= OnClockTick;
        _clockTimer.Tick += OnClockTick;
        _clockTimer.Start();
        OnClockTick(_clockTimer, EventArgs.Empty);
    }

    public void StopLiveClock()
    {
        if (_clockTimer is null)
            return;

        _clockTimer.Stop();
        _clockTimer.Tick -= OnClockTick;
    }

    private async void OnClockTick(object? sender, EventArgs e)
    {
        if (!_measuredAtIsManual)
            MeasuredAt = DateTime.Now;

        var today = DateTime.Today;
        if (_lastCycleRefreshDate == today)
            return;

        _lastCycleRefreshDate = today;
        await LoadCycleIntakesAsync();
        await LoadMedicationJournalAsync();
    }

    partial void OnMeasuredAtChanged(DateTime value) => NotifyMeasuredAtChanged();

    partial void OnSelectedMedicationsChanged(string value) =>
        OnPropertyChanged(nameof(HasSelectedMedications));

    private void NotifyMeasuredAtChanged() =>
        OnPropertyChanged(nameof(MeasuredAtDisplay));

    [RelayCommand]
    private async Task EditDateTimeAsync()
    {
        var selected = await _modalService.PickDateTimeAsync(MeasuredAt);
        if (selected is null)
            return;

        _measuredAtIsManual = true;
        MeasuredAt = selected.Value;
        OnPropertyChanged(nameof(MeasuredAtDisplay));
    }

    [RelayCommand]
    private async Task AddMedicationAsync(string? name)
    {
        var value = string.IsNullOrWhiteSpace(name) ? MedicationInput : name;
        if (string.IsNullOrWhiteSpace(value))
            return;

        value = value.Trim();
        var catalogItem = MedicationSuggestions.FirstOrDefault(x =>
            x.Name.Equals(value, StringComparison.OrdinalIgnoreCase));

        var dosage = string.IsNullOrWhiteSpace(MedicationDosageInput)
            ? catalogItem?.Dosage ?? string.Empty
            : MedicationDosageInput.Trim();

        var label = string.IsNullOrWhiteSpace(dosage) ? value : $"{value} {dosage}";
        AddToSelectedMedications(label);

        await _medicationRepository.SaveCatalogItemAsync(new MedicationCatalogItem
        {
            Name = value,
            Dosage = dosage,
            IntakeType = catalogItem?.IntakeType ?? MedicationIntakeType.AsNeeded,
            IntakeTimes = catalogItem?.IntakeTimes ?? string.Empty,
            UseCount = catalogItem?.UseCount ?? 0
        });

        MedicationInput = string.Empty;
        MedicationDosageInput = string.Empty;
        await InitializeAsync();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!int.TryParse(SystolicText, out var systolic) ||
            !int.TryParse(DiastolicText, out var diastolic) ||
            !int.TryParse(PulseText, out var pulse))
        {
            StatusMessage = "Введите корректные числовые значения";
            return;
        }

        IsBusy = true;
        try
        {
            var savedAt = MeasuredAt;
            var measurement = new BloodPressureMeasurement
            {
                MeasuredAt = savedAt,
                Systolic = systolic,
                Diastolic = diastolic,
                Pulse = pulse,
                Medications = SelectedMedications,
                PendingSync = true
            };

            await _measurementRepository.SaveAsync(measurement);

            foreach (var med in measurement.Medications
                         .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                await _medicationRepository.SaveEntryAsync(new MedicationEntry
                {
                    Name = med.Trim(),
                    TakenAt = savedAt
                });
            }

            _ = _syncService.SyncAsync();

            SystolicText = string.Empty;
            DiastolicText = string.Empty;
            PulseText = string.Empty;
            SelectedMedications = string.Empty;
            _measuredAtIsManual = false;
            MeasuredAt = DateTime.Now;
            OnPropertyChanged(nameof(MeasuredAtDisplay));
            StatusMessage = $"Записано {savedAt:dd.MM.yyyy HH:mm}";
            await InitializeAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadCycleIntakesAsync()
    {
        _loadingCycleIntakes = true;
        CycleIntakeGroups.Clear();

        var groups = await _medicationRepository.GetCycleIntakeGroupsAsync(DateTime.Today);
        foreach (var group in groups)
        {
            var items = group.Items.Select(item =>
            {
                var vm = new CycleIntakeItemViewModel
                {
                    MedicationName = item.MedicationName,
                    Dosage = item.Dosage,
                    ScheduledTime = item.ScheduledTime,
                    IsTaken = item.IsTaken
                };
                vm.PropertyChanged += OnCycleIntakeItemChanged;
                return vm;
            }).ToList();

            CycleIntakeGroups.Add(new CycleIntakeTimeGroupViewModel
            {
                Time = group.Time,
                Items = items
            });
        }

        _loadingCycleIntakes = false;
        OnPropertyChanged(nameof(HasCycleIntake));
    }

    private async void OnCycleIntakeItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_loadingCycleIntakes || e.PropertyName != nameof(CycleIntakeItemViewModel.IsTaken))
            return;

        if (sender is not CycleIntakeItemViewModel item)
            return;

        await _medicationRepository.SetCycleIntakeTakenAsync(
            DateTime.Today,
            item.ScheduledTime,
            item.MedicationName,
            item.IsTaken);

        if (item.IsTaken)
            AddToSelectedMedications(item.DisplayText);
        else
            RemoveFromSelectedMedications(item.DisplayText);

        await LoadMedicationJournalAsync();
    }

    private async Task LoadMedicationJournalAsync()
    {
        var history = await _medicationRepository.GetHistoryAsync();
        var today = DateTime.Today;
        MedicationJournal = history
            .Where(x => x.TakenAt.Date == today)
            .OrderByDescending(x => x.TakenAt)
            .Take(30)
            .ToList();
        OnPropertyChanged(nameof(MedicationJournal));
        OnPropertyChanged(nameof(HasMedicationJournal));
    }

    private void AddToSelectedMedications(string label)
    {
        var items = SelectedMedications
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        if (!items.Contains(label, StringComparer.OrdinalIgnoreCase))
            items.Add(label);

        SelectedMedications = string.Join(", ", items);
    }

    private void RemoveFromSelectedMedications(string label)
    {
        var items = SelectedMedications
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => !x.Equals(label, StringComparison.OrdinalIgnoreCase))
            .ToList();

        SelectedMedications = string.Join(", ", items);
    }
}
