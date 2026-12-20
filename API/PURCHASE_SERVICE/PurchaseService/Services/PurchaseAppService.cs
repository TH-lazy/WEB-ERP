using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Validation;
using Microsoft.Data.SqlClient;
using PurchaseService.Models;
using PurchaseService.Repositories;

namespace PurchaseService.Services
{
    public class PurchaseAppService
    {
        private readonly PurchaseRepository _repo;
        private readonly decimal? _poApprovalThreshold;

        public PurchaseAppService(PurchaseRepository repo, IConfiguration? config = null)
        {
            _repo = repo;
            _poApprovalThreshold = config?.GetValue<decimal?>("Approval:PoThresholdAmount");
        }

        private static async Task<T> ExecSqlAsync<T>(Func<Task<T>> action)
        {
            try
            {
                return await action();
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        private static async Task ExecSqlAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<IEnumerable<dynamic>> GetSupplierCategoriesAsync(bool includeInactive = false) =>
            ExecSqlAsync(() => _repo.GetSupplierCategoriesAsync(includeInactive));

        public Task<Guid> CreateSupplierCategoryAsync(CreateSupplierCategoryRequest req)
        {
            req.CategoryCode = MasterDataValidator.ValidateCode(req.CategoryCode, "Mã danh mục nhà cung cấp");
            if (string.IsNullOrWhiteSpace(req.CategoryName))
                throw new BusinessException("Tên danh mục nhà cung cấp không được để trống.");
            return ExecSqlAsync(() => _repo.CreateSupplierCategoryAsync(Guid.NewGuid(), req));
        }

        public Task UpdateSupplierCategoryAsync(Guid categoryId, UpdateSupplierCategoryRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.CategoryName))
                throw new BusinessException("Tên danh mục nhà cung cấp không được để trống.");
            return ExecSqlAsync(() => _repo.UpdateSupplierCategoryAsync(categoryId, req));
        }

        public Task<IEnumerable<dynamic>> GetSuppliersAsync(string? search = null, Guid? categoryId = null, Guid? organizationId = null, string? cooperationStatus = null) =>
            ExecSqlAsync(() => _repo.GetSuppliersAsync(search, categoryId, organizationId, cooperationStatus));

        public Task<(Guid SupplierId, string SupplierCode)> CreateSupplierAsync(CreateSupplierRequest req, Guid? organizationId = null)
        {
            req.SupplierCode = MasterDataValidator.ValidateOptionalCode(req.SupplierCode, "Mã nhà cung cấp");
            if (string.IsNullOrWhiteSpace(req.SupplierName))
                throw new BusinessException("Tên nhà cung cấp không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            MasterDataValidator.ValidateSupplierMetrics(req.PaymentTermDays, req.CreditLimit, req.Rating, req.LeadTimeDays, req.MinOrderValue);
            return ExecSqlAsync(() => _repo.CreateSupplierAsync(Guid.NewGuid(), req, organizationId));
        }

        public Task UpdateSupplierAsync(Guid supplierId, UpdateSupplierRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.SupplierName))
                throw new BusinessException("Tên nhà cung cấp không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            MasterDataValidator.ValidateSupplierMetrics(req.PaymentTermDays, req.CreditLimit, req.Rating, req.LeadTimeDays, req.MinOrderValue);
            return ExecSqlAsync(() => _repo.UpdateSupplierAsync(supplierId, req));
        }

        public Task<PagedResult<dynamic>> GetPurchaseOrdersPagedAsync(string? search, string? poStatus, int page = 1, int pageSize = 50)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            return ExecSqlAsync(() => _repo.GetPurchaseOrdersPagedAsync(search, poStatus, validPage, validPageSize));
        }

        public Task<dynamic> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest req)
        {
            if (req == null) throw new BusinessException("Payload tạo PO không được null.");
            if (req.SupplierId == Guid.Empty) throw new BusinessException("SupplierId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(req.WarehouseRef)) throw new BusinessException("WarehouseRef không được để trống.");
            if (req.Lines == null || req.Lines.Count == 0) throw new BusinessException("PO phải có ít nhất 1 dòng hàng.");
            foreach (var l in req.Lines)
            {
                if (l is null) throw new BusinessException("Dòng hàng trên PO không được null.");
                if (string.IsNullOrWhiteSpace(l.SkuCode)) throw new BusinessException("SkuCode trên dòng PO không được để trống.");
                if (string.IsNullOrWhiteSpace(l.UnitCodeSnapshot)) throw new BusinessException("Đơn vị tính trên dòng PO không được để trống.");
                if (l.OrderedQty <= 0) throw new BusinessException("Số lượng đặt hàng phải lớn hơn 0.", ErrorCodes.InvalidQuantity);
                if (l.UnitCost < 0) throw new BusinessException("Đơn giá nhập không được âm.");
            }

            var poNo = $"PO-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
            var poId = Guid.NewGuid();
            var totalAmount = req.Lines.Sum(l => l.OrderedQty * l.UnitCost);
            return ExecSqlAsync(async () =>
            {
                var created = await _repo.CreatePurchaseOrderAsync(poId, poNo, req);
                var targetStatus = ApprovalWorkflowGatePolicy.DetermineInitialDocumentStatus(totalAmount, _poApprovalThreshold, defaultStatus: "APPROVED");
                if (string.Equals(targetStatus, "PENDING_APPROVAL", StringComparison.OrdinalIgnoreCase))
                {
                    await _repo.UpdatePoStatusAsync(poId, "PENDING_APPROVAL");
                }
                return created;
            });
        }

        public Task UpdatePoStatusAsync(Guid poId, string status)
        {
            if (string.IsNullOrWhiteSpace(status)) throw new BusinessException("PoStatus không được để trống.");
            return ExecSqlAsync(() => _repo.UpdatePoStatusAsync(poId, status));
        }

        public async Task<object> GetPurchaseOrderByIdAsync(Guid poId)
        {
            var res = await ExecSqlAsync(() => _repo.GetPurchaseOrderByIdAsync(poId));
            if (res == null) throw new NotFoundException($"Không tìm thấy đơn mua hàng {poId}.");
            return res;
        }

        public static void EnsurePoCanReceiveGoods(string? poStatus)
        {
            var norm = (poStatus ?? string.Empty).Trim().ToUpperInvariant();
            if (norm == "PENDING_APPROVAL")
                throw new ConflictException("Đơn mua hàng (PO) đang chờ phê duyệt ngưỡng giá trị — không thể nhập kho (GRN) trước khi được duyệt.");
            if (norm is "REJECTED" or "CANCELLED" or "CLOSED")
                throw new ConflictException($"Đơn mua hàng (PO) ở trạng thái '{norm}' — không thể nhập kho.");
        }

        public Task<dynamic> RecordPoReceiptAsync(RecordPoReceiptRequest req)
        {
            if (req == null) throw new BusinessException("Payload nhập kho PO không được null.");
            if (string.IsNullOrWhiteSpace(req.PoNo)) throw new BusinessException("PoNo không được để trống.");
            if (req.Lines == null || req.Lines.Count == 0) throw new BusinessException("Danh sách dòng nhập kho không được trống.");
            foreach (var l in req.Lines)
            {
                if (l is null) throw new BusinessException("Dòng nhập kho PO không được null.");
                if (l.VariantRef == Guid.Empty) throw new BusinessException("VariantRef trên dòng nhập kho PO không hợp lệ.");
                if (l.ReceivedQty == 0 || Math.Abs(l.ReceivedQty) > 999_999_999_999_999.999m)
                    throw new BusinessException("Số lượng nhập kho (ReceivedQty) không hợp lệ.", ErrorCodes.InvalidQuantity);
            }
            return ExecSqlAsync(async () =>
            {
                // DEF-V20-007: Enforce ApprovalWorkflowGate / EnsurePoCanReceiveGoods before GRN receipt
                var paged = await _repo.GetPurchaseOrdersPagedAsync(req.PoNo.Trim(), null, 1, 5);
                var existingPo = paged.Items.FirstOrDefault(x =>
                    string.Equals((string?)x.PoNo, req.PoNo.Trim(), StringComparison.OrdinalIgnoreCase));
                if (existingPo != null)
                {
                    EnsurePoCanReceiveGoods((string?)existingPo.PoStatus);
                }
                return await _repo.RecordPoReceiptAsync(req);
            });
        }

        public Task<PagedResult<dynamic>> GetSupplierDebtsPagedAsync(Guid? organizationId, string? status = null, int page = 1, int pageSize = 20)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            return ExecSqlAsync(() => _repo.GetSupplierDebtsPagedAsync(organizationId, status, validPage, validPageSize));
        }

        public Task<dynamic> PaySupplierDebtAsync(Guid supplierDebtId, PaySupplierDebtRequest req)
        {
            if (req == null || req.PayAmount <= 0) throw new BusinessException("Số tiền thanh toán công nợ NCC phải lớn hơn 0.");
            return ExecSqlAsync(() => _repo.PaySupplierDebtAsync(supplierDebtId, req));
        }
    }
}
