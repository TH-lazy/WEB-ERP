using System.Net;
using System.Text;
using System.Text.Json;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Integrations;
using OrderService.Integrations;
using Xunit;

namespace ERP.UnitTests;

public class MoMoContractTests
{
    private static readonly MoMoSettings ValidSettings = new(
        "MOMO_TEST", "access-test", "secret-test-key", "https://api.example/ipn/momo", Sandbox: true);

    [Fact]
    public void LegacySyncContract_MustNotFabricateCheckoutUrl()
    {
        var request = new PaymentCheckoutInitRequest("MOMO", "SO-99", 250000, "https://shop.example/return", "127.0.0.1", "Pay SO-99");
        Assert.Throws<NotSupportedException>(() => new MoMoConnector().CreatePaymentRequest(request, Guid.NewGuid().ToString(), Guid.NewGuid().ToString()));
    }

    [Fact]
    public void Connector_ExposesAsyncProviderCreateContract()
        => Assert.NotNull(typeof(MoMoConnector).GetMethod("CreatePaymentRequestAsync"));

    [Fact]
    public async Task CreatePaymentRequestAsync_RejectsUntrustedPayUrlOrMismatchedAmount()
    {
        var req = new PaymentCheckoutInitRequest("MOMO", "SO-100", 250000, "https://shop.example/return", "127.0.0.1", "Pay SO-100");
        var reqId = MoMoConnector.StableRequestId(req.OrderNo, req.AmountVnd);
        using var evilHandler = new StubHandler(_ => JsonOk(new
        {
            partnerCode = ValidSettings.PartnerCode,
            orderId = req.OrderNo,
            requestId = reqId,
            amount = 250000m,
            resultCode = 0,
            payUrl = "https://evil.example/v2/gateway/pay"
        }));
        using var evilClient = new HttpClient(evilHandler);
        await Assert.ThrowsAsync<ServiceUnavailableException>(() =>
            new MoMoConnector(evilClient).CreatePaymentRequestAsync(req, ValidSettings));

        using var mismatchHandler = new StubHandler(_ => JsonOk(new
        {
            partnerCode = ValidSettings.PartnerCode,
            orderId = req.OrderNo,
            requestId = reqId,
            amount = 1000m,
            resultCode = 0,
            payUrl = "https://test-payment.momo.vn/v2/gateway/pay?t=1"
        }));
        using var mismatchClient = new HttpClient(mismatchHandler);
        await Assert.ThrowsAsync<ServiceUnavailableException>(() =>
            new MoMoConnector(mismatchClient).CreatePaymentRequestAsync(req, ValidSettings));
    }

    [Fact]
    public void CreatePaymentRequestAsync_RequiresHttpsIpnUrl()
    {
        var insecure = ValidSettings with { IpnUrl = "http://api.example/ipn/momo" };
        Assert.Throws<ServiceUnavailableException>(() => insecure.Validate());
    }

    [Fact]
    public void ValidateIpn_AcceptsValidSignature_RejectsTamperedOrMissingNullableFields()
    {
        var connector = new MoMoConnector();
        var raw = "accessKey=access-test&amount=250000&extraData=&message=Success&orderId=SO-100&orderInfo=Pay+SO-100&orderType=momo_wallet&partnerCode=MOMO_TEST&payType=qr&requestId=REQ-1&responseTime=1700000000&resultCode=0&transId=12345";
        var sig = MoMoConnector.ComputeHmacSha256Hex(raw, ValidSettings.SecretKey);
        var valid = new MoMoIpnRequest("MOMO_TEST", "SO-100", "REQ-1", 250000m, "Pay+SO-100", "momo_wallet", 12345, 0, "Success", "qr", 1700000000, "", sig);

        connector.ValidateIpn(valid, ValidSettings);
        Assert.Throws<UnauthorizedException>(() => connector.ValidateIpn(valid with { ResultCode = null }, ValidSettings));
        Assert.Throws<UnauthorizedException>(() => connector.ValidateIpn(valid with { Amount = null }, ValidSettings));
        Assert.Throws<UnauthorizedException>(() => connector.ValidateIpn(valid with { Signature = new string('a', 64) }, ValidSettings));
    }

    private static HttpResponseMessage JsonOk(object body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(fn(request));
    }
}
