# CrmService — 15. Index Specification (`Shop_CrmDb`)

> Tổng số Index đã xác minh: **14** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_crm_CustomerDebts | crm.CustomerDebts | DebtId | - | DebtId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_crm_CustomerGroups | crm.CustomerGroups | GroupId | - | GroupId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_crm_Groups_Code | crm.CustomerGroups | GroupCode | - | GroupCode ASC | YES | - | Unique Constraint Enforcement | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_crm_Customers | crm.Customers | CustomerId | - | CustomerId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_crm_Customers_Code | crm.Customers | CustomerCode | - | CustomerCode ASC | YES | - | Unique Constraint Enforcement | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_crm_Customers_Phone | crm.Customers | Phone | - | Phone ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_crm_EcoLedger | crm.EcosystemLoyaltyLedger | LedgerId | - | LedgerId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_crm_EcoLedger_Eco_Org | crm.EcosystemLoyaltyLedger | EcosystemId, SourceOrganizationId, CreatedAtUtc | - | EcosystemId ASC, SourceOrganizationId ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_crm_EcoWallets | crm.EcosystemLoyaltyWallets | WalletId | - | WalletId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_crm_EcoWallets_Eco_Identity | crm.EcosystemLoyaltyWallets | EcosystemId, CustomerIdentityRef | - | EcosystemId ASC, CustomerIdentityRef ASC | YES | - | Unique Constraint Enforcement | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_crm_LoyaltyTxns | crm.LoyaltyTxns | LoyaltyTxnId | - | LoyaltyTxnId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_crm_LoyaltyWallets | crm.LoyaltyWallets | WalletId | - | WalletId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_crm_Wallet_Cust | crm.LoyaltyWallets | CustomerId | - | CustomerId ASC | YES | - | Unique Constraint Enforcement | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_crm_InboxMessages | msg.InboxMessages | MessageId | - | MessageId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CrmDb.sys.indexes (VERIFIED_RUNTIME) |
