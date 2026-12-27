using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// V17.2 AMQP Consumer Base: nền tảng tiêu thụ sự kiện RabbitMQ topic exchange bằng giao thức AMQP thật
/// (manual Ack/Nack + PrefetchCount + Dead-Letter Queue routing). Tự động nghỉ khi RabbitMq:Enabled=false.
/// </summary>
public abstract class AmqpEventBusConsumerBase : BackgroundService
{
    private readonly IConfiguration _config;
    private readonly ILogger _logger;
    private IConnection? _connection;
    private IModel? _channel;

    protected AmqpEventBusConsumerBase(IConfiguration config, ILogger logger)
    {
        _config = config;
        _logger = logger;
    }

    protected abstract string QueueName { get; }
    protected abstract IReadOnlyList<string> RoutingKeys { get; }
    protected virtual ushort PrefetchCount => 16;

    protected abstract Task<bool> HandleMessageAsync(string routingKey, Guid messageId, string payloadJson, CancellationToken ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = bool.TryParse(_config["RabbitMq:Enabled"], out var parsed) && parsed;
        if (!enabled)
        {
            _logger.LogInformation("[AMQP-Consumer] RabbitMq:Enabled=false, consumer {Queue} is standing by.", QueueName);
            return;
        }

        var exchange = _config["RabbitMq:Exchange"] ?? "erp.events";
        var dlxExchange = $"{exchange}.dlx";

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = _config["RabbitMq:HostName"] ?? "localhost",
                    Port = int.TryParse(_config["RabbitMq:Port"], out var p) && p > 0 ? p : 5672,
                    VirtualHost = _config["RabbitMq:VirtualHost"] ?? "/",
                    UserName = _config["RabbitMq:Username"] ?? "guest",
                    Password = _config["RabbitMq:Password"] ?? "guest",
                    DispatchConsumersAsync = true,
                    AutomaticRecoveryEnabled = true
                };

                _connection = factory.CreateConnection($"erp-consumer-{QueueName}");
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true, autoDelete: false);
                _channel.ExchangeDeclare(dlxExchange, ExchangeType.Fanout, durable: true, autoDelete: false);

                var dlqName = $"{QueueName}.dlq";
                _channel.QueueDeclare(dlqName, durable: true, exclusive: false, autoDelete: false);
                _channel.QueueBind(dlqName, dlxExchange, string.Empty);

                var args = new Dictionary<string, object>
                {
                    ["x-dead-letter-exchange"] = dlxExchange
                };
                _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false, arguments: args);
                foreach (var rk in RoutingKeys)
                {
                    _channel.QueueBind(QueueName, exchange, rk);
                }
                _channel.BasicQos(0, PrefetchCount, global: false);

                var consumer = new AsyncEventingBasicConsumer(_channel);
                consumer.Received += async (_, ea) =>
                {
                    var payload = Encoding.UTF8.GetString(ea.Body.ToArray());
                    var messageId = Guid.TryParse(ea.BasicProperties?.MessageId, out var mid) ? mid : Guid.NewGuid();
                    try
                    {
                        var ok = await HandleMessageAsync(ea.RoutingKey, messageId, payload, stoppingToken);
                        if (ok)
                        {
                            _channel?.BasicAck(ea.DeliveryTag, multiple: false);
                        }
                        else
                        {
                            _channel?.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "[AMQP-Consumer] Error handling {RoutingKey} (MessageId={MessageId}) on {Queue}", ea.RoutingKey, messageId, QueueName);
                        _channel?.BasicNack(ea.DeliveryTag, multiple: false, requeue: false);
                    }
                };

                _channel.BasicConsume(queue: QueueName, autoAck: false, consumer: consumer);
                _logger.LogInformation("[AMQP-Consumer] Listening on queue {Queue} ({Keys})", QueueName, string.Join(", ", RoutingKeys));

                await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[AMQP-Consumer] Connection failed for {Queue}; retrying in 15s.", QueueName);
                Cleanup();
                try { await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken); }
                catch (OperationCanceledException) { break; }
            }
        }

        Cleanup();
    }

    private void Cleanup()
    {
        try { _channel?.Dispose(); } catch { /* ignore */ }
        try { _connection?.Dispose(); } catch { /* ignore */ }
        _channel = null;
        _connection = null;
    }

    public override void Dispose()
    {
        Cleanup();
        base.Dispose();
    }
}
