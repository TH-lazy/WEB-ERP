using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using AccountingService.Controllers;
using AccountingService.Services;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using InventoryService.Controllers;
using InventoryService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Controllers;
using OrderService.Models;
using OrderService.Services;
using PlatformService.Controllers;
using PlatformService.Models;
using Xunit;

namespace ERP.UnitTests
{
    public class V17HardeningRegressionTests
    {
        // =========================================================================
        // DEF-V17-001: Broken Access Control on StorefrontThemesController
        // =========================================================================
        [Fact]
        public void DEF_V17_001_StorefrontThemesController_RequiresStaffAdminPolicyAndMultiThemeFeature()
        {
            var ctrlType = typeof(StorefrontThemesController);

            var updateMethod = ctrlType.GetMethod(nameof(StorefrontThemesController.UpdateMyStorefront))!;
            Assert.Contains(updateMethod.GetCustomAttributes<AuthorizeAttribute>(), a => a.Policy == "settings.tenant.update");
            Assert.Contains(updateMethod.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_MULTI_THEME");

            var draftMethod = ctrlType.GetMethod(nameof(StorefrontThemesController.SaveLayoutDraft))!;
            Assert.Contains(draftMethod.GetCustomAttributes<AuthorizeAttribute>(), a => a.Policy == "settings.tenant.update");
            Assert.Contains(draftMethod.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_MULTI_THEME");

            var publishMethod = ctrlType.GetMethod(nameof(StorefrontThemesController.PublishLayout))!;
            Assert.Contains(publishMethod.GetCustomAttributes<AuthorizeAttribute>(), a => a.Policy == "settings.tenant.update");
            Assert.Contains(publishMethod.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_MULTI_THEME");

            var catalogMethod = ctrlType.GetMethod(nameof(StorefrontThemesController.TenantGetThemes))!;
            Assert.Contains(catalogMethod.GetCustomAttributes<AuthorizeAttribute>(), a => a.Policy == "staff.only");
            Assert.Contains(catalogMethod.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_MULTI_THEME");

            var inquiriesMethod = ctrlType.GetMethod(nameof(StorefrontThemesController.GetMyInquiries))!;
            Assert.Contains(inquiriesMethod.GetCustomAttributes<AuthorizeAttribute>(), a => a.Policy == "staff.only");
        }

        [Fact]
        public async Task DEF_V17_001_TenantGetThemes_RejectsNullOrganizationId()
        {
            var controller = new StorefrontThemesController(null!, new TenantContext { OrganizationId = null });
            var result = await controller.TenantGetThemes();
            Assert.IsType<BadRequestObjectResult>(result);
        }

        // =========================================================================
        // DEF-V17-002: BalanceSheet Fail-Closed when OrganizationId missing
        // =========================================================================
        [Fact]
        public async Task DEF_V17_002_GetBalanceSheet_RejectsMissingOrganizationId()
        {
            var controller = new AccountingV17Controller(null!, new TenantContext { OrganizationId = null });
            var result = await controller.GetBalanceSheet();
            Assert.IsType<BadRequestObjectResult>(result);
        }

        // =========================================================================
        // DEF-V17-003: Cross-Tenant Outbox DLQ Disclosure & Replay Protection
        // =========================================================================
        [Fact]
        public async Task DEF_V17_003_OutboxDeadLetters_ForbidsMissingTenantForNonPlatformAdmin()
        {
            var tenant = new TenantContext { OrganizationId = null, IsPlatformAdmin = false };
            var controller = new OrderGovernanceController(null!, tenant, new CurrentUserContext(new HttpContextAccessor()));

            var listRes = await controller.GetDeadLetters(50);
            Assert.IsType<ForbidResult>(listRes);

            var replayRes = await controller.ReplayDeadLetter(12345);
            Assert.IsType<ForbidResult>(replayRes);
        }

        [Fact]
        public async Task DEF_V17_003_OrderV17AppService_ThrowsForbiddenForOutboxDlqWithoutOrgId()
        {
            var svc = new OrderV17AppService(null!);
            await Assert.ThrowsAsync<ForbiddenException>(() => svc.GetOutboxDeadLettersAsync(null, isPlatformAdmin: false));
            await Assert.ThrowsAsync<ForbiddenException>(() => svc.ReplayOutboxMessageAsync(99, Guid.Empty, isPlatformAdmin: false));
        }

        // =========================================================================
        // DEF-V17-004: Server-Side Web Repricing Fail-Closed & Anti-Tampering
        // =========================================================================
        [Fact]
        public async Task DEF_V17_004_WebRepricing_BlocksBuybackAndIgnoresSpoofedConversionFactor()
        {
            var variantId = Guid.NewGuid();
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"success":true,"data":{"sellingPrice":30000000}}""",
                    Encoding.UTF8,
                    "application/json")
            });
            var svc = new OrderAppService(null!, new StubHttpClientFactory("ProductInternalApi", "http://localhost:5102", handler));

            // 1. Client tries to spoof ConversionFactorSnapshot = 0.0001 and UnitPrice = 1 VND
            var tamperedLine = new CreateOrderLineRequest
            {
                ProductRef = Guid.NewGuid(),
                VariantRef = variantId,
                SkuCode = "IP16PM-256",
                Qty = 1m,
                UnitPrice = 1m,
                LineDiscount = 500000m,
                ConversionFactorSnapshot = 0.0001m,
                LineType = "SALE"
            };
            await svc.RepriceCustomerWebLinesFromServerAsync(Guid.NewGuid(), "HQ", new List<CreateOrderLineRequest> { tamperedLine });
            Assert.Equal(30_000_000m, tamperedLine.UnitPrice);
            Assert.Equal(1m, tamperedLine.ConversionFactorSnapshot);
            Assert.Equal(0m, tamperedLine.LineDiscount);

            // 2. Client tries to bypass repricing using LineType = BUYBACK
            var buybackLine = new CreateOrderLineRequest
            {
                ProductRef = Guid.NewGuid(),
                VariantRef = variantId,
                SkuCode = "IP16PM-256",
                Qty = 1m,
                UnitPrice = 1m,
                LineType = "BUYBACK"
            };
            await Assert.ThrowsAsync<BusinessException>(() =>
                svc.RepriceCustomerWebLinesFromServerAsync(Guid.NewGuid(), "HQ", new List<CreateOrderLineRequest> { buybackLine }));
        }

        [Fact]
        public async Task DEF_V17_004_WebRepricing_FailClosedWhenProductServiceReturns404Or500()
        {
            var line = new CreateOrderLineRequest
            {
                ProductRef = Guid.NewGuid(),
                VariantRef = Guid.NewGuid(),
                SkuCode = "FAKE-SKU",
                Qty = 1m,
                UnitPrice = 1m,
                LineType = "SALE"
            };

            var svc404 = new OrderAppService(null!, new StubHttpClientFactory(
                "ProductInternalApi", "http://localhost:5102",
                new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound))));
            await Assert.ThrowsAsync<BusinessException>(() =>
                svc404.RepriceCustomerWebLinesFromServerAsync(Guid.NewGuid(), "HQ", new List<CreateOrderLineRequest> { line }));

            var svc503 = new OrderAppService(null!, new StubHttpClientFactory(
                "ProductInternalApi", "http://localhost:5102",
                new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))));
            await Assert.ThrowsAsync<ServiceUnavailableException>(() =>
                svc503.RepriceCustomerWebLinesFromServerAsync(Guid.NewGuid(), "HQ", new List<CreateOrderLineRequest> { line }));
        }

        // =========================================================================
        // DEF-V17-005 & IMP-SEC-004: Trusted Proxy IP Resolution (Anti IP Spoofing)
        // =========================================================================
        [Fact]
        public void DEF_V17_005_ClientIpResolver_IgnoresSpoofedCfConnectingIpFromUntrustedPeer()
        {
            var directClientIp = IPAddress.Parse("118.70.12.99");
            var opts = new TrustedProxyOptions
            {
                TrustedCloudflareProxies = new List<string> { "173.245.48.0/20", "10.0.0.5" }
            };

            // Untrusted direct client sends spoofed CF-Connecting-IP -> MUST BE IGNORED
            var resolvedUntrusted = ClientIpResolver.Resolve(directClientIp, "1.2.3.4", opts);
            Assert.Equal("118.70.12.99", resolvedUntrusted);

            // Trusted Cloudflare/Nginx proxy in allowlist -> CF-Connecting-IP accepted
            var trustedProxyIp = IPAddress.Parse("173.245.48.10");
            var resolvedTrusted = ClientIpResolver.Resolve(trustedProxyIp, "203.113.152.77", opts);
            Assert.Equal("203.113.152.77", resolvedTrusted);

            // No TrustedCloudflareProxies configured -> ALWAYS returns RemoteIpAddress
            var resolvedDefault = ClientIpResolver.Resolve(directClientIp, "9.9.9.9", new TrustedProxyOptions());
            Assert.Equal("118.70.12.99", resolvedDefault);
        }

        // =========================================================================
        // DEF-V17-006: VAS 14 Single Event Routing & Period Lock 50012 -> 409 Conflict
        // =========================================================================
        [Fact]
        public void DEF_V17_006_Vas14EventRouting_NeverDoublePosts_And_Sql50012MapsToConflict409()
        {
            // Pre-delivery payment (WEB / CONFIRMED / RESERVED, not auto-issued) -> ONLY AdvancePaymentReceived (1311)
            Assert.Equal("AdvancePaymentReceived", PaymentAppService.ResolveVas14AccountingEventName(autoIssuedPos: false, orderStatus: "CONFIRMED"));
            Assert.Equal("AdvancePaymentReceived", PaymentAppService.ResolveVas14AccountingEventName(autoIssuedPos: false, orderStatus: "PENDING_CONFIRMATION"));

            // POS instant issue or already SHIPPED/COMPLETED -> OrderPaid (511/3331)
            Assert.Equal("OrderPaid", PaymentAppService.ResolveVas14AccountingEventName(autoIssuedPos: true, orderStatus: "CONFIRMED"));
            Assert.Equal("OrderPaid", PaymentAppService.ResolveVas14AccountingEventName(autoIssuedPos: false, orderStatus: "SHIPPED"));
            Assert.Equal("OrderPaid", PaymentAppService.ResolveVas14AccountingEventName(autoIssuedPos: false, orderStatus: "COMPLETED"));

            // Period Lock SQL 50012 -> ConflictException (HTTP 409)
            var mapped = SqlErrorMapper.TryMap(50012, "Kỳ kế toán đã khóa sổ.", new Exception("sql"));
            var conflict = Assert.IsType<ConflictException>(mapped);
            Assert.Equal(409, conflict.StatusCode);
        }

        // =========================================================================
        // DEF-V17-007: AdminUxMode Present & Serialized on EffectiveLicenseDto
        // =========================================================================
        [Fact]
        public void DEF_V17_007_EffectiveLicenseDto_SerializesAdminUxMode()
        {
            var dto = new EffectiveLicenseDto
            {
                OrganizationId = Guid.NewGuid(),
                PlanCode = "PKG_CATALOG_SHOWCASE",
                AdminUxMode = "LITE_CATALOG"
            };
            var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
            Assert.Contains("\"adminUxMode\":\"LITE_CATALOG\"", json);
        }

        // =========================================================================
        // DEF-V17-009: ReserveBulk Enforces OrganizationId & Warehouse Scope
        // =========================================================================
        [Fact]
        public async Task DEF_V17_009_ReserveBulk_RejectsMissingOrgAndUnauthorizedWarehouse()
        {
            var req = new BulkReserveRequest
            {
                RefNo = "SO-TEST-001",
                Lines = new List<BulkReserveLineDto>
                {
                    new() { WarehouseRef = "WH-OTHER", VariantRef = Guid.NewGuid(), Qty = 1m }
                }
            };

            // 1. Missing OrganizationId -> 400 BadRequest
            var ctrlNoOrg = new InventoryV17Controller(null!, new TenantContext { OrganizationId = null }, new CurrentUserContext(new HttpContextAccessor()));
            Assert.IsType<BadRequestObjectResult>(await ctrlNoOrg.ReserveBulk(req));

            // 2. Staff restricted to WH-ALLOWED trying to reserve WH-OTHER -> 403 Forbid
            var httpCtx = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim("data_scope", "INVENTORY:WAREHOUSE"),
                    new Claim("wh_scope", "WH-ALLOWED")
                }, "TestAuth"))
            };
            var accessor = new HttpContextAccessor { HttpContext = httpCtx };
            var ctrlScoped = new InventoryV17Controller(null!, new TenantContext { OrganizationId = Guid.NewGuid() }, new CurrentUserContext(accessor));
            Assert.IsType<ForbidResult>(await ctrlScoped.ReserveBulk(req));
        }

        // =========================================================================
        // DEF-V17-010: IP Sniping Penalty Recorded Directly by ClientIpHash
        // =========================================================================
        [Fact]
        public async Task DEF_V17_010_AntiAbuse_RecordAbusePenaltyByIpHash_TriggersCooldown()
        {
            var mem = new MemoryCache(new MemoryCacheOptions());
            var cache = new ErpRedisDistributedCache(mem, new ConfigurationBuilder().Build());
            var engine = new AntiAbuseGuardEngine(cache);
            var orgId = Guid.NewGuid();
            const string ip = "113.160.22.55";
            var ipHash = AntiAbuseGuardEngine.ComputeStableHash(ip);

            await engine.RecordAbusePenaltyByIpHashAsync(orgId, ipHash, null);
            await engine.RecordAbusePenaltyByIpHashAsync(orgId, ipHash, null);

            var decision = await engine.EvaluateOrderAsync(new OrderAbuseContext(
                orgId, ip, "fp-1", "other_account", "0909123456", "123 Le Loi", "WEB", "COD",
                new[] { (Guid.NewGuid(), 1m, (decimal?)100m) }));

            Assert.True(decision.RequirePayToLock);
            Assert.Contains("ABUSE_RESERVATION_SNIPING_COOLDOWN", decision.RiskFlags);
        }

        // =========================================================================
        // DEF-V17-011 & IMP-SEC-004: Redis Cross-Instance Invalidation, Binary Safety, Atomic TTL
        // =========================================================================
        [Fact]
        public async Task IMP_SEC_004_RedisCrossInstanceInvalidation_NeverReturnsStaleLocalMemory()
        {
            var sharedBackend = new FakeSharedRedisBackend();
            var memA = new MemoryCache(new MemoryCacheOptions());
            var memB = new MemoryCache(new MemoryCacheOptions());

            var instanceA = new ErpRedisDistributedCache(memA, sharedBackend);
            var instanceB = new ErpRedisDistributedCache(memB, sharedBackend);

            // Prime stale entry inside instanceB's local memory fallback to simulate pre-fix bug
            memB.Set("erp:lic:entitlements:org1", Encoding.UTF8.GetBytes("STALE_OLD_PLAN"), TimeSpan.FromMinutes(5));

            var payload = new byte[] { 0xFF, 0xFE, 0x00, 0x80, 0x42 }; // Non-UTF8 binary payload!
            await instanceA.SetAsync("lic:entitlements:org1", payload, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) });

            // InstanceB reads exact binary bytes from Redis
            var readB = await instanceB.GetAsync("lic:entitlements:org1");
            Assert.Equal(payload, readB);

            // InstanceA removes key -> InstanceB MUST immediately observe null (NOT stale _memoryFallback!)
            await instanceA.RemoveAsync("lic:entitlements:org1");
            var afterRemoveB = await instanceB.GetAsync("lic:entitlements:org1");
            Assert.Null(afterRemoveB);
        }

        [Fact]
        public async Task IMP_SEC_004_RedisAtomicCounter_1000ParallelIncrements_AllHaveTtl()
        {
            var sharedBackend = new FakeSharedRedisBackend();
            var cache = new ErpRedisDistributedCache(new MemoryCache(new MemoryCacheOptions()), sharedBackend);
            IAtomicCounterStore store = cache;

            var tasks = Enumerable.Range(0, 1000)
                .Select(_ => store.IncrementAsync("bench:counter", TimeSpan.FromMinutes(5), 1))
                .ToArray();
            await Task.WhenAll(tasks);

            Assert.Equal(1000L, await store.GetAsync("bench:counter"));
            Assert.True(sharedBackend.HasPositiveTtl("erp:bench:counter"));
        }

        // =========================================================================
        // DEF-V17-011 & IMP-SEC-004: EnvelopeSecretProtector Production Fail-Closed & Key Rotation
        // =========================================================================
        [Fact]
        public void IMP_SEC_004_EnvelopeSecretProtector_ProductionFailClosed_And_KeyRotation()
        {
            // 1. Production WITHOUT Security:DataEncryptionKey MUST FAIL-CLOSED (even if Jwt:SecretKey is set!)
            var prodMissingDek = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ASPNETCORE_ENVIRONMENT"] = "Production",
                    ["Jwt:SecretKey"] = "some-very-long-jwt-secret-key-that-must-not-be-used-for-mfa"
                }).Build();

            Assert.Throws<InvalidOperationException>(() =>
                EnvelopeSecretProtector.ValidateConfiguration(prodMissingDek, forceProduction: true));

            // 2. Key rotation: encrypt with k1, rotate active key to k2 while keeping k1 in LegacyDataEncryptionKeys -> decrypts seamlessly!
            var cfgV1 = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Security:DataEncryptionKeyId"] = "k1",
                    ["Security:DataEncryptionKey"] = "prod-master-key-version-1-minimum-32-chars!"
                }).Build();
            var cipherK1 = EnvelopeSecretProtector.Protect("JBSWY3DPEHPK3PXP", cfgV1);
            Assert.StartsWith("ENCv2:k1:", cipherK1);

            var cfgV2 = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Security:DataEncryptionKeyId"] = "k2",
                    ["Security:DataEncryptionKey"] = "prod-master-key-version-2-rotated-32-chars!",
                    ["Security:LegacyDataEncryptionKeys:k1"] = "prod-master-key-version-1-minimum-32-chars!"
                }).Build();

            Assert.Equal("JBSWY3DPEHPK3PXP", EnvelopeSecretProtector.Unprotect(cipherK1, cfgV2));
            var cipherK2 = EnvelopeSecretProtector.Protect("MFRGGZDFMZTWQ2LK", cfgV2);
            Assert.StartsWith("ENCv2:k2:", cipherK2);
            Assert.Equal("MFRGGZDFMZTWQ2LK", EnvelopeSecretProtector.Unprotect(cipherK2, cfgV2));
        }

        // =========================================================================
        // IMP-SEC-004: HeadlessStorefrontApiKeyMiddleware Verification & CORS
        // =========================================================================
        [Fact]
        public async Task IMP_SEC_004_HeadlessStorefrontApiKeyMiddleware_ValidatesKeyAndEnforcesCors()
        {
            var orgId = Guid.NewGuid();
            const string validKey = "sfk_0123456789abcdef0123456789abcdef";
            var verifier = new StubHeadlessVerifier(validKey, new HeadlessStorefrontKeyResult(
                true, orgId, "fnb-bistro-dark", "ECOMMERCE", new[] { "https://shop.acme.vn" }));

            var services = new ServiceCollection();
            services.AddSingleton<IHeadlessStorefrontKeyVerifier>(verifier);
            var sp = services.BuildServiceProvider();

            var nextCalled = false;
            var mw = new HeadlessStorefrontApiKeyMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

            // 1. Invalid key -> 401 Unauthorized
            var badCtx = new DefaultHttpContext { RequestServices = sp };
            badCtx.Request.Headers[HeadlessStorefrontApiKeyMiddleware.HeaderName] = "sfk_wrong_key";
            var badTenant = new TenantContext();
            await mw.InvokeAsync(badCtx, badTenant);
            Assert.Equal(401, badCtx.Response.StatusCode);
            Assert.False(nextCalled);

            // 2. Valid key with disallowed Origin -> 403 Forbidden
            var corsCtx = new DefaultHttpContext { RequestServices = sp };
            corsCtx.Request.Headers[HeadlessStorefrontApiKeyMiddleware.HeaderName] = validKey;
            corsCtx.Request.Headers.Origin = "https://evil-phishing.example";
            await mw.InvokeAsync(corsCtx, new TenantContext());
            Assert.Equal(403, corsCtx.Response.StatusCode);
            Assert.False(nextCalled);

            // 3. Valid key with allowed Origin -> 200 & TenantContext.OrganizationId bound
            var okCtx = new DefaultHttpContext { RequestServices = sp };
            okCtx.Request.Headers[HeadlessStorefrontApiKeyMiddleware.HeaderName] = validKey;
            okCtx.Request.Headers.Origin = "https://shop.acme.vn";
            var okTenant = new TenantContext();
            await mw.InvokeAsync(okCtx, okTenant);
            Assert.True(nextCalled);
            Assert.Equal(orgId, okTenant.OrganizationId);
            Assert.Equal("https://shop.acme.vn", okCtx.Response.Headers["Access-Control-Allow-Origin"].ToString());
        }

        // =========================================================================
        // Test Doubles
        // =========================================================================
        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
            public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) => _responder = responder;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
                => Task.FromResult(_responder(request));
        }

        private sealed class StubHttpClientFactory : IHttpClientFactory
        {
            private readonly string _expectedName;
            private readonly string _baseUrl;
            private readonly HttpMessageHandler _handler;
            public StubHttpClientFactory(string expectedName, string baseUrl, HttpMessageHandler handler)
            {
                _expectedName = expectedName;
                _baseUrl = baseUrl;
                _handler = handler;
            }
            public HttpClient CreateClient(string name)
            {
                var client = new HttpClient(_handler, disposeHandler: false);
                if (string.Equals(name, _expectedName, StringComparison.OrdinalIgnoreCase))
                    client.BaseAddress = new Uri(_baseUrl);
                return client;
            }
        }

        private sealed class FakeSharedRedisBackend : IRedisCacheBackend
        {
            private readonly ConcurrentDictionary<string, (byte[] Bytes, DateTime ExpiresUtc)> _kv = new(StringComparer.Ordinal);
            private readonly ConcurrentDictionary<string, (long Val, DateTime ExpiresUtc)> _counters = new(StringComparer.Ordinal);

            public bool IsConfigured => true;
            public bool IsConnected => true;

            public bool HasPositiveTtl(string fullKey)
                => _counters.TryGetValue(fullKey, out var entry) && entry.ExpiresUtc > DateTime.UtcNow;

            public Task<(bool ExecutedOnRedis, byte[]? Value)> TryGetBytesAsync(string fullKey, CancellationToken ct = default)
            {
                if (_kv.TryGetValue(fullKey, out var entry) && entry.ExpiresUtc > DateTime.UtcNow)
                    return Task.FromResult<(bool, byte[]?)>((true, entry.Bytes));
                return Task.FromResult<(bool, byte[]?)>((true, null));
            }

            public Task<bool> TrySetBytesAsync(string fullKey, byte[] value, TimeSpan ttl, CancellationToken ct = default)
            {
                _kv[fullKey] = (value, DateTime.UtcNow.Add(ttl));
                return Task.FromResult(true);
            }

            public Task<bool> TryRemoveAsync(string fullKey, CancellationToken ct = default)
            {
                _kv.TryRemove(fullKey, out _);
                _counters.TryRemove(fullKey, out _);
                return Task.FromResult(true);
            }

            public Task<(bool ExecutedOnRedis, long Value)> TryIncrementAtomicAsync(string fullKey, long delta, TimeSpan window, CancellationToken ct = default)
            {
                var now = DateTime.UtcNow;
                var updated = _counters.AddOrUpdate(
                    fullKey,
                    _ => (delta, now.Add(window)),
                    (_, prev) => prev.ExpiresUtc <= now ? (delta, now.Add(window)) : (prev.Val + delta, prev.ExpiresUtc));
                return Task.FromResult((true, updated.Val));
            }

            public Task<(bool ExecutedOnRedis, long Value)> TryGetCounterAsync(string fullKey, CancellationToken ct = default)
            {
                if (_counters.TryGetValue(fullKey, out var entry) && entry.ExpiresUtc > DateTime.UtcNow)
                    return Task.FromResult((true, entry.Val));
                return Task.FromResult((true, 0L));
            }

            public Task<bool> TrySetCounterAsync(string fullKey, long value, TimeSpan ttl, CancellationToken ct = default)
            {
                _counters[fullKey] = (value, DateTime.UtcNow.Add(ttl));
                return Task.FromResult(true);
            }

            public void Dispose() { }
        }

        private sealed class StubHeadlessVerifier : IHeadlessStorefrontKeyVerifier
        {
            private readonly string _validKey;
            private readonly HeadlessStorefrontKeyResult _result;
            public StubHeadlessVerifier(string validKey, HeadlessStorefrontKeyResult result)
            {
                _validKey = validKey;
                _result = result;
            }
            public Task<HeadlessStorefrontKeyResult?> VerifyAsync(string rawApiKey, CancellationToken ct = default)
                => Task.FromResult<HeadlessStorefrontKeyResult?>(
                    HeadlessStorefrontApiKeyMiddleware.ConstantTimeHexEquals(
                        HeadlessStorefrontApiKeyMiddleware.ComputeApiKeySha256Hex(_validKey),
                        HeadlessStorefrontApiKeyMiddleware.ComputeApiKeySha256Hex(rawApiKey))
                        ? _result
                        : null);
        }
    }
}
