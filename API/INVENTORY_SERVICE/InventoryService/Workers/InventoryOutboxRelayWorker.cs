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

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<InventoryBalanceRepository>();
                    var httpFactory = scope.ServiceProvider.GetRequiredService<IHttpClientFactory>();
                    var pending = await repo.GetPendingOutboxAsync(50);

                    foreach (var msg in pending)
                    {
                        long id = msg.OutboxMessageId;
                        string eventName = msg.EventName;
                        string payload = msg.Payload?.ToString() ?? "{}";

                        try
                        {
                            if (string.Equals(eventName, "GrnReceived", StringComparison.OrdinalIgnoreCase))
                            {
                                using var doc = JsonDocument.Parse(payload);
                                var root = doc.RootElement;
                                var msgId = root.TryGetProperty("messageId", out var mProp) && Guid.TryParse(mProp.GetString(), out var gMsg)
                                    ? gMsg
                                    : (Guid)msg.MessageId;
                                var orgId = root.TryGetProperty("organizationId", out var oProp) && Guid.TryParse(oProp.GetString(), out var gOrg)
                                    ? gOrg
                                    : Guid.Empty;
                                var grnNo = root.TryGetProperty("grnNo", out var grnProp) ? grnProp.GetString() ?? "" : "";
                                var poNo = root.TryGetProperty("poNo", out var poProp) ? poProp.GetString() : null;
                                var whRef = root.TryGetProperty("warehouseRef", out var whProp) ? whProp.GetString() ?? "ALL" : "ALL";
                                var totalVal = root.TryGetProperty("totalInventoryValue", out var valProp) && valProp.TryGetDecimal(out var tv) ? tv : 0m;

                                // 1. Hạch toán Sổ cái GL Nợ 156 / Có 331 (AccountingService :5108)
                                if (totalVal > 0 && orgId != Guid.Empty)
                                {
                                    var accClient = httpFactory.CreateClient("AccountingApi");
                                    var accRes = await accClient.PostAsJsonAsync("/api/accounting/events/grn-received", new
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
                                        _logger.LogWarning("AccountingService GrnReceived returned HTTP {Status} for {GrnNo}", (int)accRes.StatusCode, grnNo);
                                    }
                                }

                                // 2. Đồng bộ CostReferenceSnapshot sang ProductService (:5102)
                                if (orgId != Guid.Empty && root.TryGetProperty("costUpdates", out var updatesEl) && updatesEl.ValueKind == JsonValueKind.Array)
                                {
                                    var items = new List<object>();
                                    foreach (var u in updatesEl.EnumerateArray())
                                    {
                                        if (u.TryGetProperty("variantRef", out var vProp) && Guid.TryParse(vProp.GetString(), out var vId))
                                        {
                                            items.Add(new
                                            {
                                                productVariantId = vId,
                                                warehouseRef = whRef,
                                                avgCost = u.TryGetProperty("avgCost", out var aP) && aP.TryGetDecimal(out var aV) ? aV : 0m,
                                                latestReceiptCost = u.TryGetProperty("latestReceiptCost", out var lP) && lP.TryGetDecimal(out var lV) ? lV : 0m,
                                                nextFifoCost = u.TryGetProperty("nextFifoCost", out var nP) && nP.TryGetDecimal(out var nV) ? nV : 0m
                                            });
                                        }
                                    }

                                    if (items.Count > 0)
                                    {
                                        try
                                        {
                                            var prodClient = httpFactory.CreateClient("ProductApi");
                                            await prodClient.PostAsJsonAsync("/api/pricing/internal/sync-cost-snapshots", new
                                            {
                                                organizationId = orgId,
                                                items
                                            }, stoppingToken);
                                        }
                                        catch (Exception prodEx)
                                        {
                                            _logger.LogDebug(prodEx, "ProductService cost snapshot sync skipped for {GrnNo}", grnNo);
                                        }
                                    }
                                }
                            }

                            await repo.MarkOutboxProcessedAsync(id, true, null);
                        }
                        catch (Exception ex)
                        {
                            await repo.MarkOutboxProcessedAsync(id, false, ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "InventoryOutboxRelayWorker skipped tick.");
                }

                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
        }
    }
}
