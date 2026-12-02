# SettingsService — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
| Ref ID | Source | Source Entity | Field | Target | Target Entity | Sync Method | Consistency | Failure Handling |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REL-XSVC-014 | SettingsService | cfg.TenantSettings / cfg.BranchSettings / cfg.TenantFeatures / cfg.UserSettings | OrganizationId, BranchCode, UserId | IdentityService | iam.Organizations / iam.Users | Logical Reference | Eventual | Cache cfg:eff TTL 3 phút cục bộ IMemoryCache |


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** None (Không gọi HTTP outbound sang service khác).
- **Số HTTP Endpoints công bố:** 13 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** None (Synchronous HTTP API only)
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 0/10 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
