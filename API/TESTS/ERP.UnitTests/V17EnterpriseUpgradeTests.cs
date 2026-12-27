using System.Reflection;
using System.Xml.Linq;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Integrations;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ERP.UnitTests
{
    public class V17EnterpriseUpgradeTests
    {
        private static AntiAbuseGuardEngine CreateEngine()
        {
            var mem = new MemoryCache(new MemoryCacheOptions());
            var cfg = new ConfigurationBuilder().Build();
            var store = new ErpRedisDistributedCache(mem, cfg);
            return new AntiAbuseGuardEngine(store);
        }

        [Fact]
        public async Task V17_01_AntiAbuse_BlocksSybilRegistration_WhenSingleIpRegistersTooManyAccounts()
        {
            var engine = CreateEngine();
            var orgId = Guid.NewGuid();
            const string attackerIp = "203.113.152.99";

            for (int i = 1; i <= 3; i++)
            {
                var ok = await engine.EvaluateRegistrationAsync(orgId, attackerIp, $"090100000{i}");
                Assert.True(ok.Allowed);
            }

            var blocked = await engine.EvaluateRegistrationAsync(orgId, attackerIp, "0901000004");
            Assert.False(blocked.Allowed);
            Assert.Equal("ERR_ABUSE_REGISTRATION_RATE_LIMIT", blocked.ErrorCode);
            Assert.True(blocked.RiskScore >= 90);
        }

        [Fact]
        public async Task V17_02_AntiAbuse_10AccountsSameIpSpammingSameSku_QuarantinesThenHardBlocks()
        {
            var engine = CreateEngine();
            var orgId = Guid.NewGuid();
            var hotSkuVariant = Guid.NewGuid();
            const string sharedIp = "118.70.12.45";

            int blockedCount = 0;
            int quarantinedCount = 0;

            for (int acc = 1; acc <= 10; acc++)
            {
                var decision = await engine.EvaluateOrderAsync(new OrderAbuseContext(
                    OrganizationId: orgId,
                    ClientIp: sharedIp,
                    DeviceFingerprint: "bot-fp-01",
                    CustomerRef: $"spam_user_{acc}",
                    CustomerPhone: $"09120000{acc:00}",
                    ShippingAddress: "123 Nguyen Hue, Q1",
                    Channel: "WEB",
                    PreferredPaymentMethod: "COD",
                    Lines: new[] { (hotSkuVariant, 1m, (decimal?)10m) }));

                if (!decision.Allowed) blockedCount++;
                else if (decision.RequireQuarantine) quarantinedCount++;
            }

            Assert.True(blockedCount >= 5, $"Expected hard block after velocity threshold, got blocked={blockedCount}");
            Assert.True(quarantinedCount >= 1, $"Expected suspect quarantine before hard block, got quarantined={quarantinedCount}");
        }

        [Fact]
        public async Task V17_03_AntiAbuse_LowStockSku_EnforcesPerOrderCapAndPayToLock()
        {
            var engine = CreateEngine();
            var decision = await engine.EvaluateOrderAsync(new OrderAbuseContext(
                OrganizationId: Guid.NewGuid(),
                ClientIp: "14.161.22.10",
                DeviceFingerprint: "fp-clean",
                CustomerRef: "buyer_01",
                CustomerPhone: "0988777666",
                ShippingAddress: "45 Le Loi",
                Channel: "WEB",
                PreferredPaymentMethod: "COD",
                Lines: new[] { (Guid.NewGuid(), 5m, (decimal?)10m) })); // Tồn chỉ còn 10, đòi mua 5 -> vượt ngưỡng 2

            Assert.False(decision.Allowed);
            Assert.True(decision.RequirePayToLock);
            Assert.Equal("ERR_LOW_STOCK_PURCHASE_LIMIT", decision.ErrorCode);
        }

        [Fact]
        public async Task V17_04_AntiAbuse_ReservationSnipingPenalty_TriggersPayToLock()
        {
            var engine = CreateEngine();
            var orgId = Guid.NewGuid();
            const string ip = "171.244.10.8";
            const string user = "sniper_01";

            await engine.RecordAbusePenaltyAsync(orgId, ip, user);
            await engine.RecordAbusePenaltyAsync(orgId, ip, user);

            var decision = await engine.EvaluateOrderAsync(new OrderAbuseContext(
                orgId, ip, "fp-snipe", user, "0909111222", "78 Tran Hung Dao", "WEB", "COD",
                new[] { (Guid.NewGuid(), 1m, (decimal?)100m) }));

            Assert.True(decision.RequirePayToLock);
            Assert.Contains("ABUSE_RESERVATION_SNIPING_COOLDOWN", decision.RiskFlags);
        }

        [Fact]
        public void V17_05_EnvelopeSecretProtector_EncryptsMfaSecretAndSupportsLegacyPlaintext()
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Security:DataEncryptionKey"] = "unit-test-master-key-v17-32bytes-minimum!"
                }).Build();

            const string rawBase32 = "JBSWY3DPEHPK3PXP";
            var encrypted = EnvelopeSecretProtector.Protect(rawBase32, cfg);

            Assert.StartsWith("ENCv2:", encrypted);
            Assert.DoesNotContain(rawBase32, encrypted);
            Assert.Equal(rawBase32, EnvelopeSecretProtector.Unprotect(encrypted, cfg));
            Assert.Equal(rawBase32, EnvelopeSecretProtector.Unprotect(rawBase32, cfg)); // Legacy plaintext compatible
        }

        [Fact]
        public void V17_06_PathTraversalGuard_BlocksEscapeOutsideStorageRoot()
        {
            var root = Path.Combine(Path.GetTempPath(), "erp_v17_storage_test");
            var safePath = EnvelopeSecretProtector.EnsurePathWithinRoot(root, Path.Combine("org1", "invoice.pdf"));
            Assert.StartsWith(Path.GetFullPath(root), safePath);

            Assert.Throws<UnauthorizedAccessException>(() =>
                EnvelopeSecretProtector.EnsurePathWithinRoot(root, "..\\..\\appsettings.json"));
        }

        [Fact]
        public async Task V17_07_ErpRedisDistributedCache_GracefulFallbackAndAtomicCounter()
        {
            var mem = new MemoryCache(new MemoryCacheOptions());
            var cfg = new ConfigurationBuilder().Build(); // Không cấu hình Redis -> fallback bộ nhớ cục bộ an toàn
            var cache = new ErpRedisDistributedCache(mem, cfg);
            var hybrid = new HybridCacheService(mem, cache);

            await hybrid.SetAsync("v17:test:key", "ok-value", TimeSpan.FromMinutes(2));
            var read = await hybrid.GetAsync<string>("v17:test:key");
            Assert.Equal("ok-value", read);

            IAtomicCounterStore counter = cache;
            Assert.Equal(1, await counter.IncrementAsync("v17:cnt", TimeSpan.FromMinutes(1)));
            Assert.Equal(2, await counter.IncrementAsync("v17:cnt", TimeSpan.FromMinutes(1)));
            Assert.Equal(2, await counter.GetAsync("v17:cnt"));
        }

        [Fact]
        public void V17_08_PartnerConnectors_VnPaySignature_ShippingQuote_Nd123Xml()
        {
            var vnpay = new VnPayConnector();
            var res = vnpay.CreatePaymentRequest(
                new PaymentCheckoutInitRequest("VNPAY", "SO-2026-0001", 1500000m, "https://shop.erp-elite.vn/return", "127.0.0.1", "Thanh toan don SO-2026-0001"),
                merchantId: "ELITE01", hashSecret: "sandbox-hmac-secret-test-key", sandbox: true);
            Assert.Contains("sandbox.vnpayment.vn", res.PaymentUrl);
            Assert.False(string.IsNullOrWhiteSpace(res.Signature));

            var quote = VietnamShippingRateCalculator.EstimateRate(
                new ShippingRateRequest("GHN", "TP.HCM", "Hà Nội", 1500, 1000000m, 5000000m));
            Assert.True(quote.TotalFeeVnd > quote.BaseFeeVnd);
            Assert.Equal(72, quote.EstimatedDeliveryHours);

            var xml = VietnamEInvoiceXmlBuilder.BuildNd123Xml(new EInvoiceXmlInput(
                "1C26TAA", "0000123", new DateTime(2026, 12, 15),
                "0312345678", "CONG TY ERP ELITE", "Q1, TP.HCM",
                "0109876543", "KHACH HANG B2B", "Ha Noi", "TM/CK",
                1000000m, 100000m, 1100000m,
                new[] { new EInvoiceXmlLine(1, "SKU-01", "San pham A", "Cai", 1m, 1000000m, 10m, 1000000m) }));
            var parsed = XDocument.Parse(xml);
            Assert.Equal("HDon", parsed.Root?.Name.LocalName);
            Assert.Contains("1C26TAA", xml);
        }

        [Fact]
        public void V17_09_SaasFeatureGating_EnforcedAcrossAccountingWorkflowPrintEcosystemPromotionsLite()
        {
            var accGet = typeof(AccountingService.Controllers.AccountingController).GetMethod("GetAccounts");
            Assert.Contains(accGet!.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_ACCOUNTING");

            var wfClass = typeof(PlatformService.Controllers.WorkflowsController);
            Assert.Contains(wfClass.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_WORKFLOW");

            var printClone = typeof(PrintService.Controllers.PrintManagementController).GetMethod("CloneTemplate");
            Assert.Contains(printClone!.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_PRINT_DESIGNER");

            var periodGet = typeof(AccountingService.Controllers.AccountingV17Controller).GetMethod("GetPeriods");
            Assert.Contains(periodGet!.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_ACCOUNTING");

            var promoUpsert = typeof(OrderService.Controllers.PromotionsController).GetMethod("Upsert");
            Assert.Contains(promoUpsert!.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_PROMOTIONS");

            var quickIn = typeof(InventoryService.Controllers.InventoryV17Controller).GetMethod("QuickStockIn");
            Assert.Contains(quickIn!.GetCustomAttributes<RequireFeatureAttribute>(), a => a.FeatureCode == "MODULE_INBOUND_LITE");
        }
    }
}
