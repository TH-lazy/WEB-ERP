using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using PurchaseService.Data;

namespace PurchaseService.Repositories;

public sealed class ThreeWayMatchingRepository
{
    private readonly PurchaseDbContext _db;
    public ThreeWayMatchingRepository(PurchaseDbContext db) => _db = db;

    public async Task<dynamic?> CreateAndMatchVendorInvoiceAsync(
        Guid orgId,
        Guid supplierId,
        Guid purchaseOrderId,
        string invoiceNo,
        DateTime invoiceDate,
        decimal subTotalAmount,
        decimal taxAmount,
        decimal totalAmount,
        string linesJson,
        string createdBy)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "pur.usp_VendorInvoice_CreateAndMatch",
            new
            {
                OrganizationId = orgId,
                SupplierId = supplierId,
                PurchaseOrderId = purchaseOrderId,
                InvoiceNo = invoiceNo,
                InvoiceDate = invoiceDate.Date,
                SubTotalAmount = subTotalAmount,
                TaxAmount = taxAmount,
                TotalAmount = totalAmount,
                MatchStatus = (string?)null,       // Server-computed inside SQL (DEF-V20-003)
                VarianceSummary = (string?)null,   // Server-computed inside SQL
                LinesJson = linesJson,
                CreatedBy = createdBy
            },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> ApproveVarianceAsync(Guid orgId, Guid vendorInvoiceId, string approvedBy, string? note)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "pur.usp_VendorInvoice_ApproveVariance",
            new { OrganizationId = orgId, VendorInvoiceId = vendorInvoiceId, ApprovedBy = approvedBy, ApprovalNote = note },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<PagedResult<dynamic>> GetVendorInvoicesPagedAsync(Guid orgId, string? matchStatus, int page, int pageSize)
    {
        using var conn = _db.CreateConnection();
        using var multi = await conn.QueryMultipleAsync(
            "pur.usp_VendorInvoice_GetPaged",
            new { OrganizationId = orgId, MatchStatus = matchStatus, Page = page, PageSize = pageSize },
            commandType: CommandType.StoredProcedure);
        var items = (await multi.ReadAsync<dynamic>()).ToList();
        var total = await multi.ReadFirstOrDefaultAsync<int>();
        return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<List<dynamic>> GetApAgingReportAsync(Guid orgId, DateTime? asOfDate)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "pur.usp_Report_ApAging",
            new { OrganizationId = orgId, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }
}

public sealed class PurchaseOutboxRepository
{
    private readonly PurchaseDbContext _db;
    public PurchaseOutboxRepository(PurchaseDbContext db) => _db = db;

    public async Task<List<dynamic>> GetPendingOutboxAsync(int batchSize = 50)
    {
        using var conn = _db.CreateSystemConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "pur.usp_Outbox_GetPending",
            new { BatchSize = batchSize },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task MarkOutboxProcessedAsync(long outboxMessageId, bool isSuccess, string? errorMessage = null)
    {
        using var conn = _db.CreateSystemConnection();
        await conn.ExecuteAsync(
            "pur.usp_Outbox_MarkProcessed",
            new { OutboxMessageId = outboxMessageId, IsSuccess = isSuccess, ErrorMessage = errorMessage },
            commandType: CommandType.StoredProcedure);
    }
}
