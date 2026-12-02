# PurchaseService — Service & Database Overview (`SVC-PURCHASE`)

## 1. Service Overview
- **Service ID:** `SVC-PURCHASE` | **Tên Service:** `PurchaseService` | **Port:** `:5104`
- **Project Path:** `API/PURCHASE_SERVICE/PurchaseService/PurchaseService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** None
- **Source Metrics:** 6 file C# · 10 Models/DTOs · 13 HTTP Endpoints · 13 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý danh mục & hồ sơ nhà cung cấp (Suppliers, SLA, thông tin ngân hàng), đơn mua hàng (PO/PO Lines), kiểm soát chống nhập quá số lượng (Over-Receiving) và quản lý công nợ phải trả NCC (SupplierDebts, SupplierDebtPayments).

## 3. Bounded Context
**Procure-to-Pay (P2P), Suppliers, Purchase Orders & Accounts Payable (AP)** — Quyền sở hữu: **Owner (Source of Truth for Suppliers, PO & AP)**.

## 4. Database Overview
- **Database ID:** `DB-PURCHASE` | **Database Name:** `Shop_PurchaseDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `8.00 MB` · Log `8.00 MB`
- **Tổng số đối tượng:** 2 Schemas · **6 Tables** · **71 Columns** · 6 PKs · 5 FKs · 3 UQs · 1 CHECKs · 24 DEFAULTs · **10 Indexes** · **13 SPs** · 0 Views · 0 Functions · 0 Triggers · 2 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `PurchaseDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/PURCHASE_SERVICE/PurchaseService/Data/PurchaseDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| dbo | Schema thuộc Shop_PurchaseDb | 0 |
| pur | Schema thuộc Shop_PurchaseDb | 6 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-PURCHASE-PURCHASEORDERLINES | pur.PurchaseOrderLines | Transaction Data | No | PoLineId | 12 | 1 | 1 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PURCHASE-PURCHASEORDERS | pur.PurchaseOrders | Transaction Data | Yes | PurchaseOrderId | 12 | 1 | 3 | 1 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PURCHASE-SUPPLIERCATEGORIES | pur.SupplierCategories | Reference Data | No | CategoryId | 8 | 0 | 2 | 6 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PURCHASE-SUPPLIERDEBTPAYMENTS | pur.SupplierDebtPayments | Transaction Data | No | PaymentId | 6 | 1 | 1 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PURCHASE-SUPPLIERDEBTS | pur.SupplierDebts | Transaction Data | No | SupplierDebtId | 10 | 1 | 1 | 2 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PURCHASE-SUPPLIERS | pur.Suppliers | Master Data | Yes | SupplierId | 23 | 1 | 2 | 11 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
