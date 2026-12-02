# ERP.QA (Api + Worker) — 18. Data Lifecycle (`Shop_QaDb`)

- **Luồng vòng đời chuẩn:** `Created → Active → Inactive (IsActive=0 / Status) → Archived (CHƯA TRIỂN KHAI) → Purged (CHƯA TRIỂN KHAI)`.
- **Hiện trạng xóa dữ liệu:** Không dùng cờ `IsDeleted`; các thực thể danh mục dùng vô hiệu hóa mềm `IsActive = 0`, chứng từ tài chính/audit giữ vĩnh viễn theo nguyên tắc bất biến.

| Table | Soft Delete / Deactivation | Audit Fields | Read/Write Pattern | Retention Policy |
| --- | --- | --- | --- | --- |
| qac.DiscoverySnapshots | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qac.ServiceCatalog | IsActive Flag (Logical Deactivation) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qat.Requirements | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qat.Environments | None (Append-only or Hard/Status-based) | UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qat.TestCases | None (Append-only or Hard/Status-based) | CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qat.TestCaseVersions | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qat.TestSuites | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qat.TestSuiteCases | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qae.TestRuns | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qae.ExecutionJobs | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qae.TestResults | None (Append-only or Hard/Status-based) | RecordedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qad.Defects | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qaf.EvidenceFiles | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| qag.QualityGateResults | None (Append-only or Hard/Status-based) | EvaluatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| aud.AuditLogs | None (Append-only or Hard/Status-based) | OccurredAtUtc | Append-Only (Immutable Trigger) | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
