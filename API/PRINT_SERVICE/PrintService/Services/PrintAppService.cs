using System.Diagnostics;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using PrintService.Models;
using PrintService.Repositories;

namespace PrintService.Services
{
    public class PrintAppService
    {
        private readonly PrintRepository _repo;
        private readonly PrintDocumentRenderer _renderer;
        private readonly string _archiveRoot;
        private readonly ILogger<PrintAppService>? _logger;

        public PrintAppService(
            PrintRepository repo,
            PrintDocumentRenderer renderer,
            IWebHostEnvironment env,
            ILogger<PrintAppService>? logger = null)
        {
            _repo = repo;
            _renderer = renderer;
            _archiveRoot = Path.Combine(env.ContentRootPath, "Storage", "PrintArchives");
            _logger = logger;
        }

        public Task<IReadOnlyList<DatasetSchemaDto>> GetDatasetsAsync(string? documentType, string? templateKind)
            => _repo.GetDatasetsAsync(documentType, templateKind);

        public Task<IReadOnlyList<PrintTemplateSummaryDto>> GetEffectiveTemplatesAsync(
            Guid organizationId,
            string? documentType,
            string? templateKind,
            string? industryCode,
            Guid? actorUserId,
            bool onlyPublished,
            bool canViewAllPersonal)
            => _repo.GetEffectiveTemplatesAsync(organizationId, documentType, templateKind, industryCode, actorUserId, onlyPublished, canViewAllPersonal);

        public async Task<PrintTemplateDetailDto> GetTemplateByIdAsync(
            Guid organizationId, Guid templateId, Guid? actorUserId, bool canViewAllPersonal)
        {
            return await _repo.GetTemplateByIdAsync(organizationId, templateId, actorUserId, canViewAllPersonal)
                ?? throw new NotFoundException($"Không tìm thấy mẫu in '{templateId}'.");
        }

        public async Task<PrintTemplateDetailDto> CloneTemplateAsync(
            Guid organizationId, Guid sourceTemplateId, CloneTemplateRequest req, Guid? ownerUserId, string actorUsername)
        {
            try
            {
                return await _repo.CloneTemplateAsync(organizationId, sourceTemplateId, req, ownerUserId, actorUsername)
                    ?? throw new BusinessException("Không thể nhân bản mẫu in.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<PrintTemplateVersionDto> CreateDraftVersionAsync(
            Guid organizationId, Guid templateId, string? changeSummary, Guid? actorUserId, bool canManageTenant, string actorUsername)
        {
            try
            {
                return await _repo.CreateDraftVersionAsync(organizationId, templateId, changeSummary, actorUserId, canManageTenant, actorUsername)
                    ?? throw new BusinessException("Không thể tạo phiên bản nháp.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<PrintTemplateVersionDto> SaveDraftVersionAsync(
            Guid organizationId, Guid templateId, Guid versionId, SaveDraftVersionRequest req, Guid? actorUserId, bool canManageTenant, string actorUsername)
        {
            PrintDocumentRenderer.ValidateLayoutSafety(req.LayoutJson, req.PaperConfigJson);
            try
            {
                return await _repo.SaveDraftVersionAsync(organizationId, templateId, versionId, req, actorUserId, canManageTenant, actorUsername)
                    ?? throw new BusinessException("Không thể lưu phiên bản nháp.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<PrintTemplateDetailDto> PublishVersionAsync(
            Guid organizationId, Guid templateId, Guid versionId, bool setAsDefault, Guid? actorUserId, bool canPublishTenant, string actorUsername)
        {
            try
            {
                return await _repo.PublishVersionAsync(organizationId, templateId, versionId, setAsDefault, actorUserId, canPublishTenant, actorUsername)
                    ?? throw new BusinessException("Không thể xuất bản phiên bản mẫu in.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<object> ResolveForActorAsync(
            Guid organizationId,
            Guid? actorUserId,
            string? actorRoleCode,
            string documentType,
            string? industryCode,
            string? workstationCode,
            string? branchCode,
            string? warehouseRef)
        {
            var resolved = await _repo.ResolveTemplateForActorAsync(
                organizationId, actorUserId, actorRoleCode, documentType, industryCode, workstationCode, branchCode, warehouseRef);
            var available = await _repo.GetEffectiveTemplatesAsync(
                organizationId, documentType, null, industryCode, actorUserId, onlyPublished: true, canViewAllPersonal: false);
            return new { resolved, availableTemplates = available };
        }

        public Task<IReadOnlyList<UserPrintPreferenceDto>> GetUserPreferencesAsync(Guid organizationId, Guid userId)
            => _repo.GetUserPreferencesAsync(organizationId, userId);

        public async Task<IReadOnlyList<UserPrintPreferenceDto>> UpsertUserPreferenceAsync(
            Guid organizationId, Guid userId, string documentType, UpsertUserPreferenceRequest req, string actorUsername)
        {
            try
            {
                return await _repo.UpsertUserPreferenceAsync(organizationId, userId, documentType, req, actorUsername);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<int> DeleteUserPreferenceAsync(Guid organizationId, Guid userId, string documentType)
            => _repo.DeleteUserPreferenceAsync(organizationId, userId, documentType);

        public Task<IReadOnlyList<PrintRoutingRuleDto>> GetRoutingRulesAsync(Guid organizationId)
            => _repo.GetRoutingRulesAsync(organizationId);

        public async Task<PrintRoutingRuleDto> UpsertRoutingRuleAsync(Guid organizationId, UpsertRoutingRuleRequest req)
        {
            try
            {
                return await _repo.UpsertRoutingRuleAsync(organizationId, req)
                    ?? throw new BusinessException("Không thể lưu quy tắc định tuyến in.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task DeleteRoutingRuleAsync(Guid organizationId, Guid ruleId)
        {
            try
            {
                await _repo.DeleteRoutingRuleAsync(organizationId, ruleId);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<IReadOnlyList<PrintPolicyDto>> GetPoliciesByOrgAsync(Guid organizationId)
            => _repo.GetPoliciesByOrgAsync(organizationId);

        public async Task<PrintPolicyDto> UpsertPolicyAsync(
            Guid organizationId, string documentType, UpsertPrintPolicyRequest req, string actorUsername)
        {
            if (req.HardMaxPrints > 0 && req.MaxFreePrints > req.HardMaxPrints)
                throw new BusinessException("Ngưỡng in miễn phí (MaxFreePrints) không được lớn hơn giới hạn cứng (HardMaxPrints).");

            try
            {
                return await _repo.UpsertPolicyAsync(organizationId, documentType, req, actorUsername)
                    ?? throw new BusinessException("Không thể lưu chính sách in ấn.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<object> PreviewAsync(
            Guid organizationId, PrintPreviewRequest req, Guid? actorUserId, string actorUsername, bool canViewCost, bool canViewAllPersonal)
        {
            string layoutJson;
            string paperJson;

            if (!string.IsNullOrWhiteSpace(req.LayoutJson))
            {
                layoutJson = req.LayoutJson;
                paperJson = string.IsNullOrWhiteSpace(req.PaperConfigJson) ? "{}" : req.PaperConfigJson;
            }
            else if (req.TemplateId.HasValue)
            {
                var detail = await GetTemplateByIdAsync(organizationId, req.TemplateId.Value, actorUserId, canViewAllPersonal);
                var activeVer = detail.Versions.FirstOrDefault(v => v.VersionId == detail.Template.ActiveVersionId)
                    ?? detail.Versions.FirstOrDefault()
                    ?? throw new NotFoundException("Mẫu in chưa có phiên bản khả dụng.");
                layoutJson = activeVer.LayoutJson;
                paperJson = activeVer.PaperConfigJson;
            }
            else
            {
                throw new BusinessException("Cần cung cấp TemplateId hoặc LayoutJson để xem trước.");
            }

            var sanitized = PrintDocumentRenderer.SanitizePayloadForPermissions(req.Payload, canViewCost);
            var html = _renderer.RenderDocumentHtml(layoutJson, paperJson, sanitized, new PrintRenderContext
            {
                PrintJobNo = "PREVIEW",
                PrintSequenceNo = 0,
                ActorUsername = actorUsername,
                IsPreview = true,
                CanViewCost = canViewCost
            });

            return new { renderedHtml = html, watermarkApplied = "BẢN XEM TRƯỚC — KHÔNG CÓ GIÁ TRỊ CHỨNG TỪ" };
        }

        public async Task<ExecutePrintJobResponse> ExecutePrintJobAsync(
            Guid organizationId,
            ExecutePrintJobRequest req,
            Guid? actorUserId,
            string actorUsername,
            string? actorRoleCode,
            bool hasUnlimitedReprint,
            bool canViewCost,
            string? clientIp)
        {
            var sw = Stopwatch.StartNew();
            var idempotencyKey = req.IdempotencyKey.HasValue && req.IdempotencyKey.Value != Guid.Empty
                ? req.IdempotencyKey.Value
                : Guid.NewGuid();

            // Sanitize payload truoc khi goi SP de luu an toan vao PayloadSnapshotJson neu roi vao PENDING_APPROVAL (DEF-V11-003)
            var sanitized = PrintDocumentRenderer.SanitizePayloadForPermissions(req.Payload, canViewCost);
            var canonicalPayload = sanitized.ToJsonString();

            ReservedPrintJobRow reserved;
            try
            {
                reserved = await _repo.ReserveAndEvaluatePrintJobAsync(
                    organizationId, idempotencyKey, req, actorUserId, actorUsername, actorRoleCode,
                    hasUnlimitedReprint, canonicalPayload, clientIp)
                    ?? throw new BusinessException("Không thể khởi tạo lệnh in.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }

            if (string.Equals(reserved.JobStatus, "PENDING_APPROVAL", StringComparison.OrdinalIgnoreCase))
            {
                sw.Stop();
                return new ExecutePrintJobResponse
                {
                    PrintJobId = reserved.PrintJobId,
                    PrintJobNo = reserved.PrintJobNo,
                    PrintSequenceNo = reserved.PrintSequenceNo,
                    JobStatus = reserved.JobStatus,
                    IsIdempotentReplay = reserved.IsIdempotentReplay,
                    RequiresApproval = true,
                    IsAnomalyTriggered = reserved.IsAnomalyTriggered,
                    TemplateCode = reserved.TemplateCodeSnapshot,
                    TemplateName = reserved.TemplateNameSnapshot,
                    TemplateVersionNo = reserved.TemplateVersionNo,
                    WatermarkApplied = reserved.WatermarkApplied,
                    RenderDurationMs = (int)sw.ElapsedMilliseconds
                };
            }

            var payloadHash = reserved.PayloadHashSha256 ?? PrintDocumentRenderer.ComputePayloadHashSha256(canonicalPayload);
            var verifyCode = reserved.VerificationCode ?? PrintDocumentRenderer.GenerateVerificationCode(reserved.PrintJobId, payloadHash);

            string renderedHtml = string.Empty;
            Guid? snapshotFileId = null;
            bool snapshotArchived = false;
            string? archivePath = null;
            int durationMs;

            try
            {
                if (string.Equals(reserved.EngineType, "REPORT_IR", StringComparison.OrdinalIgnoreCase))
                {
                    renderedHtml = _renderer.RenderDocumentHtml(
                        reserved.LayoutJson,
                        reserved.PaperConfigJson,
                        sanitized,
                        new PrintRenderContext
                        {
                            PrintJobNo = reserved.PrintJobNo,
                            PrintSequenceNo = reserved.PrintSequenceNo,
                            WatermarkText = reserved.WatermarkApplied,
                            VerificationCode = verifyCode,
                            PayloadHashSha256 = payloadHash,
                            ActorUsername = actorUsername,
                            IsPreview = false,
                            CanViewCost = canViewCost
                        });
                }

                if (reserved.ArchivePdfOnFirstPrint && !reserved.IsIdempotentReplay && !string.IsNullOrWhiteSpace(renderedHtml))
                {
                    snapshotFileId = Guid.NewGuid();
                    var orgDir = Path.Combine(_archiveRoot, organizationId.ToString("N"));
                    Directory.CreateDirectory(orgDir);
                    archivePath = Path.Combine(orgDir, $"{reserved.PrintJobNo}_{snapshotFileId:N}.html");
                    await File.WriteAllTextAsync(archivePath, renderedHtml);
                    snapshotArchived = true;
                }

                sw.Stop();
                durationMs = (int)sw.ElapsedMilliseconds;

                if (!reserved.IsIdempotentReplay)
                {
                    var finalStatus = string.Equals(reserved.EngineType, "BARTENDER_BTW", StringComparison.OrdinalIgnoreCase)
                        ? "DISPATCHED"
                        : "PRINTED_CONFIRMED";

                    await _repo.CompletePrintJobAsync(
                        organizationId,
                        reserved.PrintJobId,
                        finalStatus,
                        payloadHash,
                        verifyCode,
                        snapshotFileId,
                        durationMs,
                        null,
                        actorUsername);
                    reserved.JobStatus = finalStatus;
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger?.LogError(ex, "ExecutePrintJobAsync thất bại sau khi reserve PrintJob {PrintJobId} ({PrintJobNo}). Đang đánh dấu FAILED.", reserved.PrintJobId, reserved.PrintJobNo);
                if (!string.IsNullOrEmpty(archivePath))
                {
                    try { if (File.Exists(archivePath)) File.Delete(archivePath); }
                    catch (Exception cleanEx) { _logger?.LogWarning(cleanEx, "Không thể xóa file archive tạm '{Path}'.", archivePath); }
                }
                if (!reserved.IsIdempotentReplay)
                {
                    try
                    {
                        await _repo.CompletePrintJobAsync(
                            organizationId,
                            reserved.PrintJobId,
                            "FAILED",
                            payloadHash,
                            verifyCode,
                            null,
                            (int)sw.ElapsedMilliseconds,
                            ex.Message.Length > 500 ? ex.Message[..500] : ex.Message,
                            actorUsername);
                    }
                    catch (Exception markEx)
                    {
                        _logger?.LogError(markEx, "Không thể cập nhật trạng thái FAILED cho PrintJob {PrintJobId}.", reserved.PrintJobId);
                    }
                }
                if (ex is SqlException sqlEx && TryTranslateSqlException(sqlEx) is { } mapped) throw mapped;
                throw;
            }

            return new ExecutePrintJobResponse
            {
                PrintJobId = reserved.PrintJobId,
                PrintJobNo = reserved.PrintJobNo,
                PrintSequenceNo = reserved.PrintSequenceNo,
                JobStatus = reserved.JobStatus,
                IsIdempotentReplay = reserved.IsIdempotentReplay,
                RequiresApproval = false,
                IsAnomalyTriggered = reserved.IsAnomalyTriggered,
                SnapshotArchived = snapshotArchived,
                TemplateCode = reserved.TemplateCodeSnapshot,
                TemplateName = reserved.TemplateNameSnapshot,
                TemplateVersionNo = reserved.TemplateVersionNo,
                WatermarkApplied = reserved.WatermarkApplied,
                VerificationCode = verifyCode,
                PayloadHashSha256 = payloadHash,
                RenderedHtml = renderedHtml,
                RenderDurationMs = durationMs
            };
        }

        public async Task<dynamic> DecideReprintAsync(
            Guid organizationId, Guid printJobId, DecideReprintRequest req, Guid? approverUserId, string approverUsername)
        {
            try
            {
                return await _repo.DecideReprintAsync(organizationId, printJobId, req.Decision, approverUserId, approverUsername, req.Comment)
                    ?? throw new NotFoundException($"Không tìm thấy lệnh in '{printJobId}'.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        // DEF-V11-003: Dong kin luong in ban da duoc Manager phe duyet (APPROVED_READY -> PRINTED_CONFIRMED)
        public async Task<ExecutePrintJobResponse> ReleaseApprovedPrintJobAsync(
            Guid organizationId,
            Guid printJobId,
            Guid? callerUserId,
            string callerUsername,
            bool canApproveReprint,
            bool canViewCost)
        {
            var sw = Stopwatch.StartNew();
            ReleasedApprovedJobRow released;
            try
            {
                released = await _repo.ReleaseApprovedPrintJobAsync(
                    organizationId, printJobId, callerUserId, callerUsername, canApproveReprint)
                    ?? throw new NotFoundException($"Không tìm thấy lệnh in '{printJobId}'.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }

            string renderedHtml = string.Empty;
            string payloadHash = string.Empty;
            string verifyCode = string.Empty;
            string finalStatus;
            int durationMs;

            try
            {
                var sanitized = PrintDocumentRenderer.SanitizeJsonStringForPermissions(released.PayloadSnapshotJson, canViewCost);
                var canonicalPayload = sanitized.ToJsonString();
                payloadHash = PrintDocumentRenderer.ComputePayloadHashSha256(canonicalPayload);
                verifyCode = PrintDocumentRenderer.GenerateVerificationCode(released.PrintJobId, payloadHash);

                if (string.Equals(released.EngineType, "REPORT_IR", StringComparison.OrdinalIgnoreCase))
                {
                    renderedHtml = _renderer.RenderDocumentHtml(
                        released.LayoutJson,
                        released.PaperConfigJson,
                        sanitized,
                        new PrintRenderContext
                        {
                            PrintJobNo = released.PrintJobNo,
                            PrintSequenceNo = released.PrintSequenceNo,
                            WatermarkText = released.WatermarkApplied,
                            VerificationCode = verifyCode,
                            PayloadHashSha256 = payloadHash,
                            ActorUsername = callerUsername,
                            IsPreview = false,
                            CanViewCost = canViewCost
                        });
                }

                sw.Stop();
                durationMs = (int)sw.ElapsedMilliseconds;
                finalStatus = string.Equals(released.EngineType, "BARTENDER_BTW", StringComparison.OrdinalIgnoreCase)
                    ? "DISPATCHED"
                    : "PRINTED_CONFIRMED";

                await _repo.CompletePrintJobAsync(
                    organizationId,
                    released.PrintJobId,
                    finalStatus,
                    payloadHash,
                    verifyCode,
                    null,
                    durationMs,
                    null,
                    callerUsername);
            }
            catch (Exception ex)
            {
                sw.Stop();
                _logger?.LogError(ex, "ReleaseApprovedPrintJobAsync thất bại cho PrintJob {PrintJobId}. Đang đánh dấu FAILED.", released.PrintJobId);
                try
                {
                    await _repo.CompletePrintJobAsync(
                        organizationId,
                        released.PrintJobId,
                        "FAILED",
                        payloadHash,
                        verifyCode,
                        null,
                        (int)sw.ElapsedMilliseconds,
                        ex.Message.Length > 500 ? ex.Message[..500] : ex.Message,
                        callerUsername);
                }
                catch (Exception markEx)
                {
                    _logger?.LogError(markEx, "Không thể cập nhật trạng thái FAILED cho PrintJob {PrintJobId}.", released.PrintJobId);
                }
                if (ex is SqlException sqlEx && TryTranslateSqlException(sqlEx) is { } mapped) throw mapped;
                throw;
            }

            return new ExecutePrintJobResponse
            {
                PrintJobId = released.PrintJobId,
                PrintJobNo = released.PrintJobNo,
                PrintSequenceNo = released.PrintSequenceNo,
                JobStatus = finalStatus,
                IsIdempotentReplay = false,
                RequiresApproval = false,
                TemplateCode = released.TemplateCodeSnapshot,
                TemplateName = released.TemplateNameSnapshot,
                TemplateVersionNo = released.TemplateVersionNo,
                WatermarkApplied = released.WatermarkApplied,
                VerificationCode = verifyCode,
                PayloadHashSha256 = payloadHash,
                RenderedHtml = renderedHtml,
                RenderDurationMs = durationMs
            };
        }

        public async Task<object> GetAuditPagedAsync(
            Guid organizationId,
            string? documentType,
            string? documentNo,
            string? actorUsername,
            string? jobStatus,
            bool onlyReprints,
            int page,
            int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            try
            {
                var (items, summary) = await _repo.GetAuditPagedAsync(
                    organizationId, documentType, documentNo, actorUsername, jobStatus, onlyReprints, validPage, validPageSize);
                return new { items, summary, page = validPage, pageSize = validPageSize };
            }
            catch (SqlException ex)
            {
                if (TryTranslateSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<object> GetDocumentHistoryAsync(Guid organizationId, string documentType, string documentId)
        {
            var (counter, history) = await _repo.GetDocumentHistoryAsync(organizationId, documentType, documentId);
            return new { counter, history };
        }

        public async Task<object> VerifyByCodeAsync(Guid organizationId, string verificationCode)
        {
            if (string.IsNullOrWhiteSpace(verificationCode))
                throw new BusinessException("Mã xác thực không được để trống.");

            var row = await _repo.VerifyByCodeAsync(organizationId, verificationCode)
                ?? throw new NotFoundException($"Không tìm thấy chứng từ in thuộc doanh nghiệp hiện hành cho mã xác thực '{verificationCode}'.");

            return row;
        }

        public Task<IReadOnlyList<PrinterDeviceDto>> GetPrintersByOrgAsync(Guid organizationId)
            => _repo.GetPrintersByOrgAsync(organizationId);

        public async Task<PrinterDeviceDto> UpsertPrinterAsync(Guid organizationId, UpsertPrinterRequest req)
        {
            try
            {
                return await _repo.UpsertPrinterAsync(organizationId, req)
                    ?? throw new BusinessException("Không thể lưu cấu hình máy in.");
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public static AppException? TryTranslateSqlException(SqlException ex) => ex.Number switch
        {
            50001 => new NotFoundException(ex.Message),
            50002 => new BusinessException(ex.Message, "ERR_PRINT_VALIDATION", ex),
            50003 => new ConflictException(ex.Message, ex),
            50011 => new BusinessException(ex.Message, "ERR_PRINT_STATUS_NOT_ALLOWED", ex),
            50012 => new BusinessException(ex.Message, "ERR_REPRINT_REASON_REQUIRED", ex),
            50013 => new ConflictException(ex.Message, ex),
            50014 => new BusinessException(ex.Message, "ERR_REPRINT_HARD_LIMIT", ex),
            _ => SqlErrorMapper.TryMap(ex.Number, ex.Message, ex, mapCustomRange: true)
        };

        public static Exception TranslateSqlException(SqlException ex) =>
            TryTranslateSqlException(ex) ?? (Exception)ex;
    }
}
