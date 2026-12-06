using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// V4.3 Event Bus Publisher: phát sự kiện Outbox thật lên RabbitMQ (Management HTTP API)
/// khi cấu hình RabbitMq:Enabled=true, đồng thời hỗ trợ graceful fallback khi chạy dev không có broker.
/// </summary>
public interface IEventBusPublisher
{
    Task<bool> PublishAsync(string routingKey, string payloadJson, Guid messageId, CancellationToken ct = default);
}

public sealed class RabbitMqEventPublisher : IEventBusPublisher
{
    private readonly IConfiguration _config;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private static readonly HttpClient SharedClient = new() { Timeout = TimeSpan.FromSeconds(3) };

    public RabbitMqEventPublisher(IConfiguration config, ILogger<RabbitMqEventPublisher> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<bool> PublishAsync(string routingKey, string payloadJson, Guid messageId, CancellationToken ct = default)
    {
        var enabled = bool.TryParse(_config["RabbitMq:Enabled"], out var parsedEnabled) && parsedEnabled;
        var mgmtUrl = _config["RabbitMq:ManagementUrl"] ?? "http://localhost:15672";
        var user = _config["RabbitMq:Username"] ?? "guest";
        var pass = _config["RabbitMq:Password"] ?? "guest";
        var exchange = _config["RabbitMq:Exchange"] ?? "amq.topic";

        if (!enabled)
        {
            _logger.LogInformation("[EventBus-Local] Published {RoutingKey} (MessageId={MessageId})", routingKey, messageId);
            return true;
        }

        try
        {
            var url = $"{mgmtUrl.TrimEnd('/')}/api/exchanges/%2F/{Uri.EscapeDataString(exchange)}/publish";
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            var creds = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{user}:{pass}"));
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", creds);

            var envelope = new
            {
                properties = new { message_id = messageId.ToString(), content_type = "application/json", delivery_mode = 2 },
                routing_key = routingKey,
                payload = payloadJson,
                payload_encoding = "string"
            };
            req.Content = new StringContent(JsonSerializer.Serialize(envelope), Encoding.UTF8, "application/json");

            using var res = await SharedClient.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                _logger.LogWarning("[RabbitMQ] Publish {RoutingKey} returned HTTP {Status}", routingKey, (int)res.StatusCode);
                return false;
            }
            return true;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[RabbitMQ] Publish failed for {RoutingKey} (MessageId={MessageId})", routingKey, messageId);
            return false;
        }
    }
}
