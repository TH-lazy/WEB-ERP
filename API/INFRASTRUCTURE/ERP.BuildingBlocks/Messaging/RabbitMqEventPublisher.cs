using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// Event Bus Publisher: phát sự kiện Outbox lên RabbitMQ qua giao thức AMQP gốc (RabbitMQ.Client)
/// khi RabbitMq:Enabled=true, hỗ trợ Management HTTP fallback và local no-op khi dev chưa bật broker.
/// </summary>
public interface IEventBusPublisher
{
    Task<bool> PublishAsync(string routingKey, string payloadJson, Guid messageId, CancellationToken ct = default);
}

public sealed class RabbitMqEventPublisher : IEventBusPublisher, IDisposable
{
    private readonly IConfiguration _config;
    private readonly ILogger<RabbitMqEventPublisher> _logger;
    private static readonly HttpClient SharedClient = new() { Timeout = TimeSpan.FromSeconds(3) };
    private readonly object _connLock = new();
    private IConnection? _amqpConnection;

    public RabbitMqEventPublisher(IConfiguration config, ILogger<RabbitMqEventPublisher> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<bool> PublishAsync(string routingKey, string payloadJson, Guid messageId, CancellationToken ct = default)
    {
        var enabled = bool.TryParse(_config["RabbitMq:Enabled"], out var parsedEnabled) && parsedEnabled;
        var exchange = _config["RabbitMq:Exchange"] ?? "erp.events";
        var transport = _config["RabbitMq:Transport"] ?? "Amqp";

        if (!enabled)
        {
            _logger.LogInformation("[EventBus-Local] Published {RoutingKey} (MessageId={MessageId})", routingKey, messageId);
            return true;
        }

        if (string.Equals(transport, "Http", StringComparison.OrdinalIgnoreCase))
        {
            return await PublishViaManagementHttpAsync(exchange, routingKey, payloadJson, messageId, ct);
        }

        return PublishViaAmqp(exchange, routingKey, payloadJson, messageId);
    }

    private bool PublishViaAmqp(string exchange, string routingKey, string payloadJson, Guid messageId)
    {
        try
        {
            var conn = GetOrCreateAmqpConnection();
            using var channel = conn.CreateModel();
            channel.ExchangeDeclare(exchange: exchange, type: ExchangeType.Topic, durable: true, autoDelete: false);

            var props = channel.CreateBasicProperties();
            props.MessageId = messageId.ToString();
            props.ContentType = "application/json";
            props.DeliveryMode = 2; // persistent
            props.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            var body = Encoding.UTF8.GetBytes(payloadJson);
            channel.BasicPublish(exchange: exchange, routingKey: routingKey, mandatory: false, basicProperties: props, body: body);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[RabbitMQ-AMQP] Publish failed for {RoutingKey} (MessageId={MessageId})", routingKey, messageId);
            ResetConnection();
            return false;
        }
    }

    private IConnection GetOrCreateAmqpConnection()
    {
        lock (_connLock)
        {
            if (_amqpConnection != null && _amqpConnection.IsOpen)
            {
                return _amqpConnection;
            }

            var factory = new ConnectionFactory
            {
                HostName = _config["RabbitMq:HostName"] ?? "localhost",
                Port = int.TryParse(_config["RabbitMq:Port"], out var p) && p > 0 ? p : 5672,
                VirtualHost = _config["RabbitMq:VirtualHost"] ?? "/",
                UserName = _config["RabbitMq:Username"] ?? "guest",
                Password = _config["RabbitMq:Password"] ?? "guest",
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
                RequestedConnectionTimeout = TimeSpan.FromSeconds(3)
            };

            _amqpConnection = factory.CreateConnection("erp-elite-publisher");
            return _amqpConnection;
        }
    }

    private void ResetConnection()
    {
        lock (_connLock)
        {
            try { _amqpConnection?.Dispose(); } catch { /* ignore */ }
            _amqpConnection = null;
        }
    }

    private async Task<bool> PublishViaManagementHttpAsync(string exchange, string routingKey, string payloadJson, Guid messageId, CancellationToken ct)
    {
        var mgmtUrl = _config["RabbitMq:ManagementUrl"] ?? "http://localhost:15672";
        var user = _config["RabbitMq:Username"] ?? "guest";
        var pass = _config["RabbitMq:Password"] ?? "guest";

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
                _logger.LogWarning("[RabbitMQ-HTTP] Publish {RoutingKey} returned HTTP {Status}", routingKey, (int)res.StatusCode);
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
            _logger.LogWarning(ex, "[RabbitMQ-HTTP] Publish failed for {RoutingKey} (MessageId={MessageId})", routingKey, messageId);
            return false;
        }
    }

    public void Dispose()
    {
        ResetConnection();
    }
}
