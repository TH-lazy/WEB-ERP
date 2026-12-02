# ERP.QA (Api + Worker) — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_QaDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    qac_DiscoverySnapshots {
        uniqueidentifier SnapshotId PK
        varchar CommitHash
        int ServiceCount
        int EndpointCount
        int DatabaseCount
    }
    qac_ServiceCatalog {
        uniqueidentifier ComponentId PK
        varchar ComponentCode
        varchar ComponentType
        varchar ServiceName
        nvarchar SourcePath
        bit IsActive
    }
    qat_Requirements {
        uniqueidentifier RequirementId PK
        varchar ReqCode
        nvarchar Title
        varchar ModuleName
        varchar Priority
        timestamp RowVer
    }
    qat_Environments {
        uniqueidentifier EnvironmentId PK
        varchar EnvCode
        nvarchar EnvName
        varchar EnvTier
        varchar BaseUrl
        timestamp RowVer
    }
    qat_TestCases {
        uniqueidentifier TestCaseId PK
        varchar CaseCode
        nvarchar Title
        varchar ModuleName
        varchar RequirementCode
        varchar Status
        timestamp RowVer
    }
    qat_TestCaseVersions {
        uniqueidentifier VersionId PK
        uniqueidentifier TestCaseId FK
        int VersionNo
        nvarchar SnapshotJson
        varchar CreatedBy
    }
    qat_TestSuites {
        uniqueidentifier SuiteId PK
        varchar SuiteCode
        nvarchar SuiteName
        varchar SuiteType
        varchar RequiredEnvTier
    }
    qat_TestSuiteCases {
        uniqueidentifier SuiteId PK,FK
        uniqueidentifier TestCaseId PK,FK
        int SortOrder
    }
    qae_TestRuns {
        uniqueidentifier TestRunId PK
        varchar RunCode
        uniqueidentifier SuiteId FK
        uniqueidentifier EnvironmentId FK
        varchar State
        timestamp RowVer
    }
    qae_ExecutionJobs {
        uniqueidentifier JobId PK
        uniqueidentifier TestRunId FK
        int Priority
        varchar Status
        int AttemptNo
    }
    qae_TestResults {
        uniqueidentifier ResultId PK
        uniqueidentifier TestRunId FK
        varchar TestCaseCode
        int AttemptNo
        varchar Status
    }
    qad_Defects {
        uniqueidentifier DefectId PK
        varchar DefectCode
        varchar Fingerprint
        nvarchar Title
        varchar ModuleName
        varchar Status
        timestamp RowVer
    }
    qaf_EvidenceFiles {
        uniqueidentifier EvidenceId PK
        uniqueidentifier TestRunId FK
        varchar EvidenceType
        nvarchar FileName
        nvarchar StorageRef
    }
    qag_QualityGateResults {
        uniqueidentifier GateResultId PK
        varchar PolicyCode
        varchar ReleaseTag
        varchar Verdict
        varchar EvaluatedBy
    }
    aud_AuditLogs {
        bigint AuditId PK
        varchar Actor
        varchar ActorRole
        varchar ActionType
        varchar TargetType
    }
    qat_TestCases ||--}| qat_TestCaseVersions : "TestCaseId"
    qat_TestSuites ||--}| qat_TestSuiteCases : "SuiteId"
    qat_TestCases ||--}| qat_TestSuiteCases : "TestCaseId"
    qat_TestSuites ||--o{ qae_TestRuns : "SuiteId"
    qat_Environments ||--}| qae_TestRuns : "EnvironmentId"
    qae_TestRuns ||--}| qae_ExecutionJobs : "TestRunId"
    qae_TestRuns ||--}| qae_TestResults : "TestRunId"
    qae_TestRuns ||--}| qaf_EvidenceFiles : "TestRunId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (8 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| qat.TestCaseVersions | TestCaseId | qat.TestCases | TestCaseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| qat.TestSuiteCases | SuiteId | qat.TestSuites | SuiteId | 1..N : 1 | No | Physical FK | NO_ACTION |
| qat.TestSuiteCases | TestCaseId | qat.TestCases | TestCaseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| qae.TestRuns | SuiteId | qat.TestSuites | SuiteId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| qae.TestRuns | EnvironmentId | qat.Environments | EnvironmentId | 1..N : 1 | No | Physical FK | NO_ACTION |
| qae.ExecutionJobs | TestRunId | qae.TestRuns | TestRunId | 1..N : 1 | No | Physical FK | NO_ACTION |
| qae.TestResults | TestRunId | qae.TestRuns | TestRunId | 1..N : 1 | No | Physical FK | NO_ACTION |
| qaf.EvidenceFiles | TestRunId | qae.TestRuns | TestRunId | 1..N : 1 | No | Physical FK | NO_ACTION |
