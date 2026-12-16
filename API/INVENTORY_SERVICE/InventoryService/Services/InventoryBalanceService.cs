using System.Net.Http.Json;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Validation;
using InventoryService.Models;
using InventoryService.Repositories;
using Microsoft.Data.SqlClient;

namespace InventoryService.Services
{
    public class InventoryBalanceService
    {
        private readonly InventoryBalanceRepository _repository;
        private readonly IHttpClientFactory? _httpFactory;
        private readonly ILogger<InventoryBalanceService>? _logger;

        public InventoryBalanceService(
            InventoryBalanceRepository repository,
            IHttpClientFactory? httpFactory = null,
            ILogger<InventoryBalanceService>? logger = null)
        {
            _repository = repository;
            _httpFactory = httpFactory;
            _logger = logger;
        }

        public Task<IEnumerable<InventoryBalance>> GetAllAsync(Guid? organizationId = null) => _repository.GetAllAsync(organizationId);

        public Task<PagedResult<InventoryBalance>> GetPagedAsync(
            Guid? organizationId,
            string? search,
            string? warehouseRef,
            bool lowStockOnly = false,
            decimal lowThreshold = 10,
            string sortBy = "sku_asc",
            int page = 1,
            int pageSize = 20) =>
            _repository.GetPagedAsync(organizationId, search, warehouseRef, lowStockOnly, lowThreshold, sortBy, page, pageSize);

        public Task<IEnumerable<dynamic>> GetWarehousesAsync(Guid? organizationId = null, bool includeInactive = false) =>
            _repository.GetWarehousesAsync(organizationId, includeInactive);

        public Task<IEnumerable<dynamic>> GetRecentDocumentsAsync(int top = 50) => _repository.GetRecentDocumentsAsync(top);

        public Task<PagedResult<dynamic>> GetDocumentsPagedAsync(Guid? organizationId, int page = 1, int pageSize = 20) =>
            _repository.GetDocumentsPagedAsync(organizationId, page, pageSize);

        public async Task<IEnumerable<InventoryBalance>> GetByWarehouseAsync(string warehouseRef)
        {
            if (string.IsNullOrWhiteSpace(warehouseRef))
                throw new BusinessException("WarehouseRef không được để trống.");

            return await _repository.GetByWarehouseAsync(warehouseRef.Trim());
        }

        public async Task<InventoryBalance> GetByWarehouseAndVariantAsync(string warehouseRef, Guid variantRef)
        {
            if (string.IsNullOrWhiteSpace(warehouseRef))
                throw new BusinessException("WarehouseRef không được để trống.");
            if (variantRef == Guid.Empty)
                throw new BusinessException("VariantRef không hợp lệ.");

            var data = await _repository.GetByWarehouseAndVariantAsync(warehouseRef.Trim(), variantRef);
            if (data == null)
                throw new NotFoundException("Không tìm thấy tồn kho theo kho và biến thể.");

            return data;
        }

        public async Task ReserveAsync(ReserveRequest request)
        {
            ValidateCommon(request.MessageId, request.RefNo, request.WarehouseRef, request.RefLine, request.VariantRef, request.Qty);
            if (string.IsNullOrWhiteSpace(request.SkuCode))
                throw new BusinessException("SkuCode không được để trống.");

            try
            {
                await _repository.ReserveAsync(request);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new BusinessException(string.IsNullOrWhiteSpace(ex.Message) ? "Số lượng reserve không hợp lệ." : ex.Message, ErrorCodes.InvalidQuantity, ex);
            }
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(string.IsNullOrWhiteSpace(ex.Message) ? "Không đủ tồn kho để reserve." : ex.Message, ErrorCodes.NotEnoughStock, ex);
            }
            catch (SqlException ex)
            {
                if (TryMapV4SqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<int> CommitReservationLeaseAsync(CommitReservationLeaseRequest request)
        {
            if (request.OrganizationId == Guid.Empty || request.SagaId == Guid.Empty || request.OrderId == Guid.Empty)
                throw new BusinessException("OrganizationId, SagaId và OrderId là bắt buộc khi chốt Reservation Lease.");
            return await _repository.CommitReservationLeaseAsync(request.OrganizationId, request.SagaId, request.OrderId);
        }

        public async Task ReleaseAsync(ReleaseRequest request)
        {
            ValidateCommon(request.MessageId, request.RefNo, request.WarehouseRef, request.RefLine, request.VariantRef, request.Qty);

            try
            {
                await _repository.ReleaseAsync(request);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new BusinessException(string.IsNullOrWhiteSpace(ex.Message) ? "Số lượng release không hợp lệ." : ex.Message, ErrorCodes.InvalidQuantity, ex);
            }
            catch (SqlException ex) when (ex.Number == 50003)
            {
                throw new BusinessException(string.IsNullOrWhiteSpace(ex.Message) ? "Số lượng release vượt quá lượng đã reserve." : ex.Message, ErrorCodes.ValidationError, ex);
            }
            catch (SqlException ex)
            {
                if (TryMapV4SqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<IssueCostResponse> IssueAsync(IssueRequest request)
        {
            ValidateCommon(request.MessageId, request.RefNo, request.WarehouseRef, request.RefLine, request.VariantRef, request.Qty);

            try
            {
                return await _repository.IssueAsync(request);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new BusinessException(string.IsNullOrWhiteSpace(ex.Message) ? "Số lượng issue không hợp lệ." : ex.Message, ErrorCodes.InvalidQuantity, ex);
            }
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(string.IsNullOrWhiteSpace(ex.Message) ? "Không đủ tồn kho để xuất kho." : ex.Message, ErrorCodes.NotEnoughStock, ex);
            }
            catch (SqlException ex)
            {
                if (TryMapV4SqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<ReceiptPoResponse> CreateReceiptPoAsync(ReceiptPoRequest request)
        {
            if (request == null) throw new BusinessException("Request không được null.");
            if (request.OrganizationId == Guid.Empty) throw new BusinessException("OrganizationId không hợp lệ.");
            if (request.WarehouseId == Guid.Empty) throw new BusinessException("WarehouseId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(request.BusinessDocNo)) throw new BusinessException("BusinessDocNo (Mã PO) không được để trống.");
            if (request.Lines == null || request.Lines.Count == 0) throw new BusinessException("Danh sách dòng hàng không được trống.");

            foreach (var line in request.Lines)
            {
                if (line is null) throw new BusinessException("Dòng hàng nhập kho không được null.");
                if (line.ProductRef == Guid.Empty) throw new BusinessException("ProductRef trên dòng hàng không hợp lệ.");
                if (line.LineQty <= 0) throw new BusinessException("Số lượng nhập (LineQty) phải lớn hơn 0.", ErrorCodes.InvalidQuantity);
                if (line.UnitCost < 0) throw new BusinessException("Đơn giá nhập (UnitCost) không được âm.");
            }

            string? poStatus = null;
            bool poSynced = false;
            var poLinesPayload = request.Lines.Select(l => new { variantRef = l.VariantRef, receivedQty = l.LineQty }).ToList();
            try
            {
                // V4.1: Nếu nhập kho theo mã PO thật (PO-...) -> kiểm tra & ghi nhận ReceivedQty sang PurchaseService trước để chặn Over-Receiving
                if (_httpFactory != null && request.BusinessDocNo.StartsWith("PO-", StringComparison.OrdinalIgnoreCase))
                {
                    var purchaseClient = _httpFactory.CreateClient("PurchaseApi");
                    HttpResponseMessage poRes;
                    try
                    {
                        poRes = await purchaseClient.PostAsJsonAsync("/api/purchaseorders/record-receipt", new
                        {
                            poNo = request.BusinessDocNo.Trim(),
                            lines = poLinesPayload
                        });
                    }
                    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                    {
                        _logger?.LogError(ex, "Không thể kết nối PurchaseService để đồng bộ PO {PoNo}.", request.BusinessDocNo);
                        throw new ServiceUnavailableException($"Không thể kết nối PurchaseService để xác thực PO '{request.BusinessDocNo}'. Vui lòng thử lại.", ex);
                    }

                    using (poRes)
                    {
                        if (poRes.IsSuccessStatusCode)
                        {
                            poStatus = "SYNCED";
                            poSynced = true;
                        }
                        else if ((int)poRes.StatusCode == 400)
                        {
                            var errBody = await poRes.Content.ReadAsStringAsync();
                            throw new BusinessException($"Đồng bộ PO thất bại (Over-Receiving / PO đã đóng): {errBody}", ErrorCodes.ValidationError);
                        }
                        else if ((int)poRes.StatusCode == 404)
                        {
                            throw new NotFoundException($"Không tìm thấy đơn mua hàng (PO) '{request.BusinessDocNo}' trên PurchaseService.");
                        }
                        else if ((int)poRes.StatusCode == 409)
                        {
                            var errBody = await poRes.Content.ReadAsStringAsync();
                            throw new ConflictException($"Xung đột cập nhật PO '{request.BusinessDocNo}': {errBody}");
                        }
                        else
                        {
                            var errBody = await poRes.Content.ReadAsStringAsync();
                            _logger?.LogError("PurchaseService record-receipt trả về HTTP {Status} cho PO {PoNo}: {Body}", (int)poRes.StatusCode, request.BusinessDocNo, errBody);
                            throw new ServiceUnavailableException($"PurchaseService từ chối xác thực PO '{request.BusinessDocNo}' (HTTP {(int)poRes.StatusCode}).");
                        }
                    }
                }

                var result = await _repository.CreateReceiptPoAsync(request);
                result.PurchaseOrderStatus = poStatus;
                return result;
            }
            catch (Exception ex) when (poSynced)
            {
                // CRITICAL-02 Saga Compensation: PurchaseService đã cộng ReceivedQty nhưng lưu GRN cục bộ thất bại -> ghi log Critical + bù trừ best-effort
                _logger?.LogCritical(
                    ex,
                    "SAGA PARTIAL COMMIT ALERT: PurchaseService đã cộng ReceivedQty cho PO {PoNo} nhưng CreateReceiptPoAsync thất bại tại Shop_InventoryDb. Đang thử bù trừ revert-receipt.",
                    request.BusinessDocNo);
                if (_httpFactory != null)
                {
                    try
                    {
                        var purchaseClient = _httpFactory.CreateClient("PurchaseApi");
                        using var compRes = await purchaseClient.PostAsJsonAsync("/api/purchaseorders/record-receipt", new
                        {
                            poNo = request.BusinessDocNo.Trim(),
                            lines = request.Lines.Select(l => new { variantRef = l.VariantRef, receivedQty = -l.LineQty }).ToList()
                        });
                        if (!compRes.IsSuccessStatusCode)
                        {
                            _logger?.LogCritical(
                                "SAGA COMPENSATION FAILED: Không thể hoàn tác ReceivedQty cho PO {PoNo} (HTTP {Status}). Cần đối soát thủ công.",
                                request.BusinessDocNo, (int)compRes.StatusCode);
                        }
                    }
                    catch (Exception compEx)
                    {
                        _logger?.LogCritical(compEx, "SAGA COMPENSATION EXCEPTION: Lỗi hoàn tác PO {PoNo}. Cần đối soát thủ công.", request.BusinessDocNo);
                    }
                }

                if (ex is SqlException sqlEx && TryMapV4SqlException(sqlEx) is { } mapped) throw mapped;
                throw;
            }
            catch (SqlException ex)
            {
                if (TryMapV4SqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> ReturnRestockAsync(ReturnRestockRequest req)
        {
            if (req.Qty <= 0) throw new BusinessException("Số lượng nhập hoàn kho phải lớn hơn 0.");
            try { return await _repository.ReturnRestockAsync(req); }
            catch (SqlException ex) { throw MapV4SqlException(ex); }
        }

        public async Task<dynamic> UpsertWarehouseAsync(UpsertWarehouseRequest req)
        {
            req.WarehouseCode = MasterDataValidator.ValidateOptionalCode(req.WarehouseCode, "Mã kho hàng");
            if (string.IsNullOrWhiteSpace(req.WarehouseName))
                throw new BusinessException("Tên kho hàng không được để trống.");
            try { return await _repository.UpsertWarehouseAsync(req); }
            catch (SqlException ex) { throw MapV4SqlException(ex); }
        }

        public Task<PagedResult<dynamic>> GetTransfersPagedAsync(Guid? organizationId, int page = 1, int pageSize = 20) =>
            _repository.GetTransfersPagedAsync(organizationId, page, pageSize);

        public async Task<dynamic> CreateTransferOutAsync(CreateStockTransferRequest req)
        {
            var transferNo = $"TRF-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            try { return await _repository.CreateTransferOutAsync(Guid.NewGuid(), transferNo, req); }
            catch (SqlException ex) { throw MapV4SqlException(ex); }
        }

        public async Task<dynamic> CompleteTransferInAsync(Guid transferId)
        {
            try { return await _repository.CompleteTransferInAsync(transferId); }
            catch (SqlException ex) { throw MapV4SqlException(ex); }
        }

        public Task<PagedResult<dynamic>> GetAdjustmentsPagedAsync(Guid? organizationId, int page = 1, int pageSize = 20) =>
            _repository.GetAdjustmentsPagedAsync(organizationId, page, pageSize);

        public async Task<dynamic> CreateAdjustmentAsync(CreateStockAdjustmentRequest req)
        {
            if (req.VariantRef == Guid.Empty)
                throw new BusinessException("VariantRef không hợp lệ khi kiểm kê/điều chỉnh tồn kho.");

            // DEF-V20-010: Hỗ trợ Handheld PWA gửi WarehouseRef (mã kho) nếu chưa có WarehouseId Guid
            if (req.WarehouseId == Guid.Empty && !string.IsNullOrWhiteSpace(req.WarehouseRef))
            {
                var warehouses = await _repository.GetWarehousesAsync(req.OrganizationId == Guid.Empty ? null : req.OrganizationId);
                var matched = warehouses.FirstOrDefault(w =>
                    string.Equals((string?)w.WarehouseCode, req.WarehouseRef.Trim(), StringComparison.OrdinalIgnoreCase));
                if (matched != null)
                {
                    req.WarehouseId = (Guid)matched.WarehouseId;
                }
            }

            if (req.WarehouseId == Guid.Empty)
                throw new BusinessException("WarehouseId không hợp lệ hoặc không tìm thấy mã kho tương ứng.");

            // IdempotencyKey chống trùng lặp khi Handheld PWA đồng bộ lại (retry offline queue)
            var adjId = req.IdempotencyKey.HasValue && req.IdempotencyKey.Value != Guid.Empty
                ? req.IdempotencyKey.Value
                : Guid.NewGuid();
            var adjNo = req.IdempotencyKey.HasValue && req.IdempotencyKey.Value != Guid.Empty
                ? $"ADJ-{req.IdempotencyKey.Value.ToString("N")[..12].ToUpperInvariant()}"
                : $"ADJ-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            try { return await _repository.CreateAdjustmentAsync(adjId, adjNo, req); }
            catch (SqlException ex)
            {
                // Duplicate PK / Unique AdjNo on IdempotencyKey retry -> idempotent replay
                if (req.IdempotencyKey.HasValue && (ex.Number == 2627 || ex.Number == 2601))
                    return new { adjustmentId = adjId, adjustmentNo = adjNo, idempotentReplay = true };
                throw MapV4SqlException(ex);
            }
        }

        public Task<PagedResult<dynamic>> GetSerialsPagedAsync(Guid? organizationId, string? search, string? status, int page = 1, int pageSize = 20) =>
            _repository.GetSerialsPagedAsync(organizationId, search, status, page, pageSize);

        public async Task<dynamic> RegisterSerialAsync(RegisterSerialRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.SerialNo)) throw new BusinessException("SerialNo/IMEI không được để trống.");
            try { return await _repository.RegisterSerialAsync(req); }
            catch (SqlException ex) { throw MapV4SqlException(ex); }
        }

        public async Task<dynamic> AssignSerialAsync(AssignSerialRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.SerialNo) || string.IsNullOrWhiteSpace(req.OrderNo))
                throw new BusinessException("SerialNo và OrderNo không được để trống.");
            try { return await _repository.AssignSerialAsync(req); }
            catch (SqlException ex) { throw MapV4SqlException(ex); }
        }

        public Task<IEnumerable<dynamic>> GetFefoLotsAsync(Guid? organizationId, Guid? variantRef = null, int daysToExpire = 3650) =>
            _repository.GetFefoLotsAsync(organizationId, variantRef, daysToExpire);

        public async Task<IEnumerable<dynamic>> AllocateFefoAsync(AllocateFefoRequest req)
        {
            try { return await _repository.AllocateFefoAsync(req); }
            catch (SqlException ex) { throw MapV4SqlException(ex); }
        }

        public Task<object> GetInventoryValuationReportAsync(Guid? organizationId) =>
            _repository.GetInventoryValuationReportAsync(organizationId);

        public Task<decimal> GetAvgCostAsync(string warehouseRef, Guid variantRef) =>
            _repository.GetAvgCostAsync(warehouseRef, variantRef);

        public Task<PagedResult<dynamic>> GetCostLayersPagedAsync(Guid? organizationId, string? warehouseRef, Guid? variantRef, string? search, bool onlyOpen = true, int page = 1, int pageSize = 20) =>
            _repository.GetCostLayersPagedAsync(organizationId, warehouseRef, variantRef, search, onlyOpen, page, pageSize);

        public Task<IEnumerable<dynamic>> GetCostSummaryAsync(Guid? organizationId, string? warehouseRef = null, Guid? variantRef = null) =>
            _repository.GetCostSummaryAsync(organizationId, warehouseRef, variantRef);

        public Task<object> GetDashboardInventorySummaryAsync(Guid? organizationId, string? warehouseRef = null, decimal lowThreshold = 10) =>
            _repository.GetDashboardInventorySummaryAsync(organizationId, warehouseRef, lowThreshold);

        public async Task<dynamic> UpsertCatalogSnapshotAsync(CatalogSnapshotSyncRequest req)
        {
            if (req == null) throw new BusinessException("Payload đồng bộ CatalogSnapshot không được null.");
            if (req.ProductVariantId == Guid.Empty) throw new BusinessException("ProductVariantId không hợp lệ.");
            try
            {
                return await _repository.UpsertCatalogSnapshotAsync(req);
            }
            catch (SqlException ex)
            {
                if (TryMapV4SqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<List<StorageLocationDto>> GetStorageLocationsAsync(Guid? organizationId, Guid? warehouseId = null, bool includeInactive = false) =>
            _repository.GetStorageLocationsAsync(organizationId, warehouseId, includeInactive);

        public async Task<StorageLocationDto> UpsertStorageLocationAsync(Guid organizationId, UpsertStorageLocationRequest req, string? actorUsername)
        {
            if (req.WarehouseId == Guid.Empty)
                throw new BusinessException("WarehouseId không hợp lệ.");

            var (code, type) = ProductProfileValidator.ValidateStorageLocation(req.LocationCode, req.LocationName, req.LocationType);
            req.LocationCode = code;
            req.LocationName = req.LocationName.Trim();
            req.LocationType = type;

            try
            {
                return await _repository.UpsertStorageLocationAsync(organizationId, req, actorUsername);
            }
            catch (KeyNotFoundException ex)
            {
                throw new NotFoundException(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                throw new BusinessException(ex.Message, ErrorCodes.Conflict, ex);
            }
            catch (SqlException ex)
            {
                throw MapV4SqlException(ex);
            }
        }

        public Task<List<ProductWarehouseLocationDto>> GetProductLocationsAsync(Guid? organizationId, Guid? productRef, Guid? variantRef) =>
            _repository.GetProductLocationsAsync(organizationId, productRef, variantRef);

        public Task<string?> GetWarehouseCodeAsync(Guid warehouseId, Guid? organizationId) =>
            _repository.GetWarehouseCodeAsync(warehouseId, organizationId);

        public async Task<AssignStockLocationResult> AssignStockLocationAsync(Guid organizationId, AssignStockLocationRequest req, string? actorUsername)
        {
            if (req.WarehouseId == Guid.Empty)
                throw new BusinessException("WarehouseId không hợp lệ.");
            if (req.VariantRef == Guid.Empty)
                throw new BusinessException("VariantRef không hợp lệ.");
            if (req.TargetLocationId == Guid.Empty)
                throw new BusinessException("Vị trí kệ đích (TargetLocationId) không hợp lệ.");
            if (req.MoveQty.HasValue && req.MoveQty.Value <= 0)
                throw new BusinessException("Số lượng chuyển vị trí phải lớn hơn 0.", ErrorCodes.InvalidQuantity);

            try
            {
                return await _repository.AssignStockLocationAsync(organizationId, req, actorUsername);
            }
            catch (KeyNotFoundException ex)
            {
                throw new NotFoundException(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                throw new BusinessException(ex.Message, ErrorCodes.ValidationError, ex);
            }
            catch (SqlException ex)
            {
                throw MapV4SqlException(ex);
            }
        }

        public async Task<dynamic> BuybackReceiveAsync(BuybackReceiveRequest req)
        {
            if (req.OrganizationId == Guid.Empty) throw new BusinessException("OrganizationId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(req.WarehouseRef)) throw new BusinessException("WarehouseRef không được để trống.");
            if (req.ProductRef == Guid.Empty || req.VariantRef == Guid.Empty) throw new BusinessException("ProductRef và VariantRef không hợp lệ.");
            if (req.Qty <= 0) throw new BusinessException("Số lượng thu mua nhập kho phải lớn hơn 0.", ErrorCodes.InvalidQuantity);
            if (req.UnitCost < 0) throw new BusinessException("Đơn giá thu mua (BuyPrice) không được âm.");

            try
            {
                return await _repository.BuybackReceiveAsync(req);
            }
            catch (SqlException ex)
            {
                throw MapV4SqlException(ex);
            }
        }

        private static AppException? TryMapV4SqlException(SqlException ex) =>
            SqlErrorMapper.TryMap(ex.Number, ex.Message, ex);

        private static Exception MapV4SqlException(SqlException ex) =>
            TryMapV4SqlException(ex) ?? (Exception)ex;

        private static void ValidateCommon(Guid messageId, string refNo, string warehouseRef, int refLine, Guid variantRef, decimal qty)
        {
            if (messageId == Guid.Empty) throw new BusinessException("MessageId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(refNo)) throw new BusinessException("RefNo không được để trống.");
            if (string.IsNullOrWhiteSpace(warehouseRef)) throw new BusinessException("WarehouseRef không được để trống.");
            if (refLine <= 0) throw new BusinessException("RefLine phải lớn hơn 0.");
            if (variantRef == Guid.Empty) throw new BusinessException("VariantRef không hợp lệ.");
            if (qty <= 0) throw new BusinessException("Qty phải lớn hơn 0.", ErrorCodes.InvalidQuantity);
        }
    }
}
