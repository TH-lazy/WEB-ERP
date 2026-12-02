# ERP.QA (Api + Worker) — Service & Database Overview (`SVC-QA-PLATFORM`)

## 1. Service Overview
- **Service ID:** `SVC-QA-PLATFORM` | **Tên Service:** `ERP.QA (Api + Worker)` | **Port:** `:5200`
- **Project Path:** `QA/src/ERP.QA.Api/ERP.QA.Api.csproj; QA/src/ERP.QA.Worker/ERP.QA.Worker.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper / JsonFileQaRepository (default) & SqlQaStoredProcedureClient (Shop_QaDb)
- **Background Workers:** ERP.QA.Worker (Job acquisition & autonomous execution)
- **Source Metrics:** 14 file C# · 25 Models/DTOs · 0 HTTP Endpoints · 2 Stored Procedures được gọi.

## 2. Business Responsibility
Nền tảng kiểm thử tự động độc lập (Zero Production Coupling): khám phá dịch vụ, quản lý TestCase/Version/Suite/Environment, hàng đợi ExecutionJob (UPDLOCK/READPAST), lưu kết quả kiểm thử, quản lý Defect chống trùng Fingerprint, kho bằng chứng SHA-256, đánh giá Quality Gate và Audit Log bất biến.

## 3. Bounded Context
**Enterprise QA Orchestration, Test Management, Execution Queue, Defect Tracking, Evidence & Quality Gates** — Quyền sở hữu: **Owner (Isolated QA Platform)**.

## 4. Database Overview
- **Database ID:** `DB-QA` | **Database Name:** `Shop_QaDb`
- **DBMS:** Microsoft SQL Server `NOT_VERIFIED (Defined for SQL Server 2022 in QA/deployment/docker-compose.qa.yml; local defaults to JsonFile)` (NOT_VERIFIED)
- **Compatibility Level:** `None` | **Collation:** `NOT_VERIFIED (SQL Server default)` | **Recovery Model:** `NOT_VERIFIED`
- **Dung lượng cấp phát (Runtime):** Data `0.00 MB` · Log `0.00 MB`
- **Tổng số đối tượng:** 8 Schemas · **15 Tables** · **160 Columns** · 15 PKs · 8 FKs · 8 UQs · 0 CHECKs · 70 DEFAULTs · **30 Indexes** · **7 SPs** · 0 Views · 0 Functions · 1 Triggers · 0 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `SqlQaStoredProcedureClient / JsonFileQaRepository`
- **Source Path:** `QA/src/ERP.QA.Infrastructure/QaInfrastructure.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| aud | Schema thuộc Shop_QaDb | 1 |
| qac | Schema thuộc Shop_QaDb | 2 |
| qad | Schema thuộc Shop_QaDb | 1 |
| qae | Schema thuộc Shop_QaDb | 3 |
| qaf | Schema thuộc Shop_QaDb | 1 |
| qag | Schema thuộc Shop_QaDb | 1 |
| qar | Schema thuộc Shop_QaDb | 0 |
| qat | Schema thuộc Shop_QaDb | 6 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-QA-PLATFORM-DISCOVERYSNAPSHOTS | qac.DiscoverySnapshots | Historical / Audit Data | No | SnapshotId | 9 | 0 | 1 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-SERVICECATALOG | qac.ServiceCatalog | Reference Data | No | ComponentId | 9 | 0 | 3 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-REQUIREMENTS | qat.Requirements | Transaction Data | No | RequirementId | 10 | 0 | 2 | - | Shared / Child-via-FK / Global | Optimistic Lock (ROWVERSION) | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-ENVIRONMENTS | qat.Environments | Transaction Data | No | EnvironmentId | 14 | 0 | 2 | - | Shared / Child-via-FK / Global | Optimistic Lock (ROWVERSION) | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-TESTCASES | qat.TestCases | Transaction Data | Yes | TestCaseId | 17 | 0 | 3 | - | Shared / Child-via-FK / Global | Optimistic Lock (ROWVERSION) | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-TESTCASEVERSIONS | qat.TestCaseVersions | Historical / Audit Data | No | VersionId | 6 | 1 | 2 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-TESTSUITES | qat.TestSuites | Transaction Data | No | SuiteId | 7 | 0 | 2 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-TESTSUITECASES | qat.TestSuiteCases | Transaction Data | No | SuiteId, TestCaseId | 3 | 2 | 1 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-TESTRUNS | qae.TestRuns | Transaction Data | Yes | TestRunId | 19 | 2 | 3 | - | Shared / Child-via-FK / Global | Optimistic Lock (ROWVERSION) | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-EXECUTIONJOBS | qae.ExecutionJobs | Transaction Data | No | JobId | 9 | 1 | 2 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-TESTRESULTS | qae.TestResults | Transaction Data | No | ResultId | 12 | 1 | 2 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-DEFECTS | qad.Defects | Transaction Data | Yes | DefectId | 18 | 0 | 3 | - | Shared / Child-via-FK / Global | Optimistic Lock (ROWVERSION) | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-EVIDENCEFILES | qaf.EvidenceFiles | Transaction Data | No | EvidenceId | 10 | 1 | 1 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-QUALITYGATERESULTS | qag.QualityGateResults | Transaction Data | No | GateResultId | 7 | 0 | 1 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
| TBL-QA-PLATFORM-AUDITLOGS | aud.AuditLogs | Audit Data | No | AuditId | 10 | 0 | 2 | - | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_MIGRATION |
