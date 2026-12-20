namespace ERP.BuildingBlocks.Caching;

/// <summary>
/// V18.0 (GAP-N12): Distributed Lock Provider chống chạy trùng background worker giữa 2+ replica pods.
/// Trả về null nếu replica khác đang giữ khóa; DisposeAsync giải phóng khóa an toàn qua fencing token.
/// </summary>
public interface IDistributedLockProvider
{
    Task<IAsyncDisposable?> TryAcquireAsync(string resourceKey, TimeSpan lease, CancellationToken ct = default);
}
