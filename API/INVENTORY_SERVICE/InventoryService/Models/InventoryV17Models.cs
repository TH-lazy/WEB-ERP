using System.ComponentModel.DataAnnotations;

namespace InventoryService.Models
{
    public sealed class BulkReserveLineDto
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        [Required] public string WarehouseRef { get; set; } = "HCM-MAIN";
        public int RefLine { get; set; } = 1;
        public Guid VariantRef { get; set; }
        public string? SkuCode { get; set; }
        [Range(0.001, 1_000_000)] public decimal Qty { get; set; }
    }

    public sealed class BulkReserveRequest
    {
        public Guid? SagaId { get; set; }
        [Required] public string RefNo { get; set; } = string.Empty;
        [Required, MinLength(1)] public List<BulkReserveLineDto> Lines { get; set; } = new();
    }

    public sealed class QuickStockInRequest
    {
        public Guid? IdempotencyKey { get; set; }
        public string? WarehouseRef { get; set; }
        public Guid VariantRef { get; set; }
        public Guid? ProductRef { get; set; }
        [Required] public string SkuCode { get; set; } = string.Empty;
        [Required] public string ProductName { get; set; } = string.Empty;
        [Range(0.001, 1_000_000)] public decimal Qty { get; set; }
        [Range(0, 100_000_000_000)] public decimal UnitCost { get; set; }
        public string? Note { get; set; }
    }

    public sealed class UpsertRmaTicketRequest
    {
        public Guid? RmaId { get; set; }
        public string? OrderNo { get; set; }
        public string? SerialNo { get; set; }
        public string? SkuCode { get; set; }
        [Required] public string ProductName { get; set; } = string.Empty;
        [Required] public string CustomerName { get; set; } = string.Empty;
        public string? CustomerPhone { get; set; }
        [Required] public string IssueSummary { get; set; } = string.Empty;
        public string ResolutionType { get; set; } = "REPAIR";
        public string? ReplacementSerialNo { get; set; }
        public string Status { get; set; } = "RECEIVED";
        public decimal EstimatedCost { get; set; }
    }

    public sealed class AssemblyComponentLineDto
    {
        public Guid? VariantRef { get; set; }
        public string? SkuCode { get; set; }
        [Range(0.001, 1_000_000)] public decimal Qty { get; set; } = 1m;
    }

    public sealed class CreateAssemblyOrderRequest
    {
        public Guid? IdempotencyKey { get; set; }
        [Required] public string WarehouseRef { get; set; } = string.Empty;
        public Guid FinishedVariantRef { get; set; }
        [Required] public string FinishedSkuCode { get; set; } = string.Empty;
        [Required] public string FinishedProductName { get; set; } = string.Empty;
        [Range(0.001, 100_000)] public decimal QuantityToBuild { get; set; } = 1m;
        public List<AssemblyComponentLineDto>? Components { get; set; }
        public string ComponentsJson { get; set; } = "[]";
        [Range(0, 100_000_000_000)] public decimal TotalComponentCost { get; set; }
        [Range(0, 100_000_000_000)] public decimal LaborOverheadCost { get; set; }
        public string? Notes { get; set; }
    }
}
