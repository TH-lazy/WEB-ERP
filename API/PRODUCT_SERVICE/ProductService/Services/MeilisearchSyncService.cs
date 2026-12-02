using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ProductService.Services;

/// <summary>
/// V4.4b Meilisearch Index Sync Service: đẩy snapshot sản phẩm sang Meilisearch để hỗ trợ
/// Faceted Filterable Attributes (industryCode, brandName, minPrice) và tìm kiếm tốc độ dưới 20ms.
/// </summary>
public sealed class MeilisearchSyncService
{
    private readonly IConfiguration _config;
    private readonly ILogger<MeilisearchSyncService> _logger;
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(5) };

    public MeilisearchSyncService(IConfiguration config, ILogger<MeilisearchSyncService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<object> SyncProductsAsync(IEnumerable<dynamic> products, CancellationToken ct = default)
    {
        var enabled = _config.GetValue("Meilisearch:Enabled", false);
        var baseUrl = (_config["Meilisearch:Url"] ?? "http://localhost:7700").TrimEnd('/');
        var apiKey = _config["Meilisearch:MasterKey"] ?? "ERP_ELITE_MEILI_MASTER_KEY";
        var docs = products.ToList();

        if (!enabled)
        {
            return new { synced = false, mode = "DRY_RUN", documentCount = docs.Count, note = "Bật Meilisearch:Enabled=true để đồng bộ sang container Meilisearch." };
        }

        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/indexes/products/documents?primaryKey=productId");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            req.Content = new StringContent(JsonSerializer.Serialize(docs), Encoding.UTF8, "application/json");
            using var res = await Client.SendAsync(req, ct);
            return new { synced = res.IsSuccessStatusCode, statusCode = (int)res.StatusCode, documentCount = docs.Count };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Meilisearch sync skipped/failed.");
            return new { synced = false, error = ex.Message, documentCount = docs.Count };
        }
    }
}
