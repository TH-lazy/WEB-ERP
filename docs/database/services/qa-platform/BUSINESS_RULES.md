# ERP.QA (Api + Worker) — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-QA-001 | QA Immutable Audit, Concurrent Lease Lock, Flaky Detection & Defect Deduplication | aud.AuditLogs bất biến qua Trigger INSTEAD OF; Worker khóa Job bằng UPDLOCK, READPAST, ROWLOCK; tự phát hiện test flaky khi retry PASS sau FAIL; chống trùng Defect theo Fingerprint. | QA Worker Execution & Audit Write | QA/sql/migrations/01 & procedures/02 + JsonFileQaRepository | Database Trigger + SP (SQL) / Application (JsonFile) | aud.AuditLogs, qae.ExecutionJobs, qae.TestResults, qad.Defects | Đảm bảo toàn vẹn bằng chứng kiểm thử và chống mất lịch sử FAIL | TEST-QA-001 | QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L314-L322; 02_Shop_QaDb_StoredProcedures.sql:L88-L206 |


## 17. State Machine

```mermaid
stateDiagram-v2
    [*] --> CREATED
    CREATED --> QUEUED : Enqueue
    QUEUED --> PREPARING : Worker Lease
    PREPARING --> RUNNING : Execute
    RUNNING --> FINALIZING : Aggregate
    FINALIZING --> COMPLETED
    RUNNING --> TIMED_OUT
    RUNNING --> INFRASTRUCTURE_ERROR
```
