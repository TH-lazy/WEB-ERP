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
    }

    public class AccountingOrderReturnedEvent
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string ReturnNo { get; set; } = string.Empty;
        public decimal RefundAmount { get; set; }
    }
}
