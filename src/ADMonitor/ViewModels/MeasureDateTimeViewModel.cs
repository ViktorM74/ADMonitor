using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ADMonitor.ViewModels;

public partial class MeasureDateTimeViewModel : ObservableObject
{
    private readonly Action<DateTime?> _onCompleted;

    [ObservableProperty]
    private DateTime _measuredAt;

    public MeasureDateTimeViewModel(DateTime initial, Action<DateTime?> onCompleted)
    {
        _measuredAt = initial;
        _onCompleted = onCompleted;
    }

    public TimeSpan MeasuredTime
    {
        get => MeasuredAt.TimeOfDay;
        set => MeasuredAt = MeasuredAt.Date.Add(value);
    }

    partial void OnMeasuredAtChanged(DateTime value) =>
        OnPropertyChanged(nameof(MeasuredTime));

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        _onCompleted(MeasuredAt);
        await CloseAsync();
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        _onCompleted(null);
        await CloseAsync();
    }

    private static async Task CloseAsync()
    {
        if (Shell.Current?.Navigation is null)
            return;

        await Shell.Current.Navigation.PopModalAsync();
    }
}
