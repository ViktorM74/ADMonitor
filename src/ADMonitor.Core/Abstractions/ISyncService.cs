namespace ADMonitor.Core.Abstractions;

public interface ISyncService
{
    Task<bool> SyncAsync(CancellationToken cancellationToken = default);
    bool IsSyncing { get; }
}
