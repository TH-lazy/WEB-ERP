using System.Net;
using System.Text;
using System.Text.Json;
using ERP.BuildingBlocks.Integrations;
using OrderService.Integrations;
using Xunit;

namespace ERP.UnitTests;

public class PaymentAnd3PlIntegrationTests
{
    [Fact]
    public async Task VnPayAndMoMo_CreateSignedCheckoutUrl_AndVerifyValidOrTamperedIpn()
    {
        var req = new PaymentCheckoutInitRequest("MOMO", "ORD-2026-0099", 250_000m, "https://shop.erp-elite.vn/return", "127.0.0.1", "Thanh toan don ORD-2026-0099");
        var settings = new MoMoSettings("MOMO_SANDBOX", "access-key", "secret-momo-key", "https://api.erp-elite.vn/api/payments/webhooks/momo", Sandbox: true);
        var expectedRequestId = MoMoConnector.StableRequestId(req.OrderNo, req.AmountVnd);
        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new
            {
                partnerCode = settings.PartnerCode,
                orderId = req.OrderNo,
                requestId = expectedRequestId,
                amount = 250_000m,
                resultCode = 0,
                payUrl = "https://test-payment.momo.vn/v2/gateway/pay?t=mock"
            }), Encoding.UTF8, "application/json")
        });
        using var http = new HttpClient(handler);

        var momo = new MoMoConnector(http);
        var momoRes = await momo.CreatePaymentRequestAsync(req, settings);
        Assert.Equal("MOMO", momoRes.Provider);
        Assert.StartsWith("https://test-payment.momo.vn/v2/gateway/pay", momoRes.PaymentUrl, StringComparison.Ordinal);
        Assert.True(momo.VerifyIpnSignature("amount=250000&orderId=ORD-2026-0099&resultCode=0", MoMoConnector.ComputeHmacSha256Hex("amount=250000&orderId=ORD-2026-0099&resultCode=0", "secret-momo-key"), "secret-momo-key"));
        Assert.False(momo.VerifyIpnSignature("amount=250000&orderId=ORD-2026-0099&resultCode=0", "deadbeef", "secret-momo-key"));
        Assert.False(momo.VerifyIpnSignature("amount=250000&orderId=ORD-2026-0099&resultCode=0", new string('0', 64), "secret-momo-key"));

        var vnpay = new VnPayConnector();
        var vnpRes = vnpay.CreatePaymentRequest(req with { Provider = "VNPAY" }, "TMN001", "vnp-hash-secret", sandbox: true);
        Assert.Contains("vnp_SecureHash=", vnpRes.PaymentUrl);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(handler(request));
    }

    [Fact]
    public void VietQrWebhookReconciler_RejectsStaleTimestampReplay_AndMatchesOrderNo()
    {
        var now = new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
        var stale = now.AddMinutes(-8);
        var fresh = now.AddMinutes(-2);

        Assert.False(VietQrWebhookReconciler.IsTimestampWithinReplayWindow(stale, now));
        Assert.True(VietQrWebhookReconciler.IsTimestampWithinReplayWindow(fresh, now));

        var parsed = VietQrWebhookReconciler.ExtractOrderNoFromTransferMemo("CK THANH TOAN SO-20261215-ABCD KH NGUYEN A");
        Assert.Equal("SO-20261215-ABCD", parsed);
    }

    [Fact]
    public void Shipping3PlGateway_MapsCarrierStatusesIdempotently_AndBuildsWaybill()
    {
        Assert.Equal("PICKED_UP", Shipping3PlGateway.MapCarrierStatus("GHN", "picked"));
        Assert.Equal("IN_TRANSIT", Shipping3PlGateway.MapCarrierStatus("GHTK", "delivering"));
        Assert.Equal("DELIVERED", Shipping3PlGateway.MapCarrierStatus("VTP", "delivered"));
        Assert.Equal("RETURNED", Shipping3PlGateway.MapCarrierStatus("GHN", "returned"));

        var waybill = Shipping3PlGateway.CreateSandboxWaybill("GHN", "ORD-2026-0099", "TP.HCM", "Hà Nội", 1200, 350_000m);
        Assert.Equal("GHN", waybill.CarrierCode);
        Assert.StartsWith("GHN-", waybill.TrackingCode);
        Assert.True(waybill.EstimatedFeeVnd > 0m);
    }
}
