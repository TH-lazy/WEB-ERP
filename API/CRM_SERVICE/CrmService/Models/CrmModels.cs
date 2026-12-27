namespace CrmService.Models
{
    public class CreateCustomerGroupRequest
    {
        public string GroupCode { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public decimal DiscountPercent { get; set; }
        public int MinPoints { get; set; }
    }

    public class UpdateCustomerGroupRequest
    {
        public string GroupName { get; set; } = string.Empty;
        public decimal DiscountPercent { get; set; }
        public int MinPoints { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateCustomerRequest
    {
        public string CustomerCode { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? IdentityNo { get; set; }
        public string? OldIdentityNo { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; } // MALE | FEMALE | OTHER
        public string? PermanentAddress { get; set; }
        public DateTime? IdentityIssuedDate { get; set; }
        public string? IdentityIssuedPlace { get; set; }
        public string CustomerType { get; set; } = "INDIVIDUAL"; // INDIVIDUAL | BUSINESS | DEALER_BUILDER
        public string? CompanyName { get; set; }
        public string? TaxCode { get; set; }
        public string? InvoiceEmail { get; set; }
        public decimal CreditLimit { get; set; }
        public string LoyaltyTier { get; set; } = "BRONZE";
        public string? PreferenceNotes { get; set; }
        public Guid? GroupId { get; set; }
        public Guid? OrganizationId { get; set; }
        public string? AddressLine { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateCustomerRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? IdentityNo { get; set; }
        public string? OldIdentityNo { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string? Gender { get; set; } // MALE | FEMALE | OTHER
        public string? PermanentAddress { get; set; }
        public DateTime? IdentityIssuedDate { get; set; }
        public string? IdentityIssuedPlace { get; set; }
        public string CustomerType { get; set; } = "INDIVIDUAL";
        public string? CompanyName { get; set; }
        public string? TaxCode { get; set; }
        public string? InvoiceEmail { get; set; }
        public decimal CreditLimit { get; set; }
        public string LoyaltyTier { get; set; } = "BRONZE";
        public string? PreferenceNotes { get; set; }
        public Guid? GroupId { get; set; }
        public string? AddressLine { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class AdjustLoyaltyRequest
    {
        public string TxnType { get; set; } = "EARN"; // EARN | REDEEM | ADJUST
        public int PointsDelta { get; set; }
        public string? RefOrderNo { get; set; }
        public string? Notes { get; set; }
    }

    public class PayDebtRequest
    {
        public decimal PayAmount { get; set; }
    }

    public class SyncStorefrontCustomerRequest
    {
        public Guid OrganizationId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Username { get; set; }
        public string? AddressLine { get; set; }
    }

    public class EcosystemLoyaltyTransactRequest
    {
        public Guid EcosystemId { get; set; }
        public string CustomerIdentityRef { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public Guid SourceOrganizationId { get; set; }
        public string SourceOrganizationCode { get; set; } = string.Empty;
        public string TxnType { get; set; } = "EARN"; // EARN | REDEEM | ADJUST
        public int PointsDelta { get; set; }
        public string? OrderRef { get; set; }
        public string? Notes { get; set; }
    }

    public class OrderPaidEventRequest
    {
        public Guid MessageId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = "STORE";
        public Guid? EcosystemId { get; set; }
        public string? CustomerIdentityRef { get; set; }
        public string? CustomerName { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal PaidAmount { get; set; }
    }

    public class OrderReturnedEventRequest
    {
        public Guid MessageId { get; set; }
        public string ReturnNo { get; set; } = string.Empty;
        public string OrderNo { get; set; } = string.Empty;
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = "STORE";
        public Guid? EcosystemId { get; set; }
        public string? CustomerIdentityRef { get; set; }
        public decimal RefundAmount { get; set; }
    }

    public class UpsertCustomerAddressRequest
    {
        public Guid? AddressId { get; set; }
        public string Label { get; set; } = "Nhà riêng";
        public string RecipientName { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string AddressLine { get; set; } = string.Empty;
        public string? Ward { get; set; }
        public string? District { get; set; }
        public string? City { get; set; }
        public bool IsDefault { get; set; }
    }
}
