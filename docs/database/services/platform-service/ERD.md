# PlatformService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_PlatformDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    fil_StoredFiles {
        uniqueidentifier FileId PK
        uniqueidentifier OrganizationId
        varchar Category
        nvarchar OriginalFileName
        nvarchar StoredPath
        bit IsDeleted
    }
    msg_InboxMessages {
        bigint InboxId PK
        uniqueidentifier MessageId
        varchar ConsumerName
        datetime2 ProcessedAtUtc
    }
    ntf_Notifications {
        uniqueidentifier NotificationId PK
        uniqueidentifier OrganizationId
        nvarchar RecipientRef
        varchar Channel
        varchar Category
    }
    sub_Plans {
        varchar PlanCode PK
        nvarchar PlanName
        nvarchar Description
        decimal PriceMonthlyVnd
        int MaxUsers
        bit IsActive
    }
    sub_TenantSubscriptions {
        uniqueidentifier SubscriptionId PK
        uniqueidentifier OrganizationId
        varchar OrganizationCode
        varchar PlanCode FK
        varchar Status
    }
    wf_ApprovalActions {
        uniqueidentifier ActionId PK
        uniqueidentifier RequestId FK
        int LevelNo
        varchar Decision
        nvarchar Actor
    }
    wf_ApprovalRequests {
        uniqueidentifier RequestId PK
        uniqueidentifier OrganizationId
        varchar WorkflowCode FK
        nvarchar DocumentNo
        varchar DocumentType
        varchar Status
    }
    wf_WorkflowDefinitions {
        uniqueidentifier DefinitionId PK
        varchar WorkflowCode
        nvarchar WorkflowName
        varchar DocumentType
        decimal ThresholdAmount
        bit IsActive
    }
    sub_Plans ||--}| sub_TenantSubscriptions : "PlanCode"
    wf_ApprovalRequests ||--}| wf_ApprovalActions : "RequestId"
    wf_WorkflowDefinitions ||--}| wf_ApprovalRequests : "WorkflowCode"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (3 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| sub.TenantSubscriptions | PlanCode | sub.Plans | PlanCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| wf.ApprovalActions | RequestId | wf.ApprovalRequests | RequestId | 1..N : 1 | No | Physical FK | NO_ACTION |
| wf.ApprovalRequests | WorkflowCode | wf.WorkflowDefinitions | WorkflowCode | 1..N : 1 | No | Physical FK | NO_ACTION |
