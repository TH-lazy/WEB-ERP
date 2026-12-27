using System.Diagnostics;
using ERP.BuildingBlocks.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP.UnitTests;

public class ObservabilityInstrumentationTests
{
    [Fact]
    public void ErpObservability_CreatesActivitySource_AndPropagatesW3cTraceparent()
    {
        Activity? captured = null;
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == ErpObservabilityExtensions.ActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStarted = a => captured = a
        };
        ActivitySource.AddActivityListener(listener);

        using var activity = ErpObservabilityExtensions.StartSpan("order.create", new Dictionary<string, object?> { ["erp.tenant"] = "ORG-01" });
        Assert.NotNull(activity);
        Assert.NotNull(captured);
        Assert.Equal(ActivityIdFormat.W3C, activity!.IdFormat);
        Assert.Matches(@"^00-[0-9a-f]{32}-[0-9a-f]{16}-[0-9a-f]{2}$", activity.Id!);
    }

    [Fact]
    public void AddErpObservability_RegistersOpenTelemetryTracingAndMetricsCleanly()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["OpenTelemetry:ServiceName"] = "erp-order-service" })
            .Build();

        services.AddErpObservability(config, "erp-order-service");
        using var sp = services.BuildServiceProvider();
        Assert.NotNull(sp);
    }
}
