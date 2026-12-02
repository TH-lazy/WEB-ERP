# Data Synchronization Architecture — ERP ELITE

| Cơ chế đồng bộ | Áp dụng thực tế trong ERP ELITE (AS-IS) | Đánh giá độ tin cậy |
|---|---|---|
| **Synchronous HTTP API** | `OrderService → InventoryService` (`/reserve`, `/release`, `/issue`, `/restock`, `/avg-cost`); `InventoryService → PurchaseService` (`/record-receipt`) | Cao về độ trễ thấp, nhưng dễ gặp Partial Failure khi mạng/service lỗi giữa chừng |
| **HTTP Event Bridge (Outbox → Inbox)** | `OrderService.OutboxRelayWorker` (15s) đẩy `OrderPaid`/`OrderReturned` qua HTTP POST sang CRM, Accounting, Platform | **RỦI RO CAO (`RISK-TXN-001`)** do lỗi HTTP bị nuốt nhưng Outbox vẫn đánh dấu `Processed` |
| **Message Broker (RabbitMQ)** | `RabbitMqEventPublisher` dùng Management HTTP API, mặc định `Enabled=false`, **0 AMQP Consumer** | Chưa vận hành thực tế |
| **Local Snapshot / Replica** | `inv.CatalogVariantSnapshots` (74,294 dòng), `inv.Organizations` (11 dòng) | Thiếu đồng bộ tự động khi Master Data thay đổi |
| **Search Index Sync (Meilisearch)** | `ProductService.MeilisearchSyncService` (batch push thủ công, mặc định `DRY_RUN`) | Tắt mặc định |
| **Distributed Cache Sync (Redis)** | `HybridCacheService` dự kiến dùng Redis nhưng **CHƯA nối DI** (`IMemoryCache` only) | **Đứt gãy đồng bộ thu hồi phiên (`RISK-SEC-002`)** |
| **Cross-DB SQL Query** | Không dùng ở runtime C#; có 1 trường hợp trong migration `12_V6_Strict_Tenant_Industry_Isolation.sql` | Cần loại bỏ để sẵn sàng tách máy chủ DB |
| **gRPC / CDC / ETL Warehouse** | **Not Applicable (AS-IS)** — Chưa triển khai (chỉ có Python scraper ETL cho catalog seed) | N/A |
