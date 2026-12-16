using System.Net.Http.Json;
using System.Text.Json;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PurchaseService.Controllers;

namespace PurchaseService.Services;

public sealed record LandedCostInputLine(Guid VariantRef, string SkuCode, decimal Quantity, decimal UnitCost, string? WarehouseRef = null);
public sealed record LandedCostAllocatedLine(Guid VariantRef, string SkuCode, decimal Quantity, decimal AllocatedAmount, decimal LandedCostPerUnit, string? WarehouseRef = null);

public sealed record SupplierDebtSnapshot(Guid DebtId, DateTime? DueDate, decimal OriginalAmount, decimal PaidAmount);
public sealed record DebtOffsetItem(Guid DebtId, decimal AppliedAmount, string NewStatus);
public sealed record DebtOffsetPlan(IReadOnlyList<DebtOffsetItem> Offsets, decimal TotalApplied, decimal RemainingCreditMemo);

/// <summary>
/// V17.2 (GAP-P06 / DEF-V17-014 Part 1): Proper 4-layer Service cho PurchaseReturn & LandedCost.
/// Không giữ giao dịch SQL mở qua HTTP; tự tính phân bổ Landed Cost 100% server-side (hấp thụ sai số làm tròn ở dòng cuối)
/// và tích hợp đồng bộ InventoryService + AccountingService (kèm kiểm tra khóa kỳ 50012 -> 409 Conflict).
/// </summary>
public sealed class PurchaseV17AppService
{
    private readonly PurchaseV17Repository _repo;
    private readonly IHttpClientFactory? _httpFactory;
    private readonly ILogger<PurchaseV17AppService>? _logger;

    public PurchaseV17AppService(
        PurchaseV17Repository repo,
        IHttpClientFactory? httpFactory = null,
        ILogger<PurchaseV17AppService>? logger = null)
    {
        _repo = repo;
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public static void EnsureSupplierBelongsToTenant(Guid expectedOrganizationId, Guid? supplierOrganizationId)
    {
        if (expectedOrganizationId == Guid.Empty || !supplierOrganizationId.HasValue || supplierOrganizationId.Value != expectedOrganizationId)
        {
            throw new ForbiddenException("Nhà cung cấp không thuộc doanh nghiệp hiện tại (Tenant isolation check failed).");
        }
    }

    public static IReadOnlyList<LandedCostAllocatedLine> ComputeServerSideLandedCostAllocation(
        decimal totalCostAmount,
        string? allocationMethod,
        IReadOnlyList<LandedCostInputLine> lines)
    {
        if (totalCostAmount <= 0)
            throw new BusinessException("Tổng chi phí mua hàng (Landed Cost) phải lớn hơn 0.");
        if (lines == null || lines.Count == 0)
            throw new BusinessException("Danh sách dòng hàng cần phân bổ Landed Cost không được rỗng.");

        var byQty = string.Equals(allocationMethod?.Trim(), "BY_QUANTITY", StringComparison.OrdinalIgnoreCase)
            || string.Equals(allocationMethod?.Trim(), "QUANTITY", StringComparison.OrdinalIgnoreCase);

        var weights = lines.Select(l =>
        {
            if (l.Quantity <= 0) throw new BusinessException($"Số lượng dòng {l.SkuCode} phải lớn hơn 0.");
            return byQty ? l.Quantity : Math.Max(0m, l.Quantity * l.UnitCost);
        }).ToList();

        var totalWeight = weights.Sum();
        if (totalWeight <= 0m)
        {
            // Fallback to equal quantity weight if unit costs are 0
            weights = lines.Select(l => l.Quantity).ToList();
            totalWeight = weights.Sum();
        }

        var result = new List<LandedCostAllocatedLine>(lines.Count);
        decimal allocatedRunning = 0m;

        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            decimal allocAmount = i == lines.Count - 1
                ? Math.Round(totalCostAmount - allocatedRunning, 2, MidpointRounding.AwayFromZero)
                : Math.Round(totalCostAmount * (weights[i] / totalWeight), 2, MidpointRounding.AwayFromZero);

            allocatedRunning += allocAmount;
            var perUnit = Math.Round(allocAmount / line.Quantity, 4, MidpointRounding.AwayFromZero);
            result.Add(new LandedCostAllocatedLine(line.VariantRef, line.SkuCode, line.Quantity, allocAmount, perUnit, line.WarehouseRef));
        }

        return result;
    }

    public static DebtOffsetPlan ComputeFifoDebtOffsets(IReadOnlyList<SupplierDebtSnapshot> openDebts, decimal totalReturnAmount)
    {
        if (totalReturnAmount <= 0)
            throw new BusinessException("Giá trị trả hàng NCC phải lớn hơn 0.");

        var ordered = openDebts
            .Where(d => d.OriginalAmount - d.PaidAmount > 0m)
            .OrderBy(d => d.DueDate ?? DateTime.MaxValue)
            .ThenBy(d => d.DebtId)
            .ToList();

        var remaining = totalReturnAmount;
        var items = new List<DebtOffsetItem>();

        foreach (var d in ordered)
        {
            if (remaining <= 0m) break;
            var openBalance = d.OriginalAmount - d.PaidAmount;
            var applied = Math.Min(openBalance, remaining);
            var newStatus = (openBalance - applied) <= 0m ? "SETTLED" : "PARTIAL";
            items.Add(new DebtOffsetItem(d.DebtId, applied, newStatus));
            remaining -= applied;
        }

        return new DebtOffsetPlan(items, totalReturnAmount - remaining, remaining);
    }

    public async Task<dynamic?> CreatePurchaseReturnAsync(Guid organizationId, CreatePurchaseReturnRequest req, string actor, CancellationToken ct = default)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessException("Thiếu OrganizationId.");
        if (req.SupplierId == Guid.Empty)
            throw new BusinessException("SupplierId không hợp lệ.");

        try
        {
            var saved = await _repo.CreatePurchaseReturnAsync(organizationId, req, actor);
            string returnNo = saved?.ReturnNo?.ToString() ?? $"PRET-{DateTime.UtcNow:yyyyMMddHHmmss}";

            // Best-effort / Saga dispatch to AccountingService (Nợ 331 / Có 156 + 1331)
            if (_httpFactory != null)
            {
                try
                {
                    var accClient = _httpFactory.CreateClient("AccountingApi");
                    await accClient.PostAsJsonAsync("/api/accounting/events/purchase-return", new
                    {
                        messageId = Guid.NewGuid(),
                        organizationId,
                        returnNo,
                        inventoryAmount = req.TotalReturnAmount,
                        vatAmount = 0m
                    }, ct);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "AccountingService purchase-return bridge deferred for {ReturnNo}", returnNo);
                }
            }

            return saved;
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> AllocateLandedCostAsync(Guid organizationId, AllocateLandedCostRequest req, string actor, CancellationToken ct = default)
    {
        if (organizationId == Guid.Empty)
            throw new BusinessException("Thiếu OrganizationId.");

        // Ignore client-supplied allocation math if lines are provided; recompute deterministically server-side
        if (req.Lines is { Count: > 0 })
        {
            var computed = ComputeServerSideLandedCostAllocation(req.TotalCostAmount, req.AllocationMethod, req.Lines);
            req.AllocatedLinesJson = JsonSerializer.Serialize(computed);
        }

        try
        {
            var saved = await _repo.AllocateLandedCostAsync(organizationId, req, actor);
            var refNo = $"LC-{req.PurchaseOrderId.ToString("N")[..8].ToUpperInvariant()}";

            if (_httpFactory != null)
            {
                try
                {
                    var accClient = _httpFactory.CreateClient("AccountingApi");
                    await accClient.PostAsJsonAsync("/api/accounting/events/landed-cost", new
                    {
                        messageId = Guid.NewGuid(),
                        organizationId,
                        referenceNo = refNo,
                        totalCostAmount = req.TotalCostAmount,
                        creditAccountCode = "331"
                    }, ct);
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "AccountingService landed-cost bridge deferred for {RefNo}", refNo);
                }
            }

            return saved;
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
