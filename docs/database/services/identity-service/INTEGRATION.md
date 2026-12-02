# IdentityService — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
| Ref ID | Source | Source Entity | Field | Target | Target Entity | Sync Method | Consistency | Failure Handling |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REL-XSVC-001 | ProductService | cat.Products / cat.Categories / cat.Brands | OrganizationId | IdentityService | iam.Organizations | Logical Reference | Eventual / Static Seed | Không có FK; nếu Org bị vô hiệu hóa dữ liệu catalog vẫn tồn tại |
| REL-XSVC-002 | InventoryService | inv.InventoryBalances / inv.InventoryDocuments / inv.Warehouses | OrganizationId | IdentityService | iam.Organizations | Local Replica (Seed only) | Eventual (No live sync) | Không có sự kiện đồng bộ khi Identity tạo Organization mới -> rủi ro FK miss tại InventoryDb |
| REL-XSVC-004 | OrderService | ord.SalesOrders | OrganizationId | IdentityService | iam.Organizations | Logical Reference | Eventual | Webhook IPN hiện enqueue OrderPaid với organizationId = Guid.Empty (PaymentAppService.cs:L209) |
| REL-XSVC-012 | PurchaseService | pur.Suppliers / pur.PurchaseOrders / pur.SupplierDebts | OrganizationId | IdentityService | iam.Organizations | Logical Reference | Eventual | Không có FK vật lý xuyên DB |
| REL-XSVC-013 | CrmService | crm.EcosystemLoyaltyWallets / EcosystemLoyaltyLedger | EcosystemId, SourceOrganizationId | IdentityService | iam.Ecosystems / iam.Organizations | Logical Reference | Eventual | Hardcode EcosystemId trong PaymentAppService.cs:L148 và OrderAppService.cs:L386 gây sai lệch nếu có nhiều Ecosystem |
| REL-XSVC-014 | SettingsService | cfg.TenantSettings / cfg.BranchSettings / cfg.TenantFeatures / cfg.UserSettings | OrganizationId, BranchCode, UserId | IdentityService | iam.Organizations / iam.Users | Logical Reference | Eventual | Cache cfg:eff TTL 3 phút cục bộ IMemoryCache |
| REL-XSVC-015 | PlatformService | sub.TenantSubscriptions / ntf.Notifications / fil.StoredFiles / wf.ApprovalRequests | OrganizationId, ReferenceId, ReferenceNo | IdentityService / All ERP Services | iam.Organizations / Business Documents | Logical Reference | Eventual | Không kiểm tra tồn tại chứng từ gốc ở service nguồn |
| REL-XSVC-016 | AccountingService | acc.JournalEntries | OrganizationId, ReferenceNo | IdentityService / OrderService | iam.Organizations / ord.SalesOrders | Async Event Bridge + Logical Ref | Eventual | Chưa có cơ chế đối soát tự động (Reconciliation job) giữa OrderDb và AccountingDb |
| REL-XSVC-017 | IdentityService | msg.OutboxMessages (UserSessionRevoked, RolePermissionsChanged) | UserId, SessionId | All 8 Downstream Services | PermissionAuthorizationHandler (HybridCache) | Broken Distributed Cache (IMemoryCache only!) | Inconsistent (up to 15m lag) | Các service khác KHÔNG kết nối Redis chung -> thu hồi phiên / đổi quyền KHÔNG có hiệu lực tức thời ở Order/Inventory/Accounting! |


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** None (Không gọi HTTP outbound sang service khác).
- **Số HTTP Endpoints công bố:** 37 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** Producer: msg.OutboxMessages (RolePermissionsChanged, UserSessionRevoked) via RabbitMqEventPublisher (Management HTTP API, default disabled)
| Event ID | Event Name | Producer | Consumers | Transport | Idempotency |
| --- | --- | --- | --- | --- | --- |
| EVT-IAM-001 | UserSessionRevoked | IdentityService (SP thu hồi phiên -> Shop_IdentityDb.msg.OutboxMessages -> IdentityOutboxWorker) | IdentityService local HybridCache (iam:revoked_sid:{sid}, TTL 30m) + RabbitMQ amq.topic (KHÔNG có consumer ở 8 service còn lại!) | RabbitMQ exchange amq.topic routingKey='UserSessionRevoked' | Cache SET idempotent (iam:revoked_sid:{sid}) |
| EVT-IAM-002 | RolePermissionsChanged | IdentityService (SP đổi vai trò/quyền -> Shop_IdentityDb.msg.OutboxMessages -> IdentityOutboxWorker) | IdentityService local HybridCache (Remove iam:perm:{userId:N}) + RabbitMQ amq.topic (KHÔNG có consumer ở 8 service còn lại!) | RabbitMQ exchange amq.topic routingKey='RolePermissionsChanged' | Cache DELETE idempotent |


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 2/31 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
