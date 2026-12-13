using System.Security.Claims;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ERP.UnitTests
{
    public class SaaSLicenseAndTenancyTests
    {
        [Theory]
        [InlineData("ACTIVE", false)]
        [InlineData("TRIAL", false)]
        [InlineData("GRACE_PERIOD", false)]
        [InlineData("EXPIRED", true)]
        [InlineData("SUSPENDED", true)]
        [InlineData("REVOKED", true)]
        public void LicenseEntitlementSnapshot_IsBlocked_EnforcesLifecycleFailClosed(string status, bool expectedBlocked)
        {
            var snap = new LicenseEntitlementSnapshot
            {
                OrganizationId = Guid.NewGuid(),
                PlanCode = "GROWTH",
                EffectiveStatus = status
            };

            Assert.Equal(expectedBlocked, snap.IsBlocked);
        }

        [Fact]
        public void LicenseEntitlementSnapshot_IsFeatureEnabled_DeniesMissingOrDisabledFeatures()
        {
            var snap = new LicenseEntitlementSnapshot
            {
                OrganizationId = Guid.NewGuid(),
                PlanCode = "STARTER",
                EffectiveStatus = "ACTIVE",
                Features = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase)
                {
                    ["MODULE_POS_STANDARD"] = true,
                    ["MODULE_FNB_BOM"] = false
                }
            };

            Assert.True(snap.IsFeatureEnabled("module_pos_standard"));
            Assert.False(snap.IsFeatureEnabled("MODULE_FNB_BOM"));
            Assert.False(snap.IsFeatureEnabled("MODULE_STOREFRONT_CUSTOM_DOMAIN"));
        }

        [Fact]
        public async Task TenantContextMiddleware_LocksRegularStaffToJwtOrg_PreventsHeaderSpoofing()
        {
            var jwtOrgId = Guid.NewGuid();
            var spoofedOrgId = Guid.NewGuid();
            var ctx = new DefaultHttpContext();
            ctx.Request.Headers[TenantContext.HeaderName] = spoofedOrgId.ToString();
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("org_id", jwtOrgId.ToString()),
                new Claim("account_type", "STAFF"),
                new Claim(ClaimTypes.Role, "ADMIN")
            }, "Bearer"));

            var tenant = new TenantContext();
            var mw = new TenantContextMiddleware(_ => Task.CompletedTask);
            await mw.InvokeAsync(ctx, tenant);

            Assert.Equal(jwtOrgId, tenant.OrganizationId);
            Assert.False(tenant.IsPlatformAdmin);
            Assert.False(tenant.IsSystemBypass);
        }

        [Fact]
        public async Task TenantContextMiddleware_AllowsPlatformSuperAdminToTargetHeaderOrg()
        {
            var targetOrgId = Guid.NewGuid();
            var ctx = new DefaultHttpContext();
            ctx.Request.Headers[TenantContext.HeaderName] = targetOrgId.ToString();
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("account_type", "STAFF"),
                new Claim("is_platform_admin", "true"),
                new Claim(ClaimTypes.Role, "SYS_ADMIN")
            }, "Bearer"));

            var tenant = new TenantContext();
            var mw = new TenantContextMiddleware(_ => Task.CompletedTask);
            await mw.InvokeAsync(ctx, tenant);

            Assert.True(tenant.IsPlatformAdmin);
            Assert.True(tenant.IsSystemBypass);
            Assert.Equal(targetOrgId, tenant.OrganizationId);
        }

        [Fact]
        public void InternalServiceKeyGuard_HttpRequestOverload_ValidatesHeaderCorrectly()
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["InternalServices:SharedKey"] = "TEST_S2S_KEY_1234567890"
                })
                .Build();

            var okCtx = new DefaultHttpContext();
            okCtx.Request.Headers[InternalServiceKeyGuard.HeaderName] = "TEST_S2S_KEY_1234567890";
            Assert.True(InternalServiceKeyGuard.IsValid(okCtx.Request, cfg));

            var badCtx = new DefaultHttpContext();
            badCtx.Request.Headers[InternalServiceKeyGuard.HeaderName] = "WRONG_KEY";
            Assert.False(InternalServiceKeyGuard.IsValid(badCtx.Request, cfg));

            var missingCtx = new DefaultHttpContext();
            Assert.False(InternalServiceKeyGuard.IsValid(missingCtx.Request, cfg));
        }

        [Fact]
        public void SuperAdminSeedHash_VerifiesWithPbkdf2StrictMode_AndRejectsPlaintext()
        {
            const string seedPbkdf2Hash = "PBKDF2$RVJQRUxJVEVfQURNSU4yNg==$aLkiCEDqqHjZAsWms6ggNEjsaaf8hlvhhAvNEEJPd40=";
            Assert.True(JwtTokenService.VerifyPassword("Admin@123", seedPbkdf2Hash, allowDevLegacyFallback: false));
            Assert.False(JwtTokenService.VerifyPassword("WrongPassword", seedPbkdf2Hash, allowDevLegacyFallback: false));
            Assert.False(JwtTokenService.VerifyPassword("Admin@123", "Admin@123", allowDevLegacyFallback: true));
        }
    }
}
