using System.Diagnostics;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ERP.BuildingBlocks.Observability;

/// <summary>
/// V4.4 Lightweight Observability & Prometheus-compatible /metrics endpoint (zero external dependency).
/// </summary>
public sealed class ServiceMetricsRegistry
{
    private long _totalRequests;
    private long _error4xx;
    private long _error5xx;
    private long _totalDurationMs;

    public void Record(int statusCode, long elapsedMs)
    {
        Interlocked.Increment(ref _totalRequests);
        Interlocked.Add(ref _totalDurationMs, elapsedMs);
        if (statusCode is >= 400 and < 500) Interlocked.Increment(ref _error4xx);
        else if (statusCode >= 500) Interlocked.Increment(ref _error5xx);
    }

    public string RenderPrometheus(string serviceName)
    {
        var total = Interlocked.Read(ref _totalRequests);
        var e4 = Interlocked.Read(ref _error4xx);
        var e5 = Interlocked.Read(ref _error5xx);
        var dur = Interlocked.Read(ref _totalDurationMs);
        var avg = total > 0 ? (double)dur / total : 0;

        var sb = new StringBuilder();
        sb.AppendLine($"# HELP erp_http_requests_total Total HTTP requests handled by {serviceName}");
        sb.AppendLine($"# TYPE erp_http_requests_total counter");
        sb.AppendLine($"erp_http_requests_total{{service=\"{serviceName}\"}} {total}");
        sb.AppendLine($"erp_http_errors_4xx_total{{service=\"{serviceName}\"}} {e4}");
        sb.AppendLine($"erp_http_errors_5xx_total{{service=\"{serviceName}\"}} {e5}");
        sb.AppendLine($"erp_http_duration_avg_ms{{service=\"{serviceName}\"}} {avg:F2}");
        return sb.ToString();
    }
}

public static class ServiceMetricsExtensions
{
    public static IApplicationBuilder UseErpMetrics(this WebApplication app, string serviceName)
    {
        var registry = new ServiceMetricsRegistry();
        app.Use(async (ctx, next) =>
        {
            if (ctx.Request.Path.Equals("/metrics", StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.ContentType = "text/plain; version=0.0.4; charset=utf-8";
                await ctx.Response.WriteAsync(registry.RenderPrometheus(serviceName));
                return;
            }
            var sw = Stopwatch.StartNew();
            var statusCode = StatusCodes.Status500InternalServerError;
            try
            {
                await next();
                statusCode = ctx.Response.StatusCode;
            }
            catch
            {
                statusCode = ctx.Response.HasStarted && ctx.Response.StatusCode >= 400
                    ? ctx.Response.StatusCode
                    : StatusCodes.Status500InternalServerError;
                throw;
            }
            finally
            {
                sw.Stop();
                registry.Record(statusCode, sw.ElapsedMilliseconds);
            }
        });
        return app;
    }
}
