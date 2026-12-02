# ERP.QA (Api + Worker) — 14. Constraint Specification (`Shop_QaDb`)

> Tổng số ràng buộc đã xác minh: **101** (PK: 15, FK: 8, UNIQUE: 8, CHECK: 0, DEFAULT: 70).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_qac_DiscoverySnapshots | PK | qac.DiscoverySnapshots | SnapshotId | - | - | - | - | PK (SnapshotId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qac_ServiceCatalog | PK | qac.ServiceCatalog | ComponentId | - | - | - | - | PK (ComponentId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qac_ServiceCatalog_Code | UNIQUE | qac.ServiceCatalog | ComponentCode | - | - | - | - | UNIQUE (ComponentCode) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qat_Requirements | PK | qat.Requirements | RequirementId | - | - | - | - | PK (RequirementId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qat_Requirements_Code | UNIQUE | qat.Requirements | ReqCode | - | - | - | - | UNIQUE (ReqCode) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qat_Environments | PK | qat.Environments | EnvironmentId | - | - | - | - | PK (EnvironmentId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qat_Environments_Code | UNIQUE | qat.Environments | EnvCode | - | - | - | - | UNIQUE (EnvCode) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qat_TestCases | PK | qat.TestCases | TestCaseId | - | - | - | - | PK (TestCaseId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qat_TestCases_Code | UNIQUE | qat.TestCases | CaseCode | - | - | - | - | UNIQUE (CaseCode) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qat_TestCaseVersions | PK | qat.TestCaseVersions | VersionId | - | - | - | - | PK (VersionId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qat_TCV_CaseVer | UNIQUE | qat.TestCaseVersions | TestCaseId, VersionNo | - | - | - | - | UNIQUE (TestCaseId, VersionNo) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qat_TestSuites | PK | qat.TestSuites | SuiteId | - | - | - | - | PK (SuiteId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qat_TestSuites_Code | UNIQUE | qat.TestSuites | SuiteCode | - | - | - | - | UNIQUE (SuiteCode) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qat_TestSuiteCases | PK | qat.TestSuiteCases | SuiteId, TestCaseId | - | - | - | - | PK (SuiteId, TestCaseId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qae_TestRuns | PK | qae.TestRuns | TestRunId | - | - | - | - | PK (TestRunId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qae_TestRuns_Code | UNIQUE | qae.TestRuns | RunCode | - | - | - | - | UNIQUE (RunCode) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qae_ExecutionJobs | PK | qae.ExecutionJobs | JobId | - | - | - | - | PK (JobId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qae_TestResults | PK | qae.TestResults | ResultId | - | - | - | - | PK (ResultId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qad_Defects | PK | qad.Defects | DefectId | - | - | - | - | PK (DefectId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| UQ_qad_Defects_Code | UNIQUE | qad.Defects | DefectCode | - | - | - | - | UNIQUE (DefectCode) [NONCLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qaf_EvidenceFiles | PK | qaf.EvidenceFiles | EvidenceId | - | - | - | - | PK (EvidenceId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_qag_GateResults | PK | qag.QualityGateResults | GateResultId | - | - | - | - | PK (GateResultId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| PK_aud_AuditLogs | PK | aud.AuditLogs | AuditId | - | - | - | - | PK (AuditId) [CLUSTERED] | Shop_QaDb.sys.key_constraints (VERIFIED_MIGRATION) |
| FK_qat_TCV_Case | FK | qat.TestCaseVersions | TestCaseId | qat.TestCases | TestCaseId | NO_ACTION | NO_ACTION | FOREIGN KEY (TestCaseId) REFERENCES qat.TestCases(TestCaseId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| FK_qat_TSC_Suite | FK | qat.TestSuiteCases | SuiteId | qat.TestSuites | SuiteId | NO_ACTION | NO_ACTION | FOREIGN KEY (SuiteId) REFERENCES qat.TestSuites(SuiteId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| FK_qat_TSC_Case | FK | qat.TestSuiteCases | TestCaseId | qat.TestCases | TestCaseId | NO_ACTION | NO_ACTION | FOREIGN KEY (TestCaseId) REFERENCES qat.TestCases(TestCaseId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| FK_qae_Runs_Suite | FK | qae.TestRuns | SuiteId | qat.TestSuites | SuiteId | NO_ACTION | NO_ACTION | FOREIGN KEY (SuiteId) REFERENCES qat.TestSuites(SuiteId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| FK_qae_Runs_Env | FK | qae.TestRuns | EnvironmentId | qat.Environments | EnvironmentId | NO_ACTION | NO_ACTION | FOREIGN KEY (EnvironmentId) REFERENCES qat.Environments(EnvironmentId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| FK_qae_Jobs_Run | FK | qae.ExecutionJobs | TestRunId | qae.TestRuns | TestRunId | NO_ACTION | NO_ACTION | FOREIGN KEY (TestRunId) REFERENCES qae.TestRuns(TestRunId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| FK_qae_Results_Run | FK | qae.TestResults | TestRunId | qae.TestRuns | TestRunId | NO_ACTION | NO_ACTION | FOREIGN KEY (TestRunId) REFERENCES qae.TestRuns(TestRunId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| FK_qaf_Evid_Run | FK | qaf.EvidenceFiles | TestRunId | qae.TestRuns | TestRunId | NO_ACTION | NO_ACTION | FOREIGN KEY (TestRunId) REFERENCES qae.TestRuns(TestRunId) ON DELETE NO_ACTION | Shop_QaDb.sys.foreign_keys (VERIFIED_MIGRATION) |
| DF_qac_DiscoverySnapshots_SnapshotId (DDL inline) | DEFAULT | qac.DiscoverySnapshots | SnapshotId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_DiscoverySnapshots_ServiceCount (DDL inline) | DEFAULT | qac.DiscoverySnapshots | ServiceCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_DiscoverySnapshots_EndpointCount (DDL inline) | DEFAULT | qac.DiscoverySnapshots | EndpointCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_DiscoverySnapshots_DatabaseCount (DDL inline) | DEFAULT | qac.DiscoverySnapshots | DatabaseCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_DiscoverySnapshots_StoredProcCount (DDL inline) | DEFAULT | qac.DiscoverySnapshots | StoredProcCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_DiscoverySnapshots_FrontendRoutes (DDL inline) | DEFAULT | qac.DiscoverySnapshots | FrontendRoutes | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_DiscoverySnapshots_DiscoveredAtUtc (DDL inline) | DEFAULT | qac.DiscoverySnapshots | DiscoveredAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_ServiceCatalog_ComponentId (DDL inline) | DEFAULT | qac.ServiceCatalog | ComponentId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_ServiceCatalog_RiskLevel (DDL inline) | DEFAULT | qac.ServiceCatalog | RiskLevel | - | - | - | - | DEFAULT 'MEDIUM' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_ServiceCatalog_LastDiscoveredAt (DDL inline) | DEFAULT | qac.ServiceCatalog | LastDiscoveredAt | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qac_ServiceCatalog_IsActive (DDL inline) | DEFAULT | qac.ServiceCatalog | IsActive | - | - | - | - | DEFAULT 1 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Requirements_RequirementId (DDL inline) | DEFAULT | qat.Requirements | RequirementId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Requirements_Priority (DDL inline) | DEFAULT | qat.Requirements | Priority | - | - | - | - | DEFAULT 'P1' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Requirements_RiskLevel (DDL inline) | DEFAULT | qat.Requirements | RiskLevel | - | - | - | - | DEFAULT 'HIGH' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Requirements_CoverageStatus (DDL inline) | DEFAULT | qat.Requirements | CoverageStatus | - | - | - | - | DEFAULT 'NOT_COVERED' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Requirements_CreatedAtUtc (DDL inline) | DEFAULT | qat.Requirements | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Environments_EnvironmentId (DDL inline) | DEFAULT | qat.Environments | EnvironmentId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Environments_IsVerified (DDL inline) | DEFAULT | qat.Environments | IsVerified | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Environments_IsProductionLike (DDL inline) | DEFAULT | qat.Environments | IsProductionLike | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Environments_MaxConcurrentRuns (DDL inline) | DEFAULT | qat.Environments | MaxConcurrentRuns | - | - | - | - | DEFAULT 2 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_Environments_UpdatedAtUtc (DDL inline) | DEFAULT | qat.Environments | UpdatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_TestCaseId (DDL inline) | DEFAULT | qat.TestCases | TestCaseId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_Priority (DDL inline) | DEFAULT | qat.TestCases | Priority | - | - | - | - | DEFAULT 'P1' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_RiskLevel (DDL inline) | DEFAULT | qat.TestCases | RiskLevel | - | - | - | - | DEFAULT 'HIGH' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_AdapterConfigJson (DDL inline) | DEFAULT | qat.TestCases | AdapterConfigJson | - | - | - | - | DEFAULT N'{}' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_Status (DDL inline) | DEFAULT | qat.TestCases | Status | - | - | - | - | DEFAULT 'APPROVED' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_CurrentVersion (DDL inline) | DEFAULT | qat.TestCases | CurrentVersion | - | - | - | - | DEFAULT 1 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_Author (DDL inline) | DEFAULT | qat.TestCases | Author | - | - | - | - | DEFAULT 'qa-architect' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_CreatedAtUtc (DDL inline) | DEFAULT | qat.TestCases | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCases_UpdatedAtUtc (DDL inline) | DEFAULT | qat.TestCases | UpdatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCaseVersions_VersionId (DDL inline) | DEFAULT | qat.TestCaseVersions | VersionId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestCaseVersions_CreatedAtUtc (DDL inline) | DEFAULT | qat.TestCaseVersions | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestSuites_SuiteId (DDL inline) | DEFAULT | qat.TestSuites | SuiteId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestSuites_SuiteType (DDL inline) | DEFAULT | qat.TestSuites | SuiteType | - | - | - | - | DEFAULT 'REGRESSION' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestSuites_RequiredEnvTier (DDL inline) | DEFAULT | qat.TestSuites | RequiredEnvTier | - | - | - | - | DEFAULT 'QA' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestSuites_IsParallel (DDL inline) | DEFAULT | qat.TestSuites | IsParallel | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestSuites_CreatedAtUtc (DDL inline) | DEFAULT | qat.TestSuites | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qat_TestSuiteCases_SortOrder (DDL inline) | DEFAULT | qat.TestSuiteCases | SortOrder | - | - | - | - | DEFAULT 1 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_TestRunId (DDL inline) | DEFAULT | qae.TestRuns | TestRunId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_State (DDL inline) | DEFAULT | qae.TestRuns | State | - | - | - | - | DEFAULT 'CREATED' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_TotalCases (DDL inline) | DEFAULT | qae.TestRuns | TotalCases | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_PassedCount (DDL inline) | DEFAULT | qae.TestRuns | PassedCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_FailedCount (DDL inline) | DEFAULT | qae.TestRuns | FailedCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_BlockedCount (DDL inline) | DEFAULT | qae.TestRuns | BlockedCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_SkippedCount (DDL inline) | DEFAULT | qae.TestRuns | SkippedCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_ErrorCount (DDL inline) | DEFAULT | qae.TestRuns | ErrorCount | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_DurationMs (DDL inline) | DEFAULT | qae.TestRuns | DurationMs | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestRuns_CreatedAtUtc (DDL inline) | DEFAULT | qae.TestRuns | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_ExecutionJobs_JobId (DDL inline) | DEFAULT | qae.ExecutionJobs | JobId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_ExecutionJobs_Priority (DDL inline) | DEFAULT | qae.ExecutionJobs | Priority | - | - | - | - | DEFAULT 10 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_ExecutionJobs_Status (DDL inline) | DEFAULT | qae.ExecutionJobs | Status | - | - | - | - | DEFAULT 'QUEUED' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_ExecutionJobs_AttemptNo (DDL inline) | DEFAULT | qae.ExecutionJobs | AttemptNo | - | - | - | - | DEFAULT 1 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_ExecutionJobs_MaxRetries (DDL inline) | DEFAULT | qae.ExecutionJobs | MaxRetries | - | - | - | - | DEFAULT 1 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_ExecutionJobs_CreatedAtUtc (DDL inline) | DEFAULT | qae.ExecutionJobs | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestResults_ResultId (DDL inline) | DEFAULT | qae.TestResults | ResultId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestResults_AttemptNo (DDL inline) | DEFAULT | qae.TestResults | AttemptNo | - | - | - | - | DEFAULT 1 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestResults_DurationMs (DDL inline) | DEFAULT | qae.TestResults | DurationMs | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestResults_IsFlaky (DDL inline) | DEFAULT | qae.TestResults | IsFlaky | - | - | - | - | DEFAULT 0 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qae_TestResults_RecordedAtUtc (DDL inline) | DEFAULT | qae.TestResults | RecordedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qad_Defects_DefectId (DDL inline) | DEFAULT | qad.Defects | DefectId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qad_Defects_Status (DDL inline) | DEFAULT | qad.Defects | Status | - | - | - | - | DEFAULT 'NEW' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qad_Defects_Category (DDL inline) | DEFAULT | qad.Defects | Category | - | - | - | - | DEFAULT 'PRODUCT_BUG' | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qad_Defects_CreatedAtUtc (DDL inline) | DEFAULT | qad.Defects | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qad_Defects_UpdatedAtUtc (DDL inline) | DEFAULT | qad.Defects | UpdatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qaf_EvidenceFiles_EvidenceId (DDL inline) | DEFAULT | qaf.EvidenceFiles | EvidenceId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qaf_EvidenceFiles_IsRedacted (DDL inline) | DEFAULT | qaf.EvidenceFiles | IsRedacted | - | - | - | - | DEFAULT 1 | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qaf_EvidenceFiles_CreatedAtUtc (DDL inline) | DEFAULT | qaf.EvidenceFiles | CreatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qag_QualityGateResults_GateResultId (DDL inline) | DEFAULT | qag.QualityGateResults | GateResultId | - | - | - | - | DEFAULT NEWID() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_qag_QualityGateResults_EvaluatedAtUtc (DDL inline) | DEFAULT | qag.QualityGateResults | EvaluatedAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
| DF_aud_AuditLogs_OccurredAtUtc (DDL inline) | DEFAULT | aud.AuditLogs | OccurredAtUtc | - | - | - | - | DEFAULT SYSUTCDATETIME() | Shop_QaDb.sys.default_constraints (VERIFIED_MIGRATION) |
