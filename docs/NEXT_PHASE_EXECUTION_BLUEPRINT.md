# Bản Thiết Kế Giai Đoạn Tiếp Theo (V5.2 → V5.3 Roadmap) & Phương Án Thực Thi — ERP ELITE

> **Phiên bản**: `2.6` | **Ngày cập nhật**: `2026-11-26`  
> **Trạng thái hiện hành**: **V5.1 Production-Ready (Tài liệu V2.0)** — Đã hoàn tất 100% V1 → V4 và **Phase V5.1** (Inbox Idempotent Event Consumers `OrderPaid` / `OrderReturned` + Loyalty Clawback, Exact COGS `UnitCostSnapshot`, Công nợ Phải trả NCC `pur.SupplierDebts` + UI tab AP, Catalog Snapshot & Meilisearch Sync Endpoint, SQL Server RLS `sec.TenantSecurityPolicy` trên `cat.Products`, 40/40 xUnit Tests Pass, 0 Inline T-SQL).

Tài liệu này **đã loại bỏ toàn bộ các hạng mục V1 → V5.1 đã hoàn tất** (xem đặc tả hiện trạng V2.0 tại [PROJECT_DOCUMENTATION.md](PROJECT_DOCUMENTATION.md) và [ERP_ELITE_Tai_Lieu_Phan_Tich_Nghiep_Vu_BA.docx](ERP_ELITE_Tai_Lieu_Phan_Tich_Nghiep_Vu_BA.docx)), chỉ giữ lại **2 giai đoạn cuối (V5.2 & V5.3)** thực sự còn cần triển khai.

---

## 1. Tổng quan Mục tiêu 2 Giai đoạn Cuối (V5.2 → V5.3)

```mermaid
flowchart LR
    V51["Hiện trạng V5.1 Đã hoàn tất\nInbox Consumers · Exact COGS · Supplier AP · SQL RLS · 40 Tests"] --> V52["Phase V5.2 (Sprint 8)\nVisual QA 16 Ports · Playwright E2E · k6 100 VU · Full RLS & Broker Fan-out"]
    V52 --> V53["Phase V5.3 (Sprint 9)\nSandbox VNPay/GHN/HĐĐT · Subdomain Nginx/TLS · Grafana/OTel · K8s · Mobile PWA"]
```

---

## 2. Thiết kế Chi tiết 2 Phase Còn lại

### Phase V5.2 (Sprint 8) — Kiểm thử Trực quan, E2E Browser, k6 Benchmark & Broker Fan-out
1. **Kiểm thử Trực quan & UX (Visual QA Matrix)**:
   - Xác minh hiển thị trên cả **16 cổng** (`:5001..:5008` & `:6001..:6008`), 3 theme Admin (`slate`/`light`/`carbon`) × 2 theme Storefront (`light`/`dark`), responsive mobile `< 1024px`, và mẫu in A4 Hóa đơn GTGT / Vận đơn.
   - Xác minh hành vi bật/tắt từng Feature Flag (`feature.pos_barcode`, `feature.loyalty_points`, `feature.electronic_warranty`, `feature.maintenance_banner`).
2. **Kiểm thử Tự động E2E & Load Testing**:
   - Đưa [tests/e2e/multi-store.spec.mjs](../tests/e2e/multi-store.spec.mjs) vào CI và mở rộng Playwright browser E2E kiểm thử trọn luồng mua hàng → thanh toán (tự cộng điểm) → xuất kho (Exact COGS) → trả hàng (Restock + Loyalty Clawback).
   - Chạy thực tế [tests/load/k6-oversell-test.js](../tests/load/k6-oversell-test.js) với 50–100 VU tranh mua cùng 1 SKU tồn ít (`QtyOnHand = 5`), xác nhận `0 overselling`, đo `p95 < 300ms` và kiểm chứng Rate Limiting (`429`).
3. **Mở rộng Broker Fan-out & Full-Cluster SQL RLS**:
   - Bổ sung RabbitMQ Consumer lắng nghe `RolePermissionsChanged` xóa cache `iam:perm:{userId}` đa node và Outbox Worker nền trên `ProductService` tự gọi `/api/InventoryBalance/catalog-sync` + Meilisearch.
   - Mở rộng SQL Server RLS (`sec.TenantSecurityPolicy`) sang `Shop_InventoryDb` và `Shop_OrderDb` kèm thiết lập `SESSION_CONTEXT` tự động trong `DbConnectionFactory`.

---

### Phase V5.3 (Sprint 9) — Tích hợp Đối tác Bên thứ 3 & Hạ tầng Production (Cloud / K8s)
1. **Tích hợp Sandbox Hệ sinh thái Việt Nam**:
   - **Thanh toán**: VNPay / MoMo / VietQR sandbox gửi IPN kèm chữ ký `X-Webhook-Signature` (HMAC-SHA256 thật).
   - **Vận chuyển**: GHN / GHTK / ViettelPost tạo vận đơn & nhận webhook cập nhật `ShipmentStatus` + đối soát COD.
   - **Hóa đơn điện tử**: Kết nối API MISA meInvoice / VNPT / Viettel S-Invoice xuất hóa đơn XML có mã cơ quan thuế.
2. **Hạ tầng Cloud / Kubernetes & Giám sát**:
   - Chuyển cấu hình 16 cổng sang **Domain/Subdomain Routing** (`mobile.elite.vn`, `admin.mobile.elite.vn`, `pc.elite.vn`...) qua Nginx Ingress / Cloudflare kèm HTTPS/TLS.
   - Kết nối `/metrics` vào **Prometheus + Grafana**, triển khai **OpenTelemetry + Seq/ELK** truy vết theo `X-Correlation-Id`.
   - Đóng gói **Kubernetes Manifests / Helm Chart** (`livenessProbe`, `readinessProbe`, HPA auto-scaling, Vault/External Secrets).
   - Xây dựng **Mobile PWA Handheld** cho thủ kho quét Barcode/QR nhập-xuất IMEI/Serial và kiểm kê trực tiếp trên điện thoại.

---

## 3. Kế hoạch Thực hiện theo Sprint (Còn lại)

| Sprint | Phase | Mục tiêu chính | Tiêu chí Nghiệm thu (Acceptance Criteria) |
| :---: | :---: | :--- | :--- |
| **Sprint 8** | **V5.2** | Visual QA 16 cổng + Playwright E2E + k6 Load Test Benchmark + Broker Fan-out & Full-Cluster RLS. | - 0 lỗi layout trên desktop/mobile & in A4.<br>- k6 100 VU: `0 overselling`, `p95 < 300ms`.<br>- Đổi quyền tự xóa cache đa node `< 2s`; RLS phủ trọn Catalog/Inventory/Order. |
| **Sprint 9** | **V5.3** | Sandbox Thanh toán/Vận chuyển/HĐĐT + Subdomain Nginx/TLS + Prometheus/Grafana + K8s Helm + Mobile Handheld PWA. | - Thanh toán VietQR/VNPay sandbox tự động cập nhật `PAID` qua HMAC webhook.<br>- Dashboard Grafana hiển thị RPS/latency/error rate của cả 8 service.<br>- Deploy được lên cluster K8s cục bộ (kind/k3s). |
