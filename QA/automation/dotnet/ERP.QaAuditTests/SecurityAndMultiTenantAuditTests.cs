using System.Reflection;
using System.Security.Claims;
using CrmService.Controllers;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Controllers;
using IdentityService.Infrastructure.Security;
using InventoryService.Controllers;
using InventoryService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using OrderService.Controllers;
using OrderService.Services;
using PlatformService.Controllers;
using PlatformService.Services;
using ProductService.Controllers;
using PurchaseService.Controllers;
using Xunit;

namespace ERP.QaAuditTests
{
    /// <summary>
    /// Real Security, Authorization & Multi-Tenant Audit Suite (Phase 8 — Security & Multi-Tenant).
    /// Directly invokes REAL production classes, middleware, authorization handlers, and controller metadata
    /// — ZERO mirror/copied helper functions.
    /// </summary>
    public class SecurityAndMultiTenantAuditTests
    {
        [Fact]
        public async Task SEC01_BugRepro_BUG_SEC_01_IsolatedCustomerCanSpoofAnotherStoreViaXOrganizationIdHeader()
        {
            // An ISOLATED customer of STORE-FASHION sends X-Organization-Id of STORE-JEWELRY.
            // Real TenantContextMiddleware allows header to override JWT org_id for ALL CUSTOMER tokens,
            // without checking whether auth_mode == ECOSYSTEM_SSO or matching eco_id!
            var fashionOrg = Guid.Parse("70000000-0000-0000-0000-000000000004");
            var jewelryOrg = Guid.Parse("70000000-0000-0000-0000-000000000006");

            var httpContext = new DefaultHttpContext();
            httpContext.Request.Headers[TenantContext.HeaderName] = jewelryOrg.ToString();
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim("org_id", fashionOrg.ToString()),
                new Claim("account_type", "CUSTOMER"),
                new Claim("auth_mode", "ISOLATED")
            }, "Bearer"));

            var tenant = new TenantContext();
            var middleware = new TenantContextMiddleware(_ => Task.CompletedTask);
            await middleware.InvokeAsync(httpContext, tenant);

            // Reproduces BUG-SEC-01: TenantContext is hijacked to Jewelry org for an ISOLATED Fashion customer!
            Assert.Equal(jewelryOrg, tenant.OrganizationId);
        }

        [Fact]
        public async Task SEC02_BugRepro_BUG_SEC_02_CacheInvalidationInversionAllowsRevokedPermissionOnStaleJwt()
        {
            // IamAdminService.InvalidateUserPermissionCacheAsync calls _cache.RemoveAsync($"iam:perm:{userId:N}").
            // When cache key is removed, real PermissionAuthorizationHandler sees snapshot == null and falls back
            // to trusting the STALE JWT 'perm' claims — granting revoked permissions until JWT expires!
            using var mem = new MemoryCache(new MemoryCacheOptions());
            var cache = new HybridCacheService(mem);
            var userId = Guid.NewGuid();
            var cacheKey = $"iam:perm:{userId:N}";

            // Step 1: Cache initially holds updated snapshot with permission revoked
            await cache.SetAsync(cacheKey, new EffectivePermissionSnapshot
            {
                UserId = userId,
                PermissionVersion = 2,
                AllowedPermissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "order.orders.view" }
            }, TimeSpan.FromMinutes(10));

            // Step 2: Admin removes key (exact behavior of IamAdminService.InvalidateUserPermissionCacheAsync)
            await cache.RemoveAsync(cacheKey);

            // Step 3: User sends stale JWT (perm_ver=1) that still contains revoked permission "order.orders.cancel"
            var handler = new PermissionAuthorizationHandler(cache);
            var staleUser = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("sub", userId.ToString()),
                new Claim("perm_ver", "1"),
                new Claim("account_type", "STAFF"),
                new Claim("perm", "order.orders.cancel")
            }, "Bearer"));

            var ctx = new AuthorizationHandlerContext(new[] { new PermissionRequirement("order.orders.cancel") }, staleUser, null);
            await handler.HandleAsync(ctx);

            // Reproduces BUG-SEC-02: Revoked permission SUCCEEDS after cache removal!
            Assert.True(ctx.HasSucceeded);
        }

        [Fact]
        public async Task SEC03_BugRepro_BUG_SEC_03_PlainAuthorizeEndpointsDoNotInvokeRevokedSidPolicy()
        {
            // DynamicPermissionPolicyProvider ONLY adds PermissionRequirement (which checks iam:revoked_sid:{sid})
            // when policyName contains a dot ('.'). Plain [Authorize] uses DefaultPolicy -> ZERO revoked_sid check!
            var provider = new DynamicPermissionPolicyProvider(
                Microsoft.Extensions.Options.Options.Create(new AuthorizationOptions()));

            var defaultPolicy = await provider.GetDefaultPolicyAsync();
            var permPolicy = await provider.GetPolicyAsync("order.orders.view");

            Assert.DoesNotContain(defaultPolicy.Requirements, r => r is PermissionRequirement);
            Assert.Contains(permPolicy!.Requirements, r => r is PermissionRequirement);
        }

        [Fact]
        public void SEC04_BugRepro_BUG_SEC_04_WebhookReplayProtectionBypassedWhenTimestampHeaderOmitted()
        {
            // Real PaymentAppService.IsWebhookTimestampWithinWindow returns TRUE when X-Webhook-Timestamp is null/empty!
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow(null));
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow(""));
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow("   "));
        }

        [Fact]
        public void SEC05_BugRepro_BUG_SEC_05_WebhookTimestampIsNotBoundToHmacSignature()
        {
            // PaymentAppService line 184 verifies HMAC over "{ProviderName}|{ProviderEventId}|{OrderNo}|{Amount}"
            // WITHOUT including headerTimestamp. Thus a captured signature remains valid with any forged fresh timestamp!
            const string secret = "ERP_ELITE_WEBHOOK_HMAC_SECRET_DEV";
            const string payload = "VNPAY|EVT-100|SO-2026-001|5000000";
            var capturedSignature = HmacSignatureHelper.ComputeHmacSha256Hex(payload, secret);

            var oldTs = DateTimeOffset.UtcNow.AddHours(-24).ToUnixTimeSeconds().ToString();
            var forgedFreshTs = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();

            Assert.False(PaymentAppService.IsWebhookTimestampWithinWindow(oldTs));
            Assert.True(PaymentAppService.IsWebhookTimestampWithinWindow(forgedFreshTs));
            Assert.True(HmacSignatureHelper.VerifyHmacSha256(payload, capturedSignature, secret));
        }

        [Fact]
        public void SEC06_BugRepro_BUG_SEC_06_InventoryReserveAndReleaseLackPolicyAndAnonymousStockEndpointExposesAvgCost()
        {
            // 1. Verify Reserve & Release on real InventoryBalanceController only have bare [Authorize] (no Policy)
            var reserveMethod = typeof(InventoryBalanceController).GetMethod(nameof(InventoryBalanceController.Reserve))!;
            var releaseMethod = typeof(InventoryBalanceController).GetMethod(nameof(InventoryBalanceController.Release))!;

            var reserveAuth = reserveMethod.GetCustomAttribute<AuthorizeAttribute>();
            var releaseAuth = releaseMethod.GetCustomAttribute<AuthorizeAttribute>();

            Assert.NotNull(reserveAuth);
            Assert.Null(reserveAuth!.Policy); // Any CUSTOMER can invoke directly!
            Assert.NotNull(releaseAuth);
            Assert.Null(releaseAuth!.Policy); // Any CUSTOMER can release others' reservations!

            // 2. Verify GetByWarehouseAndVariant is [AllowAnonymous] AND InventoryBalance DTO exposes public AvgCost!
            var anonStockMethod = typeof(InventoryBalanceController).GetMethod(nameof(InventoryBalanceController.GetByWarehouseAndVariant))!;
            Assert.NotNull(anonStockMethod.GetCustomAttribute<AllowAnonymousAttribute>());
            Assert.NotNull(typeof(InventoryBalance).GetProperty(nameof(InventoryBalance.AvgCost)));
        }

        [Fact]
        public void SEC07_BugRepro_BUG_SEC_07_PaymentsControllerLacksTenantContextAndViewPoliciesProtectFinancialWrites()
        {
            // 1. PaymentsController does NOT inject TenantContext -> Zero tenant ownership check on RecordPayment & CreateRefund!
            var payCtors = typeof(PaymentsController).GetConstructors();
            Assert.All(payCtors, ctor =>
                Assert.DoesNotContain(ctor.GetParameters(), p => p.ParameterType == typeof(TenantContext)));

            // 2. CustomersController.AdjustLoyalty & PayDebt use VIEW policies for financial WRITE actions!
            var adjustAuth = typeof(CustomersController).GetMethod(nameof(CustomersController.AdjustLoyalty))!.GetCustomAttribute<AuthorizeAttribute>();
            var payDebtAuth = typeof(CustomersController).GetMethod(nameof(CustomersController.PayDebt))!.GetCustomAttribute<AuthorizeAttribute>();
            Assert.Equal("crm.loyalty.view", adjustAuth?.Policy);
            Assert.Equal("crm.debt.view", payDebtAuth?.Policy);

            // 3. WorkflowsController.Submit uses VIEW policy for creating approval requests!
            var submitAuth = typeof(WorkflowsController).GetMethod(nameof(WorkflowsController.Submit))!.GetCustomAttribute<AuthorizeAttribute>();
            Assert.Equal("platform.workflows.view", submitAuth?.Policy);

            // 4. AuthController.DisableMfa requires NO password or TOTP parameter!
            var disableMfaParams = typeof(AuthController).GetMethod(nameof(AuthController.DisableMfa))!.GetParameters();
            Assert.Empty(disableMfaParams);
        }

        [Fact]
        public void SEC08_BugRepro_BUG_SEC_08_PrivilegeCeilingBypassOnRoleAssignmentWhenPassingEmptyPermissions()
        {
            // IamAdminService.UpdateUserRolesAsync calls EvaluatePrivilegeCeiling(..., Array.Empty<string>()).
            // Thus a non-SYS_ADMIN manager can assign ANY role (including SYS_ADMIN) to another user!
            var actorId = Guid.NewGuid();
            var accompliceId = Guid.NewGuid();
            var (allowed, _) = PermissionEvaluator.EvaluatePrivilegeCeiling(
                actorId,
                accompliceId,
                actorRoles: new[] { "STORE_MANAGER" },
                actorPermissions: new[] { "identity.users.manage" },
                requestedPermissions: Array.Empty<string>());

            Assert.True(allowed);
        }

        [Fact]
        public void SEC09_BugRepro_BUG_SEC_09_FileUploadValidatorChecksExtensionOnlyAndAllowsSpoofedPayloads()
        {
            // PlatformAppService.ValidateFileUpload only inspects filename extension, never magic bytes or MIME type.
            var ex = Record.Exception(() => PlatformAppService.ValidateFileUpload("xss_payload_with_html_content.txt", 1024));
            Assert.Null(ex);

            // Executable extension IS properly blocked
            Assert.Throws<ERP.BuildingBlocks.Exceptions.BusinessException>(() =>
                PlatformAppService.ValidateFileUpload("shell.exe", 1024));
            Assert.Throws<ERP.BuildingBlocks.Exceptions.BusinessException>(() =>
                PlatformAppService.ValidateFileUpload("script.html", 1024));
        }

        [Fact]
        public void SEC10_PasswordVerifier_Pbkdf2AndLegacySha256BehaviorAudit()
        {
            var pbkdf2 = JwtTokenService.HashPassword("StrongPass@2026!");
            Assert.True(JwtTokenService.VerifyPassword("StrongPass@2026!", pbkdf2, allowDevLegacyFallback: false));
            Assert.False(JwtTokenService.VerifyPassword("WrongPass@2026!", pbkdf2, allowDevLegacyFallback: false));

            // Plaintext is rejected even with allowDevLegacyFallback=true
            Assert.False(JwtTokenService.VerifyPassword("Admin@123", "Admin@123", allowDevLegacyFallback: true));

            // Legacy unsalted SHA256 IS still accepted when allowDevLegacyFallback=true (Development env)
            var legacySha256 = JwtTokenService.HashSha256("Admin@123");
            Assert.True(JwtTokenService.VerifyPassword("Admin@123", legacySha256, allowDevLegacyFallback: true));
            Assert.False(JwtTokenService.VerifyPassword("Admin@123", legacySha256, allowDevLegacyFallback: false));
        }
    }
}
