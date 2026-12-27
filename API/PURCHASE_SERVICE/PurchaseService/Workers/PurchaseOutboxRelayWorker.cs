using System.Net.Http.Json;
using System.Text.Json;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Messaging;
using PurchaseService.Repositories;

namespace PurchaseService.Workers;

/// <summary>
/// V20.0 (DEF-V20-008): Durable Outbox Relay Worker cho PurchaseService.
/// Đẩy bền vững PurchaseReturnCreated & LandedCostAllocated sang InventoryService + AccountingService + RabbitMQ
/// (thay thế hoàn toàn fire-and-forget try/catch trước đây).
/// </summary>
public sealed class PurchaseOutboxRelayWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PurchaseOutboxRelayWorker> _logger;

    public PurchaseOutboxRelayWorker(IServiceScopeFactory scopeFactory, ILogger<PurchaseOutboxRelayWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var lockProvider = scope.ServiceProvider.GetService<IDistributedLockProvider>();
                await using var lease = lockProvider != null
                    ? await lockProvider.TryAcquireAsync("lock:worker:purchase-outbox", TimeSpan.FromSeconds(25), stoppingToken)
                    : null;
                if (lockProvider != null && lease == null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                    continue;
                }

                var repo = scope.ServiceProvider.GetRequiredService<PurchaseOutboxRepository>();
                var httpFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
                var publisher = scope.ServiceProvider.GetService<IEventBusPublisher>();

                var pending = await repo.GetPendingOutboxAsync(50);
                foreach (var msg in pending)
                {
                    if (stoppingToken.IsCancellationRequested) break;
                    long id = (long)msg.OutboxMessageId;
                    Guid messageId = (Guid)msg.MessageId;
                    string eventName = msg.EventName?.ToString() ?? "PurchaseEvent";
                    string payload = msg.Payload?.ToString() ?? "{}";

                    try
                    {
                        var (ok, err) = await DispatchAsync(httpFactory, eventName, messageId, payload, stoppingToken);
                        if (publisher != null)
                        {
                            await publisher.PublishAsync(eventName, payload, messageId, stoppingToken);
                        }
                        await repo.MarkOutboxProcessedAsync(id, ok, err);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "PurchaseOutboxRelayWorker failed OutboxId={Id} ({Event})", id, eventName);
                        await repo.MarkOutboxProcessedAsync(id, false, ex.Message);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogDebug(ex, "PurchaseOutboxRelayWorker tick skipped."); }

            try { await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private static async Task<(bool Ok, string? Error)> DispatchAsync(
        IHttpClientFactory httpFactory,
        string eventName,
        Guid messageId,
        string payload,
        CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(payload) ? "{}" : payload);
        var root = doc.RootElement;
        if (!root.TryGetProperty("organizationId", out var oProp) || !Guid.TryParse(oProp.GetString(), out var orgId))
            return (true, null);

        if (string.Equals(eventName, "PurchaseReturnCreated", StringComparison.OrdinalIgnoreCase))
        {
            var returnNo = root.TryGetProperty("returnNo", out var rP) ? rP.GetString() ?? "PRET" : "PRET";
            var totalAmt = root.TryGetProperty("totalReturnAmount", out var tP) ? tP.GetDecimal() : 0m;
            decimal vatAmt = 0m;

            // 1. Dispatch Inventory stock deduction per line if linesJson has variantRef & qty
            if (root.TryGetProperty("linesJson", out var lProp) && lProp.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(lProp.GetString()))
            {
                try
                {
                    using var linesDoc = JsonDocument.Parse(lProp.GetString()!);
                    var invClient = httpFactory.CreateClient("InventoryInternalApi");
                    if (linesDoc.RootElement.ValueKind == JsonValueKind.Object && linesDoc.RootElement.TryGetProperty("vatAmount", out var vP))
                        vatAmt = vP.GetDecimal();

                    var arr = linesDoc.RootElement.ValueKind == JsonValueKind.Array
                        ? linesDoc.RootElement
                        : (linesDoc.RootElement.ValueKind == JsonValueKind.Object && linesDoc.RootElement.TryGetProperty("items", out var itP) && itP.ValueKind == JsonValueKind.Array ? itP : default);

                    if (arr.ValueKind == JsonValueKind.Array)
                    {
                        var idx = 0;
                        foreach (var item in arr.EnumerateArray())
                        {
                            idx++;
                            if (item.TryGetProperty("variantRef", out var varP) && Guid.TryParse(varP.GetString(), out var variantRef)
                                && item.TryGetProperty("qty", out var qP) && qP.GetDecimal() > 0m)
                            {
                                var whRef = item.TryGetProperty("warehouseRef", out var wP) ? wP.GetString() ?? "HCM-MAIN" : "HCM-MAIN";
                                using var invRes = await invClient.PostAsJsonAsync("/api/manufacturing/internal/purchase-return-issue", new
                                {
                                    messageId = DeterministicGuid(messageId, idx),
                                    organizationId = orgId,
                                    returnNo,
                                    warehouseRef = whRef,
                                    variantRef,
                                    qty = qP.GetDecimal()
                                }, ct);
                                if (!invRes.IsSuccessStatusCode)
                                    return (false, $"Inventory purchase-return-issue HTTP {(int)invRes.StatusCode}");
                            }
                        }
                    }
                }
                catch (JsonException) { /* non-structured linesJson text */ }
            }

            // 2. Dispatch Accounting GL (Nợ 331 / Có 156, 1331) with real inventoryAmount & vatAmount
            var invAmount = Math.Max(0m, totalAmt - vatAmt);
            var accClient = httpFactory.CreateClient("AccountingInternalApi");
            using var accRes = await accClient.PostAsJsonAsync("/api/accounting/events/purchase-return", new
            {
                messageId,
                organizationId = orgId,
                returnNo,
                inventoryAmount = invAmount,
                vatAmount = vatAmt
            }, ct);
            return accRes.IsSuccessStatusCode ? (true, null) : (false, $"Accounting purchase-return HTTP {(int)accRes.StatusCode}");
        }

        if (string.Equals(eventName, "LandedCostAllocated", StringComparison.OrdinalIgnoreCase))
        {
            var allocId = root.TryGetProperty("allocationId", out var aP) ? aP.GetString() ?? "LC" : "LC";
            var totalCost = root.TryGetProperty("totalCostAmount", out var cP) ? cP.GetDecimal() : 0m;
            var refNo = $"LC-{allocId[..Math.Min(8, allocId.Length)].ToUpperInvariant()}";

            if (root.TryGetProperty("allocatedLinesJson", out var alProp) && alProp.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(alProp.GetString()))
            {
                try
                {
                    using var alDoc = JsonDocument.Parse(alProp.GetString()!);
                    if (alDoc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        var invClient = httpFactory.CreateClient("InventoryInternalApi");
                        var lineIndex = 0;
                        foreach (var item in alDoc.RootElement.EnumerateArray())
                        {
                            lineIndex++;
                            Guid variantRef = Guid.Empty;
                            var hasVar = (item.TryGetProperty("VariantRef", out var vp) || item.TryGetProperty("variantRef", out vp))
                                && Guid.TryParse(vp.GetString(), out variantRef);
                            decimal perUnit = 0m;
                            var hasPerUnit = (item.TryGetProperty("LandedCostPerUnit", out var lp) || item.TryGetProperty("landedCostPerUnit", out lp))
                                && lp.TryGetDecimal(out perUnit) && perUnit > 0m;
                            if (hasVar && hasPerUnit)
                            {
                                var whRef = (item.TryGetProperty("WarehouseRef", out var wp) || item.TryGetProperty("warehouseRef", out wp))
                                    ? wp.GetString() ?? "HCM-MAIN" : "HCM-MAIN";
                                var sourceDocumentNo = (item.TryGetProperty("SourceDocumentNo", out var sp) || item.TryGetProperty("sourceDocumentNo", out sp))
                                    ? sp.GetString() : null;
                                if (string.IsNullOrWhiteSpace(sourceDocumentNo))
                                    return (false, "Landed-cost line is missing its source receipt.");
                                using var invRes = await invClient.PostAsJsonAsync("/api/manufacturing/internal/apply-landed-cost", new
                                {
                                    messageId = DeterministicGuid(messageId, lineIndex),
                                    organizationId = orgId,
                                    warehouseRef = whRef,
                                    variantRef,
                                    landedCostPerUnit = perUnit,
                                    sourceDocumentNo
                                }, ct);
                                if (!invRes.IsSuccessStatusCode)
                                    return (false, $"Inventory apply-landed-cost HTTP {(int)invRes.StatusCode}");
                            }
                        }
                    }
                }
                catch (JsonException) { return (false, "Invalid landed-cost allocation JSON."); }
            }

            var accClient = httpFactory.CreateClient("AccountingInternalApi");
            using var accRes = await accClient.PostAsJsonAsync("/api/accounting/events/landed-cost", new
            {
                messageId,
                organizationId = orgId,
                referenceNo = refNo,
                totalCostAmount = totalCost,
                creditAccountCode = "331"
            }, ct);
            return accRes.IsSuccessStatusCode ? (true, null) : (false, $"Accounting landed-cost HTTP {(int)accRes.StatusCode}");
        }

        return (true, null);
    }

    private static Guid DeterministicGuid(Guid baseId, int index)
    {
        var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"{baseId:N}:{index}"));
        return new Guid(bytes.AsSpan(0, 16));
    }
}
