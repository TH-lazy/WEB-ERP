using System.Text.RegularExpressions;
using ERP.BuildingBlocks.Integrations;

namespace OrderService.Integrations;

/// <summary>
/// V18.0 (GAP-P07): VietQR Generator & Bank Transfer Webhook Reconciler (chống replay ±5 phút & trích xuất mã đơn tự động).
/// </summary>
public static partial class VietQrWebhookReconciler
{
    public static readonly TimeSpan ReplayWindow = TimeSpan.FromMinutes(5);

    [GeneratedRegex(@"\b(?:SO|ORD|POS)-[A-Z0-9-]{4,32}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OrderNoPattern();

    public static bool IsTimestampWithinReplayWindow(DateTimeOffset webhookTimestampUtc, DateTimeOffset nowUtc)
    {
        var delta = (nowUtc - webhookTimestampUtc).Duration();
        return delta <= ReplayWindow;
    }

    public static string? ExtractOrderNoFromTransferMemo(string? memo)
    {
        if (string.IsNullOrWhiteSpace(memo)) return null;
        var m = OrderNoPattern().Match(memo.Trim().ToUpperInvariant());
        return m.Success ? m.Value.ToUpperInvariant() : null;
    }

    public static PaymentCheckoutInitResult CreateVietQrRequest(
        PaymentCheckoutInitRequest req,
        string bankBin,
        string accountNo,
        string accountName,
        bool sandbox = true)
    {
        var amount = (long)Math.Round(req.AmountVnd, MidpointRounding.AwayFromZero);
        var memo = Uri.EscapeDataString($"TT {req.OrderNo}");
        var qrUrl = $"https://img.vietqr.io/image/{Uri.EscapeDataString(bankBin)}-{Uri.EscapeDataString(accountNo)}-compact2.png?amount={amount}&addInfo={memo}&accountName={Uri.EscapeDataString(accountName)}";
        var emvPayload = $"VIETQR|{bankBin}|{accountNo}|{amount}|{req.OrderNo}";
        return new PaymentCheckoutInitResult("VIETQR", qrUrl, emvPayload, string.Empty, sandbox);
    }
}
