# DATABASE TEST MATRIX — ERP ELITE V6.2 (9 DATABASES · 193 DEPLOYED SPs)

> **Ngày kiểm kê**: `2026-11-27`  
> **Quy tắc an toàn**: Tuyệt đối **KHÔNG** ghi/xóa/reset trên SQL Server `ADMIN` (chỉ chạy truy vấn Read-Only). Toàn bộ script kiểm thử ghi/concurrency được tách riêng tại [isolated_sp_and_concurrency_suite.sql](./QA/automation/sql/isolated_sp_and_concurrency_suite.sql) với khóa an toàn `@AllowQaWriteExecution = 0`.  
> **Bằng chứng thực thi**: [sql_readonly_integrity_audit.txt](./QA/reports/sql_readonly_integrity_audit.txt), [sql_deployed_sps.txt](./QA/reports/sql_deployed_sps.txt), `CONTRACT06` (`PASS`: 100% SP được gọi từ C# Repositories đều tồn tại trong DB triển khai).

---

## 1. Kết Quả Kiểm Chứng Read-Only Toàn Vẹn Dữ Liệu Trên 9 Databases (`ADMIN`)

| ID | Database | Nội dung kiểm chứng Read-Only | Expected Invariant | Actual Result (Live `ADMIN`) | Status |
| :--- | :--- | :--- | :--- | :--- | :-: |
| `SQL-RO-01` | All 9 DBs | Đối chiếu 100% SP gọi trong C# `*Repository*.cs` với `sys.procedures` | 0 SP bị thiếu | 0 missing SP (`CONTRACT06` PASS) | **PASS** |
| `SQL-RO-02` | `Shop_IdentityDb` | Toàn bộ mật khẩu user phải ở định dạng `PBKDF2$` (0 plaintext, 0 SHA256) | `19/19` PBKDF2 | `19` PBKDF2, `0` Legacy, `0` Plaintext | **PASS** |
| `SQL-RO-03` | `Shop_IdentityDb` | Trigger `TR_IAM_AuthAuditLogs_Immutable` tồn tại & enabled | `1` active trigger | `1` active trigger | **PASS** |
| `SQL-RO-04` | `Shop_AccountingDb` | `TotalDebit = TotalCredit`, khớp tổng dòng chi tiết, không có dòng vừa Nợ vừa Có | `0` lệch / `0` dòng lỗi | `3` JE (`328.490.000 = 328.490.000`), `0` lệch | **PASS** |
| `SQL-RO-05` | `Shop_InventoryDb` | `QtyOnHand >= QtyReserved >= 0`, `AvgCost > 0` khi có tồn, 0 Outbox kẹt | `0` vi phạm, `0` Pending Outbox | `0` âm tồn, NHƯNG **`11` dòng `AvgCost = 0` có tồn > 0**, **`18` Outbox Pending kẹt!** | **FAIL** |
| `SQL-RO-06` | `Shop_OrderDb` | `RefundedAmount <= PaidAmount`, `GrandTotal >= 0`, `UnitCostSnapshot` được chụp cho đơn đã xuất | 0 vi phạm thanh toán; có `UnitCostSnapshot` | 0 vi phạm thanh toán, NHƯNG **`12/12` dòng đơn hàng có `UnitCostSnapshot IS NULL`** | **FAIL** |
| `SQL-RO-07` | `Shop_PurchaseDb` & `Shop_CrmDb` | `0` NULL `OrganizationId` ở Suppliers/POs/Customers; `0` overpaid AR/AP | `0` bản ghi lỗi | `0` NULL org, `0` overpaid AR/AP | **PASS** |
| `SQL-RO-08` | `Shop_CatalogDb` | SQL Server RLS (`sec.TenantSecurityPolicy`) chặn lộ xuyên tenant khi thiếu context | Fail-closed hoặc app luôn set `SESSION_CONTEXT` | Policy enabled NHƯNG `SESSION_CONTEXT` NULL trả toàn bộ **`43.235` SP** & `0` lời gọi `sp_set_session_context` trong `API/` | **FAIL** |

---

## 2. Ma Trận Kiểm Thử Stored Procedures Trọng Yếu (Code Audit + Isolated QA DB Plan)

| SP Name | Database | Transaction / Lock | Idempotency | Audit Status | Khiếm khuyết phát hiện qua Phân tích SP & Code |
| :--- | :--- | :--- | :--- | :-: | :--- |
| `ord.usp_Order_Create` | `Shop_OrderDb` | `BEGIN TRAN` + TVP | **Thiếu trong SP** (chỉ check ở C# trước reserve) | **FAIL (Code)** | **`BUG-DB-04`**: Duplicate concurrent request với cùng `IdempotencyKey` gây double reserve + lỗi SQL `2627` (HTTP 500)! |
| `ord.usp_Order_Cancel` | `Shop_OrderDb` | `RowVersion` (`50009`) | State check | `BLOCKED` (Write DB) | Optimistic lock tốt; cần test race với `usp_Order_Ship_Create` trên QA DB |
| `ord.usp_Order_Ship_Create` | `Shop_OrderDb` | `UPDLOCK, HOLDLOCK` | Không có IdempotencyKey | **FAIL (Code)** | **`BUG-CONC-02`**: C# gọi HTTP `/issue` TRƯỚC khi vào lock của SP -> 2 request `Ship` song song xuất kho 2 lần! |
| `ord.usp_Order_Return_Create` | `Shop_OrderDb` | `UPDLOCK, HOLDLOCK` (`50004`) | Không có IdempotencyKey | **FAIL (Code)** | **`BUG-ORD-01`**: Trả 1 phần đổi ngay `OrderStatus='RETURNED'`; làm tròn `ROUND((LineTotal/Qty)*ReturnQty, 2)` lệch xu khi trả nhiều đợt |
| `ord.usp_Payment_Record` | `Shop_OrderDb` | `UPDLOCK` trên `SalesOrders` | Check **NGOÀI** `BEGIN TRAN` | **FAIL (Code)** | **`BUG-DB-04`**: Race condition Idempotency -> HTTP 500; cho phép thu tiền trên đơn đã `PAID`/`RETURNED` |
| `ord.usp_Payment_HandleWebhook` | `Shop_OrderDb` | `UPDLOCK, HOLDLOCK` trên `WebhookLogs` | Có (`ProviderName, ProviderEventId`) | `BLOCKED` (Write DB) | Tốt ở tầng DB; lỗi nằm ở `PaymentAppService` (replay bypass & Enqueue `OrgId=Empty, COGS=0`) |
| `ord.usp_Payment_CreateRefund` | `Shop_OrderDb` | `UPDLOCK, HOLDLOCK` (`50005`) | Check ngoài `BEGIN TRAN` | `BLOCKED` (Write DB) | Chống over-refund tốt trong TX; cần chuyển check Idempotency vào trong TX |
| `inv.usp_Reserve` | `Shop_InventoryDb` | Atomic `UPDATE TOP(1)` | `msg.InboxMessages` (`UPDLOCK`) | **FAIL (Code)** | **`BUG-DB-02`**: `UPDATE TOP(1)` không `ORDER BY`, không hỗ trợ tách nhiều Location trong cùng 1 kho! |
| `inv.usp_Release` | `Shop_InventoryDb` | Atomic `UPDATE TOP(1)` | `msg.InboxMessages` (`UPDLOCK`) | **FAIL (Code)** | **`BUG-DB-02`**: `UPDATE TOP(1)` có thể nhả nhầm Location nếu nhiều vị trí có `QtyReserved` |
| `inv.usp_Issue` | `Shop_InventoryDb` | Atomic `UPDATE TOP(1)` | `msg.InboxMessages` (`UPDLOCK`) | **FAIL (Code)** | **`BUG-DB-02`**: **KHÔNG ghi `InventoryDocuments` / `InventoryTxns` / `InventoryTxnLines`** -> sổ thẻ kho lệch hoàn toàn với số dư! Dùng `GETDATE()` thay UTC |
| `inv.usp_ReceiptPO_Create` | `Shop_InventoryDb` | `BEGIN TRAN` + `CURSOR` (không lock!) | **KHÔNG CÓ** | **FAIL (Code/Oracle)** | **`BUG-DB-03`** (Không `UPDLOCK`, không `ORDER BY` -> deadlock/lost MWAC; không Idempotency; `@DocumentNo` `% 999` dễ đụng UNIQUE), **`BUG-FIN-05`** (`@UnitCost=0` không tính lại MWAC) |
| `inv.usp_InventoryDocument_GetRecent` | `Shop_InventoryDb` | Read-only | N/A | **FAIL (Code)** | **`BUG-MT-03`**: Thiếu tham số `@OrganizationId` -> lộ chứng từ toàn hệ thống |
| `pur.usp_PurchaseOrder_RecordReceipt` | `Shop_PurchaseDb` | **`UPDLOCK` đặt NGOÀI `BEGIN TRAN`!** | **KHÔNG CÓ** | **FAIL (Code)** | **`BUG-DB-05`**: Khóa giải phóng ngay sau `SELECT` trước khi vào `BEGIN TRAN` -> 2 GRN song song vượt Over-Receiving! Không `GROUP BY VariantRef` trên TVP |
| `pur.usp_PurchaseOrder_GetPaged` | `Shop_PurchaseDb` | Read-only | N/A | **FAIL (Code)** | **`BUG-MT-02`**: Thiếu tham số `@OrganizationId` -> trả PO của cả 8 cửa hàng! |
| `pur.usp_PurchaseOrder_UpdateStatus` | `Shop_PurchaseDb` | Single UPDATE | N/A | **FAIL (Code)** | **`BUG-PUR-02`**: Không kiểm tra State Machine (cho phép đổi PO đã `RECEIVED`/`CANCELLED` sang trạng thái bất kỳ) |
| `pur.usp_SupplierDebt_Pay` | `Shop_PurchaseDb` | `UPDLOCK, HOLDLOCK` | Không có | `BLOCKED` (Write DB) | Chống trả vượt dư nợ tốt, nhưng thiếu check `@OrganizationId` |
| `crm.usp_Event_HandleOrderPaid` | `Shop_CrmDb` | `UPDLOCK` trên Wallet | Check Inbox **NGOÀI** TX | **FAIL (Code)** | **`BUG-DB-04`** (Race Inbox), **`BUG-MT-02`** (Tìm `crm.Customers` không lọc `@OrganizationId` khi tạo công nợ AR!) |
| `crm.usp_Event_HandleOrderReturned` | `Shop_CrmDb` | `UPDLOCK` trên Wallet | Check Inbox **NGOÀI** TX | `BLOCKED` (Write DB) | Clawback dùng `CEILING` (lệch chiều làm tròn so với `FLOOR` lúc Earn -> khách trả 1đ bị trừ 1 điểm!) |
| `acc.usp_Journal_Post` | `Shop_AccountingDb` | `BEGIN TRAN` + TVP | Không có IdempotencyKey | **FAIL (Code)** | **`BUG-ACC-01`**: Không chặn dòng có đồng thời `DebitAmount > 0 AND CreditAmount > 0`; không kiểm tra kỳ kế toán đã khóa; cột `LineNumte` sai chính tả |
| `acc.usp_Event_PostOrderPaid` | `Shop_AccountingDb` | `BEGIN TRAN` + Inbox | `(MessageId, ConsumerName)` | **FAIL (Code)** | **`BUG-FIN-06`**: Split payment sinh nhiều `MessageId` mới -> hạch toán trùng 2–3 lần doanh thu/COGS! Thiếu check `@NetRev > 0` |
| `acc.usp_Event_PostOrderReturned` | `Shop_AccountingDb` | `BEGIN TRAN` + Inbox | `(MessageId, ConsumerName)` | **FAIL (Code)** | **`BUG-ACC-02`**: Chỉ ghi `Nợ 521 / Có 112`; **THIẾU đảo thuế VAT (`Nợ 3331`)**, **THIẾU hoàn nhập giá vốn (`Nợ 156 / Có 632`)**, hardcode `112` |
| `wf.usp_Approval_Decide` | `Shop_PlatformDb` | `UPDLOCK, HOLDLOCK` | Status check | **FAIL (Code)** | **`BUG-PLT-01`**: Không kiểm tra `@OrganizationId`, không chặn người tạo tự duyệt (SoD), không chặn 1 người duyệt cả 2 cấp, không kiểm tra Role |
| `fil.usp_File_SaveMetadata` / `SoftDelete` | `Shop_PlatformDb` | `BEGIN TRAN` | N/A | **FAIL (Code)** | **`BUG-PLT-02`**: Cộng `UsedStorageMb` nhưng không kiểm tra `MaxStorageMb`; `SoftDelete` không trừ lại `UsedStorageMb` |
| `iam.usp_Auth_RotateRefreshToken` | `Shop_IdentityDb` | `UPDLOCK, HOLDLOCK` | Reuse Attack `50008` | `BLOCKED` (Write DB) | Logic SQL chặt chẽ (đã vá trả đầy đủ `OrganizationId`, `AccountType`, `SessionId`) |
| `iam.usp_User_SetStatus` | `Shop_IdentityDb` | `BEGIN TRAN` | N/A | `BLOCKED` (Write DB) | Chống tự khóa & chống khóa Admin cuối cùng tốt; thiếu kiểm tra `@ActorOrgId = @TargetOrgId` |
| `sec.TenantSecurityPolicy` (RLS) | `Shop_CatalogDb` | `SCHEMABINDING` | N/A | **FAIL (Live RO)** | **`BUG-DB-01`**: `SESSION_CONTEXT IS NULL` cho phép đọc tất cả; thiếu `BLOCK PREDICATE` cho ghi; chưa triển khai cho 8 DB còn lại |

---

## 3. Kế Hoạch Chạy Destructive / Concurrency SQL Suite Khi Có Isolated QA DB

Khi được phê duyệt tạo DB QA độc lập trên `ADMIN\MSSQLSERVER25` hoặc Docker `mcr.microsoft.com/mssql/server:2022-latest`:
1. Chạy `deploy-sql-and-seed.ps1` trỏ tới instance QA độc lập.
2. Đặt `@AllowQaWriteExecution = 1` và chạy [isolated_sp_and_concurrency_suite.sql](./QA/automation/sql/isolated_sp_and_concurrency_suite.sql).
3. Chạy multi-connection concurrency driver kiểm chứng deadlock (`1205`), `RowVersion` (`50009`), 50-thread `inv.usp_Reserve`, concurrent `pur.usp_PurchaseOrder_RecordReceipt`, và concurrent `inv.usp_ReceiptPO_Create` MWAC.
