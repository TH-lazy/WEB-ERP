using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ERP.BuildingBlocks.Messaging;
using OrderService.Models;
using OrderService.Repositories;
using OrderService.Services;

namespace OrderService.Workers
{
    public sealed class OutboxMessageRow
    {
        public long OutboxMessageId { get; set; }
        public Guid MessageId { get; set; }
        public string EventName { get; set; } = string.Empty;
        public string Payload { get; set; } = "{}";
        public int RetryCount { get; set; }
    }

    public sealed record OutboxDispatchResult(bool Success, string? ErrorMessage = null);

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
                    var lockProvider = scope.ServiceProvider.GetService<ERP.BuildingBlocks.Caching.IDistributedLockProvider>();
                    await using var lease = lockProvider != null
                        ? await lockProvider.TryAcquireAsync("lock:worker:order-expiration", TimeSpan.FromSeconds(55), stoppingToken)
                        : null;
                    if (lockProvider != null && lease == null)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
                        continue;
                    }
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
    /// Fail-strict: mọi sự kiện chưa được đăng ký hoặc downstream trả lỗi 4xx/5xx đều trả Success=false để retry/DLQ, không bao giờ nuốt im.
    /// </summary>
    public class OutboxRelayWorker : BackgroundService
    {
        public const int MaxRetryCount = 5;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OutboxRelayWorker> _logger;

        public OutboxRelayWorker(IServiceScopeFactory scopeFactory, ILogger<OutboxRelayWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        public static bool ShouldDeadLetter(int retryCount) => retryCount >= MaxRetryCount;

        private static string EnsureMessageIdInPayload(string payloadJson, Guid messageId)
        {
            try
            {
                var node = JsonNode.Parse(string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson) as JsonObject;
                if (node == null) return payloadJson;
                if (!node.ContainsKey("messageId") || string.IsNullOrWhiteSpace(node["messageId"]?.ToString()))
                {
                    node["messageId"] = messageId.ToString();
                }
                return node.ToJsonString();
            }
            catch
            {
                return payloadJson;
            }
        }

        private static async Task<string?> PostIdempotentJsonAsync(
            HttpClient client,
            string targetPath,
            string payloadJson,
            Guid messageId,
            CancellationToken ct)
        {
            var body = EnsureMessageIdInPayload(payloadJson, messageId);
            using var req = new HttpRequestMessage(HttpMethod.Post, targetPath)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            };
            req.Headers.TryAddWithoutValidation("X-Idempotency-Key", messageId.ToString());
            using var res = await client.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                return $"{targetPath} returned HTTP {(int)res.StatusCode}";
            }
            return null;
        }

        public static async Task<OutboxDispatchResult> DispatchEventAsync(
            OutboxMessageRow msg,
            IEventBusPublisher publisher,
            IHttpClientFactory? httpFactory,
            FnbDiningAppService? fnbService,
            ILogger? logger,
            CancellationToken stoppingToken)
        {
            var eventName = string.IsNullOrWhiteSpace(msg.EventName) ? "Unknown" : msg.EventName.Trim();
            var payload = string.IsNullOrWhiteSpace(msg.Payload) ? "{}" : msg.Payload;
            var msgId = msg.MessageId == Guid.Empty ? Guid.NewGuid() : msg.MessageId;

            var mandatoryErrors = new List<string>();

            switch (eventName)
            {
                case "InventoryReleaseRetry":
                case "SagaReleaseFailed":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (httpFactory == null) return new OutboxDispatchResult(false, "IHttpClientFactory unavailable for InventoryReleaseRetry.");
                    var invClient = httpFactory.CreateClient("InventoryInternalApi");
                    var err = await PostIdempotentJsonAsync(invClient, "/api/InventoryBalance/release", payload, msgId, stoppingToken);
                    if (err != null) mandatoryErrors.Add($"Compensation {eventName}: {err}");
                    break;
                }

                case "SagaRestockFailed":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (httpFactory == null) return new OutboxDispatchResult(false, "IHttpClientFactory unavailable for SagaRestockFailed.");
                    var invClient = httpFactory.CreateClient("InventoryInternalApi");
                    var err = await PostIdempotentJsonAsync(invClient, "/api/InventoryBalance/restock", payload, msgId, stoppingToken);
                    if (err != null) mandatoryErrors.Add($"Compensation {eventName}: {err}");
                    break;
                }

                case "PosAutoIssueFailed":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (httpFactory == null) return new OutboxDispatchResult(false, "IHttpClientFactory unavailable for PosAutoIssueFailed.");
                    var invClient = httpFactory.CreateClient("InventoryInternalApi");
                    var err = await PostIdempotentJsonAsync(invClient, "/api/InventoryBalance/issue", payload, msgId, stoppingToken);
                    if (err != null) mandatoryErrors.Add($"Compensation {eventName}: {err}");
                    break;
                }

                case "BuybackReceiveFailed":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (httpFactory == null) return new OutboxDispatchResult(false, "IHttpClientFactory unavailable for BuybackReceiveFailed.");
                    var invClient = httpFactory.CreateClient("InventoryInternalApi");
                    var err = await PostIdempotentJsonAsync(invClient, "/api/InventoryBalance/buyback-receive", payload, msgId, stoppingToken);
                    if (err != null) mandatoryErrors.Add($"Compensation {eventName}: {err}");
                    break;
                }

                case "OrderShipped":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (httpFactory != null)
                    {
                        try
                        {
                            var accClient = httpFactory.CreateClient("AccountingApi");
                            var err = await PostIdempotentJsonAsync(accClient, "/api/accounting/events/order-shipped", payload, msgId, stoppingToken);
                            if (err != null)
                            {
                                logger?.LogError("AccountingService OrderShipped failed: {Error} for MessageId={MessageId}", err, msgId);
                                mandatoryErrors.Add($"AccountingService OrderShipped: {err}");
                            }
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                        catch (Exception accEx)
                        {
                            logger?.LogError(accEx, "AccountingService OrderShipped bridge failed for MessageId={MessageId}", msgId);
                            mandatoryErrors.Add($"AccountingService OrderShipped failed: {accEx.Message}");
                        }
                    }
                    break;
                }

                case "FnbBomBackflushRequested":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (fnbService != null)
                    {
                        var (bfOk, bfStatus) = await fnbService.RetryDeferredBomBackflushAsync(payload, stoppingToken);
                        if (!bfOk)
                        {
                            var err = $"Deferred FnbBomBackflushRequested failed: {bfStatus}";
                            logger?.LogWarning("{Error} for MessageId={MessageId}", err, msgId);
                            mandatoryErrors.Add(err);
                        }
                    }
                    break;
                }

                case "AdvancePaymentReceived":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (httpFactory != null)
                    {
                        var accClient = httpFactory.CreateClient("AccountingApi");
                        var err = await PostIdempotentJsonAsync(accClient, "/api/accounting/events/advance-payment", payload, msgId, stoppingToken);
                        if (err != null) mandatoryErrors.Add($"AccountingService AdvancePayment: {err}");
                    }
                    break;
                }

                case "OrderPaid":
                case "OrderReturned":
                {
                    var published = await publisher.PublishAsync(eventName, payload, msgId, stoppingToken);
                    if (!published) return new OutboxDispatchResult(false, "RabbitMQ broker rejected or unreachable.");
                    if (httpFactory != null)
                    {
                        try
                        {
                            var crmClient = httpFactory.CreateClient("CrmApi");
                            var targetPath = eventName == "OrderPaid" ? "/api/events/order-paid" : "/api/events/order-returned";
                            var err = await PostIdempotentJsonAsync(crmClient, targetPath, payload, msgId, stoppingToken);
                            if (err != null)
                            {
                                logger?.LogWarning("CRM Consumer {Error} for MessageId={MessageId}", err, msgId);
                                mandatoryErrors.Add($"CRM {eventName}: {err}");
                            }
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                        catch (Exception crmEx)
                        {
                            logger?.LogWarning(crmEx, "CRM Consumer bridge failed for {EventName} MessageId={MessageId}", eventName, msgId);
                            mandatoryErrors.Add($"CRM {eventName} failed: {crmEx.Message}");
                        }

                        try
                        {
                            var accClient = httpFactory.CreateClient("AccountingApi");
                            var accPath = eventName == "OrderPaid" ? "/api/accounting/events/order-paid" : "/api/accounting/events/order-returned";
                            var err = await PostIdempotentJsonAsync(accClient, accPath, payload, msgId, stoppingToken);
                            if (err != null)
                            {
                                logger?.LogError("AccountingService {Error} for MessageId={MessageId}", err, msgId);
                                mandatoryErrors.Add($"AccountingService {eventName}: {err}");
                            }
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                        catch (Exception accEx)
                        {
                            logger?.LogError(accEx, "AccountingService bridge failed for {EventName} MessageId={MessageId}", eventName, msgId);
                            mandatoryErrors.Add($"AccountingService {eventName} failed: {accEx.Message}");
                        }

                        try
                        {
                            var platClient = httpFactory.CreateClient("PlatformApi");
                            using var doc = JsonDocument.Parse(payload);
                            var root = doc.RootElement;
                            var orgId = root.ValueKind == JsonValueKind.Object
                                && root.TryGetProperty("organizationId", out var oProp)
                                && oProp.ValueKind == JsonValueKind.String
                                && Guid.TryParse(oProp.GetString(), out var g)
                                ? g : Guid.Parse("70000000-0000-0000-0000-000000000001");
                            var refNo = root.ValueKind == JsonValueKind.Object
                                && root.TryGetProperty("orderNo", out var nProp)
                                && nProp.ValueKind == JsonValueKind.String
                                ? nProp.GetString() : msgId.ToString("N")[..8];
                            var ntfPayload = JsonSerializer.Serialize(new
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
                                logger?.LogWarning("PlatformService notification bridge returned HTTP {Status} for MessageId={MessageId}", (int)ntfRes.StatusCode, msgId);
                            }
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                        catch (Exception ntfEx)
                        {
                            logger?.LogWarning(ntfEx, "PlatformService notification bridge failed for MessageId={MessageId}", msgId);
                        }
                    }
                    break;
                }

                default:
                {
                    var unknownErr = $"Unknown outbox event type '{eventName}' (MessageId={msgId}) — refusing to mark processed.";
                    logger?.LogError("{Error}", unknownErr);
                    return new OutboxDispatchResult(false, unknownErr);
                }
            }

            if (mandatoryErrors.Count > 0)
            {
                return new OutboxDispatchResult(false, string.Join(" | ", mandatoryErrors));
            }

            return new OutboxDispatchResult(true, null);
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
                        ? await lockProvider.TryAcquireAsync("lock:worker:order-outbox", TimeSpan.FromSeconds(25), stoppingToken)
                        : null;
                    if (lockProvider != null && lease == null)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                        continue;
                    }
                    var repo = scope.ServiceProvider.GetRequiredService<OrderRepository>();
                    var publisher = scope.ServiceProvider.GetRequiredService<IEventBusPublisher>();
                    var httpFactory = scope.ServiceProvider.GetService<IHttpClientFactory>();
                    var fnbService = scope.ServiceProvider.GetService<FnbDiningAppService>();
                    var pending = await repo.GetPendingOutboxAsync(50);

                    foreach (var rawMsg in pending)
                    {
                        if (stoppingToken.IsCancellationRequested) break;
                        long id = 0;
                        string eventName = "Unknown";
                        try
                        {
                            id = rawMsg.OutboxMessageId;
                            eventName = rawMsg.EventName?.ToString() ?? "Unknown";
                            var row = new OutboxMessageRow
                            {
                                OutboxMessageId = id,
                                MessageId = (Guid)rawMsg.MessageId,
                                EventName = eventName,
                                Payload = rawMsg.Payload?.ToString() ?? "{}",
                                RetryCount = rawMsg is IDictionary<string, object> dict && dict.TryGetValue("RetryCount", out var rc) && rc != null ? Convert.ToInt32(rc) : 0
                            };

                            var result = await DispatchEventAsync(row, publisher, httpFactory, fnbService, _logger, stoppingToken);
                            await repo.MarkOutboxProcessedAsync(id, result.Success, result.ErrorMessage);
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

    /// <summary>
    /// V20.0 (DEF-V20-007): Background worker định kỳ (mỗi 24 giờ) chuyển các bản ghi OutboxMessages
    /// đã xử lý quá 90 ngày sang bảng phân vùng msg.OutboxMessagesArchive (ps_ErpYearlyDate).
    /// </summary>
    public sealed class OutboxArchiveWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OutboxArchiveWorker> _logger;

        public OutboxArchiveWorker(IServiceScopeFactory scopeFactory, ILogger<OutboxArchiveWorker> logger)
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
                    var lockProvider = scope.ServiceProvider.GetService<ERP.BuildingBlocks.Caching.IDistributedLockProvider>();
                    await using var lease = lockProvider != null
                        ? await lockProvider.TryAcquireAsync("lock:worker:order-outbox-archive", TimeSpan.FromMinutes(5), stoppingToken)
                        : null;
                    if (lockProvider == null || lease != null)
                    {
                        var repo = scope.ServiceProvider.GetRequiredService<OrderRepository>();
                        var archived = await repo.ArchiveProcessedOutboxAsync(retentionDays: 90, batchSize: 1000);
                        if (archived > 0)
                            _logger.LogInformation("OutboxArchiveWorker archived {Count} processed outbox messages.", archived);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { _logger.LogDebug(ex, "OutboxArchiveWorker tick skipped."); }

                try { await Task.Delay(TimeSpan.FromHours(24), stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }
    }
}
