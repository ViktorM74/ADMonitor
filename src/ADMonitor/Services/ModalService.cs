using ADMonitor.ViewModels;
using ADMonitor.Views;

namespace ADMonitor.Services;

public sealed class ModalService : IModalService
{
    public async Task<DateTime?> PickDateTimeAsync(DateTime initial, CancellationToken cancellationToken = default)
    {
        var tcs = new TaskCompletionSource<DateTime?>(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnCompleted(DateTime? value) => tcs.TrySetResult(value);

        var viewModel = new MeasureDateTimeViewModel(initial, OnCompleted);
        var page = new MeasureDateTimePage(viewModel);

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Shell.Current?.Navigation is null)
            {
                tcs.TrySetResult(null);
                return;
            }

            await Shell.Current.Navigation.PushModalAsync(page);
        });

        using (cancellationToken.Register(() => tcs.TrySetResult(null)))
        {
            return await tcs.Task;
        }
    }
}
