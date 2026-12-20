using System.Data;
using AccountingService.Data;
using AccountingService.Models;
using Dapper;

namespace AccountingService.Repositories
{
    public class AccountingRepository
    {
        private readonly AccountingDbContext _db;

        public AccountingRepository(AccountingDbContext db) => _db = db;

        public async Task<IReadOnlyList<dynamic>> GetChartOfAccountsAsync()
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>("acc.usp_Account_GetAll", commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> PostJournalAsync(Guid organizationId, PostJournalRequest req)
        {
            using var conn = _db.CreateConnection();
            var dt = new DataTable();
            dt.Columns.Add("LineNum", typeof(int));
            dt.Columns.Add("AccountCode", typeof(string));
            dt.Columns.Add("DebitAmount", typeof(decimal));
            dt.Columns.Add("CreditAmount", typeof(decimal));
            dt.Columns.Add("LineNote", typeof(string));

            for (int i = 0; i < req.Lines.Count; i++)
            {
                var l = req.Lines[i];
                dt.Rows.Add(i + 1, l.AccountCode.Trim(), l.DebitAmount, l.CreditAmount, (object?)l.LineNote ?? DBNull.Value);
            }

            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId);
            p.Add("@EntryDate", (req.EntryDate ?? DateTime.UtcNow).Date);
            p.Add("@SourceType", string.IsNullOrWhiteSpace(req.SourceType) ? "MANUAL" : req.SourceType.Trim().ToUpperInvariant());
            p.Add("@ReferenceNo", req.ReferenceNo);
            p.Add("@Description", req.Description);
            p.Add("@CreatedBy", string.IsNullOrWhiteSpace(req.CreatedBy) ? "ketoan" : req.CreatedBy);
            p.Add("@Lines", dt.AsTableValuedParameter("acc.JournalLineTvp"));

            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Journal_Post",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(IReadOnlyList<object> Items, int TotalCount)> GetJournalsPagedAsync(
            Guid? organizationId, string? sourceType, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "acc.usp_Journal_GetPaged",
                new { OrganizationId = organizationId, SourceType = sourceType, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);

            var headers = (await multi.ReadAsync<dynamic>()).ToList();
            var lines = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();

            var linesByEntry = lines.GroupBy(l => (Guid)l.JournalEntryId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var items = headers.Select(h => (object)new
            {
                journalEntryId = (Guid)h.JournalEntryId,
                organizationId = (Guid)h.OrganizationId,
                entryNo = (string)h.EntryNo,
                entryDate = h.EntryDate,
                sourceType = (string)h.SourceType,
                referenceNo = (string?)h.ReferenceNo,
                description = (string)h.Description,
                totalDebit = (decimal)h.TotalDebit,
                totalCredit = (decimal)h.TotalCredit,
                status = (string)h.Status,
                createdBy = (string)h.CreatedBy,
                createdAtUtc = h.CreatedAtUtc,
                lines = linesByEntry.TryGetValue((Guid)h.JournalEntryId, out var ls) ? ls : new List<dynamic>()
            }).ToList();

            return (items, total);
        }

        public async Task<dynamic?> HandleOrderPaidEventAsync(AccountingOrderPaidEvent evt)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Event_PostOrderPaid",
                new
                {
                    evt.MessageId,
                    evt.OrganizationId,
                    evt.OrderNo,
                    evt.GrandTotal,
                    evt.PaidAmount,
                    evt.TaxAmount,
                    evt.CogsAmount,
                    evt.PaymentMethod,
                    evt.IncludeCogs
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> HandleOrderShippedEventAsync(AccountingOrderShippedEvent evt)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Event_PostOrderShipped",
                new
                {
                    evt.MessageId,
                    evt.OrganizationId,
                    evt.OrderNo,
                    evt.ShipmentNo,
                    evt.CogsAmount,
                    evt.OrderGrandTotal,
                    evt.OrderTaxAmount,
                    evt.OrderPaidAmount,
                    evt.IsFinalShipment
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> HandleGrnReceivedEventAsync(AccountingGrnReceivedEvent evt)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Event_PostGrnReceived",
                new
                {
                    evt.MessageId,
                    evt.OrganizationId,
                    evt.GrnNo,
                    evt.PoNo,
                    evt.TotalInventoryValue,
                    evt.Notes
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> HandleOrderReturnedEventAsync(AccountingOrderReturnedEvent evt)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Event_PostOrderReturned",
                new
                {
                    evt.MessageId,
                    evt.OrganizationId,
                    evt.ReturnNo,
                    evt.RefundAmount,
                    evt.NetReturnRevenue,
                    evt.ReturnTaxAmount,
                    evt.ReturnedCogsAmount,
                    evt.RestockType,
                    evt.RefundMethod
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> HandlePurchaseReturnEventAsync(AccountingPurchaseReturnEvent evt)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Event_PostPurchaseReturn",
                new
                {
                    evt.MessageId,
                    evt.OrganizationId,
                    evt.ReturnNo,
                    evt.InventoryAmount,
                    evt.VatAmount,
                    evt.EntryDate
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> HandleLandedCostEventAsync(AccountingLandedCostEvent evt)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Event_PostLandedCost",
                new
                {
                    evt.MessageId,
                    evt.OrganizationId,
                    evt.ReferenceNo,
                    evt.TotalCostAmount,
                    evt.CreditAccountCode,
                    evt.EntryDate
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetTrialBalanceAsync(Guid? organizationId, int days)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "acc.usp_Report_TrialBalance",
                new { OrganizationId = organizationId, Days = days },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> GetIncomeStatementAsync(Guid? organizationId, int days)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Report_IncomeStatement",
                new { OrganizationId = organizationId, Days = days },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetDashboardPnlTrendAsync(Guid? organizationId, int days)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "acc.usp_Dashboard_PnlTrend",
                new { OrganizationId = organizationId, Days = days },
                commandType: CommandType.StoredProcedure)).ToList();
        }
    }
}
