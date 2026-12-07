namespace PlatformService.Models
{
    public class NotificationEventRequest
    {
        public Guid? MessageId { get; set; }
        public Guid OrganizationId { get; set; }
        public string? RecipientRef { get; set; }
        public string Channel { get; set; } = "IN_APP";
        public string Category { get; set; } = "SYSTEM";
        public string Severity { get; set; } = "INFO";
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string? ReferenceType { get; set; }
        public string? ReferenceNo { get; set; }
    }

    public class ChangePlanRequest
    {
        public Guid? OrganizationId { get; set; }
        public string? OrganizationCode { get; set; }
        public string PlanCode { get; set; } = "GROWTH";
        public string BillingCycle { get; set; } = "MONTHLY";
    }

    public class SubmitApprovalRequest
    {
        public Guid? OrganizationId { get; set; }
        public string WorkflowCode { get; set; } = "PO_HIGH_VALUE";
        public string DocumentNo { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string? RequestedBy { get; set; }
    }

    public class DecideApprovalRequest
    {
        public string Decision { get; set; } = "APPROVE";
        public string? Actor { get; set; }
        public string? Comment { get; set; }
    }

    public class StoredFileDto
    {
        public Guid FileId { get; set; }
        public Guid OrganizationId { get; set; }
        public string Category { get; set; } = "DOCUMENT";
        public string OriginalFileName { get; set; } = string.Empty;
        public string StoredPath { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/octet-stream";
        public long SizeBytes { get; set; }
        public string Sha256Hash { get; set; } = string.Empty;
        public string? ReferenceType { get; set; }
        public string? ReferenceId { get; set; }
        public string UploadedBy { get; set; } = "system";
        public DateTime CreatedAtUtc { get; set; }
    }

    public class IssueLicenseRequest
    {
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = string.Empty;
        public string PlanCode { get; set; } = "STARTER";
        public string Status { get; set; } = "ACTIVE";
        public string BillingCycle { get; set; } = "YEARLY";
        public int DurationDays { get; set; } = 365;
        public int GraceDays { get; set; } = 7;
        public int? MaxUsersOverride { get; set; }
        public int? MaxBranchesOverride { get; set; }
        public int? MaxWarehousesOverride { get; set; }
        public int? MaxProductsOverride { get; set; }
        public int? MaxStorageMbOverride { get; set; }
        public string? CustomEntitlementsJson { get; set; }
        public string? Notes { get; set; }
    }

    public class QuotaCheckRequest
    {
        public Guid OrganizationId { get; set; }
        public string MetricCode { get; set; } = "USERS"; // USERS | BRANCHES | WAREHOUSES | PRODUCTS | STORAGE_MB
        public int Delta { get; set; } = 1;
        public bool CommitIncrement { get; set; } = true;
    }

    public class EffectiveLicenseDto
    {
        public Guid LicenseId { get; set; }
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = string.Empty;
        public string LicenseKey { get; set; } = string.Empty;
        public string PlanCode { get; set; } = "STARTER";
        public string PlanName { get; set; } = string.Empty;
        public string EffectiveStatus { get; set; } = "ACTIVE";
        public string BillingCycle { get; set; } = "YEARLY";
        public DateTime EffectiveFromUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public int DaysRemaining { get; set; }
        public int MaxUsers { get; set; }
        public int MaxBranches { get; set; }
        public int MaxWarehouses { get; set; }
        public int MaxProducts { get; set; }
        public int MaxStorageMb { get; set; }
        public int UsedUsers { get; set; }
        public int UsedBranches { get; set; }
        public int UsedWarehouses { get; set; }
        public int UsedProducts { get; set; }
        public int UsedStorageMb { get; set; }
        public Dictionary<string, bool> Features { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
