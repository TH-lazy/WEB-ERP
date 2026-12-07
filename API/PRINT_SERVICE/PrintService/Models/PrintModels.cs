using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace PrintService.Models
{
    public sealed class DatasetSchemaDto
    {
        public string DatasetCode { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string TemplateKind { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string SchemaFieldsJson { get; set; } = "[]";
        public string SamplePayloadJson { get; set; } = "{}";
        public string AllowedIndustriesJson { get; set; } = "[\"*\"]";
        public bool IsActive { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class PrintTemplateSummaryDto
    {
        public Guid TemplateId { get; set; }
        public Guid? OrganizationId { get; set; }
        public string ScopeLevel { get; set; } = "SYSTEM";
        public string? ScopeTargetCode { get; set; }
        public Guid? OwnerUserId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DatasetCode { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string TemplateKind { get; set; } = "DOCUMENT";
        public string EngineType { get; set; } = "REPORT_IR";
        public string IndustryCode { get; set; } = "*";
        public string PaperSize { get; set; } = "A5";
        public Guid? ActiveVersionId { get; set; }
        public bool IsDefault { get; set; }
        public bool IsSystemLocked { get; set; }
        public bool IsActive { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public string? RowVersionHex { get; set; }
        public int? ActiveVersionNo { get; set; }
        public string? ActiveVersionStatus { get; set; }
        public string? ActivePaperConfigJson { get; set; }
        public string? ActiveLayoutJson { get; set; }
        public Guid? ActiveBtwFileId { get; set; }
        public string? ActiveBtwFileName { get; set; }
        public string? ActiveChecksumSha256 { get; set; }
        public Guid? LatestDraftVersionId { get; set; }
    }

    public sealed class PrintTemplateVersionDto
    {
        public Guid VersionId { get; set; }
        public Guid TemplateId { get; set; }
        public int VersionNo { get; set; }
        public string Status { get; set; } = "DRAFT";
        public string EngineType { get; set; } = "REPORT_IR";
        public string PaperConfigJson { get; set; } = "{}";
        public string LayoutJson { get; set; } = "{}";
        public Guid? BtwFileId { get; set; }
        public string? BtwFileName { get; set; }
        public string? RequiredFieldsJson { get; set; }
        public string ChecksumSha256 { get; set; } = string.Empty;
        public string? ChangeSummary { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public string? PublishedBy { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
    }

    public sealed class PrintTemplateDetailDto
    {
        public PrintTemplateSummaryDto Template { get; set; } = new();
        public List<PrintTemplateVersionDto> Versions { get; set; } = new();
    }

    public sealed class ResolvedTemplateDto
    {
        public string? ResolvedByScope { get; set; }
        public Guid? MatchedRuleId { get; set; }
        public Guid? ResolvedPrinterId { get; set; }
        public string? ResolvedPrinterName { get; set; }
        public int DefaultCopies { get; set; } = 1;
        public bool AutoPrint { get; set; }
        public Guid TemplateId { get; set; }
        public Guid? OrganizationId { get; set; }
        public string ScopeLevel { get; set; } = "SYSTEM";
        public Guid? OwnerUserId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public string DatasetCode { get; set; } = string.Empty;
        public string DocumentType { get; set; } = string.Empty;
        public string TemplateKind { get; set; } = "DOCUMENT";
        public string EngineType { get; set; } = "REPORT_IR";
        public string IndustryCode { get; set; } = "*";
        public string PaperSize { get; set; } = "A5";
        public Guid VersionId { get; set; }
        public int VersionNo { get; set; }
        public string VersionStatus { get; set; } = "PUBLISHED";
        public string PaperConfigJson { get; set; } = "{}";
        public string LayoutJson { get; set; } = "{}";
    }

    public sealed class UserPrintPreferenceDto
    {
        public Guid PreferenceId { get; set; }
        public Guid OrganizationId { get; set; }
        public Guid UserId { get; set; }
        public string DocumentType { get; set; } = string.Empty;
        public Guid TemplateId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public string ScopeLevel { get; set; } = string.Empty;
        public string PaperSize { get; set; } = string.Empty;
        public Guid? PreferredPrinterId { get; set; }
        public string? PreferredPrinterName { get; set; }
        public int DefaultCopies { get; set; } = 1;
        public bool AutoPrint { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertUserPreferenceRequest
    {
        [Required]
        public Guid TemplateId { get; set; }
        public Guid? PreferredPrinterId { get; set; }
        [Range(1, 50)]
        public int DefaultCopies { get; set; } = 1;
        public bool AutoPrint { get; set; }
    }

    public sealed class PrintRoutingRuleDto
    {
        public Guid RuleId { get; set; }
        public Guid OrganizationId { get; set; }
        public string? RuleName { get; set; }
        public string DocumentType { get; set; } = string.Empty;
        public Guid? UserId { get; set; }
        public string? RoleCode { get; set; }
        public string? BranchCode { get; set; }
        public string? WarehouseRef { get; set; }
        public string? WorkstationCode { get; set; }
        public Guid TemplateId { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public string PaperSize { get; set; } = string.Empty;
        public Guid? PrimaryPrinterId { get; set; }
        public string? PrimaryPrinterName { get; set; }
        public Guid? FallbackPrinterId { get; set; }
        public int DefaultCopies { get; set; } = 1;
        public bool AutoPrintOnComplete { get; set; }
        public int Priority { get; set; } = 10;
        public bool IsActive { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertRoutingRuleRequest
    {
        public Guid? RuleId { get; set; }
        [StringLength(160)]
        public string? RuleName { get; set; }
        [Required]
        [StringLength(50)]
        public string DocumentType { get; set; } = "SALES_ORDER";
        public Guid? UserId { get; set; }
        [StringLength(60)]
        public string? RoleCode { get; set; }
        [StringLength(50)]
        public string? BranchCode { get; set; }
        [StringLength(50)]
        public string? WarehouseRef { get; set; }
        [StringLength(60)]
        public string? WorkstationCode { get; set; }
        [Required]
        public Guid TemplateId { get; set; }
        public Guid? PrimaryPrinterId { get; set; }
        public Guid? FallbackPrinterId { get; set; }
        [Range(1, 50)]
        public int DefaultCopies { get; set; } = 1;
        public bool AutoPrintOnComplete { get; set; }
        [Range(1, 1000)]
        public int Priority { get; set; } = 10;
    }

    public sealed class CloneTemplateRequest
    {
        [Required]
        [StringLength(80, MinimumLength = 2)]
        public string NewTemplateCode { get; set; } = string.Empty;

        [Required]
        [StringLength(200, MinimumLength = 2)]
        public string NewTemplateName { get; set; } = string.Empty;

        [StringLength(20)]
        public string ScopeLevel { get; set; } = "TENANT";

        [StringLength(60)]
        public string? ScopeTargetCode { get; set; }
    }

    public sealed class CreateDraftVersionRequest
    {
        [StringLength(500)]
        public string? ChangeSummary { get; set; }
    }

    public sealed class SaveDraftVersionRequest
    {
        [StringLength(200)]
        public string? TemplateName { get; set; }

        [StringLength(30)]
        public string? PaperSize { get; set; }

        [Required]
        public string PaperConfigJson { get; set; } = "{}";

        [Required]
        public string LayoutJson { get; set; } = "{}";

        public Guid? BtwFileId { get; set; }

        [StringLength(260)]
        public string? BtwFileName { get; set; }

        [StringLength(500)]
        public string? ChangeSummary { get; set; }
    }

    public sealed class PublishVersionRequest
    {
        public bool SetAsDefault { get; set; }
    }

    public sealed class PrintPolicyDto
    {
        public Guid PolicyId { get; set; }
        public Guid OrganizationId { get; set; }
        public string DocumentType { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public int MaxFreePrints { get; set; }
        public int HardMaxPrints { get; set; }
        public bool RequireReprintReason { get; set; }
        public int RequireApprovalAfterCount { get; set; }
        public bool WatermarkOnReprint { get; set; }
        public string ReprintWatermarkText { get; set; } = string.Empty;
        public bool WatermarkOnDraft { get; set; }
        public string DraftWatermarkText { get; set; } = string.Empty;
        public string AllowedDocStatusesJson { get; set; } = "[\"*\"]";
        public bool ArchivePdfOnFirstPrint { get; set; }
        public int AnomalyAlertThreshold { get; set; }
        public bool IsActive { get; set; }
        public string UpdatedBy { get; set; } = string.Empty;
        public DateTime UpdatedAtUtc { get; set; }
        public string? RowVersionHex { get; set; }
    }

    public sealed class UpsertPrintPolicyRequest
    {
        [StringLength(200)]
        public string? DisplayName { get; set; }

        [Range(0, 1000)]
        public int MaxFreePrints { get; set; } = 2;

        [Range(0, 10000)]
        public int HardMaxPrints { get; set; }

        public bool RequireReprintReason { get; set; } = true;

        [Range(0, 1000)]
        public int RequireApprovalAfterCount { get; set; } = 2;

        public bool WatermarkOnReprint { get; set; } = true;

        [StringLength(200)]
        public string ReprintWatermarkText { get; set; } = "BẢN SAO — IN LẦN THỨ {{PrintSequenceNo}}";

        public bool WatermarkOnDraft { get; set; } = true;

        [StringLength(200)]
        public string DraftWatermarkText { get; set; } = "BẢN NHÁP — KHÔNG CÓ GIÁ TRỊ CHỨNG TỪ";

        [StringLength(500)]
        public string AllowedDocStatusesJson { get; set; } = "[\"*\"]";

        public bool ArchivePdfOnFirstPrint { get; set; }

        [Range(0, 100000)]
        public int AnomalyAlertThreshold { get; set; } = 5;
    }

    public sealed class PrintPreviewRequest
    {
        public Guid? TemplateId { get; set; }
        public string? TemplateCode { get; set; }
        public string? PaperConfigJson { get; set; }
        public string? LayoutJson { get; set; }
        public JsonElement? Payload { get; set; }
    }

    public sealed class ExecutePrintJobRequest
    {
        public Guid? IdempotencyKey { get; set; }

        [Required]
        [StringLength(50)]
        public string DocumentType { get; set; } = "SALES_ORDER";

        [Required]
        [StringLength(100)]
        public string DocumentId { get; set; } = string.Empty;

        [StringLength(100)]
        public string? DocumentNo { get; set; }

        [StringLength(40)]
        public string? DocumentStatus { get; set; }

        [StringLength(40)]
        public string? IndustryCode { get; set; }

        public Guid? TemplateId { get; set; }

        [StringLength(80)]
        public string? TemplateCode { get; set; }

        [Range(1, 500)]
        public int CopyCount { get; set; } = 1;

        [Range(0, 50000)]
        public int LabelCount { get; set; }

        [StringLength(20)]
        public string OutputFormat { get; set; } = "HTML_VECTOR";

        [StringLength(30)]
        public string DeliveryChannel { get; set; } = "BROWSER_PRINT";

        public Guid? PrinterId { get; set; }

        [StringLength(60)]
        public string? WorkstationCode { get; set; }

        [StringLength(50)]
        public string? BranchCode { get; set; }

        [StringLength(50)]
        public string? WarehouseRef { get; set; }

        [StringLength(40)]
        public string? ReprintReasonCode { get; set; }

        [StringLength(500)]
        public string? ReprintNote { get; set; }

        public JsonElement? Payload { get; set; }
    }

    public sealed class ReservedPrintJobRow
    {
        public bool IsIdempotentReplay { get; set; }
        public Guid PrintJobId { get; set; }
        public string PrintJobNo { get; set; } = string.Empty;
        public int PrintSequenceNo { get; set; }
        public string JobStatus { get; set; } = string.Empty;
        public string? WatermarkApplied { get; set; }
        public Guid TemplateId { get; set; }
        public string TemplateCodeSnapshot { get; set; } = string.Empty;
        public string TemplateNameSnapshot { get; set; } = string.Empty;
        public Guid VersionId { get; set; }
        public int TemplateVersionNo { get; set; }
        public string PaperConfigJson { get; set; } = "{}";
        public string LayoutJson { get; set; } = "{}";
        public string EngineType { get; set; } = "REPORT_IR";
        public bool ArchivePdfOnFirstPrint { get; set; }
        public bool IsAnomalyTriggered { get; set; }
        public string? VerificationCode { get; set; }
        public string? PayloadHashSha256 { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class ReleasedApprovedJobRow
    {
        public Guid PrintJobId { get; set; }
        public string PrintJobNo { get; set; } = string.Empty;
        public int PrintSequenceNo { get; set; }
        public string JobStatus { get; set; } = string.Empty;
        public string? WatermarkApplied { get; set; }
        public Guid TemplateId { get; set; }
        public string TemplateCodeSnapshot { get; set; } = string.Empty;
        public string TemplateNameSnapshot { get; set; } = string.Empty;
        public Guid VersionId { get; set; }
        public int TemplateVersionNo { get; set; }
        public string ActorUsername { get; set; } = string.Empty;
        public string? ApprovedByUsername { get; set; }
        public string? PayloadSnapshotJson { get; set; }
        public string PaperConfigJson { get; set; } = "{}";
        public string LayoutJson { get; set; } = "{}";
        public string EngineType { get; set; } = "REPORT_IR";
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class ExecutePrintJobResponse
    {
        public Guid PrintJobId { get; set; }
        public string PrintJobNo { get; set; } = string.Empty;
        public int PrintSequenceNo { get; set; }
        public string JobStatus { get; set; } = string.Empty;
        public bool IsIdempotentReplay { get; set; }
        public bool RequiresApproval { get; set; }
        public bool IsAnomalyTriggered { get; set; }
        public bool SnapshotArchived { get; set; }
        public string TemplateCode { get; set; } = string.Empty;
        public string TemplateName { get; set; } = string.Empty;
        public int TemplateVersionNo { get; set; }
        public string? WatermarkApplied { get; set; }
        public string? VerificationCode { get; set; }
        public string? PayloadHashSha256 { get; set; }
        public string? RenderedHtml { get; set; }
        public int RenderDurationMs { get; set; }
    }

    public sealed class DecideReprintRequest
    {
        [Required]
        public string Decision { get; set; } = "APPROVE";

        [StringLength(500)]
        public string? Comment { get; set; }
    }

    public sealed class PrinterDeviceDto
    {
        public Guid PrinterId { get; set; }
        public Guid OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public string? WarehouseRef { get; set; }
        public string? WorkstationCode { get; set; }
        public string PrinterName { get; set; } = string.Empty;
        public string PrinterType { get; set; } = "THERMAL_RECEIPT";
        public string CommandLanguage { get; set; } = "PDF";
        public string ConnectionMode { get; set; } = "BROWSER_PDF";
        public string? ConnectionAddress { get; set; }
        public int Dpi { get; set; } = 203;
        public decimal OffsetXMm { get; set; }
        public decimal OffsetYMm { get; set; }
        public int Darkness { get; set; } = 15;
        public int PrintSpeed { get; set; } = 4;
        public string AgentStatus { get; set; } = "ONLINE";
        public DateTime? LastHeartbeatUtc { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertPrinterRequest
    {
        public Guid? PrinterId { get; set; }
        [StringLength(50)]
        public string? BranchCode { get; set; }
        [StringLength(50)]
        public string? WarehouseRef { get; set; }
        [StringLength(60)]
        public string? WorkstationCode { get; set; }
        [Required]
        [StringLength(160, MinimumLength = 2)]
        public string PrinterName { get; set; } = string.Empty;
        [Required]
        [StringLength(30)]
        public string PrinterType { get; set; } = "BARCODE_LABEL";
        [Required]
        [StringLength(20)]
        public string CommandLanguage { get; set; } = "BARTENDER";
        [Required]
        [StringLength(30)]
        public string ConnectionMode { get; set; } = "BARTENDER_WORKER";
        [StringLength(260)]
        public string? ConnectionAddress { get; set; }
        [Range(150, 1200)]
        public int Dpi { get; set; } = 203;
        [Range(-20, 20)]
        public decimal OffsetXMm { get; set; }
        [Range(-20, 20)]
        public decimal OffsetYMm { get; set; }
        [Range(0, 30)]
        public int Darkness { get; set; } = 15;
        [Range(1, 14)]
        public int PrintSpeed { get; set; } = 4;
    }
}
