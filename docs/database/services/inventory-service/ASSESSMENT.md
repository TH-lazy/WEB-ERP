# InventoryService — 34-39. Data Quality, Testing, Risks, Recommendations & References

## 34. Data Quality
- Kiểm tra tự động read-only qua `QA/automation/sql/readonly_integrity_audit.sql` và bộ quy tắc `DQ-001..DQ-008` tại [DATA_GOVERNANCE.md](../../architecture/DATA_GOVERNANCE.md).

## 35. Database Testing
| Test ID | Category | Priority | Target Object | Expected Result |
| --- | --- | --- | --- | --- |
| TEST-SCH-001 | Schema Validation | P0 | All 138 Tables | 100% bảng/cột khớp không thiếu đối tượng bắt buộc |
| TEST-MAP-001 | Entity Mapping Validation | P0 | All 169 C# SP Calls | 0 SP gọi bị thiếu trên runtime DB (verified 0 missing) |
| TEST-PK-001 | Primary Key Test | P0 | All 138 Tables | 138/138 bảng có PK; chèn trùng ném lỗi 2627 |
| TEST-FK-001 | Foreign Key Test | P0 | inv.InventoryBalances, inv.InventoryTxnLines | SQL Server từ chối vi phạm FK (547); 0 FK untrusted |
| TEST-CK-001 | Check Constraint Test | P0 | inv.InventoryBalances | Bị chặn bởi CHECK constraint; 0 dòng vi phạm runtime |
| TEST-TXN-001 | Transaction Test | P0 | inv.InventoryDocuments, inv.InventoryTxns, inv.InventoryBalances | Toàn bộ transaction rollback (SET XACT_ABORT ON); 0 chứng từ mồ côi |
| TEST-CON-001 | Concurrency Test | P0 | inv.InventoryBalances, ord.SalesOrders | Chỉ đúng 5 request thành công, QtyAvailable >= 0; xung đột hủy trả 50009 |
| TEST-TNT-001 | Tenant Isolation Test | P0 | cat.Products, crm.Customers, pur.Suppliers | API chặn cross-tenant; ghi nhận lỗ hổng Fail-Open RLS khi SESSION_CONTEXT=NULL (hiện lộ 43,235 dòng) |


## 36. Risks and Technical Debt
| Risk ID | Severity | Title | Description | Priority |
| --- | --- | --- | --- | --- |
| RISK-SEC-001 | Critical | Fail-Open SQL RLS & Zero SESSION_CONTEXT Wiring | sec.fn_TenantAccessPredicate trả về 1 (cho phép xem toàn bộ 43,235 sản phẩm của mọi tenant) khi SESSION_CONTEXT(N'OrganizationId') IS NULL; 0/10 service gọi sp_set_session_context; 8 DB còn lại không có RLS và không có BLOCK PREDICATE. | P0 |
| RISK-OPS-001 | Critical | No Automated Backup Strategy & SIMPLE Recovery Model on SQL Express | Tất cả 9 DB vận hành ở Recovery Model = SIMPLE trên SQL Server 2019 Express (không hỗ trợ Transaction Log Backup / PITR); không có script/job sao lưu định kỳ, kiểm thử khôi phục hay định nghĩa RPO/RTO thực tế. | P0 |
| RISK-SEC-003 | High | Missing Least-Privilege DB Accounts & Hardcoded Dev Fallback Secrets | Tất cả 9 DB không có SQL User/Role riêng theo service (docker-compose dùng tài khoản sa cho cả 9 service; local dùng Integrated Security). Mã nguồn chứa chuỗi fallback secret mặc định (JWT, Webhook HMAC, Meilisearch, RabbitMQ, SA password trong compose) và Jwt:UseRsaSigning=false. | P0 |
| RISK-TXN-002 | High | Orphaned Inventory Outbox Messages (No Relay Worker) | Shop_InventoryDb.msg.OutboxMessages đang tồn đọng 19 bản ghi Status='Pending' tại runtime vì InventoryService không có bất kỳ BackgroundService nào đọc và phát hành Outbox. | P1 |
| RISK-TXN-003 | High | Uncompensated Partial Failures in Synchronous HTTP Sagas | 1) CreateReceiptPoAsync gọi PurchaseService ghi nhận PO Receipt & tạo SupplierDebt TRƯỚC khi lưu InventoryDb (không có bù trừ nếu InventoryDb lỗi). 2) OrderAppService bù trừ Release/Restock dạng best-effort trong catch{} -> rủi ro kẹt tồn giữ chỗ hoặc lệch kho. | P1 |
| RISK-DATA-001 | High | Missing Exact COGS Snapshots (13/13) & Zero-Cost Stock (11 rows) | Tại runtime, 13/13 dòng SalesOrderLines có UnitCostSnapshot IS NULL (khiến báo cáo lãi gộp và bút toán GL rơi về hệ số ước tính 0.72 * UnitPrice); 11 dòng tồn kho có QtyOnHand > 0 nhưng AvgCost = 0. | P1 |
| RISK-PERF-001 | Medium | SQL Server Express 10GB Limit, Large Unpartitioned Tables & Leading-Wildcard LIKE Search | SQL Server 2019 Express giới hạn 10GB/DB và 1GB RAM; Shop_CatalogDb đã chiếm 328MB data + 584MB log (~103k ProductAttributeMappings, ~96k ProductImages, ~74k Variants). cat.usp_Product_GetAll sử dụng LIKE N'%' + @tok + N'%' (không dùng được B-Tree index seek) và 3 OUTER APPLY trên mỗi dòng khi Meilisearch bị tắt. | P2 |
| RISK-GOV-001 | Medium | Ad-Hoc SQL Script Execution & Lack of Formal Versioned Migration Engine | Hệ thống dùng deploy.manifest.json + .deploy-state.json (SHA-256) thay vì migration table chuẩn trên từng DB (chỉ Shop_IdentityDb có iam.MigrationHistory 1 dòng); xảy ra drift khi chạy thủ công 13_V6, trùng dòng manifest, còn SSMS sysdiagrams và 12_V6 có cross-DB JOIN. | P2 |
| RISK-GOV-002 | Medium | No Archiving, Retention Policy or Hard-Delete/Anonymization Workflow | Chỉ 1 bảng duy nhất (fil.StoredFiles) có cờ IsDeleted; chưa có chính sách lưu trữ/xóa dữ liệu lịch sử (AuditLogs, OutboxMessages, InboxMessages, PaymentWebhookLogs, InventoryTxnLines) hay quy trình ẩn danh hóa PII theo yêu cầu tuân thủ. | P2 |


## 37. Improvement Recommendations (`PROPOSED`)
- Áp dụng kết nối DB Least Privilege riêng cho `InventoryService` trên `Shop_InventoryDb`.
- Bổ sung `TenantAwareSqlConnectionFactory` thiết lập `SESSION_CONTEXT` và bật SQL RLS Fail-Closed kèm `BLOCK PREDICATE`.
- Chuyển Recovery Model sang `FULL` (khi nâng cấp khỏi SQL Express) và thiết lập lịch Full + Diff + Log Backup kèm Restore Drill định kỳ.
- Khắc phục triệt để các rủi ro ưu tiên P0/P1 liệt kê ở mục 36.

## 38. Source Code References
- **Project:** `API/INVENTORY_SERVICE/InventoryService/InventoryService.csproj`
- **DbContext:** `API/INVENTORY_SERVICE/InventoryService/Data/InventoryDbContext.cs`
- **Stored Procedures được C# gọi (26):** `inv.usp_CatalogSnapshot_Upsert`, `inv.usp_InventoryBalance_GetAll`, `inv.usp_InventoryBalance_GetAvgCost`, `inv.usp_InventoryBalance_GetByWarehouse`, `inv.usp_InventoryBalance_GetByWarehouseAndVariant`, `inv.usp_InventoryBalance_GetPaged`, `inv.usp_InventoryDocument_GetPaged`, `inv.usp_InventoryDocument_GetRecent`, `inv.usp_Issue`, `inv.usp_Lot_AllocateFefo`, `inv.usp_Lot_GetFefoCandidates`, `inv.usp_ReceiptPO_Create`, `inv.usp_Release`, `inv.usp_Report_InventoryValuation`, `inv.usp_Reserve`, `inv.usp_Return_Restock`, `inv.usp_Serial_AssignToOrder`, `inv.usp_Serial_GetPaged`, `inv.usp_Serial_Register`, `inv.usp_StockAdjustment_CreateAndPost`, `inv.usp_StockAdjustment_GetPaged`, `inv.usp_StockTransfer_CompleteIn`, `inv.usp_StockTransfer_CreateOut`, `inv.usp_StockTransfer_GetPaged`, `inv.usp_Warehouse_GetAll`, `inv.usp_Warehouse_Upsert`

## 39. Verification Status
- **Trạng thái tổng thể:** `VERIFIED_RUNTIME`
- **Bằng chứng:** Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json
