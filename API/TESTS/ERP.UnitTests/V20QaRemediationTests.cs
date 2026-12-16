using System.Security.Claims;
using System.Text.Json;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Messaging;
using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using OrderService.Controllers;
using OrderService.Data;
using Xunit;

namespace ERP.UnitTests;

public class V20QaRemediationTests
{
    [Fact]
    public async Task DEF_V20_002_RateLimiter_IgnoresSpoofedClientRpmHeader_AndEnforcesServerLimit()
    {
        using var mem = new MemoryCache(new MemoryCacheOptions());
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:DefaultTenantRpm"] = "2" })
            .Build();
        using var counterStore = new ErpRedisDistributedCache(mem, config);

        var middleware = new RedisTenantRateLimiterMiddleware(
            next: ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            config: config);

        var tenantId = Guid.NewGuid().ToString();

        for (var i = 0; i < 2; i++)
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Headers["X-Organization-Id"] = tenantId;
            ctx.Request.Headers["X-Tenant-Rate-Limit-Rpm"] = "10000"; // Attacker spoof attempt
            await middleware.InvokeAsync(ctx, counterStore);
            Assert.Equal(StatusCodes.Status200OK, ctx.Response.StatusCode);
            Assert.Equal("2", ctx.Response.Headers["X-Tenant-RateLimit-Limit"].ToString());
        }

        // 3rd request MUST still be blocked with 429 despite spoofed 10000 header!
        var ctx3 = new DefaultHttpContext();
        ctx3.Request.Headers["X-Organization-Id"] = tenantId;
        ctx3.Request.Headers["X-Tenant-Rate-Limit-Rpm"] = "10000";
        await middleware.InvokeAsync(ctx3, counterStore);
        Assert.Equal(StatusCodes.Status429TooManyRequests, ctx3.Response.StatusCode);
    }

    [Fact]
    public async Task DEF_V20_002_RateLimiter_UsesJwtOrgId_IgnoresSpoofedOrgHeaderWhenAuthenticated()
    {
        using var mem = new MemoryCache(new MemoryCacheOptions());
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:DefaultTenantRpm"] = "1" })
            .Build();
        using var counterStore = new ErpRedisDistributedCache(mem, config);

        var middleware = new RedisTenantRateLimiterMiddleware(
            next: ctx =>
            {
                ctx.Response.StatusCode = StatusCodes.Status200OK;
                return Task.CompletedTask;
            },
            config: config);

        var realOrgId = Guid.NewGuid().ToString();
        var identity = new ClaimsIdentity(new[] { new Claim("org_id", realOrgId) }, "TestJwt");
        var principal = new ClaimsPrincipal(identity);

        var ctx1 = new DefaultHttpContext { User = principal };
        ctx1.Request.Headers["X-Organization-Id"] = Guid.NewGuid().ToString();
        await middleware.InvokeAsync(ctx1, counterStore);
        Assert.Equal(StatusCodes.Status200OK, ctx1.Response.StatusCode);

        // Attacker rotates X-Organization-Id header on 2nd call -> still throttled under real JWT org_id!
        var ctx2 = new DefaultHttpContext { User = principal };
        ctx2.Request.Headers["X-Organization-Id"] = Guid.NewGuid().ToString();
        await middleware.InvokeAsync(ctx2, counterStore);
        Assert.Equal(StatusCodes.Status429TooManyRequests, ctx2.Response.StatusCode);
    }

    [Fact]
    public async Task DEF_V20_004_ShippingWebhook_FailsClosed_WhenSecretIsMissing()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Webhook:EnforceHmac"] = "true",
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=Shop_OrderDb;Trusted_Connection=True;"
            })
            .Build();
        var repo = new ShipmentWebhookRepository(new OrderDbContext(config));
        var controller = new ShippingWebhooksController(config, repo)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        var res = await controller.HandleCarrierWebhook("GHN", new CarrierWebhookPayload
        {
            TrackingCode = "GHN-TEST-001",
            Status = "delivered"
        });

        var obj = Assert.IsType<ObjectResult>(res);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, obj.StatusCode);
    }

    [Fact]
    public void DEF_V20_005_ApiGatewayConfig_ContainsAllV18ToV20RoutePrefixes()
    {
        var repoRoot = ResolveRepoRoot();
        var gwPath = Path.Combine(repoRoot, "API", "API_GATEWAY", "ApiGateway", "appsettings.json");
        var json = File.ReadAllText(gwPath);
        using var doc = JsonDocument.Parse(json);
        var clusters = doc.RootElement.GetProperty("Clusters");

        var allPrefixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var cluster in clusters.EnumerateObject())
        {
            if (cluster.Value.TryGetProperty("Prefixes", out var prefixes))
            {
                foreach (var p in prefixes.EnumerateArray())
                {
                    if (p.GetString() is { } s) allPrefixes.Add(s);
                }
            }
        }

        Assert.Contains("/api/einvoices", allPrefixes);
        Assert.Contains("/api/shipments", allPrefixes);
        Assert.Contains("/api/manufacturing", allPrefixes);
        Assert.Contains("/api/standard-costing", allPrefixes);
        Assert.Contains("/api/privacy", allPrefixes);
    }

    [Fact]
    public void DEF_V20_011_NoAppServiceInServicesFolder_ImportsDapperDirectly()
    {
        var repoRoot = ResolveRepoRoot();
        var apiDir = Path.Combine(repoRoot, "API");
        var serviceFiles = Directory.GetFiles(apiDir, "*.cs", SearchOption.AllDirectories)
            .Where(f => Path.GetFileName(Path.GetDirectoryName(f)) == "Services"
                     && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();

        var violations = new List<string>();
        foreach (var file in serviceFiles)
        {
            var text = File.ReadAllText(file);
            if (text.Contains("using Dapper;", StringComparison.Ordinal))
                violations.Add(Path.GetRelativePath(repoRoot, file));
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void DEF_V20_007_AmqpEventBusConsumerBase_HasConcreteRuntimeSubclass()
    {
        var consumerType = typeof(AccountingService.Workers.AccountingAmqpEventConsumer);
        Assert.True(typeof(AmqpEventBusConsumerBase).IsAssignableFrom(consumerType));
        Assert.False(consumerType.IsAbstract);
    }

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not locate repository root containing deploy.manifest.json.");
    }
}
