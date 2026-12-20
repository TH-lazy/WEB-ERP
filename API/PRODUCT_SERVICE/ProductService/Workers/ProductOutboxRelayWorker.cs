using System.Data;
using System.Text;
using System.Text.Json;
using Dapper;
using ERP.BuildingBlocks.Messaging;
using ProductService.Data;
using ProductService.Services;

namespace ProductService.Workers;

/// <summary>
/// V17.2 Product Outbox Relay Worker: đọc batch msg.OutboxMessages của Shop_CatalogDb qua Stored Procedure
/// và đồng bộ sự kiện ProductUpdated / VariantPriceChanged sang InventoryService (catalog snapshot) và Meilisearch.
/// </summary>
public sealed class ProductOutboxRelayWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ProductOutboxRelayWorker> _logger;

    public ProductOutboxRelayWorker(IServiceScopeFactory scopeFactory, ILogger<ProductOutboxRelayWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public static async Task<(bool Success, string? Error)> RelayProductEventAsync(
        string eventName,
        string payloadJson,
        Guid messageId,
        IEventBusPublisher publisher,
        IHttpClientFactory? httpFactory,
        MeilisearchSyncService? meili,
        ILogger? logger,
        CancellationToken ct)
    {
        if (eventName != "ProductUpdated" && eventName != "VariantPriceChanged")
        {
            return (false, $"Unknown catalog outbox event '{eventName}'.");
        }

        var published = await publisher.PublishAsync(eventName, payloadJson, messageId, ct);
        if (!published) return (false, "EventBus publish failed.");

        if (httpFactory != null)
        {
            var invClient = httpFactory.CreateClient("InventoryApi");
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/InventoryBalance/catalog-sync")
            {
                Content = new StringContent(string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson, Encoding.UTF8, "application/json")
            };
            req.Headers.TryAddWithoutValidation("X-Idempotency-Key", messageId.ToString());
            using var res = await invClient.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                return (false, $"InventoryService catalog-sync returned HTTP {(int)res.StatusCode}");
            }
        }

        if (meili != null)
        {
            try
            {
                using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    var obj = JsonSerializer.Deserialize<Dictionary<string, object?>>(payloadJson);
                    if (obj != null && obj.ContainsKey("productId"))
                    {
                        await meili.SyncProductsAsync(new dynamic[] { obj }, ct);
                    }
                }
            }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "Meilisearch sync skipped/failed for {EventName} MessageId={MessageId}", eventName, messageId);
            }
        }

        return (true, null);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var lockProvider = scope.ServiceProvider.GetService<ERP.BuildingBlocks.Caching.IDistributedLockProvider>();
                await using var lease = lockProvider != null
                    ? await lockProvider.TryAcquireAsync("lock:worker:product-outbox", TimeSpan.FromSeconds(25), stoppingToken)
                    : null;
                if (lockProvider != null && lease == null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
                    continue;
                }
                var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IEventBusPublisher>();
                var httpFactory = scope.ServiceProvider.GetService<IHttpClientFactory>();
                var meili = scope.ServiceProvider.GetService<MeilisearchSyncService>();

                using var conn = db.CreateConnection();
                var pending = (await conn.QueryAsync<dynamic>(
                    "cat.usp_Outbox_GetPending",
                    new { BatchSize = 50 },
                    commandType: CommandType.StoredProcedure)).ToList();

                foreach (var msg in pending)
                {
                    if (stoppingToken.IsCancellationRequested) break;
                    long id = msg.OutboxMessageId;
                    string eventName = msg.EventName?.ToString() ?? "Unknown";
                    string payload = msg.Payload?.ToString() ?? "{}";
                    Guid msgId = (Guid)msg.MessageId;

                    try
                    {
                        var (ok, err) = await RelayProductEventAsync(eventName, payload, msgId, publisher, httpFactory, meili, _logger, stoppingToken);
                        await conn.ExecuteAsync(
                            "cat.usp_Outbox_MarkProcessed",
                            new { OutboxMessageId = id, IsSuccess = ok, ErrorMessage = err },
                            commandType: CommandType.StoredProcedure);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "ProductOutboxRelayWorker failed for OutboxMessage {Id}", id);
                        await conn.ExecuteAsync(
                            "cat.usp_Outbox_MarkProcessed",
                            new { OutboxMessageId = id, IsSuccess = false, ErrorMessage = ex.Message },
                            commandType: CommandType.StoredProcedure);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "ProductOutboxRelayWorker tick skipped (DB/SP not yet deployed or unreachable).");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }
}
