namespace InventoryService.Models
{
    public class InventoryBalance
    {
        public string? WarehouseRef { get; set; }
        public string? WarehouseName { get; set; }
        public string? LocationCode { get; set; }
        public Guid VariantRef { get; set; }

        public string? SkuCode { get; set; }
        public string? ProductNameSnapshot { get; set; }
        public string? VariantNameSnapshot { get; set; }
        public string? StockUnitCodeSnapshot { get; set; }

        public decimal QtyOnHand { get; set; }
        public decimal QtyReserved { get; set; }
        public decimal QtyAvailable { get; set; }
        public decimal AvgCost { get; set; }

        public DateTime UpdatedAtUtc { get; set; }
        public byte[]? RowVersion { get; set; }
    }

    public class InventoryBalanceDto
    {
        public string WarehouseRef { get; set; } = string.Empty;
        public string SkuCode { get; set; } = string.Empty;
        public Guid VariantRef { get; set; }
        public decimal QtyOnHand { get; set; }
        public decimal QtyReserved { get; set; }
        public decimal AvgCost { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public class InventoryTxn
    {
        public long TxnId { get; set; }
        public string RefDomain { get; set; } = string.Empty;
        public string RefNo { get; set; } = string.Empty;
        public int RefLine { get; set; }
        public string WarehouseRef { get; set; } = string.Empty;
        public Guid VariantRef { get; set; }
        public decimal QtyDelta { get; set; }
        public decimal CostDelta { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class ReserveRequest
    {
        public Guid MessageId { get; set; }
        public Guid? SagaId { get; set; }
        public Guid? OrganizationId { get; set; }
        public string RefNo { get; set; } = string.Empty;
        public string WarehouseRef { get; set; } = string.Empty;
        public int RefLine { get; set; }
        public Guid VariantRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public int LeaseTtlMinutes { get; set; } = 5;
    }

    public class CommitReservationLeaseRequest
    {
        public Guid OrganizationId { get; set; }
        public Guid SagaId { get; set; }
        public Guid OrderId { get; set; }
    }

    public class ReleaseRequest
    {
        public Guid MessageId { get; set; }
        public string RefNo { get; set; } = string.Empty;
        public string WarehouseRef { get; set; } = string.Empty;
        public int RefLine { get; set; }
        public Guid VariantRef { get; set; }
        public decimal Qty { get; set; }
    }

    public class IssueRequest
    {
        public Guid MessageId { get; set; }
        public string RefNo { get; set; } = string.Empty;
        public string WarehouseRef { get; set; } = string.Empty;
        public int RefLine { get; set; }
        public Guid VariantRef { get; set; }
        public decimal Qty { get; set; }
        public string? CostingMethodOverride { get; set; }
        public string? SerialNo { get; set; }
        public string? LotNumber { get; set; }
        public bool ConsumeReservation { get; set; } = true;
    }

    public class CostAllocationItem
    {
        public Guid? CostLayerId { get; set; }
        public string SourceDocumentNo { get; set; } = string.Empty;
        public decimal AllocatedQty { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalCost { get; set; }
    }

    public class IssueCostResponse
    {
        public decimal IssuedQty { get; set; }
        public decimal TotalCost { get; set; }
        public decimal EffectiveUnitCost { get; set; }
        public string CostingMethodUsed { get; set; } = "FIFO";
        public decimal RemainingAvgCost { get; set; }
        public decimal NextFifoUnitCost { get; set; }
        public bool IdempotentReplay { get; set; }
        public List<CostAllocationItem> Allocations { get; set; } = new();
    }

    public class ReceiptPoLineRequest
    {
        public Guid VariantRef { get; set; }
        public Guid ProductRef { get; set; }
        public decimal LineQty { get; set; }
        public decimal UnitCost { get; set; }
        public decimal LandedCostPerUnit { get; set; }
        public string? LotNumber { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string? SerialNo { get; set; }
    }

    public class ReceiptPoRequest
    {
        public Guid WarehouseId { get; set; }
        public Guid LocationId { get; set; }
        public Guid OrganizationId { get; set; }
        public string BusinessDocNo { get; set; } = string.Empty;
        public string? Remarks { get; set; }
        public string? CreatedBy { get; set; } = "system";
        public List<ReceiptPoLineRequest> Lines { get; set; } = new();
    }

    public class ReceiptPoResponse
    {
        public string DocumentNo { get; set; } = string.Empty;
        public string TxnCode { get; set; } = string.Empty;
        public int LineCount { get; set; }
        public string? PurchaseOrderStatus { get; set; }
    }

    public class ReturnRestockRequest
    {
        public string RefNo { get; set; } = string.Empty;
        public string WarehouseRef { get; set; } = string.Empty;
        public Guid VariantRef { get; set; }
        public decimal Qty { get; set; }
        public string RestockType { get; set; } = "SELLABLE"; // SELLABLE | DAMAGED
        public string? Reason { get; set; }
        public decimal? OriginalUnitCost { get; set; }
    }

    public class BuybackReceiveRequest
    {
        public string RefNo { get; set; } = string.Empty;
        public Guid OrganizationId { get; set; }
        public string WarehouseRef { get; set; } = string.Empty;
        public Guid ProductRef { get; set; }
        public Guid VariantRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "CHI";
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; }
        public string? Reason { get; set; }
    }

    public class UpsertWarehouseRequest
    {
        public Guid? WarehouseId { get; set; }
        public Guid OrganizationId { get; set; }
        public string WarehouseCode { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public string WarehouseType { get; set; } = "SALES"; // SALES | WARRANTY_RMA | DAMAGED_CLEARANCE | TRANSIT | COLD_STORAGE
        public string? AddressLine { get; set; }
        public string? ContactName { get; set; }
        public string? PhoneNumber { get; set; }
        public bool IsDefaultWarehouse { get; set; }
        public bool AllowNegativeStock { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateStockTransferRequest
    {
        public Guid OrganizationId { get; set; }
        public Guid FromWarehouseId { get; set; }
        public Guid ToWarehouseId { get; set; }
        public Guid VariantRef { get; set; }
        public decimal Qty { get; set; }
        public string? Notes { get; set; }
        public string? CreatedBy { get; set; } = "system";
    }

    public class CreateStockAdjustmentRequest
    {
        public Guid OrganizationId { get; set; }
        public Guid WarehouseId { get; set; }
        public string? WarehouseRef { get; set; }
        public Guid VariantRef { get; set; }
        public decimal CountedQty { get; set; }
        public Guid? IdempotencyKey { get; set; }
        public string? Reason { get; set; }
        public string? CreatedBy { get; set; } = "system";
    }

    public class RegisterSerialRequest
    {
        public Guid OrganizationId { get; set; }
        public Guid WarehouseId { get; set; }
        public Guid VariantRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string SerialNo { get; set; } = string.Empty;
        public string? ReceiptDocNo { get; set; }
        public int WarrantyMonths { get; set; } = 12;
    }

    public class AssignSerialRequest
    {
        public string SerialNo { get; set; } = string.Empty;
        public string OrderNo { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
    }

    public class AllocateFefoRequest
    {
        public Guid WarehouseId { get; set; }
        public Guid VariantRef { get; set; }
        public decimal QtyNeeded { get; set; }
    }

    public class CatalogSnapshotSyncRequest
    {
        public Guid ProductId { get; set; }
        public Guid ProductVariantId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string VariantCode { get; set; } = string.Empty;
        public string? Sku { get; set; }
        public string? Barcode { get; set; }
        public string ProductNameSnapshot { get; set; } = string.Empty;
        public string VariantNameSnapshot { get; set; } = string.Empty;
        public string BaseUnitCode { get; set; } = "PCS";
    }

    public class StorageLocationDto
    {
        public Guid LocationId { get; set; }
        public Guid WarehouseId { get; set; }
        public string WarehouseCode { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public string LocationCode { get; set; } = string.Empty;
        public string LocationName { get; set; } = string.Empty;
        public string LocationType { get; set; } = "SHELF";
        public Guid? ParentLocationId { get; set; }
        public int? SequenceNo { get; set; }
        public bool IsPickable { get; set; } = true;
        public bool IsSellable { get; set; } = true;
        public bool IsQuarantine { get; set; }
        public bool IsActive { get; set; } = true;
        public int SkuCount { get; set; }
        public decimal TotalQtyOnHand { get; set; }
    }

    public class UpsertStorageLocationRequest
    {
        public Guid? LocationId { get; set; }
        public Guid WarehouseId { get; set; }
        public string LocationCode { get; set; } = string.Empty;
        public string LocationName { get; set; } = string.Empty;
        public string LocationType { get; set; } = "SHELF";
        public Guid? ParentLocationId { get; set; }
        public int? SequenceNo { get; set; }
        public bool IsPickable { get; set; } = true;
        public bool IsSellable { get; set; } = true;
        public bool IsQuarantine { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class ProductWarehouseLocationDto
    {
        public Guid InventoryBalanceId { get; set; }
        public Guid WarehouseId { get; set; }
        public string WarehouseCode { get; set; } = string.Empty;
        public string WarehouseName { get; set; } = string.Empty;
        public Guid? LocationId { get; set; }
        public string LocationCode { get; set; } = string.Empty;
        public string LocationName { get; set; } = string.Empty;
        public string LocationType { get; set; } = string.Empty;
        public Guid ProductRef { get; set; }
        public Guid VariantRef { get; set; }
        public Guid StockUnitRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string ProductNameSnapshot { get; set; } = string.Empty;
        public string VariantNameSnapshot { get; set; } = string.Empty;
        public string StockUnitCodeSnapshot { get; set; } = "PCS";
        public decimal QtyOnHand { get; set; }
        public decimal QtyReserved { get; set; }
        public decimal QtyAllocated { get; set; }
        public decimal QtyBlocked { get; set; }
        public decimal QtyAvailable { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class AssignStockLocationRequest
    {
        public Guid WarehouseId { get; set; }
        public Guid VariantRef { get; set; }
        public Guid? FromLocationId { get; set; }
        public Guid TargetLocationId { get; set; }
        public decimal? MoveQty { get; set; }
        public Guid? StockUnitRef { get; set; }
    }

    public class AssignStockLocationResult
    {
        public Guid WarehouseId { get; set; }
        public Guid VariantRef { get; set; }
        public Guid StockUnitRef { get; set; }
        public Guid? FromLocationId { get; set; }
        public Guid TargetLocationId { get; set; }
        public string TargetLocationCode { get; set; } = string.Empty;
        public string TargetLocationName { get; set; } = string.Empty;
        public decimal MovedQty { get; set; }
        public string Mode { get; set; } = "MOVED";
    }
}
