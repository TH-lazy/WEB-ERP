using ERP.BuildingBlocks.Caching;
using Xunit;

namespace ERP.UnitTests;

public class DistributedLockProviderTests
{
    [Fact]
    public async Task TwoReplicasRacingForSameWorkerLock_ExactlyOneAcquiresAndSecondSkips()
    {
        var store = new InMemoryFencedLockStore();
        var replicaA = new RedisDistributedLockProvider(store);
        var replicaB = new RedisDistributedLockProvider(store);

        var t1 = replicaA.TryAcquireAsync("lock:worker:order-outbox", TimeSpan.FromSeconds(30));
        var t2 = replicaB.TryAcquireAsync("lock:worker:order-outbox", TimeSpan.FromSeconds(30));

        var results = await Task.WhenAll(t1, t2);
        var acquiredCount = results.Count(r => r != null);

        Assert.Equal(1, acquiredCount);

        foreach (var h in results)
        {
            if (h != null) await h.DisposeAsync();
        }
    }

    [Fact]
    public async Task ReleasingWithWrongFencingToken_DoesNotDeleteAnotherHoldersLock()
    {
        var store = new InMemoryFencedLockStore();
        var acquired = await store.TryAcquireRawAsync("lock:worker:sweeper", "token-A", TimeSpan.FromSeconds(30));
        Assert.True(acquired);

        // Wrong token must fail to release token-A's lock
        var wrongRelease = await store.ReleaseRawAsync("lock:worker:sweeper", "token-B");
        Assert.False(wrongRelease);

        // Still held by token-A -> token-C cannot acquire
        Assert.False(await store.TryAcquireRawAsync("lock:worker:sweeper", "token-C", TimeSpan.FromSeconds(30)));

        // Correct token releases cleanly
        Assert.True(await store.ReleaseRawAsync("lock:worker:sweeper", "token-A"));
        Assert.True(await store.TryAcquireRawAsync("lock:worker:sweeper", "token-C", TimeSpan.FromSeconds(30)));
    }
}
