using System.Text;
using ERP.BuildingBlocks.Messaging;
using OrderService.Models;
using OrderService.Repositories;
using OrderService.Services;

namespace OrderService.Workers
{
    /// <summary>
    /// Background Worker chạy định kỳ mỗi 60 giây: tự động quét đơn hàng RESERVED quá hạn ExpiresAtUtc,
    /// hủy đơn an toàn bằng Optimistic Lock (RowVersion) và nhả tồn kho giữ chỗ về InventoryService.
    /// </summary>
    public class OrderExpirationWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OrderExpirationWorker> _logger;

        public OrderExpirationWorker(IServiceScopeFactory scopeFactory, ILogger<OrderExpirationWorker> logger)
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
                    var repo = scope.ServiceProvider.GetRequiredService<OrderRepository>();
                    var orderService = scope.ServiceProvider.GetRequiredService<OrderAppService>();

                    var expired = await repo.GetExpiredReservedAsync(20);
                    var v17Repo = scope.ServiceProvider.GetService<OrderV17Repository>();
                    var antiAbuse = scope.ServiceProvider.GetService<ERP.BuildingBlocks.Security.AntiAbuseGuardEngine>();
                    if (v17Repo != null)
                    {
                        var expiredWeb = await v17Repo.GetExpiredPendingWebAsync(20);
                        expired.AddRange(expiredWeb);
                    }
                    foreach (var o in expired)
                    {
                        if (stoppingToken.IsCancellationRequested) break;
                        Guid orderId = o.OrderId;
                        string orderNo = o.OrderNo;
                        try
                        {
                            await orderService.CancelAsync(orderId, new CancelOrderRequest
                            {
                                Reason = "Tự động hủy đơn quá hạn thanh toán / xác nhận (OrderExpirationWorker)",
                                Actor = "system-expiration-worker"
                            });
                            if (antiAbuse != null && o is IDictionary<string, object> oDict
                                && oDict.TryGetValue("OrganizationId", out var oOrg) && oOrg is Guid gOrg)
                            {
                                var cust = oDict.TryGetValue("CustomerRef", out var cVal) ? cVal?.ToString() : null;
                                var ipHash = oDict.TryGetValue("ClientIpHash", out var ipVal) ? ipVal?.ToString() : null;
                                await antiAbuse.RecordAbusePenaltyByIpHashAsync(gOrg, ipHash, cust, stoppingToken);
                            }
                            _logger.LogInformation("Auto-cancelled expired order {OrderNo} ({OrderId}).", orderNo, orderId);
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                        {
                            break;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not auto-cancel expired order {OrderNo}.", orderNo);
                        }
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "OrderExpirationWorker tick failed (DB/service unavailable).");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Outbox Relay Worker: đọc batch msg.OutboxMessages (Status='Pending') và phát hành sự kiện (kèm DeadLetter sau 5 lần retry).
    /// </summary>
    public class OutboxRelayWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OutboxRelayWorker> _logger;

        public OutboxRelayWorker(IServiceScopeFactory scopeFactory, ILogger<OutboxRelayWorker> logger)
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
                    var repo = scope.ServiceProvider.GetRequiredService<OrderRepository>();
                    var publisher = scope.ServiceProvider.GetRequiredService<IEventBusPublisher>();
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
                            Guid msgId = (Guid)msg.MessageId;

                            var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                            var mandatoryErrors = new List<string>();

                            // V5.1 + V7.0 Event Bridge: dispatch Idempotent sang CrmService, AccountingService (GL) & PlatformService
                            if (published && eventName == "OrderShipped")
                            {
                                var httpFactory = scope.ServiceProvider.GetService<IHttpClientFactory>();
                                if (httpFactory != null)
                                {
                                    try
                                    {
                                        var accClient = httpFactory.CreateClient("AccountingApi");
                                        using var accContent = new StringContent(payload, Encoding.UTF8, "application/json");
                                        using var accRes = await accClient.PostAsync("/api/accounting/events/order-shipped", accContent, stoppingToken);
                                        if (!accRes.IsSuccessStatusCode)
                                        {
                                            var err = $"AccountingService OrderShipped returned HTTP {(int)accRes.StatusCode}";
                                            _logger.LogError("{Error} for MessageId={MessageId}", err, msgId);
                                            mandatoryErrors.Add(err);
                                        }
                                    }
                                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                                    {
                                        throw;
                                    }
                                    catch (Exception accEx)
                                    {
                                        _logger.LogError(accEx, "AccountingService OrderShipped bridge failed for MessageId={MessageId}", msgId);
                                        mandatoryErrors.Add($"AccountingService OrderShipped failed: {accEx.Message}");
                                    }
                                }
                            }
                            else if (published && eventName == "FnbBomBackflushRequested")
                            {
                                var fnbService = scope.ServiceProvider.GetService<FnbDiningAppService>();
                                if (fnbService != null)
                                {
                                    var (bfOk, bfStatus) = await fnbService.RetryDeferredBomBackflushAsync(payload, stoppingToken);
                                    if (!bfOk)
                                    {
                                        var err = $"Deferred FnbBomBackflushRequested failed: {bfStatus}";
                                        _logger.LogWarning("{Error} for MessageId={MessageId}", err, msgId);
                                        mandatoryErrors.Add(err);
                                    }
                                }
                            }
                            else if (published && (eventName == "SagaReleaseFailed" || eventName == "BuybackReceiveFailed"))
                            {
                                var httpFactory = scope.ServiceProvider.GetService<IHttpClientFactory>();
                                if (httpFactory != null)
                                {
                                    var invClient = httpFactory.CreateClient("InventoryInternalApi");
                                    var targetPath = eventName == "SagaReleaseFailed"
                                        ? "/api/InventoryBalance/release"
                                        : "/api/InventoryBalance/buyback-receive";
                                    using var invContent = new StringContent(payload, Encoding.UTF8, "application/json");
                                    using var invRes = await invClient.PostAsync(targetPath, invContent, stoppingToken);
                                    if (!invRes.IsSuccessStatusCode)
                                        mandatoryErrors.Add($"Compensation {eventName} HTTP {(int)invRes.StatusCode}");
                                }
                            }
                            else if (published && eventName == "AdvancePaymentReceived")
                            {
                                var httpFactory = scope.ServiceProvider.GetService<IHttpClientFactory>();
                                if (httpFactory != null)
                                {
                                    var accClient = httpFactory.CreateClient("AccountingApi");
                                    using var accContent = new StringContent(payload, Encoding.UTF8, "application/json");
                                    using var accRes = await accClient.PostAsync("/api/accounting/events/advance-payment", accContent, stoppingToken);
                                    if (!accRes.IsSuccessStatusCode)
                                        mandatoryErrors.Add($"AccountingService AdvancePayment HTTP {(int)accRes.StatusCode}");
                                }
                            }
                            else if (published && (eventName == "OrderPaid" || eventName == "OrderReturned"))
                            {
                                var httpFactory = scope.ServiceProvider.GetService<IHttpClientFactory>();
                                if (httpFactory != null)
                                {
                                    // 1. CRM Consumer (V17.0: đưa lỗi CRM vào mandatoryErrors để tự retry, không mất điểm Loyalty / công nợ AR im lặng!)
                                    try
                                    {
                                        var crmClient = httpFactory.CreateClient("CrmApi");
                                        var targetPath = eventName == "OrderPaid" ? "/api/events/order-paid" : "/api/events/order-returned";
                                        using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                                        using var crmRes = await crmClient.PostAsync(targetPath, content, stoppingToken);
                                        if (!crmRes.IsSuccessStatusCode)
                                        {
                                            var err = $"CRM Consumer {targetPath} returned HTTP {(int)crmRes.StatusCode}";
                                            _logger.LogWarning("{Error} for MessageId={MessageId}", err, msgId);
                                            mandatoryErrors.Add(err);
                                        }
                                    }
                                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                                    {
                                        throw;
                                    }
                                    catch (Exception crmEx)
                                    {
                                        _logger.LogWarning(crmEx, "CRM Consumer bridge failed for {EventName} MessageId={MessageId}", eventName, msgId);
                                        mandatoryErrors.Add($"CRM {eventName} failed: {crmEx.Message}");
                                    }

                                    // 2. Level 4: Tự động hạch toán Sổ cái kế toán kép (AccountingService :5108) — BẮT BUỘC HTTP 2xx để không mất bút toán GL
                                    try
                                    {
                                        var accClient = httpFactory.CreateClient("AccountingApi");
                                        var accPath = eventName == "OrderPaid" ? "/api/accounting/events/order-paid" : "/api/accounting/events/order-returned";
                                        using var accContent = new StringContent(payload, Encoding.UTF8, "application/json");
                                        using var accRes = await accClient.PostAsync(accPath, accContent, stoppingToken);
                                        if (!accRes.IsSuccessStatusCode)
                                        {
                                            var err = $"AccountingService {accPath} returned HTTP {(int)accRes.StatusCode}";
                                            _logger.LogError("{Error} for MessageId={MessageId}", err, msgId);
                                            mandatoryErrors.Add(err);
                                        }
                                    }
                                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                                    {
                                        throw;
                                    }
                                    catch (Exception accEx)
                                    {
                                        _logger.LogError(accEx, "AccountingService bridge failed for {EventName} MessageId={MessageId}", eventName, msgId);
                                        mandatoryErrors.Add($"AccountingService {eventName} failed: {accEx.Message}");
                                    }

                                    // 3. Level 4: Thông báo Notification Center (PlatformService :5107) — best-effort nhưng luôn log Warning khi lỗi
                                    try
                                    {
                                        var platClient = httpFactory.CreateClient("PlatformApi");
                                        using var doc = System.Text.Json.JsonDocument.Parse(payload);
                                        var root = doc.RootElement;
                                        var orgId = root.ValueKind == System.Text.Json.JsonValueKind.Object
                                            && root.TryGetProperty("organizationId", out var oProp)
                                            && oProp.ValueKind == System.Text.Json.JsonValueKind.String
                                            && Guid.TryParse(oProp.GetString(), out var g)
                                            ? g : Guid.Parse("70000000-0000-0000-0000-000000000001");
                                        var refNo = root.ValueKind == System.Text.Json.JsonValueKind.Object
                                            && root.TryGetProperty("orderNo", out var nProp)
                                            && nProp.ValueKind == System.Text.Json.JsonValueKind.String
                                            ? nProp.GetString() : msgId.ToString("N")[..8];
                                        var ntfPayload = System.Text.Json.JsonSerializer.Serialize(new
                                        {
                                            messageId = msgId,
                                            organizationId = orgId,
                                            channel = "IN_APP",
                                            category = "ORDER",
                                            severity = eventName == "OrderPaid" ? "SUCCESS" : "WARNING",
                                            title = eventName == "OrderPaid" ? $"Đơn hàng {refNo} đã thanh toán & hạch toán GL" : $"Phiếu trả hàng {refNo} đã hoàn kho & thu hồi điểm",
                                            body = $"Sự kiện {eventName} được đồng bộ tự động qua Event Bus (MessageId: {msgId}).",
                                            referenceType = "SALES_ORDER",
                                            referenceNo = refNo
                                        });
                                        using var ntfContent = new StringContent(ntfPayload, Encoding.UTF8, "application/json");
                                        using var ntfRes = await platClient.PostAsync("/api/notifications/events", ntfContent, stoppingToken);
                                        if (!ntfRes.IsSuccessStatusCode)
                                        {
                                            _logger.LogWarning("PlatformService notification bridge returned HTTP {Status} for MessageId={MessageId}", (int)ntfRes.StatusCode, msgId);
                                        }
                                    }
                                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                                    {
                                        throw;
                                    }
                                    catch (Exception ntfEx)
                                    {
                                        _logger.LogWarning(ntfEx, "PlatformService notification bridge failed for MessageId={MessageId}", msgId);
                                    }
                                }
                            }

                            if (!published)
                            {
                                await repo.MarkOutboxProcessedAsync(id, false, "RabbitMQ broker rejected or unreachable.");
                            }
                            else if (mandatoryErrors.Count > 0)
                            {
                                await repo.MarkOutboxProcessedAsync(id, false, string.Join(" | ", mandatoryErrors));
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
                            _logger.LogError(ex, "OutboxRelayWorker failed processing OutboxMessage {Id} ({EventName})", id, eventName);
                            if (id > 0)
                            {
                                try
                                {
                                    await repo.MarkOutboxProcessedAsync(id, false, ex.Message);
                                }
                                catch (Exception markEx)
                                {
                                    _logger.LogError(markEx, "OutboxRelayWorker could not persist retry failure for OutboxMessage {Id}", id);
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
                    _logger.LogError(ex, "OutboxRelayWorker tick failed.");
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
