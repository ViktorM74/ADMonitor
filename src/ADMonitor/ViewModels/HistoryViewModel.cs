using ADMonitor.Controls;
using ADMonitor.Core.Abstractions;
using ADMonitor.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ADMonitor.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly IMeasurementRepository _measurementRepository;

    [ObservableProperty]
    private PeriodOption _selectedPeriodOption;

    [ObservableProperty]
    private bool _showChart = true;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private LineChartDrawable? _pressureChart;

    [ObservableProperty]
    private LineChartDrawable? _pulseChart;

    public HistoryViewModel(IMeasurementRepository measurementRepository)
    {
        _measurementRepository = measurementRepository;
        PeriodOptions =
        [
            new PeriodOption(7, "7 дней"),
            new PeriodOption(30, "30 дней"),
            new PeriodOption(90, "90 дней")
        ];
        _selectedPeriodOption = PeriodOptions[1];
    }

    public IReadOnlyList<PeriodOption> PeriodOptions { get; }

    public IReadOnlyList<BloodPressureMeasurement> Items { get; private set; } = [];

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            var to = DateTime.Now;
            var from = to.AddDays(-SelectedPeriodOption.Days);
            Items = await _measurementRepository.GetByPeriodAsync(from, to);
            OnPropertyChanged(nameof(Items));
            BuildCharts();
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedPeriodOptionChanged(PeriodOption value)
    {
        if (value is not null)
            _ = LoadAsync();
    }

    partial void OnShowChartChanged(bool value) => OnPropertyChanged(nameof(ShowChart));

    private void BuildCharts()
    {
        var ordered = Items.OrderBy(x => x.MeasuredAt).ToList();

        PressureChart = new LineChartDrawable
        {
            MinY = 40,
            Series =
            [
                new ChartSeries(ordered.Select(x => x.Systolic).ToList(), Color.FromArgb("#1565C0"), "Систолическое"),
                new ChartSeries(ordered.Select(x => x.Diastolic).ToList(), Color.FromArgb("#42A5F5"), "Диастолическое")
            ]
        };

        PulseChart = new LineChartDrawable
        {
            MinY = 40,
            Series =
            [
                new ChartSeries(ordered.Select(x => x.Pulse).ToList(), Color.FromArgb("#5C6BC0"), "Пульс")
            ]
        };
    }
}
