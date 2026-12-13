# Architecture & Service Scorecard — ERP ELITE

## 1. Công thức & Minh bạch Đánh giá
- **Công thức:** `Overall Score = SUM(Weight_i * MaturityScore_i) / SUM(Weight_i)  (Scale 0.00 - 5.00)`
- **Điểm tổng hợp:** **`3.01 / 5.00`**
- **Tỷ lệ trọng số có bằng chứng xác minh trực tiếp (`VERIFIED_RUNTIME` / `VERIFIED_SOURCE`):** **`90%`** (`10%` còn lại là `INFERRED` từ Static Analysis cho Performance).
- **Giới hạn đánh giá (UNKNOWN / NOT_APPLICABLE — không chấm 0 điểm):**
  - Production Execution Plans / DMV Query Wait Stats (UNKNOWN — môi trường local không có tải production)
  - Production Backup Retention & Offsite DR RPO/RTO SLA (UNKNOWN — chưa tồn tại cấu hình backup thực tế)
  - Database Sharding & Read Replica Lag Metrics (NOT_APPLICABLE — kiến trúc hiện tại đơn instance SQL Server)

## 2. Architecture Scorecard (10 Nhóm Tiêu chí)

| Nhóm đánh giá | Trọng số | Điểm (0–5) | Điểm quy đổi | Trạng thái Bằng chứng | Luận cứ Xác minh |
| --- | --- | --- | --- | --- | --- |
| Database Design | 15% | 3.8 / 5.0 | 0.570 | VERIFIED_RUNTIME | Database-per-Service tách bạch 9+1 DB, 100% bảng có PK, chuẩn hóa 3NF tốt kết hợp snapshot, 100% Stored Procedures & TVP; trừ điểm do 2 bảng SSMS sysdiagrams và vài cột thiếu audit/soft-delete thống nhất. |
| Data Integrity | 15% | 3.7 / 5.0 | 0.555 | VERIFIED_RUNTIME | 127 FK + 35 CHECK + 39 UNIQUE + TT200 double-entry 0 lệch + 0 broken balance invariants; trừ điểm do 13/13 dòng đơn hàng thiếu UnitCostSnapshot và 11 dòng tồn kho AvgCost=0. |
| Service Isolation & Ownership | 15% | 3.6 / 5.0 | 0.540 | VERIFIED_SOURCE | Ranh giới sở hữu rõ ràng 1 DB / 1 Service, không có FK xuyên DB trong runtime app; trừ điểm do 12_V6 migration có cross-DB JOIN và inv.Organizations replica không có cơ chế đồng bộ tự động. |
| Security | 10% | 2.5 / 5.0 | 0.250 | VERIFIED_RUNTIME | Điểm mạnh: PBKDF2 100k, Refresh Rotation Reuse Detection, Immutable Audit Trigger, Gateway chặn /events. Trừ điểm nặng: không có least-privilege DB login (dùng sa ở compose), MFA SecretBase32 plaintext, hardcoded fallback secrets, UseRsaSigning=false, thiếu path traversal check tải file. |
| Multi-Tenancy | 10% | 2.2 / 5.0 | 0.220 | VERIFIED_RUNTIME | Có OrganizationId rộng rãi và TenantContextMiddleware ưu tiên JWT cho Staff; NHƯNG SQL RLS chỉ phủ 1/137 bảng (cat.Products), cấu hình Fail-Open (lộ 43,235 dòng khi NULL context), 0/10 service gọi sp_set_session_context và thiếu BLOCK PREDICATE. |
| Data Integration & Consistency | 10% | 2.3 / 5.0 | 0.230 | VERIFIED_SOURCE | Đã xây dựng bảng Outbox/Inbox và IdempotencyKey; NHƯNG Outbox enqueue ngoài transaction SQL, OutboxRelayWorker nuốt lỗi HTTP vẫn mark Processed, InventoryDb có 19 Outbox mồ côi không có worker, Redis & RabbitMQ chưa nối thật. |
| Performance | 10% | 2.8 / 5.0 | 0.280 | INFERRED (Static Analysis + Catalog Sizes) | Có 253 indexes, TVP set-based, QueryMultipleAsync giảm roundtrip; NHƯNG tìm kiếm catalog dùng LIKE '%...%' kèm 3 OUTER APPLY (Meilisearch tắt), SQL Express giới hạn 10GB/1GB RAM, chưa có execution plan / workload stats chính thức. |
| Migration & Operations | 5% | 1.8 / 5.0 | 0.090 | VERIFIED_RUNTIME | Script SQL rerunnable tốt qua deploy.manifest.json; NHƯNG Recovery Model=SIMPLE trên toàn bộ 9 DB, chưa có backup/restore tự động hay PITR, phát hiện drift 13_V6 với .deploy-state.json và lệch bản SQL 2019 vs 2022. |
| Data Governance | 5% | 2.0 / 5.0 | 0.100 | VERIFIED_SOURCE | Có quy chuẩn kỹ thuật dự án và CI chặn inline T-SQL/SA password; NHƯNG thiếu chính sách Data Retention/Archiving, thiếu Data Classification & PII masking chính thức, thiếu reconciliation job xuyên service. |
| Testing & Documentation | 5% | 3.5 / 5.0 | 0.175 | VERIFIED_SOURCE | Có nền tảng ERP.QA chuyên biệt, ERP.UnitTests, ERP.QaAuditTests và readonly_integrity_audit.sql; trừ điểm do SqlQaStoredProcedureClient mới bọc 2/7 SP và audit script drift tên bảng ProductAttributeValues. |


## 3. Service Scorecard

| Service (Database) | Điểm ước lượng (0–5) | Nhận định Chính |
| --- | --- | --- |
| IdentityService (`Shop_IdentityDb`) | 3.5 | PBKDF2 100k, Rotation Reuse 50008, Immutable Trigger; trừ điểm MFA plaintext, thiếu Redis chia sẻ & 5 SP legacy. |
| SettingsService (`Shop_SettingsDb`) | 3.4 | Kế thừa 5 tầng rõ ràng, kiểm tra override tại SP; trừ điểm cache cục bộ IMemoryCache & thiếu RLS. |
| ProductService (`Shop_CatalogDb`) | 3.0 | Mô hình sản phẩm/biến thể/BFS/Formula mạnh; trừ điểm Fail-Open RLS (43k dòng), LIKE '%...%' scan, SSMS sysdiagrams & Meilisearch tắt. |
| InventoryService (`Shop_InventoryDb`) | 3.2 | 0 lỗi bất biến trên 55k dòng, UPDLOCK, TVP, Serial/FEFO; trừ điểm 19 Outbox mồ côi, 11 dòng AvgCost=0, PO sync thiếu bù trừ, sysdiagrams. |
| OrderService (`Shop_OrderDb`) | 2.8 | IdempotencyKey, Proration, RowVersion 50009, HMAC Webhook tốt; trừ điểm Outbox non-atomic, OutboxRelay nuốt lỗi HTTP, 13/13 thiếu Exact COGS, Webhook OrgId=Empty. |
| PurchaseService (`Shop_PurchaseDb`) | 3.4 | Chống Over-Receiving & tự mở AP Debt nguyên tử; trừ điểm thiếu RLS, thiếu bù trừ nếu InventoryDb fail sau record-receipt. |
| CrmService (`Shop_CrmDb`) | 3.3 | Inbox Idempotency tốt cho Loyalty Earn/Clawback & AR; trừ điểm PII không mã hóa/masking & khớp khách bằng chuỗi mở. |
| PlatformService (`Shop_PlatformDb`) | 3.3 | Inbox idempotent, Soft Delete file, SHA-256; trừ điểm thiếu path traversal check khi download & file lưu local disk. |
| AccountingService (`Shop_AccountingDb`) | 3.8 | Sổ cái kép TT200 0 lỗi cân đối, Inbox idempotent; trừ điểm phụ thuộc HTTP Event Bridge dễ mất sự kiện từ OrderService. |
| ERP.QA (`Shop_QaDb` / JsonFile) | 3.5 | Thiết kế cô lập tuyệt vời, Immutable Audit Trigger, UPDLOCK/READPAST; trừ điểm SqlQaStoredProcedureClient mới bọc 2/7 SP & audit script drift. |
| ApiGateway (Stateless) | 3.8 | Chặn /events 403, OWASP headers, Rate Limit, 15MB cap; trừ điểm Rate Limit in-memory & CORS hardcoded localhost. |
