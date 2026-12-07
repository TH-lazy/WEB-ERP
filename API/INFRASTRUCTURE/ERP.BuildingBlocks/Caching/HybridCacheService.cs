using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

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
    /// Cache-Aside dùng chung: ưu tiên Redis (IDistributedCache) nếu đã cấu hình,
    /// tự động fallback sang IMemoryCache cục bộ nếu Redis chưa bật (không làm sập service),
    /// đồng thời luôn ghi log cảnh báo để không che giấu sự cố Redis / JSON hỏng.
    /// </summary>
    public class HybridCacheService : IAppCacheService
    {
        private readonly IMemoryCache _memory;
        private readonly IDistributedCache? _distributed;
        private readonly ILogger<HybridCacheService>? _logger;
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

        public HybridCacheService(
            IMemoryCache memory,
            IDistributedCache? distributed = null,
            ILogger<HybridCacheService>? logger = null)
        {
            _memory = memory;
            _distributed = distributed;
            _logger = logger;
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
        }
    }
}
