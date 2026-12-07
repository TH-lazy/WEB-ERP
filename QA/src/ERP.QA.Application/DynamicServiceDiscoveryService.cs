using System.Text.Json;
using System.Text.RegularExpressions;
using ERP.QA.Domain.Entities;

namespace ERP.QA.Application;

public sealed class DiscoveredServiceEndpoint
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = "SERVICE"; // SERVICE | GATEWAY | FRONTEND_STOREFRONT | FRONTEND_ADMIN | FRONTEND_DEV | DATABASE | INFRA
    public string Kind { get; set; } = "dotnet";
    public int HostPort { get; set; }
    public int? ContainerPort { get; set; }
    public string? LaunchSettingsUrls { get; set; }
    public string HostUrl { get; set; } = string.Empty;
    public string? HealthUrl { get; set; }
    public string? ProjectDir { get; set; }
    public string? GatewayCluster { get; set; }
    public List<string> GatewayPrefixes { get; set; } = new();
    public string? StoreCode { get; set; }
    public string? IndustryCode { get; set; }
    public string SourceOfTruth { get; set; } = "deploy.manifest.json";
}

public sealed class RuntimeServiceCatalog
{
    public DateTime DiscoveredAtUtc { get; set; } = DateTime.UtcNow;
    public string WorkspaceRoot { get; set; } = string.Empty;
    public string SqlServerHost { get; set; } = "ADMIN";
    public int GatewayPort { get; set; } = 5100;
    public string GatewayBaseUrl { get; set; } = "http://127.0.0.1:5100";
    public List<DiscoveredServiceEndpoint> Services { get; set; } = new();
    public List<DiscoveredServiceEndpoint> Storefronts { get; set; } = new();
    public List<DiscoveredServiceEndpoint> AdminPortals { get; set; } = new();
    public List<DiscoveredServiceEndpoint> Infrastructure { get; set; } = new();
    public List<string> SourcesParsed { get; set; } = new();
}

/// <summary>
/// Nhiệm vụ 2 — Unified Dynamic Service Discovery (Zero Hardcoded Microservice List).
/// Parses deploy.manifest.json, ApiGateway/appsettings.json, API/**/launchSettings.json,
/// docker-compose.yml, and scripts/multi-port-web-server.mjs into ONE consistent RuntimeServiceCatalog.
/// </summary>
public sealed class DynamicServiceDiscoveryService
{
    private static readonly Regex StoreRowRegex = new(
        @"code:\s*'([^']+)'[^}]*name:\s*'([^']+)'[^}]*industry:\s*'([^']+)'[^}]*shopPort:\s*(\d+)[^}]*adminPort:\s*(\d+)",
        RegexOptions.Compiled);

    private static readonly Regex ComposePortMapRegex = new(
        @"^\s*-\s*""?(\d+):(\d+)""?|ports:\s*\[\s*""?(\d+):(\d+)""?\s*\]",
        RegexOptions.Compiled);

    public RuntimeServiceCatalog Discover(string workspaceRoot)
    {
        var catalog = new RuntimeServiceCatalog
        {
            DiscoveredAtUtc = DateTime.UtcNow,
            WorkspaceRoot = workspaceRoot
        };

        // 1. Parse docker-compose.yml for container port mappings & infrastructure services
        var composePortsByName = new Dictionary<string, (int HostPort, int ContainerPort)>(StringComparer.OrdinalIgnoreCase);
        var composePath = Path.Combine(workspaceRoot, "docker-compose.yml");
        if (File.Exists(composePath))
        {
            catalog.SourcesParsed.Add("docker-compose.yml");
            string? currentSvc = null;
            foreach (var rawLine in File.ReadAllLines(composePath))
            {
                var trimmed = rawLine.TrimEnd();
                if (Regex.IsMatch(trimmed, @"^  [a-z0-9_-]+:\s*$"))
                {
                    currentSvc = trimmed.Trim().TrimEnd(':');
                    continue;
                }
                if (currentSvc != null)
                {
                    var pm = ComposePortMapRegex.Match(trimmed);
                    if (pm.Success)
                    {
                        var hpStr = !string.IsNullOrEmpty(pm.Groups[1].Value) ? pm.Groups[1].Value : pm.Groups[3].Value;
                        var cpStr = !string.IsNullOrEmpty(pm.Groups[2].Value) ? pm.Groups[2].Value : pm.Groups[4].Value;
                        if (int.TryParse(hpStr, out var hp) && int.TryParse(cpStr, out var cp))
                        {
                            composePortsByName.TryAdd(currentSvc, (hp, cp));
                        }
                    }
                }
            }
        }

        // 2. Parse ApiGateway/appsettings.json for YARP clusters, destinations, and prefixes
        var gatewayByPort = new Dictionary<int, (string Cluster, List<string> Prefixes)>();
        var gwAppSettings = Path.Combine(workspaceRoot, "API", "API_GATEWAY", "ApiGateway", "appsettings.json");
        if (File.Exists(gwAppSettings))
        {
            catalog.SourcesParsed.Add("API/API_GATEWAY/ApiGateway/appsettings.json");
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(gwAppSettings));
                if (doc.RootElement.TryGetProperty("Clusters", out var clusters) && clusters.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in clusters.EnumerateObject())
                    {
                        var prefixes = new List<string>();
                        if (prop.Value.TryGetProperty("Prefixes", out var pArr) && pArr.ValueKind == JsonValueKind.Array)
                            prefixes.AddRange(pArr.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => !string.IsNullOrEmpty(x)));
                        if (prop.Value.TryGetProperty("Destinations", out var dArr) && dArr.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var d in dArr.EnumerateArray())
                            {
                                var url = d.GetString();
                                if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
                                    gatewayByPort[uri.Port] = (prop.Name, prefixes);
                            }
                        }
                    }
                }
            }
            catch { /* tolerate malformed json gracefully */ }
        }

        // 3. Parse deploy.manifest.json (Primary host runtime manifest)
        var manifestPath = Path.Combine(workspaceRoot, "deploy.manifest.json");
        if (File.Exists(manifestPath))
        {
            try
            {
                catalog.SourcesParsed.Add("deploy.manifest.json");
                using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
                var root = doc.RootElement;
                if (root.TryGetProperty("sqlServer", out var sqlEl) && sqlEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(sqlEl.GetString()))
                    catalog.SqlServerHost = sqlEl.GetString()!;
                if (root.TryGetProperty("gatewayPort", out var gwPortEl) && gwPortEl.TryGetInt32(out var gwp))
                {
                    catalog.GatewayPort = gwp;
                    catalog.GatewayBaseUrl = $"http://127.0.0.1:{gwp}";
                }

                if (root.TryGetProperty("services", out var svcs) && svcs.ValueKind == JsonValueKind.Array)
                {
                    foreach (var s in svcs.EnumerateArray())
                    {
                        var name = s.TryGetProperty("name", out var nEl) ? nEl.GetString() ?? "" : "";
                        var kind = s.TryGetProperty("kind", out var kEl) ? kEl.GetString() ?? "dotnet" : "dotnet";
                        var dir = s.TryGetProperty("dir", out var dEl) ? dEl.GetString() ?? "" : "";
                        var port = s.TryGetProperty("port", out var pEl) && pEl.TryGetInt32(out var pVal) ? pVal : 0;
                        var healthUrl = s.TryGetProperty("healthUrl", out var hEl) ? hEl.GetString() : null;

                        // Inspect launchSettings.json for this service
                        string? launchUrls = null;
                        if (!string.IsNullOrWhiteSpace(dir))
                        {
                            var lsPath = Path.Combine(workspaceRoot, dir.Replace('/', Path.DirectorySeparatorChar), "Properties", "launchSettings.json");
                            if (File.Exists(lsPath))
                            {
                                try
                                {
                                    var lsText = File.ReadAllText(lsPath);
                                    var matches = Regex.Matches(lsText, @"""applicationUrl""\s*:\s*""([^""]+)""");
                                    if (matches.Count > 0)
                                        launchUrls = string.Join(", ", matches.Select(m => m.Groups[1].Value).Distinct());
                                }
                                catch { /* tolerate unreadable launchSettings */ }
                            }
                        }

                        // Resolve Docker container port mapping
                        var composeKey = Regex.Replace(name, "([a-z])([A-Z])", "$1-$2").ToLowerInvariant();
                        if (composeKey == "frontend-web") composeKey = "web";
                        int? containerPort = composePortsByName.TryGetValue(composeKey, out var cpTuple) ? cpTuple.ContainerPort : null;

                        var entry = new DiscoveredServiceEndpoint
                        {
                            Name = name,
                            Category = kind == "vite" ? "FRONTEND_DEV" : (name.Equals("ApiGateway", StringComparison.OrdinalIgnoreCase) ? "GATEWAY" : "SERVICE"),
                            Kind = kind,
                            HostPort = port,
                            ContainerPort = containerPort,
                            LaunchSettingsUrls = launchUrls,
                            HostUrl = $"http://127.0.0.1:{port}",
                            HealthUrl = healthUrl ?? (name.Equals("ApiGateway", StringComparison.OrdinalIgnoreCase) ? $"http://127.0.0.1:{port}/health" : null),
                            ProjectDir = dir,
                            SourceOfTruth = "deploy.manifest.json"
                        };

                        if (gatewayByPort.TryGetValue(port, out var gwInfo))
                        {
                            entry.GatewayCluster = gwInfo.Cluster;
                            entry.GatewayPrefixes = gwInfo.Prefixes;
                        }

                        catalog.Services.Add(entry);
                    }
                }
            }
            catch { /* tolerate malformed deploy.manifest.json gracefully */ }
        }

        // 4. Parse ALL 8 Storefronts + ALL 8 Admin Portals from scripts/multi-port-web-server.mjs
        var multiWebPath = Path.Combine(workspaceRoot, "scripts", "multi-port-web-server.mjs");
        if (File.Exists(multiWebPath))
        {
            catalog.SourcesParsed.Add("scripts/multi-port-web-server.mjs");
            var content = File.ReadAllText(multiWebPath);
            foreach (Match m in StoreRowRegex.Matches(content))
            {
                var code = m.Groups[1].Value;
                var storeName = m.Groups[2].Value;
                var industry = m.Groups[3].Value;
                var shopPort = int.Parse(m.Groups[4].Value);
                var adminPort = int.Parse(m.Groups[5].Value);

                catalog.Storefronts.Add(new DiscoveredServiceEndpoint
                {
                    Name = $"Storefront {code} ({storeName})",
                    Category = "FRONTEND_STOREFRONT",
                    Kind = "static-spa",
                    HostPort = shopPort,
                    HostUrl = $"http://127.0.0.1:{shopPort}",
                    HealthUrl = $"http://127.0.0.1:{shopPort}/",
                    StoreCode = code,
                    IndustryCode = industry,
                    SourceOfTruth = "scripts/multi-port-web-server.mjs"
                });

                catalog.AdminPortals.Add(new DiscoveredServiceEndpoint
                {
                    Name = $"Admin Portal {code} ({storeName})",
                    Category = "FRONTEND_ADMIN",
                    Kind = "static-spa",
                    HostPort = adminPort,
                    HostUrl = $"http://127.0.0.1:{adminPort}",
                    HealthUrl = $"http://127.0.0.1:{adminPort}/",
                    StoreCode = code,
                    IndustryCode = industry,
                    SourceOfTruth = "scripts/multi-port-web-server.mjs"
                });
            }
        }

        // 5. Infrastructure dependencies from deploy.manifest.json + docker-compose.yml
        catalog.Infrastructure.Add(new DiscoveredServiceEndpoint
        {
            Name = $"SQL Server ({catalog.SqlServerHost} Read-Only)",
            Category = "DATABASE",
            Kind = "mssql",
            HostPort = composePortsByName.TryGetValue("sqlserver", out var sqlP) ? sqlP.HostPort : 1433,
            ContainerPort = composePortsByName.TryGetValue("sqlserver", out var sqlP2) ? sqlP2.ContainerPort : 1433,
            HostUrl = catalog.SqlServerHost,
            SourceOfTruth = "deploy.manifest.json + docker-compose.yml"
        });
        catalog.Infrastructure.Add(new DiscoveredServiceEndpoint
        {
            Name = "Redis Cache",
            Category = "INFRA",
            Kind = "redis",
            HostPort = composePortsByName.TryGetValue("redis", out var rP) ? rP.HostPort : 6379,
            ContainerPort = composePortsByName.TryGetValue("redis", out var rP2) ? rP2.ContainerPort : 6379,
            HostUrl = "127.0.0.1:6379",
            SourceOfTruth = "docker-compose.yml"
        });
        catalog.Infrastructure.Add(new DiscoveredServiceEndpoint
        {
            Name = "RabbitMQ Broker",
            Category = "INFRA",
            Kind = "rabbitmq",
            HostPort = composePortsByName.TryGetValue("rabbitmq", out var mqP) ? mqP.HostPort : 5672,
            ContainerPort = composePortsByName.TryGetValue("rabbitmq", out var mqP2) ? mqP2.ContainerPort : 5672,
            HostUrl = "127.0.0.1:5672",
            SourceOfTruth = "docker-compose.yml"
        });
        catalog.Infrastructure.Add(new DiscoveredServiceEndpoint
        {
            Name = "Meilisearch",
            Category = "INFRA",
            Kind = "meilisearch",
            HostPort = composePortsByName.TryGetValue("meilisearch", out var mP) ? mP.HostPort : 7700,
            ContainerPort = composePortsByName.TryGetValue("meilisearch", out var mP2) ? mP2.ContainerPort : 7700,
            HostUrl = "127.0.0.1:7700",
            SourceOfTruth = "docker-compose.yml"
        });

        return catalog;
    }
}
