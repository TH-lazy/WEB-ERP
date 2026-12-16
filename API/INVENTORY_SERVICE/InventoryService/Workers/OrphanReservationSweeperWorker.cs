using System.Data;
using Dapper;
using InventoryService.Data;

namespace InventoryService.Workers;

public enum ReservationLeaseStatus
{
    PendingCommit,
    Committed,
    Released
}

public sealed record ReservationLeaseSnapshot(
    Guid LeaseId,
    Guid OrganizationId,
    Guid SagaId,
    string WarehouseRef,
    Guid VariantRef,
    decimal Qty,
    Guid? OrderRef,
    DateTime ExpiresAtUtc,
    ReservationLeaseStatus Status);

public static class OrphanReservationSweeperPolicy
{
    public static bool IsEligibleForSweep(ReservationLeaseSnapshot lease, DateTime utcNow)
    {
        if (lease.Status != ReservationLeaseStatus.PendingCommit) return false;
        if (lease.OrderRef.HasValue && lease.OrderRef.Value != Guid.Empty) return false;
        return lease.ExpiresAtUtc <= utcNow;
    }
}

/// <summary>
/// V17.2 Orphan Reservation Sweeper Worker: chạy định kỳ mỗi 60 giây,
/// giải phóng toàn bộ giữ chỗ (inv.ReservationLeases) ở trạng thái PENDING_COMMIT đã quá TTL (mặc định 5 phút)
/// do OrderService bị crash giữa chừng trước khi commit ord.SalesOrders.
/// </summary>
public sealed class OrphanReservationSweeperWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrphanReservationSweeperWorker> _logger;

    public OrphanReservationSweeperWorker(IServiceScopeFactory scopeFactory, ILogger<OrphanReservationSweeperWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var lockProvider = scope.ServiceProvider.GetService<ERP.BuildingBlocks.Caching.IDistributedLockProvider>();
                await using var lease = lockProvider != null
                    ? await lockProvider.TryAcquireAsync("lock:worker:orphan-reservation-sweeper", TimeSpan.FromSeconds(55), stoppingToken)
                    : null;
                if (lockProvider != null && lease == null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
                    continue;
                }
                var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
                // DEF-V20-006: Background worker chạy ngoài HTTP context nên dùng CreateSystemConnection (IsSystemBypass = 1)
                using var conn = db.CreateSystemConnection();
                var swept = await conn.QueryFirstOrDefaultAsync<int>(
                    "inv.usp_Reservation_SweepExpired",
                    new { BatchSize = 50 },
                    commandType: CommandType.StoredProcedure);
                if (swept > 0)
                {
                    _logger.LogWarning("OrphanReservationSweeperWorker released {Count} expired orphan reservation leases.", swept);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "OrphanReservationSweeperWorker tick skipped (DB/SP unavailable).");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
