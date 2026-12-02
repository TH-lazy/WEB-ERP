# Data Governance Framework — ERP ELITE

## 1. Vòng đời Dữ liệu Tổng quát (Data Lifecycle)
Chuẩn vòng đời doanh nghiệp: `Created → Active → Inactive → Archived → Deleted/Purged`.
- **Hiện trạng (AS-IS):**
  - **Created / Active:** Đầy đủ qua Stored Procedures + `CreatedAtUtc`.
  - **Inactive:** Áp dụng phổ biến qua cờ `IsActive = 0` trên Master Data (`Products`, `Categories`, `Suppliers`, `Customers`, `Warehouses`, `Users`, `Roles`).
  - **Soft Delete:** Chỉ có **1/138 bảng** (`Shop_PlatformDb.fil.StoredFiles`) có cột `IsDeleted`.
  - **Archived / Purged:** **CHƯA TRIỂN KHAI (`UNKNOWN / NOT CONFIGURED`)** trên toàn bộ 10 databases. Không có job nén/chuyển trữ dữ liệu lịch sử (`OutboxMessages`, `InboxMessages`, `InventoryTxnLines`, `AuthorizationAuditLogs`, `PaymentWebhookLogs`).

## 2. Phân loại & Chủ quản Dữ liệu (Data Classification & Stewardship)
- **Restricted (Tối mật):** Thông tin xác thực, khóa MFA, bút toán Sổ cái TT200 (`Shop_IdentityDb`, `Shop_AccountingDb`).
- **Confidential (Bảo mật):** Hồ sơ khách hàng PII, hóa đơn, đơn hàng, công nợ AR/AP, tài khoản ngân hàng NCC (`Shop_CrmDb`, `Shop_OrderDb`, `Shop_PurchaseDb`).
- **Internal (Nội bộ):** Kho vận, cấu hình, thông báo, quy trình duyệt, QA (`Shop_InventoryDb`, `Shop_SettingsDb`, `Shop_PlatformDb`, `Shop_QaDb`).
- **Public / Semi-Public:** Danh mục sản phẩm bày bán trên Storefront (`Shop_CatalogDb` các trường công khai).

## 3. Master Data Management (MDM)
- Nguồn Master Data được phân tán theo Bounded Context: `Organizations`/`Users` (Identity), `Products`/`Variants`/`Categories`/`Brands`/`Units` (Catalog), `Warehouses` (Inventory), `Suppliers` (Purchase), `Customers` (CRM), `ChartOfAccounts` (Accounting).
- **Vấn đề hiện tại:** Bản sao `inv.Organizations` và `inv.CatalogVariantSnapshots` thiếu cơ chế đồng bộ tự động theo sự kiện; dữ liệu seed 8 ngành hàng phụ thuộc vào `scripts/scraper` và 2 file SQL seed lớn.

## 4. Data Quality Rule Catalog (7 Tiêu chí Chuẩn & Truy vấn Kiểm tra Chỉ đọc)

| DQ ID | Tiêu chí | Đối tượng | Quy tắc Chất lượng | Hiện trạng Runtime | Truy vấn Read-Only (T-SQL 2019+) |
|---|---|---|---|---|---|
| DQ-001 | **Completeness** | `Shop_OrderDb.ord.SalesOrderLines` | Mọi dòng đơn đã xuất kho phải có `UnitCostSnapshot IS NOT NULL` | **FAIL (13/13 dòng NULL)** | `SELECT COUNT(*) AS MissingCogs FROM Shop_OrderDb.ord.SalesOrderLines WHERE UnitCostSnapshot IS NULL;` |
| DQ-002 | **Accuracy** | `Shop_InventoryDb.inv.InventoryBalances` | Mọi dòng có `QtyOnHand > 0` phải có `AvgCost > 0` | **FAIL (11/55,675 dòng AvgCost=0)** | `SELECT COUNT(*) AS ZeroCostStock FROM Shop_InventoryDb.inv.InventoryBalances WHERE QtyOnHand > 0 AND AvgCost = 0;` |
| DQ-003 | **Consistency** | `Shop_AccountingDb.acc.JournalEntries/Lines` | `TotalDebit = TotalCredit` và khớp tổng `JournalLines` | **PASS (0 lệch / 4 bút toán)** | `SELECT COUNT(*) FROM Shop_AccountingDb.acc.JournalEntries WHERE TotalDebit <> TotalCredit;` |
| DQ-004 | **Consistency** | `Shop_InventoryDb.inv.InventoryBalances` | `QtyOnHand >= 0`, `QtyReserved >= 0`, `QtyReserved <= QtyOnHand` | **PASS (0 vi phạm / 55,675 dòng)** | `SELECT COUNT(*) FROM Shop_InventoryDb.inv.InventoryBalances WHERE QtyOnHand < 0 OR QtyReserved < 0 OR QtyReserved > QtyOnHand;` |
| DQ-005 | **Uniqueness** | `Shop_IdentityDb.iam.Users`, `Shop_CatalogDb.cat.Products` | Không trùng `NormalizedUsername`, `ProductCode`, `SKU` | **PASS (Enforced by UQ/SP)** | `SELECT ProductCode, COUNT(*) FROM Shop_CatalogDb.cat.Products GROUP BY ProductCode HAVING COUNT(*) > 1;` |
| DQ-006 | **Validity** | `Shop_IdentityDb.iam.Users` | 100% `PasswordHash` phải ở định dạng `PBKDF2$...` | **PASS (19/19 PBKDF2)** | `SELECT COUNT(*) FROM Shop_IdentityDb.iam.Users WHERE PasswordHash NOT LIKE 'PBKDF2$%';` |
| DQ-007 | **Timeliness** | `Shop_InventoryDb.msg.OutboxMessages` | Không tồn đọng Outbox `Pending` quá 5 phút | **FAIL (19 dòng Pending tồn đọng)** | `SELECT COUNT(*) FROM Shop_InventoryDb.msg.OutboxMessages WHERE Status = 'Pending';` |
| DQ-008 | **Referential Integrity** | `Shop_OrderDb`, `Shop_PurchaseDb`, `Shop_CrmDb` | `OrganizationId` không được là `NULL` hoặc `Guid.Empty` | **PASS (0 NULL/Empty tại runtime)** | `SELECT COUNT(*) FROM Shop_OrderDb.ord.SalesOrders WHERE OrganizationId = '00000000-0000-0000-0000-000000000000';` |
