using System.Net;
using System.Text;
using ERP.BuildingBlocks.Messaging;
using OrderService.Workers;
using Xunit;

namespace ERP.UnitTests;

public class OutboxRelayCompensationTests
{
    private sealed class StubPublisher : IEventBusPublisher
    {
        public bool ReturnValue { get; set; } = true;
        public List<(string RoutingKey, string Payload, Guid MessageId)> Published { get; } = new();

        public Task<bool> PublishAsync(string routingKey, string payloadJson, Guid messageId, CancellationToken ct = default)
        {
            Published.Add((routingKey, payloadJson, messageId));
            return Task.FromResult(ReturnValue);
        }
    }

    private sealed class RecordingHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
        public List<(HttpMethod Method, string Path, string Body, string? IdempotencyHeader)> Calls { get; } = new();

        public RecordingHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
            => _responder = responder;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content != null ? await request.Content.ReadAsStringAsync(cancellationToken) : string.Empty;
            var idemp = request.Headers.TryGetValues("X-Idempotency-Key", out var vals) ? vals.FirstOrDefault() : null;
            Calls.Add((request.Method, request.RequestUri?.AbsolutePath ?? string.Empty, body, idemp));
            return _responder(request);
        }
    }

    private sealed class StubHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;
        public StubHttpClientFactory(HttpMessageHandler handler) => _handler = handler;

        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false)
        {
            BaseAddress = new Uri("http://localhost:5165")
        };
    }

    [Fact]
    public async Task Dispatch_InventoryReleaseRetry_CallsInventoryReleaseEndpoint_AndFailsStrictOn5xx()
    {
        var publisher = new StubPublisher();
        var msgId = Guid.NewGuid();
        var msg = new OutboxMessageRow
        {
            OutboxMessageId = 101,
            MessageId = msgId,
            EventName = "InventoryReleaseRetry",
            Payload = "{\"warehouseRef\":\"WH-01\",\"qty\":2}",
            RetryCount = 0
        };

        var okHandler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var okResult = await OutboxRelayWorker.DispatchEventAsync(msg, publisher, new StubHttpClientFactory(okHandler), null, null, CancellationToken.None);

        Assert.True(okResult.Success);
        Assert.Single(okHandler.Calls);
        Assert.Equal("/api/InventoryBalance/release", okHandler.Calls[0].Path);
        Assert.Equal(msgId.ToString(), okHandler.Calls[0].IdempotencyHeader);

        var failHandler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var failResult = await OutboxRelayWorker.DispatchEventAsync(msg, publisher, new StubHttpClientFactory(failHandler), null, null, CancellationToken.None);

        Assert.False(failResult.Success);
        Assert.Contains("500", failResult.ErrorMessage ?? string.Empty);
    }

    [Fact]
    public async Task Dispatch_SagaRestockFailed_CallsInventoryReturnRestock_AndDeadLettersAfter5Retries()
    {
        var publisher = new StubPublisher();
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        var factory = new StubHttpClientFactory(handler);

        var retryCount = 0;
        var deadLettered = false;
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var msg = new OutboxMessageRow
            {
                OutboxMessageId = 102,
                MessageId = Guid.NewGuid(),
                EventName = "SagaRestockFailed",
                Payload = "{\"warehouseRef\":\"WH-01\",\"qty\":3,\"restockType\":\"SELLABLE\"}",
                RetryCount = retryCount
            };

            var res = await OutboxRelayWorker.DispatchEventAsync(msg, publisher, factory, null, null, CancellationToken.None);
            Assert.False(res.Success);
            retryCount++;
            if (OutboxRelayWorker.ShouldDeadLetter(retryCount))
            {
                deadLettered = true;
            }
        }

        Assert.Equal(5, handler.Calls.Count);
        Assert.All(handler.Calls, c => Assert.Equal("/api/InventoryBalance/restock", c.Path));
        Assert.True(deadLettered);
    }

    [Fact]
    public async Task Dispatch_PosAutoIssueFailed_CallsInventoryIssue_WithIdempotencyMessageId()
    {
        var publisher = new StubPublisher();
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var msgId = Guid.NewGuid();
        var msg = new OutboxMessageRow
        {
            OutboxMessageId = 103,
            MessageId = msgId,
            EventName = "PosAutoIssueFailed",
            Payload = "{\"warehouseRef\":\"WH-01\",\"qty\":1}",
            RetryCount = 0
        };

        var result = await OutboxRelayWorker.DispatchEventAsync(msg, publisher, new StubHttpClientFactory(handler), null, null, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Single(handler.Calls);
        Assert.Equal("/api/InventoryBalance/issue", handler.Calls[0].Path);
        Assert.Equal(msgId.ToString(), handler.Calls[0].IdempotencyHeader);
        Assert.Contains(msgId.ToString(), handler.Calls[0].Body);
    }

    [Fact]
    public async Task Dispatch_UnknownEventType_ReturnsFalse_NeverSilentlyMarksProcessed()
    {
        var publisher = new StubPublisher();
        var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        var msg = new OutboxMessageRow
        {
            OutboxMessageId = 104,
            MessageId = Guid.NewGuid(),
            EventName = "SomeUnregisteredFutureEvent",
            Payload = "{}",
            RetryCount = 0
        };

        var result = await OutboxRelayWorker.DispatchEventAsync(msg, publisher, new StubHttpClientFactory(handler), null, null, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("Unknown", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(handler.Calls);
    }
}
