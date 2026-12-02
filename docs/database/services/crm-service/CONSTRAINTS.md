# CrmService — 14. Constraint Specification (`Shop_CrmDb`)

> Tổng số ràng buộc đã xác minh: **43** (PK: 8, FK: 5, UNIQUE: 4, CHECK: 2, DEFAULT: 24).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_crm_CustomerDebts | PK | crm.CustomerDebts | DebtId | - | - | - | - | PK (DebtId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_crm_CustomerGroups | PK | crm.CustomerGroups | GroupId | - | - | - | - | PK (GroupId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_crm_Groups_Code | UNIQUE | crm.CustomerGroups | GroupCode | - | - | - | - | UNIQUE (GroupCode) [NONCLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_crm_Customers | PK | crm.Customers | CustomerId | - | - | - | - | PK (CustomerId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_crm_Customers_Code | UNIQUE | crm.Customers | CustomerCode | - | - | - | - | UNIQUE (CustomerCode) [NONCLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_crm_EcoLedger | PK | crm.EcosystemLoyaltyLedger | LedgerId | - | - | - | - | PK (LedgerId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_crm_EcoWallets | PK | crm.EcosystemLoyaltyWallets | WalletId | - | - | - | - | PK (WalletId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_crm_EcoWallets_Eco_Identity | UNIQUE | crm.EcosystemLoyaltyWallets | EcosystemId, CustomerIdentityRef | - | - | - | - | UNIQUE (EcosystemId, CustomerIdentityRef) [NONCLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_crm_LoyaltyTxns | PK | crm.LoyaltyTxns | LoyaltyTxnId | - | - | - | - | PK (LoyaltyTxnId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_crm_LoyaltyWallets | PK | crm.LoyaltyWallets | WalletId | - | - | - | - | PK (WalletId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_crm_Wallet_Cust | UNIQUE | crm.LoyaltyWallets | CustomerId | - | - | - | - | UNIQUE (CustomerId) [NONCLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_crm_InboxMessages | PK | msg.InboxMessages | MessageId | - | - | - | - | PK (MessageId) [CLUSTERED] | Shop_CrmDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK_crm_Debts_Cust | FK | crm.CustomerDebts | CustomerId | crm.Customers | CustomerId | NO_ACTION | NO_ACTION | FOREIGN KEY (CustomerId) REFERENCES crm.Customers(CustomerId) ON DELETE NO_ACTION | Shop_CrmDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_crm_Customers_Group | FK | crm.Customers | GroupId | crm.CustomerGroups | GroupId | NO_ACTION | NO_ACTION | FOREIGN KEY (GroupId) REFERENCES crm.CustomerGroups(GroupId) ON DELETE NO_ACTION | Shop_CrmDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_crm_EcoLedger_Wallet | FK | crm.EcosystemLoyaltyLedger | WalletId | crm.EcosystemLoyaltyWallets | WalletId | NO_ACTION | NO_ACTION | FOREIGN KEY (WalletId) REFERENCES crm.EcosystemLoyaltyWallets(WalletId) ON DELETE NO_ACTION | Shop_CrmDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_crm_LoyaltyTxns_Wallet | FK | crm.LoyaltyTxns | WalletId | crm.LoyaltyWallets | WalletId | NO_ACTION | NO_ACTION | FOREIGN KEY (WalletId) REFERENCES crm.LoyaltyWallets(WalletId) ON DELETE NO_ACTION | Shop_CrmDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_crm_Wallet_Cust | FK | crm.LoyaltyWallets | CustomerId | crm.Customers | CustomerId | NO_ACTION | NO_ACTION | FOREIGN KEY (CustomerId) REFERENCES crm.Customers(CustomerId) ON DELETE NO_ACTION | Shop_CrmDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| CK_crm_EcoLedger_Type | CHECK | crm.EcosystemLoyaltyLedger | TxnType | - | - | - | - | ([TxnType]='ADJUST' OR [TxnType]='REDEEM' OR [TxnType]='EARN') | Shop_CrmDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_crm_Wallet_NonNeg | CHECK | crm.LoyaltyWallets | PointBalance | - | - | - | - | ([PointBalance]>=(0)) | Shop_CrmDb.sys.check_constraints (VERIFIED_RUNTIME) |
| DF__CustomerD__PaidA__3C69FB99 | DEFAULT | crm.CustomerDebts | PaidAmount | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__CustomerD__Statu__3D5E1FD2 | DEFAULT | crm.CustomerDebts | Status | - | - | - | - | DEFAULT ('OPEN') | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__CustomerD__Creat__3E52440B | DEFAULT | crm.CustomerDebts | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__CustomerG__Disco__25869641 | DEFAULT | crm.CustomerGroups | DiscountPercent | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__CustomerG__MinPo__267ABA7A | DEFAULT | crm.CustomerGroups | MinPoints | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__CustomerG__IsAct__276EDEB3 | DEFAULT | crm.CustomerGroups | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Customers__IsAct__2C3393D0 | DEFAULT | crm.Customers | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Customers__Creat__2D27B809 | DEFAULT | crm.Customers | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_Customers_Type | DEFAULT | crm.Customers | CustomerType | - | - | - | - | DEFAULT ('INDIVIDUAL') | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_Cust_CreditLimit | DEFAULT | crm.Customers | CreditLimit | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_Cust_Tier | DEFAULT | crm.Customers | LoyaltyTier | - | - | - | - | DEFAULT ('BRONZE') | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Ecosystem__VndEq__58D1301D | DEFAULT | crm.EcosystemLoyaltyLedger | VndEquivalent | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_EcoLedger_Settle | DEFAULT | crm.EcosystemLoyaltyLedger | SettlementStatus | - | - | - | - | DEFAULT ('PENDING') | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_EcoLedger_Created | DEFAULT | crm.EcosystemLoyaltyLedger | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Ecosystem__Walle__503BEA1C | DEFAULT | crm.EcosystemLoyaltyWallets | WalletId | - | - | - | - | DEFAULT (newid()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_EcoWallets_Bal | DEFAULT | crm.EcosystemLoyaltyWallets | PointsBalance | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_EcoWallets_Life | DEFAULT | crm.EcosystemLoyaltyWallets | LifetimePoints | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_EcoWallets_Tier | DEFAULT | crm.EcosystemLoyaltyWallets | TierName | - | - | - | - | DEFAULT (N'VIP Kim Cương') | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_crm_EcoWallets_Upd | DEFAULT | crm.EcosystemLoyaltyWallets | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__LoyaltyTx__Creat__38996AB5 | DEFAULT | crm.LoyaltyTxns | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__LoyaltyWa__Point__31EC6D26 | DEFAULT | crm.LoyaltyWallets | PointBalance | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__LoyaltyWa__Lifet__33D4B598 | DEFAULT | crm.LoyaltyWallets | LifetimePoints | - | - | - | - | DEFAULT ((0)) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__LoyaltyWa__Updat__34C8D9D1 | DEFAULT | crm.LoyaltyWallets | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__InboxMess__Proce__1B9317B3 | DEFAULT | msg.InboxMessages | ProcessedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CrmDb.sys.default_constraints (VERIFIED_RUNTIME) |
