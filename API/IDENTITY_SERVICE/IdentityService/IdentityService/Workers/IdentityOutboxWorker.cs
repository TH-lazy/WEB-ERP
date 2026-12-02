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
                    var repo = scope.ServiceProvider.GetRequiredService<AuthRepository>();
                    var publisher = scope.ServiceProvider.GetRequiredService<IEventBusPublisher>();
                    var cache = scope.ServiceProvider.GetRequiredService<IAppCacheService>();

                    var pending = await repo.GetPendingOutboxAsync(50);
                    foreach (var row in pending)
                    {
                        Guid outboxId = (Guid)row.OutboxId;
                        string eventType = row.EventType?.ToString() ?? "IdentityEvent";
                        string payload = row.PayloadJson?.ToString() ?? "{}";

                        try
                        {
                            var ok = await publisher.PublishAsync(eventType, payload, outboxId, stoppingToken);

                            // Đồng bộ khóa thu hồi phiên / xóa cache quyền tức thời
                            if (eventType == "UserSessionRevoked")
                            {
                                using var doc = JsonDocument.Parse(payload);
                                if (doc.RootElement.TryGetProperty("sessionId", out var sidProp) && !string.IsNullOrWhiteSpace(sidProp.GetString()))
                                {
                                    await cache.SetAsync($"iam:revoked_sid:{sidProp.GetString()}", true, TimeSpan.FromMinutes(30));
                                }
                            }
                            else if (eventType == "RolePermissionsChanged")
                            {
                                using var doc = JsonDocument.Parse(payload);
                                if (doc.RootElement.TryGetProperty("userId", out var uProp) && Guid.TryParse(uProp.GetString(), out var uid))
                                {
                                    await cache.RemoveAsync($"iam:perm:{uid:N}");
                                }
                            }

                            await repo.MarkOutboxProcessedAsync(outboxId, ok);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogDebug(ex, "IdentityOutboxWorker retry OutboxId={OutboxId}", outboxId);
                            await repo.MarkOutboxProcessedAsync(outboxId, false);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "IdentityOutboxWorker skipped tick.");
                }

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
