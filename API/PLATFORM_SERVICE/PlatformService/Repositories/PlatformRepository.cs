using System.Data;
using Dapper;
using PlatformService.Data;
using PlatformService.Models;

namespace PlatformService.Repositories
{
    public class PlatformRepository
    {
        private readonly PlatformDbContext _db;

        public PlatformRepository(PlatformDbContext db) => _db = db;

        public async Task<(IReadOnlyList<dynamic> Items, int TotalCount, int UnreadCount)> GetNotificationsPagedAsync(
            Guid? organizationId, bool onlyUnread, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ntf.usp_Notification_GetPaged",
                new { OrganizationId = organizationId, OnlyUnread = onlyUnread, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var counts = await multi.ReadFirstOrDefaultAsync<dynamic>() as IDictionary<string, object>;
            int total = counts != null && counts.TryGetValue("TotalCount", out var tc) && tc != null ? Convert.ToInt32(tc) : 0;
            int unread = counts != null && counts.TryGetValue("UnreadCount", out var uc) && uc != null ? Convert.ToInt32(uc) : 0;
            return (items, total, unread);
        }

        public async Task<dynamic?> CreateNotificationIdempotentAsync(NotificationEventRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ntf.usp_Notification_CreateIdempotent",
                new
                {
                    req.MessageId,
                    req.OrganizationId,
                    req.RecipientRef,
                    req.Channel,
                    req.Category,
                    req.Severity,
                    req.Title,
                    req.Body,
                    req.ReferenceType,
                    req.ReferenceNo
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> MarkNotificationReadAsync(Guid? notificationId, Guid? organizationId)
        {
            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ntf.usp_Notification_MarkRead",
                new { NotificationId = notificationId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            return res != null ? (int)res.AffectedRows : 0;
        }

        public async Task<StoredFileDto?> SaveFileMetadataAsync(StoredFileDto dto)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<StoredFileDto>(
                "fil.usp_File_SaveMetadata",
                new
                {
                    dto.FileId,
                    dto.OrganizationId,
                    dto.Category,
                    dto.OriginalFileName,
                    dto.StoredPath,
                    dto.ContentType,
                    dto.SizeBytes,
                    dto.Sha256Hash,
                    dto.ReferenceType,
                    dto.ReferenceId,
                    dto.UploadedBy
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(IReadOnlyList<StoredFileDto> Items, int TotalCount)> GetFilesPagedAsync(
            Guid? organizationId, string? category, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "fil.usp_File_GetPaged",
                new { OrganizationId = organizationId, Category = category, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<StoredFileDto>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return (items, total);
        }

        public async Task<StoredFileDto?> GetFileByIdAsync(Guid fileId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<StoredFileDto>(
                "fil.usp_File_GetById",
                new { FileId = fileId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> SoftDeleteFileAsync(Guid fileId, Guid? organizationId)
        {
            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "fil.usp_File_SoftDelete",
                new { FileId = fileId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            return res != null ? (int)res.AffectedRows : 0;
        }

        public async Task<IReadOnlyList<dynamic>> GetPlansAsync()
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>("sub.usp_Plan_GetAll", commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> GetSubscriptionByOrgAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_Subscription_GetByOrg",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> ChangePlanAsync(Guid organizationId, string organizationCode, string planCode, string billingCycle)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_Subscription_ChangePlan",
                new { OrganizationId = organizationId, OrganizationCode = organizationCode, PlanCode = planCode, BillingCycle = billingCycle },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetWorkflowDefinitionsAsync()
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>("wf.usp_Workflow_GetDefinitions", commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<(IReadOnlyList<dynamic> Items, int TotalCount)> GetApprovalsPagedAsync(
            Guid? organizationId, string? status, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "wf.usp_Approval_GetPaged",
                new { OrganizationId = organizationId, Status = status, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return (items, total);
        }

        public async Task<dynamic?> SubmitApprovalAsync(Guid organizationId, SubmitApprovalRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "wf.usp_Approval_Submit",
                new
                {
                    OrganizationId = organizationId,
                    req.WorkflowCode,
                    req.DocumentNo,
                    req.Amount,
                    req.Summary,
                    req.RequestedBy
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> DecideApprovalAsync(Guid requestId, DecideApprovalRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "wf.usp_Approval_Decide",
                new
                {
                    RequestId = requestId,
                    req.Decision,
                    req.Actor,
                    req.Comment,
                    req.ApproverRolesCsv
                },
                commandType: CommandType.StoredProcedure);
        }

        // === V12.0: SAAS LICENSING, ENTITLEMENTS & QUOTA METERING ===
        public async Task<IReadOnlyList<dynamic>> GetAllLicensesAsync(string? status, int? expiringWithinDays)
        {
            using var conn = _db.CreateSystemConnection();
            return (await conn.QueryAsync<dynamic>(
                "sub.usp_License_GetAll",
                new { Status = status, ExpiringWithinDays = expiringWithinDays },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> IssueOrUpdateLicenseAsync(IssueLicenseRequest req, string actor)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_License_IssueOrUpdate",
                new
                {
                    req.OrganizationId,
                    req.OrganizationCode,
                    req.PlanCode,
                    req.Status,
                    req.BillingCycle,
                    req.DurationDays,
                    req.GraceDays,
                    req.MaxUsersOverride,
                    req.MaxBranchesOverride,
                    req.MaxWarehousesOverride,
                    req.MaxProductsOverride,
                    req.MaxStorageMbOverride,
                    req.CustomEntitlementsJson,
                    req.Notes,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(dynamic? License, IReadOnlyList<dynamic> Features)> GetEffectiveLicenseRawAsync(Guid organizationId)
        {
            using var conn = _db.CreateSystemConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sub.usp_License_GetEffectiveEntitlements",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            var lic = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var features = (await multi.ReadAsync<dynamic>()).ToList();
            return (lic, features);
        }

        public async Task<dynamic?> CheckOrConsumeQuotaAsync(QuotaCheckRequest req)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_Quota_ConsumeOrCheck",
                new
                {
                    req.OrganizationId,
                    req.MetricCode,
                    req.Delta,
                    req.CommitIncrement
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetPlanEntitlementsAsync()
        {
            using var conn = _db.CreateSystemConnection();
            return (await conn.QueryAsync<dynamic>(
                "sub.usp_PlanEntitlement_GetAll",
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<(IReadOnlyList<dynamic> Plans, IReadOnlyList<dynamic> Entitlements)> GetPlansCatalogAsync(bool includeInactive = true)
        {
            using var conn = _db.CreateSystemConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sub.usp_Plan_GetAll",
                new { IncludeInactive = includeInactive },
                commandType: CommandType.StoredProcedure);
            var plans = (await multi.ReadAsync<dynamic>()).ToList();
            var ents = (await multi.ReadAsync<dynamic>()).ToList();
            return (plans, ents);
        }

        public async Task<dynamic?> UpsertPlanAsync(UpsertPlanRequest req)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_Plan_Upsert",
                new
                {
                    req.PlanCode,
                    req.PlanName,
                    req.Description,
                    req.DeploymentModel,
                    req.PriceMonthlyVnd,
                    req.PriceYearlyVnd,
                    req.MaxUsers,
                    req.MaxBranches,
                    req.MaxWarehouses,
                    req.MaxProducts,
                    req.MaxStorageMb,
                    req.MaxIndustries,
                    req.TrialDays,
                    req.DefaultGraceDays,
                    req.LockLoginAfterGraceDays,
                    req.IncludesAccounting,
                    req.IncludesWorkflow,
                    req.IncludesEcosystem,
                    req.SortOrder,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> UpsertPlanEntitlementAsync(UpsertPlanEntitlementRequest req)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_PlanEntitlement_Upsert",
                new { req.PlanCode, req.FeatureCode, req.IsEnabled, req.QuotaLimit },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> CreatePlanChangeRequestAsync(Guid orgId, string orgCode, CreatePlanChangeRequest req, string actor)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_PlanChangeRequest_Create",
                new
                {
                    OrganizationId = orgId,
                    OrganizationCode = orgCode,
                    req.RequestedPlanCode,
                    req.RequestedCycle,
                    req.RequestType,
                    req.RequestNote,
                    RequestedBy = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetPlanChangeRequestsAsync(string? status)
        {
            using var conn = _db.CreateSystemConnection();
            return (await conn.QueryAsync<dynamic>(
                "sub.usp_PlanChangeRequest_GetAll",
                new { Status = status },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> ReviewPlanChangeRequestAsync(Guid requestId, ReviewPlanChangeRequest req, string actor)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_PlanChangeRequest_Review",
                new
                {
                    RequestId = requestId,
                    req.Decision,
                    ReviewedBy = actor,
                    req.ReviewNote,
                    req.DurationDays
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task LogPlatformAuditAsync(string actor, string actionType, Guid? targetOrgId, string? targetOrgCode, string summary, string? detailJson = null)
        {
            using var conn = _db.CreateSystemConnection();
            await conn.ExecuteAsync(
                "sub.usp_PlatformAudit_Log",
                new
                {
                    ActorUsername = actor,
                    ActionType = actionType,
                    TargetOrgId = targetOrgId,
                    TargetOrgCode = targetOrgCode,
                    Summary = summary,
                    DetailJson = detailJson
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(IReadOnlyList<dynamic> Items, int TotalCount)> GetPlatformAuditPagedAsync(int page, int pageSize)
        {
            using var conn = _db.CreateSystemConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sub.usp_PlatformAudit_GetPaged",
                new { Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return (items, total);
        }

        public async Task<dynamic?> RunDailyLifecycleSweepAsync()
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sub.usp_License_RunDailyLifecycleSweep",
                commandType: CommandType.StoredProcedure);
        }
    }
}
