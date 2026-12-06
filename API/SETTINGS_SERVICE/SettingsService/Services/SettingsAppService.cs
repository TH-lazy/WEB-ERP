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
            if (req.Items == null || req.Items.Count == 0)
                throw new BusinessException("Danh sách thiết lập cần cập nhật không được để trống.");

            try
            {
                var updated = await _repo.UpsertBatchAsync(scopeLevel, organizationId, branchCode, userId, actorUsername, req.Items);
                await _cache.RemoveAsync($"cfg:eff:{organizationId:N}:{branchCode ?? "-"}:{userId:N}");
                await _cache.RemoveAsync($"cfg:eff:{organizationId:N}:-:{Guid.Empty:N}");
                return updated;
            }
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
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
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
        }

        public Task<PagedResult<SettingAuditLogDto>> GetHistoryPagedAsync(Guid? organizationId, int page, int pageSize) =>
            _repo.GetAuditHistoryPagedAsync(organizationId, page, pageSize);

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
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public async Task<int> UpsertTerminologyBatchAsync(Guid organizationId, string? actor, UpsertTerminologyRequest req)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại.");
            if (req.Items == null || req.Items.Count == 0)
                throw new BusinessException("Danh sách thuật ngữ cần cập nhật không được để trống.");

            try
            {
                return await _repo.UpsertTerminologyBatchAsync(organizationId, actor, req.Items);
            }
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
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
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }
    }
}
