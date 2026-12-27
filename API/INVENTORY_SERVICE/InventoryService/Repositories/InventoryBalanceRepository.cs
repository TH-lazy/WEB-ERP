using Dapper;
using InventoryService.Data;
using InventoryService.Models;
using System.Data;

namespace InventoryService.Repositories
{
    public class InventoryBalanceRepository
    {
        private readonly InventoryDbContext _context;

        public InventoryBalanceRepository(InventoryDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<InventoryBalance>> GetAllAsync(Guid? organizationId = null)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryAsync<InventoryBalance>(
                "inv.usp_InventoryBalance_GetAll",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<InventoryBalance>> GetByWarehouseAsync(string warehouseRef)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryAsync<InventoryBalance>(
                "inv.usp_InventoryBalance_GetByWarehouse",
                new { WarehouseRef = warehouseRef },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<InventoryBalance?> GetByWarehouseAndVariantAsync(string warehouseRef, Guid variantRef)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<InventoryBalance>(
                "inv.usp_InventoryBalance_GetByWarehouseAndVariant",
                new { WarehouseRef = warehouseRef, VariantRef = variantRef },
                commandType: CommandType.StoredProcedure);
        }

        public async Task ReserveAsync(ReserveRequest request)
        {
            var parameters = new DynamicParameters();
            parameters.Add("@MessageId", request.MessageId, DbType.Guid);
            parameters.Add("@RefNo", request.RefNo, DbType.String);
            parameters.Add("@WarehouseRef", request.WarehouseRef, DbType.String);
            parameters.Add("@RefLine", request.RefLine, DbType.Int32);
            parameters.Add("@VariantRef", request.VariantRef, DbType.Guid);
            parameters.Add("@SkuCode", request.SkuCode, DbType.String);
            parameters.Add("@Qty", request.Qty, DbType.Decimal);

            using IDbConnection connection = _context.CreateConnection();
            await connection.ExecuteAsync(
                "inv.usp_Reserve",
                parameters,
                commandType: CommandType.StoredProcedure);

            if (request.SagaId.HasValue && request.SagaId.Value != Guid.Empty && request.OrganizationId.HasValue && request.OrganizationId.Value != Guid.Empty)
            {
                await connection.ExecuteAsync(
                    "inv.usp_Reservation_CreateLease",
                    new
                    {
                        OrganizationId = request.OrganizationId.Value,
                        SagaId = request.SagaId.Value,
                        request.MessageId,
                        request.WarehouseRef,
                        request.VariantRef,
                        request.Qty,
                        request.RefNo,
                        TtlMinutes = request.LeaseTtlMinutes > 0 ? request.LeaseTtlMinutes : 5
                    },
                    commandType: CommandType.StoredProcedure);
            }
        }

        public async Task<int> CommitReservationLeaseAsync(Guid organizationId, Guid sagaId, Guid orderId)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<int>(
                "inv.usp_Reservation_CommitOrder",
                new { OrganizationId = organizationId, SagaId = sagaId, OrderId = orderId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task ReleaseAsync(ReleaseRequest request)
        {
            var parameters = new DynamicParameters();
            parameters.Add("@MessageId", request.MessageId, DbType.Guid);
            parameters.Add("@RefNo", request.RefNo, DbType.String);
            parameters.Add("@WarehouseRef", request.WarehouseRef, DbType.String);
            parameters.Add("@RefLine", request.RefLine, DbType.Int32);
            parameters.Add("@VariantRef", request.VariantRef, DbType.Guid);
            parameters.Add("@Qty", request.Qty, DbType.Decimal);

            using IDbConnection connection = _context.CreateConnection();
            await connection.ExecuteAsync(
                "inv.usp_Release",
                parameters,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IssueCostResponse> IssueAsync(IssueRequest request)
        {
            var parameters = new DynamicParameters();
            parameters.Add("@MessageId", request.MessageId, DbType.Guid);
            parameters.Add("@RefNo", request.RefNo, DbType.String);
            parameters.Add("@WarehouseRef", request.WarehouseRef, DbType.String);
            parameters.Add("@RefLine", request.RefLine, DbType.Int32);
            parameters.Add("@VariantRef", request.VariantRef, DbType.Guid);
            parameters.Add("@Qty", request.Qty, DbType.Decimal);
            parameters.Add("@CostingMethodOverride", string.IsNullOrWhiteSpace(request.CostingMethodOverride) ? null : request.CostingMethodOverride.Trim().ToUpperInvariant(), DbType.String);
            parameters.Add("@SerialNo", string.IsNullOrWhiteSpace(request.SerialNo) ? null : request.SerialNo.Trim(), DbType.String);
            parameters.Add("@LotNumber", string.IsNullOrWhiteSpace(request.LotNumber) ? null : request.LotNumber.Trim(), DbType.String);
            parameters.Add("@ConsumeReservation", request.ConsumeReservation, DbType.Boolean);

            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_Issue",
                parameters,
                commandType: CommandType.StoredProcedure);

            var summary = await multi.ReadFirstOrDefaultAsync<IssueCostResponse>() ?? new IssueCostResponse { IssuedQty = request.Qty };
            if (!multi.IsConsumed)
            {
                summary.Allocations = (await multi.ReadAsync<CostAllocationItem>()).ToList();
            }
            return summary;
        }

        public async Task<ReceiptPoResponse> CreateReceiptPoAsync(ReceiptPoRequest request)
        {
            var linesTable = new DataTable();
            linesTable.Columns.Add("VariantRef", typeof(Guid));
            linesTable.Columns.Add("ProductRef", typeof(Guid));
            linesTable.Columns.Add("LineQty", typeof(decimal));
            linesTable.Columns.Add("UnitCost", typeof(decimal));
            linesTable.Columns.Add("LandedCostPerUnit", typeof(decimal));
            linesTable.Columns.Add("LotNumber", typeof(string));
            linesTable.Columns.Add("ExpiryDate", typeof(DateTime));
            linesTable.Columns.Add("SerialNo", typeof(string));

            foreach (var line in request.Lines)
            {
                linesTable.Rows.Add(
                    line.VariantRef,
                    line.ProductRef,
                    line.LineQty,
                    line.UnitCost,
                    Math.Max(0m, line.LandedCostPerUnit),
                    string.IsNullOrWhiteSpace(line.LotNumber) ? DBNull.Value : line.LotNumber.Trim(),
                    line.ExpiryDate.HasValue ? line.ExpiryDate.Value.Date : DBNull.Value,
                    string.IsNullOrWhiteSpace(line.SerialNo) ? DBNull.Value : line.SerialNo.Trim());
            }

            var parameters = new DynamicParameters();
            parameters.Add("@WarehouseId", request.WarehouseId, DbType.Guid);
            parameters.Add("@LocationId", request.LocationId == Guid.Empty ? (Guid?)null : request.LocationId, DbType.Guid);
            parameters.Add("@OrganizationId", request.OrganizationId, DbType.Guid);
            parameters.Add("@BusinessDocNo", request.BusinessDocNo, DbType.String);
            parameters.Add("@Lines", linesTable.AsTableValuedParameter("inv.tt_ReceiptLineV2"));
            parameters.Add("@Remarks", request.Remarks, DbType.String);
            parameters.Add("@CreatedBy", string.IsNullOrWhiteSpace(request.CreatedBy) ? "system" : request.CreatedBy, DbType.String);
            parameters.Add("@DocumentNoOut", dbType: DbType.String, size: 50, direction: ParameterDirection.Output);
            parameters.Add("@TxnCodeOut", dbType: DbType.String, size: 50, direction: ParameterDirection.Output);
            parameters.Add("@LineCountOut", dbType: DbType.Int32, direction: ParameterDirection.Output);

            using IDbConnection connection = _context.CreateConnection();
            await connection.ExecuteAsync(
                "inv.usp_ReceiptPO_CreateV2",
                parameters,
                commandType: CommandType.StoredProcedure);

            return new ReceiptPoResponse
            {
                DocumentNo = parameters.Get<string>("@DocumentNoOut") ?? string.Empty,
                TxnCode = parameters.Get<string>("@TxnCodeOut") ?? string.Empty,
                LineCount = parameters.Get<int>("@LineCountOut")
            };
        }

        public async Task<IEnumerable<dynamic>> GetWarehousesAsync(Guid? organizationId = null, bool includeInactive = false)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryAsync<dynamic>(
                "inv.usp_Warehouse_GetAll",
                new { OrganizationId = organizationId, IncludeInactive = includeInactive },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetRecentDocumentsAsync(int top = 50)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryAsync<dynamic>(
                "inv.usp_InventoryDocument_GetRecent",
                new { Top = top },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<InventoryBalance>> GetPagedAsync(
            Guid? organizationId,
            string? search,
            string? warehouseRef,
            bool lowStockOnly,
            decimal lowThreshold,
            string sortBy,
            int page,
            int pageSize)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_InventoryBalance_GetPaged",
                new
                {
                    OrganizationId = organizationId,
                    Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    WarehouseRef = string.IsNullOrWhiteSpace(warehouseRef) ? null : warehouseRef.Trim(),
                    LowStockOnly = lowStockOnly,
                    LowThreshold = lowThreshold,
                    SortBy = sortBy,
                    Page = page,
                    PageSize = pageSize
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<InventoryBalance>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new ERP.BuildingBlocks.Common.PagedResult<InventoryBalance>
            {
                Items = items,
                Page = page < 1 ? 1 : page,
                PageSize = pageSize is < 1 or > 200 ? 20 : pageSize,
                TotalCount = total
            };
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetDocumentsPagedAsync(
            Guid? organizationId,
            int page,
            int pageSize)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_InventoryDocument_GetPaged",
                new
                {
                    OrganizationId = organizationId,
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
                PageSize = pageSize is < 1 or > 200 ? 20 : pageSize,
                TotalCount = total
            };
        }

        public async Task<dynamic?> ReturnRestockAsync(ReturnRestockRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<dynamic>(
                "inv.usp_Return_Restock",
                new { req.RefNo, req.WarehouseRef, req.VariantRef, req.Qty, req.RestockType, req.Reason, req.OriginalUnitCost },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> UpsertWarehouseAsync(UpsertWarehouseRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_Warehouse_Upsert",
                new
                {
                    req.WarehouseId,
                    req.OrganizationId,
                    WarehouseCode = string.IsNullOrWhiteSpace(req.WarehouseCode) ? null : req.WarehouseCode.Trim(),
                    req.WarehouseName,
                    req.WarehouseType,
                    req.AddressLine,
                    req.ContactName,
                    req.PhoneNumber,
                    req.IsDefaultWarehouse,
                    req.AllowNegativeStock,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetTransfersPagedAsync(Guid? organizationId, int page, int pageSize)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_StockTransfer_GetPaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new ERP.BuildingBlocks.Common.PagedResult<dynamic> { Items = items, Page = page < 1 ? 1 : page, PageSize = pageSize is < 1 or > 200 ? 20 : pageSize, TotalCount = total };
        }

        public async Task<dynamic> CreateTransferOutAsync(Guid transferId, string transferNo, CreateStockTransferRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_StockTransfer_CreateOut",
                new { TransferId = transferId, TransferNo = transferNo, req.OrganizationId, req.FromWarehouseId, req.ToWarehouseId, req.VariantRef, req.Qty, req.Notes, CreatedBy = req.CreatedBy ?? "system" },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> CompleteTransferInAsync(Guid transferId)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_StockTransfer_CompleteIn",
                new { TransferId = transferId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetAdjustmentsPagedAsync(Guid? organizationId, int page, int pageSize)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_StockAdjustment_GetPaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new ERP.BuildingBlocks.Common.PagedResult<dynamic> { Items = items, Page = page < 1 ? 1 : page, PageSize = pageSize is < 1 or > 200 ? 20 : pageSize, TotalCount = total };
        }

        public async Task<dynamic> CreateAdjustmentAsync(Guid adjId, string adjNo, CreateStockAdjustmentRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_StockAdjustment_CreateAndPost",
                new { AdjustmentId = adjId, AdjustmentNo = adjNo, req.OrganizationId, req.WarehouseId, req.VariantRef, req.CountedQty, req.Reason, CreatedBy = req.CreatedBy ?? "system" },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetSerialsPagedAsync(Guid? organizationId, string? search, string? status, int page, int pageSize)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_Serial_GetPaged",
                new { OrganizationId = organizationId, Search = search, Status = status, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new ERP.BuildingBlocks.Common.PagedResult<dynamic> { Items = items, Page = page < 1 ? 1 : page, PageSize = pageSize is < 1 or > 200 ? 20 : pageSize, TotalCount = total };
        }

        public async Task<dynamic> RegisterSerialAsync(RegisterSerialRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_Serial_Register",
                new { req.OrganizationId, req.WarehouseId, req.VariantRef, req.SkuCode, req.ProductName, req.SerialNo, req.ReceiptDocNo, req.WarrantyMonths },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> AssignSerialAsync(AssignSerialRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_Serial_AssignToOrder",
                new { req.SerialNo, req.OrderNo, req.CustomerName },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetFefoLotsAsync(Guid? organizationId, Guid? variantRef, int daysToExpire)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryAsync<dynamic>(
                "inv.usp_Lot_GetFefoCandidates",
                new { OrganizationId = organizationId, VariantRef = variantRef, DaysToExpire = daysToExpire },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> AllocateFefoAsync(AllocateFefoRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryAsync<dynamic>(
                "inv.usp_Lot_AllocateFefo",
                new { req.WarehouseId, req.VariantRef, req.QtyNeeded },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetInventoryValuationReportAsync(Guid? organizationId)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_Report_InventoryValuation",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            var warehouses = (await multi.ReadAsync<dynamic>()).ToList();
            var topSkus = (await multi.ReadAsync<dynamic>()).ToList();
            return new { warehouses, topSkus };
        }

        public async Task<decimal> GetAvgCostAsync(string warehouseRef, Guid variantRef)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<decimal>(
                "inv.usp_InventoryBalance_GetAvgCost",
                new { WarehouseRef = warehouseRef, VariantRef = variantRef },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> UpsertCatalogSnapshotAsync(CatalogSnapshotSyncRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_CatalogSnapshot_Upsert",
                new
                {
                    req.ProductId,
                    req.ProductVariantId,
                    req.ProductCode,
                    req.VariantCode,
                    SKU = req.Sku,
                    req.Barcode,
                    req.ProductNameSnapshot,
                    req.VariantNameSnapshot,
                    req.BaseUnitCode
                },
                commandType: CommandType.StoredProcedure);
        }

        // =====================================================================
        // QUẢN LÝ VỊ TRÍ KỆ / NGĂN LƯU KHO (100% Stored Procedure — inv.StorageLocations)
        // =====================================================================
        public async Task<List<StorageLocationDto>> GetStorageLocationsAsync(
            Guid? organizationId,
            Guid? warehouseId,
            bool includeInactive)
        {
            using IDbConnection connection = _context.CreateConnection();
            return (await connection.QueryAsync<StorageLocationDto>(
                "inv.usp_StorageLocation_GetAll",
                new
                {
                    OrganizationId = organizationId,
                    WarehouseId = warehouseId,
                    IncludeInactive = includeInactive
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<StorageLocationDto> UpsertStorageLocationAsync(
            Guid organizationId,
            UpsertStorageLocationRequest req,
            string? actorUsername)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<StorageLocationDto>(
                "inv.usp_StorageLocation_Upsert",
                new
                {
                    req.LocationId,
                    OrganizationId = organizationId,
                    req.WarehouseId,
                    req.LocationCode,
                    req.LocationName,
                    req.LocationType,
                    req.ParentLocationId,
                    req.SequenceNo,
                    req.IsPickable,
                    req.IsSellable,
                    req.IsQuarantine,
                    req.IsActive,
                    ActorUsername = actorUsername ?? "system"
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<ProductWarehouseLocationDto>> GetProductLocationsAsync(
            Guid? organizationId,
            Guid? productRef,
            Guid? variantRef)
        {
            using IDbConnection connection = _context.CreateConnection();
            return (await connection.QueryAsync<ProductWarehouseLocationDto>(
                "inv.usp_ProductLocation_GetByRef",
                new
                {
                    OrganizationId = organizationId,
                    ProductRef = productRef,
                    VariantRef = variantRef
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<string?> GetWarehouseCodeAsync(Guid warehouseId, Guid? organizationId)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstOrDefaultAsync<string?>(
                "inv.usp_Warehouse_GetCodeById",
                new { WarehouseId = warehouseId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<AssignStockLocationResult> AssignStockLocationAsync(
            Guid organizationId,
            AssignStockLocationRequest req,
            string? actorUsername)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<AssignStockLocationResult>(
                "inv.usp_InventoryBalance_AssignLocation",
                new
                {
                    OrganizationId = organizationId,
                    req.WarehouseId,
                    req.VariantRef,
                    req.FromLocationId,
                    req.TargetLocationId,
                    req.MoveQty,
                    ActorUsername = actorUsername ?? "system",
                    req.StockUnitRef
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> BuybackReceiveAsync(BuybackReceiveRequest req)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryFirstAsync<dynamic>(
                "inv.usp_InventoryBalance_BuybackReceive",
                new
                {
                    req.RefNo,
                    req.OrganizationId,
                    req.WarehouseRef,
                    req.ProductRef,
                    req.VariantRef,
                    req.SkuCode,
                    req.ProductName,
                    UnitCode = string.IsNullOrWhiteSpace(req.UnitCode) ? "CHI" : req.UnitCode.Trim().ToUpperInvariant(),
                    req.Qty,
                    req.UnitCost,
                    Reason = string.IsNullOrWhiteSpace(req.Reason) ? "Thu mua / Thu đổi tại quầy POS" : req.Reason.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<ERP.BuildingBlocks.Common.PagedResult<dynamic>> GetCostLayersPagedAsync(
            Guid? organizationId, string? warehouseRef, Guid? variantRef, string? search, bool onlyOpen, int page, int pageSize)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_CostLayer_GetPaged",
                new
                {
                    OrganizationId = organizationId,
                    WarehouseRef = string.IsNullOrWhiteSpace(warehouseRef) ? null : warehouseRef.Trim(),
                    VariantRef = variantRef,
                    Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    OnlyOpen = onlyOpen,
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
                PageSize = pageSize is < 1 or > 200 ? 20 : pageSize,
                TotalCount = total
            };
        }

        public async Task<IEnumerable<dynamic>> GetCostSummaryAsync(Guid? organizationId, string? warehouseRef, Guid? variantRef)
        {
            using IDbConnection connection = _context.CreateConnection();
            return await connection.QueryAsync<dynamic>(
                "inv.usp_InventoryCost_GetSummary",
                new
                {
                    OrganizationId = organizationId,
                    WarehouseRef = string.IsNullOrWhiteSpace(warehouseRef) ? null : warehouseRef.Trim(),
                    VariantRef = variantRef
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetDashboardInventorySummaryAsync(Guid? organizationId, string? warehouseRef, decimal lowThreshold = 10)
        {
            using IDbConnection connection = _context.CreateConnection();
            using var multi = await connection.QueryMultipleAsync(
                "inv.usp_Dashboard_InventorySummary",
                new
                {
                    OrganizationId = organizationId,
                    WarehouseRef = string.IsNullOrWhiteSpace(warehouseRef) ? null : warehouseRef.Trim(),
                    LowThreshold = lowThreshold
                },
                commandType: CommandType.StoredProcedure);

            var kpi = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var byWarehouse = (await multi.ReadAsync<dynamic>()).ToList();
            var lowStockItems = (await multi.ReadAsync<dynamic>()).ToList();
            return new { kpi, byWarehouse, lowStockItems };
        }

        public async Task<List<dynamic>> GetPendingOutboxAsync(int batchSize = 50)
        {
            using IDbConnection connection = _context.CreateConnection();
            return (await connection.QueryAsync<dynamic>(
                "inv.usp_Outbox_GetPendingBatch",
                new { BatchSize = batchSize },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task MarkOutboxProcessedAsync(long outboxMessageId, bool isSuccess, string? error = null)
        {
            using IDbConnection connection = _context.CreateConnection();
            await connection.ExecuteAsync(
                "inv.usp_Outbox_MarkProcessed",
                new { OutboxMessageId = outboxMessageId, IsSuccess = isSuccess, Error = error },
                commandType: CommandType.StoredProcedure);
        }
    }
}
