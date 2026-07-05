using ADMonitor.ViewModels;

namespace ADMonitor.Views;

public partial class MeasureDateTimePage : ContentPage
{
    public MeasureDateTimePage(MeasureDateTimeViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
