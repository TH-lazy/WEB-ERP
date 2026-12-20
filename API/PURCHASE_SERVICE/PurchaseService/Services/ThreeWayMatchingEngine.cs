using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using PurchaseService.Repositories;

namespace PurchaseService.Services;

public enum ThreeWayMatchStatus
{
    Matched,
    VarianceHold,
    VarianceApproved,
    Rejected
}

public sealed record ThreeWayPoLine(Guid VariantId, decimal OrderedQty, decimal UnitPrice);
public sealed record ThreeWayGrnLine(Guid VariantId, decimal ReceivedQty, decimal UnitCost);
public sealed record ThreeWayInvoiceLine(Guid VariantId, decimal InvoicedQty, decimal InvoicedUnitPrice);

public sealed record ThreeWayVarianceItem(
    Guid VariantId,
    string ReasonCode,
    string Detail,
    decimal ExpectedValue,
    decimal ActualValue);

public sealed record ThreeWayMatchResult(
    ThreeWayMatchStatus Status,
    bool CanPostApAutomatically,
    decimal InvoiceTotalAmount,
    IReadOnlyList<ThreeWayVarianceItem> Variances)
{
    public string StatusCode => Status switch
    {
        ThreeWayMatchStatus.Matched => "MATCHED",
        ThreeWayMatchStatus.VarianceHold => "VARIANCE_HOLD",
        ThreeWayMatchStatus.VarianceApproved => "VARIANCE_APPROVED",
        _ => "REJECTED"
    };
}

public static class ThreeWayMatchingEngine
{
    public static ThreeWayMatchResult Evaluate(
        IReadOnlyList<ThreeWayPoLine> poLines,
        IReadOnlyList<ThreeWayGrnLine> grnLines,
        IReadOnlyList<ThreeWayInvoiceLine> invoiceLines,
        decimal tolerancePercent = 1.0m)
    {
        if (invoiceLines == null || invoiceLines.Count == 0)
            throw new BusinessException("Hóa đơn nhà cung cấp phải có ít nhất 1 dòng hàng hóa.");
        if (tolerancePercent < 0m || tolerancePercent > 25m)
            throw new BusinessException("Dung sai đối chiếu 3 chiều phải nằm trong khoảng 0..25%.");

        var poMap = (poLines ?? Array.Empty<ThreeWayPoLine>())
            .GroupBy(x => x.VariantId)
            .ToDictionary(g => g.Key, g => (Qty: g.Sum(x => x.OrderedQty), Price: g.First().UnitPrice));
        var grnMap = (grnLines ?? Array.Empty<ThreeWayGrnLine>())
            .GroupBy(x => x.VariantId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.ReceivedQty));

        var variances = new List<ThreeWayVarianceItem>();
        decimal totalAmount = 0m;

        foreach (var line in invoiceLines)
        {
            if (line.InvoicedQty <= 0 || line.InvoicedUnitPrice < 0)
                throw new BusinessException($"Dòng hóa đơn SKU {line.VariantId} có số lượng/đơn giá không hợp lệ.");

            totalAmount += Math.Round(line.InvoicedQty * line.InvoicedUnitPrice, 2, MidpointRounding.AwayFromZero);

            if (!poMap.TryGetValue(line.VariantId, out var po))
            {
                variances.Add(new ThreeWayVarianceItem(
                    line.VariantId, "SKU_NOT_IN_PO", "Hàng hóa trên hóa đơn không tồn tại trong PO.", 0m, line.InvoicedQty));
                continue;
            }

            var receivedQty = grnMap.TryGetValue(line.VariantId, out var grnQty) ? grnQty : 0m;
            if (line.InvoicedQty > receivedQty)
            {
                variances.Add(new ThreeWayVarianceItem(
                    line.VariantId,
                    "QTY_OVER_GRN",
                    $"Số lượng hóa đơn ({line.InvoicedQty}) vượt quá số lượng đã thực nhập GRN ({receivedQty}).",
                    receivedQty,
                    line.InvoicedQty));
            }

            var priceDiff = Math.Abs(line.InvoicedUnitPrice - po.Price);
            var allowedDiff = Math.Round(po.Price * (tolerancePercent / 100m), 4, MidpointRounding.AwayFromZero);
            if (priceDiff > allowedDiff)
            {
                variances.Add(new ThreeWayVarianceItem(
                    line.VariantId,
                    "PRICE_VARIANCE_EXCEEDED",
                    $"Đơn giá hóa đơn ({line.InvoicedUnitPrice:N0}) lệch vượt dung sai {tolerancePercent}% so với PO ({po.Price:N0}).",
                    po.Price,
                    line.InvoicedUnitPrice));
            }
        }

        var matched = variances.Count == 0;
        return new ThreeWayMatchResult(
            matched ? ThreeWayMatchStatus.Matched : ThreeWayMatchStatus.VarianceHold,
            matched,
            totalAmount,
            variances);
    }
}

public sealed class CreateVendorInvoiceRequest
{
    [Required] public Guid SupplierId { get; set; }
    [Required] public Guid PurchaseOrderId { get; set; }
    [Required, StringLength(80, MinimumLength = 2)] public string InvoiceNo { get; set; } = string.Empty;
    public DateTime? InvoiceDate { get; set; }
    [Range(0, 100_000_000_000)] public decimal TaxAmount { get; set; }
    [Range(0, 25)] public decimal TolerancePercent { get; set; } = 1.0m;
    [Required] public List<VendorInvoiceLineDto> Lines { get; set; } = new();
}

public sealed class VendorInvoiceLineDto
{
    public Guid VariantId { get; set; }
    public decimal PoOrderedQty { get; set; }
    public decimal PoUnitPrice { get; set; }
    public decimal GrnReceivedQty { get; set; }
    public decimal InvoicedQty { get; set; }
    public decimal InvoicedUnitPrice { get; set; }
}

public sealed class ApproveVendorInvoiceVarianceRequest
{
    public string? ApprovalNote { get; set; }
}

public sealed class ThreeWayMatchingAppService
{
    private readonly ThreeWayMatchingRepository _repo;
    public ThreeWayMatchingAppService(ThreeWayMatchingRepository repo) => _repo = repo;

    /// <summary>
    /// DEF-V20-003 (Zero Client Trust): Không tin PoOrderedQty / PoUnitPrice / GrnReceivedQty / MatchStatus từ client.
    /// Chỉ gửi variantId, invoicedQty, invoicedUnitPrice vào SP pur.usp_VendorInvoice_CreateAndMatch để SQL đối chiếu
    /// 100% server-side với pur.PurchaseOrderLines & pur.MatchingTolerancePolicies.
    /// </summary>
    public async Task<object> CreateAndMatchVendorInvoiceAsync(Guid orgId, CreateVendorInvoiceRequest req, string actor)
    {
        if (req.Lines == null || req.Lines.Count == 0)
            throw new BusinessException("Hóa đơn nhà cung cấp phải có ít nhất 1 dòng hàng hóa.");

        decimal subTotal = 0m;
        var safeLines = new List<object>(req.Lines.Count);
        foreach (var l in req.Lines)
        {
            if (l.VariantId == Guid.Empty || l.InvoicedQty <= 0m || l.InvoicedUnitPrice < 0m)
                throw new BusinessException($"Dòng hóa đơn SKU {l.VariantId} có số lượng/đơn giá không hợp lệ.");
            subTotal += Math.Round(l.InvoicedQty * l.InvoicedUnitPrice, 2, MidpointRounding.AwayFromZero);
            safeLines.Add(new
            {
                variantId = l.VariantId,
                invoicedQty = l.InvoicedQty,
                invoicedUnitPrice = l.InvoicedUnitPrice
            });
        }

        try
        {
            var saved = await _repo.CreateAndMatchVendorInvoiceAsync(
                orgId,
                req.SupplierId,
                req.PurchaseOrderId,
                req.InvoiceNo,
                (req.InvoiceDate ?? DateTime.UtcNow).Date,
                subTotal,
                req.TaxAmount,
                subTotal + req.TaxAmount,
                JsonSerializer.Serialize(safeLines),
                actor);

            return new { invoice = saved };
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> ApproveVarianceAsync(Guid orgId, Guid vendorInvoiceId, string actor, string? note)
    {
        try
        {
            return await _repo.ApproveVarianceAsync(orgId, vendorInvoiceId, actor, note);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public Task<PagedResult<dynamic>> GetVendorInvoicesPagedAsync(Guid orgId, string? matchStatus, int page, int pageSize)
    {
        var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
        return _repo.GetVendorInvoicesPagedAsync(orgId, matchStatus, p, ps);
    }

    public Task<List<dynamic>> GetApAgingReportAsync(Guid orgId, DateTime? asOfDate) =>
        _repo.GetApAgingReportAsync(orgId, asOfDate);
}
