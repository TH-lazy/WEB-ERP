using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using PurchaseService.Data;
using PurchaseService.Models;

namespace PurchaseService.Repositories
{
    public class PurchaseRepository
    {
        private readonly PurchaseDbContext _db;

        public PurchaseRepository(PurchaseDbContext db) => _db = db;

        public async Task<IEnumerable<dynamic>> GetSupplierCategoriesAsync(bool includeInactive = false)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "pur.usp_SupplierCategory_GetAll",
                new { IncludeInactive = includeInactive },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Guid> CreateSupplierCategoryAsync(Guid categoryId, CreateSupplierCategoryRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "pur.usp_SupplierCategory_Create",
                new
                {
                    CategoryId = categoryId,
                    req.CategoryCode,
                    req.CategoryName,
                    req.Description,
                    req.DisplayOrder,
                    req.DefaultInspectionPolicy,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task UpdateSupplierCategoryAsync(Guid categoryId, UpdateSupplierCategoryRequest req)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "pur.usp_SupplierCategory_Update",
                new
                {
                    CategoryId = categoryId,
                    req.CategoryName,
                    req.Description,
                    req.DisplayOrder,
                    req.DefaultInspectionPolicy,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetSuppliersAsync(string? search = null, Guid? categoryId = null, Guid? organizationId = null, string? cooperationStatus = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "pur.usp_Supplier_GetAll",
                new
                {
                    Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    CategoryId = categoryId,
                    OrganizationId = organizationId,
                    CooperationStatus = string.IsNullOrWhiteSpace(cooperationStatus) ? null : cooperationStatus.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(Guid SupplierId, string SupplierCode)> CreateSupplierAsync(Guid supplierId, CreateSupplierRequest req, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "pur.usp_Supplier_Create",
                new
                {
                    SupplierId = supplierId,
                    SupplierCode = string.IsNullOrWhiteSpace(req.SupplierCode) ? null : req.SupplierCode.Trim(),
                    req.SupplierName,
                    req.CategoryId,
                    OrganizationId = organizationId ?? req.OrganizationId,
                    req.TaxCode,
                    req.ContactName,
                    req.PhoneNumber,
                    req.Email,
                    req.BillingEmail,
                    req.AddressLine,
                    req.PaymentTermDays,
                    req.CreditLimit,
                    req.Rating,
                    req.LeadTimeDays,
                    req.MinOrderValue,
                    req.DefaultPaymentMethod,
                    req.CooperationStatus,
                    req.BankAccountNo,
                    req.BankName,
                    req.WarrantyPolicyNotes
                },
                commandType: CommandType.StoredProcedure);
            return ((Guid)row.SupplierId, (string)(row.SupplierCode ?? req.SupplierCode ?? string.Empty));
        }

        public async Task UpdateSupplierAsync(Guid supplierId, UpdateSupplierRequest req)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "pur.usp_Supplier_Update",
                new
                {
                    SupplierId = supplierId,
                    req.SupplierName,
                    req.CategoryId,
                    req.TaxCode,
                    req.ContactName,
                    req.PhoneNumber,
                    req.Email,
                    req.BillingEmail,
                    req.AddressLine,
                    req.PaymentTermDays,
                    req.CreditLimit,
                    req.Rating,
                    req.LeadTimeDays,
                    req.MinOrderValue,
                    req.DefaultPaymentMethod,
                    req.CooperationStatus,
                    req.BankAccountNo,
                    req.BankName,
                    req.WarrantyPolicyNotes,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetPurchaseOrdersPagedAsync(string? search, string? poStatus, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "pur.usp_PurchaseOrder_GetPaged",
                new
                {
                    Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    PoStatus = string.IsNullOrWhiteSpace(poStatus) ? null : poStatus.Trim(),
                    Page = page,
                    PageSize = pageSize
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic>
            {
                Items = items,
                Page = page < 1 ? 1 : page,
                PageSize = pageSize is < 1 or > 200 ? 50 : pageSize,
                TotalCount = total
            };
        }

        public async Task<dynamic> CreatePurchaseOrderAsync(Guid poId, string poNo, CreatePurchaseOrderRequest req)
        {
            var table = new DataTable();
            table.Columns.Add("LineNumber", typeof(int));
            table.Columns.Add("ProductRef", typeof(Guid));
            table.Columns.Add("VariantRef", typeof(Guid));
            table.Columns.Add("SkuCode", typeof(string));
            table.Columns.Add("UnitCodeSnapshot", typeof(string));
            table.Columns.Add("OrderedQty", typeof(decimal));
            table.Columns.Add("UnitCost", typeof(decimal));

            for (int i = 0; i < req.Lines.Count; i++)
            {
                var l = req.Lines[i];
                table.Rows.Add(i + 1, l.ProductRef, l.VariantRef, l.SkuCode, l.UnitCodeSnapshot, l.OrderedQty, l.UnitCost);
            }

            var p = new DynamicParameters();
            p.Add("@PurchaseOrderId", poId, DbType.Guid);
            p.Add("@PoNo", poNo, DbType.String);
            p.Add("@OrganizationId", req.OrganizationId, DbType.Guid);
            p.Add("@WarehouseRef", req.WarehouseRef, DbType.String);
            p.Add("@SupplierId", req.SupplierId, DbType.Guid);
            p.Add("@ExpectedDate", req.ExpectedDate, DbType.Date);
            p.Add("@Remarks", req.Remarks, DbType.String);
            p.Add("@CreatedBy", req.CreatedBy ?? "system", DbType.String);
            p.Add("@Lines", table.AsTableValuedParameter("pur.tt_PurchaseOrderLine"));

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>("pur.usp_PurchaseOrder_Create", p, commandType: CommandType.StoredProcedure);
        }

        public async Task UpdatePoStatusAsync(Guid poId, string status)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "pur.usp_PurchaseOrder_UpdateStatus",
                new { PurchaseOrderId = poId, PoStatus = status },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object?> GetPurchaseOrderByIdAsync(Guid poId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "pur.usp_PurchaseOrder_GetById",
                new { PurchaseOrderId = poId },
                commandType: CommandType.StoredProcedure);

            var header = await multi.ReadFirstOrDefaultAsync<dynamic>();
            if (header == null) return null;
            var lines = (await multi.ReadAsync<dynamic>()).ToList();
            return new { header, lines };
        }

        public async Task<dynamic> RecordPoReceiptAsync(RecordPoReceiptRequest req)
        {
            var table = new DataTable();
            table.Columns.Add("VariantRef", typeof(Guid));
            table.Columns.Add("ReceivedQty", typeof(decimal));
            foreach (var l in req.Lines)
                table.Rows.Add(l.VariantRef, l.ReceivedQty);

            var p = new DynamicParameters();
            p.Add("@PoNo", req.PoNo.Trim(), DbType.String);
            p.Add("@Lines", table.AsTableValuedParameter("pur.tt_PoReceiptLine"));

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "pur.usp_PurchaseOrder_RecordReceipt",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetSupplierDebtsPagedAsync(Guid? organizationId, string? status, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "pur.usp_SupplierDebt_GetPaged",
                new { OrganizationId = organizationId, Status = string.IsNullOrWhiteSpace(status) ? null : status.Trim(), Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, Page = page < 1 ? 1 : page, PageSize = pageSize is < 1 or > 200 ? 20 : pageSize, TotalCount = total };
        }

        public async Task<dynamic> PaySupplierDebtAsync(Guid supplierDebtId, PaySupplierDebtRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "pur.usp_SupplierDebt_Pay",
                new { SupplierDebtId = supplierDebtId, req.PayAmount, req.PaymentMethod, req.ReferenceNo },
                commandType: CommandType.StoredProcedure);
        }
    }
}
