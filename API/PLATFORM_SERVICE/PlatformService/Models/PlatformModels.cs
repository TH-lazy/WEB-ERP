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
}
