# ERP.QA (Api + Worker) — 15. Index Specification (`Shop_QaDb`)

> Tổng số Index đã xác minh: **30** (`VERIFIED_MIGRATION`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_qac_DiscoverySnapshots | qac.DiscoverySnapshots | SnapshotId | - | SnapshotId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qac_ServiceCatalog | qac.ServiceCatalog | ComponentId | - | ComponentId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qac_ServiceCatalog_Code | qac.ServiceCatalog | ComponentCode | - | ComponentCode ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qat_Requirements | qat.Requirements | RequirementId | - | RequirementId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qat_Requirements_Code | qat.Requirements | ReqCode | - | ReqCode ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qat_Environments | qat.Environments | EnvironmentId | - | EnvironmentId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qat_Environments_Code | qat.Environments | EnvCode | - | EnvCode ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qat_TestCases | qat.TestCases | TestCaseId | - | TestCaseId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qat_TestCases_Code | qat.TestCases | CaseCode | - | CaseCode ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qat_TestCaseVersions | qat.TestCaseVersions | VersionId | - | VersionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qat_TCV_CaseVer | qat.TestCaseVersions | TestCaseId, VersionNo | - | TestCaseId ASC, VersionNo ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qat_TestSuites | qat.TestSuites | SuiteId | - | SuiteId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qat_TestSuites_Code | qat.TestSuites | SuiteCode | - | SuiteCode ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qat_TestSuiteCases | qat.TestSuiteCases | SuiteId, TestCaseId | - | SuiteId ASC, TestCaseId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qae_TestRuns | qae.TestRuns | TestRunId | - | TestRunId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qae_TestRuns_Code | qae.TestRuns | RunCode | - | RunCode ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qae_ExecutionJobs | qae.ExecutionJobs | JobId | - | JobId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qae_TestResults | qae.TestResults | ResultId | - | ResultId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qad_Defects | qad.Defects | DefectId | - | DefectId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| UQ_qad_Defects_Code | qad.Defects | DefectCode | - | DefectCode ASC | YES | - | Unique Constraint Enforcement | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qaf_EvidenceFiles | qaf.EvidenceFiles | EvidenceId | - | EvidenceId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_qag_GateResults | qag.QualityGateResults | GateResultId | - | GateResultId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| PK_aud_AuditLogs | aud.AuditLogs | AuditId | - | AuditId ASC | YES | - | Primary Key Clustered/Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| IX_qac_ServiceCatalog_Type | qac.ServiceCatalog | ComponentType, ServiceName | - | ComponentType ASC, ServiceName ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| IX_qat_TestCases_ModuleType | qat.TestCases | ModuleName, TestType, Status | - | ModuleName ASC, TestType ASC, Status ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| IX_qae_TestRuns_Created | qae.TestRuns | CreatedAtUtc, State | - | CreatedAtUtc DESC, State ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| IX_qae_ExecutionJobs_Poll | qae.ExecutionJobs | Status, Priority, CreatedAtUtc | - | Status ASC, Priority ASC, CreatedAtUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| IX_qae_TestResults_Run | qae.TestResults | TestRunId, Status | - | TestRunId ASC, Status ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| IX_qad_Defects_SevStatus | qad.Defects | Severity, Status | - | Severity ASC, Status ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
| IX_aud_AuditLogs_Time | aud.AuditLogs | OccurredAtUtc | - | OccurredAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_QaDb.sys.indexes (VERIFIED_MIGRATION) |
