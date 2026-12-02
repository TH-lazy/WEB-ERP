using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace ERP.QaAuditTests
{
    /// <summary>
    /// Architecture, Contract, Routing & Deploy-Safety Verification Suite (Phase 1 & Phase 4).
    /// Audits actual workspace artifacts directly from disk with zero assumptions.
    /// </summary>
    public class ApiContractAndGatewayAuditTests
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
        public void CONTRACT01_AllPublicControllerRoutesMustMatchAnApiGatewayPrefix()
        {
            var root = FindRepoRoot();
            var gwJson = File.ReadAllText(Path.Combine(root, "API", "API_GATEWAY", "ApiGateway", "appsettings.json"));
            using var doc = JsonDocument.Parse(gwJson);
            var prefixes = new List<string>();
            foreach (var cluster in doc.RootElement.GetProperty("Clusters").EnumerateObject())
            {
                foreach (var p in cluster.Value.GetProperty("Prefixes").EnumerateArray())
                    prefixes.Add(p.GetString()!.ToLowerInvariant());
            }

            // Expected public route roots from all 9 backend services
            var expectedPublicRoots = new[]
            {
                "/.well-known/jwks.json",
                "/api/auth/login",
                "/api/organizations",
                "/api/users",
                "/api/roles",
                "/api/permissions",
                "/api/data-scopes",
                "/api/iam/overview",
                "/api/me/sessions",
                "/api/me/mfa",
                "/api/audit-logs",
                "/api/settings/effective",
                "/api/features",
                "/api/products/paged",
                "/api/categories/tree",
                "/api/brands",
                "/api/units",
                "/api/variants/00000000-0000-0000-0000-000000000001/price",
                "/api/pricing/calculate",
                "/api/orders/paged",
                "/api/payments/webhook",
                "/api/suppliers",
                "/api/purchaseorders",
                "/api/customers",
                "/api/loyalty/ecosystem/00000000-0000-0000-0000-000000000001/wallet",
                "/api/inventorybalance/paged",
                "/api/notifications",
                "/api/files",
                "/api/subscriptions/plans",
                "/api/workflows/requests",
                "/api/accounting/journals"
            };

            foreach (var route in expectedPublicRoots)
            {
                Assert.True(
                    prefixes.Any(pref => route.StartsWith(pref, StringComparison.OrdinalIgnoreCase)),
                    $"Route '{route}' has no matching ApiGateway cluster prefix!");
            }
        }

        [Fact]
        public void CONTRACT02_ZeroInlineTSqlAndZeroHardcodedSaPasswordInProductionApiCode()
        {
            var root = FindRepoRoot();
            var apiDir = Path.Combine(root, "API");

            var inlineSqlRegex = new Regex(@"\b(SELECT\s+.+\s+FROM|INSERT\s+INTO|UPDATE\s+[a-z0-9_.\[\]]+\s+SET|DELETE\s+FROM|MERGE\s+INTO)\b", RegexOptions.IgnoreCase);
            var csFiles = Directory.GetFiles(apiDir, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                         && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));

            var sqlViolations = new List<string>();
            foreach (var f in csFiles)
            {
                var content = File.ReadAllText(f);
                if (inlineSqlRegex.IsMatch(content))
                    sqlViolations.Add(Path.GetRelativePath(root, f));
            }
            Assert.Empty(sqlViolations);

            var saRegex = new Regex(@"(User Id\s*=\s*sa|Password\s*=\s*sa\d+)", RegexOptions.IgnoreCase);
            var cfgFiles = Directory.GetFiles(apiDir, "appsettings*.json", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                         && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));

            var saLeaks = new List<string>();
            foreach (var f in cfgFiles)
            {
                if (saRegex.IsMatch(File.ReadAllText(f)))
                    saLeaks.Add(Path.GetRelativePath(root, f));
            }
            Assert.Empty(saLeaks);
        }

        [Fact]
        public void CONTRACT03_AuditFindings_RlsSessionContextNeverWiredAndChunkedDoSBypassInGateway()
        {
            var root = FindRepoRoot();
            var apiDir = Path.Combine(root, "API");

            // 1. Confirm BUG-DB-01: sp_set_session_context is NEVER called in any production C# file!
            var csFiles = Directory.GetFiles(apiDir, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                         && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));
            var rlsRefs = csFiles.Where(f => File.ReadAllText(f).Contains("sp_set_session_context", StringComparison.OrdinalIgnoreCase)).ToList();
            Assert.Empty(rlsRefs);

            // 2. Confirm BUG-GW-01: ApiGateway checks ContentLength.HasValue only, then copies unbounded chunked body into MemoryStream!
            var gwCode = File.ReadAllText(Path.Combine(apiDir, "API_GATEWAY", "ApiGateway", "Program.cs"));
            Assert.Contains("ctx.Request.ContentLength.HasValue && ctx.Request.ContentLength.Value > maxGatewayBodyBytes", gwCode);
            Assert.Contains("await ctx.Request.Body.CopyToAsync(ms, ctx.RequestAborted);", gwCode);
        }

        [Fact]
        public void CONTRACT04_AuditFindings_FormulaPosPageSendsNonGuidStringsAndDecimalTaxRateToOrderService()
        {
            var root = FindRepoRoot();
            var formulaPosPath = Path.Combine(root, "WEB", "src", "modules", "sales", "pages", "FormulaPosPage.jsx");
            var jsx = File.ReadAllText(formulaPosPath);

            // Confirm BUG-FE-01 / BUG-FIN-03: FormulaPosPage sends non-Guid productRef/variantRef & decimal taxRate to OrderService
            Assert.Contains("productRef: item.itemCode,", jsx);
            Assert.Contains("variantRef: `${item.itemCode}-${item.unitCode}`,", jsx);
            Assert.Contains("taxRate: Number(item.taxRate) || 0,", jsx);
        }

        [Fact]
        public void CONTRACT05_AuditFindings_HandheldPwaOfflineSyncIsNoOpGetRequest()
        {
            var root = FindRepoRoot();
            var handheldPath = Path.Combine(root, "WEB", "src", "modules", "handheld", "pages", "HandheldScannerPage.jsx");
            var jsx = File.ReadAllText(handheldPath);

            // Confirm BUG-PWA-01: handleSyncAll calls GET getBalances instead of persisting scanned stock counts!
            Assert.Contains("await inventoryService.getBalances({ page: 1, pageSize: 1 });", jsx);
            Assert.Contains("updated[i] = { ...updated[i], synced: true", jsx);
        }

        [Fact]
        public void CONTRACT06_AuditFindings_AllRepositoryStoredProceduresExistInDeployedSqlInventory()
        {
            var root = FindRepoRoot();
            var spListPath = Path.Combine(root, "QA", "reports", "sql_deployed_sps.txt");
            if (!File.Exists(spListPath)) return; // Skip if SQL inventory was not exported

            var deployedSps = new HashSet<string>(
                File.ReadAllLines(spListPath)
                    .Where(l => l.Contains('|') && !l.StartsWith("DbName|"))
                    .Select(l => l.Split('|')[1].Trim()),
                StringComparer.OrdinalIgnoreCase);

            var spCallRegex = new Regex(@"""([a-z]{2,4}\.usp_[A-Za-z0-9_]+)""");
            var repoFiles = Directory.GetFiles(Path.Combine(root, "API"), "*Repository*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                         && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"));

            var missingSps = new List<string>();
            foreach (var f in repoFiles)
            {
                foreach (Match m in spCallRegex.Matches(File.ReadAllText(f)))
                {
                    var spName = m.Groups[1].Value;
                    if (!deployedSps.Contains(spName))
                        missingSps.Add($"{Path.GetRelativePath(root, f)} -> {spName}");
                }
            }

            Assert.Empty(missingSps);
        }
    }
}
