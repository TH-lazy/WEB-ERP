using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using SettingsService.Models;
using SettingsService.Repositories;

namespace SettingsService.Services
{
    /// <summary>
    /// Quy tắc kế thừa thiết lập thuần túy (Unit-testable):
    /// Thứ tự ưu tiên: User > Branch > Tenant > System > Default.
    /// Tôn trọng cờ IsUserOverridable / IsBranchOverridable / IsTenantOverridable (chặn ghi đè chính sách bảo mật).
    /// </summary>
    public static class SettingsInheritanceResolver
    {
        public static (string? Value, string Source) Resolve(
            string? defaultValue,
            string? systemValue,
            string? tenantValue,
            string? branchValue,
            string? userValue,
            bool isTenantOverridable,
            bool isBranchOverridable,
            bool isUserOverridable)
        {
            if (isUserOverridable && userValue != null) return (userValue, "USER");
            if (isBranchOverridable && branchValue != null) return (branchValue, "BRANCH");
            if (isTenantOverridable && tenantValue != null) return (tenantValue, "TENANT");
            if (systemValue != null) return (systemValue, "SYSTEM");
            return (defaultValue, "DEFAULT");
        }
    }

    public class SettingsAppService
    {
        private readonly SettingsRepository _repo;
        private readonly IAppCacheService _cache;

        public SettingsAppService(SettingsRepository repo, IAppCacheService cache)
        {
            _repo = repo;
            _cache = cache;
        }

        public Task<SettingDefinitionsResponse> GetDefinitionsAsync() =>
            _cache.GetOrSetAsync("cfg:definitions", () => _repo.GetDefinitionsAsync(), TimeSpan.FromMinutes(15))!;

        public Task<List<EffectiveSettingDto>> GetEffectiveAsync(Guid? organizationId, string? branchCode, Guid? userId)
        {
            var cacheKey = $"cfg:eff:{organizationId:N}:{branchCode ?? "-"}:{userId:N}";
            return _cache.GetOrSetAsync(cacheKey, () => _repo.GetEffectiveAsync(organizationId, branchCode, userId), TimeSpan.FromMinutes(3))!;
        }

        public async Task<int> UpsertScopeSettingsAsync(
            string scopeLevel,
            Guid? organizationId,
            string? branchCode,
            Guid? userId,
            string? actorUsername,
            UpsertSettingsRequest req)
        {
            if (req?.Items == null || req.Items.Count == 0)
                throw new BusinessException("Danh sách thiết lập cần cập nhật không được để trống.");

            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in req.Items)
            {
                if (item is null || string.IsNullOrWhiteSpace(item.SettingKey))
                    throw new BusinessException("Mỗi thiết lập phải có SettingKey hợp lệ (không được null/rỗng).");
                var key = item.SettingKey.Trim();
                if (key.Length > 120)
                    throw new BusinessException($"SettingKey '{key}' vượt quá 120 ký tự.");
                if (!seenKeys.Add(key))
                    throw new BusinessException($"SettingKey '{key}' bị trùng lặp trong cùng batch cập nhật.");
            }

            try
            {
                var updated = await _repo.UpsertBatchAsync(scopeLevel, organizationId, branchCode, userId, actorUsername, req.Items);
                await _cache.RemoveAsync($"cfg:eff:{organizationId:N}:{branchCode ?? "-"}:{userId:N}");
                await _cache.RemoveAsync($"cfg:eff:{organizationId:N}:-:{Guid.Empty:N}");
                return updated;
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<List<FeatureFlagDto>> GetFeatureFlagsAsync(Guid? organizationId)
        {
            var cacheKey = $"cfg:features:{organizationId:N}";
            return _cache.GetOrSetAsync(cacheKey, () => _repo.GetFeatureFlagsAsync(organizationId), TimeSpan.FromMinutes(3))!;
        }

        public async Task SetTenantFeatureAsync(Guid organizationId, string featureKey, bool isEnabled, string? actorUsername)
        {
            try
            {
                await _repo.SetTenantFeatureAsync(organizationId, featureKey, isEnabled, actorUsername);
                await _cache.RemoveAsync($"cfg:features:{organizationId:N}");
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<PagedResult<SettingAuditLogDto>> GetHistoryPagedAsync(Guid? organizationId, int page, int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            try
            {
                return await _repo.GetAuditHistoryPagedAsync(organizationId, validPage, validPageSize);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<List<TerminologyItemDto>> GetEffectiveTerminologyAsync(Guid? organizationId, string? industryCode) =>
            _repo.GetEffectiveTerminologyAsync(organizationId, industryCode);

        public async Task<List<TerminologyItemDto>> GetManageTerminologyAsync(Guid organizationId, string? industryCode, string? moduleCode)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại.");
            try
            {
                return await _repo.GetManageTerminologyAsync(organizationId, industryCode, moduleCode);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<int> UpsertTerminologyBatchAsync(Guid organizationId, string? actor, UpsertTerminologyRequest req)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại.");
            if (req?.Items == null || req.Items.Count == 0)
                throw new BusinessException("Danh sách thuật ngữ cần cập nhật không được để trống.");

            var seenTerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in req.Items)
            {
                if (item is null || string.IsNullOrWhiteSpace(item.TermKey))
                    throw new BusinessException("Mỗi mục thuật ngữ phải có TermKey hợp lệ.");
                var tk = item.TermKey.Trim();
                if (tk.Length > 80)
                    throw new BusinessException($"TermKey '{tk}' vượt quá 80 ký tự.");
                if (item.DisplayText != null && item.DisplayText.Length > 200)
                    throw new BusinessException($"DisplayText của '{tk}' vượt quá 200 ký tự.");
                if (!seenTerms.Add(tk))
                    throw new BusinessException($"TermKey '{tk}' bị trùng lặp trong cùng batch.");
            }

            try
            {
                return await _repo.UpsertTerminologyBatchAsync(organizationId, actor, req.Items);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<int> ResetTenantTerminologyAsync(Guid organizationId, string? moduleCode)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại.");
            try
            {
                return await _repo.ResetTenantTerminologyAsync(organizationId, moduleCode);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }
    }
}
