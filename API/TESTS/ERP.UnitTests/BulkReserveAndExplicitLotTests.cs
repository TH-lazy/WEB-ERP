using System.Net;
using System.Text.Json;
using InventoryService.Models;
using OrderService.Models;
using OrderService.Services;
using Xunit;

namespace ERP.UnitTests;

public class BulkReserveAndExplicitLotTests
{
    private sealed class CapturingHandler : HttpMessageHandler
    {
        public List<(string Path, string Body)> Requests { get; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content != null ? await request.Content.ReadAsStringAsync(cancellationToken) : string.Empty;
            Requests.Add((request.RequestUri?.AbsolutePath ?? string.Empty, body));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"success\":true,\"data\":{\"reservedLineCount\":5}}")
            };
        }
    }

    [Fact]
    public async Task FiveLineOrder_MakesSingleDeterministicBulkReserveHttpCall()
    {
        var handler = new CapturingHandler();
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5165") };
        var sagaId = Guid.NewGuid();

        var lines = new List<BulkReserveLinePayload>
        {
            new(Guid.NewGuid(), "WH-B", 1, Guid.Parse("00000000-0000-0000-0000-000000000005"), "SKU-5", 2m),
            new(Guid.NewGuid(), "WH-A", 2, Guid.Parse("00000000-0000-0000-0000-000000000004"), "SKU-4", 1m),
            new(Guid.NewGuid(), "WH-A", 3, Guid.Parse("00000000-0000-0000-0000-000000000001"), "SKU-1", 3m),
            new(Guid.NewGuid(), "WH-B", 4, Guid.Parse("00000000-0000-0000-0000-000000000002"), "SKU-2", 4m),
            new(Guid.NewGuid(), "WH-A", 5, Guid.Parse("00000000-0000-0000-0000-000000000003"), "SKU-3", 5m)
        };

        await OrderAppService.ExecuteBulkReserveAsync(client, sagaId, "ORD-BULK-01", lines, CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.Equal("/api/InventoryBalance/reserve-bulk", handler.Requests[0].Path);

        using var doc = JsonDocument.Parse(handler.Requests[0].Body);
        var root = doc.RootElement;
        Assert.Equal(sagaId.ToString(), root.GetProperty("sagaId").GetString());
        var sentLines = root.GetProperty("lines").EnumerateArray().ToList();
        Assert.Equal(5, sentLines.Count);
        // Deterministic ordering: WH-A (SKU-1, SKU-3, SKU-4), then WH-B (SKU-2, SKU-5)
        Assert.Equal("SKU-1", sentLines[0].GetProperty("skuCode").GetString());
        Assert.Equal("SKU-3", sentLines[1].GetProperty("skuCode").GetString());
        Assert.Equal("SKU-4", sentLines[2].GetProperty("skuCode").GetString());
        Assert.Equal("SKU-2", sentLines[3].GetProperty("skuCode").GetString());
        Assert.Equal("SKU-5", sentLines[4].GetProperty("skuCode").GetString());
    }

    [Fact]
    public void ShipLineDto_ExplicitLotNumber_PropagatesToIssueRequest()
    {
        var shipLine = new ShipOrderLineRequest
        {
            OrderLineId = Guid.NewGuid(),
            ShipQty = 2m,
            SerialNo = "SN-001",
            LotNumber = "LOT-2026-PHARMA-A1"
        };

        var issuePayload = OrderAppService.BuildIssueRequestPayload(
            Guid.NewGuid(),
            "ORD-LOT-01",
            "WH-PHARMA",
            1,
            Guid.NewGuid(),
            2m,
            null,
            shipLine);

        Assert.Equal("LOT-2026-PHARMA-A1", issuePayload.LotNumber);
        var invReq = new IssueRequest { LotNumber = issuePayload.LotNumber };
        Assert.Equal("LOT-2026-PHARMA-A1", invReq.LotNumber);
    }
}
