using ADMonitor.ViewModels;

namespace ADMonitor.Views;

public partial class EntryPage : ContentPage
{
    private readonly EntryViewModel _viewModel;

    public EntryPage(EntryViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
        _viewModel.StartLiveClock();
    }

    protected override void OnDisappearing()
    {
        _viewModel.StopLiveClock();
        base.OnDisappearing();
    }
}
