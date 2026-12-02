# Observability, Monitoring & Alerting — ERP ELITE

## 1. Hiện trạng (AS-IS)
- **Application Metrics:** `ERP.BuildingBlocks/Observability/ServiceMetricsMiddleware.cs` thu thập metrics HTTP cơ bản theo dịch vụ (tích hợp `UseErpMetrics(...)` tại `ApiGateway` và các service) + `CorrelationIdMiddleware` (`X-Correlation-Id`).
- **Database Monitoring & Alerting:** **CHƯA TRIỂN KHAI (`UNKNOWN / NOT CONFIGURED`)** — Không có Prometheus SQL Exporter, Extended Events, Query Store cấu hình tự động, hay cảnh báo Slack/PagerDuty/Email.

## 2. Danh mục Metrics & Ngưỡng Cảnh báo Đề xuất (`PROPOSED` TO-BE)
| Metric | Mục tiêu giám sát | Ngưỡng Warning / Critical (Đề xuất) |
|---|---|---|
| CPU / Memory SQL Server | Tài nguyên máy chủ DB | > 75% (Warn) / > 90% (Crit) trong 5 phút |
| Active Connections & Pool Wait | Connection Pool Exhaustion | > 70% Max Pool Size |
| Query Duration (p95 / Slow Queries) | `usp_Product_GetAll`, `usp_InventoryBalance_*` | p95 > 500ms / Slow query > 2s |
| Transaction Failures / Deadlocks | Xung đột khóa tồn kho & đơn hàng | Deadlock > 1/phút hoặc `THROW 50009` tăng đột biến |
| Blocking Chain Duration | Khóa giữ chỗ `UPDLOCK` kéo dài | Block > 5s |
| Disk Usage & DB File Growth | Đặc biệt ngưỡng 10GB SQL Express / dung lượng đĩa | > 75% (Warn) / > 85% (Crit) |
| Outbox Backlog & DeadLetter | `msg.OutboxMessages` (Order, Identity, Inventory) | `Pending` > 50 dòng hoặc tuổi > 2 phút; `DeadLetter` > 0 |
| Backup Status & Last Restore Drill | Đảm bảo khả năng phục hồi | Backup trễ > 24h hoặc failed |
