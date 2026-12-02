# PurchaseService — 34-39. Data Quality, Testing, Risks, Recommendations & References

## 34. Data Quality
- Kiểm tra tự động read-only qua `QA/automation/sql/readonly_integrity_audit.sql` và bộ quy tắc `DQ-001..DQ-008` tại [DATA_GOVERNANCE.md](../../architecture/DATA_GOVERNANCE.md).

## 35. Database Testing
| Test ID | Category | Priority | Target Object | Expected Result |
| --- | --- | --- | --- | --- |
| TEST-SCH-001 | Schema Validation | P0 | All 138 Tables | 100% bảng/cột khớp không thiếu đối tượng bắt buộc |
| TEST-MAP-001 | Entity Mapping Validation | P0 | All 169 C# SP Calls | 0 SP gọi bị thiếu trên runtime DB (verified 0 missing) |
| TEST-PK-001 | Primary Key Test | P0 | All 138 Tables | 138/138 bảng có PK; chèn trùng ném lỗi 2627 |
| TEST-DF-001 | Default Value Test | P2 | pur.Suppliers | Các cột nhận đúng giá trị DEFAULT như spec |
| TEST-TNT-001 | Tenant Isolation Test | P0 | cat.Products, crm.Customers, pur.Suppliers | API chặn cross-tenant; ghi nhận lỗ hổng Fail-Open RLS khi SESSION_CONTEXT=NULL (hiện lộ 43,235 dòng) |
| TEST-MIG-001 | Migration Test | P1 | deploy.manifest.json (32 scripts) | 0 lỗi ở lần 1 và lần 2; mọi đối tượng tạo đầy đủ |
| TEST-BWC-001 | Backward Compatibility Test | P1 | cat.usp_Product_GetAll, pur.usp_Supplier_GetAll | SP thực thi thành công không lỗi thiếu tham số |
| TEST-REC-001 | Data Reconciliation Test | P1 | pur.PurchaseOrderLines, pur.SupplierDebts, inv.InventoryDocuments | Sai lệch = 0 VND giữa Kho, PO và Công nợ phải trả AP |


## 36. Risks and Technical Debt
| Risk ID | Severity | Title | Description | Priority |
| --- | --- | --- | --- | --- |
| RISK-SEC-001 | Critical | Fail-Open SQL RLS & Zero SESSION_CONTEXT Wiring | sec.fn_TenantAccessPredicate trả về 1 (cho phép xem toàn bộ 43,235 sản phẩm của mọi tenant) khi SESSION_CONTEXT(N'OrganizationId') IS NULL; 0/10 service gọi sp_set_session_context; 8 DB còn lại không có RLS và không có BLOCK PREDICATE. | P0 |
| RISK-OPS-001 | Critical | No Automated Backup Strategy & SIMPLE Recovery Model on SQL Express | Tất cả 9 DB vận hành ở Recovery Model = SIMPLE trên SQL Server 2019 Express (không hỗ trợ Transaction Log Backup / PITR); không có script/job sao lưu định kỳ, kiểm thử khôi phục hay định nghĩa RPO/RTO thực tế. | P0 |
| RISK-SEC-003 | High | Missing Least-Privilege DB Accounts & Hardcoded Dev Fallback Secrets | Tất cả 9 DB không có SQL User/Role riêng theo service (docker-compose dùng tài khoản sa cho cả 9 service; local dùng Integrated Security). Mã nguồn chứa chuỗi fallback secret mặc định (JWT, Webhook HMAC, Meilisearch, RabbitMQ, SA password trong compose) và Jwt:UseRsaSigning=false. | P0 |
| RISK-TXN-003 | High | Uncompensated Partial Failures in Synchronous HTTP Sagas | 1) CreateReceiptPoAsync gọi PurchaseService ghi nhận PO Receipt & tạo SupplierDebt TRƯỚC khi lưu InventoryDb (không có bù trừ nếu InventoryDb lỗi). 2) OrderAppService bù trừ Release/Restock dạng best-effort trong catch{} -> rủi ro kẹt tồn giữ chỗ hoặc lệch kho. | P1 |
| RISK-GOV-001 | Medium | Ad-Hoc SQL Script Execution & Lack of Formal Versioned Migration Engine | Hệ thống dùng deploy.manifest.json + .deploy-state.json (SHA-256) thay vì migration table chuẩn trên từng DB (chỉ Shop_IdentityDb có iam.MigrationHistory 1 dòng); xảy ra drift khi chạy thủ công 13_V6, trùng dòng manifest, còn SSMS sysdiagrams và 12_V6 có cross-DB JOIN. | P2 |
| RISK-GOV-002 | Medium | No Archiving, Retention Policy or Hard-Delete/Anonymization Workflow | Chỉ 1 bảng duy nhất (fil.StoredFiles) có cờ IsDeleted; chưa có chính sách lưu trữ/xóa dữ liệu lịch sử (AuditLogs, OutboxMessages, InboxMessages, PaymentWebhookLogs, InventoryTxnLines) hay quy trình ẩn danh hóa PII theo yêu cầu tuân thủ. | P2 |


## 37. Improvement Recommendations (`PROPOSED`)
- Áp dụng kết nối DB Least Privilege riêng cho `PurchaseService` trên `Shop_PurchaseDb`.
- Bổ sung `TenantAwareSqlConnectionFactory` thiết lập `SESSION_CONTEXT` và bật SQL RLS Fail-Closed kèm `BLOCK PREDICATE`.
- Chuyển Recovery Model sang `FULL` (khi nâng cấp khỏi SQL Express) và thiết lập lịch Full + Diff + Log Backup kèm Restore Drill định kỳ.
- Khắc phục triệt để các rủi ro ưu tiên P0/P1 liệt kê ở mục 36.

## 38. Source Code References
- **Project:** `API/PURCHASE_SERVICE/PurchaseService/PurchaseService.csproj`
- **DbContext:** `API/PURCHASE_SERVICE/PurchaseService/Data/PurchaseDbContext.cs`
- **Stored Procedures được C# gọi (13):** `pur.usp_PurchaseOrder_Create`, `pur.usp_PurchaseOrder_GetById`, `pur.usp_PurchaseOrder_GetPaged`, `pur.usp_PurchaseOrder_RecordReceipt`, `pur.usp_PurchaseOrder_UpdateStatus`, `pur.usp_SupplierCategory_Create`, `pur.usp_SupplierCategory_GetAll`, `pur.usp_SupplierCategory_Update`, `pur.usp_SupplierDebt_GetPaged`, `pur.usp_SupplierDebt_Pay`, `pur.usp_Supplier_Create`, `pur.usp_Supplier_GetAll`, `pur.usp_Supplier_Update`

## 39. Verification Status
- **Trạng thái tổng thể:** `VERIFIED_RUNTIME`
- **Bằng chứng:** Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json
