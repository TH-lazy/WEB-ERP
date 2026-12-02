using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;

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
    /// tự động fallback sang IMemoryCache cục bộ nếu Redis chưa bật (không làm sập service).
    /// </summary>
    public class HybridCacheService : IAppCacheService
    {
        private readonly IMemoryCache _memory;
        private readonly IDistributedCache? _distributed;
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

        public HybridCacheService(IMemoryCache memory, IDistributedCache? distributed = null)
        {
            _memory = memory;
            _distributed = distributed;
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
                catch { /* Fallback an toàn khi Redis tạm gián đoạn */ }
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
                catch { /* Best-effort cache write */ }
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
                catch { /* Fallback sang DB/Memory khi Redis tạm gián đoạn */ }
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
                catch { /* Best-effort cache write */ }
            }

            return fresh;
        }

        public async Task RemoveAsync(string key)
        {
            _memory.Remove(key);
            if (_distributed != null)
            {
                try { await _distributed.RemoveAsync(key); } catch { }
            }
        }
    }
}
