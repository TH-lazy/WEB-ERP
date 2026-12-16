using System.Text.Json;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Messaging;
using IdentityService.Repositories;

namespace IdentityService.Workers
{
    /// <summary>
    /// Identity Outbox Relay Worker (TASK-009): đọc Shop_IdentityDb.msg.OutboxMessages,
    /// phát sự kiện RolePermissionsChanged & UserSessionRevoked lên RabbitMQ và đồng bộ xóa/cập nhật HybridCache (SLA < 5s).
    /// </summary>
    public class IdentityOutboxWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<IdentityOutboxWorker> _logger;

        public IdentityOutboxWorker(IServiceScopeFactory scopeFactory, ILogger<IdentityOutboxWorker> logger)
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
                        ? await lockProvider.TryAcquireAsync("lock:worker:identity-outbox", TimeSpan.FromSeconds(25), stoppingToken)
                        : null;
                    if (lockProvider != null && lease == null)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                        continue;
                    }
                    var repo = scope.ServiceProvider.GetRequiredService<AuthRepository>();
                    var publisher = scope.ServiceProvider.GetRequiredService<IEventBusPublisher>();
                    var cache = scope.ServiceProvider.GetRequiredService<IAppCacheService>();

                    var pending = await repo.GetPendingOutboxAsync(50);
                    foreach (var row in pending)
                    {
                        if (stoppingToken.IsCancellationRequested) break;
                        Guid outboxId = Guid.Empty;
                        string eventType = "IdentityEvent";

                        try
                        {
                            outboxId = (Guid)row.OutboxId;
                            eventType = row.EventType?.ToString() ?? "IdentityEvent";
                            string payload = row.PayloadJson?.ToString() ?? "{}";

                            // Đồng bộ khóa thu hồi phiên / xóa cache quyền an toàn trước khi đánh dấu publish (tránh duplicate publish khi JSON hỏng)
                            if (eventType is "UserSessionRevoked" or "RolePermissionsChanged")
                            {
                                try
                                {
                                    using var doc = JsonDocument.Parse(payload);
                                    if (doc.RootElement.ValueKind == JsonValueKind.Object)
                                    {
                                        if (eventType == "UserSessionRevoked"
                                            && doc.RootElement.TryGetProperty("sessionId", out var sidProp)
                                            && sidProp.ValueKind == JsonValueKind.String
                                            && !string.IsNullOrWhiteSpace(sidProp.GetString()))
                                        {
                                            await cache.SetAsync($"iam:revoked_sid:{sidProp.GetString()}", true, TimeSpan.FromMinutes(30));
                                        }
                                        else if (eventType == "RolePermissionsChanged"
                                            && doc.RootElement.TryGetProperty("userId", out var uProp)
                                            && uProp.ValueKind == JsonValueKind.String
                                            && Guid.TryParse(uProp.GetString(), out var uid))
                                        {
                                            await cache.RemoveAsync($"iam:perm:{uid:N}");
                                        }
                                    }
                                }
                                catch (JsonException jex)
                                {
                                    _logger.LogWarning(jex, "IdentityOutboxWorker malformed JSON payload for OutboxId={OutboxId} ({EventType})", outboxId, eventType);
                                }
                            }

                            var ok = await publisher.PublishAsync(eventType, payload, outboxId, stoppingToken);
                            await repo.MarkOutboxProcessedAsync(outboxId, ok);
                        }
                        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                        {
                            break;
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "IdentityOutboxWorker failed processing OutboxId={OutboxId} ({EventType})", outboxId, eventType);
                            if (outboxId != Guid.Empty)
                            {
                                try
                                {
                                    await repo.MarkOutboxProcessedAsync(outboxId, false);
                                }
                                catch (Exception markEx)
                                {
                                    _logger.LogError(markEx, "IdentityOutboxWorker could not mark failure for OutboxId={OutboxId}", outboxId);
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
                    _logger.LogError(ex, "IdentityOutboxWorker tick failed.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }
}
