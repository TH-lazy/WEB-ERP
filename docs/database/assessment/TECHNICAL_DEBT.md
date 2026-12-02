# Technical Debt Register — ERP ELITE

> Tổng cộng **8 hạng mục nợ kỹ thuật** cần xử lý theo lộ trình.

| Debt ID | Service | Database / Tech | Mô tả Nợ kỹ thuật | Priority | Hướng khắc phục đề xuất (PROPOSED) |
| --- | --- | --- | --- | --- | --- |
| TD-001 | OrderService | Shop_OrderDb | Dual-write không nguyên tử giữa giao dịch Payment/Return và msg.OutboxMessages | High | Chuyển lệnh INSERT msg.OutboxMessages vào bên trong cùng transaction của SP ord.usp_Payment_Record và ord.usp_SalesReturn_Create. |
| TD-002 | ERP.BuildingBlocks + All Services | Redis 7 | HybridCacheService thiếu tích hợp StackExchangeRedis dù docker-compose đã khai báo Redis | High | Đăng ký AddStackExchangeRedisCache có điều kiện cấu hình cho toàn bộ 9 services để chia sẻ revocation & permission snapshot. |
| TD-003 | All 9 Services | SQL Server RLS | Thiếu DbConnection interceptor gọi sp_set_session_context('OrganizationId', ...) | High | Tạo TenantAwareSqlConnectionFactory trong ERP.BuildingBlocks thiết lập SESSION_CONTEXT trước mọi truy vấn và đổi RLS sang Fail-Closed + BLOCK PREDICATE. |
| TD-004 | InventoryService | Shop_InventoryDb | Chưa có OutboxRelayWorker cho Shop_InventoryDb.msg.OutboxMessages (19 Pending rows) | Medium | Thêm InventoryOutboxWorker hoặc loại bỏ ghi thừa nếu không có consumer, kèm cơ chế purge/archive Outbox. |
| TD-005 | Shop_CatalogDb & Shop_InventoryDb | Schema Cleanliness | Tồn tại SSMS dbo.sysdiagrams (2 bảng), 14 SP diagram và 10 SP legacy không còn được C# gọi | Low | Dọn dẹp đối tượng SSMS và đánh dấu/loại bỏ SP legacy sau khi rà soát không còn script phụ thuộc. |
| TD-006 | ERP.BuildingBlocks / RabbitMQ | Messaging Transport | RabbitMqEventPublisher gọi Management HTTP API thay vì AMQP client và thiếu AMQP Consumers | Medium | Chuyển sang AMQP client chuẩn (RabbitMQ.Client / MassTransit) kèm Dead-Letter Exchange và consumer độc lập theo từng service. |
| TD-007 | SQL Migration Scripts | 12_V6 & deploy.manifest.json | Cross-DB JOIN trong 12_V6_Strict_Tenant_Industry_Isolation.sql và trùng mục 03_MultiStore trong manifest | Medium | Tách script dọn dữ liệu theo từng DB độc lập và khử trùng lặp trong deploy.manifest.json; đồng bộ lại .deploy-state.json. |
| TD-008 | OrderService / ProductService | Cogs & Search | Chụp UnitCostSnapshot best-effort (13/13 NULL) và Meilisearch tắt mặc định | Medium | Trả AvgCost trực tiếp trong response của API /issue để lưu đồng bộ vào SalesOrderLines; bật đồng bộ Meilisearch theo sự kiện CRUD. |
