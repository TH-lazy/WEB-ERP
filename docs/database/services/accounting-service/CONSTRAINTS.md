# AccountingService — 14. Constraint Specification (`Shop_AccountingDb`)

> Tổng số ràng buộc đã xác minh: **21** (PK: 4, FK: 2, UNIQUE: 2, CHECK: 2, DEFAULT: 11).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK__ChartOfA__38D0C56BC019175C | PK | acc.ChartOfAccounts | AccountCode | - | - | - | - | PK (AccountCode) [CLUSTERED] | Shop_AccountingDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__JournalE__575A70DB0CF3269E | PK | acc.JournalEntries | JournalEntryId | - | - | - | - | PK (JournalEntryId) [CLUSTERED] | Shop_AccountingDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ__JournalE__F57A9DFCA93F333E | UNIQUE | acc.JournalEntries | EntryNo | - | - | - | - | UNIQUE (EntryNo) [NONCLUSTERED] | Shop_AccountingDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__JournalL__C4D84425DBDED869 | PK | acc.JournalLines | JournalLineId | - | - | - | - | PK (JournalLineId) [CLUSTERED] | Shop_AccountingDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__InboxMes__61A99C6CB5EFB07C | PK | msg.InboxMessages | InboxId | - | - | - | - | PK (InboxId) [CLUSTERED] | Shop_AccountingDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_AccInbox_MessageConsumer | UNIQUE | msg.InboxMessages | MessageId, ConsumerName | - | - | - | - | UNIQUE (MessageId, ConsumerName) [NONCLUSTERED] | Shop_AccountingDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK__JournalLi__Accou__38996AB5 | FK | acc.JournalLines | AccountCode | acc.ChartOfAccounts | AccountCode | NO_ACTION | NO_ACTION | FOREIGN KEY (AccountCode) REFERENCES acc.ChartOfAccounts(AccountCode) ON DELETE NO_ACTION | Shop_AccountingDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK__JournalLi__Journ__37A5467C | FK | acc.JournalLines | JournalEntryId | acc.JournalEntries | JournalEntryId | NO_ACTION | NO_ACTION | FOREIGN KEY (JournalEntryId) REFERENCES acc.JournalEntries(JournalEntryId) ON DELETE NO_ACTION | Shop_AccountingDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| CK_JournalEntries_Balanced | CHECK | acc.JournalEntries | (table-level) | - | - | - | - | ([TotalDebit]=[TotalCredit] AND [TotalDebit]>(0)) | Shop_AccountingDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_JournalLines_NonNeg | CHECK | acc.JournalLines | (table-level) | - | - | - | - | ([DebitAmount]>=(0) AND [CreditAmount]>=(0) AND ([DebitAmount]>(0) OR [CreditAmount]>(0))) | Shop_AccountingDb.sys.check_constraints (VERIFIED_RUNTIME) |
| DF__ChartOfAc__IsAct__286302EC | DEFAULT | acc.ChartOfAccounts | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalEn__Journ__2C3393D0 | DEFAULT | acc.JournalEntries | JournalEntryId | - | - | - | - | DEFAULT (newid()) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalEn__Entry__2D27B809 | DEFAULT | acc.JournalEntries | EntryDate | - | - | - | - | DEFAULT (CONVERT([date],getdate())) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalEn__Sourc__2E1BDC42 | DEFAULT | acc.JournalEntries | SourceType | - | - | - | - | DEFAULT ('MANUAL') | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalEn__Statu__2F10007B | DEFAULT | acc.JournalEntries | Status | - | - | - | - | DEFAULT ('POSTED') | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalEn__Creat__300424B4 | DEFAULT | acc.JournalEntries | CreatedBy | - | - | - | - | DEFAULT (N'system') | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalEn__Creat__30F848ED | DEFAULT | acc.JournalEntries | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalLi__Journ__36B12243 | DEFAULT | acc.JournalLines | JournalLineId | - | - | - | - | DEFAULT (newid()) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalLi__Debit__398D8EEE | DEFAULT | acc.JournalLines | DebitAmount | - | - | - | - | DEFAULT ((0)) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__JournalLi__Credi__3A81B327 | DEFAULT | acc.JournalLines | CreditAmount | - | - | - | - | DEFAULT ((0)) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_AccInbox_Processed | DEFAULT | msg.InboxMessages | ProcessedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_AccountingDb.sys.default_constraints (VERIFIED_RUNTIME) |
