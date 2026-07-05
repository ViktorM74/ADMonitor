namespace ADMonitor.Services;

public interface IModalService
{
    Task<DateTime?> PickDateTimeAsync(DateTime initial, CancellationToken cancellationToken = default);
}
