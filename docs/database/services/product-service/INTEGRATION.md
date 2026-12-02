# ProductService — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
| Ref ID | Source | Source Entity | Field | Target | Target Entity | Sync Method | Consistency | Failure Handling |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REL-XSVC-001 | ProductService | cat.Products / cat.Categories / cat.Brands | OrganizationId | IdentityService | iam.Organizations | Logical Reference | Eventual / Static Seed | Không có FK; nếu Org bị vô hiệu hóa dữ liệu catalog vẫn tồn tại |
| REL-XSVC-003 | InventoryService | inv.InventoryBalances / inv.CatalogVariantSnapshots | VariantRef / ProductRef | ProductService | cat.ProductVariants / cat.Products | Snapshot / Manual API Sync + Seed | Eventual (Manual/Seed) | Nếu Product đổi tên/SKU ở CatalogDb không tự đồng bộ sang InventoryDb (chưa có Catalog Outbox) |
| REL-XSVC-011 | PurchaseService | pur.PurchaseOrderLines | VariantRef, ProductRef | ProductService | cat.ProductVariants / cat.Products | Logical Reference + Snapshot | Eventual | Không phát hiện VariantRef không tồn tại ở tầng DB |
| REL-XSVC-018 | ProductService | cat.Products / cat.ProductVariants | ProductId, SKU, Price | Meilisearch (Non-Relational) | Index: products | Batch Push Sync | Eventual (Manual) | Tắt mặc định (Meilisearch:Enabled=false); không tự sync khi CRUD sản phẩm |


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** None (Không gọi HTTP outbound sang service khác).
- **Số HTTP Endpoints công bố:** 28 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** None (No Outbox/Inbox table in Shop_CatalogDb; sync to InventoryService via manual/API Snapshot Upsert or SQL seed)
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 0/17 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
