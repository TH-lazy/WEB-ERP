using System.Data;
using Dapper;
using OrderService.Data;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Repositories
{
    public class OrderRepository
    {
        private readonly OrderDbContext _db;

        public OrderRepository(OrderDbContext db)
        {
            _db = db;
        }

        public async Task<IEnumerable<dynamic>> GetAllAsync(Guid? organizationId = null, int top = 100)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "ord.usp_Order_GetAll",
                new { OrganizationId = organizationId, Top = top },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<OrderPagedResult> GetPagedAsync(
            Guid? organizationId,
            string? search,
            string? orderStatus,
            string? channel,
            int page,
            int pageSize,
            DateTime? cursorCreatedAtUtc,
            Guid? cursorOrderId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Order_GetPaged",
                new
                {
                    OrganizationId = organizationId,
                    Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    OrderStatus = string.IsNullOrWhiteSpace(orderStatus) ? null : orderStatus.Trim(),
                    Channel = string.IsNullOrWhiteSpace(channel) ? null : channel.Trim(),
                    Page = page,
                    PageSize = pageSize,
                    CursorCreatedAtUtc = cursorCreatedAtUtc,
                    CursorOrderId = cursorOrderId
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            OrderQueueSummaryDto? summary = null;
            if (!multi.IsConsumed)
            {
                summary = await multi.ReadFirstOrDefaultAsync<OrderQueueSummaryDto>();
            }
            return new OrderPagedResult
            {
                Items = items,
                Page = page < 1 ? 1 : page,
                PageSize = pageSize is < 1 or > 200 ? 20 : pageSize,
                TotalCount = total,
                Summary = summary
            };
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetByCustomerPagedAsync(
            Guid organizationId,
            string customerRef,
            int page,
            int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Order_GetByCustomer",
                new
                {
                    OrganizationId = organizationId,
                    CustomerRef = customerRef.Trim(),
                    Page = page,
                    PageSize = pageSize
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new ERP.BuildingBlocks.Common.PagedResult<dynamic>
            {
                Items = items,
                Page = page < 1 ? 1 : page,
                PageSize = pageSize is < 1 or > 100 ? 20 : pageSize,
                TotalCount = total
            };
        }

        public async Task<List<dynamic>> GetExpiredReservedAsync(int batchSize = 20)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "ord.usp_Order_GetExpiredReserved",
                new { BatchSize = batchSize },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<List<dynamic>> GetPendingOutboxAsync(int batchSize = 50)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "msg.usp_Outbox_GetPendingBatch",
                new { BatchSize = batchSize },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task MarkOutboxProcessedAsync(long outboxMessageId, bool isSuccess, string? error = null)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "msg.usp_Outbox_MarkProcessed",
                new { OutboxMessageId = outboxMessageId, IsSuccess = isSuccess, Error = error },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object?> GetDetailByIdAsync(Guid orderId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Order_GetById",
                new { OrderId = orderId },
                commandType: CommandType.StoredProcedure);

            var order = await multi.ReadFirstOrDefaultAsync<dynamic>();
            if (order == null) return null;

            var lines = (await multi.ReadAsync<dynamic>()).ToList();
            var payments = (await multi.ReadAsync<dynamic>()).ToList();
            var shipments = (await multi.ReadAsync<dynamic>()).ToList();
            var returns = (await multi.ReadAsync<dynamic>()).ToList();
            var histories = (await multi.ReadAsync<dynamic>()).ToList();

            return new { order, lines, payments, shipments, returns, histories };
        }

        public async Task<dynamic?> GetByIdempotencyKeyAsync(Guid idempotencyKey)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Order_GetByIdempotencyKey",
                new { IdempotencyKey = idempotencyKey },
                commandType: CommandType.StoredProcedure);
        }

        public async Task CreateAsync(
            Guid orderId,
            string orderNo,
            CreateOrderRequest request,
            string transactionType,
            decimal subTotal,
            decimal lineDiscountTotal,
            decimal orderDiscountTotal,
            decimal taxTotal,
            decimal grandTotal,
            decimal buybackTotal,
            decimal netSettlementAmount,
            DateTime? expiresAtUtc,
            List<(ComputedOrderLine Line, Guid? MsgId, decimal? UnitCostSnapshot, decimal BaseQtySnapshot)> preparedLines,
            string? initialStatus = null)
        {
            var linesTable = new DataTable();
            linesTable.Columns.Add("OrderLineId", typeof(Guid));
            linesTable.Columns.Add("LineNumber", typeof(int));
            linesTable.Columns.Add("WarehouseRef", typeof(string));
            linesTable.Columns.Add("ProductRef", typeof(Guid));
            linesTable.Columns.Add("VariantRef", typeof(Guid));
            linesTable.Columns.Add("SkuCode", typeof(string));
            linesTable.Columns.Add("ProductNameSnapshot", typeof(string));
            linesTable.Columns.Add("UnitCodeSnapshot", typeof(string));
            linesTable.Columns.Add("Qty", typeof(decimal));
            linesTable.Columns.Add("OriginalUnitPrice", typeof(decimal));
            linesTable.Columns.Add("UnitPrice", typeof(decimal));
            linesTable.Columns.Add("LineDiscount", typeof(decimal));
            linesTable.Columns.Add("AllocatedOrderDiscount", typeof(decimal));
            linesTable.Columns.Add("TaxRate", typeof(decimal));
            linesTable.Columns.Add("TaxAmount", typeof(decimal));
            linesTable.Columns.Add("LineTotal", typeof(decimal));
            linesTable.Columns.Add("ReserveMessageId", typeof(Guid));
            linesTable.Columns.Add("LineType", typeof(string));
            linesTable.Columns.Add("BaseUnitCodeSnapshot", typeof(string));
            linesTable.Columns.Add("BaseQtySnapshot", typeof(decimal));
            linesTable.Columns.Add("ConversionFactorSnapshot", typeof(decimal));
            linesTable.Columns.Add("PricingModeSnapshot", typeof(string));
            linesTable.Columns.Add("PricingParametersJson", typeof(string));
            linesTable.Columns.Add("UnitCostSnapshot", typeof(decimal));
            linesTable.Columns.Add("MatchedCodeSnapshot", typeof(string));

            foreach (var (line, msgId, unitCostSnapshot, baseQtySnapshot) in preparedLines)
            {
                var convFactor = line.Raw.ConversionFactorSnapshot > 0 ? line.Raw.ConversionFactorSnapshot : 1m;
                var baseUnit = string.IsNullOrWhiteSpace(line.Raw.BaseUnitCodeSnapshot)
                    ? line.Raw.UnitCodeSnapshot
                    : line.Raw.BaseUnitCodeSnapshot.Trim().ToUpperInvariant();
                linesTable.Rows.Add(
                    Guid.NewGuid(),
                    line.LineNumber,
                    line.WarehouseRef,
                    line.Raw.ProductRef,
                    line.Raw.VariantRef,
                    line.Raw.SkuCode,
                    line.Raw.ProductNameSnapshot,
                    line.Raw.UnitCodeSnapshot,
                    line.Raw.Qty,
                    line.Raw.OriginalUnitPrice > 0 ? line.Raw.OriginalUnitPrice : line.Raw.UnitPrice,
                    line.Raw.UnitPrice,
                    line.Raw.LineDiscount,
                    line.AllocatedOrderDiscount,
                    line.IsBuyback ? 0m : line.Raw.TaxRate,
                    line.TaxAmount,
                    line.NetLineTotal,
                    msgId.HasValue ? msgId.Value : DBNull.Value,
                    line.IsBuyback ? "BUYBACK" : "SALE",
                    baseUnit,
                    baseQtySnapshot,
                    convFactor,
                    string.IsNullOrWhiteSpace(line.Raw.PricingModeSnapshot) ? "FIXED" : line.Raw.PricingModeSnapshot.Trim().ToUpperInvariant(),
                    (object?)line.Raw.PricingParametersJson ?? DBNull.Value,
                    unitCostSnapshot.HasValue ? unitCostSnapshot.Value : DBNull.Value,
                    (object?)(string.IsNullOrWhiteSpace(line.Raw.MatchedCodeSnapshot) ? line.Raw.SkuCode : line.Raw.MatchedCodeSnapshot.Trim().ToUpperInvariant()) ?? DBNull.Value);
            }

            var p = new DynamicParameters();
            p.Add("@OrderId", orderId, DbType.Guid);
            p.Add("@OrderNo", orderNo, DbType.String);
            p.Add("@IdempotencyKey", request.IdempotencyKey, DbType.Guid);
            p.Add("@OriginalOrderId", request.OriginalOrderId, DbType.Guid);
            p.Add("@Channel", request.Channel, DbType.String);
            p.Add("@OrganizationId", request.OrganizationId, DbType.Guid);
            p.Add("@BranchCode", string.IsNullOrWhiteSpace(request.BranchCode) ? null : request.BranchCode.Trim().ToUpperInvariant(), DbType.String);
            p.Add("@WarehouseRef", request.WarehouseRef, DbType.String);
            p.Add("@TransactionType", transactionType, DbType.String);
            p.Add("@CustomerRef", request.CustomerRef, DbType.String);
            p.Add("@CustomerName", request.CustomerName, DbType.String);
            p.Add("@CustomerPhone", request.CustomerPhone, DbType.String);
            p.Add("@ShippingAddress", request.ShippingAddress, DbType.String);
            p.Add("@CurrencyCode", request.CurrencyCode, DbType.String);
            p.Add("@ExchangeRate", request.ExchangeRate, DbType.Decimal);
            p.Add("@SubTotal", subTotal, DbType.Decimal);
            p.Add("@LineDiscountTotal", lineDiscountTotal, DbType.Decimal);
            p.Add("@OrderDiscountAmount", orderDiscountTotal, DbType.Decimal);
            p.Add("@ShippingFee", Math.Max(0m, request.ShippingFee), DbType.Decimal);
            p.Add("@TaxAmount", taxTotal, DbType.Decimal);
            p.Add("@GrandTotal", grandTotal, DbType.Decimal);
            p.Add("@BuybackTotal", buybackTotal, DbType.Decimal);
            p.Add("@NetSettlementAmount", netSettlementAmount, DbType.Decimal);
            p.Add("@ExpiresAtUtc", expiresAtUtc, DbType.DateTime2);
            p.Add("@PromotionCode", request.PromotionCode, DbType.String);
            p.Add("@Notes", request.Notes, DbType.String);
            p.Add("@CreatedBy", request.CreatedBy ?? "system", DbType.String);
            p.Add("@Lines", linesTable.AsTableValuedParameter("ord.tt_SalesOrderLine"));
            p.Add("@InitialStatus", string.IsNullOrWhiteSpace(initialStatus) ? null : initialStatus.Trim().ToUpperInvariant(), DbType.String);
            p.Add("@PreferredPaymentMethod", string.IsNullOrWhiteSpace(request.PreferredPaymentMethod) ? null : request.PreferredPaymentMethod.Trim().ToUpperInvariant(), DbType.String);

            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("ord.usp_Order_Create", p, commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> ConfirmAsync(
            Guid orderId,
            ConfirmOrderRequest request,
            string confirmedBy,
            DataTable reserveLinesTable)
        {
            var p = new DynamicParameters();
            p.Add("@OrderId", orderId, DbType.Guid);
            p.Add("@WarehouseRef", string.IsNullOrWhiteSpace(request.WarehouseRef) ? null : request.WarehouseRef.Trim(), DbType.String);
            p.Add("@ShippingFee", request.ShippingFee, DbType.Decimal);
            p.Add("@OrderDiscountAmount", request.OrderDiscountAmount, DbType.Decimal);
            p.Add("@AdminNote", request.AdminNote, DbType.String);
            p.Add("@ConfirmedBy", confirmedBy, DbType.String);
            p.Add("@Lines", reserveLinesTable.AsTableValuedParameter("ord.tt_OrderConfirmLineReserve"));

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>("ord.usp_Order_Confirm", p, commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> CompleteAsync(Guid orderId, string actor, string? note)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "ord.usp_Order_Complete",
                new { OrderId = orderId, Actor = actor, Note = note },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> GetForCancelAsync(Guid orderId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Order_GetForCancel",
                new { OrderId = orderId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<dynamic>> CancelAsync(Guid orderId, string fromStatus, byte[] rowVersion, string reason, string actor)
        {
            var p = new DynamicParameters();
            p.Add("@OrderId", orderId, DbType.Guid);
            p.Add("@FromStatus", fromStatus, DbType.String);
            p.Add("@RowVersion", rowVersion, DbType.Binary, size: 8);
            p.Add("@Reason", reason, DbType.String);
            p.Add("@Actor", actor, DbType.String);

            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "ord.usp_Order_Cancel",
                p,
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<(dynamic? Order, List<dynamic> Lines)> GetForShipAsync(Guid orderId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Order_GetForShip",
                new { OrderId = orderId },
                commandType: CommandType.StoredProcedure);

            var order = await multi.ReadFirstOrDefaultAsync<dynamic>();
            if (order == null) return (null, new List<dynamic>());

            var lines = (await multi.ReadAsync<dynamic>()).ToList();
            return (order, lines);
        }

        public async Task<string> CreateShipmentAsync(
            Guid shipmentId,
            string shipmentNo,
            Guid orderId,
            string fromStatus,
            ShipOrderRequest request,
            DataTable shipLinesTable)
        {
            var p = new DynamicParameters();
            p.Add("@ShipmentId", shipmentId, DbType.Guid);
            p.Add("@ShipmentNo", shipmentNo, DbType.String);
            p.Add("@OrderId", orderId, DbType.Guid);
            p.Add("@FromStatus", fromStatus, DbType.String);
            p.Add("@WarehouseRef", request.WarehouseRef, DbType.String);
            p.Add("@CarrierCode", request.CarrierCode, DbType.String);
            p.Add("@TrackingNo", request.TrackingNo, DbType.String);
            p.Add("@CodAmount", request.CodAmount, DbType.Decimal);
            p.Add("@Actor", request.Actor ?? "system", DbType.String);
            p.Add("@Lines", shipLinesTable.AsTableValuedParameter("ord.tt_ShipmentLine"));
            p.Add("@NextStatusOut", dbType: DbType.String, size: 30, direction: ParameterDirection.Output);

            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("ord.usp_Order_Ship_Create", p, commandType: CommandType.StoredProcedure);
            return p.Get<string>("@NextStatusOut") ?? "SHIPPED";
        }

        public async Task<decimal> CreateReturnAsync(
            Guid returnId,
            string returnNo,
            Guid orderId,
            CreateReturnRequest request,
            DataTable returnLinesTable)
        {
            var p = new DynamicParameters();
            p.Add("@ReturnId", returnId, DbType.Guid);
            p.Add("@ReturnNo", returnNo, DbType.String);
            p.Add("@OrderId", orderId, DbType.Guid);
            p.Add("@Reason", request.Reason, DbType.String);
            p.Add("@Actor", request.Actor ?? "system", DbType.String);
            p.Add("@Lines", returnLinesTable.AsTableValuedParameter("ord.tt_SalesReturnLine"));
            p.Add("@TotalRefundOut", dbType: DbType.Decimal, precision: 18, scale: 2, direction: ParameterDirection.Output);

            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync("ord.usp_Order_Return_Create", p, commandType: CommandType.StoredProcedure);
            return p.Get<decimal>("@TotalRefundOut");
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetDeliveriesPagedAsync(Guid? organizationId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_DeliveryOrder_GetPaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new ERP.BuildingBlocks.Common.PagedResult<dynamic> { Items = items, Page = page < 1 ? 1 : page, PageSize = pageSize is < 1 or > 200 ? 20 : pageSize, TotalCount = total };
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetInvoicesPagedAsync(Guid? organizationId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Invoice_GetPaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new ERP.BuildingBlocks.Common.PagedResult<dynamic> { Items = items, Page = page < 1 ? 1 : page, PageSize = pageSize is < 1 or > 200 ? 20 : pageSize, TotalCount = total };
        }

        public async Task<dynamic> IssueInvoiceForOrderAsync(Guid orderId, string? buyerTaxCode = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "ord.usp_Invoice_IssueForOrder",
                new { OrderId = orderId, BuyerTaxCode = buyerTaxCode },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetSalesReportAsync(Guid? organizationId, int days = 30)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Report_SalesAndCogs",
                new { OrganizationId = organizationId, Days = days },
                commandType: CommandType.StoredProcedure);
            var summary = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var byChannel = (await multi.ReadAsync<dynamic>()).ToList();
            return new { summary, byChannel };
        }

        public async Task<object> GetDailyClosingReportAsync(Guid? organizationId, DateTime? reportDate = null)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Report_DailyClosing",
                new { OrganizationId = organizationId, ReportDate = reportDate?.Date },
                commandType: CommandType.StoredProcedure);
            var byMethod = (await multi.ReadAsync<dynamic>()).ToList();
            var refunds = await multi.ReadFirstOrDefaultAsync<dynamic>();
            return new { reportDate = (reportDate ?? DateTime.UtcNow).Date, byMethod, refunds };
        }

        public async Task EnqueueOutboxEventAsync(Guid messageId, string aggregateType, Guid aggregateId, string eventName, string payloadJson)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Outbox_EnqueueEvent",
                new { MessageId = messageId, AggregateType = aggregateType, AggregateId = aggregateId, EventName = eventName, Payload = payloadJson },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SetLineUnitCostAsync(Guid orderLineId, decimal unitCostSnapshot)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Order_SetLineUnitCost",
                new { OrderLineId = orderLineId, UnitCostSnapshot = unitCostSnapshot },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SetShipmentLineCostAsync(
            Guid shipmentLineId,
            Guid orderLineId,
            decimal unitCostSnapshot,
            decimal totalCostSnapshot,
            string costingMethodUsed,
            string? costAllocationsJson)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Order_SetShipmentLineCost",
                new
                {
                    ShipmentLineId = shipmentLineId,
                    OrderLineId = orderLineId,
                    UnitCostSnapshot = unitCostSnapshot,
                    TotalCostSnapshot = totalCostSnapshot,
                    CostingMethodUsed = costingMethodUsed,
                    CostAllocationsJson = costAllocationsJson
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SetLineCostMetaAsync(
            Guid orderLineId,
            string costStatus,
            string? costingMethodSnapshot = null,
            string? belowCostApprovedBy = null,
            string? belowCostReason = null)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Order_SetLineCostMeta",
                new
                {
                    OrderLineId = orderLineId,
                    CostStatus = costStatus,
                    CostingMethodSnapshot = costingMethodSnapshot,
                    BelowCostApprovedBy = belowCostApprovedBy,
                    BelowCostReason = belowCostReason
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> GetByOrderNoAsync(string orderNo)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Order_GetByOrderNo",
                new { OrderNo = orderNo },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetDashboardSalesOverviewAsync(
            Guid? organizationId,
            DateTime? fromUtc,
            DateTime? toUtc,
            string? warehouseRef,
            string? channel)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Dashboard_SalesOverview",
                new
                {
                    OrganizationId = organizationId,
                    FromUtc = fromUtc,
                    ToUtc = toUtc,
                    WarehouseRef = string.IsNullOrWhiteSpace(warehouseRef) ? null : warehouseRef.Trim(),
                    Channel = string.IsNullOrWhiteSpace(channel) ? null : channel.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);

            var kpi = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var trend = (await multi.ReadAsync<dynamic>()).ToList();
            var byChannel = (await multi.ReadAsync<dynamic>()).ToList();
            var skuPerformance = (await multi.ReadAsync<dynamic>()).ToList();

            var topProfitSkus = skuPerformance.Take(10).ToList();
            var lossOrLowMarginSkus = skuPerformance
                .Where(x =>
                {
                    var d = x as IDictionary<string, object>;
                    var gp = d != null && d.TryGetValue("GrossProfit", out var gVal) && gVal != null ? Convert.ToDecimal(gVal) : 0m;
                    var pct = d != null && d.TryGetValue("GrossMarginPct", out var pVal) && pVal != null ? Convert.ToDecimal(pVal) : 0m;
                    return gp < 0m || pct < 10m;
                })
                .OrderBy(x =>
                {
                    var d = x as IDictionary<string, object>;
                    return d != null && d.TryGetValue("GrossProfit", out var gVal) && gVal != null ? Convert.ToDecimal(gVal) : 0m;
                })
                .Take(10)
                .ToList();

            return new { kpi, trend, byChannel, topProfitSkus, lossOrLowMarginSkus };
        }

        public async Task SagaStartAsync(Guid sagaId, Guid orgId, string sagaType, string correlationRef, string? payloadJson = null)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Saga_Start",
                new { SagaId = sagaId, OrganizationId = orgId, SagaType = sagaType, CorrelationRef = correlationRef, PayloadJson = payloadJson },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SagaAdvanceAsync(Guid sagaId, string currentStep)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Saga_Advance",
                new { SagaId = sagaId, CurrentStep = currentStep },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SagaMarkCompensatingAsync(Guid sagaId, string? lastError)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Saga_MarkCompensating",
                new { SagaId = sagaId, LastError = lastError },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SagaCompleteAsync(Guid sagaId, string finalStatus = "COMPLETED", string? lastError = null)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Saga_Complete",
                new { SagaId = sagaId, FinalStatus = finalStatus, LastError = lastError },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> ArchiveProcessedOutboxAsync(int retentionDays = 90, int batchSize = 1000)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<int>(
                "msg.usp_Outbox_ArchiveProcessed",
                new { RetentionDays = retentionDays, BatchSize = batchSize },
                commandType: CommandType.StoredProcedure);
        }
    }
}
