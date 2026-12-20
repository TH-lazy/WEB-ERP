using System.Data;
using CrmService.Data;
using Dapper;

namespace CrmService.Repositories;

public sealed class CreditAndDunningRepository
{
    private readonly CrmDbContext _db;
    public CreditAndDunningRepository(CrmDbContext db) => _db = db;

    public async Task<dynamic?> CheckCreditExposureAsync(Guid orgId, Guid customerId, decimal newOrderTotal)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "crm.usp_Customer_CheckCreditExposure",
            new { OrganizationId = orgId, CustomerId = customerId, NewOrderTotal = newOrderTotal },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<List<dynamic>> GetArAgingReportAsync(Guid orgId, DateTime? asOfDate)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "crm.usp_Report_ArAging",
            new { OrganizationId = orgId, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    /// <summary>
    /// DEF-V20-006: Khi orgId == null (chạy từ DunningSchedulerWorker ngoài HTTP context),
    /// sử dụng CreateSystemConnection() (IsSystemBypass = 1) để Fail-Closed SQL RLS không lọc sạch dữ liệu.
    /// </summary>
    public async Task<dynamic?> RunDunningBatchAsync(Guid? orgId)
    {
        using var conn = orgId.HasValue && orgId.Value != Guid.Empty
            ? _db.CreateConnection()
            : _db.CreateSystemConnection();

        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "crm.usp_Dunning_RunBatch",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
    }
}

public sealed class PiiComplianceRepository
{
    private readonly CrmDbContext _db;
    public PiiComplianceRepository(CrmDbContext db) => _db = db;

    public async Task<(dynamic? Profile, List<dynamic> Addresses, dynamic? Financial)> ExportCustomerPiiAsync(Guid orgId, Guid customerId, string actor)
    {
        using var conn = _db.CreateConnection();
        using var multi = await conn.QueryMultipleAsync(
            "crm.usp_Customer_ExportPiiJson",
            new { OrganizationId = orgId, CustomerId = customerId, Actor = actor },
            commandType: CommandType.StoredProcedure);
        var profile = await multi.ReadFirstOrDefaultAsync<dynamic>();
        var addresses = (await multi.ReadAsync<dynamic>()).ToList();
        var financial = await multi.ReadFirstOrDefaultAsync<dynamic>();
        return (profile, addresses, financial);
    }

    public async Task<dynamic?> AnonymizeCustomerPiiAsync(Guid orgId, Guid customerId, string reason, string proofSha256, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "crm.usp_Customer_AnonymizePii",
            new
            {
                OrganizationId = orgId,
                CustomerId = customerId,
                Reason = reason,
                ProofSha256 = proofSha256,
                Actor = actor
            },
            commandType: CommandType.StoredProcedure);
    }
}
