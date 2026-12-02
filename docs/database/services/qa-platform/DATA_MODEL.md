# ERP.QA (Api + Worker) — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Enterprise QA Orchestration, Test Management, Execution Queue, Defect Tracking, Evidence & Quality Gates
- **Aggregate Roots chính:** `qat.TestCases`, `qae.TestRuns`, `qad.Defects`.
- Toàn bộ thực thể thuộc miền `ERP.QA (Api + Worker)` được cô lập hoàn toàn trong `Shop_QaDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **8** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (7):** `qat.usp_TestCase_Create`, `qae.usp_TestRun_Enqueue`, `qae.usp_Job_AcquireNext`, `qae.usp_TestResult_Record`, `qad.usp_Defect_CreateOrDeduplicate`, `aud.usp_AuditLog_Write`, `qar.usp_Dashboard_GetSummary`
  - **Table-Valued Parameters (0):** None
  - **Views (0):** None
  - **Functions (0):** None
  - **Triggers (1):** `aud.TR_AUD_AuditLogs_Immutable ON AuditLogs`

## 19. Master Data
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 20. Reference Data
| Table | Mô tả nghiệp vụ | Soft Delete / Active | Approx Rows |
| --- | --- | --- | --- |
| qac.ServiceCatalog | Bảng dữ liệu nghiệp vụ qac.ServiceCatalog thuộc ERP.QA (Api + Worker) (Shop_QaDb). | IsActive Flag (Logical Deactivation) | - |
