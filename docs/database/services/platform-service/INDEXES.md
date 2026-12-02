# PlatformService — 15. Index Specification (`Shop_PlatformDb`)

> Tổng số Index đã xác minh: **14** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK__StoredFi__6F0F98BFF8483F30 | fil.StoredFiles | FileId | - | FileId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_StoredFiles_Org_Created | fil.StoredFiles | OrganizationId, IsDeleted, CreatedAtUtc | - | OrganizationId ASC, IsDeleted ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__InboxMes__61A99C6CA64BD1E6 | msg.InboxMessages | InboxId | - | InboxId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_PlatInbox_MessageConsumer | msg.InboxMessages | MessageId, ConsumerName | - | MessageId ASC, ConsumerName ASC | YES | - | Unique Constraint Enforcement | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__Notifica__20CF2E125D96B9A5 | ntf.Notifications | NotificationId | - | NotificationId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_Notifications_Org_Created | ntf.Notifications | OrganizationId, IsRead, CreatedAtUtc | - | OrganizationId ASC, IsRead ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__Plans__DDC8069A7595D82F | sub.Plans | PlanCode | - | PlanCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__TenantSu__9A2B249D281A434F | sub.TenantSubscriptions | SubscriptionId | - | SubscriptionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_TenantSub_Org | sub.TenantSubscriptions | OrganizationId | - | OrganizationId ASC | YES | - | Unique Constraint Enforcement | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__Approval__FFE3F4D9F84F1F83 | wf.ApprovalActions | ActionId | - | ActionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__Approval__33A8517AEE07ED00 | wf.ApprovalRequests | RequestId | - | RequestId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ApprovalReq_Org_Status | wf.ApprovalRequests | OrganizationId, Status, CreatedAtUtc | - | OrganizationId ASC, Status ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__Workflow__9D665514D0C0662D | wf.WorkflowDefinitions | DefinitionId | - | DefinitionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ__Workflow__4A3F365E255298A5 | wf.WorkflowDefinitions | WorkflowCode | - | WorkflowCode ASC | YES | - | Unique Constraint Enforcement | Shop_PlatformDb.sys.indexes (VERIFIED_RUNTIME) |
