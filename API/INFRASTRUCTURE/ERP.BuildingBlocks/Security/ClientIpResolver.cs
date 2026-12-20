using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.BuildingBlocks.Security
{
    public sealed class TrustedProxyOptions
    {
        public int ForwardLimit { get; set; } = 2;
        public List<string> KnownProxies { get; set; } = new();
        public List<string> KnownNetworks { get; set; } = new();
        public List<string> TrustedCloudflareProxies { get; set; } = new();
    }

    /// <summary>
    /// Chuẩn hóa giải quyết IP client dựa trên Trusted Reverse Proxy Allowlist (DEF-V17-005 & IMP-SEC-004).
    /// - Tuyệt đối KHÔNG gọi KnownProxies.Clear()/KnownNetworks.Clear() để tin cậy mù mọi proxy.
    /// - Tuyệt đối KHÔNG đọc trực tiếp X-Forwarded-For hay CF-Connecting-IP từ nguồn không tin cậy.
    /// - Chỉ sử dụng HttpContext.Connection.RemoteIpAddress sau khi UseForwardedHeaders() xác thực proxy hợp lệ,
    ///   và chỉ chấp nhận CF-Connecting-IP khi peer trực tiếp nằm trong TrustedCloudflareProxies.
    /// </summary>
    public static class ClientIpResolver
    {
        public static IServiceCollection AddErpForwardedHeaders(
            this IServiceCollection services,
            IConfiguration config,
            bool trustLoopbackProxyByDefault = true)
        {
            var opts = new TrustedProxyOptions();
            config.GetSection("ForwardedHeaders").Bind(opts);

            var envProxies = Environment.GetEnvironmentVariable("ERP_KNOWN_PROXIES");
            if (!string.IsNullOrWhiteSpace(envProxies))
            {
                opts.KnownProxies.AddRange(envProxies.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }

            var envNetworks = Environment.GetEnvironmentVariable("ERP_KNOWN_NETWORKS");
            if (!string.IsNullOrWhiteSpace(envNetworks))
            {
                opts.KnownNetworks.AddRange(envNetworks.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }

            var envCf = Environment.GetEnvironmentVariable("ERP_TRUSTED_CLOUDFLARE_PROXIES");
            if (!string.IsNullOrWhiteSpace(envCf))
            {
                opts.TrustedCloudflareProxies.AddRange(envCf.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }

            services.AddSingleton(opts);
            services.Configure<ForwardedHeadersOptions>(fh =>
            {
                fh.ForwardLimit = Math.Clamp(opts.ForwardLimit, 1, 5);
                fh.RequireHeaderSymmetry = false;

                var hasExplicitAllowlist = opts.KnownProxies.Count > 0 || opts.KnownNetworks.Count > 0;

                // Quan trọng trong ASP.NET Core: nếu KnownProxies và KnownNetworks đều rỗng, ForwardedHeadersMiddleware
                // sẽ MẶC ĐỊNH tin tưởng mọi proxy (Fail-Open)! Do đó trên Edge ApiGateway (trustLoopbackProxyByDefault = false),
                // khi chưa cấu hình tường minh KnownProxies/KnownNetworks -> BẮT BUỘC đặt ForwardedHeaders = None (Fail-Closed).
                if (!trustLoopbackProxyByDefault && !hasExplicitAllowlist)
                {
                    fh.ForwardedHeaders = ForwardedHeaders.None;
                    return;
                }

                fh.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                if (!trustLoopbackProxyByDefault)
                {
                    fh.KnownProxies.Clear();
                    fh.KnownNetworks.Clear();
                }

                foreach (var rawProxy in opts.KnownProxies.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (IPAddress.TryParse(rawProxy.Trim(), out var ip))
                        fh.KnownProxies.Add(ip);
                }

                foreach (var rawCidr in opts.KnownNetworks.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (TryParseNetwork(rawCidr, out var network))
                        fh.KnownNetworks.Add(network!);
                }
            });

            return services;
        }

        public static string Resolve(HttpContext ctx, TrustedProxyOptions? options = null)
        {
            options ??= ctx.RequestServices?.GetService<TrustedProxyOptions>();
            var cfHeader = ctx.Request.Headers["CF-Connecting-IP"].FirstOrDefault();
            return Resolve(ctx.Connection.RemoteIpAddress, cfHeader, options);
        }

        public static string Resolve(IPAddress? remoteIp, string? cfConnectingIpHeader, TrustedProxyOptions? options = null)
        {
            if (remoteIp != null && !string.IsNullOrWhiteSpace(cfConnectingIpHeader) && options != null
                && options.TrustedCloudflareProxies.Count > 0
                && IsIpTrusted(remoteIp, options.TrustedCloudflareProxies))
            {
                var candidate = cfConnectingIpHeader.Trim();
                if (IPAddress.TryParse(candidate, out var cfIp))
                    return NormalizeIp(cfIp);
            }

            return remoteIp != null ? NormalizeIp(remoteIp) : "unknown";
        }

        public static bool IsIpTrusted(IPAddress ip, IEnumerable<string> allowlist)
        {
            var normalized = ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip;
            foreach (var entry in allowlist)
            {
                if (string.IsNullOrWhiteSpace(entry)) continue;
                var trimmed = entry.Trim();
                if (trimmed.Contains('/', StringComparison.Ordinal))
                {
                    if (TryParseNetwork(trimmed, out var net) && net != null && net.Contains(normalized))
                        return true;
                }
                else if (IPAddress.TryParse(trimmed, out var exact))
                {
                    var normExact = exact.IsIPv4MappedToIPv6 ? exact.MapToIPv4() : exact;
                    if (normExact.Equals(normalized))
                        return true;
                }
            }
            return false;
        }

        private static bool TryParseNetwork(string cidr, out Microsoft.AspNetCore.HttpOverrides.IPNetwork? network)
        {
            network = null;
            var parts = cidr.Split('/', 2, StringSplitOptions.TrimEntries);
            if (parts.Length != 2) return false;
            if (!IPAddress.TryParse(parts[0], out var prefix)) return false;
            if (!int.TryParse(parts[1], out var prefixLen) || prefixLen < 0) return false;
            var maxBits = prefix.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128;
            if (prefixLen > maxBits) return false;
            network = new Microsoft.AspNetCore.HttpOverrides.IPNetwork(prefix, prefixLen);
            return true;
        }

        private static string NormalizeIp(IPAddress ip)
            => (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString();
    }
}
