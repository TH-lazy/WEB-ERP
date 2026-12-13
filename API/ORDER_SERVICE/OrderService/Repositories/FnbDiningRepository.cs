using System.Data;
using Dapper;
using OrderService.Data;
using OrderService.Models;

namespace OrderService.Repositories
{
    /// <summary>
    /// Tầng Data Access thuần túy (100% Stored Procedures — Zero Inline T-SQL) cho V15.0 F&B Dining, KDS & QR Menu.
    /// </summary>
    public class FnbDiningRepository
    {
        private readonly OrderDbContext _db;

        public FnbDiningRepository(OrderDbContext db)
        {
            _db = db;
        }

        public async Task<(List<dynamic> Zones, List<dynamic> Tables, List<dynamic> OpenSplitBills)> GetFloorStatusAsync(
            Guid organizationId,
            string? branchCode)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_DiningTable_GetFloorStatus",
                new { OrganizationId = organizationId, BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim() },
                commandType: CommandType.StoredProcedure);

            var zones = (await multi.ReadAsync<dynamic>()).ToList();
            var tables = (await multi.ReadAsync<dynamic>()).ToList();
            var openSplitBills = multi.IsConsumed ? new List<dynamic>() : (await multi.ReadAsync<dynamic>()).ToList();
            return (zones, tables, openSplitBills);
        }

        public async Task<dynamic?> UpsertZoneAsync(Guid organizationId, UpsertDiningZoneRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningZone_Upsert",
                new
                {
                    req.ZoneId,
                    OrganizationId = organizationId,
                    req.BranchCode,
                    req.ZoneCode,
                    req.ZoneName,
                    req.DisplayOrder
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> UpsertTableAsync(Guid organizationId, UpsertDiningTableRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningTable_Upsert",
                new
                {
                    req.TableId,
                    OrganizationId = organizationId,
                    req.BranchCode,
                    req.ZoneId,
                    req.TableCode,
                    req.TableName,
                    req.SeatCapacity,
                    req.Shape
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> OpenTabAsync(
            Guid organizationId,
            Guid tableId,
            string warehouseRef,
            int guestCount,
            string channel,
            string actor,
            bool useSystemConnection = false)
        {
            using var conn = useSystemConnection ? _db.CreateSystemConnection() : _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningTable_OpenTab",
                new
                {
                    OrganizationId = organizationId,
                    TableId = tableId,
                    WarehouseRef = warehouseRef,
                    GuestCount = guestCount,
                    Channel = channel,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> AddRoundAsync(
            Guid organizationId,
            Guid orderId,
            string branchCode,
            string actor,
            Guid? idempotencyKey,
            DataTable linesTvp,
            bool useSystemConnection = false)
        {
            using var conn = useSystemConnection ? _db.CreateSystemConnection() : _db.CreateConnection();
            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId);
            p.Add("@OrderId", orderId);
            p.Add("@BranchCode", branchCode);
            p.Add("@Actor", actor);
            p.Add("@IdempotencyKey", idempotencyKey);
            p.Add("@Lines", linesTvp.AsTableValuedParameter("ord.tt_FnbOrderLine"));
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_OpenTab_AddRound",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> VoidLineAsync(
            Guid organizationId,
            Guid orderId,
            Guid orderLineId,
            string voidReason,
            string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_OpenTab_VoidLine",
                new
                {
                    OrganizationId = organizationId,
                    OrderId = orderId,
                    OrderLineId = orderLineId,
                    VoidReason = voidReason,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> TransferTableAsync(Guid organizationId, Guid sourceTableId, Guid targetTableId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningTable_Transfer",
                new
                {
                    OrganizationId = organizationId,
                    FromTableId = sourceTableId,
                    ToTableId = targetTableId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> MergeTablesAsync(Guid organizationId, Guid sourceTableId, Guid targetTableId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_DiningTable_Merge",
                new
                {
                    OrganizationId = organizationId,
                    SourceTableId = sourceTableId,
                    TargetTableId = targetTableId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> SplitBillAsync(
            Guid organizationId,
            Guid sourceOrderId,
            string actor,
            DataTable splitLinesTvp)
        {
            using var conn = _db.CreateConnection();
            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId);
            p.Add("@SourceOrderId", sourceOrderId);
            p.Add("@Actor", actor);
            p.Add("@SplitLines", splitLinesTvp.AsTableValuedParameter("ord.tt_SplitLineId"));
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_OpenTab_SplitBill",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> PreCheckBillAsync(Guid organizationId, Guid orderId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_OpenTab_PreCheck",
                new { OrganizationId = organizationId, OrderId = orderId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(dynamic? Summary, List<dynamic> UnbackflushedLines)> CheckoutAndCloseAsync(
            Guid organizationId,
            Guid orderId,
            FnbCheckoutRequest req,
            string actor)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_OpenTab_CheckoutAndClose",
                new
                {
                    OrganizationId = organizationId,
                    OrderId = orderId,
                    req.PaymentMethod,
                    req.PaidAmount,
                    req.DiscountAmount,
                    Actor = actor,
                    req.IdempotencyKey
                },
                commandType: CommandType.StoredProcedure);

            var summary = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var lines = multi.IsConsumed ? new List<dynamic>() : (await multi.ReadAsync<dynamic>()).ToList();
            return (summary, lines);
        }

        public async Task<int> MarkLinesBackflushedAsync(Guid organizationId, Guid orderId, bool useSystemConnection = false)
        {
            using var conn = useSystemConnection ? _db.CreateSystemConnection() : _db.CreateConnection();
            var row = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_OpenTab_MarkLinesBackflushed",
                new { OrganizationId = organizationId, OrderId = orderId },
                commandType: CommandType.StoredProcedure);
            return row == null ? 0 : Convert.ToInt32(row.MarkedCount ?? 0);
        }

        public async Task<(List<dynamic> Tickets, List<dynamic> Items)> GetActiveKdsTicketsAsync(
            Guid organizationId,
            string? station)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Kds_GetActiveTickets",
                new
                {
                    OrganizationId = organizationId,
                    PrepStationCode = string.IsNullOrWhiteSpace(station) ? null : station.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);

            var tickets = (await multi.ReadAsync<dynamic>()).ToList();
            var items = multi.IsConsumed ? new List<dynamic>() : (await multi.ReadAsync<dynamic>()).ToList();
            return (tickets, items);
        }

        public async Task<dynamic?> GetKdsTicketByIdAsync(Guid organizationId, Guid ticketId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Kds_GetTicketById",
                new { OrganizationId = organizationId, TicketId = ticketId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> UpdateKdsTicketStatusAsync(Guid organizationId, Guid ticketId, string newStatus)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Kds_UpdateTicketStatus",
                new { OrganizationId = organizationId, TicketId = ticketId, NewStatus = newStatus },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> ResolveQrTableAsync(string qrToken)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_QrTable_ResolveByToken",
                new { QrToken = qrToken },
                commandType: CommandType.StoredProcedure);
        }
    }
}
