using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace ERP.BuildingBlocks.Caching
{
    /// <summary>
    /// Kho bộ đếm nguyên tử phân tán (ưu tiên Redis Lua INCRBY+PEXPIRE nguyên tử, tự fallback sang bộ nhớ cục bộ khi Redis chưa bật)
    /// dùng cho Distributed Rate Limiting và Anti-Abuse Multi-Dimension Velocity Guard (V17.0 / IMP-SEC-004).
    /// </summary>
    public interface IAtomicCounterStore
    {
        Task<long> IncrementAsync(string key, TimeSpan window, long delta = 1, CancellationToken ct = default);
        Task<long> GetAsync(string key, CancellationToken ct = default);
        Task SetAsync(string key, long value, TimeSpan ttl, CancellationToken ct = default);
        Task RemoveAsync(string key, CancellationToken ct = default);
    }

    /// <summary>
    /// Abstraction tầng Redis để phân tách rạch ròi trạng thái Redis Up (Cache Miss -> trả null, KHÔNG đọc _memoryFallback)
    /// với Redis Down (Fallback cục bộ), đồng thời cho phép kiểm thử đa instance trong Unit Test.
    /// </summary>
    public interface IRedisCacheBackend : IDisposable
    {
        bool IsConfigured { get; }
        bool IsConnected { get; }
        Task<(bool ExecutedOnRedis, byte[]? Value)> TryGetBytesAsync(string fullKey, CancellationToken ct = default);
        Task<bool> TrySetBytesAsync(string fullKey, byte[] value, TimeSpan ttl, CancellationToken ct = default);
        Task<bool> TryRemoveAsync(string fullKey, CancellationToken ct = default);
        Task<(bool ExecutedOnRedis, long Value)> TryIncrementAtomicAsync(string fullKey, long delta, TimeSpan window, CancellationToken ct = default);
        Task<(bool ExecutedOnRedis, long Value)> TryGetCounterAsync(string fullKey, CancellationToken ct = default);
        Task<bool> TrySetCounterAsync(string fullKey, long value, TimeSpan ttl, CancellationToken ct = default);
    }

    /// <summary>
    /// Production Redis Backend dùng StackExchange.Redis ConnectionMultiplexer (IMP-SEC-004 / DEF-V17-011):
    /// - Single multiplexed TCP connection pool (loại bỏ hoàn toàn TIME_WAIT exhaustion).
    /// - Hỗ trợ TLS/SSL (Managed Redis Azure/AWS/Upstash), tự reconnect nền với AbortOnConnectFail = false.
    /// - Nhị phân 100% binary-safe qua RedisValue byte[].
    /// - Lua script nguyên tử INCRBY + PEXPIRE trong 1 roundtrip (không bao giờ treo key vô hạn TTL).
    /// </summary>
    internal sealed class StackExchangeRedisBackend : IRedisCacheBackend
    {
        // Lua script đảm bảo INCRBY và thiết lập PEXPIRE diễn ra nguyên tử trong cùng 1 lệnh Redis
        private const string AtomicIncrementLua = @"
local val = redis.call('INCRBY', KEYS[1], ARGV[1])
if tonumber(redis.call('PTTL', KEYS[1])) < 0 then
    redis.call('PEXPIRE', KEYS[1], ARGV[2])
end
return val";

        private readonly IConnectionMultiplexer? _mux;
        private readonly ILogger? _logger;
        private long _circuitOpenUntilTicks;

        public bool IsConfigured => _mux != null;
        public bool IsConnected => _mux != null && _mux.IsConnected && DateTime.UtcNow.Ticks >= Interlocked.Read(ref _circuitOpenUntilTicks);

        public StackExchangeRedisBackend(IConfiguration config, ILogger? logger = null)
        {
            _logger = logger;
            var rawConn = config["Redis:ConnectionString"]
                ?? config.GetConnectionString("Redis")
                ?? Environment.GetEnvironmentVariable("ERP_REDIS_CONNECTION");

            if (string.IsNullOrWhiteSpace(rawConn))
                return;

            try
            {
                var options = ParseConfiguration(rawConn, config);
                _mux = ConnectionMultiplexer.Connect(options);
            }
            catch (Exception ex)
            {
                OpenCircuit(ex, "Khởi tạo StackExchange.Redis ConnectionMultiplexer thất bại");
            }
        }

        internal static ConfigurationOptions ParseConfiguration(string rawConn, IConfiguration? config = null)
        {
            var trimmed = rawConn.Trim();
            ConfigurationOptions opts;

            if (trimmed.StartsWith("redis://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("rediss://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = new Uri(trimmed);
                opts = new ConfigurationOptions
                {
                    Ssl = uri.Scheme.Equals("rediss", StringComparison.OrdinalIgnoreCase)
                };
                opts.EndPoints.Add(uri.Host, uri.Port > 0 ? uri.Port : 6379);
                if (!string.IsNullOrEmpty(uri.UserInfo))
                {
                    var parts = uri.UserInfo.Split(':', 2);
                    if (parts.Length == 2)
                    {
                        if (!string.IsNullOrEmpty(parts[0])) opts.User = Uri.UnescapeDataString(parts[0]);
                        opts.Password = Uri.UnescapeDataString(parts[1]);
                    }
                    else
                    {
                        opts.Password = Uri.UnescapeDataString(parts[0]);
                    }
                }
            }
            else
            {
                opts = ConfigurationOptions.Parse(trimmed);
            }

            if (config != null && config.GetValue<bool>("Redis:UseSsl", false))
                opts.Ssl = true;

            opts.AbortOnConnectFail = false;
            opts.ConnectRetry = Math.Max(opts.ConnectRetry, 2);
            if (opts.ConnectTimeout <= 0 || opts.ConnectTimeout > 3000) opts.ConnectTimeout = 1000;
            if (opts.SyncTimeout <= 0 || opts.SyncTimeout > 3000) opts.SyncTimeout = 1000;
            if (opts.AsyncTimeout <= 0 || opts.AsyncTimeout > 3000) opts.AsyncTimeout = 1000;
            opts.ReconnectRetryPolicy = new ExponentialRetry(1000, 15000);
            return opts;
        }

        private bool CanUseRedis()
            => _mux != null && _mux.IsConnected && DateTime.UtcNow.Ticks >= Interlocked.Read(ref _circuitOpenUntilTicks);

        private void OpenCircuit(Exception ex, string context)
        {
            Interlocked.Exchange(ref _circuitOpenUntilTicks, DateTime.UtcNow.AddSeconds(15).Ticks);
            _logger?.LogWarning(ex, "{Context}; mở circuit-breaker 15s và chuyển sang local fallback.", context);
        }

        public async Task<(bool ExecutedOnRedis, byte[]? Value)> TryGetBytesAsync(string fullKey, CancellationToken ct = default)
        {
            if (!CanUseRedis()) return (false, null);
            try
            {
                var db = _mux!.GetDatabase();
                var val = await db.StringGetAsync(fullKey).WaitAsync(ct);
                return (true, val.IsNull ? null : (byte[]?)val);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                OpenCircuit(ex, "Redis GET failed");
                return (false, null);
            }
        }

        public async Task<bool> TrySetBytesAsync(string fullKey, byte[] value, TimeSpan ttl, CancellationToken ct = default)
        {
            if (!CanUseRedis()) return false;
            try
            {
                var db = _mux!.GetDatabase();
                await db.StringSetAsync(fullKey, value, ttl).WaitAsync(ct);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                OpenCircuit(ex, "Redis SET failed");
                return false;
            }
        }

        public async Task<bool> TryRemoveAsync(string fullKey, CancellationToken ct = default)
        {
            if (!CanUseRedis()) return false;
            try
            {
                var db = _mux!.GetDatabase();
                await db.KeyDeleteAsync(fullKey).WaitAsync(ct);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                OpenCircuit(ex, "Redis DEL failed");
                return false;
            }
        }

        public async Task<(bool ExecutedOnRedis, long Value)> TryIncrementAtomicAsync(string fullKey, long delta, TimeSpan window, CancellationToken ct = default)
        {
            if (!CanUseRedis()) return (false, 0);
            try
            {
                var db = _mux!.GetDatabase();
                var ttlMs = Math.Max(1000L, (long)Math.Ceiling(window.TotalMilliseconds));
                var result = await db.ScriptEvaluateAsync(
                    AtomicIncrementLua,
                    new RedisKey[] { fullKey },
                    new RedisValue[] { delta, ttlMs }).WaitAsync(ct);
                return (true, (long)result);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                OpenCircuit(ex, "Redis Lua atomic INCRBY+PEXPIRE failed");
                return (false, 0);
            }
        }

        public async Task<(bool ExecutedOnRedis, long Value)> TryGetCounterAsync(string fullKey, CancellationToken ct = default)
        {
            if (!CanUseRedis()) return (false, 0);
            try
            {
                var db = _mux!.GetDatabase();
                var val = await db.StringGetAsync(fullKey).WaitAsync(ct);
                if (val.IsNull) return (true, 0);
                return (true, val.TryParse(out long parsed) ? parsed : 0);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                OpenCircuit(ex, "Redis counter GET failed");
                return (false, 0);
            }
        }

        public async Task<bool> TrySetCounterAsync(string fullKey, long value, TimeSpan ttl, CancellationToken ct = default)
        {
            if (!CanUseRedis()) return false;
            try
            {
                var db = _mux!.GetDatabase();
                await db.StringSetAsync(fullKey, value, ttl).WaitAsync(ct);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                OpenCircuit(ex, "Redis counter SET failed");
                return false;
            }
        }

        public void Dispose()
        {
            try { _mux?.Dispose(); } catch { /* ignore */ }
        }
    }

    /// <summary>
    /// Triển khai IDistributedCache + IAtomicCounterStore chuẩn Production (IMP-SEC-004 / DEF-V17-011):
    /// - Khi Redis ĐANG KẾT NỐI: Redis là nguồn chân lý duy nhất. Cache Miss hoặc key bị xóa từ instance khác
    ///   luôn trả về null (và xóa bản cục bộ), tuyệt đối KHÔNG trả stale data từ _memoryFallback!
    /// - Khi Redis KHÔNG CẤU HÌNH hoặc MẤT KẾT NỐI (circuit open): fallback an toàn sang IMemoryCache cục bộ.
    /// </summary>
    public sealed class ErpRedisDistributedCache : IDistributedCache, IAtomicCounterStore, IDisposable
    {
        private readonly IRedisCacheBackend _redis;
        private readonly IMemoryCache _memoryFallback;
        private readonly string _keyPrefix;
        private readonly ConcurrentDictionary<string, (long Value, DateTime ExpiresUtc)> _localCounters = new(StringComparer.Ordinal);
        private readonly bool _ownsBackend;

        public ErpRedisDistributedCache(
            IMemoryCache memoryFallback,
            IConfiguration config,
            ILogger<ErpRedisDistributedCache>? logger = null)
            : this(memoryFallback, new StackExchangeRedisBackend(config, logger), config["Redis:InstancePrefix"] ?? "erp:", ownsBackend: true)
        {
        }

        public ErpRedisDistributedCache(
            IMemoryCache memoryFallback,
            IRedisCacheBackend redisBackend,
            string keyPrefix = "erp:",
            bool ownsBackend = false)
        {
            _memoryFallback = memoryFallback;
            _redis = redisBackend;
            _keyPrefix = string.IsNullOrWhiteSpace(keyPrefix) ? "erp:" : keyPrefix;
            _ownsBackend = ownsBackend;
        }

        private string Prefixed(string key) => string.Concat(_keyPrefix, key);

        public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            var fullKey = Prefixed(key);
            var (executedOnRedis, redisBytes) = await _redis.TryGetBytesAsync(fullKey, token);
            if (executedOnRedis)
            {
                // DEF-V17-011: Redis đã trả lời thành công -> tuyệt đối không đọc _memoryFallback khi miss!
                if (redisBytes == null)
                    _memoryFallback.Remove(fullKey);
                return redisBytes;
            }

            return _memoryFallback.TryGetValue(fullKey, out byte[]? mem) ? mem : null;
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
            => SetAsync(key, value, options).GetAwaiter().GetResult();

        public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            var ttl = ResolveTtl(options);
            var fullKey = Prefixed(key);

            var writtenToRedis = await _redis.TrySetBytesAsync(fullKey, value, ttl, token);
            if (!writtenToRedis)
            {
                _memoryFallback.Set(fullKey, value, ttl);
            }
            else
            {
                // Khi Redis đang sống, không giữ bản copy stale trong _memoryFallback để tránh lệch khi instance khác RemoveAsync
                _memoryFallback.Remove(fullKey);
            }
        }

        public void Refresh(string key) { }

        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;

        public void Remove(string key) => RemoveAsync(key).GetAwaiter().GetResult();

        public async Task RemoveAsync(string key, CancellationToken token = default)
        {
            var fullKey = Prefixed(key);
            _memoryFallback.Remove(fullKey);
            _localCounters.TryRemove(fullKey, out _);
            await _redis.TryRemoveAsync(fullKey, token);
        }

        public async Task<long> IncrementAsync(string key, TimeSpan window, long delta = 1, CancellationToken ct = default)
        {
            var fullKey = Prefixed(key);
            var (executedOnRedis, redisVal) = await _redis.TryIncrementAtomicAsync(fullKey, delta, window, ct);
            if (executedOnRedis)
                return redisVal;

            var now = DateTime.UtcNow;
            var updated = _localCounters.AddOrUpdate(
                fullKey,
                _ => (delta, now.Add(window)),
                (_, prev) => prev.ExpiresUtc <= now ? (delta, now.Add(window)) : (prev.Value + delta, prev.ExpiresUtc));
            return updated.Value;
        }

        async Task<long> IAtomicCounterStore.GetAsync(string key, CancellationToken ct)
        {
            var fullKey = Prefixed(key);
            var (executedOnRedis, redisVal) = await _redis.TryGetCounterAsync(fullKey, ct);
            if (executedOnRedis)
                return redisVal;

            if (_localCounters.TryGetValue(fullKey, out var entry) && entry.ExpiresUtc > DateTime.UtcNow)
                return entry.Value;
            return 0;
        }

        public async Task SetAsync(string key, long value, TimeSpan ttl, CancellationToken ct = default)
        {
            var fullKey = Prefixed(key);
            var writtenToRedis = await _redis.TrySetCounterAsync(fullKey, value, ttl, ct);
            if (!writtenToRedis)
            {
                _localCounters[fullKey] = (value, DateTime.UtcNow.Add(ttl));
            }
            else
            {
                _localCounters.TryRemove(fullKey, out _);
            }
        }

        private static TimeSpan ResolveTtl(DistributedCacheEntryOptions? options)
        {
            if (options?.AbsoluteExpirationRelativeToNow is { } rel && rel > TimeSpan.Zero)
                return rel;
            if (options?.SlidingExpiration is { } sliding && sliding > TimeSpan.Zero)
                return sliding;
            if (options?.AbsoluteExpiration is { } abs)
            {
                var diff = abs - DateTimeOffset.UtcNow;
                if (diff > TimeSpan.Zero) return diff;
            }
            return TimeSpan.FromMinutes(5);
        }

        public void Dispose()
        {
            if (_ownsBackend)
                _redis.Dispose();
        }
    }

    public static class ErpDistributedCacheExtensions
    {
        /// <summary>
        /// Đăng ký trọn gói IMemoryCache + ErpRedisDistributedCache (StackExchange.Redis Multiplexer + Lua Atomic Counter) + IAppCacheService.
        /// Gọi đồng nhất trên toàn bộ 11 microservices + ApiGateway (V17.0 / IMP-SEC-004).
        /// </summary>
        public static IServiceCollection AddErpDistributedCache(this IServiceCollection services, IConfiguration config)
        {
            services.AddMemoryCache();
            services.AddSingleton<ErpRedisDistributedCache>();
            services.AddSingleton<IDistributedCache>(sp => sp.GetRequiredService<ErpRedisDistributedCache>());
            services.AddSingleton<IAtomicCounterStore>(sp => sp.GetRequiredService<ErpRedisDistributedCache>());
            services.AddSingleton<IDistributedLockProvider, RedisDistributedLockProvider>();
            services.AddSingleton<ICacheInvalidationBackplane, RedisPubSubCacheInvalidationBackplane>();
            services.AddSingleton<IAppCacheService, HybridCacheService>();
            return services;
        }
    }
}
