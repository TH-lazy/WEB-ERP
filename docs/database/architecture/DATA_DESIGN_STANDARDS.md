# Database Design Standards — ERP ELITE

> Tổng hợp từ quy chuẩn kỹ thuật dự án (AS-IS enforced) kết hợp chuẩn quản trị Enterprise bổ sung (`PROPOSED`).

## 1. Quy ước Đặt tên Đối tượng (Verified AS-IS)
| Đối tượng | Quy ước chuẩn | Ví dụ thực tế (`VERIFIED_RUNTIME`) |
|---|---|---|
| Database | `Shop_<Domain>Db` | `Shop_IdentityDb`, `Shop_CatalogDb`, `Shop_OrderDb`, `Shop_QaDb` |
| Schema | Viết thường 2–3 ký tự theo Bounded Context | `iam`, `cfg`, `cat`, `inv`, `ord`, `pur`, `crm`, `fil`, `ntf`, `sub`, `wf`, `acc`, `msg`, `sec`, `qac..aud` |
| Table | PascalCase số nhiều | `ord.SalesOrders`, `inv.InventoryBalances`, `acc.JournalEntries` |
| Primary Key | `PK_<schema>_<Table>` | `PK_ord_SalesOrders`, `PK_acc_JournalEntries` |
| Foreign Key | `FK_<Src>_<Tgt>` | `FK_pur_SupplierDebts_Supplier`, `FK_qae_Jobs_Run` |
| Unique / Index | `UQ_*`, `UX_*`, `IX_*` | `IX_qae_ExecutionJobs_Poll`, `UQ_qat_TestCases_Code` |
| Stored Procedure | `<schema>.usp_<Entity>_<Action>` | `ord.usp_Order_Create`, `inv.usp_ReceiptPo_Create`, `acc.usp_Journal_Post` |
| Table-Valued Parameter | `<schema>.tt_<Entity>` | `inv.tt_ReceiptLine`, `ord.tt_SalesOrderLine`, `pur.tt_PoReceiptLine` |
| Trigger | `<schema>.TR_<Domain>_<Table>_<Purpose>` | `iam.TR_IAM_AuthAuditLogs_Immutable`, `aud.TR_AUD_AuditLogs_Immutable` |

## 2. Quy chuẩn Kiểu dữ liệu & Khóa
- **Surrogate Primary Key:** Ưu tiên `UNIQUEIDENTIFIER DEFAULT NEWID()` (100% thực thể nghiệp vụ); dùng `BIGINT IDENTITY(1,1)` cho bảng log/outbox/audit append-only (`msg.OutboxMessages`, `aud.AuditLogs`, `iam.AuthorizationAuditLogs`).
- **Tiền tệ & Số lượng:** `DECIMAL(18,2)` cho giá tiền/tổng tiền/công nợ; `DECIMAL(18,4)` cho `AvgCost`/`UnitCostSnapshot`; `DECIMAL(18,3)` cho số lượng hỗ trợ hàng cân đo; `DECIMAL(5,2)` cho thuế suất VAT.
- **Thời gian:** Chuẩn hóa UTC `DATETIME2(0)` với `DEFAULT SYSUTCDATETIME()`.
- **Khóa lạc quan (Optimistic Concurrency):** Cột `RowVersion ROWVERSION NOT NULL` trên các bảng ghi cạnh tranh cao (`ord.SalesOrders`, `ord.Payments`, `inv.InventoryBalances`, `inv.InventoryLots`, `iam.Users`, `qat.TestCases`, `qae.TestRuns`, `qad.Defects`).

## 3. Quy chuẩn Zero Inline T-SQL & Mã lỗi Chuẩn (quy chuẩn kỹ thuật dự án)
- **CI Enforcement:** `.github/workflows/ci.yml:L18-L28` quét toàn bộ file `API/**/*.cs`, fail build nếu phát hiện bất kỳ `SELECT/INSERT/UPDATE/DELETE/MERGE` inline nào.
- **Chuẩn `THROW 50001..50099`:**
  - `50001`: Not Found → `NotFoundException` (HTTP 404).
  - `50002`: Validation / Business Rule Violation → `BusinessException` (HTTP 400).
  - `50003` / `50009`: Duplicate Key / State or `RowVersion` Conflict → `BusinessException` Conflict (HTTP 400/409).
  - `50004`: Return Qty > Shipped Qty.
  - `50005`: Refund Amount > Paid Remaining.
  - `50008`: Refresh Token Reuse Attack Detected → Revoke All Sessions (HTTP 401).

## 4. Chuẩn Nâng cấp Đề xuất (`PROPOSED` TO-BE)
- Bắt buộc mọi bảng nghiệp vụ đa doanh nghiệp có `OrganizationId NOT NULL` + Composite Unique Key `(OrganizationId, BusinessCode)` thay vì Unique toàn cục.
- Chuẩn hóa 4 cột Audit (`CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`) và chính sách Soft Delete (`IsDeleted`, `DeletedAtUtc`) thống nhất.
- Cấm tuyệt đối Cross-Database JOIN kể cả trong script migration.
