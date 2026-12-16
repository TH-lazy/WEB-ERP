using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace ERP.BuildingBlocks.Integrations
{
    // =========================================================================
    // 1. VIETNAMESE PAYMENT GATEWAY CONNECTORS (VNPay / MoMo / VietQR)
    // =========================================================================
    public sealed record PaymentCheckoutInitRequest(
        string Provider, // VNPAY | MOMO | VIETQR
        string OrderNo,
        decimal AmountVnd,
        string ReturnUrl,
        string ClientIp,
        string OrderInfo);

    public sealed record PaymentCheckoutInitResult(
        string Provider,
        string PaymentUrl,
        string QrPayload,
        string Signature,
        bool IsSandboxMode);

    public interface IPaymentGatewayConnector
    {
        string ProviderCode { get; }
        PaymentCheckoutInitResult CreatePaymentRequest(PaymentCheckoutInitRequest req, string merchantId, string hashSecret, bool sandbox = true);
        bool VerifyIpnSignature(string rawCanonicalPayload, string providedSignature, string hashSecret);
    }

    public sealed class VnPayConnector : IPaymentGatewayConnector
    {
        public string ProviderCode => "VNPAY";

        public PaymentCheckoutInitResult CreatePaymentRequest(PaymentCheckoutInitRequest req, string merchantId, string hashSecret, bool sandbox = true)
        {
            var baseUrl = sandbox
                ? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html"
                : "https://pay.vnpayment.vn/vpcpay.html";
            var amountX100 = ((long)Math.Round(req.AmountVnd * 100m, MidpointRounding.AwayFromZero)).ToString();
            var createDate = DateTime.UtcNow.AddHours(7).ToString("yyyyMMddHHmmss");

            var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["vnp_Amount"] = amountX100,
                ["vnp_Command"] = "pay",
                ["vnp_CreateDate"] = createDate,
                ["vnp_CurrCode"] = "VND",
                ["vnp_IpAddr"] = string.IsNullOrWhiteSpace(req.ClientIp) ? "127.0.0.1" : req.ClientIp,
                ["vnp_Locale"] = "vn",
                ["vnp_OrderInfo"] = req.OrderInfo,
                ["vnp_OrderType"] = "other",
                ["vnp_ReturnUrl"] = req.ReturnUrl,
                ["vnp_TmnCode"] = merchantId,
                ["vnp_TxnRef"] = req.OrderNo,
                ["vnp_Version"] = "2.1.0"
            };

            var query = string.Join("&", sorted.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
            var sig = ComputeHmacSha512Hex(query, hashSecret);
            return new PaymentCheckoutInitResult(ProviderCode, $"{baseUrl}?{query}&vnp_SecureHash={sig}", string.Empty, sig, sandbox);
        }

        public bool VerifyIpnSignature(string rawCanonicalPayload, string providedSignature, string hashSecret)
        {
            if (string.IsNullOrWhiteSpace(providedSignature) || string.IsNullOrWhiteSpace(hashSecret))
                return false;
            var expected = ComputeHmacSha512Hex(rawCanonicalPayload, hashSecret);
            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expected.ToLowerInvariant()),
                Encoding.UTF8.GetBytes(providedSignature.Trim().ToLowerInvariant()));
        }

        private static string ComputeHmacSha512Hex(string data, string secret)
        {
            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(secret));
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(data))).ToLowerInvariant();
        }
    }

    // =========================================================================
    // 2. VIETNAMESE 3PL SHIPPING CONNECTORS (GHN / GHTK / ViettelPost)
    // =========================================================================
    public sealed record ShippingRateRequest(
        string CarrierCode, // GHN | GHTK | VTP
        string FromProvince,
        string ToProvince,
        int WeightGrams,
        decimal CodAmountVnd,
        decimal DeclaredValueVnd);

    public sealed record ShippingRateQuote(
        string CarrierCode,
        decimal BaseFeeVnd,
        decimal CodFeeVnd,
        decimal InsuranceFeeVnd,
        decimal TotalFeeVnd,
        int EstimatedDeliveryHours);

    public static class VietnamShippingRateCalculator
    {
        public static ShippingRateQuote EstimateRate(ShippingRateRequest req)
        {
            var sameProvince = string.Equals(req.FromProvince?.Trim(), req.ToProvince?.Trim(), StringComparison.OrdinalIgnoreCase);
            var weightKg = Math.Max(0.5m, req.WeightGrams / 1000m);
            var carrier = (req.CarrierCode ?? "GHN").Trim().ToUpperInvariant();

            decimal baseRate = carrier switch
            {
                "GHTK" => sameProvince ? 18000m : 30000m,
                "VTP" => sameProvince ? 16500m : 29000m,
                _ => sameProvince ? 20000m : 32000m // GHN
            };

            var extraWeightFee = weightKg > 1m ? Math.Ceiling((weightKg - 1m) * 2m) * 4000m : 0m;
            var codFee = req.CodAmountVnd > 0m ? Math.Max(5000m, Math.Round(req.CodAmountVnd * 0.005m, 0)) : 0m;
            var insuranceFee = req.DeclaredValueVnd > 3_000_000m ? Math.Round(req.DeclaredValueVnd * 0.005m, 0) : 0m;
            var total = baseRate + extraWeightFee + codFee + insuranceFee;

            return new ShippingRateQuote(
                carrier,
                baseRate + extraWeightFee,
                codFee,
                insuranceFee,
                total,
                sameProvince ? 24 : 72);
        }
    }

    // =========================================================================
    // 3. E-INVOICE XML BUILDER CHUẨN NGHỊ ĐỊNH 123/2020/NĐ-CP & TT 78/2021/TT-BTC
    // =========================================================================
    public sealed record EInvoiceXmlLine(int Stt, string Sku, string ItemName, string UnitName, decimal Qty, decimal UnitPrice, decimal VatRate, decimal Amount);

    public sealed record EInvoiceXmlInput(
        string InvoiceSeries, // VD: 1C26TAA
        string InvoiceNumber,
        DateTime IssuedDate,
        string SellerTaxCode,
        string SellerName,
        string SellerAddress,
        string BuyerTaxCode,
        string BuyerName,
        string BuyerAddress,
        string PaymentMethod,
        decimal TotalBeforeTax,
        decimal TotalTax,
        decimal GrandTotal,
        IReadOnlyList<EInvoiceXmlLine> Lines);

    public static class VietnamEInvoiceXmlBuilder
    {
        public static string BuildNd123Xml(EInvoiceXmlInput input)
        {
            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", "yes"),
                new XElement("HDon",
                    new XElement("DLHDon",
                        new XAttribute("Id", $"ID-{input.InvoiceSeries}-{input.InvoiceNumber}"),
                        new XElement("TTChung",
                            new XElement("PBan", "2.0.1"),
                            new XElement("THDon", "Hóa đơn giá trị gia tăng"),
                            new XElement("KHMSHDon", "1"),
                            new XElement("KHHDon", input.InvoiceSeries),
                            new XElement("SHDon", input.InvoiceNumber),
                            new XElement("NLap", input.IssuedDate.ToString("yyyy-MM-dd")),
                            new XElement("DVTTe", "VND"),
                            new XElement("TGia", "1"),
                            new XElement("HTTToan", input.PaymentMethod)),
                        new XElement("NDHDon",
                            new XElement("NBan",
                                new XElement("Ten", input.SellerName),
                                new XElement("MST", input.SellerTaxCode),
                                new XElement("DChi", input.SellerAddress)),
                            new XElement("NMua",
                                new XElement("Ten", input.BuyerName),
                                new XElement("MST", input.BuyerTaxCode),
                                new XElement("DChi", input.BuyerAddress)),
                            new XElement("DSHHDVu",
                                input.Lines.Select(l => new XElement("HHDVu",
                                    new XElement("STT", l.Stt),
                                    new XElement("MHHDVu", l.Sku),
                                    new XElement("THHDVu", l.ItemName),
                                    new XElement("DVTinh", l.UnitName),
                                    new XElement("SLuong", l.Qty),
                                    new XElement("DGia", l.UnitPrice),
                                    new XElement("TSuat", $"{l.VatRate:0}%"),
                                    new XElement("ThTien", l.Amount)))),
                            new XElement("TToan",
                                new XElement("TgTCThue", input.TotalBeforeTax),
                                new XElement("TgTThue", input.TotalTax),
                                new XElement("TgTTTBSo", input.GrandTotal))))));

            return doc.ToString(SaveOptions.DisableFormatting);
        }
    }

    public sealed record EInvoiceProviderResult(
        bool Success,
        string ProviderCode,
        string? TaxAuthorityCode, // MCCQT
        string? ProviderTransactionId,
        string? ErrorMessage,
        bool IsSandboxMode);

    public interface IEInvoiceProvider
    {
        string ProviderCode { get; }
        Task<EInvoiceProviderResult> IssueAsync(string signedXml, string invoiceSeries, string invoiceNumber, CancellationToken ct = default);
        Task<EInvoiceProviderResult> AdjustAsync(string originalTaxCode, string signedXml, string reason, CancellationToken ct = default);
        Task<EInvoiceProviderResult> ReplaceAsync(string originalTaxCode, string signedXml, string reason, CancellationToken ct = default);
        Task<EInvoiceProviderResult> CancelAsync(string originalTaxCode, string reason, CancellationToken ct = default);
        Task<string?> GetTaxAuthorityCodeAsync(string providerTransactionId, CancellationToken ct = default);
    }
}
