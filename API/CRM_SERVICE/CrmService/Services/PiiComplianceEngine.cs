using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using CrmService.Data;
using Dapper;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;

namespace CrmService.Services;

public sealed record CustomerPiiRecord(
    Guid CustomerId,
    string FullName,
    string? Phone,
    string? Email,
    string? IdentityNumber,
    IReadOnlyList<string> Addresses,
    int TotalHistoricalOrders,
    decimal TotalHistoricalSpendVnd);

public sealed record CustomerFinancialRetentionSummary(
    int TotalHistoricalOrders,
    decimal TotalHistoricalSpendVnd);

public sealed record PiiExportPackage(
    string SchemaVersion,
    Guid CustomerId,
    DateTime ExportedAtUtc,
    Dictionary<string, object?> PersonalData,
    IReadOnlyList<string> Addresses,
    CustomerFinancialRetentionSummary FinancialSummary);

public sealed record AnonymizedCustomerResult(
    Guid CustomerId,
    string FullName,
    string? Phone,
    string? Email,
    string? IdentityNumber,
    IReadOnlyList<string> Addresses,
    int TotalHistoricalOrders,
    decimal TotalHistoricalSpendVnd,
    string ErasureProofSha256);

public static class PiiComplianceEngine
{
    public static PiiExportPackage BuildExportPackage(CustomerPiiRecord record)
    {
        if (record == null) throw new BusinessException("Hồ sơ khách hàng không hợp lệ.");

        var personal = new Dictionary<string, object?>
        {
            ["fullName"] = record.FullName,
            ["phone"] = record.Phone,
            ["email"] = record.Email,
            ["identityNumber"] = record.IdentityNumber
        };

        return new PiiExportPackage(
            SchemaVersion: "ND13_GDPR_DSAR_V1",
            CustomerId: record.CustomerId,
            ExportedAtUtc: DateTime.UtcNow,
            PersonalData: personal,
            Addresses: record.Addresses.ToList(),
            FinancialSummary: new CustomerFinancialRetentionSummary(
                record.TotalHistoricalOrders,
                record.TotalHistoricalSpendVnd));
    }

    public static AnonymizedCustomerResult Anonymize(CustomerPiiRecord record)
    {
        if (record == null) throw new BusinessException("Hồ sơ khách hàng không hợp lệ.");

        var shortId = record.CustomerId.ToString("N")[..8].ToUpperInvariant();
        var proofInput = $"{record.CustomerId:N}|{DateTime.UtcNow:O}|ND13_ERASURE";
        var proofHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(proofInput))).ToLowerInvariant();

        return new AnonymizedCustomerResult(
            CustomerId: record.CustomerId,
            FullName: $"ANONYMIZED-{shortId}",
            Phone: null,
            Email: null,
            IdentityNumber: null,
            Addresses: Array.Empty<string>(),
            TotalHistoricalOrders: record.TotalHistoricalOrders,
            TotalHistoricalSpendVnd: record.TotalHistoricalSpendVnd,
            ErasureProofSha256: proofHash);
    }
}

public sealed class AnonymizeCustomerRequest
{
    [Required, StringLength(500, MinimumLength = 5)]
    public string Reason { get; set; } = "Yêu cầu xóa dữ liệu cá nhân theo Nghị định 13/2023/NĐ-CP";
}

public sealed class PiiComplianceAppService
{
    private readonly CrmDbContext _db;
    public PiiComplianceAppService(CrmDbContext db) => _db = db;

    public async Task<object> ExportCustomerPiiAsync(Guid orgId, Guid customerId, string actor)
    {
        using var conn = _db.CreateConnection();
        try
        {
            using var multi = await conn.QueryMultipleAsync(
                "crm.usp_Customer_ExportPiiJson",
                new { OrganizationId = orgId, CustomerId = customerId, Actor = actor },
                commandType: CommandType.StoredProcedure);
            var profile = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var addresses = (await multi.ReadAsync<dynamic>()).ToList();
            var financial = await multi.ReadFirstOrDefaultAsync<dynamic>();
            return new
            {
                schemaVersion = "ND13_GDPR_DSAR_V1",
                exportedAtUtc = DateTime.UtcNow,
                profile,
                addresses,
                financialRetentionSummary = financial
            };
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> AnonymizeCustomerPiiAsync(Guid orgId, Guid customerId, string reason, string actor)
    {
        var proofInput = $"{orgId:N}|{customerId:N}|{DateTime.UtcNow:O}|{actor}";
        var proofSha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(proofInput))).ToLowerInvariant();

        using var conn = _db.CreateConnection();
        try
        {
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
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
