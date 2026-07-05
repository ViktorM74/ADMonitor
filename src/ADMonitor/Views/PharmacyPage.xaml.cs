using ADMonitor.ViewModels;

namespace ADMonitor.Views;

[QueryProperty(nameof(MedicationQuery), "med")]
public partial class PharmacyPage : ContentPage
{
    private readonly PharmacyViewModel _viewModel;
    private string? _medicationQuery;

    public string? MedicationQuery
    {
        get => _medicationQuery;
        set
        {
            _medicationQuery = value;
            _ = _viewModel.InitializeAsync(Uri.UnescapeDataString(value ?? string.Empty));
        }
    }

    public PharmacyPage(PharmacyViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PharmacyViewModel.CurrentUrl))
                PharmacyWebView.Source = _viewModel.CurrentUrl;
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (string.IsNullOrWhiteSpace(MedicationQuery))
            await _viewModel.InitializeAsync();
        PharmacyWebView.Source = _viewModel.CurrentUrl;
    }
}
