# Improvement Roadmap (`PROPOSED` TO-BE) — ERP ELITE

> **Lưu ý:** Tất cả hạng mục dưới đây là **ĐỀ XUẤT (`PROPOSED`)**, chưa tự ý triển khai thay đổi lên mã nguồn hay cơ sở dữ liệu.

## P0 — Rủi ro Nghiêm trọng Cần Ưu tiên Xử lý Ngay (Tuần 1–2)
1. **Khắc phục Fail-Open RLS & Triển khai `TenantAwareSqlConnectionFactory` (`RISK-SEC-001`):**
   - *Thay đổi dự kiến:* Tạo connection interceptor trong `ERP.BuildingBlocks` gọi `sp_set_session_context(N'OrganizationId', ...)` trước mọi truy vấn; đổi `sec.fn_TenantAccessPredicate` sang Fail-Closed + `BLOCK PREDICATE`; mở rộng RLS cho toàn bộ bảng đa tenant trên 9 DB.
   - *Migration/API Impact:* Breaking với các SP/Worker chạy mà chưa truyền context → cần triển khai Expand-Contract (bật session context trước ở code, kiểm thử 100%, sau đó mới bật Fail-Closed RLS).
   - *Acceptance Criteria:* Truy vấn `SELECT COUNT(*) FROM cat.Products` với `SESSION_CONTEXT = NULL` trả về **0 dòng** (hiện tại 43,235).
2. **Nối Redis `IDistributedCache` cho Toàn bộ 9 Services (`RISK-SEC-002`):**
   - *Thay đổi dự kiến:* Cài `Microsoft.Extensions.Caching.StackExchangeRedis` (khi được phê duyệt), đăng ký `IDistributedCache` và `IAppCacheService` trên cả 9 services để `iam:revoked_sid:*` và `iam:perm:*` đồng bộ tức thời (< 5s).
   - *Acceptance Criteria:* Thu hồi phiên ở `IdentityService` lập tức trả HTTP 401 tại `OrderService` và `InventoryService` trong vòng < 5 giây.
3. **Sửa Transactional Outbox Nguyên tử & OutboxRelayWorker (`RISK-TXN-001`):**
   - *Thay đổi dự kiến:* Gộp `INSERT msg.OutboxMessages` vào cùng `BEGIN TRAN` của `ord.usp_Payment_Record`, `ord.usp_Payment_HandleWebhook` (tra cứu đúng `OrganizationId` của đơn thay vì `Guid.Empty`) và `ord.usp_SalesReturn_Create`; sửa `OutboxRelayWorker` chỉ đánh dấu `Processed` khi **TẤT CẢ** consumer (CRM, Accounting, Platform) phản hồi 2xx (hoặc tách bảng dispatch per-consumer / chuyển sang AMQP RabbitMQ fanout/topic queues độc lập).
   - *Acceptance Criteria:* Tắt `AccountingService`, thanh toán 1 đơn, bật lại `AccountingService` → bút toán GL vẫn tự động được hạch toán đầy đủ, 0 sự kiện bị mất.
4. **Thiết lập Backup/Recovery Chuẩn Production & Loại bỏ `sa`/Hardcoded Secrets (`RISK-OPS-001`, `RISK-SEC-003`):**
   - *Thay đổi dự kiến:* Chuyển môi trường Production khỏi SQL Express sang SQL Standard/Managed SQL, bật `FULL` Recovery Model, thiết lập Full + Diff + Log Backup (15m) + Restore Drill; tạo 9 SQL Login/User Least Privilege (`svc_identity`, `svc_order`... chỉ cấp quyền `EXECUTE` trên schema của mình); bật `Jwt:UseRsaSigning = true` (RS256/JWKS) và cấm khởi động ở Production nếu thiếu `ERP_JWT_SECRET` / `ERP_WEBHOOK_HMAC_SECRET`.

## P1 — Cải thiện Tính Toàn vẹn, Bảo mật và Ổn định (Tuần 3–6)
5. **Xử lý Outbox Inventory Mồ côi & Bù trừ Saga P2P/O2C (`RISK-TXN-002`, `RISK-TXN-003`):** Xây dựng `InventoryOutboxWorker` (hoặc gỡ bỏ ghi thừa), đảo thứ tự hoặc thêm bù trừ cho `CreateReceiptPoAsync` ↔ `PurchaseService`, lưu Saga State cho Order Reserve/Issue.
6. **Khắc phục 100% Exact COGS & Zero-Cost Stock (`RISK-DATA-001`):** Trả `AvgCost` trực tiếp trong phản hồi `POST /api/InventoryBalance/issue` để ghi nguyên tử vào `SalesOrderLines.UnitCostSnapshot`; rà soát bổ sung giá vốn cho 11 dòng tồn kho `AvgCost = 0`.
7. **Mã hóa Field-Level `UserMfaMethods.SecretBase32` & Vá Path Traversal Tải tệp (`RISK-SEC-004`):** Mã hóa AES-GCM bằng Data Protection / KMS cho TOTP secret; bổ sung `Path.GetFullPath` boundary check & kiểm tra `OrganizationId` trong `PlatformAppService.ResolveFileForDownloadAsync`.

## P2 — Chuẩn hóa Kiến trúc, Hiệu năng và Quản trị (Tháng 2–3)
8. **Chuyển Transport sang AMQP RabbitMQ chuẩn + Bật Meilisearch & Tối ưu Truy vấn Catalog (`RISK-PERF-001`):** Thay HTTP Event Bridge bằng AMQP consumer độc lập có DLX/DLQ; đồng bộ sản phẩm realtime sang Meilisearch để bỏ `LIKE '%...%'` trên 43k sản phẩm; dọn `dbo.sysdiagrams` và 10 SP legacy.
9. **Chuẩn hóa Migration Engine & Loại bỏ Cross-DB JOIN (`RISK-GOV-001`, `RISK-DATA-002`):** Đưa bảng lịch sử migration chuẩn (DbUp / Flyway / SchemaVersions) vào từng DB; bỏ trùng dòng manifest `03_MultiStore`; gỡ bỏ cross-DB JOIN trong `12_V6`; bỏ hardcode `EcosystemId` trong `OrderService`; đồng bộ tự động `iam.Organizations` → `inv.Organizations`.
10. **Data Retention, Archiving, Reconciliation Job & Hoàn thiện `ERP.QA` SQL Mode (`RISK-GOV-002`, `RISK-QA-001`):** Thiết lập job lưu trữ/purge định kỳ cho Outbox/Inbox/Audit, job đối soát chéo O2C/P2P hàng đêm, sửa tên bảng `cat.ProductAttributeMappings` trong `readonly_integrity_audit.sql` và hoàn thiện 7/7 SP trong `SqlQaStoredProcedureClient`.

## P3 — Tối ưu Nâng cao và Tự động hóa (Tháng 4+)
- Bật Dynamic Data Masking (DDM) cho PII, tích hợp Prometheus + Grafana SQL Exporter + Outbox Backlog Alerts, và tự động chạy Continuous Documentation Drift Check trong CI/CD.
