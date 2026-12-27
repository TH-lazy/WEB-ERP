using System.Globalization;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Integrations;

namespace OrderService.Integrations;

public sealed record MoMoSettings(string PartnerCode, string AccessKey, string SecretKey, string IpnUrl, bool Sandbox)
{
    public static MoMoSettings FromConfiguration(IConfiguration config) => new(
        config["PaymentGateway:MoMo:PartnerCode"] ?? Environment.GetEnvironmentVariable("ERP_MOMO_PARTNER_CODE") ?? "",
        config["PaymentGateway:MoMo:AccessKey"] ?? Environment.GetEnvironmentVariable("ERP_MOMO_ACCESS_KEY") ?? "",
        config["PaymentGateway:MoMo:SecretKey"] ?? Environment.GetEnvironmentVariable("ERP_MOMO_SECRET_KEY") ?? "",
        config["PaymentGateway:MoMo:IpnUrl"] ?? Environment.GetEnvironmentVariable("ERP_MOMO_IPN_URL") ?? "",
        !config.GetValue<bool>("PaymentGateway:LiveMode"));

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(PartnerCode) || string.IsNullOrWhiteSpace(AccessKey) || string.IsNullOrWhiteSpace(SecretKey)
            || !Uri.TryCreate(IpnUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https" || !string.IsNullOrEmpty(uri.UserInfo))
            throw new ServiceUnavailableException("MoMo requires merchant configuration and HTTPS server IpnUrl.");
    }
}

// Nullable fields ensure missing JSON properties cannot masquerade as resultCode=0 / amount=0.
public sealed record MoMoIpnRequest(string? PartnerCode, string? OrderId, string? RequestId, decimal? Amount,
    string? OrderInfo, string? OrderType, long? TransId, int? ResultCode, string? Message,
    string? PayType, long? ResponseTime, string? ExtraData, string? Signature);

public sealed class MoMoConnector : IPaymentGatewayConnector
{
    private readonly HttpClient? _http;
    public MoMoConnector() { }
    public MoMoConnector(HttpClient http) => _http = http;
    public string ProviderCode => "MOMO";

    public PaymentCheckoutInitResult CreatePaymentRequest(PaymentCheckoutInitRequest req, string merchantId, string hashSecret, bool sandbox = true)
        => throw new NotSupportedException("MoMo requires async server-to-server POST; use CreatePaymentRequestAsync.");

    public static string StableRequestId(string orderNo, decimal amount)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"MOMO|{orderNo}|{amount.ToString("0.##", CultureInfo.InvariantCulture)}")))[..40].ToLowerInvariant();

    public async Task<PaymentCheckoutInitResult> CreatePaymentRequestAsync(PaymentCheckoutInitRequest req, MoMoSettings settings, CancellationToken cancellationToken = default)
    {
        settings.Validate();
        ValidateAmount(req.AmountVnd);
        if (string.IsNullOrWhiteSpace(req.OrderNo) || req.OrderNo.Length > 50 || string.IsNullOrWhiteSpace(req.OrderInfo)
            || req.OrderInfo.Length > 255 || !Uri.TryCreate(req.ReturnUrl, UriKind.Absolute, out var redirect)
            || redirect.Scheme != "https" || !string.IsNullOrEmpty(redirect.UserInfo) || req.ReturnUrl == settings.IpnUrl)
            throw new BusinessException("Invalid MoMo order or redirect URL.");
        var amount = (long)req.AmountVnd;
        var requestId = StableRequestId(req.OrderNo, req.AmountVnd);
        var raw = $"accessKey={settings.AccessKey}&amount={amount.ToString(CultureInfo.InvariantCulture)}&extraData=&ipnUrl={settings.IpnUrl}&orderId={req.OrderNo}&orderInfo={req.OrderInfo}&partnerCode={settings.PartnerCode}&redirectUrl={req.ReturnUrl}&requestId={requestId}&requestType=captureWallet";
        var signature = ComputeHmacSha256Hex(raw, settings.SecretKey);
        var host = settings.Sandbox ? "test-payment.momo.vn" : "payment.momo.vn";
        try
        {
            using var response = await (_http ?? throw new ServiceUnavailableException("MoMo HTTP client is unavailable."))
                .PostAsJsonAsync($"https://{host}/v2/gateway/api/create", new
                {
                    partnerCode = settings.PartnerCode, requestId, amount, orderId = req.OrderNo, orderInfo = req.OrderInfo,
                    redirectUrl = req.ReturnUrl, ipnUrl = settings.IpnUrl, requestType = "captureWallet", extraData = "", lang = "vi", signature
                }, cancellationToken);
            if (!response.IsSuccessStatusCode) throw new ServiceUnavailableException("MoMo create request failed.");
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var json = document.RootElement;
            if (json.GetProperty("partnerCode").GetString() != settings.PartnerCode || json.GetProperty("orderId").GetString() != req.OrderNo
                || json.GetProperty("requestId").GetString() != requestId || json.GetProperty("amount").GetDecimal() != amount
                || json.GetProperty("resultCode").GetInt32() != 0)
                throw new ServiceUnavailableException("MoMo response does not match checkout.");
            var payUrl = json.GetProperty("payUrl").GetString();
            if (!Uri.TryCreate(payUrl, UriKind.Absolute, out var pay) || pay.Scheme != "https" || pay.Host != host
                || !pay.IsDefaultPort || !string.IsNullOrEmpty(pay.UserInfo) || pay.AbsolutePath != "/v2/gateway/pay")
                throw new ServiceUnavailableException("MoMo response has invalid payUrl.");
            return new(ProviderCode, payUrl!, "", "", settings.Sandbox);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            // Provider payloads may contain sensitive data: never include them in errors/logs.
            throw new ServiceUnavailableException("MoMo create response unavailable or malformed.");
        }
    }

    public void ValidateIpn(MoMoIpnRequest ipn, MoMoSettings settings)
    {
        settings.Validate();
        if (!ipn.Amount.HasValue || string.IsNullOrWhiteSpace(ipn.OrderId) || ipn.OrderId.Length > 50
            || string.IsNullOrWhiteSpace(ipn.RequestId) || ipn.RequestId.Length > 50 || ipn.PartnerCode != settings.PartnerCode
            || ipn.OrderInfo == null || ipn.OrderType != "momo_wallet" || !ipn.TransId.HasValue || ipn.TransId <= 0
            || !ipn.ResultCode.HasValue || ipn.Message == null || string.IsNullOrWhiteSpace(ipn.PayType)
            || !ipn.ResponseTime.HasValue || ipn.ResponseTime <= 0 || ipn.ExtraData == null)
            throw new UnauthorizedException("Invalid MoMo IPN fields.");
        ValidateAmount(ipn.Amount.Value);
        var amount = ipn.Amount.Value.ToString("0", CultureInfo.InvariantCulture);
        var raw = FormattableString.Invariant($"accessKey={settings.AccessKey}&amount={amount}&extraData={ipn.ExtraData}&message={ipn.Message}&orderId={ipn.OrderId}&orderInfo={ipn.OrderInfo}&orderType={ipn.OrderType}&partnerCode={ipn.PartnerCode}&payType={ipn.PayType}&requestId={ipn.RequestId}&responseTime={ipn.ResponseTime}&resultCode={ipn.ResultCode}&transId={ipn.TransId}");
        if (!VerifyIpnSignature(raw, ipn.Signature ?? "", settings.SecretKey))
            throw new UnauthorizedException("Invalid MoMo IPN signature.");
    }

    public static void ValidateAmount(decimal amount)
    {
        if (amount < 1000 || amount > 50000000 || decimal.Truncate(amount) != amount)
            throw new BusinessException("MoMo amount must be integer VND between 1000 and 50000000.");
    }

    public bool VerifyIpnSignature(string rawCanonicalPayload, string providedSignature, string hashSecret)
    {
        if (string.IsNullOrWhiteSpace(hashSecret) || providedSignature.Length != 64) return false;
        try { return CryptographicOperations.FixedTimeEquals(Convert.FromHexString(ComputeHmacSha256Hex(rawCanonicalPayload, hashSecret)), Convert.FromHexString(providedSignature)); }
        catch (FormatException) { return false; }
    }

    public static string ComputeHmacSha256Hex(string data, string secret)
        => Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
}
