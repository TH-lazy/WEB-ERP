using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using SettingsService.Data;
using SettingsService.Models;

namespace SettingsService.Repositories
{
    public class SettingsRepository
    {
        private readonly SettingsDbContext _db;

        public SettingsRepository(SettingsDbContext db)
        {
            _db = db;
        }

        public async Task<SettingDefinitionsResponse> GetDefinitionsAsync()
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cfg.usp_Setting_GetDefinitions",
                commandType: CommandType.StoredProcedure);

            var groups = (await multi.ReadAsync<SettingGroupDto>()).ToList();
            var defs = (await multi.ReadAsync<SettingDefinitionDto>()).ToList();
            return new SettingDefinitionsResponse { Groups = groups, Definitions = defs };
        }

        public async Task<List<EffectiveSettingDto>> GetEffectiveAsync(Guid? organizationId, string? branchCode, Guid? userId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<EffectiveSettingDto>(
                "cfg.usp_Setting_GetEffective",
                new { OrganizationId = organizationId, BranchCode = branchCode, UserId = userId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<int> UpsertBatchAsync(
            string scopeLevel,
            Guid? organizationId,
            string? branchCode,
            Guid? userId,
            string? actorUsername,
            IEnumerable<SettingKeyValueInput> items)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("SettingKey", typeof(string));
            tvp.Columns.Add("SettingValue", typeof(string));
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items.Where(x => x != null && !string.IsNullOrWhiteSpace(x.SettingKey)))
            {
                var k = item.SettingKey.Trim();
                if (seen.Add(k))
                    tvp.Rows.Add(k, (object?)item.SettingValue ?? DBNull.Value);
            }

            var p = new DynamicParameters();
            p.Add("@ScopeLevel", scopeLevel);
            p.Add("@OrganizationId", organizationId);
            p.Add("@BranchCode", branchCode);
            p.Add("@UserId", userId);
            p.Add("@ActorUsername", actorUsername);
            p.Add("@Items", tvp.AsTableValuedParameter("cfg.tt_SettingKeyValue"));

            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                "cfg.usp_Setting_UpsertBatch",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<FeatureFlagDto>> GetFeatureFlagsAsync(Guid? organizationId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<FeatureFlagDto>(
                "cfg.usp_FeatureFlag_GetAll",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task SetTenantFeatureAsync(Guid organizationId, string featureKey, bool isEnabled, string? actorUsername)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cfg.usp_FeatureFlag_SetTenant",
                new { OrganizationId = organizationId, FeatureKey = featureKey, IsEnabled = isEnabled, ActorUsername = actorUsername },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<SettingAuditLogDto>> GetAuditHistoryPagedAsync(Guid? organizationId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cfg.usp_SettingAudit_GetPaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<SettingAuditLogDto>()).ToList();
            var total = await multi.ReadFirstAsync<int>();
            return new PagedResult<SettingAuditLogDto> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
        }

        public async Task<List<TerminologyItemDto>> GetEffectiveTerminologyAsync(Guid? organizationId, string? industryCode)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<TerminologyItemDto>(
                "[set].usp_Terminology_GetEffective",
                new
                {
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<List<TerminologyItemDto>> GetManageTerminologyAsync(Guid organizationId, string? industryCode, string? moduleCode)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<TerminologyItemDto>(
                "[set].usp_Terminology_GetManageList",
                new
                {
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim().ToUpperInvariant(),
                    ModuleCode = string.IsNullOrWhiteSpace(moduleCode) ? null : moduleCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<int> UpsertTerminologyBatchAsync(Guid organizationId, string? actor, IEnumerable<TerminologyKeyValueInput> items)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("TermKey", typeof(string));
            tvp.Columns.Add("DisplayText", typeof(string));
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items.Where(x => x != null && !string.IsNullOrWhiteSpace(x.TermKey)))
            {
                var k = item.TermKey.Trim();
                if (seen.Add(k))
                    tvp.Rows.Add(k, (object?)item.DisplayText ?? DBNull.Value);
            }

            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId, DbType.Guid);
            p.Add("@Actor", string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim(), DbType.String);
            p.Add("@Items", tvp.AsTableValuedParameter("[set].tt_TerminologyValueItem"));

            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                "[set].usp_Terminology_UpsertBatch",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> ResetTenantTerminologyAsync(Guid organizationId, string? moduleCode)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                "[set].usp_Terminology_ResetTenant",
                new
                {
                    OrganizationId = organizationId,
                    ModuleCode = string.IsNullOrWhiteSpace(moduleCode) ? null : moduleCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}
