# ERP.QA (Api + Worker) — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** `QaProbe`.
- **Số HTTP Endpoints công bố:** 0 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** SQL Polling Job Queue (qae.ExecutionJobs) / JsonFile polling; Zero coupling with ERP RabbitMQ
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 5/15 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
