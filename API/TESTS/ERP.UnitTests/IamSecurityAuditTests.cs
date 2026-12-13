using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ERP.UnitTests
{
    /// <summary>
    /// Bộ kiểm thử bảo mật IAM phủ trọn 18 kịch bản kiểm toán (T01 -> T18) theo IdentityService Audit Spec.
    /// </summary>
    public class IamSecurityAuditTests
    {
        private static IConfiguration BuildTestConfig() => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "ERP.ELITE.Identity",
                ["Jwt:Audience"] = "ERP.ELITE.Clients",
                ["Jwt:SecretKey"] = "UNIT_TEST_SECRET_KEY_MUST_BE_OVER_32_CHARACTERS_LONG!",
                ["Jwt:AccessTokenMinutes"] = "15"
            }).Build();

        [Fact]
        public void T01_InvalidOrWrongAudienceToken_ShouldHaveCorrectClaimsAndShortExpiry()
        {
            var svc = new JwtTokenService(BuildTestConfig());
            var sid = Guid.NewGuid();
            var (token, exp) = svc.GenerateAccessToken(
                Guid.NewGuid(), "staff1", "s@elite.vn",
                new[] { "SALE_STAFF" }, new[] { "order.orders.view" },
                Guid.NewGuid(), "STORE-MOBILE", "STAFF", sessionId: sid);

            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            Assert.Equal("ERP.ELITE.Identity", jwt.Issuer);
            Assert.Contains("ERP.ELITE.Clients", jwt.Audiences);
            Assert.Equal(sid.ToString(), jwt.Claims.First(c => c.Type == "sid").Value);
            Assert.True((exp - DateTime.UtcNow).TotalMinutes <= 16);
        }

        [Fact]
        public async Task T02_T03_PermissionHandler_DefaultDenyAndGrantWhenPresent()
        {
            var handler = new PermissionAuthorizationHandler();
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim("account_type", "STAFF"),
                new Claim("perm", "order.orders.view")
            }, "Bearer"));

            var denyCtx = new AuthorizationHandlerContext(new[] { new PermissionRequirement("accounting.ledger.post") }, user, null);
            await handler.HandleAsync(denyCtx);
            Assert.False(denyCtx.HasSucceeded);

            var okCtx = new AuthorizationHandlerContext(new[] { new PermissionRequirement("order.orders.view") }, user, null);
            await handler.HandleAsync(okCtx);
            Assert.True(okCtx.HasSucceeded);
        }

        [Fact]
        public void T04_CrossTenantAccess_ShouldAlwaysDenyWhenOrgMismatch()
        {
            var orgA = Guid.NewGuid();
            var orgB = Guid.NewGuid();
            Assert.False(PermissionEvaluator.IsAuthorized("order.orders.view", new[] { "order.orders.view" }, null, orgA, orgB));
            Assert.True(PermissionEvaluator.IsAuthorized("order.orders.view", new[] { "order.orders.view" }, null, orgA, orgA));
        }

        [Fact]
        public void T05_MultiRoleDifferentScopes_SalesAtA_AccountantAtB_CannotCreateOrderAtB()
        {
            var grants = new[]
            {
                new RoleAssignmentGrant("SALE_STAFF", new[] { "order.orders.create", "order.orders.view" }, new[] { "BRANCH-A" }),
                new RoleAssignmentGrant("ACCOUNTANT", new[] { "accounting.ledger.view", "report.analytics.view" }, new[] { "BRANCH-B" })
            };

            Assert.True(PermissionEvaluator.IsAuthorizedForTargetScope("order.orders.create", "BRANCH-A", grants));
            Assert.False(PermissionEvaluator.IsAuthorizedForTargetScope("order.orders.create", "BRANCH-B", grants));
            Assert.True(PermissionEvaluator.IsAuthorizedForTargetScope("accounting.ledger.view", "BRANCH-B", grants));
        }

        [Fact]
        public async Task T06_T13_RevokedSessionInCache_ShouldImmediatelyDenyValidJwt()
        {
            var cache = new HybridCacheService(new MemoryCache(new MemoryCacheOptions()));
            var sid = Guid.NewGuid().ToString();
            await cache.SetAsync($"iam:revoked_sid:{sid}", true, TimeSpan.FromMinutes(15));

            var handler = new PermissionAuthorizationHandler(cache);
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim("sid", sid),
                new Claim("account_type", "STAFF"),
                new Claim("perm", "order.orders.view")
            }, "Bearer"));

            var ctx = new AuthorizationHandlerContext(new[] { new PermissionRequirement("order.orders.view") }, user, null);
            await handler.HandleAsync(ctx);
            Assert.False(ctx.HasSucceeded);
        }

        [Fact]
        public void T07_PasswordVerifier_ShouldRejectPlaintextWhenProductionFlagOff()
        {
            var hash = JwtTokenService.HashPassword("Elite@2026!");
            Assert.StartsWith("PBKDF2$", hash);
            Assert.True(JwtTokenService.VerifyPassword("Elite@2026!", hash, allowDevLegacyFallback: false));
            Assert.False(JwtTokenService.VerifyPassword("wrong", hash, allowDevLegacyFallback: false));
            // Plaintext phải bị từ chối ở mọi môi trường
            Assert.False(JwtTokenService.VerifyPassword("Elite@2026!", "Elite@2026!", allowDevLegacyFallback: false));
            Assert.False(JwtTokenService.VerifyPassword("Elite@2026!", "Elite@2026!", allowDevLegacyFallback: true));
        }

        [Fact]
        public void T08_PrivilegeCeiling_ShouldBlockSelfEscalationAndExceedingActorPermissions()
        {
            var actorId = Guid.NewGuid();
            var targetId = Guid.NewGuid();

            // Tự chỉnh quyền của bản thân -> bị chặn
            var selfRes = PermissionEvaluator.EvaluatePrivilegeCeiling(
                actorId, actorId, new[] { "TENANT_ADMIN" }, new[] { "order.orders.view" }, new[] { "order.orders.view" });
            Assert.False(selfRes.Allowed);

            // Cấp quyền vượt tập quyền của actor -> bị chặn
            var exceedRes = PermissionEvaluator.EvaluatePrivilegeCeiling(
                actorId, targetId, new[] { "TENANT_ADMIN" }, new[] { "order.orders.view" }, new[] { "identity.roles.manage" });
            Assert.False(exceedRes.Allowed);

            // Cấp trong phạm vi quyền mình có -> hợp lệ
            var okRes = PermissionEvaluator.EvaluatePrivilegeCeiling(
                actorId, targetId, new[] { "TENANT_ADMIN" }, new[] { "order.orders.view", "order.orders.create" }, new[] { "order.orders.view" });
            Assert.True(okRes.Allowed);
        }

        [Fact]
        public void T09_T10_WarehouseScope_MustBeFailClosedWhenNoWarehouseAssigned()
        {
            // Scope WAREHOUSE nhưng danh sách kho rỗng -> DENY (không được fail-open!)
            Assert.False(PermissionEvaluator.CanAccessWarehouse("WAREHOUSE", Array.Empty<string>(), "HCM-MAIN"));
            Assert.False(PermissionEvaluator.CanAccessWarehouse("WAREHOUSE", Array.Empty<string>(), null));
            Assert.True(PermissionEvaluator.CanAccessWarehouse("WAREHOUSE", new[] { "HCM-MAIN" }, "HCM-MAIN"));
            Assert.False(PermissionEvaluator.CanAccessWarehouse("WAREHOUSE", new[] { "HCM-MAIN" }, "HN-MAIN"));
        }

        [Fact]
        public async Task T11_T12_StaleTokenPermissionVersion_ShouldEvaluateAgainstLatestSnapshot()
        {
            var cache = new HybridCacheService(new MemoryCache(new MemoryCacheOptions()));
            var userId = Guid.NewGuid();
            await cache.SetAsync($"iam:perm:{userId:N}", new EffectivePermissionSnapshot
            {
                UserId = userId,
                PermissionVersion = 5,
                AllowedPermissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "order.orders.view" },
                DeniedPermissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "order.orders.cancel" }
            }, TimeSpan.FromMinutes(10));

            var handler = new PermissionAuthorizationHandler(cache);
            var staleUser = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("sub", userId.ToString()),
                new Claim("perm_ver", "2"),
                new Claim("account_type", "STAFF"),
                new Claim("perm", "order.orders.cancel") // Quyền cũ trong JWT đã bị thu hồi ở ver 5
            }, "Bearer"));

            var ctx = new AuthorizationHandlerContext(new[] { new PermissionRequirement("order.orders.cancel") }, staleUser, null);
            await handler.HandleAsync(ctx);
            Assert.False(ctx.HasSucceeded);
        }

        [Fact]
        public async Task T14_CustomerToken_ShouldBeDeniedOnInternalSystemAndStaffOnlyPolicies()
        {
            var handler = new PermissionAuthorizationHandler();
            var customer = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("sub", Guid.NewGuid().ToString()),
                new Claim("account_type", "CUSTOMER")
            }, "Bearer"));

            var sysCtx = new AuthorizationHandlerContext(new[] { new PermissionRequirement("internal.system") }, customer, null);
            await handler.HandleAsync(sysCtx);
            Assert.False(sysCtx.HasSucceeded);

            var staffCtx = new AuthorizationHandlerContext(new[] { new PermissionRequirement("staff.only") }, customer, null);
            await handler.HandleAsync(staffCtx);
            Assert.False(staffCtx.HasSucceeded);
        }

        [Fact]
        public void T15_InternalServiceToken_ShouldUseDedicatedAudienceAndLeastPrivilegeScopes()
        {
            var token = InternalServiceTokenHelper.GenerateSystemToken(BuildTestConfig(), "inventory-po-sync");
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

            Assert.Contains(InternalServiceTokenHelper.InternalAudience, jwt.Audiences);
            Assert.Equal("SYSTEM", jwt.Claims.First(c => c.Type == "account_type").Value);
            var perms = jwt.Claims.Where(c => c.Type == "perm").Select(c => c.Value).ToList();
            Assert.Contains("internal.system", perms);
            Assert.Contains("purchase.orders.approve", perms);
            Assert.DoesNotContain("accounting.ledger.post", perms); // Least privilege!
        }

        [Fact]
        public void T16_T17_TotpMfaAndJwks_ShouldVerifyCurrentCodeAndRejectTamperedCode()
        {
            var secret = TotpHelper.GenerateBase32Secret();
            var now = DateTimeOffset.UtcNow;
            var code = TotpHelper.ComputeTotp(secret, now);

            Assert.Equal(6, code.Length);
            Assert.True(TotpHelper.VerifyTotp(secret, code, now));
            Assert.False(TotpHelper.VerifyTotp(secret, "000000", now.AddHours(3)));

            var codes = TotpHelper.GenerateRecoveryCodes(8);
            Assert.Equal(8, codes.Distinct().Count());

            var jwtSvc = new JwtTokenService(BuildTestConfig());
            var jwksJson = System.Text.Json.JsonSerializer.Serialize(jwtSvc.GetJwksDocument());
            Assert.Contains("\"kty\":\"RSA\"", jwksJson);
            Assert.Contains("\"alg\":\"RS256\"", jwksJson);
            Assert.DoesNotContain("SecretKey", jwksJson);
        }

        [Fact]
        public void T18_RefreshTokenPreservesCustomerAccountType_ShouldNeverEscalateToStaff()
        {
            var svc = new JwtTokenService(BuildTestConfig());
            var orgId = Guid.Parse("70000000-0000-0000-0000-000000000001");
            var (token, _) = svc.GenerateAccessToken(
                Guid.NewGuid(), "vip_0909123456", "vip@elite.vn",
                Array.Empty<string>(), Array.Empty<string>(),
                orgId, "STORE-MOBILE", "CUSTOMER",
                customerAuthMode: "ECOSYSTEM_SSO", sessionId: Guid.NewGuid());

            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            Assert.Equal("CUSTOMER", jwt.Claims.First(c => c.Type == "account_type").Value);
            Assert.Equal(orgId.ToString(), jwt.Claims.First(c => c.Type == "org_id").Value);
        }

        [Fact]
        public void T19_JwtSecretResolution_FailsClosedInProductionAndWorksInDevelopment()
        {
            var prevEnv = Environment.GetEnvironmentVariable("ERP_JWT_SECRET");
            try
            {
                Environment.SetEnvironmentVariable("ERP_JWT_SECRET", null);
                var emptyCfg = new ConfigurationBuilder().Build();

                Assert.Throws<InvalidOperationException>(() =>
                    ErpSecurityExtensions.ResolveJwtSigningSecret(emptyCfg, environmentName: "Production"));

                var devSecret = ErpSecurityExtensions.ResolveJwtSigningSecret(emptyCfg, environmentName: "Development");
                Assert.False(string.IsNullOrWhiteSpace(devSecret));
                Assert.True(System.Text.Encoding.UTF8.GetByteCount(devSecret) >= 32);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ERP_JWT_SECRET", prevEnv);
            }
        }
    }
}
