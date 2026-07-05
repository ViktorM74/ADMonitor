using ADMonitor.ViewModels;

namespace ADMonitor.Views;

public partial class MedsPage : ContentPage
{
    private readonly MedsViewModel _viewModel;

    public MedsPage(MedsViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
