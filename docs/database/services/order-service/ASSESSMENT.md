# OrderService — 34-39. Data Quality, Testing, Risks, Recommendations & References

## 34. Data Quality
- Kiểm tra tự động read-only qua `QA/automation/sql/readonly_integrity_audit.sql` và bộ quy tắc `DQ-001..DQ-008` tại [DATA_GOVERNANCE.md](../../architecture/DATA_GOVERNANCE.md).

## 35. Database Testing
| Test ID | Category | Priority | Target Object | Expected Result |
| --- | --- | --- | --- | --- |
| TEST-SCH-001 | Schema Validation | P0 | All 138 Tables | 100% bảng/cột khớp không thiếu đối tượng bắt buộc |
| TEST-MAP-001 | Entity Mapping Validation | P0 | All 169 C# SP Calls | 0 SP gọi bị thiếu trên runtime DB (verified 0 missing) |
| TEST-PK-001 | Primary Key Test | P0 | All 138 Tables | 138/138 bảng có PK; chèn trùng ném lỗi 2627 |
| TEST-CON-001 | Concurrency Test | P0 | inv.InventoryBalances, ord.SalesOrders | Chỉ đúng 5 request thành công, QtyAvailable >= 0; xung đột hủy trả 50009 |
| TEST-TNT-001 | Tenant Isolation Test | P0 | cat.Products, crm.Customers, pur.Suppliers | API chặn cross-tenant; ghi nhận lỗ hổng Fail-Open RLS khi SESSION_CONTEXT=NULL (hiện lộ 43,235 dòng) |
| TEST-LFC-001 | Data Lifecycle Test | P1 | ord.SalesOrders, fil.StoredFiles | Chuyển trạng thái hợp lệ ghi OrderStatusHistories; file đánh dấu IsDeleted=1 |
| TEST-MIG-001 | Migration Test | P1 | deploy.manifest.json (32 scripts) | 0 lỗi ở lần 1 và lần 2; mọi đối tượng tạo đầy đủ |
| TEST-IDM-001 | Idempotency Test | P0 | ord.SalesOrders, ord.Payments, msg.InboxMessages | Lần 2 trả idempotentReplay=true / AlreadyProcessed=1, không ghi trùng |


## 36. Risks and Technical Debt
| Risk ID | Severity | Title | Description | Priority |
| --- | --- | --- | --- | --- |
| RISK-SEC-001 | Critical | Fail-Open SQL RLS & Zero SESSION_CONTEXT Wiring | sec.fn_TenantAccessPredicate trả về 1 (cho phép xem toàn bộ 43,235 sản phẩm của mọi tenant) khi SESSION_CONTEXT(N'OrganizationId') IS NULL; 0/10 service gọi sp_set_session_context; 8 DB còn lại không có RLS và không có BLOCK PREDICATE. | P0 |
| RISK-TXN-001 | Critical | Silent Loss of Downstream Events in OutboxRelayWorker & Non-Atomic Outbox Enqueue | 1) PaymentAppService & OrderAppService gọi EnqueueOutboxEventAsync ở giao dịch SQL RIÊNG sau khi đã commit thanh toán/trả hàng (và nuốt lỗi trong catch{}). 2) OutboxRelayWorker đánh dấu Outbox=Processed ngay cả khi HTTP Event Bridge tới CRM/Accounting/Platform thất bại. 3) HandleWebhookAsync gán cứng organizationId=Guid.Empty. | P0 |
| RISK-OPS-001 | Critical | No Automated Backup Strategy & SIMPLE Recovery Model on SQL Express | Tất cả 9 DB vận hành ở Recovery Model = SIMPLE trên SQL Server 2019 Express (không hỗ trợ Transaction Log Backup / PITR); không có script/job sao lưu định kỳ, kiểm thử khôi phục hay định nghĩa RPO/RTO thực tế. | P0 |
| RISK-SEC-003 | High | Missing Least-Privilege DB Accounts & Hardcoded Dev Fallback Secrets | Tất cả 9 DB không có SQL User/Role riêng theo service (docker-compose dùng tài khoản sa cho cả 9 service; local dùng Integrated Security). Mã nguồn chứa chuỗi fallback secret mặc định (JWT, Webhook HMAC, Meilisearch, RabbitMQ, SA password trong compose) và Jwt:UseRsaSigning=false. | P0 |
| RISK-TXN-003 | High | Uncompensated Partial Failures in Synchronous HTTP Sagas | 1) CreateReceiptPoAsync gọi PurchaseService ghi nhận PO Receipt & tạo SupplierDebt TRƯỚC khi lưu InventoryDb (không có bù trừ nếu InventoryDb lỗi). 2) OrderAppService bù trừ Release/Restock dạng best-effort trong catch{} -> rủi ro kẹt tồn giữ chỗ hoặc lệch kho. | P1 |
| RISK-DATA-001 | High | Missing Exact COGS Snapshots (13/13) & Zero-Cost Stock (11 rows) | Tại runtime, 13/13 dòng SalesOrderLines có UnitCostSnapshot IS NULL (khiến báo cáo lãi gộp và bút toán GL rơi về hệ số ước tính 0.72 * UnitPrice); 11 dòng tồn kho có QtyOnHand > 0 nhưng AvgCost = 0. | P1 |
| RISK-GOV-001 | Medium | Ad-Hoc SQL Script Execution & Lack of Formal Versioned Migration Engine | Hệ thống dùng deploy.manifest.json + .deploy-state.json (SHA-256) thay vì migration table chuẩn trên từng DB (chỉ Shop_IdentityDb có iam.MigrationHistory 1 dòng); xảy ra drift khi chạy thủ công 13_V6, trùng dòng manifest, còn SSMS sysdiagrams và 12_V6 có cross-DB JOIN. | P2 |
| RISK-GOV-002 | Medium | No Archiving, Retention Policy or Hard-Delete/Anonymization Workflow | Chỉ 1 bảng duy nhất (fil.StoredFiles) có cờ IsDeleted; chưa có chính sách lưu trữ/xóa dữ liệu lịch sử (AuditLogs, OutboxMessages, InboxMessages, PaymentWebhookLogs, InventoryTxnLines) hay quy trình ẩn danh hóa PII theo yêu cầu tuân thủ. | P2 |
| RISK-DATA-002 | Medium | Hardcoded EcosystemId in Event Payloads & Missing Organization Replica Sync | PaymentAppService.cs:L148 & OrderAppService.cs:L386 hardcode EcosystemId = '79000000-0000-0000-0000-000000000001'; inv.Organizations là bản sao tĩnh không có luồng đồng bộ khi thêm tổ chức mới ở IdentityService. | P2 |


## 37. Improvement Recommendations (`PROPOSED`)
- Áp dụng kết nối DB Least Privilege riêng cho `OrderService` trên `Shop_OrderDb`.
- Bổ sung `TenantAwareSqlConnectionFactory` thiết lập `SESSION_CONTEXT` và bật SQL RLS Fail-Closed kèm `BLOCK PREDICATE`.
- Chuyển Recovery Model sang `FULL` (khi nâng cấp khỏi SQL Express) và thiết lập lịch Full + Diff + Log Backup kèm Restore Drill định kỳ.
- Khắc phục triệt để các rủi ro ưu tiên P0/P1 liệt kê ở mục 36.

## 38. Source Code References
- **Project:** `API/ORDER_SERVICE/OrderService/OrderService.csproj`
- **DbContext:** `API/ORDER_SERVICE/OrderService/Data/OrderDbContext.cs`
- **Stored Procedures được C# gọi (23):** `msg.usp_Outbox_GetPendingBatch`, `msg.usp_Outbox_MarkProcessed`, `ord.usp_DeliveryOrder_GetPaged`, `ord.usp_Invoice_GetPaged`, `ord.usp_Invoice_IssueForOrder`, `ord.usp_Order_Cancel`, `ord.usp_Order_Create`, `ord.usp_Order_GetAll`, `ord.usp_Order_GetById`, `ord.usp_Order_GetByIdempotencyKey`, `ord.usp_Order_GetExpiredReserved`, `ord.usp_Order_GetForCancel`, `ord.usp_Order_GetForShip`, `ord.usp_Order_GetPaged`, `ord.usp_Order_Return_Create`, `ord.usp_Order_SetLineUnitCost`, `ord.usp_Order_Ship_Create`, `ord.usp_Outbox_EnqueueEvent`, `ord.usp_Payment_CreateRefund`, `ord.usp_Payment_HandleWebhook`, `ord.usp_Payment_Record`, `ord.usp_Report_DailyClosing`, `ord.usp_Report_SalesAndCogs`

## 39. Verification Status
- **Trạng thái tổng thể:** `VERIFIED_RUNTIME`
- **Bằng chứng:** Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json
