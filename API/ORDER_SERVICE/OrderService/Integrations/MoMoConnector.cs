using System.Security.Cryptography;
using System.Text;
using ERP.BuildingBlocks.Integrations;

namespace OrderService.Integrations;

/// <summary>
/// V18.0 (GAP-P07): MoMo Payment Gateway Connector (HMAC-SHA256 signing & IPN verification).
/// </summary>
public sealed class MoMoConnector : IPaymentGatewayConnector
{
    public string ProviderCode => "MOMO";

    public PaymentCheckoutInitResult CreatePaymentRequest(PaymentCheckoutInitRequest req, string merchantId, string hashSecret, bool sandbox = true)
    {
        var baseUrl = sandbox
            ? "https://test-payment.momo.vn/v2/gateway/api/create"
            : "https://payment.momo.vn/v2/gateway/api/create";

        var amount = ((long)Math.Round(req.AmountVnd, MidpointRounding.AwayFromZero)).ToString();
        var requestId = $"{req.OrderNo}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        var rawSignature = $"accessKey={merchantId}&amount={amount}&extraData=&ipnUrl={req.ReturnUrl}&orderId={req.OrderNo}&orderInfo={req.OrderInfo}&partnerCode={merchantId}&redirectUrl={req.ReturnUrl}&requestId={requestId}&requestType=captureWallet";
        var sig = ComputeHmacSha256Hex(rawSignature, hashSecret);

        var url = $"{baseUrl}?partnerCode={Uri.EscapeDataString(merchantId)}&orderId={Uri.EscapeDataString(req.OrderNo)}&amount={amount}&signature={sig}";
        return new PaymentCheckoutInitResult(ProviderCode, url, string.Empty, sig, sandbox);
    }

    public bool VerifyIpnSignature(string rawCanonicalPayload, string providedSignature, string hashSecret)
    {
        if (string.IsNullOrWhiteSpace(providedSignature) || string.IsNullOrWhiteSpace(hashSecret))
            return false;
        var expected = ComputeHmacSha256Hex(rawCanonicalPayload, hashSecret);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected.ToLowerInvariant()),
            Encoding.UTF8.GetBytes(providedSignature.Trim().ToLowerInvariant()));
    }

    public static string ComputeHmacSha256Hex(string data, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
    }
}
