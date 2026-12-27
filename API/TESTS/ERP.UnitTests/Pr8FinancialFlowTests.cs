using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using ERP.BuildingBlocks.Exceptions;
using OrderService.Services;
using PurchaseService.Workers;
using Xunit;

namespace ERP.UnitTests;

public sealed class Pr8FinancialFlowTests
{
    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(503)]
    public async Task CreditCheck_RejectsUnavailableCrmBeforeOrderCanReserveStock(int status)
    {
        using var handler = new ResponseHandler(_ => new HttpResponseMessage((HttpStatusCode)status));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://crm.test") };
        var service = new OrderAppService(null!, new ClientFactory(client));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => InvokeCreditCheck(service));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"data\":{}}")]
    [InlineData("{\"data\":[]}")]
    [InlineData("{\"data\":{\"creditLimit\":1000,\"openDebt\":0}}")]
    [InlineData("invalid json")]
    public async Task CreditCheck_RejectsIncompletePayloadInsteadOfAssumingUnlimitedCredit(string json)
    {
        using var handler = new ResponseHandler(_ => JsonResponse(json));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://crm.test") };
        var service = new OrderAppService(null!, new ClientFactory(client));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => InvokeCreditCheck(service));
    }

    [Fact]
    public async Task CreditCheck_AcceptsVerifiedExposureBelowLimit()
    {
        using var handler = new ResponseHandler(_ => JsonResponse(
            "{\"data\":{\"creditLimit\":1000000,\"openDebt\":100000,\"isCreditFrozen\":false}}"));
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://crm.test") };
        await InvokeCreditCheck(new OrderAppService(null!, new ClientFactory(client)));
    }

    [Fact]
    public async Task LandedCostRelay_RetryKeepsPerLineMessageIdsAndReceiptScope()
    {
        var sent = new List<JsonElement>();
        var accountingCalls = 0;
        using var handler = new ResponseHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.Contains("apply-landed-cost", StringComparison.Ordinal))
            {
                using var document = JsonDocument.Parse(request.Content!.ReadAsStringAsync().GetAwaiter().GetResult());
                sent.Add(document.RootElement.Clone());
                return new HttpResponseMessage(HttpStatusCode.OK);
            }
            accountingCalls++;
            return new HttpResponseMessage(accountingCalls == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK);
        });
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://services.test") };
        var factory = new ClientFactory(client);
        var messageId = Guid.NewGuid();
        var lines = new[]
        {
            new { variantRef = Guid.NewGuid(), landedCostPerUnit = 10m, warehouseRef = "QA-WH", sourceDocumentNo = "QA-GRN-001" },
            new { variantRef = Guid.NewGuid(), landedCostPerUnit = 20m, warehouseRef = "QA-WH", sourceDocumentNo = "QA-GRN-002" }
        };
        var payload = JsonSerializer.Serialize(new
        {
            organizationId = Guid.NewGuid(), allocationId = Guid.NewGuid(), totalCostAmount = 30m,
            allocatedLinesJson = JsonSerializer.Serialize(lines)
        });
        var dispatch = typeof(PurchaseOutboxRelayWorker).GetMethod("DispatchAsync", BindingFlags.Static | BindingFlags.NonPublic)!;
        Task<(bool Ok, string? Error)> Invoke() => (Task<(bool Ok, string? Error)>)dispatch.Invoke(null,
            new object[] { factory, "LandedCostAllocated", messageId, payload, CancellationToken.None })!;

        Assert.False((await Invoke()).Ok);
        Assert.True((await Invoke()).Ok);
        Assert.Equal(4, sent.Count);
        Assert.True(sent[0].TryGetProperty("messageId", out var firstMessageId));
        Assert.True(sent[1].TryGetProperty("messageId", out var secondMessageId));
        Assert.NotEqual(Guid.Empty, firstMessageId.GetGuid());
        Assert.NotEqual(firstMessageId.GetGuid(), secondMessageId.GetGuid());
        Assert.Equal(firstMessageId.GetGuid(), sent[2].GetProperty("messageId").GetGuid());
        Assert.Equal(secondMessageId.GetGuid(), sent[3].GetProperty("messageId").GetGuid());
        Assert.Equal("QA-GRN-001", sent[0].GetProperty("sourceDocumentNo").GetString());
        Assert.Equal("QA-GRN-002", sent[1].GetProperty("sourceDocumentNo").GetString());
    }

    private static Task InvokeCreditCheck(OrderAppService service) => (Task)typeof(OrderAppService)
        .GetMethod("EnforceB2bCreditLimitAsync", BindingFlags.Instance | BindingFlags.NonPublic)!
        .Invoke(service, new object[] { Guid.NewGuid(), Guid.NewGuid(), 100m })!;

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class ClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class ResponseHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(response(request));
    }
}
