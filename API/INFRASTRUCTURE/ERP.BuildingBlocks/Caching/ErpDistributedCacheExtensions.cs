using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ERP.BuildingBlocks.Caching
{
    /// <summary>
    /// Kho bộ đếm nguyên tử phân tán (ưu tiên Redis INCR/EXPIRE, tự fallback sang bộ nhớ cục bộ khi Redis chưa bật)
    /// dùng cho Distributed Rate Limiting và Anti-Abuse Multi-Dimension Velocity Guard (V17.0).
    /// </summary>
    public interface IAtomicCounterStore
    {
        Task<long> IncrementAsync(string key, TimeSpan window, long delta = 1, CancellationToken ct = default);
        Task<long> GetAsync(string key, CancellationToken ct = default);
        Task SetAsync(string key, long value, TimeSpan ttl, CancellationToken ct = default);
        Task RemoveAsync(string key, CancellationToken ct = default);
    }

    /// <summary>
    /// Lightweight RESP2 Redis client (zero external NuGet dependency) hỗ trợ GET / SET EX / DEL / INCRBY / EXPIRE.
    /// Có Circuit-Breaker 15 giây để tự động fallback về bộ nhớ cục bộ khi Redis chưa khởi động (dev/test offline),
    /// đồng thời tự phục hồi ngay khi Redis sẵn sàng.
    /// </summary>
    internal sealed class LightweightRedisRespClient
    {
        private readonly string _host;
        private readonly int _port;
        private readonly string? _password;
        private readonly int _connectTimeoutMs;
        private readonly ILogger? _logger;
        private DateTime _circuitOpenUntilUtc = DateTime.MinValue;

        public bool IsConfigured { get; }

        public LightweightRedisRespClient(string? connectionString, ILogger? logger = null)
        {
            _logger = logger;
            _connectTimeoutMs = 400;
            _host = "localhost";
            _port = 6379;

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                IsConfigured = false;
                return;
            }

            // Hỗ trợ định dạng: "localhost:6379,password=xxx" hoặc "redis://:pass@host:6379"
            var raw = connectionString.Trim();
            if (raw.StartsWith("redis://", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(raw, UriKind.Absolute, out var uri))
            {
                _host = uri.Host;
                _port = uri.Port > 0 ? uri.Port : 6379;
                if (!string.IsNullOrEmpty(uri.UserInfo))
                {
                    var parts = uri.UserInfo.Split(':', 2);
                    _password = parts.Length == 2 ? parts[1] : parts[0];
                }
                IsConfigured = true;
                return;
            }

            var segments = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (segments.Length > 0)
            {
                var hp = segments[0].Split(':', 2);
                _host = hp[0];
                if (hp.Length == 2 && int.TryParse(hp[1], out var p) && p > 0)
                    _port = p;
                foreach (var seg in segments.Skip(1))
                {
                    if (seg.StartsWith("password=", StringComparison.OrdinalIgnoreCase))
                        _password = seg["password=".Length..];
                }
                IsConfigured = !string.IsNullOrWhiteSpace(_host);
            }
        }

        public bool CanAttempt => IsConfigured && DateTime.UtcNow >= _circuitOpenUntilUtc;

        public async Task<string?> ExecuteAsync(CancellationToken ct, params string[] args)
        {
            if (!CanAttempt) return null;

            try
            {
                using var tcp = new TcpClient();
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeoutCts.CancelAfter(_connectTimeoutMs);
                await tcp.ConnectAsync(_host, _port, timeoutCts.Token);

                await using var stream = tcp.GetStream();
                if (!string.IsNullOrEmpty(_password))
                {
                    var authPayload = EncodeRespCommand("AUTH", _password);
                    await stream.WriteAsync(authPayload, timeoutCts.Token);
                    _ = await ReadRespValueAsync(stream, timeoutCts.Token);
                }

                var payload = EncodeRespCommand(args);
                await stream.WriteAsync(payload, timeoutCts.Token);
                return await ReadRespValueAsync(stream, timeoutCts.Token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                _circuitOpenUntilUtc = DateTime.UtcNow.AddSeconds(15);
                _logger?.LogDebug(ex, "Redis RESP ({Host}:{Port}) unreachable; circuit open 15s, falling back to local memory.", _host, _port);
                return null;
            }
        }

        private static byte[] EncodeRespCommand(params string[] args)
        {
            var sb = new StringBuilder();
            sb.Append('*').Append(args.Length).Append("\r\n");
            foreach (var arg in args)
            {
                var byteLen = Encoding.UTF8.GetByteCount(arg);
                sb.Append('$').Append(byteLen).Append("\r\n").Append(arg).Append("\r\n");
            }
            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        private static async Task<string?> ReadRespValueAsync(NetworkStream stream, CancellationToken ct)
        {
            var headerLine = await ReadLineAsync(stream, ct);
            if (string.IsNullOrEmpty(headerLine)) return null;

            var prefix = headerLine[0];
            var rest = headerLine[1..];
            if (prefix == '+' || prefix == ':') return rest;
            if (prefix == '-') return null;
            if (prefix == '$')
            {
                if (!int.TryParse(rest, out var len) || len < 0) return null;
                var buffer = new byte[len + 2];
                var total = 0;
                while (total < buffer.Length)
                {
                    var read = await stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), ct);
                    if (read <= 0) break;
                    total += read;
                }
                return Encoding.UTF8.GetString(buffer, 0, Math.Min(len, total));
            }
            return rest;
        }

        private static async Task<string> ReadLineAsync(NetworkStream stream, CancellationToken ct)
        {
            var bytes = new List<byte>(64);
            var single = new byte[1];
            while (true)
            {
                var n = await stream.ReadAsync(single.AsMemory(0, 1), ct);
                if (n <= 0) break;
                if (single[0] == '\n')
                {
                    if (bytes.Count > 0 && bytes[^1] == '\r')
                        bytes.RemoveAt(bytes.Count - 1);
                    break;
                }
                bytes.Add(single[0]);
            }
            return Encoding.UTF8.GetString(bytes.ToArray());
        }
    }

    /// <summary>
    /// Triển khai IDistributedCache + IAtomicCounterStore sử dụng Redis RESP2 với fallback IMemoryCache an toàn.
    /// Đảm bảo 11/11 microservices chia sẻ trạng thái License, Revoked Session & Anti-Abuse Counters khi chạy cùng Redis.
    /// </summary>
    public sealed class ErpRedisDistributedCache : IDistributedCache, IAtomicCounterStore
    {
        private readonly LightweightRedisRespClient _redis;
        private readonly IMemoryCache _memoryFallback;
        private readonly string _keyPrefix;
        private readonly ConcurrentDictionary<string, (long Value, DateTime ExpiresUtc)> _localCounters = new(StringComparer.Ordinal);

        public ErpRedisDistributedCache(
            IMemoryCache memoryFallback,
            IConfiguration config,
            ILogger<ErpRedisDistributedCache>? logger = null)
        {
            _memoryFallback = memoryFallback;
            var conn = config["Redis:ConnectionString"]
                ?? config.GetConnectionString("Redis")
                ?? Environment.GetEnvironmentVariable("ERP_REDIS_CONNECTION");
            _keyPrefix = config["Redis:InstancePrefix"] ?? "erp:";
            _redis = new LightweightRedisRespClient(conn, logger);
        }

        private string Prefixed(string key) => string.Concat(_keyPrefix, key);

        public byte[]? Get(string key) => GetAsync(key).GetAwaiter().GetResult();

        public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            if (_redis.CanAttempt)
            {
                var raw = await _redis.ExecuteAsync(token, "GET", Prefixed(key));
                if (raw != null)
                    return Encoding.UTF8.GetBytes(raw);
            }

            return _memoryFallback.TryGetValue(Prefixed(key), out byte[]? mem) ? mem : null;
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
            => SetAsync(key, value, options).GetAwaiter().GetResult();

        public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            var ttl = ResolveTtl(options);
            var fullKey = Prefixed(key);
            _memoryFallback.Set(fullKey, value, ttl);

            if (_redis.CanAttempt)
            {
                var ttlSec = Math.Max(1, (int)Math.Ceiling(ttl.TotalSeconds));
                var text = Encoding.UTF8.GetString(value);
                await _redis.ExecuteAsync(token, "SET", fullKey, text, "EX", ttlSec.ToString());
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

            if (_redis.CanAttempt)
            {
                await _redis.ExecuteAsync(token, "DEL", fullKey);
            }
        }

        public async Task<long> IncrementAsync(string key, TimeSpan window, long delta = 1, CancellationToken ct = default)
        {
            var fullKey = Prefixed(key);
            var ttlSec = Math.Max(1, (int)Math.Ceiling(window.TotalSeconds));

            if (_redis.CanAttempt)
            {
                var res = await _redis.ExecuteAsync(ct, "INCRBY", fullKey, delta.ToString());
                if (res != null && long.TryParse(res, out var redisVal))
                {
                    if (redisVal <= delta)
                    {
                        await _redis.ExecuteAsync(ct, "EXPIRE", fullKey, ttlSec.ToString());
                    }
                    return redisVal;
                }
            }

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
            if (_redis.CanAttempt)
            {
                var res = await _redis.ExecuteAsync(ct, "GET", fullKey);
                if (res != null && long.TryParse(res, out var redisVal))
                    return redisVal;
            }

            if (_localCounters.TryGetValue(fullKey, out var entry) && entry.ExpiresUtc > DateTime.UtcNow)
                return entry.Value;
            return 0;
        }

        public async Task SetAsync(string key, long value, TimeSpan ttl, CancellationToken ct = default)
        {
            var fullKey = Prefixed(key);
            _localCounters[fullKey] = (value, DateTime.UtcNow.Add(ttl));
            if (_redis.CanAttempt)
            {
                var ttlSec = Math.Max(1, (int)Math.Ceiling(ttl.TotalSeconds));
                await _redis.ExecuteAsync(ct, "SET", fullKey, value.ToString(), "EX", ttlSec.ToString());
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
    }

    public static class ErpDistributedCacheExtensions
    {
        /// <summary>
        /// Đăng ký trọn gói IMemoryCache + ErpRedisDistributedCache (IDistributedCache + IAtomicCounterStore) + IAppCacheService (HybridCacheService).
        /// Gọi đồng nhất trên toàn bộ 11 microservices + ApiGateway (V17.0 — khắc phục FND-002 & N+1 HTTP của LicenseGuardMiddleware).
        /// </summary>
        public static IServiceCollection AddErpDistributedCache(this IServiceCollection services, IConfiguration config)
        {
            services.AddMemoryCache();
            services.AddSingleton<ErpRedisDistributedCache>();
            services.AddSingleton<IDistributedCache>(sp => sp.GetRequiredService<ErpRedisDistributedCache>());
            services.AddSingleton<IAtomicCounterStore>(sp => sp.GetRequiredService<ErpRedisDistributedCache>());
            services.AddSingleton<IAppCacheService, HybridCacheService>();
            return services;
        }
    }
}
