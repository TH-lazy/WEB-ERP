using System.ComponentModel.DataAnnotations;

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
        public string? ApproverRolesCsv { get; set; }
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
        public string DeploymentModel { get; set; } = "SINGLE_STORE";
        public string AdminUxMode { get; set; } = "FULL_ERP";
        public string EffectiveStatus { get; set; } = "ACTIVE";
        public string AccessMode { get; set; } = "FULL";
        public string BillingCycle { get; set; } = "YEARLY";
        public DateTime EffectiveFromUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public int DaysRemaining { get; set; }
        public int DaysPastExpiry { get; set; }
        public int GraceDays { get; set; } = 7;
        public int ReadOnlyAfterGraceDays { get; set; } = 23;
        public int MaxUsers { get; set; }
        public int MaxBranches { get; set; }
        public int MaxWarehouses { get; set; }
        public int MaxProducts { get; set; }
        public int MaxStorageMb { get; set; }
        public int MaxIndustries { get; set; } = 1;
        public int UsedUsers { get; set; }
        public int UsedBranches { get; set; }
        public int UsedWarehouses { get; set; }
        public int UsedProducts { get; set; }
        public int UsedStorageMb { get; set; }
        public Dictionary<string, bool> Features { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public class UpsertPlanRequest
    {
        [Required(ErrorMessage = "Mã gói dịch vụ là bắt buộc.")]
        [StringLength(50, MinimumLength = 2)]
        public string PlanCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên gói dịch vụ là bắt buộc.")]
        [StringLength(150, MinimumLength = 2)]
        public string PlanName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        [RegularExpression("^(SINGLE_STORE|MULTI_BRANCH|ENTERPRISE)$", ErrorMessage = "DeploymentModel phải là SINGLE_STORE, MULTI_BRANCH hoặc ENTERPRISE.")]
        public string DeploymentModel { get; set; } = "SINGLE_STORE";

        [Range(0, double.MaxValue, ErrorMessage = "Giá tháng không được âm.")]
        public decimal PriceMonthlyVnd { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá năm không được âm.")]
        public decimal PriceYearlyVnd { get; set; }

        [Range(1, 1000000)]
        public int MaxUsers { get; set; } = 10;

        [Range(1, 100000)]
        public int MaxBranches { get; set; } = 1;

        [Range(1, 100000)]
        public int MaxWarehouses { get; set; } = 2;

        [Range(1, 10000000)]
        public int MaxProducts { get; set; } = 3000;

        [Range(1, 100000000)]
        public int MaxStorageMb { get; set; } = 2048;

        [Range(1, 50)]
        public int MaxIndustries { get; set; } = 1;

        [Range(0, 365)]
        public int TrialDays { get; set; } = 14;

        [Range(0, 365)]
        public int DefaultGraceDays { get; set; } = 7;

        [Range(0, 365)]
        public int LockLoginAfterGraceDays { get; set; } = 23;

        public bool IncludesAccounting { get; set; }
        public bool IncludesWorkflow { get; set; }
        public bool IncludesEcosystem { get; set; }

        [Range(0, 10000)]
        public int SortOrder { get; set; } = 10;

        public bool IsActive { get; set; } = true;
    }

    public class UpsertPlanEntitlementRequest
    {
        [Required(ErrorMessage = "Mã gói dịch vụ là bắt buộc.")]
        [StringLength(50, MinimumLength = 2)]
        public string PlanCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mã tính năng là bắt buộc.")]
        [StringLength(100, MinimumLength = 2)]
        public string FeatureCode { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }

        [Range(0, int.MaxValue)]
        public int? QuotaLimit { get; set; }
    }

    public class CreatePlanChangeRequest
    {
        [StringLength(50)]
        public string? OrganizationCode { get; set; }

        [Required(ErrorMessage = "Mã gói yêu cầu là bắt buộc.")]
        [StringLength(50, MinimumLength = 2)]
        public string RequestedPlanCode { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(MONTHLY|YEARLY)$", ErrorMessage = "Chu kỳ thanh toán phải là MONTHLY hoặc YEARLY.")]
        public string RequestedCycle { get; set; } = "YEARLY";

        [Required]
        [RegularExpression("^(UPGRADE|DOWNGRADE|RENEW|TRIAL_CONVERT)$", ErrorMessage = "RequestType không hợp lệ.")]
        public string RequestType { get; set; } = "UPGRADE";

        [StringLength(500)]
        public string? RequestNote { get; set; }
    }

    public class ReviewPlanChangeRequest
    {
        [Required]
        [RegularExpression("^(APPROVED|REJECTED)$", ErrorMessage = "Decision phải là APPROVED hoặc REJECTED.")]
        public string Decision { get; set; } = "APPROVED";

        [StringLength(500)]
        public string? ReviewNote { get; set; }

        [Range(1, 3650)]
        public int DurationDays { get; set; } = 365;
    }
}
