namespace PurchaseService.Models
{
    public class CreateSupplierCategoryRequest
    {
        public string CategoryCode { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public string? DefaultInspectionPolicy { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateSupplierCategoryRequest
    {
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
        public string? DefaultInspectionPolicy { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateSupplierRequest
    {
        public string SupplierCode { get; set; } = string.Empty;
        public string SupplierName { get; set; } = string.Empty;
        public Guid? CategoryId { get; set; }
        public Guid? OrganizationId { get; set; }
        public string? TaxCode { get; set; }
        public string? ContactName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? BillingEmail { get; set; }
        public string? AddressLine { get; set; }
        public int PaymentTermDays { get; set; } = 30;
        public decimal CreditLimit { get; set; }
        public decimal Rating { get; set; } = 4.8m;
        public int LeadTimeDays { get; set; } = 3;
        public decimal MinOrderValue { get; set; }
        public string DefaultPaymentMethod { get; set; } = "BANK_TRANSFER";
        public string CooperationStatus { get; set; } = "ACTIVE";
        public string? BankAccountNo { get; set; }
        public string? BankName { get; set; }
        public string? WarrantyPolicyNotes { get; set; }
    }

    public class UpdateSupplierRequest
    {
        public string SupplierName { get; set; } = string.Empty;
        public Guid? CategoryId { get; set; }
        public string? TaxCode { get; set; }
        public string? ContactName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? BillingEmail { get; set; }
        public string? AddressLine { get; set; }
        public int PaymentTermDays { get; set; } = 30;
        public decimal CreditLimit { get; set; }
        public decimal Rating { get; set; } = 4.8m;
        public int LeadTimeDays { get; set; } = 3;
        public decimal MinOrderValue { get; set; }
        public string DefaultPaymentMethod { get; set; } = "BANK_TRANSFER";
        public string? CooperationStatus { get; set; }
        public string? BankAccountNo { get; set; }
        public string? BankName { get; set; }
        public string? WarrantyPolicyNotes { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreatePoLineRequest
    {
        public Guid ProductRef { get; set; }
        public Guid VariantRef { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string UnitCodeSnapshot { get; set; } = "PCS";
        public decimal OrderedQty { get; set; }
        public decimal UnitCost { get; set; }
    }

    public class CreatePurchaseOrderRequest
    {
        public Guid OrganizationId { get; set; } = Guid.Parse("60000000-0000-0000-0000-000000000001");
        public string WarehouseRef { get; set; } = "HCM-MAIN";
        public Guid SupplierId { get; set; }
        public DateTime? ExpectedDate { get; set; }
        public string? Remarks { get; set; }
        public string? CreatedBy { get; set; } = "system";
        public List<CreatePoLineRequest> Lines { get; set; } = new();
    }

    public class UpdatePoStatusRequest
    {
        public string PoStatus { get; set; } = "RECEIVED";
    }

    public class RecordPoReceiptLineRequest
    {
        public Guid VariantRef { get; set; }
        public decimal ReceivedQty { get; set; }
    }

    public class RecordPoReceiptRequest
    {
        public string PoNo { get; set; } = string.Empty;
        public List<RecordPoReceiptLineRequest> Lines { get; set; } = new();
    }

    public class PaySupplierDebtRequest
    {
        public decimal PayAmount { get; set; }
        public string PaymentMethod { get; set; } = "BANK_TRANSFER";
        public string? ReferenceNo { get; set; }
    }
}
