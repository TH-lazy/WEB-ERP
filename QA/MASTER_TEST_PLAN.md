# MASTER TEST PLAN — ERP ELITE V6.2 (RISK-BASED ENTERPRISE QA)

> **Phiên bản**: `1.0 (QA Audit Phase)`  
> **Ngày lập**: `2026-11-27`  
> **Đối tượng**: ERP ELITE V6.2 (10 Microservices .NET 8, 9 SQL Server DBs, 16-Port React 19 + Vite 8 + Handheld PWA)  
> **Nguyên tắc**: Kiểm thử dựa trên rủi ro (Risk-Based Testing), độc lập tuyệt đối, không sửa production source code trong giai đoạn Audit, không chạy destructive test trên DB chứa dữ liệu hiện có.

---

## 1. Phạm Vi Kiểm Thử (Test Scope)

### 1.1 Trong phạm vi (In-Scope — 18 loại hình kiểm thử)
1. **Unit Testing**: Quy tắc nghiệp vụ lõi, thuật toán tài chính, công thức tính giá, phân quyền, mã hóa/chữ ký.
2. **Integration Testing**: Tương tác liên dịch vụ (`Order ↔ Inventory ↔ Purchase ↔ CRM ↔ Accounting ↔ Platform`).
3. **API Testing**: Khám phá và kiểm thử toàn bộ `168` REST endpoints nghiệp vụ + `21` operational endpoints.
4. **Database Testing**: Kiểm thử toàn bộ `193` Stored Procedures, `13` TVPs, `1` Trigger, `1` RLS policy, transaction, locking, constraints.
5. **Contract Testing**: Đối chiếu khớp tên SP giữa C# Repositories ↔ SQL Server, route ApiGateway ↔ Controllers, schema request/response Frontend ↔ Backend.
6. **End-to-End (E2E) Testing**: Chuỗi nghiệp vụ khép kín trên 8 Storefronts, 8 Admin Portals, Handheld PWA.
7. **Security Testing**: OWASP API Top 10, AuthN/AuthZ, JWT, MFA, Session Revocation, BOLA/IDOR, Mass Assignment, File Upload, Webhook HMAC/Replay, Rate Limit, OWASP Headers.
8. **Multi-Tenant Isolation Testing**: Cô lập dữ liệu giữa 8 cửa hàng (`ECOSYSTEM_SSO` vs `ISOLATED`), JWT precedence, SQL RLS, Cache isolation.
9. **Concurrency Testing**: Overselling, Reserve/Release/Issue song song, Payment vs Cancel, Ship vs Cancel, Concurrent PO Receipt & MWAC, Stale RowVersion, Duplicate/Out-of-order events.
10. **Performance Testing**: Smoke, Baseline, Load, Stress, Spike, Soak (thu thập p50/p95/p99, throughput, error rate, SQL waits).
11. **Resilience & Chaos Testing**: Fault injection khi SQL Server, Redis, RabbitMQ, Meilisearch hoặc 1 Microservice gián đoạn.
12. **Business Logic Testing**: Order-to-Cash, Procure-to-Pay, Inventory, Transfer, Stocktaking, Approval, Partial Ship/Return, Split Payment, Refund, AR/AP, Loyalty Settlement, Subscription/Quota.
13. **Financial Reconciliation Testing**: Đối chiếu độc lập Giá bán, Chiết khấu, Proration, VAT, Tổng thanh toán, Hoàn tiền, Exact COGS, MWAC, AR/AP, GL TT200, Trial Balance, P&L.
14. **Visual Regression Testing**: Giao diện Responsive Desktop/Mobile/Tablet trên 8 Storefronts × 2 theme + 8 Admin Portals × 3 theme.
15. **PWA Offline Testing**: Service Worker caching, mất mạng/có mạng lại, hàng đợi kiểm đếm Handheld, đồng bộ Idempotent.
16. **Recovery Testing**: Restart worker giữa batch Outbox, khôi phục sau DB failover/restart, đối soát số giao dịch mất/trùng.
17. **Regression Testing**: Khóa chặt 10 lỗ hổng V6.1 (IAM) + 10 lỗ hổng V6.2 (System Hardening) + toàn bộ bug mới phát hiện.
18. **User Acceptance Testing (UAT)**: Kịch bản nghiệm thu theo 4 nhóm vai trò vận hành (`PURCHASE`, `MANAGE`, `REPORT`, `SALES`) và 2 nhóm khách hàng (`ECOSYSTEM_SSO`, `ISOLATED`).

### 1.2 Ngoài phạm vi giai đoạn hiện tại (Out-of-Scope / Environment-Blocked)
- Kết nối Sandbox thật của bên thứ ba (VNPay, MoMo, GHN, Hóa đơn điện tử chữ ký số Nghị định 123).
- Kiểm thử hạ tầng Cloud Kubernetes/Helm/TLS Production (chưa triển khai trong mã nguồn).
- **Destructive / Concurrency / Fault Injection trên Shared SQL Server** (cấm tuyệt đối theo Nguyên tắc 10–11; yêu cầu môi trường QA DB độc lập như Docker SQL Server hoặc instance `<ISOLATED_SQL_INSTANCE>` sau khi phê duyệt).

---

## 2. Phân Tích Rủi Ro & Thứ Tự Ưu Tiên (Risk-Based Prioritization)

| Hạng mục rủi ro | Xác suất | Tác động | Mức rủi ro | Thứ tự kiểm thử |
| :--- | :---: | :---: | :---: | :---: |
| **R1. Rò rỉ dữ liệu xuyên Tenant / Bypass phân quyền (BOLA/IDOR)** | Cao | Cực nghiêm trọng | **P0 — Critical** | **Wave 1 (Ưu tiên #1)** |
| **R2. Sai lệch tiền, thao túng giá client, sai VAT, hạch toán trùng GL** | Cao | Cực nghiêm trọng | **P0 — Critical** | **Wave 1 (Ưu tiên #1)** |
| **R3. Sai tồn kho, bán âm (Oversell), sai giá vốn (MWAC/Exact COGS)** | Cao | Cực nghiêm trọng | **P0 — Critical** | **Wave 1 (Ưu tiên #1)** |
| **R4. Mất sự kiện Outbox, trùng thanh toán/điểm Loyalty, lỗi giao dịch phân tán** | Cao | Nghiêm trọng | **P0 — Critical** | **Wave 2** |
| **R5. DoS hạ tầng (ApiGateway Chunked OOM, 16-Port URI Crash, Inventory Exhaustion)** | Cao | Nghiêm trọng | **P1 — High** | **Wave 2** |
| **R6. Lỗi chuỗi nghiệp vụ đa bước (Partial Ship/Return, Split Pay, PO Over-Receiving, Workflow SoD)** | Trung bình–Cao | Nghiêm trọng | **P1 — High** | **Wave 3** |
| **R7. Mất dữ liệu PWA Offline, sai luồng Formula POS UI→API** | Cao | Cao | **P1 — High** | **Wave 3** |
| **R8. Hiệu năng dưới tải cao, Resilience, Visual Regression 16 cổng** | Trung bình | Trung bình–Cao | **P2 — Medium** | **Wave 4 (Cần môi trường QA Full Stack)** |

---

## 3. Phân Loại Độc Lập Severity và Priority

### 3.1 Severity (Mức độ nghiêm trọng kỹ thuật/nghiệp vụ)
- **Blocker**: Chặn luồng nghiệp vụ trọng yếu, cho phép mua hàng 0đ/gian lận tài chính trực tiếp, nhân đôi doanh thu GL, crash toàn cụm dịch vụ, mất dữ liệu không thể phục hồi.
- **Critical**: Rò rỉ dữ liệu xuyên tenant, leo thang đặc quyền, bán âm tồn kho, vượt khóa bảo mật/replay, sai công nợ/giá vốn hệ thống, lỗ hổng Stored XSS/DoS.
- **Major**: Sai lệch logic nghiệp vụ có workaround, phân quyền quá rộng (dùng quyền `.view` để ghi), thiếu audit trail kho, lỗi trạng thái không thể phục hồi một nhánh.
- **Minor**: Lỗi cấu hình nhỏ, thiếu OWASP header trên static server, cache invalidation chậm, cột đặt tên sai chính tả (`LineNumte`).
- **Trivial**: Lệch số liệu tài liệu, lỗi trình bày nhỏ không ảnh hưởng chức năng.

### 3.2 Priority (Mức độ ưu tiên xử lý phát hành)
- **P0 (Fix Immediately — Release Blocker)**: Phải khắc phục và có regression test PASS trước mọi quyết định Go-Live.
- **P1 (Fix Before Production)**: Phải khắc phục trước giai đoạn Staging/UAT cuối cùng.
- **P2 (Fix in Next Hardening Sprint)**: Xử lý trước khi mở rộng quy mô đa replica/enterprise.
- **P3 (Backlog)**: Cải tiến chất lượng mã nguồn & tài liệu.

---

## 4. Yêu Cầu Môi Trường Kiểm Thử (Environment Baseline & Provisioning Plan)

| Môi trường | Cấu hình yêu cầu | Hiện trạng (2026-11-27) | Hành động cần phê duyệt |
| :--- | :--- | :--- | :--- |
| **Env-A (Safe Audit Local)** | .NET 8 SDK, Node 26, Read-Only Shared SQL Server, Stateless `ApiGateway :5199`, Static `WEB/dist :5001–6008` | **Sẵn sàng — Đã thực thi** | Không cần (Zero DB writes) |
| **Env-B (Isolated QA Full-Stack)** | SQL Server độc lập (`<ISOLATED_SQL_INSTANCE>` hoặc Docker `mssql:2022`), Redis 7, RabbitMQ 3, Meilisearch 1.11, 10 Backend Services, 16 Web Ports | **Chưa cấp phát** (Docker Daemon stopped, Redis/RMQ/Meili offline) | Cần phê duyệt bật Docker Desktop hoặc triển khai 9 DB test `QA_*` lên `<ISOLATED_SQL_INSTANCE>` |
| **Env-C (Load & Chaos Lab)** | Env-B + `k6` CLI + Prometheus/Grafana + Playwright Chromium package | **Chưa cài đặt** (`k6` & local `playwright` thiếu) | Cài `k6`, cài `playwright` + Chromium trong thư mục QA |

---

## 5. Tiêu Chí Đầu Vào & Đầu Ra (Entry / Exit Criteria)

### Entry Criteria (đã kiểm tra)
- Solution `API/ERP_ELITE.sln` build sạch Release (`0 Error, 0 Warning`) — **MET**.
- Frontend `WEB/` pass `npm run lint` và có bản build `WEB/dist` — **MET**.
- `deploy.manifest.json` và `SQL/` đầy đủ để kiểm kê — **MET**.
- Môi trường QA độc lập cho destructive/concurrency/load test — **NOT MET (Env-B/C Blocked)**.

### Exit Criteria cho kết luận **GO Production**
1. **0** lỗi `Blocker` và **0** lỗi `Critical` còn mở.
2. **100%** các lỗi tài chính (Giá bán, VAT, Exact COGS, MWAC, Split Payment, GL TT200) và lỗi Multi-Tenant Isolation được sửa và có Automated Regression Test PASS trên môi trường thật.
3. **100%** Stored Procedures trọng yếu được kiểm thử trên Isolated QA DB (bao gồm Concurrency & Deadlock test).
4. **100%** luồng E2E trên 8 Storefronts, 8 Admin Portals và Handheld PWA Offline Sync thật được thực thi bằng Playwright với bằng chứng UI + DB.
5. Hoàn tất k6 Load/Oversell/Resilience test và có báo cáo baseline được Product Owner/Architect ký duyệt ngưỡng SLA.
