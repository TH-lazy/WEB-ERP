namespace InventoryService.Services;

public sealed record QuickStockInCostLayerEntry(
    Guid IdempotencyKey,
    decimal InitialQty,
    decimal RemainingQty,
    decimal UnitCost,
    decimal TotalValue,
    string? LotNumber,
    string SourceDocType,
    bool IsIdempotentReplay);

/// <summary>
/// V17.2 (GAP-P03): Mô hình hóa quy tắc tạo lớp giá vốn InventoryCostLayers nguyên tử & idempotent cho QuickStockIn.
/// </summary>
public sealed class QuickStockInCostLayerTracker
{
    private readonly Dictionary<Guid, QuickStockInCostLayerEntry> _byKey = new();
    private readonly List<QuickStockInCostLayerEntry> _layers = new();

    public IReadOnlyList<QuickStockInCostLayerEntry> Layers => _layers;

    public QuickStockInCostLayerEntry RecordReceipt(Guid idempotencyKey, decimal qty, decimal unitCost, string? lotNumber = null)
    {
        if (qty <= 0) throw new ArgumentOutOfRangeException(nameof(qty), "Qty must be positive.");
        if (unitCost < 0) throw new ArgumentOutOfRangeException(nameof(unitCost), "UnitCost cannot be negative.");

        if (idempotencyKey != Guid.Empty && _byKey.TryGetValue(idempotencyKey, out var existing))
        {
            return existing with { IsIdempotentReplay = true };
        }

        var entry = new QuickStockInCostLayerEntry(
            IdempotencyKey: idempotencyKey,
            InitialQty: qty,
            RemainingQty: qty,
            UnitCost: unitCost,
            TotalValue: Math.Round(qty * unitCost, 2, MidpointRounding.AwayFromZero),
            LotNumber: string.IsNullOrWhiteSpace(lotNumber) ? null : lotNumber.Trim(),
            SourceDocType: "QUICK_IN",
            IsIdempotentReplay: false);

        if (idempotencyKey != Guid.Empty)
        {
            _byKey[idempotencyKey] = entry;
        }
        _layers.Add(entry);
        return entry;
    }
}
