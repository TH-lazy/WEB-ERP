namespace AccountingService.Models
{
    public class JournalLineInput
    {
        public string AccountCode { get; set; } = string.Empty;
        public decimal DebitAmount { get; set; }
        public decimal CreditAmount { get; set; }
        public string? LineNote { get; set; }
    }

    public class PostJournalRequest
    {
        public Guid? OrganizationId { get; set; }
        public DateTime? EntryDate { get; set; }
        public string SourceType { get; set; } = "MANUAL";
        public string? ReferenceNo { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? CreatedBy { get; set; }
        public List<JournalLineInput> Lines { get; set; } = new();
    }

    public class AccountingOrderPaidEvent
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public decimal GrandTotal { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal CogsAmount { get; set; }
        public string PaymentMethod { get; set; } = "BANK_TRANSFER";
        public bool IncludeCogs { get; set; } = true;
    }

    public class AccountingOrderShippedEvent
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public string ShipmentNo { get; set; } = string.Empty;
        public decimal CogsAmount { get; set; }
        public decimal OrderGrandTotal { get; set; }
        public decimal OrderTaxAmount { get; set; }
        public decimal OrderPaidAmount { get; set; }
        public bool IsFinalShipment { get; set; }
    }

    public class AccountingGrnReceivedEvent
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string GrnNo { get; set; } = string.Empty;
        public string? PoNo { get; set; }
        public decimal TotalInventoryValue { get; set; }
        public string? Notes { get; set; }
    }

    public class AccountingOrderReturnedEvent
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string ReturnNo { get; set; } = string.Empty;
        public decimal RefundAmount { get; set; }
        public decimal? NetReturnRevenue { get; set; }
        public decimal ReturnTaxAmount { get; set; }
        public decimal ReturnedCogsAmount { get; set; }
        public string RestockType { get; set; } = "SELLABLE";
        public string RefundMethod { get; set; } = "BANK_TRANSFER";
    }

    public class AccountingPurchaseReturnEvent
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string ReturnNo { get; set; } = string.Empty;
        public decimal InventoryAmount { get; set; }
        public decimal VatAmount { get; set; }
        public DateTime? EntryDate { get; set; }
    }

    public class AccountingLandedCostEvent
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string ReferenceNo { get; set; } = string.Empty;
        public decimal TotalCostAmount { get; set; }
        public string CreditAccountCode { get; set; } = "331";
        public DateTime? EntryDate { get; set; }
    }
}
