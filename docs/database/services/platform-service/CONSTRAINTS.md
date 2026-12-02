# PlatformService — 14. Constraint Specification (`Shop_PlatformDb`)

> Tổng số ràng buộc đã xác minh: **62** (PK: 8, FK: 3, UNIQUE: 3, CHECK: 0, DEFAULT: 48).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK__StoredFi__6F0F98BFF8483F30 | PK | fil.StoredFiles | FileId | - | - | - | - | PK (FileId) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__InboxMes__61A99C6CA64BD1E6 | PK | msg.InboxMessages | InboxId | - | - | - | - | PK (InboxId) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_PlatInbox_MessageConsumer | UNIQUE | msg.InboxMessages | MessageId, ConsumerName | - | - | - | - | UNIQUE (MessageId, ConsumerName) [NONCLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__Notifica__20CF2E125D96B9A5 | PK | ntf.Notifications | NotificationId | - | - | - | - | PK (NotificationId) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__Plans__DDC8069A7595D82F | PK | sub.Plans | PlanCode | - | - | - | - | PK (PlanCode) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__TenantSu__9A2B249D281A434F | PK | sub.TenantSubscriptions | SubscriptionId | - | - | - | - | PK (SubscriptionId) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_TenantSub_Org | UNIQUE | sub.TenantSubscriptions | OrganizationId | - | - | - | - | UNIQUE (OrganizationId) [NONCLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__Approval__FFE3F4D9F84F1F83 | PK | wf.ApprovalActions | ActionId | - | - | - | - | PK (ActionId) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__Approval__33A8517AEE07ED00 | PK | wf.ApprovalRequests | RequestId | - | - | - | - | PK (RequestId) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__Workflow__9D665514D0C0662D | PK | wf.WorkflowDefinitions | DefinitionId | - | - | - | - | PK (DefinitionId) [CLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ__Workflow__4A3F365E255298A5 | UNIQUE | wf.WorkflowDefinitions | WorkflowCode | - | - | - | - | UNIQUE (WorkflowCode) [NONCLUSTERED] | Shop_PlatformDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK__TenantSub__PlanC__44FF419A | FK | sub.TenantSubscriptions | PlanCode | sub.Plans | PlanCode | NO_ACTION | NO_ACTION | FOREIGN KEY (PlanCode) REFERENCES sub.Plans(PlanCode) ON DELETE NO_ACTION | Shop_PlatformDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK__ApprovalA__Reque__6383C8BA | FK | wf.ApprovalActions | RequestId | wf.ApprovalRequests | RequestId | NO_ACTION | NO_ACTION | FOREIGN KEY (RequestId) REFERENCES wf.ApprovalRequests(RequestId) ON DELETE NO_ACTION | Shop_PlatformDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK__ApprovalR__Workf__59FA5E80 | FK | wf.ApprovalRequests | WorkflowCode | wf.WorkflowDefinitions | WorkflowCode | NO_ACTION | NO_ACTION | FOREIGN KEY (WorkflowCode) REFERENCES wf.WorkflowDefinitions(WorkflowCode) ON DELETE NO_ACTION | Shop_PlatformDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| DF__StoredFil__FileI__30F848ED | DEFAULT | fil.StoredFiles | FileId | - | - | - | - | DEFAULT (newid()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__StoredFil__Categ__31EC6D26 | DEFAULT | fil.StoredFiles | Category | - | - | - | - | DEFAULT ('DOCUMENT') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__StoredFil__Uploa__32E0915F | DEFAULT | fil.StoredFiles | UploadedBy | - | - | - | - | DEFAULT (N'system') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__StoredFil__IsDel__33D4B598 | DEFAULT | fil.StoredFiles | IsDeleted | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__StoredFil__Creat__34C8D9D1 | DEFAULT | fil.StoredFiles | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_PlatInbox_Processed | DEFAULT | msg.InboxMessages | ProcessedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Notificat__Notif__286302EC | DEFAULT | ntf.Notifications | NotificationId | - | - | - | - | DEFAULT (newid()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Notificat__Chann__29572725 | DEFAULT | ntf.Notifications | Channel | - | - | - | - | DEFAULT ('IN_APP') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Notificat__Categ__2A4B4B5E | DEFAULT | ntf.Notifications | Category | - | - | - | - | DEFAULT ('SYSTEM') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Notificat__Sever__2B3F6F97 | DEFAULT | ntf.Notifications | Severity | - | - | - | - | DEFAULT ('INFO') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Notificat__IsRea__2C3393D0 | DEFAULT | ntf.Notifications | IsRead | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Notificat__Deliv__2D27B809 | DEFAULT | ntf.Notifications | DeliveryStatus | - | - | - | - | DEFAULT ('DELIVERED') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Notificat__Creat__2E1BDC42 | DEFAULT | ntf.Notifications | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__PriceMont__37A5467C | DEFAULT | sub.Plans | PriceMonthlyVnd | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__MaxUsers__38996AB5 | DEFAULT | sub.Plans | MaxUsers | - | - | - | - | DEFAULT ((10)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__MaxWareho__398D8EEE | DEFAULT | sub.Plans | MaxWarehouses | - | - | - | - | DEFAULT ((2)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__MaxProduc__3A81B327 | DEFAULT | sub.Plans | MaxProducts | - | - | - | - | DEFAULT ((500)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__MaxStorag__3B75D760 | DEFAULT | sub.Plans | MaxStorageMb | - | - | - | - | DEFAULT ((1024)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__IncludesA__3C69FB99 | DEFAULT | sub.Plans | IncludesAccounting | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__IncludesW__3D5E1FD2 | DEFAULT | sub.Plans | IncludesWorkflow | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__IncludesE__3E52440B | DEFAULT | sub.Plans | IncludesEcosystem | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__SortOrder__3F466844 | DEFAULT | sub.Plans | SortOrder | - | - | - | - | DEFAULT ((1)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Plans__IsActive__403A8C7D | DEFAULT | sub.Plans | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__Subsc__440B1D61 | DEFAULT | sub.TenantSubscriptions | SubscriptionId | - | - | - | - | DEFAULT (newid()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__Statu__45F365D3 | DEFAULT | sub.TenantSubscriptions | Status | - | - | - | - | DEFAULT ('ACTIVE') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__Billi__46E78A0C | DEFAULT | sub.TenantSubscriptions | BillingCycle | - | - | - | - | DEFAULT ('MONTHLY') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__Curre__47DBAE45 | DEFAULT | sub.TenantSubscriptions | CurrentPeriodStartUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__Curre__48CFD27E | DEFAULT | sub.TenantSubscriptions | CurrentPeriodEndUtc | - | - | - | - | DEFAULT (dateadd(day,(30),sysutcdatetime())) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__UsedU__49C3F6B7 | DEFAULT | sub.TenantSubscriptions | UsedUsers | - | - | - | - | DEFAULT ((3)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__UsedW__4AB81AF0 | DEFAULT | sub.TenantSubscriptions | UsedWarehouses | - | - | - | - | DEFAULT ((1)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__UsedP__4BAC3F29 | DEFAULT | sub.TenantSubscriptions | UsedProducts | - | - | - | - | DEFAULT ((20)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__UsedS__4CA06362 | DEFAULT | sub.TenantSubscriptions | UsedStorageMb | - | - | - | - | DEFAULT ((12.5)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSub__Updat__4D94879B | DEFAULT | sub.TenantSubscriptions | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalA__Actio__628FA481 | DEFAULT | wf.ApprovalActions | ActionId | - | - | - | - | DEFAULT (newid()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalA__Actio__6477ECF3 | DEFAULT | wf.ApprovalActions | ActionAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalR__Reque__59063A47 | DEFAULT | wf.ApprovalRequests | RequestId | - | - | - | - | DEFAULT (newid()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalR__Amoun__5AEE82B9 | DEFAULT | wf.ApprovalRequests | Amount | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalR__Curre__5BE2A6F2 | DEFAULT | wf.ApprovalRequests | CurrentLevel | - | - | - | - | DEFAULT ((1)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalR__Total__5CD6CB2B | DEFAULT | wf.ApprovalRequests | TotalLevels | - | - | - | - | DEFAULT ((1)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalR__Statu__5DCAEF64 | DEFAULT | wf.ApprovalRequests | Status | - | - | - | - | DEFAULT ('PENDING') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalR__Creat__5EBF139D | DEFAULT | wf.ApprovalRequests | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ApprovalR__Updat__5FB337D6 | DEFAULT | wf.ApprovalRequests | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__WorkflowD__Defin__5165187F | DEFAULT | wf.WorkflowDefinitions | DefinitionId | - | - | - | - | DEFAULT (newid()) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__WorkflowD__Thres__52593CB8 | DEFAULT | wf.WorkflowDefinitions | ThresholdAmount | - | - | - | - | DEFAULT ((0)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__WorkflowD__Total__534D60F1 | DEFAULT | wf.WorkflowDefinitions | TotalLevels | - | - | - | - | DEFAULT ((1)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__WorkflowD__Level__5441852A | DEFAULT | wf.WorkflowDefinitions | Level1Role | - | - | - | - | DEFAULT ('STORE_MANAGER') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__WorkflowD__Level__5535A963 | DEFAULT | wf.WorkflowDefinitions | Level2Role | - | - | - | - | DEFAULT ('FINANCE_DIRECTOR') | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__WorkflowD__IsAct__5629CD9C | DEFAULT | wf.WorkflowDefinitions | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_PlatformDb.sys.default_constraints (VERIFIED_RUNTIME) |
