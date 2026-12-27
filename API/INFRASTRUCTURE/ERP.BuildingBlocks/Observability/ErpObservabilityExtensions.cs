using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ERP.BuildingBlocks.Observability;

/// <summary>
/// V18.0 (GAP-N11): OpenTelemetry Distributed Tracing (W3C traceparent) & Metrics Histogram Extension
/// dùng chung cho toàn bộ 11 Microservices & API Gateway.
/// </summary>
public static class ErpObservabilityExtensions
{
    public const string ActivitySourceName = "ERP.ELITE";
    public const string MeterName = "ERP.ELITE.Metrics";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName, "18.0.0");
    public static readonly Meter Meter = new(MeterName, "18.0.0");
    public static readonly Histogram<double> HttpRequestDurationSeconds = Meter.CreateHistogram<double>(
        "http_server_request_duration_seconds",
        unit: "s",
        description: "HTTP request latency histogram by service, route, and status_code");

    static ErpObservabilityExtensions()
    {
        Activity.DefaultIdFormat = ActivityIdFormat.W3C;
        Activity.ForceDefaultIdFormat = true;
    }

    public static Activity? StartSpan(string operationName, IDictionary<string, object?>? tags = null)
    {
        var activity = ActivitySource.StartActivity(operationName, ActivityKind.Internal);
        if (activity != null && tags != null)
        {
            foreach (var kv in tags)
            {
                activity.SetTag(kv.Key, kv.Value);
            }
        }
        return activity;
    }

    public static IServiceCollection AddErpObservability(
        this IServiceCollection services,
        IConfiguration configuration,
        string? serviceName = null)
    {
        var resolvedService = !string.IsNullOrWhiteSpace(serviceName)
            ? serviceName.Trim()
            : configuration["OpenTelemetry:ServiceName"]
              ?? Assembly.GetEntryAssembly()?.GetName().Name
              ?? "erp-elite-service";

        var otlpEndpoint = configuration["OpenTelemetry:OtlpEndpoint"]
            ?? Environment.GetEnvironmentVariable("OTEL_EXPORTER_OTLP_ENDPOINT");

        services.AddOpenTelemetry()
            .ConfigureResource(rb => rb.AddService(serviceName: resolvedService, serviceVersion: "18.0.0"))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(ActivitySourceName)
                    .AddSource("Microsoft.Data.SqlClient")
                    .AddAspNetCoreInstrumentation(opts => { opts.RecordException = true; })
                    .AddHttpClientInstrumentation(opts => { opts.RecordException = true; });

                if (!string.IsNullOrWhiteSpace(otlpEndpoint) && Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out var otlpUri))
                {
                    tracing.AddOtlpExporter(o => o.Endpoint = otlpUri);
                }
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(MeterName)
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint) && Uri.TryCreate(otlpEndpoint, UriKind.Absolute, out var otlpUri))
                {
                    metrics.AddOtlpExporter(o => o.Endpoint = otlpUri);
                }
            });

        return services;
    }
}
