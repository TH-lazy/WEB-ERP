using System.Data;
using Dapper;
using PrintService.Data;
using PrintService.Models;

namespace PrintService.Repositories
{
    public class PrintRepository
    {
        private readonly PrintDbContext _db;

        public PrintRepository(PrintDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<DatasetSchemaDto>> GetDatasetsAsync(string? documentType, string? templateKind)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<DatasetSchemaDto>(
                "prt.usp_Dataset_GetAll",
                new { DocumentType = documentType, TemplateKind = templateKind },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<IReadOnlyList<PrintTemplateSummaryDto>> GetEffectiveTemplatesAsync(
            Guid organizationId, string? documentType, string? templateKind, string? industryCode)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<PrintTemplateSummaryDto>(
                "prt.usp_Template_GetEffective",
                new
                {
                    OrganizationId = organizationId,
                    DocumentType = documentType,
                    TemplateKind = templateKind,
                    IndustryCode = industryCode
                },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<PrintTemplateDetailDto?> GetTemplateByIdAsync(Guid organizationId, Guid templateId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "prt.usp_Template_GetById",
                new { OrganizationId = organizationId, TemplateId = templateId },
                commandType: CommandType.StoredProcedure);

            var tpl = await multi.ReadFirstOrDefaultAsync<PrintTemplateSummaryDto>();
            if (tpl == null) return null;
            var versions = (await multi.ReadAsync<PrintTemplateVersionDto>()).ToList();
            return new PrintTemplateDetailDto { Template = tpl, Versions = versions };
        }

        public async Task<PrintTemplateDetailDto?> CloneTemplateAsync(
            Guid organizationId, Guid sourceTemplateId, CloneTemplateRequest req, string actorUsername)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "prt.usp_Template_Clone",
                new
                {
                    OrganizationId = organizationId,
                    SourceTemplateId = sourceTemplateId,
                    NewTemplateCode = req.NewTemplateCode.Trim().ToUpperInvariant(),
                    NewTemplateName = req.NewTemplateName.Trim(),
                    ScopeLevel = string.IsNullOrWhiteSpace(req.ScopeLevel) ? "TENANT" : req.ScopeLevel.Trim().ToUpperInvariant(),
                    ScopeTargetCode = req.ScopeTargetCode,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);

            var tpl = await multi.ReadFirstOrDefaultAsync<PrintTemplateSummaryDto>();
            if (tpl == null) return null;
            var versions = (await multi.ReadAsync<PrintTemplateVersionDto>()).ToList();
            return new PrintTemplateDetailDto { Template = tpl, Versions = versions };
        }

        public async Task<PrintTemplateVersionDto?> CreateDraftVersionAsync(
            Guid organizationId, Guid templateId, string? changeSummary, string actorUsername)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<PrintTemplateVersionDto>(
                "prt.usp_Template_CreateDraftVersion",
                new
                {
                    OrganizationId = organizationId,
                    TemplateId = templateId,
                    ChangeSummary = changeSummary,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PrintTemplateVersionDto?> SaveDraftVersionAsync(
            Guid organizationId, Guid templateId, Guid versionId, SaveDraftVersionRequest req, string actorUsername)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<PrintTemplateVersionDto>(
                "prt.usp_TemplateVersion_SaveDraft",
                new
                {
                    OrganizationId = organizationId,
                    TemplateId = templateId,
                    VersionId = versionId,
                    TemplateName = req.TemplateName,
                    PaperSize = req.PaperSize,
                    PaperConfigJson = req.PaperConfigJson,
                    LayoutJson = req.LayoutJson,
                    BtwFileId = req.BtwFileId,
                    BtwFileName = req.BtwFileName,
                    ChangeSummary = req.ChangeSummary,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PrintTemplateDetailDto?> PublishVersionAsync(
            Guid organizationId, Guid templateId, Guid versionId, bool setAsDefault, string actorUsername)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "prt.usp_TemplateVersion_Publish",
                new
                {
                    OrganizationId = organizationId,
                    TemplateId = templateId,
                    VersionId = versionId,
                    SetAsDefault = setAsDefault,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);

            var tpl = await multi.ReadFirstOrDefaultAsync<PrintTemplateSummaryDto>();
            if (tpl == null) return null;
            var versions = (await multi.ReadAsync<PrintTemplateVersionDto>()).ToList();
            return new PrintTemplateDetailDto { Template = tpl, Versions = versions };
        }

        public async Task<IReadOnlyList<PrintPolicyDto>> GetPoliciesByOrgAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<PrintPolicyDto>(
                "prt.usp_Policy_GetByOrg",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<PrintPolicyDto?> UpsertPolicyAsync(
            Guid organizationId, string documentType, UpsertPrintPolicyRequest req, string actorUsername)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<PrintPolicyDto>(
                "prt.usp_Policy_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    DocumentType = documentType.Trim().ToUpperInvariant(),
                    DisplayName = req.DisplayName,
                    req.MaxFreePrints,
                    req.HardMaxPrints,
                    req.RequireReprintReason,
                    req.RequireApprovalAfterCount,
                    req.WatermarkOnReprint,
                    req.ReprintWatermarkText,
                    req.WatermarkOnDraft,
                    req.DraftWatermarkText,
                    req.AllowedDocStatusesJson,
                    req.ArchivePdfOnFirstPrint,
                    req.AnomalyAlertThreshold,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ReservedPrintJobRow?> ReserveAndEvaluatePrintJobAsync(
            Guid organizationId,
            Guid idempotencyKey,
            ExecutePrintJobRequest req,
            Guid? actorUserId,
            string actorUsername,
            string? actorRoleCode,
            bool hasUnlimitedReprint,
            string? clientIp)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<ReservedPrintJobRow>(
                "prt.usp_PrintJob_ReserveAndEvaluate",
                new
                {
                    OrganizationId = organizationId,
                    IdempotencyKey = idempotencyKey,
                    req.BranchCode,
                    req.WarehouseRef,
                    DocumentType = req.DocumentType.Trim().ToUpperInvariant(),
                    DocumentId = req.DocumentId.Trim(),
                    req.DocumentNo,
                    DocumentStatusAtPrint = req.DocumentStatus,
                    req.TemplateId,
                    req.TemplateCode,
                    req.CopyCount,
                    req.LabelCount,
                    OutputFormat = string.IsNullOrWhiteSpace(req.OutputFormat) ? "HTML_VECTOR" : req.OutputFormat.Trim().ToUpperInvariant(),
                    DeliveryChannel = string.IsNullOrWhiteSpace(req.DeliveryChannel) ? "BROWSER_PRINT" : req.DeliveryChannel.Trim().ToUpperInvariant(),
                    req.PrinterId,
                    req.WorkstationCode,
                    ActorUserId = actorUserId,
                    ActorUsername = actorUsername,
                    ActorRoleCode = actorRoleCode,
                    HasUnlimitedReprint = hasUnlimitedReprint,
                    req.ReprintReasonCode,
                    req.ReprintNote,
                    ClientIpAddress = clientIp
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> CompletePrintJobAsync(
            Guid organizationId,
            Guid printJobId,
            string newStatus,
            string? payloadHashSha256,
            string? verificationCode,
            Guid? snapshotFileId,
            int? renderDurationMs,
            string? errorMessage,
            string actorUsername,
            string source = "PRINT_SERVICE")
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "prt.usp_PrintJob_Complete",
                new
                {
                    OrganizationId = organizationId,
                    PrintJobId = printJobId,
                    NewStatus = newStatus,
                    PayloadHashSha256 = payloadHashSha256,
                    VerificationCode = verificationCode,
                    SnapshotFileId = snapshotFileId,
                    RenderDurationMs = renderDurationMs,
                    ErrorMessage = errorMessage,
                    ActorUsername = actorUsername,
                    Source = source
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> DecideReprintAsync(
            Guid organizationId, Guid printJobId, string decision, Guid? approverUserId, string approverUsername, string? comment)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "prt.usp_PrintJob_DecideReprint",
                new
                {
                    OrganizationId = organizationId,
                    PrintJobId = printJobId,
                    Decision = decision,
                    ApproverUserId = approverUserId,
                    ApproverUsername = approverUsername,
                    Comment = comment
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(IReadOnlyList<dynamic> Items, dynamic Summary)> GetAuditPagedAsync(
            Guid organizationId,
            string? documentType,
            string? documentNo,
            string? actorUsername,
            string? jobStatus,
            bool onlyReprints,
            int page,
            int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "prt.usp_PrintAudit_GetPaged",
                new
                {
                    OrganizationId = organizationId,
                    DocumentType = documentType,
                    DocumentNo = documentNo,
                    ActorUsername = actorUsername,
                    JobStatus = jobStatus,
                    OnlyReprints = onlyReprints,
                    Page = page,
                    PageSize = pageSize
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var summary = await multi.ReadFirstOrDefaultAsync<dynamic>();
            return (items, summary ?? new { TotalCount = 0, ReprintJobsCount = 0, PendingApprovalCount = 0, TotalCopiesPrinted = 0, TotalLabelsPrinted = 0 });
        }

        public async Task<(dynamic? Counter, IReadOnlyList<dynamic> History)> GetDocumentHistoryAsync(
            Guid organizationId, string documentType, string documentId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "prt.usp_PrintAudit_GetDocumentHistory",
                new { OrganizationId = organizationId, DocumentType = documentType.Trim().ToUpperInvariant(), DocumentId = documentId.Trim() },
                commandType: CommandType.StoredProcedure);

            var counter = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var history = (await multi.ReadAsync<dynamic>()).ToList();
            return (counter, history);
        }

        public async Task<dynamic?> VerifyByCodeAsync(string verificationCode)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "prt.usp_PrintJob_VerifyByCode",
                new { VerificationCode = verificationCode.Trim().ToUpperInvariant() },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<PrinterDeviceDto>> GetPrintersByOrgAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<PrinterDeviceDto>(
                "prt.usp_Printer_GetByOrg",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<PrinterDeviceDto?> UpsertPrinterAsync(Guid organizationId, UpsertPrinterRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<PrinterDeviceDto>(
                "prt.usp_Printer_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    req.PrinterId,
                    req.BranchCode,
                    req.WarehouseRef,
                    req.WorkstationCode,
                    PrinterName = req.PrinterName.Trim(),
                    PrinterType = req.PrinterType.Trim().ToUpperInvariant(),
                    CommandLanguage = req.CommandLanguage.Trim().ToUpperInvariant(),
                    ConnectionMode = req.ConnectionMode.Trim().ToUpperInvariant(),
                    req.ConnectionAddress,
                    req.Dpi,
                    req.OffsetXMm,
                    req.OffsetYMm,
                    req.Darkness,
                    req.PrintSpeed
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}
