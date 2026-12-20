using CrmService.Services;
using ERP.BuildingBlocks.Caching;

namespace CrmService.Workers;

public sealed class DunningSchedulerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IDistributedLockProvider _lockProvider;
    private readonly ILogger<DunningSchedulerWorker> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    public DunningSchedulerWorker(
        IServiceScopeFactory scopeFactory,
        IDistributedLockProvider lockProvider,
        ILogger<DunningSchedulerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _lockProvider = lockProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var lease = await _lockProvider.TryAcquireAsync(
                    "lock:worker:crm-dunning",
                    TimeSpan.FromMinutes(10),
                    stoppingToken);

                if (lease != null)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var svc = scope.ServiceProvider.GetRequiredService<CreditAndDunningAppService>();
                    await svc.RunDunningBatchAsync(null);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "DunningSchedulerWorker tick failed (will retry on next interval).");
            }

            try { await Task.Delay(Interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
