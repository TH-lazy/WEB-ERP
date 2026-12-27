using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ERP.BuildingBlocks.Caching;

public interface IFencedLockStore
{
    Task<bool> TryAcquireRawAsync(string key, string fencingToken, TimeSpan lease, CancellationToken ct = default);
    Task<bool> ReleaseRawAsync(string key, string fencingToken, CancellationToken ct = default);
}

public sealed class InMemoryFencedLockStore : IFencedLockStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, (string Token, DateTime ExpiresUtc)> _locks = new(StringComparer.Ordinal);

    public Task<bool> TryAcquireRawAsync(string key, string fencingToken, TimeSpan lease, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        lock (_gate)
        {
            if (_locks.TryGetValue(key, out var existing) && existing.ExpiresUtc > now)
            {
                return Task.FromResult(false);
            }
            _locks[key] = (fencingToken, now.Add(lease));
            return Task.FromResult(true);
        }
    }

    public Task<bool> ReleaseRawAsync(string key, string fencingToken, CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (_locks.TryGetValue(key, out var existing) && string.Equals(existing.Token, fencingToken, StringComparison.Ordinal))
            {
                _locks.Remove(key);
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
    }
}

internal sealed class RedisFencedLockStore : IFencedLockStore, IDisposable
{
    private const string CompareAndDeleteLua = @"
if redis.call('GET', KEYS[1]) == ARGV[1] then
    return redis.call('DEL', KEYS[1])
else
    return 0
end";

    private readonly IConnectionMultiplexer? _mux;
    private readonly InMemoryFencedLockStore _fallback = new();
    private readonly string _prefix;
    private readonly ILogger? _logger;

    public RedisFencedLockStore(IConfiguration config, ILogger? logger = null)
    {
        _logger = logger;
        _prefix = config["Redis:InstancePrefix"] ?? "erp:";
        var rawConn = config["Redis:ConnectionString"]
            ?? config.GetConnectionString("Redis")
            ?? Environment.GetEnvironmentVariable("ERP_REDIS_CONNECTION");

        if (!string.IsNullOrWhiteSpace(rawConn))
        {
            try
            {
                var opts = StackExchangeRedisBackend.ParseConfiguration(rawConn, config);
                _mux = ConnectionMultiplexer.Connect(opts);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "RedisDistributedLockProvider falling back to InMemoryFencedLockStore.");
            }
        }
    }

    public async Task<bool> TryAcquireRawAsync(string key, string fencingToken, TimeSpan lease, CancellationToken ct = default)
    {
        var fullKey = string.Concat(_prefix, key);
        if (_mux != null && _mux.IsConnected)
        {
            try
            {
                var db = _mux.GetDatabase();
                return await db.StringSetAsync(fullKey, fencingToken, lease, When.NotExists).WaitAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                _logger?.LogWarning(ex, "Redis lock acquire failed for {Key}; falling back locally.", key);
            }
        }
        return await _fallback.TryAcquireRawAsync(fullKey, fencingToken, lease, ct);
    }

    public async Task<bool> ReleaseRawAsync(string key, string fencingToken, CancellationToken ct = default)
    {
        var fullKey = string.Concat(_prefix, key);
        if (_mux != null && _mux.IsConnected)
        {
            try
            {
                var db = _mux.GetDatabase();
                var res = await db.ScriptEvaluateAsync(
                    CompareAndDeleteLua,
                    new RedisKey[] { fullKey },
                    new RedisValue[] { fencingToken }).WaitAsync(ct);
                return (long)res == 1;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                _logger?.LogWarning(ex, "Redis lock release failed for {Key}.", key);
            }
        }
        return await _fallback.ReleaseRawAsync(fullKey, fencingToken, ct);
    }

    public void Dispose()
    {
        try { _mux?.Dispose(); } catch { /* ignore */ }
    }
}

public sealed class RedisDistributedLockProvider : IDistributedLockProvider, IDisposable
{
    private readonly IFencedLockStore _store;
    private readonly bool _ownsStore;

    public RedisDistributedLockProvider(IConfiguration config, ILogger<RedisDistributedLockProvider>? logger = null)
        : this(new RedisFencedLockStore(config, logger), ownsStore: true)
    {
    }

    public RedisDistributedLockProvider(IFencedLockStore store, bool ownsStore = false)
    {
        _store = store;
        _ownsStore = ownsStore;
    }

    public async Task<IAsyncDisposable?> TryAcquireAsync(string resourceKey, TimeSpan lease, CancellationToken ct = default)
    {
        var token = $"{Environment.MachineName}:{Guid.NewGuid():N}";
        var acquired = await _store.TryAcquireRawAsync(resourceKey, token, lease, ct);
        if (!acquired) return null;
        return new LockLease(_store, resourceKey, token);
    }

    public void Dispose()
    {
        if (_ownsStore && _store is IDisposable d) d.Dispose();
    }

    private sealed class LockLease : IAsyncDisposable
    {
        private readonly IFencedLockStore _store;
        private readonly string _key;
        private readonly string _token;
        private int _released;

        public LockLease(IFencedLockStore store, string key, string token)
        {
            _store = store;
            _key = key;
            _token = token;
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                await _store.ReleaseRawAsync(_key, _token);
            }
        }
    }
}
