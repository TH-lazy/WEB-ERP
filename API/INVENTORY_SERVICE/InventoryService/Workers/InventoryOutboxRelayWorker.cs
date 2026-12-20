using System.Net.Http.Json;
using System.Text.Json;
using InventoryService.Repositories;

namespace InventoryService.Workers
{
    /// <summary>
    /// Outbox Relay Worker cho InventoryService:
    /// - Đẩy sự kiện GrnReceived sang AccountingService (:5108) để tự động ghi Nợ 156 / Có 331 (idempotent).
    /// - Đồng bộ CostReferenceSnapshot (AvgCost, LatestReceiptCost, NextFifoCost) sang ProductService (:5102).
    /// </summary>
    public class InventoryOutboxRelayWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<InventoryOutboxRelayWorker> _logger;

        public InventoryOutboxRelayWorker(IServiceScopeFactory scopeFactory, ILogger<InventoryOutboxRelayWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        /// <summary>
        /// DEF-V7-004: Relay sự kiện GrnReceived nghiêm ngặt — chỉ trả Success = true khi TẤT CẢ
        /// bước bắt buộc (AccountingService GL 156/331 + ProductService CostSnapshot) đều HTTP 2xx.
        /// Nếu bất kỳ bước nào thất bại -> trả (false, error) để Outbox retry tới 5 lần / DeadLetter, tuyệt đối không nuốt lỗi!
        /// </summary>
        public static async Task<(bool Success, string? ErrorMessage)> RelayGrnReceivedAsync(
            IHttpClientFactory httpFactory,
            string payload,
            Guid fallbackMsgId,
            ILogger? logger,
            CancellationToken stoppingToken)
        {
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(payload) ? "{}" : payload);
            }
            catch (JsonException ex)
            {
                var err = $"Invalid GrnReceived JSON payload: {ex.Message}";
                logger?.LogWarning(ex, "{Error}", err);
                return (false, err);
            }

            using (doc)
            {
                var root = doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                    return (false, "GrnReceived payload must be a JSON object.");

                var msgId = root.TryGetProperty("messageId", out var mProp) && mProp.ValueKind == JsonValueKind.String && Guid.TryParse(mProp.GetString(), out var gMsg)
                    ? gMsg
                    : fallbackMsgId;
                var orgId = root.TryGetProperty("organizationId", out var oProp) && oProp.ValueKind == JsonValueKind.String && Guid.TryParse(oProp.GetString(), out var gOrg)
                    ? gOrg
                    : Guid.Empty;
                var grnNo = root.TryGetProperty("grnNo", out var grnProp) && grnProp.ValueKind == JsonValueKind.String ? grnProp.GetString() ?? "" : "";
                var poNo = root.TryGetProperty("poNo", out var poProp) && poProp.ValueKind == JsonValueKind.String ? poProp.GetString() : null;
                var whRef = root.TryGetProperty("warehouseRef", out var whProp) && whProp.ValueKind == JsonValueKind.String ? whProp.GetString() ?? "ALL" : "ALL";
                var totalVal = root.TryGetProperty("totalInventoryValue", out var valProp) && valProp.ValueKind == JsonValueKind.Number && valProp.TryGetDecimal(out var tv) ? tv : 0m;

                // 1. Hạch toán Sổ cái GL Nợ 156 / Có 331 (AccountingService :5108) — BẮT BUỘC HTTP 2xx
                if (totalVal > 0 && orgId != Guid.Empty)
                {
                    var accClient = httpFactory.CreateClient("AccountingApi");
                    using var accRes = await accClient.PostAsJsonAsync("/api/accounting/events/grn-received", new
                    {
                        messageId = msgId,
                        organizationId = orgId,
                        grnNo,
                        poNo,
                        totalInventoryValue = totalVal,
                        notes = $"Nhập kho {grnNo} tại kho {whRef}"
                    }, stoppingToken);

                    if (!accRes.IsSuccessStatusCode)
                    {
                        var err = $"AccountingService GrnReceived returned HTTP {(int)accRes.StatusCode} for {grnNo}";
                        logger?.LogWarning(err);
                        return (false, err);
                    }
                }

                // 2. Đồng bộ CostReferenceSnapshot sang ProductService (:5102) — BẮT BUỘC HTTP 2xx để Pricing Matrix không bị stale
                if (orgId != Guid.Empty && root.TryGetProperty("costUpdates", out var updatesEl) && updatesEl.ValueKind == JsonValueKind.Array)
                {
                    var items = new List<object>();
                    foreach (var u in updatesEl.EnumerateArray())
                    {
                        if (u.ValueKind == JsonValueKind.Object
                            && u.TryGetProperty("variantRef", out var vProp)
                            && vProp.ValueKind == JsonValueKind.String
                            && Guid.TryParse(vProp.GetString(), out var vId))
                        {
                            items.Add(new
                            {
                                productVariantId = vId,
                                warehouseRef = whRef,
                                avgCost = u.TryGetProperty("avgCost", out var aP) && aP.ValueKind == JsonValueKind.Number && aP.TryGetDecimal(out var aV) ? aV : 0m,
                                latestReceiptCost = u.TryGetProperty("latestReceiptCost", out var lP) && lP.ValueKind == JsonValueKind.Number && lP.TryGetDecimal(out var lV) ? lV : 0m,
                                nextFifoCost = u.TryGetProperty("nextFifoCost", out var nP) && nP.ValueKind == JsonValueKind.Number && nP.TryGetDecimal(out var nV) ? nV : 0m
                            });
                        }
                    }

                    if (items.Count > 0)
                    {
                        var prodClient = httpFactory.CreateClient("ProductApi");
                        using var prodRes = await prodClient.PostAsJsonAsync("/api/pricing/internal/sync-cost-snapshots", new
                        {
                            organizationId = orgId,
                            items
                        }, stoppingToken);

                        if (!prodRes.IsSuccessStatusCode)
                        {
                            var err = $"ProductService sync-cost-snapshots returned HTTP {(int)prodRes.StatusCode} for {grnNo}";
                            logger?.LogWarning(err);
                            return (false, err);
                        }
                    }
                }

                return (true, null);
            }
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
                        ? await lockProvider.TryAcquireAsync("lock:worker:inventory-outbox", TimeSpan.FromSeconds(25), stoppingToken)
                        : null;
                    if (lockProvider != null && lease == null)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                        continue;
                    }
                    var repo = scope.ServiceProvider.GetRequiredService<InventoryBalanceRepository>();
                    var httpFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
                    var pending = await repo.GetPendingOutboxAsync(50);

                    foreach (var msg in pending)
                    {
                        if (stoppingToken.IsCancellationRequested) break;
                        long id = 0;
                        string eventName = "Unknown";

                        try
                        {
                            id = msg.OutboxMessageId;
                            eventName = msg.EventName?.ToString() ?? "Unknown";
                            string payload = msg.Payload?.ToString() ?? "{}";

                            if (string.Equals(eventName, "GrnReceived", StringComparison.OrdinalIgnoreCase))
                            {
                                var (ok, err) = await RelayGrnReceivedAsync(httpFactory, payload, (Guid)msg.MessageId, _logger, stoppingToken);
                                await repo.MarkOutboxProcessedAsync(id, ok, err);
                            }
                            else if (string.Equals(eventName, "WorkOrderMaterialIssued", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(eventName, "WorkOrderCompleted", StringComparison.OrdinalIgnoreCase))
                            {
                                using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(payload) ? "{}" : payload);
                                var r = doc.RootElement;
                                var orgId = r.TryGetProperty("organizationId", out var oP) && Guid.TryParse(oP.GetString(), out var oG) ? oG : Guid.Empty;
                                var woNo = r.TryGetProperty("workOrderNo", out var wP) ? wP.GetString() ?? "WO" : "WO";
                                var isMat = string.Equals(eventName, "WorkOrderMaterialIssued", StringComparison.OrdinalIgnoreCase);
                                var amount = isMat
                                    ? (r.TryGetProperty("materialCost154", out var mP) ? mP.GetDecimal() : 0m)
                                    : (r.TryGetProperty("totalWipAmount", out var tP) ? tP.GetDecimal() : 0m);

                                if (orgId != Guid.Empty && amount > 0m)
                                {
                                    var accClient = httpFactory.CreateClient("AccountingInternalApi");
                                    using var accRes = await accClient.PostAsJsonAsync("/api/accounting/events/manufacturing-wip", new
                                    {
                                        messageId = (Guid)msg.MessageId,
                                        organizationId = orgId,
                                        workOrderNo = woNo,
                                        eventKind = isMat ? "MATERIAL_ISSUED" : "FG_COMPLETED",
                                        amount
                                    }, stoppingToken);
                                    var ok = accRes.IsSuccessStatusCode;
                                    await repo.MarkOutboxProcessedAsync(id, ok, ok ? null : $"AccountingService manufacturing-wip returned HTTP {(int)accRes.StatusCode}");
                                }
                                else
                                {
                                    await repo.MarkOutboxProcessedAsync(id, true, null);
                                }
                            }
                            else
                            {
                                await repo.MarkOutboxProcessedAsync(id, true, null);
                            }
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                        {
                            break;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "InventoryOutboxRelayWorker failed processing OutboxMessage {Id} ({EventName})", id, eventName);
                            if (id > 0)
                            {
                                try
                                {
                                    await repo.MarkOutboxProcessedAsync(id, false, ex.Message);
                                }
                                catch (Exception markEx)
                                {
                                    _logger.LogError(markEx, "InventoryOutboxRelayWorker could not persist retry failure for OutboxMessage {Id}", id);
                                }
                            }
                        }
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "InventoryOutboxRelayWorker tick failed.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
