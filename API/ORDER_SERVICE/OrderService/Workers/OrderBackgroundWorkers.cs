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
                    foreach (var o in expired)
                    {
                        Guid orderId = o.OrderId;
                        string orderNo = o.OrderNo;
                        try
                        {
                            await orderService.CancelAsync(orderId, new CancelOrderRequest
                            {
                                Reason = "Tự động hủy đơn quá hạn thanh toán (OrderExpirationWorker)",
                                Actor = "system-expiration-worker"
                            });
                            _logger.LogInformation("Auto-cancelled expired order {OrderNo} ({OrderId}).", orderNo, orderId);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not auto-cancel expired order {OrderNo}.", orderNo);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "OrderExpirationWorker skipped tick (DB/service unavailable).");
                }

                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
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
                        long id = msg.OutboxMessageId;
                        string eventName = msg.EventName;
                        string payload = msg.Payload?.ToString() ?? "{}";
                        Guid msgId = (Guid)msg.MessageId;
                        try
                        {
                            var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);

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
                                        await accClient.PostAsync("/api/accounting/events/order-shipped", accContent, stoppingToken);
                                    }
                                    catch (Exception accEx)
                                    {
                                        _logger.LogDebug(accEx, "AccountingService OrderShipped bridge skipped for MessageId={MessageId}", msgId);
                                    }
                                }
                            }
                            else if (published && (eventName == "OrderPaid" || eventName == "OrderReturned"))
                            {
                                var httpFactory = scope.ServiceProvider.GetService<IHttpClientFactory>();
                                if (httpFactory != null)
                                {
                                    var crmClient = httpFactory.CreateClient("CrmApi");
                                    var targetPath = eventName == "OrderPaid" ? "/api/events/order-paid" : "/api/events/order-returned";
                                    using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                                    var crmRes = await crmClient.PostAsync(targetPath, content, stoppingToken);
                                    if (!crmRes.IsSuccessStatusCode)
                                    {
                                        _logger.LogWarning("CRM Consumer {Target} returned HTTP {Status} for MessageId={MessageId}", targetPath, (int)crmRes.StatusCode, msgId);
                                    }

                                    // Level 4: Tự động hạch toán Sổ cái kế toán kép (AccountingService :5108)
                                    try
                                    {
                                        var accClient = httpFactory.CreateClient("AccountingApi");
                                        var accPath = eventName == "OrderPaid" ? "/api/accounting/events/order-paid" : "/api/accounting/events/order-returned";
                                        using var accContent = new StringContent(payload, Encoding.UTF8, "application/json");
                                        await accClient.PostAsync(accPath, accContent, stoppingToken);
                                    }
                                    catch (Exception accEx)
                                    {
                                        _logger.LogDebug(accEx, "AccountingService optional bridge skipped for MessageId={MessageId}", msgId);
                                    }

                                    // Level 4: Tự động gửi thông báo tới Notification Center (PlatformService :5107)
                                    try
                                    {
                                        var platClient = httpFactory.CreateClient("PlatformApi");
                                        using var doc = System.Text.Json.JsonDocument.Parse(payload);
                                        var root = doc.RootElement;
                                        var orgId = root.TryGetProperty("organizationId", out var oProp) && Guid.TryParse(oProp.GetString(), out var g)
                                            ? g : Guid.Parse("70000000-0000-0000-0000-000000000001");
                                        var refNo = root.TryGetProperty("orderNo", out var nProp) ? nProp.GetString() : msgId.ToString("N")[..8];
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
                                        await platClient.PostAsync("/api/notifications/events", ntfContent, stoppingToken);
                                    }
                                    catch (Exception ntfEx)
                                    {
                                        _logger.LogDebug(ntfEx, "PlatformService notification bridge skipped for MessageId={MessageId}", msgId);
                                    }
                                }
                            }

                            if (published)
                            {
                                await repo.MarkOutboxProcessedAsync(id, true, null);
                            }
                            else
                            {
                                await repo.MarkOutboxProcessedAsync(id, false, "RabbitMQ broker rejected or unreachable.");
                            }
                        }
                        catch (Exception ex)
                        {
                            await repo.MarkOutboxProcessedAsync(id, false, ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "OutboxRelayWorker skipped tick.");
                }

                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
            }
        }
    }
}
