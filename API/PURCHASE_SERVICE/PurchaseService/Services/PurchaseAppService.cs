using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Validation;
using Microsoft.Data.SqlClient;
using PurchaseService.Models;
using PurchaseService.Repositories;

namespace PurchaseService.Services
{
    public class PurchaseAppService
    {
        private readonly PurchaseRepository _repo;

        public PurchaseAppService(PurchaseRepository repo) => _repo = repo;

        private static Exception MapSqlException(SqlException ex) => ex.Number switch
        {
            50001 => new NotFoundException(ex.Message),
            50003 => new BusinessException(ex.Message, ErrorCodes.Conflict, ex),
            >= 50000 and <= 50099 => new BusinessException(ex.Message, ErrorCodes.ValidationError, ex),
            _ => ex
        };

        public Task<IEnumerable<dynamic>> GetSupplierCategoriesAsync(bool includeInactive = false) =>
            _repo.GetSupplierCategoriesAsync(includeInactive);

        public async Task<Guid> CreateSupplierCategoryAsync(CreateSupplierCategoryRequest req)
        {
            req.CategoryCode = MasterDataValidator.ValidateCode(req.CategoryCode, "Mã danh mục nhà cung cấp");
            if (string.IsNullOrWhiteSpace(req.CategoryName))
                throw new BusinessException("Tên danh mục nhà cung cấp không được để trống.");
            try { return await _repo.CreateSupplierCategoryAsync(Guid.NewGuid(), req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task UpdateSupplierCategoryAsync(Guid categoryId, UpdateSupplierCategoryRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.CategoryName))
                throw new BusinessException("Tên danh mục nhà cung cấp không được để trống.");
            try { await _repo.UpdateSupplierCategoryAsync(categoryId, req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<IEnumerable<dynamic>> GetSuppliersAsync(string? search = null, Guid? categoryId = null, Guid? organizationId = null, string? cooperationStatus = null) =>
            _repo.GetSuppliersAsync(search, categoryId, organizationId, cooperationStatus);

        public async Task<(Guid SupplierId, string SupplierCode)> CreateSupplierAsync(CreateSupplierRequest req, Guid? organizationId = null)
        {
            req.SupplierCode = MasterDataValidator.ValidateOptionalCode(req.SupplierCode, "Mã nhà cung cấp");
            if (string.IsNullOrWhiteSpace(req.SupplierName))
                throw new BusinessException("Tên nhà cung cấp không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            MasterDataValidator.ValidateSupplierMetrics(req.PaymentTermDays, req.CreditLimit, req.Rating, req.LeadTimeDays, req.MinOrderValue);

            try { return await _repo.CreateSupplierAsync(Guid.NewGuid(), req, organizationId); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task UpdateSupplierAsync(Guid supplierId, UpdateSupplierRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.SupplierName))
                throw new BusinessException("Tên nhà cung cấp không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            MasterDataValidator.ValidateSupplierMetrics(req.PaymentTermDays, req.CreditLimit, req.Rating, req.LeadTimeDays, req.MinOrderValue);
            try { await _repo.UpdateSupplierAsync(supplierId, req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<PagedResult<dynamic>> GetPurchaseOrdersPagedAsync(string? search, string? poStatus, int page = 1, int pageSize = 50) =>
            _repo.GetPurchaseOrdersPagedAsync(search, poStatus, page, pageSize);

        public async Task<dynamic> CreatePurchaseOrderAsync(CreatePurchaseOrderRequest req)
        {
            if (req.SupplierId == Guid.Empty) throw new BusinessException("SupplierId không hợp lệ.");
            if (req.Lines == null || req.Lines.Count == 0) throw new BusinessException("PO phải có ít nhất 1 dòng hàng.");
            foreach (var l in req.Lines)
            {
                if (l.OrderedQty <= 0) throw new BusinessException("Số lượng đặt hàng phải lớn hơn 0.", ErrorCodes.InvalidQuantity);
                if (l.UnitCost < 0) throw new BusinessException("Đơn giá nhập không được âm.");
            }

            var poNo = $"PO-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}";
            try { return await _repo.CreatePurchaseOrderAsync(Guid.NewGuid(), poNo, req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task UpdatePoStatusAsync(Guid poId, string status)
        {
            if (string.IsNullOrWhiteSpace(status)) throw new BusinessException("PoStatus không được để trống.");
            try { await _repo.UpdatePoStatusAsync(poId, status); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task<object> GetPurchaseOrderByIdAsync(Guid poId)
        {
            var res = await _repo.GetPurchaseOrderByIdAsync(poId);
            if (res == null) throw new NotFoundException($"Không tìm thấy đơn mua hàng {poId}.");
            return res;
        }

        public async Task<dynamic> RecordPoReceiptAsync(RecordPoReceiptRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.PoNo)) throw new BusinessException("PoNo không được để trống.");
            if (req.Lines == null || req.Lines.Count == 0) throw new BusinessException("Danh sách dòng nhập kho không được trống.");
            try { return await _repo.RecordPoReceiptAsync(req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<PagedResult<dynamic>> GetSupplierDebtsPagedAsync(Guid? organizationId, string? status = null, int page = 1, int pageSize = 20) =>
            _repo.GetSupplierDebtsPagedAsync(organizationId, status, page, pageSize);

        public async Task<dynamic> PaySupplierDebtAsync(Guid supplierDebtId, PaySupplierDebtRequest req)
        {
            if (req.PayAmount <= 0) throw new BusinessException("Số tiền thanh toán công nợ NCC phải lớn hơn 0.");
            try { return await _repo.PaySupplierDebtAsync(supplierDebtId, req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }
    }
}
