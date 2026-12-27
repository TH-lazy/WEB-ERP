using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ERP.BuildingBlocks.Caching
{
    public interface IAppCacheService
    {
        Task<T?> GetAsync<T>(string key);
        Task SetAsync<T>(string key, T value, TimeSpan ttl);
        Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan ttl);
        Task RemoveAsync(string key);
    }

    /// <summary>
    /// V18.0 (GAP-P12): Pub/Sub Backplane đồng bộ hủy L1 IMemoryCache tức thời giữa nhiều replica instances.
    /// </summary>
    public interface ICacheInvalidationBackplane
    {
        IDisposable Subscribe(Action<string, string> onKeyInvalidated);
        Task PublishInvalidationAsync(string senderInstanceId, string key);
    }

    public sealed class InMemoryCacheInvalidationBackplane : ICacheInvalidationBackplane
    {
        private readonly ConcurrentDictionary<Guid, Action<string, string>> _handlers = new();

        public IDisposable Subscribe(Action<string, string> onKeyInvalidated)
        {
            var id = Guid.NewGuid();
            _handlers[id] = onKeyInvalidated;
            return new Subscription(() => _handlers.TryRemove(id, out _));
        }

        public Task PublishInvalidationAsync(string senderInstanceId, string key)
        {
            foreach (var h in _handlers.Values)
            {
                try { h(senderInstanceId, key); } catch { /* isolate subscriber errors */ }
            }
            return Task.CompletedTask;
        }

        private sealed class Subscription : IDisposable
        {
            private readonly Action _dispose;
            public Subscription(Action dispose) => _dispose = dispose;
            public void Dispose() => _dispose();
        }
    }

    public sealed class RedisPubSubCacheInvalidationBackplane : ICacheInvalidationBackplane, IDisposable
    {
        public const string ChannelName = "erp:cache:invalidate";
        private readonly IConnectionMultiplexer? _mux;
        private readonly InMemoryCacheInvalidationBackplane _local = new();
        private readonly ILogger? _logger;

        public RedisPubSubCacheInvalidationBackplane(IConfiguration config, ILogger<RedisPubSubCacheInvalidationBackplane>? logger = null)
        {
            _logger = logger;
            var rawConn = config["Redis:ConnectionString"]
                ?? config.GetConnectionString("Redis")
                ?? Environment.GetEnvironmentVariable("ERP_REDIS_CONNECTION");

            if (!string.IsNullOrWhiteSpace(rawConn))
            {
                try
                {
                    var opts = StackExchangeRedisBackend.ParseConfiguration(rawConn, config);
                    _mux = ConnectionMultiplexer.Connect(opts);
                    var sub = _mux.GetSubscriber();
                    sub.Subscribe(RedisChannel.Literal(ChannelName), (channel, message) =>
                    {
                        var text = message.ToString();
                        var sep = text.IndexOf('|');
                        if (sep > 0 && sep < text.Length - 1)
                        {
                            _ = _local.PublishInvalidationAsync(text[..sep], text[(sep + 1)..]);
                        }
                    });
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Redis Pub/Sub cache invalidation backplane unavailable; using local mode.");
                }
            }
        }

        public IDisposable Subscribe(Action<string, string> onKeyInvalidated) => _local.Subscribe(onKeyInvalidated);

        public async Task PublishInvalidationAsync(string senderInstanceId, string key)
        {
            if (_mux != null && _mux.IsConnected)
            {
                try
                {
                    await _mux.GetSubscriber().PublishAsync(RedisChannel.Literal(ChannelName), $"{senderInstanceId}|{key}");
                    return;
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Redis Pub/Sub invalidation publish failed for key {Key}.", key);
                }
            }
            await _local.PublishInvalidationAsync(senderInstanceId, key);
        }

        public void Dispose()
        {
            try { _mux?.Dispose(); } catch { /* ignore */ }
        }
    }

    /// <summary>
    /// Cache-Aside dùng chung: ưu tiên Redis (IDistributedCache) nếu đã cấu hình + L1 IMemoryCache đồng bộ qua Pub/Sub backplane.
    /// </summary>
    public class HybridCacheService : IAppCacheService, IDisposable
    {
        private readonly IMemoryCache _memory;
        private readonly IDistributedCache? _distributed;
        private readonly ILogger<HybridCacheService>? _logger;
        private readonly ICacheInvalidationBackplane? _backplane;
        private readonly IDisposable? _subscription;
        private readonly string _instanceId = Guid.NewGuid().ToString("N");
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

        public HybridCacheService(
            IMemoryCache memory,
            IDistributedCache? distributed = null,
            ILogger<HybridCacheService>? logger = null,
            ICacheInvalidationBackplane? backplane = null)
        {
            _memory = memory;
            _distributed = distributed;
            _logger = logger;
            _backplane = backplane;
            _subscription = _backplane?.Subscribe((senderId, key) =>
            {
                if (!string.Equals(senderId, _instanceId, StringComparison.Ordinal))
                {
                    _memory.Remove(key);
                }
            });
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            if (_memory.TryGetValue(key, out T? memVal))
                return memVal;

            if (_distributed != null)
            {
                try
                {
                    var cachedJson = await _distributed.GetStringAsync(key);
                    if (!string.IsNullOrEmpty(cachedJson))
                    {
                        var val = JsonSerializer.Deserialize<T>(cachedJson, JsonOpts);
                        _memory.Set(key, val, TimeSpan.FromSeconds(30));
                        return val;
                    }
                }
                catch (JsonException ex)
                {
                    _logger?.LogWarning(ex, "Distributed cache JSON corrupted for key '{CacheKey}'. Evicting invalid entry.", key);
                    try { await _distributed.RemoveAsync(key); } catch (Exception removeEx) { _logger?.LogWarning(removeEx, "Failed to evict corrupted cache key '{CacheKey}'.", key); }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Distributed cache GET failed for key '{CacheKey}'. Falling back to local memory/miss.", key);
                }
            }

            return default;
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan ttl)
        {
            _memory.Set(key, value, ttl);
            if (_distributed != null)
            {
                try
                {
                    await _distributed.SetStringAsync(
                        key,
                        JsonSerializer.Serialize(value, JsonOpts),
                        new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl });
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Distributed cache SET failed for key '{CacheKey}'.", key);
                }
            }
        }

        public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan ttl)
        {
            if (_memory.TryGetValue(key, out T? memVal))
                return memVal;

            if (_distributed != null)
            {
                try
                {
                    var cachedJson = await _distributed.GetStringAsync(key);
                    if (!string.IsNullOrEmpty(cachedJson))
                    {
                        var val = JsonSerializer.Deserialize<T>(cachedJson, JsonOpts);
                        _memory.Set(key, val, TimeSpan.FromSeconds(Math.Min(ttl.TotalSeconds, 30)));
                        return val;
                    }
                }
                catch (JsonException ex)
                {
                    _logger?.LogWarning(ex, "Distributed cache JSON corrupted in GetOrSet for key '{CacheKey}'. Evicting entry.", key);
                    try { await _distributed.RemoveAsync(key); } catch (Exception removeEx) { _logger?.LogWarning(removeEx, "Failed to evict corrupted cache key '{CacheKey}'.", key); }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Distributed cache GetOrSet read failed for key '{CacheKey}'. Falling back to factory.", key);
                }
            }

            var fresh = await factory();
            _memory.Set(key, fresh, ttl);

            if (_distributed != null)
            {
                try
                {
                    await _distributed.SetStringAsync(
                        key,
                        JsonSerializer.Serialize(fresh, JsonOpts),
                        new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl });
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Distributed cache GetOrSet write failed for key '{CacheKey}'.", key);
                }
            }

            return fresh;
        }

        public async Task RemoveAsync(string key)
        {
            _memory.Remove(key);
            if (_distributed != null)
            {
                try
                {
                    await _distributed.RemoveAsync(key);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Distributed cache REMOVE failed for key '{CacheKey}'.", key);
                }
            }
            if (_backplane != null)
            {
                await _backplane.PublishInvalidationAsync(_instanceId, key);
            }
        }

        public void Dispose()
        {
            _subscription?.Dispose();
        }
    }
}
