using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using PurchaseService.Data;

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
    private readonly PurchaseDbContext _db;
    public ThreeWayMatchingAppService(PurchaseDbContext db) => _db = db;

    public async Task<object> CreateAndMatchVendorInvoiceAsync(Guid orgId, CreateVendorInvoiceRequest req, string actor)
    {
        var poLines = req.Lines.Select(l => new ThreeWayPoLine(l.VariantId, l.PoOrderedQty, l.PoUnitPrice)).ToList();
        var grnLines = req.Lines.Select(l => new ThreeWayGrnLine(l.VariantId, l.GrnReceivedQty, l.PoUnitPrice)).ToList();
        var invLines = req.Lines.Select(l => new ThreeWayInvoiceLine(l.VariantId, l.InvoicedQty, l.InvoicedUnitPrice)).ToList();

        var match = ThreeWayMatchingEngine.Evaluate(poLines, grnLines, invLines, req.TolerancePercent);
        var varianceMap = match.Variances.GroupBy(v => v.VariantId).ToDictionary(g => g.Key, g => string.Join("; ", g.Select(x => x.Detail)));

        var linesPayload = req.Lines.Select(l => new
        {
            variantId = l.VariantId,
            invoicedQty = l.InvoicedQty,
            invoicedUnitPrice = l.InvoicedUnitPrice,
            poUnitPrice = l.PoUnitPrice,
            grnReceivedQty = l.GrnReceivedQty,
            lineStatus = varianceMap.ContainsKey(l.VariantId) ? "VARIANCE_HOLD" : "MATCHED",
            varianceReason = varianceMap.TryGetValue(l.VariantId, out var reason) ? reason : null
        });

        var varianceSummary = match.Variances.Count == 0
            ? null
            : string.Join(" | ", match.Variances.Select(v => $"{v.ReasonCode}: {v.Detail}"));

        using var conn = _db.CreateConnection();
        try
        {
            var saved = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "pur.usp_VendorInvoice_CreateAndMatch",
                new
                {
                    OrganizationId = orgId,
                    req.SupplierId,
                    req.PurchaseOrderId,
                    req.InvoiceNo,
                    InvoiceDate = (req.InvoiceDate ?? DateTime.UtcNow).Date,
                    SubTotalAmount = match.InvoiceTotalAmount,
                    req.TaxAmount,
                    TotalAmount = match.InvoiceTotalAmount + req.TaxAmount,
                    MatchStatus = match.StatusCode,
                    VarianceSummary = varianceSummary,
                    LinesJson = JsonSerializer.Serialize(linesPayload),
                    CreatedBy = actor
                },
                commandType: CommandType.StoredProcedure);

            return new { invoice = saved, match };
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> ApproveVarianceAsync(Guid orgId, Guid vendorInvoiceId, string actor, string? note)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "pur.usp_VendorInvoice_ApproveVariance",
                new { OrganizationId = orgId, VendorInvoiceId = vendorInvoiceId, ApprovedBy = actor, ApprovalNote = note },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<PagedResult<dynamic>> GetVendorInvoicesPagedAsync(Guid orgId, string? matchStatus, int page, int pageSize)
    {
        var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
        using var conn = _db.CreateConnection();
        using var multi = await conn.QueryMultipleAsync(
            "pur.usp_VendorInvoice_GetPaged",
            new { OrganizationId = orgId, MatchStatus = matchStatus, Page = p, PageSize = ps },
            commandType: CommandType.StoredProcedure);
        var items = (await multi.ReadAsync<dynamic>()).ToList();
        var total = await multi.ReadFirstOrDefaultAsync<int>();
        return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = p, PageSize = ps };
    }

    public async Task<List<dynamic>> GetApAgingReportAsync(Guid orgId, DateTime? asOfDate)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "pur.usp_Report_ApAging",
            new { OrganizationId = orgId, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }
}
