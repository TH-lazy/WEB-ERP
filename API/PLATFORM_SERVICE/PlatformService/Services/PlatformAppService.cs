using System.Security.Cryptography;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using PlatformService.Models;
using PlatformService.Repositories;

namespace PlatformService.Services
{
    public class PlatformAppService
    {
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".webp", ".pdf", ".xlsx", ".xls", ".csv", ".xml", ".txt", ".docx"
        };
        private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

        private readonly PlatformRepository _repo;
        private readonly string _storageRoot;
        private readonly ILogger<PlatformAppService>? _logger;

        public PlatformAppService(PlatformRepository repo, IWebHostEnvironment env, ILogger<PlatformAppService>? logger = null)
        {
            _repo = repo;
            _storageRoot = Path.Combine(env.ContentRootPath, "Storage", "Uploads");
            _logger = logger;
        }

        public async Task<object> GetNotificationsPagedAsync(Guid? organizationId, bool onlyUnread, int page, int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            try
            {
                var (items, total, unread) = await _repo.GetNotificationsPagedAsync(organizationId, onlyUnread, validPage, validPageSize);
                return new { items, totalCount = total, unreadCount = unread, page = validPage, pageSize = validPageSize };
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> CreateNotificationIdempotentAsync(NotificationEventRequest req)
        {
            if (req.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(req.Title))
                throw new BusinessException("Tiêu đề thông báo không được để trống.");
            try
            {
                return await _repo.CreateNotificationIdempotentAsync(req);
            }
            catch (SqlException ex) when (ex.Number == 2627 && ex.Message.Contains("Inbox", StringComparison.OrdinalIgnoreCase))
            {
                return new { AlreadyProcessed = true, req.MessageId };
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<int> MarkNotificationReadAsync(Guid? notificationId, Guid? organizationId) =>
            _repo.MarkNotificationReadAsync(notificationId, organizationId);

        public static void ValidateFileUpload(string fileName, long sizeBytes)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new BusinessException("Tên tệp không hợp lệ.");
            if (sizeBytes <= 0 || sizeBytes > MaxFileSizeBytes)
                throw new BusinessException($"Kích thước tệp phải > 0 và không vượt quá {MaxFileSizeBytes / (1024 * 1024)} MB.");
            var ext = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                throw new BusinessException($"Định dạng tệp '{ext}' không được phép tải lên (chặn thực thi mã độc).");
        }

        public static string SanitizeContentType(string? rawContentType)
        {
            if (!string.IsNullOrWhiteSpace(rawContentType)
                && Microsoft.Net.Http.Headers.MediaTypeHeaderValue.TryParse(rawContentType.Trim(), out var parsed))
            {
                return parsed.ToString();
            }
            return "application/octet-stream";
        }

        public async Task<StoredFileDto> UploadFileAsync(
            Guid organizationId, IFormFile file, string category, string? referenceType, string? referenceId, string uploadedBy)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId khi tải tệp.");
            ValidateFileUpload(file.FileName, file.Length);

            var fileId = Guid.NewGuid();
            var ext = Path.GetExtension(file.FileName);
            var orgDir = Path.Combine(_storageRoot, organizationId.ToString("N"));
            Directory.CreateDirectory(orgDir);
            var physicalPath = Path.Combine(orgDir, $"{fileId:N}{ext}");

            try
            {
                string sha256Hex;
                await using (var target = File.Create(physicalPath))
                await using (var src = file.OpenReadStream())
                using (var sha = SHA256.Create())
                {
                    await src.CopyToAsync(target);
                    target.Position = 0;
                    var hashBytes = await sha.ComputeHashAsync(target);
                    sha256Hex = Convert.ToHexString(hashBytes).ToLowerInvariant();
                }

                var saved = await _repo.SaveFileMetadataAsync(new StoredFileDto
                {
                    FileId = fileId,
                    OrganizationId = organizationId,
                    Category = string.IsNullOrWhiteSpace(category) ? "DOCUMENT" : category.Trim().ToUpperInvariant(),
                    OriginalFileName = Path.GetFileName(file.FileName),
                    StoredPath = Path.Combine(organizationId.ToString("N"), $"{fileId:N}{ext}"),
                    ContentType = SanitizeContentType(file.ContentType),
                    SizeBytes = file.Length,
                    Sha256Hash = sha256Hex,
                    ReferenceType = referenceType,
                    ReferenceId = referenceId,
                    UploadedBy = uploadedBy
                });

                return saved ?? throw new BusinessException("Không thể lưu metadata tệp.");
            }
            catch (SqlException ex)
            {
                TryDeleteOrphanFile(physicalPath);
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
            catch
            {
                TryDeleteOrphanFile(physicalPath);
                throw;
            }
        }

        private void TryDeleteOrphanFile(string physicalPath)
        {
            try
            {
                if (File.Exists(physicalPath)) File.Delete(physicalPath);
            }
            catch (Exception cleanupEx)
            {
                _logger?.LogWarning(cleanupEx, "Không thể dọn tệp tạm mồ côi '{Path}' sau lỗi upload.", physicalPath);
            }
        }

        public async Task<PagedResult<StoredFileDto>> GetFilesPagedAsync(Guid? organizationId, string? category, int page, int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            try
            {
                var (items, total) = await _repo.GetFilesPagedAsync(organizationId, category, validPage, validPageSize);
                return new PagedResult<StoredFileDto> { Items = items, TotalCount = total, Page = validPage, PageSize = validPageSize };
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<(StoredFileDto Meta, string FullPath)> ResolveFileForDownloadAsync(Guid fileId)
        {
            var meta = await _repo.GetFileByIdAsync(fileId)
                ?? throw new NotFoundException($"Không tìm thấy tệp '{fileId}'.");
            meta.ContentType = SanitizeContentType(meta.ContentType);
            var fullPath = ERP.BuildingBlocks.Security.EnvelopeSecretProtector.EnsurePathWithinRoot(_storageRoot, meta.StoredPath);
            if (!File.Exists(fullPath))
                throw new NotFoundException("Tệp vật lý không còn tồn tại trên máy chủ lưu trữ.");
            return (meta, fullPath);
        }

        public Task<int> SoftDeleteFileAsync(Guid fileId, Guid? organizationId) =>
            _repo.SoftDeleteFileAsync(fileId, organizationId);

        public Task<IReadOnlyList<dynamic>> GetPlansAsync() => _repo.GetPlansAsync();

        public Task<dynamic?> GetSubscriptionByOrgAsync(Guid organizationId) =>
            _repo.GetSubscriptionByOrgAsync(organizationId);

        public async Task<dynamic?> ChangePlanAsync(Guid organizationId, ChangePlanRequest req)
        {
            try
            {
                return await _repo.ChangePlanAsync(
                    organizationId,
                    string.IsNullOrWhiteSpace(req.OrganizationCode) ? "STORE" : req.OrganizationCode,
                    req.PlanCode.Trim().ToUpperInvariant(),
                    req.BillingCycle.Trim().ToUpperInvariant());
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<IReadOnlyList<dynamic>> GetWorkflowDefinitionsAsync() => _repo.GetWorkflowDefinitionsAsync();

        public async Task<PagedResult<dynamic>> GetApprovalsPagedAsync(Guid? organizationId, string? status, int page, int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            try
            {
                var (items, total) = await _repo.GetApprovalsPagedAsync(organizationId, status, validPage, validPageSize);
                return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = validPage, PageSize = validPageSize };
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> SubmitApprovalAsync(Guid organizationId, SubmitApprovalRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.DocumentNo) || string.IsNullOrWhiteSpace(req.Summary))
                throw new BusinessException("Số chứng từ và nội dung tóm tắt là bắt buộc.");
            if (req.Amount < 0 || req.Amount > 999_999_999_999_999.99m)
                throw new BusinessException("Giá trị Amount phải nằm trong phạm vi 0..999,999,999,999,999.99.");
            try
            {
                return await _repo.SubmitApprovalAsync(organizationId, req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> DecideApprovalAsync(Guid requestId, DecideApprovalRequest req)
        {
            try
            {
                return await _repo.DecideApprovalAsync(requestId, req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        // === V12.0: SAAS LICENSING & QUOTA ENFORCEMENT ===
        public Task<IReadOnlyList<dynamic>> GetAllLicensesAsync(string? status, int? expiringWithinDays) =>
            _repo.GetAllLicensesAsync(status, expiringWithinDays);

        public Task<IReadOnlyList<dynamic>> GetPlanEntitlementsAsync() =>
            _repo.GetPlanEntitlementsAsync();

        public async Task<dynamic?> IssueOrUpdateLicenseAsync(IssueLicenseRequest req, string actor)
        {
            if (req.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId không hợp lệ khi cấp gói License.");
            if (string.IsNullOrWhiteSpace(req.PlanCode))
                throw new BusinessException("PlanCode không được để trống.");

            req.PlanCode = req.PlanCode.Trim().ToUpperInvariant();
            req.Status = string.IsNullOrWhiteSpace(req.Status) ? "ACTIVE" : req.Status.Trim().ToUpperInvariant();
            req.BillingCycle = string.IsNullOrWhiteSpace(req.BillingCycle) ? "YEARLY" : req.BillingCycle.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(req.OrganizationCode))
                req.OrganizationCode = "ORG";

            try
            {
                var saved = await _repo.IssueOrUpdateLicenseAsync(req, actor);
                var actionType = string.Equals(actor, "onboarding-saga", StringComparison.OrdinalIgnoreCase)
                    ? "PROVISION_LICENSE"
                    : "ISSUE_OR_UPDATE_LICENSE";
                var summary = $"Cấp / cập nhật gói {req.PlanCode} ({req.Status}, {req.DurationDays} ngày) cho {req.OrganizationCode}";
                var detailJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    req.PlanCode,
                    req.Status,
                    req.BillingCycle,
                    req.DurationDays,
                    req.MaxUsersOverride,
                    req.MaxBranchesOverride,
                    req.Notes
                });
                try
                {
                    await _repo.LogPlatformAuditAsync(actor, actionType, req.OrganizationId, req.OrganizationCode, summary, detailJson);
                }
                catch
                {
                    // Best-effort audit logging: never fail license issuance if audit write encounters transient error
                }
                return saved;
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<EffectiveLicenseDto?> GetEffectiveLicenseAsync(Guid organizationId)
        {
            var (lic, featRows) = await _repo.GetEffectiveLicenseRawAsync(organizationId);
            if (lic == null) return null;

            var dict = (IDictionary<string, object>)lic;
            var dto = new EffectiveLicenseDto
            {
                LicenseId = (Guid)dict["LicenseId"],
                OrganizationId = (Guid)dict["OrganizationId"],
                OrganizationCode = dict["OrganizationCode"]?.ToString() ?? string.Empty,
                LicenseKey = dict["LicenseKey"]?.ToString() ?? string.Empty,
                PlanCode = dict["PlanCode"]?.ToString() ?? "STARTER",
                PlanName = dict["PlanName"]?.ToString() ?? string.Empty,
                DeploymentModel = dict.TryGetValue("DeploymentModel", out var dm) ? dm?.ToString() ?? "SINGLE_STORE" : "SINGLE_STORE",
                AdminUxMode = dict.TryGetValue("AdminUxMode", out var ux) && !string.IsNullOrWhiteSpace(ux?.ToString()) ? ux!.ToString()! : "FULL_ERP",
                EffectiveStatus = dict["EffectiveStatus"]?.ToString() ?? "ACTIVE",
                AccessMode = dict.TryGetValue("AccessMode", out var am) ? am?.ToString() ?? "FULL" : "FULL",
                BillingCycle = dict["BillingCycle"]?.ToString() ?? "YEARLY",
                EffectiveFromUtc = Convert.ToDateTime(dict["EffectiveFromUtc"]),
                ExpiresAtUtc = Convert.ToDateTime(dict["ExpiresAtUtc"]),
                DaysRemaining = Convert.ToInt32(dict["DaysRemaining"]),
                DaysPastExpiry = dict.TryGetValue("DaysPastExpiry", out var dpe) && dpe != null ? Convert.ToInt32(dpe) : 0,
                GraceDays = dict.TryGetValue("GraceDays", out var gd) && gd != null ? Convert.ToInt32(gd) : 7,
                ReadOnlyAfterGraceDays = dict.TryGetValue("ReadOnlyAfterGraceDays", out var ro) && ro != null ? Convert.ToInt32(ro) : 23,
                MaxUsers = Convert.ToInt32(dict["MaxUsers"]),
                MaxBranches = Convert.ToInt32(dict["MaxBranches"]),
                MaxWarehouses = Convert.ToInt32(dict["MaxWarehouses"]),
                MaxProducts = Convert.ToInt32(dict["MaxProducts"]),
                MaxStorageMb = Convert.ToInt32(dict["MaxStorageMb"]),
                MaxIndustries = dict.TryGetValue("MaxIndustries", out var mi) && mi != null ? Convert.ToInt32(mi) : 1,
                UsedUsers = Convert.ToInt32(dict["UsedUsers"]),
                UsedBranches = Convert.ToInt32(dict["UsedBranches"]),
                UsedWarehouses = Convert.ToInt32(dict["UsedWarehouses"]),
                UsedProducts = Convert.ToInt32(dict["UsedProducts"]),
                UsedStorageMb = Convert.ToInt32(dict["UsedStorageMb"])
            };

            foreach (var row in featRows)
            {
                var f = (IDictionary<string, object>)row;
                var code = f["FeatureCode"]?.ToString();
                if (!string.IsNullOrWhiteSpace(code))
                    dto.Features[code] = Convert.ToBoolean(f["IsEnabled"]);
            }

            // Merge CustomEntitlementsJson override (nếu khách VIP được bật/tắt module riêng)
            var customJson = dict.TryGetValue("CustomEntitlementsJson", out var cj) ? cj?.ToString() : null;
            if (!string.IsNullOrWhiteSpace(customJson))
            {
                try
                {
                    var overrides = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, bool>>(customJson);
                    if (overrides != null)
                    {
                        foreach (var kv in overrides)
                            dto.Features[kv.Key] = kv.Value;
                    }
                }
                catch { /* bỏ qua JSON lỗi định dạng */ }
            }

            return dto;
        }

        public async Task<dynamic?> CheckOrConsumeQuotaAsync(QuotaCheckRequest req)
        {
            if (req.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId là bắt buộc khi kiểm tra hạn mức License.");
            try
            {
                return await _repo.CheckOrConsumeQuotaAsync(req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<object> GetPlansCatalogAsync(bool includeInactive = true)
        {
            var (plans, entitlements) = await _repo.GetPlansCatalogAsync(includeInactive);
            return new { plans, entitlements };
        }

        public async Task<dynamic?> UpsertPlanAsync(UpsertPlanRequest req, string actor)
        {
            if (string.IsNullOrWhiteSpace(req.PlanCode) || string.IsNullOrWhiteSpace(req.PlanName))
                throw new BusinessException("Mã gói và tên gói không được để trống.");
            var saved = await _repo.UpsertPlanAsync(req);
            await _repo.LogPlatformAuditAsync(actor, "PLAN_UPSERT", null, null, $"Cập nhật gói dịch vụ {req.PlanCode} ({req.DeploymentModel})");
            return saved;
        }

        public async Task<dynamic?> UpsertPlanEntitlementAsync(UpsertPlanEntitlementRequest req, string actor)
        {
            var saved = await _repo.UpsertPlanEntitlementAsync(req);
            await _repo.LogPlatformAuditAsync(actor, "PLAN_ENTITLEMENT", null, null, $"Cập nhật tính năng {req.FeatureCode}={req.IsEnabled} cho gói {req.PlanCode}");
            return saved;
        }

        public Task<dynamic?> CreatePlanChangeRequestAsync(Guid orgId, string orgCode, CreatePlanChangeRequest req, string actor) =>
            _repo.CreatePlanChangeRequestAsync(orgId, orgCode, req, actor);

        public Task<IReadOnlyList<dynamic>> GetPlanChangeRequestsAsync(string? status) =>
            _repo.GetPlanChangeRequestsAsync(status);

        public async Task<dynamic?> ReviewPlanChangeRequestAsync(Guid requestId, ReviewPlanChangeRequest req, string actor)
        {
            var res = await _repo.ReviewPlanChangeRequestAsync(requestId, req, actor);
            await _repo.LogPlatformAuditAsync(actor, "REVIEW_REQUEST", null, null, $"Duyệt yêu cầu đổi gói {requestId}: {req.Decision}");
            return res;
        }

        public async Task<PagedResult<dynamic>> GetPlatformAuditPagedAsync(int page, int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            var (items, total) = await _repo.GetPlatformAuditPagedAsync(validPage, validPageSize);
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = validPage, PageSize = validPageSize };
        }

        public Task<dynamic?> RunDailyLifecycleSweepAsync() => _repo.RunDailyLifecycleSweepAsync();
    }
}
