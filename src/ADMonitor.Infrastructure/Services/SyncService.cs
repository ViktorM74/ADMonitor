using ADMonitor.Core.Abstractions;

namespace ADMonitor.Infrastructure.Services;

public sealed class SyncService : ISyncService
{
    private readonly IGoogleAuthService _authService;
    private readonly IMeasurementRepository _measurementRepository;
    private readonly GoogleSheetsService _googleSheetsService;

    public SyncService(
        IGoogleAuthService authService,
        IMeasurementRepository measurementRepository,
        GoogleSheetsService googleSheetsService)
    {
        _authService = authService;
        _measurementRepository = measurementRepository;
        _googleSheetsService = googleSheetsService;
    }

    public bool IsSyncing { get; private set; }

    public async Task<bool> SyncAsync(CancellationToken cancellationToken = default)
    {
        if (!_authService.IsAuthenticated || IsSyncing)
            return false;

        IsSyncing = true;
        try
        {
            var pending = await _measurementRepository.GetPendingSyncAsync(cancellationToken);
            if (pending.Count == 0)
                return true;

            await _googleSheetsService.PushMeasurementsAsync(pending, cancellationToken);
            await _measurementRepository.MarkSyncedAsync(pending.Select(x => x.Id), cancellationToken);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            IsSyncing = false;
        }
    }
}
