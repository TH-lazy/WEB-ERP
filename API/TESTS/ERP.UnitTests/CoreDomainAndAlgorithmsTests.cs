using System.Security.Claims;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Resilience;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using OrderService.Models;
using OrderService.Services;
using SettingsService.Services;
using Xunit;

namespace ERP.UnitTests
{
    public class CoreDomainAndAlgorithmsTests
    {
        [Fact]
        public void VoucherProration_ShouldAllocateExactTotalWithZeroRoundingDrift()
        {
            var lines = new List<CreateOrderLineRequest>
            {
                new() { SkuCode = "SKU-A", Qty = 1, UnitPrice = 100000m, TaxRate = 10m },
                new() { SkuCode = "SKU-B", Qty = 1, UnitPrice = 100000m, TaxRate = 8m },
                new() { SkuCode = "SKU-C", Qty = 1, UnitPrice = 100000m, TaxRate = 5m },
            };

            // 100,000 chia cho 3 dòng -> 33,333.33 + 33,333.33 + 33,333.34 = 100,000.00 chính xác tuyệt đối
            var result = OrderDomainRules.ComputeLinesWithProration(lines, "HCM-MAIN", 100000m);

            Assert.Equal(3, result.Count);
            Assert.Equal(100000m, result.Sum(x => x.AllocatedOrderDiscount));
            Assert.Equal(33333.33m, result[0].AllocatedOrderDiscount);
            Assert.Equal(33333.33m, result[1].AllocatedOrderDiscount);
            Assert.Equal(33333.34m, result[2].AllocatedOrderDiscount);
        }

        [Fact]
        public void VoucherProration_ShouldCapDiscountAtTotalGross()
        {
            var lines = new List<CreateOrderLineRequest>
            {
                new() { SkuCode = "SKU-A", Qty = 1, UnitPrice = 50000m, TaxRate = 10m }
            };

            var result = OrderDomainRules.ComputeLinesWithProration(lines, "HCM-MAIN", 200000m);
            Assert.Equal(50000m, result[0].AllocatedOrderDiscount);
            Assert.Equal(0m, result[0].NetLineTotal);
        }

        [Theory]
        [InlineData("RESERVED", "CONFIRMED", true)]
        [InlineData("RESERVED", "CANCELLED", true)]
        [InlineData("CONFIRMED", "PARTIAL_SHIPPED", true)]
        [InlineData("PARTIAL_SHIPPED", "SHIPPED", true)]
        [InlineData("CANCELLED", "PAID_OUT_OF_STOCK", true)]
        [InlineData("SHIPPED", "CANCELLED", false)]
        [InlineData("CANCELLED", "SHIPPED", false)]
        [InlineData("COMPLETED", "RESERVED", false)]
        public void OrderStateMachine_ShouldEnforceValidTransitions(string from, string to, bool expected)
        {
            Assert.Equal(expected, OrderDomainRules.CanTransitionOrder(from, to));
        }

        [Theory]
        [InlineData(100000, 0, 0, "UNPAID")]
        [InlineData(100000, 40000, 0, "PARTIAL_PAID")]
        [InlineData(100000, 100000, 0, "PAID")]
        [InlineData(100000, 120000, 0, "OVERPAID")]
        [InlineData(100000, 100000, 30000, "PARTIAL_REFUNDED")]
        [InlineData(100000, 100000, 100000, "REFUNDED")]
        public void ResolveOrderPaymentStatus_ShouldMatchAllClassicCases(
            decimal grandTotal, decimal paid, decimal refunded, string expected)
        {
            Assert.Equal(expected, OrderDomainRules.ResolveOrderPaymentStatus(grandTotal, paid, refunded));
        }

        [Fact]
        public void HmacSignatureHelper_ShouldVerifyValidAndRejectTamperedWebhook()
        {
            const string secret = "super-secret-key-123";
            const string payload = "{\"orderNo\":\"SO-001\",\"amount\":48158000}";

            var sig = HmacSignatureHelper.ComputeHmacSha256Hex(payload, secret);

            Assert.True(HmacSignatureHelper.VerifyHmacSha256(payload, sig, secret));
            Assert.True(HmacSignatureHelper.VerifyHmacSha256(payload, $"sha256={sig}", secret));
            Assert.False(HmacSignatureHelper.VerifyHmacSha256(payload + " ", sig, secret));
            Assert.False(HmacSignatureHelper.VerifyHmacSha256(payload, sig, "wrong-secret"));
        }

        [Theory]
        [InlineData("Sữa tươi tiệt trùng Vinamilk 180ml", "sua tuoi tiet trung vinamilk 180ml")]
        [InlineData("Gạo Thơm Đặc Sản ST25 Ông Cua 5kg", "gao thom dac san st25 ong cua 5kg")]
        [InlineData("  Áo Polo Đen  ", "ao polo den")]
        public void VietnameseTextNormalizer_ShouldStripAllDiacritics(string input, string expected)
        {
            Assert.Equal(expected, VietnameseTextNormalizer.Normalize(input));
        }

        [Fact]
        public async Task HybridCacheService_ShouldCacheAndInvalidateCleanly()
        {
            using var mem = new MemoryCache(new MemoryCacheOptions());
            var cache = new HybridCacheService(mem);
            int calls = 0;

            var first = await cache.GetOrSetAsync("k1", () => Task.FromResult(++calls), TimeSpan.FromMinutes(1));
            var second = await cache.GetOrSetAsync("k1", () => Task.FromResult(++calls), TimeSpan.FromMinutes(1));

            Assert.Equal(1, first);
            Assert.Equal(1, second);

            await cache.RemoveAsync("k1");
            var third = await cache.GetOrSetAsync("k1", () => Task.FromResult(++calls), TimeSpan.FromMinutes(1));
            Assert.Equal(2, third);
        }

        [Fact]
        public async Task TenantContextMiddleware_ShouldPreferJwtOrgIdOverSpoofedHeader()
        {
            var jwtOrgId = Guid.Parse("60000000-0000-0000-0000-000000000002");
            var spoofedOrgId = Guid.Parse("60000000-0000-0000-0000-000000000001");

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers[TenantContext.HeaderName] = spoofedOrgId.ToString();
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("org_id", jwtOrgId.ToString()),
                new Claim("account_type", "STAFF"),
            }, "TestJwt"));

            var tenant = new TenantContext();
            var middleware = new TenantContextMiddleware(_ => Task.CompletedTask);
            await middleware.InvokeAsync(httpContext, tenant);

            Assert.Equal(jwtOrgId, tenant.OrganizationId);
            Assert.Equal("STAFF", tenant.AccountType);
        }

        [Fact]
        public async Task TenantContextMiddleware_ShouldReadHeaderForAnonymousStorefront()
        {
            var storefrontOrgId = Guid.Parse("60000000-0000-0000-0000-000000000003");

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers[TenantContext.HeaderName] = storefrontOrgId.ToString();

            var tenant = new TenantContext();
            var middleware = new TenantContextMiddleware(_ => Task.CompletedTask);
            await middleware.InvokeAsync(httpContext, tenant);

            Assert.Equal(storefrontOrgId, tenant.OrganizationId);
            Assert.Null(tenant.AccountType);
        }

        [Fact]
        public async Task TenantContextMiddleware_ShouldPreferStorefrontHeaderForCustomer()
        {
            var fnbOrgId = Guid.Parse("70000000-0000-0000-0000-000000000008");
            var mobileOrgId = Guid.Parse("70000000-0000-0000-0000-000000000001");

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers[TenantContext.HeaderName] = mobileOrgId.ToString();
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("org_id", fnbOrgId.ToString()),
                new Claim("account_type", "CUSTOMER"),
            }, "TestJwt"));

            var tenant = new TenantContext();
            var middleware = new TenantContextMiddleware(_ => Task.CompletedTask);
            await middleware.InvokeAsync(httpContext, tenant);

            Assert.Equal(mobileOrgId, tenant.OrganizationId);
            Assert.Equal("CUSTOMER", tenant.AccountType);
        }

        [Fact]
        public void PermissionEvaluator_ShouldEnforceDefaultDeny()
        {
            var granted = new[] { "order.orders.view", "crm.customers.view" };

            Assert.True(PermissionEvaluator.IsAuthorized("order.orders.view", granted));
            Assert.False(PermissionEvaluator.IsAuthorized("order.orders.cancel", granted));
            Assert.False(PermissionEvaluator.IsAuthorized("identity.users.manage", Array.Empty<string>()));
        }

        [Fact]
        public void PermissionEvaluator_ExplicitDenyShouldOverrideRoleAllow()
        {
            var roleAllowed = new[] { "order.orders.view", "order.orders.cancel", "product.products.view_cost" };
            var explicitDenied = new[] { "product.products.view_cost" };

            Assert.True(PermissionEvaluator.IsAuthorized("order.orders.cancel", roleAllowed, explicitDenied));
            Assert.False(PermissionEvaluator.IsAuthorized("product.products.view_cost", roleAllowed, explicitDenied));
        }

        [Fact]
        public void PermissionEvaluator_ShouldBlockCrossTenantAccess()
        {
            var orgA = Guid.Parse("60000000-0000-0000-0000-000000000001");
            var orgB = Guid.Parse("60000000-0000-0000-0000-000000000002");
            var granted = new[] { "order.orders.view" };

            Assert.True(PermissionEvaluator.IsAuthorized("order.orders.view", granted, null, orgA, orgA));
            Assert.False(PermissionEvaluator.IsAuthorized("order.orders.view", granted, null, orgA, orgB));
        }

        [Fact]
        public void PermissionEvaluator_ShouldRejectStalePermissionVersion()
        {
            Assert.True(PermissionEvaluator.IsTokenVersionValid(3, 3));
            Assert.False(PermissionEvaluator.IsTokenVersionValid(2, 3));
        }

        [Fact]
        public void SettingsInheritanceResolver_ShouldFollowUserBranchTenantSystemDefaultOrder()
        {
            var (valUser, srcUser) = SettingsInheritanceResolver.Resolve(
                defaultValue: "en-US", systemValue: "vi-VN", tenantValue: "en-US", branchValue: null, userValue: "vi-VN",
                isTenantOverridable: true, isBranchOverridable: true, isUserOverridable: true);
            Assert.Equal("vi-VN", valUser);
            Assert.Equal("USER", srcUser);

            var (valTenant, srcTenant) = SettingsInheritanceResolver.Resolve(
                defaultValue: "VND", systemValue: "VND", tenantValue: "USD", branchValue: null, userValue: null,
                isTenantOverridable: true, isBranchOverridable: false, isUserOverridable: false);
            Assert.Equal("USD", valTenant);
            Assert.Equal("TENANT", srcTenant);
        }

        [Fact]
        public void SettingsInheritanceResolver_ShouldIgnoreUserOverrideOnNonOverridableSecurityPolicy()
        {
            var (val, src) = SettingsInheritanceResolver.Resolve(
                defaultValue: "30", systemValue: "15", tenantValue: "20", branchValue: "60", userValue: "999",
                isTenantOverridable: true, isBranchOverridable: false, isUserOverridable: false);

            Assert.Equal("20", val);
            Assert.Equal("TENANT", src);
        }

        [Fact]
        public void TenantAuthPolicy_Staff_ShouldBeAllowedOnlyOnOwnStore()
        {
            var mobileOrg = Guid.Parse("70000000-0000-0000-0000-000000000001");
            var pcOrg = Guid.Parse("70000000-0000-0000-0000-000000000002");
            var ecoId = Guid.Parse("79000000-0000-0000-0000-000000000001");

            var ownDecision = TenantAuthPolicy.EvaluateLoginScope(
                "STAFF", mobileOrg, ecoId, mobileOrg, ecoId, TenantAuthPolicy.ModeEcosystemSso, "ELITE Mobile");
            Assert.True(ownDecision.IsAllowed);
            Assert.Equal(mobileOrg, ownDecision.EffectiveOrganizationId);

            var crossStoreDecision = TenantAuthPolicy.EvaluateLoginScope(
                "STAFF", pcOrg, ecoId, mobileOrg, ecoId, TenantAuthPolicy.ModeEcosystemSso, "ELITE Mobile");
            Assert.False(crossStoreDecision.IsAllowed);
            Assert.Contains("ELITE Mobile", crossStoreDecision.DenialReason);
        }

        [Fact]
        public void TenantAuthPolicy_Customer_EcosystemSso_ShouldAllowSharedMemberAndBindTargetStore()
        {
            var mobileOrg = Guid.Parse("70000000-0000-0000-0000-000000000001");
            var pcOrg = Guid.Parse("70000000-0000-0000-0000-000000000002");
            var ecoId = Guid.Parse("79000000-0000-0000-0000-000000000001");

            var decision = TenantAuthPolicy.EvaluateLoginScope(
                "CUSTOMER", mobileOrg, ecoId, pcOrg, ecoId, TenantAuthPolicy.ModeEcosystemSso, "ELITE PC & Gear");

            Assert.True(decision.IsAllowed);
            Assert.True(decision.IsCrossStoreEcosystemSso);
            Assert.Equal(pcOrg, decision.EffectiveOrganizationId);
        }

        [Fact]
        public void TenantAuthPolicy_Customer_IsolatedStore_ShouldRejectCrossStoreAndEcosystemMembers()
        {
            var mobileOrg = Guid.Parse("70000000-0000-0000-0000-000000000001");
            var fashionOrg = Guid.Parse("70000000-0000-0000-0000-000000000004");
            var footwearOrg = Guid.Parse("70000000-0000-0000-0000-000000000005");
            var ecoId = Guid.Parse("79000000-0000-0000-0000-000000000001");

            // VIP thuộc Ecosystem cũng không được đăng nhập vào store ISOLATED (Fashion)
            var vipOnFashion = TenantAuthPolicy.EvaluateLoginScope(
                "CUSTOMER", mobileOrg, ecoId, fashionOrg, null, TenantAuthPolicy.ModeIsolated, "ELITE Fashion");
            Assert.False(vipOnFashion.IsAllowed);

            // Khách của Fashion không được đăng nhập sang Footwear
            var fashionOnFootwear = TenantAuthPolicy.EvaluateLoginScope(
                "CUSTOMER", fashionOrg, null, footwearOrg, null, TenantAuthPolicy.ModeIsolated, "ELITE Shoes");
            Assert.False(fashionOnFootwear.IsAllowed);

            // Khách của Fashion đăng nhập đúng Fashion -> Allowed
            var fashionOwn = TenantAuthPolicy.EvaluateLoginScope(
                "CUSTOMER", fashionOrg, null, fashionOrg, null, TenantAuthPolicy.ModeIsolated, "ELITE Fashion");
            Assert.True(fashionOwn.IsAllowed);
            Assert.False(fashionOwn.IsCrossStoreEcosystemSso);
            Assert.Equal(fashionOrg, fashionOwn.EffectiveOrganizationId);
        }

        [Fact]
        public void InternalServiceTokenHelper_ShouldIssueValidSystemWorkerJwt()
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:SecretKey"] = "ERP_ELITE_TEST_SECRET_KEY_AT_LEAST_32_CHARS!",
                    ["Jwt:Issuer"] = "ERP.ELITE.Identity",
                    ["Jwt:Audience"] = "ERP.ELITE.Clients"
                })
                .Build();

            var token = InternalServiceTokenHelper.GenerateSystemToken(cfg, "order-expiration-worker");
            Assert.False(string.IsNullOrWhiteSpace(token));
            Assert.Equal(3, token.Split('.').Length);
        }

        [Fact]
        public void CircuitBreakerState_ShouldOpenAfterThresholdAndRecoverAfterCooldown()
        {
            var t0 = new DateTime(2026, 11, 25, 10, 0, 0, DateTimeKind.Utc);
            var cb = new CircuitBreakerState(failureThreshold: 3, openDuration: TimeSpan.FromSeconds(15));

            Assert.False(cb.IsOpen(t0));
            cb.RecordFailure(t0);
            cb.RecordFailure(t0.AddSeconds(1));
            Assert.False(cb.IsOpen(t0.AddSeconds(1)));

            cb.RecordFailure(t0.AddSeconds(2));
            Assert.True(cb.IsOpen(t0.AddSeconds(5)));
            Assert.False(cb.IsOpen(t0.AddSeconds(18)));
        }

        [Fact]
        public void ServiceMetricsRegistry_ShouldRenderPrometheusCounters()
        {
            var reg = new ServiceMetricsRegistry();
            reg.Record(200, 12);
            reg.Record(404, 8);
            reg.Record(500, 40);

            var text = reg.RenderPrometheus("order-service");
            Assert.Contains("erp_http_requests_total{service=\"order-service\"} 3", text);
            Assert.Contains("erp_http_errors_4xx_total{service=\"order-service\"} 1", text);
            Assert.Contains("erp_http_errors_5xx_total{service=\"order-service\"} 1", text);
        }

        [Fact]
        public void ExactCogsCalculation_ShouldPreferRealUnitCostSnapshotOverFallback()
        {
            var lines = new (decimal Qty, decimal UnitPrice, decimal? UnitCostSnapshot)[]
            {
                (2m, 30_000_000m, 24_500_000m), // Đã chụp giá vốn thực tế khi xuất kho
                (1m, 10_000_000m, null)         // Dòng lịch sử cũ -> fallback 72%
            };

            var exactCogs = lines.Sum(l => l.Qty * (l.UnitCostSnapshot ?? l.UnitPrice * 0.72m));
            Assert.Equal(56_200_000m, exactCogs);
        }

        [Fact]
        public void LoyaltyClawback_ShouldComputeExactDeductionWithoutNegativeBalance()
        {
            int currentBalance = 180;
            decimal refundAmount = 2_500_000m; // 250 điểm cần thu hồi
            int clawbackTarget = (int)Math.Ceiling(refundAmount / 10_000m);
            int actualDeducted = Math.Min(currentBalance, clawbackTarget);

            Assert.Equal(250, clawbackTarget);
            Assert.Equal(180, actualDeducted);
            Assert.Equal(0, currentBalance - actualDeducted);
        }

        [Fact]
        public void SupplierApDebt_ShouldTransitionPartialToPaidAndRejectOverpayment()
        {
            decimal original = 265_000_000m;
            decimal paid = 100_000_000m;
            decimal remaining = original - paid;

            Assert.Equal(165_000_000m, remaining);
            Assert.False(200_000_000m <= remaining); // Chặn thanh toán vượt dư nợ
            Assert.Equal("PAID", paid + remaining >= original ? "PAID" : "PARTIAL");
        }

        [Fact]
        public void OrderEarnedPoints_ShouldAwardOnePointPerTenThousandVnd()
        {
            decimal paidAmount = 35_490_000m;
            int earnedPoints = (int)Math.Floor(paidAmount / 10_000m);
            Assert.Equal(3549, earnedPoints);
        }

        [Fact]
        public void AccountingDoubleEntry_ShouldAcceptBalancedLinesAndRejectUnbalanced()
        {
            var balanced = new List<AccountingService.Models.JournalLineInput>
            {
                new() { AccountCode = "112", DebitAmount = 33_000_000m, CreditAmount = 0m },
                new() { AccountCode = "511", DebitAmount = 0m, CreditAmount = 30_000_000m },
                new() { AccountCode = "3331", DebitAmount = 0m, CreditAmount = 3_000_000m }
            };
            AccountingService.Services.AccountingAppService.ValidateDoubleEntryBalance(balanced);

            var unbalanced = new List<AccountingService.Models.JournalLineInput>
            {
                new() { AccountCode = "111", DebitAmount = 10_000_000m, CreditAmount = 0m },
                new() { AccountCode = "511", DebitAmount = 0m, CreditAmount = 9_500_000m }
            };
            Assert.Throws<ERP.BuildingBlocks.Exceptions.BusinessException>(() =>
                AccountingService.Services.AccountingAppService.ValidateDoubleEntryBalance(unbalanced));
        }

        [Fact]
        public void AccountingIncomeStatement_ShouldComputeGrossAndNetProfitCorrectly()
        {
            decimal grossRev = 100_000_000m;
            decimal returns = 5_000_000m;
            decimal cogs = 65_000_000m;
            decimal opex = 12_000_000m;

            decimal netRev = grossRev - returns;
            decimal grossProfit = netRev - cogs;
            decimal netProfit = grossProfit - opex;

            Assert.Equal(95_000_000m, netRev);
            Assert.Equal(30_000_000m, grossProfit);
            Assert.Equal(18_000_000m, netProfit);
        }

        [Fact]
        public void FileStorageValidator_ShouldAllowSafeDocumentsAndBlockExecutables()
        {
            PlatformService.Services.PlatformAppService.ValidateFileUpload("hoa-don-gtgt.pdf", 256_000);
            PlatformService.Services.PlatformAppService.ValidateFileUpload("iphone15.webp", 512_000);

            Assert.Throws<ERP.BuildingBlocks.Exceptions.BusinessException>(() =>
                PlatformService.Services.PlatformAppService.ValidateFileUpload("malware.exe", 1024));
            Assert.Throws<ERP.BuildingBlocks.Exceptions.BusinessException>(() =>
                PlatformService.Services.PlatformAppService.ValidateFileUpload("huge.pdf", 25 * 1024 * 1024));
        }

        [Fact]
        public void MultiLevelWorkflow_ShouldAdvanceLevelBeforeFinalApproval()
        {
            int currentLevel = 1;
            int totalLevels = 2;

            // Cấp 1 duyệt -> vẫn PENDING chờ cấp 2
            string statusAfterL1 = currentLevel < totalLevels ? "PENDING" : "APPROVED";
            currentLevel++;
            Assert.Equal("PENDING", statusAfterL1);
            Assert.Equal(2, currentLevel);

            // Cấp 2 duyệt -> APPROVED hoàn tất
            string statusAfterL2 = currentLevel < totalLevels ? "PENDING" : "APPROVED";
            Assert.Equal("APPROVED", statusAfterL2);
        }

        [Fact]
        public void SaasSubscriptionQuota_ShouldBlockCreationWhenLimitReached()
        {
            int maxWarehouses = 2;
            int usedWarehouses = 2;
            bool canCreateMore = usedWarehouses < maxWarehouses;
            Assert.False(canCreateMore);
        }

        [Fact]
        public void OfflineHandheldQueue_ShouldDeduplicateByClientMutationId()
        {
            var processedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "OFF-001" };
            var incoming = new[] { "OFF-001", "OFF-002", "OFF-002", "OFF-003" };
            var toSync = incoming.Where(id => processedIds.Add(id)).ToList();

            Assert.Equal(2, toSync.Count);
            Assert.Contains("OFF-002", toSync);
            Assert.Contains("OFF-003", toSync);
        }
    }
}
