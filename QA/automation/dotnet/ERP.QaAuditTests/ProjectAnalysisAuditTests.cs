using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using OrderService.Controllers;
using Xunit;

namespace ERP.QaAuditTests
{
    /// <summary>
    /// Point-in-Time Audit Snapshot & Defect-Detector Suite (2026-12-02).
    ///
    /// ROLE & REGRESSION-GATE SEPARATION:
    /// - These tests intentionally PASS while the audited defect signatures remain present and are
    ///   expected to FAIL once the corresponding defects are remediated.
    /// - They are explicitly excluded from the permanent regression gate (<c>ERP_ELITE.sln</c> /
    ///   <c>API/ERP_ELITE.sln</c> -> <c>ERP.UnitTests</c>) and tagged with
    ///   <c>Category=AuditSnapshot</c>, <c>Role=DefectDetector</c>, and <c>RegressionGate=Excluded</c>.
    /// - As each finding is fixed in dedicated engineering tasks, replace the matching defect-detector
    ///   assertion with positive regression assertions verifying the desired post-fix behavior.
    ///
    /// EVIDENCE SCOPE:
    /// - <c>CONTRACT07</c>: JSX source inspection + controller attribute metadata + in-process
    ///   <see cref="PermissionAuthorizationHandler"/> decision (does NOT run a live HTTP stack or
    ///   verify post-request DB order/reservation state).
    /// - <c>CONTRACT08</c>: Static workspace artifact inspection (<c>deploy.manifest.json</c>,
    ///   <c>docker-compose.yml</c>, <c>API/**/*.cs</c>).
    /// - <c>CONTRACT09</c>: Source inspection + in-process <see cref="InternalServiceTokenHelper"/> check.
    /// - <c>CONTRACT10</c>: Deterministic static comparison of <c>README.md</c>, <c>ApiGateway.csproj</c>,
    ///   <c>docs/README.md</c>, and <c>.gitignore</c> (independent of untracked local files in a checkout).
    /// - <c>CONTRACT11</c>: Static source inspection of <c>API/API_GATEWAY/ApiGateway/Program.cs</c>
    ///   (not a live HTTP Gateway probe).
    /// </summary>
    [Trait("Category", "AuditSnapshot")]
    [Trait("Role", "DefectDetector")]
    [Trait("RegressionGate", "Excluded")]
    public class ProjectAnalysisAuditTests
    {
        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
                    return dir.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Could not locate ERP ELITE repo root containing deploy.manifest.json");
        }

        [Fact]
        public async Task CONTRACT07_BugRepro_BUG_O2C_01_StorefrontCustomerNonCodCheckoutBlockedByStaffOnlyPaymentPolicy()
        {
            var root = FindRepoRoot();

            // 1. Verify CheckoutPage.jsx calls orderService.recordPayment() immediately after createOrder() for all non-COD orders
            var checkoutPath = Path.Combine(root, "WEB", "src", "modules", "shop", "pages", "CheckoutPage.jsx");
            var checkoutJsx = File.ReadAllText(checkoutPath);
            Assert.Contains("if (paymentMethod !== 'COD' && created?.orderId)", checkoutJsx);
            Assert.Contains("await orderService.recordPayment(", checkoutJsx);

            // 2. Verify real PaymentsController.RecordPayment requires staff policy "order.orders.update"
            var recordPaymentMethod = typeof(PaymentsController).GetMethod(nameof(PaymentsController.RecordPayment))!;
            var authAttr = recordPaymentMethod.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authAttr);
            Assert.Equal("order.orders.update", authAttr!.Policy);

            // 3. Execute real PermissionAuthorizationHandler with a Storefront CUSTOMER principal
            var customerPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                new Claim("account_type", "CUSTOMER"),
                new Claim("org_id", "70000000-0000-0000-0000-000000000001")
            }, "Bearer"));

            var handler = new PermissionAuthorizationHandler();
            var req = new PermissionRequirement(authAttr.Policy!);
            var ctx = new AuthorizationHandlerContext(new[] { req }, customerPrincipal, null);
            await handler.HandleAsync(ctx);

            // Audit defect-detector evidence (BUG-O2C-01): verifies JSX call site, controller [Authorize] metadata,
            // and in-process PermissionAuthorizationHandler denial for CUSTOMER principal (HasSucceeded == false).
            // Note: Actual HTTP 403 response and post-request order/inventory reservation persistence require live stack E2E verification.
            Assert.False(ctx.HasSucceeded);
        }

        [Fact]
        public void CONTRACT08_BugRepro_BUG_OPS_01_DockerComposeAndManifestOperationalGaps()
        {
            var root = FindRepoRoot();

            // 1. Verify deploy.manifest.json duplicates SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql
            var manifestText = File.ReadAllText(Path.Combine(root, "deploy.manifest.json"));
            using var doc = JsonDocument.Parse(manifestText);
            var sqlScripts = doc.RootElement.GetProperty("sqlScripts")
                .EnumerateArray()
                .Select(e => e.GetString() ?? string.Empty)
                .ToList();
            var duplicates = sqlScripts
                .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();
            Assert.Contains("SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql", duplicates);

            // 2. Verify docker-compose.yml omits critical inter-service URLs & security secrets across containers
            var compose = File.ReadAllText(Path.Combine(root, "docker-compose.yml"));
            Assert.DoesNotContain("ERP_JWT_SECRET", compose);
            Assert.DoesNotContain("ERP_WEBHOOK_HMAC_SECRET", compose);
            Assert.DoesNotContain("Services__CrmBaseUrl", compose);
            Assert.DoesNotContain("Services__AccountingBaseUrl", compose);
            Assert.DoesNotContain("Services__PlatformBaseUrl", compose);
            Assert.DoesNotContain("Services__PurchaseBaseUrl", compose);
            Assert.DoesNotContain("RabbitMq__Enabled", compose);
            Assert.DoesNotContain("Meilisearch__Enabled", compose);

            // 3. Verify Redis distributed cache is never registered across API/ services
            var apiCsFiles = Directory.GetFiles(Path.Combine(root, "API"), "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                         && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
            var redisRegistrations = apiCsFiles
                .Where(f => File.ReadAllText(f).Contains("AddStackExchangeRedisCache", StringComparison.OrdinalIgnoreCase))
                .ToList();
            Assert.Empty(redisRegistrations);
        }

        [Fact]
        public void CONTRACT09_BugRepro_BUG_SEC_15_CorrelationIdHandlerMintsOverPrivilegedWildcardSystemToken()
        {
            var root = FindRepoRoot();

            // 1. Confirm CorrelationIdDelegatingHandler calls GenerateSystemToken(_configuration) without specifying a least-privilege serviceName
            var handlerSource = File.ReadAllText(
                Path.Combine(root, "API", "INFRASTRUCTURE", "ERP.BuildingBlocks", "Middleware", "CorrelationIdMiddleware.cs"));
            Assert.Contains("InternalServiceTokenHelper.GenerateSystemToken(_configuration);", handlerSource);

            // 2. Execute real InternalServiceTokenHelper with default serviceName vs scoped worker
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:SecretKey"] = "TEST_ONLY_NON_PRODUCTION_VERIFICATION_KEY_64_CHARS_MINIMUM_VALUE!"
                })
                .Build();

            var wildcardJwt = new JwtSecurityTokenHandler()
                .ReadJwtToken(InternalServiceTokenHelper.GenerateSystemToken(config));
            var wildcardPerms = wildcardJwt.Claims.Where(c => c.Type == "perm").Select(c => c.Value).ToList();

            var expirationWorkerScopes = InternalServiceTokenHelper.GetLeastPrivilegeScopes("order-expiration-worker");

            // Reproduces BUG-SEC-15: default wildcard token grants all 12 permissions instead of the 3 least-privilege worker permissions
            Assert.Equal(12, wildcardPerms.Count);
            Assert.True(wildcardPerms.Count > expirationWorkerScopes.Count);
            Assert.Contains("accounting.ledger.post", wildcardPerms);
            Assert.Contains("purchase.orders.approve", wildcardPerms);
        }

        [Fact]
        public void CONTRACT10_BugRepro_BUG_DOC_01_ReadmeYarpDriftAndBrokenDocsLinks()
        {
            var root = FindRepoRoot();

            // 1. README.md claims ApiGateway uses YARP, but ApiGateway.csproj has no Yarp.ReverseProxy reference
            var readme = File.ReadAllText(Path.Combine(root, "README.md"));
            var gwCsproj = File.ReadAllText(Path.Combine(root, "API", "API_GATEWAY", "ApiGateway", "ApiGateway.csproj"));
            Assert.Contains("YARP", readme);
            Assert.DoesNotContain("Yarp.ReverseProxy", gwCsproj, StringComparison.OrdinalIgnoreCase);

            // 2. docs/README.md links to root/docs files that are explicitly excluded by .gitignore
            //    (checked deterministically against .gitignore rather than local File.Exists so the audit check
            //     does not depend on whether untracked local files exist in a developer's checkout).
            var docsReadme = File.ReadAllText(Path.Combine(root, "docs", "README.md"));
            var gitignoreLines = File.ReadAllLines(Path.Combine(root, ".gitignore"))
                .Select(l => l.Trim())
                .Where(l => !string.IsNullOrEmpty(l) && !l.StartsWith('#'))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var referencedRootFiles = new[] { "Rules.md", "task_plan.md", "findings.md", "progress.md" };
            foreach (var file in referencedRootFiles)
            {
                Assert.Contains($"(../{file})", docsReadme);
                Assert.Contains(file, gitignoreLines);
            }
        }

        [Fact]
        public void CONTRACT11_BugRepro_BUG_GW_02_ApiGatewayExposesInternalTopologyAndHardcodesLocalhostCors()
        {
            var root = FindRepoRoot();
            var gwCode = File.ReadAllText(Path.Combine(root, "API", "API_GATEWAY", "ApiGateway", "Program.cs"));

            // Static source-code inspection (BUG-GW-02): verifies internal upstream header, unauthenticated health topology fields,
            // raw exception message forwarding, and localhost-only CORS predicate in ApiGateway/Program.cs (not a live HTTP probe).
            Assert.Contains("ctx.Response.Headers[\"X-Upstream-Node\"] = usedNode;", gwCode);
            Assert.Contains("destinations = kv.Value.Destinations", gwCode);
            Assert.Contains("lastEx?.Message", gwCode);
            Assert.Contains("uri.Host.Equals(\"localhost\"", gwCode);
        }
    }
}
