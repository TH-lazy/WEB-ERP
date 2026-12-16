using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace PlatformService.Services
{
    /// <summary>
    /// Worker chạy định kỳ mỗi 12 giờ tự động chuyển trạng thái License hết hạn:
    /// ACTIVE -> GRACE_PERIOD (7 ngày) -> READ_ONLY (23 ngày) -> EXPIRED (khóa login).
    /// </summary>
    public sealed class LicenseLifecycleHostedService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<LicenseLifecycleHostedService> _logger;

        public LicenseLifecycleHostedService(IServiceScopeFactory scopeFactory, ILogger<LicenseLifecycleHostedService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var lockProvider = scope.ServiceProvider.GetService<ERP.BuildingBlocks.Caching.IDistributedLockProvider>();
                    await using var lease = lockProvider != null
                        ? await lockProvider.TryAcquireAsync("lock:worker:license-lifecycle", TimeSpan.FromMinutes(10), stoppingToken)
                        : null;
                    if (lockProvider != null && lease == null)
                    {
                        await Task.Delay(TimeSpan.FromHours(12), stoppingToken);
                        continue;
                    }
                    var svc = scope.ServiceProvider.GetRequiredService<PlatformAppService>();
                    await svc.RunDailyLifecycleSweepAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "LicenseLifecycleHostedService sweep failed (will retry).");
                }

                await Task.Delay(TimeSpan.FromHours(12), stoppingToken);
            }
        }
    }
}
