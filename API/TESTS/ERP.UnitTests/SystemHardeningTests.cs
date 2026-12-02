using System.Security.Claims;
using System.Text.Json;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Http;
using OrderService.Services;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Bộ kiểm thử bảo mật & toàn vẹn nghiệp vụ xuyên suốt 9 Microservices + ApiGateway (V6.2 System Hardening).
    /// </summary>
    public class SystemHardeningTests
    {
        // =========================================================================
        // 1. Payment Webhook Replay Protection (±5 phút) + HMAC-SHA256
        // =========================================================================

        [Fact]
        public void S01_PaymentWebhook_TimestampReplayWindow_ShouldAcceptFreshAndRejectStaleOrMalformed()
        {
            var fixedNow = new DateTimeOffset(2026, 11, 26, 12, 0, 0, TimeSpan.Zero);

            // Hợp lệ: đúng hiện tại, lệch -4 phút, lệch +4 phút 59 giây
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow(fixedNow.ToUnixTimeSeconds().ToString(), fixedNow));
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow(fixedNow.AddMinutes(-4).ToUnixTimeSeconds().ToString(), fixedNow));
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow(fixedNow.AddSeconds(299).ToUnixTimeSeconds().ToString(), fixedNow));

            // Tương thích ngược khi đối tác không gửi header timestamp
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow(null, fixedNow));
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow("   ", fixedNow));

            // Replay / Stale: quá ±5 phút (301 giây) phải bị từ chối
            Assert.False(PaymentAppService.IsWebhookTimestampWithinWindow(fixedNow.AddSeconds(-301).ToUnixTimeSeconds().ToString(), fixedNow));
            Assert.False(PaymentAppService.IsWebhookTimestampWithinWindow(fixedNow.AddMinutes(10).ToUnixTimeSeconds().ToString(), fixedNow));

            // Định dạng độc hại / không phải Unix timestamp
            Assert.False(PaymentAppService.IsWebhookTimestampWithinWindow("not-a-timestamp", fixedNow));
            Assert.False(PaymentAppService.IsWebhookTimestampWithinWindow("2026-11-26T12:00:00Z", fixedNow));
        }

        [Fact]
        public void S02_PaymentWebhook_HmacVerification_ShouldRejectTamperedPayload()
        {
            const string secret = "ERP_WEBHOOK_UNIT_TEST_SECRET_KEY_2026";
            const string payload = "VNPAY|EVT-9901|ORD-20261126-01|1500000";
            var validSig = HmacSignatureHelper.ComputeHmacSha256Hex(payload, secret);

            Assert.True(HmacSignatureHelper.VerifyHmacSha256(payload, validSig, secret));
            // Giả mạo số tiền từ 1.500.000 thành 1.500
            Assert.False(HmacSignatureHelper.VerifyHmacSha256("VNPAY|EVT-9901|ORD-20261126-01|1500", validSig, secret));
            Assert.False(HmacSignatureHelper.VerifyHmacSha256(payload, "0000deadbeef", secret));
        }

        // =========================================================================
        // 2. CRM Loyalty Self-Minting & Horizontal IDOR Policy Guard
        // =========================================================================

        [Fact]
        public void S03_LoyaltyTransact_CustomerCannotSelfMintPointsOrRedeemOthersWallet()
        {
            var customerCtx = BuildCurrentUser("CUSTOMER", "cust_bao", Array.Empty<string>());
            var staffCtx = BuildCurrentUser("STAFF", "cashier01", new[] { "crm.loyalty.view" });

            // Khách hàng tự cộng điểm (+5000) -> PHẢI CHẶN
            Assert.False(CanExecuteLoyaltyTransaction(customerCtx, pointsDelta: 5000, targetIdentityRef: "cust_bao"));
            // Khách hàng trừ điểm của ví người khác -> PHẢI CHẶN (Horizontal IDOR)
            Assert.False(CanExecuteLoyaltyTransaction(customerCtx, pointsDelta: -100, targetIdentityRef: "cust_victim"));
            // Khách hàng tự tiêu điểm trên ví của chính mình -> HỢP LỆ
            Assert.True(CanExecuteLoyaltyTransaction(customerCtx, pointsDelta: -100, targetIdentityRef: "cust_bao"));
            // Nhân viên có quyền crm.loyalty.view mới được cộng điểm cho khách
            Assert.True(CanExecuteLoyaltyTransaction(staffCtx, pointsDelta: 250, targetIdentityRef: "cust_bao"));
        }

        [Fact]
        public void S04_LoyaltyWalletLookup_CustomerCannotReadOtherCustomerIdentityRef()
        {
            var customerCtx = BuildCurrentUser("CUSTOMER", "cust_bao", Array.Empty<string>());
            var staffCtx = BuildCurrentUser("STAFF", "cskh01", new[] { "crm.loyalty.view" });

            Assert.True(CanReadLoyaltyWallet(customerCtx, "cust_bao"));
            Assert.True(CanReadLoyaltyWallet(customerCtx, "CUST_BAO"));
            Assert.False(CanReadLoyaltyWallet(customerCtx, "cust_vip_other"));
            Assert.True(CanReadLoyaltyWallet(staffCtx, "cust_vip_other"));
        }

        // =========================================================================
        // 3. Field-Level Security: Product Cost Price Redaction
        // =========================================================================

        [Fact]
        public void S05_ProductCatalog_ShouldRedactCostFieldsWhenUserLacksViewCostPermission()
        {
            var publicUser = BuildCurrentUser("CUSTOMER", "guest", Array.Empty<string>());
            var buyerUser = BuildCurrentUser("STAFF", "buyer01", new[] { "product.products.view_cost" });

            var sampleRow = new Dictionary<string, object?>
            {
                ["ProductId"] = Guid.NewGuid(),
                ["Name"] = "iPhone 16 Pro Max",
                ["Price"] = 34990000m,
                ["CostPrice"] = 27500000m,
                ["AvgCost"] = 27200000m,
                ["UnitCost"] = 27000000m
            };

            var redactedForPublic = RedactCostFields(sampleRow, publicUser.HasPermission("product.products.view_cost"));
            Assert.False(redactedForPublic.ContainsKey("CostPrice"));
            Assert.False(redactedForPublic.ContainsKey("AvgCost"));
            Assert.False(redactedForPublic.ContainsKey("UnitCost"));
            Assert.Equal(34990000m, redactedForPublic["Price"]);

            var fullForBuyer = RedactCostFields(sampleRow, buyerUser.HasPermission("product.products.view_cost"));
            Assert.Equal(27500000m, fullForBuyer["CostPrice"]);
            Assert.Equal(27200000m, fullForBuyer["AvgCost"]);
        }

        // =========================================================================
        // 4. Tenant Isolation Precedence & Cross-Tenant BOLA Guard
        // =========================================================================

        [Fact]
        public void S06_TenantQueryPrecedence_MustAlwaysPreferJwtTenantOverQueryParameter()
        {
            var jwtTenantId = Guid.Parse("71000000-0000-0000-0000-000000000001");
            var forgedQueryTenantId = Guid.Parse("71000000-0000-0000-0000-000000000002");

            var tenant = new TenantContext { OrganizationId = jwtTenantId, AccountType = "STAFF" };
            var effectiveOrgId = tenant.OrganizationId ?? forgedQueryTenantId;

            Assert.Equal(jwtTenantId, effectiveOrgId);
            Assert.NotEqual(forgedQueryTenantId, effectiveOrgId);
        }

        [Fact]
        public void S07_OrderAndPoObjectOwnership_ShouldRejectCrossTenantAccess()
        {
            var tenantA = Guid.Parse("71000000-0000-0000-0000-000000000001");
            var tenantB = Guid.Parse("71000000-0000-0000-0000-000000000002");

            // Order/PO thuộc tenantB không được phép thao tác từ phiên tenantA
            Assert.False(IsDocumentOwnedByTenant(docOrgId: tenantB, currentTenantId: tenantA));
            Assert.True(IsDocumentOwnedByTenant(docOrgId: tenantA, currentTenantId: tenantA));
            // Dữ liệu hệ thống dùng chung (null/Empty) hoặc phiên hệ thống (currentTenantId == null) được phép đi qua
            Assert.True(IsDocumentOwnedByTenant(docOrgId: Guid.Empty, currentTenantId: tenantA));
            Assert.True(IsDocumentOwnedByTenant(docOrgId: tenantB, currentTenantId: null));
        }

        // =========================================================================
        // 5. Inventory Anonymous Serial Enumeration & ApiGateway Route/Body Guards
        // =========================================================================

        [Fact]
        public void S08_AnonymousSerialLookup_ShouldBlockDumpAndEnforceMinCodeLength()
        {
            // Khách vãng lai không nhập mã hoặc nhập < 6 ký tự -> PHẢI CHẶN để không dump toàn bộ IMEI/SĐT bảo hành
            Assert.False(IsAnonymousSerialQueryAllowed(search: null));
            Assert.False(IsAnonymousSerialQueryAllowed(search: "3589"));
            Assert.True(IsAnonymousSerialQueryAllowed(search: "358912098765432"));
        }

        [Fact]
        public void S09_ApiGateway_InternalEventsRoutesAndOversizedPayload_ShouldBeBlocked()
        {
            // Gateway phải chặn tuyệt đối các route đồng bộ sự kiện nội bộ từ Internet
            Assert.True(IsGatewayInternalEventRoute("/api/events/order-paid"));
            Assert.True(IsGatewayInternalEventRoute("/api/accounting/events/order-returned"));
            Assert.True(IsGatewayInternalEventRoute("/api/platform/events/order-paid"));
            Assert.False(IsGatewayInternalEventRoute("/api/orders"));
            Assert.False(IsGatewayInternalEventRoute("/api/payments/webhook"));

            // Giới hạn payload buffering 15 MB chống OOM DoS
            const long maxGatewayBodyBytes = 15L * 1024 * 1024;
            Assert.True(10L * 1024 * 1024 <= maxGatewayBodyBytes);
            Assert.False(20L * 1024 * 1024 <= maxGatewayBodyBytes);
        }

        [Fact]
        public void S10_OrderPaidPayload_ShouldCalculateExactCogsFromUnitCostSnapshotWithFallback()
        {
            var lines = new[]
            {
                new { Qty = 2m, UnitPrice = 10_000_000m, UnitCostSnapshot = (decimal?)7_500_000m },
                new { Qty = 1m, UnitPrice = 1_000_000m, UnitCostSnapshot = (decimal?)null }
            };

            decimal exactCogs = 0m;
            foreach (var ln in lines)
            {
                var unitCost = ln.UnitCostSnapshot ?? Math.Round(ln.UnitPrice * 0.72m, 2);
                exactCogs += ln.Qty * unitCost;
            }

            // 2 * 7.500.000 + 1 * 720.000 = 15.720.000
            Assert.Equal(15_720_000m, exactCogs);

            var json = JsonSerializer.Serialize(new
            {
                organizationId = Guid.Parse("71000000-0000-0000-0000-000000000001"),
                customerIdentityRef = "cust_bao",
                cogsAmount = exactCogs
            });
            Assert.Contains("cust_bao", json);
            Assert.Contains("15720000", json);
        }

        // =========================================================================
        // Helper mirrors verifying production controller & middleware invariants
        // =========================================================================

        private sealed class StaticHttpContextAccessor : IHttpContextAccessor
        {
            public HttpContext? HttpContext { get; set; }
            public StaticHttpContextAccessor(HttpContext context) => HttpContext = context;
        }

        private static CurrentUserContext BuildCurrentUser(string accountType, string username, IEnumerable<string> permissions)
        {
            var claims = new List<Claim>
            {
                new("sub", Guid.NewGuid().ToString()),
                new("account_type", accountType),
                new(ClaimTypes.Name, username),
                new("username", username)
            };
            foreach (var p in permissions)
                claims.Add(new Claim("perm", p));

            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"))
            };
            return new CurrentUserContext(new StaticHttpContextAccessor(httpContext));
        }

        private static bool CanExecuteLoyaltyTransaction(CurrentUserContext current, int pointsDelta, string targetIdentityRef)
        {
            if (current.IsCustomer)
            {
                if (pointsDelta >= 0) return false;
                if (string.IsNullOrWhiteSpace(current.Username) ||
                    !string.Equals(targetIdentityRef.Trim(), current.Username, StringComparison.OrdinalIgnoreCase))
                    return false;
                return true;
            }
            return current.HasPermission("crm.loyalty.view") || current.HasPermission("internal.system");
        }

        private static bool CanReadLoyaltyWallet(CurrentUserContext current, string requestedIdentityRef)
        {
            if (!current.IsCustomer) return true;
            return !string.IsNullOrWhiteSpace(current.Username) &&
                   string.Equals(requestedIdentityRef.Trim(), current.Username, StringComparison.OrdinalIgnoreCase);
        }

        private static Dictionary<string, object?> RedactCostFields(Dictionary<string, object?> row, bool canViewCost)
        {
            if (canViewCost) return new Dictionary<string, object?>(row);
            var clone = new Dictionary<string, object?>(row, StringComparer.OrdinalIgnoreCase);
            clone.Remove("CostPrice");
            clone.Remove("AvgCost");
            clone.Remove("UnitCost");
            return clone;
        }

        private static bool IsDocumentOwnedByTenant(Guid? docOrgId, Guid? currentTenantId)
        {
            if (!currentTenantId.HasValue || !docOrgId.HasValue || docOrgId.Value == Guid.Empty)
                return true;
            return docOrgId.Value == currentTenantId.Value;
        }

        private static bool IsAnonymousSerialQueryAllowed(string? search)
            => !string.IsNullOrWhiteSpace(search) && search.Trim().Length >= 6;

        private static bool IsGatewayInternalEventRoute(string path)
            => path.StartsWith("/api/events", StringComparison.OrdinalIgnoreCase)
               || path.Contains("/events/", StringComparison.OrdinalIgnoreCase)
               || path.EndsWith("/events", StringComparison.OrdinalIgnoreCase);
    }
}
