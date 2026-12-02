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

        public PlatformAppService(PlatformRepository repo, IWebHostEnvironment env)
        {
            _repo = repo;
            _storageRoot = Path.Combine(env.ContentRootPath, "Storage", "Uploads");
            Directory.CreateDirectory(_storageRoot);
        }

        public async Task<object> GetNotificationsPagedAsync(Guid? organizationId, bool onlyUnread, int page, int pageSize)
        {
            var (items, total, unread) = await _repo.GetNotificationsPagedAsync(organizationId, onlyUnread, page, pageSize);
            return new { items, totalCount = total, unreadCount = unread, page, pageSize };
        }

        public Task<dynamic?> CreateNotificationIdempotentAsync(NotificationEventRequest req)
        {
            if (req.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(req.Title))
                throw new BusinessException("Tiêu đề thông báo không được để trống.");
            return _repo.CreateNotificationIdempotentAsync(req);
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
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                SizeBytes = file.Length,
                Sha256Hash = sha256Hex,
                ReferenceType = referenceType,
                ReferenceId = referenceId,
                UploadedBy = uploadedBy
            });

            return saved ?? throw new BusinessException("Không thể lưu metadata tệp.");
        }

        public async Task<PagedResult<StoredFileDto>> GetFilesPagedAsync(Guid? organizationId, string? category, int page, int pageSize)
        {
            var (items, total) = await _repo.GetFilesPagedAsync(organizationId, category, page, pageSize);
            return new PagedResult<StoredFileDto> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public async Task<(StoredFileDto Meta, string FullPath)> ResolveFileForDownloadAsync(Guid fileId)
        {
            var meta = await _repo.GetFileByIdAsync(fileId)
                ?? throw new NotFoundException($"Không tìm thấy tệp '{fileId}'.");
            var fullPath = Path.Combine(_storageRoot, meta.StoredPath);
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
            catch (SqlException ex) when (ex.Number == 50001 || ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public Task<IReadOnlyList<dynamic>> GetWorkflowDefinitionsAsync() => _repo.GetWorkflowDefinitionsAsync();

        public async Task<PagedResult<dynamic>> GetApprovalsPagedAsync(Guid? organizationId, string? status, int page, int pageSize)
        {
            var (items, total) = await _repo.GetApprovalsPagedAsync(organizationId, status, page, pageSize);
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public async Task<dynamic?> SubmitApprovalAsync(Guid organizationId, SubmitApprovalRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.DocumentNo) || string.IsNullOrWhiteSpace(req.Summary))
                throw new BusinessException("Số chứng từ và nội dung tóm tắt là bắt buộc.");
            try
            {
                return await _repo.SubmitApprovalAsync(organizationId, req);
            }
            catch (SqlException ex) when (ex.Number == 50001 || ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public async Task<dynamic?> DecideApprovalAsync(Guid requestId, DecideApprovalRequest req)
        {
            try
            {
                return await _repo.DecideApprovalAsync(requestId, req);
            }
            catch (SqlException ex) when (ex.Number == 50001 || ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }
    }
}
