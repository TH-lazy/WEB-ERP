using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ERP.UnitTests;

public class CacheBackplaneAndTenantRateLimitTests
{
    [Fact]
    public async Task PublishingInvalidationFromInstanceA_EvictsKeyFromInstanceB_Immediately()
    {
        var backplane = new InMemoryCacheInvalidationBackplane();
        using var memA = new MemoryCache(new MemoryCacheOptions());
        using var memB = new MemoryCache(new MemoryCacheOptions());

        using var cacheA = new HybridCacheService(memA, distributed: null, logger: null, backplane: backplane);
        using var cacheB = new HybridCacheService(memB, distributed: null, logger: null, backplane: backplane);

        await cacheA.SetAsync("catalog:product:1", "v1", TimeSpan.FromMinutes(5));
        await cacheB.SetAsync("catalog:product:1", "v1", TimeSpan.FromMinutes(5));

        Assert.Equal("v1", await cacheB.GetAsync<string>("catalog:product:1"));

        // Instance A removes key -> broadcasts via backplane -> Instance B L1 evicted immediately!
        await cacheA.RemoveAsync("catalog:product:1");

        Assert.Null(await cacheA.GetAsync<string>("catalog:product:1"));
        Assert.Null(await cacheB.GetAsync<string>("catalog:product:1"));
    }

    [Fact]
    public async Task TenantAHitting100PercentRpm_Gets429WithRetryAfter_WhileTenantBGets200()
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

        var tenantA = Guid.NewGuid().ToString();
        var tenantB = Guid.NewGuid().ToString();

        // Tenant A makes 2 allowed calls
        for (var i = 0; i < 2; i++)
        {
            var ctx = new DefaultHttpContext();
            ctx.Request.Headers["X-Organization-Id"] = tenantA;
            await middleware.InvokeAsync(ctx, counterStore);
            Assert.Equal(StatusCodes.Status200OK, ctx.Response.StatusCode);
        }

        // 3rd call for Tenant A -> 429 + Retry-After
        var ctxA3 = new DefaultHttpContext();
        ctxA3.Request.Headers["X-Organization-Id"] = tenantA;
        await middleware.InvokeAsync(ctxA3, counterStore);
        Assert.Equal(StatusCodes.Status429TooManyRequests, ctxA3.Response.StatusCode);
        Assert.True(ctxA3.Response.Headers.ContainsKey("Retry-After"));

        // Tenant B is completely unaffected -> 200 OK
        var ctxB1 = new DefaultHttpContext();
        ctxB1.Request.Headers["X-Organization-Id"] = tenantB;
        await middleware.InvokeAsync(ctxB1, counterStore);
        Assert.Equal(StatusCodes.Status200OK, ctxB1.Response.StatusCode);
    }
}
