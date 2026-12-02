# AccountingService — 15. Index Specification (`Shop_AccountingDb`)

> Tổng số Index đã xác minh: **9** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK__ChartOfA__38D0C56BC019175C | acc.ChartOfAccounts | AccountCode | - | AccountCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__JournalE__575A70DB0CF3269E | acc.JournalEntries | JournalEntryId | - | JournalEntryId ASC | YES | - | Primary Key Clustered/Lookup | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ__JournalE__F57A9DFCA93F333E | acc.JournalEntries | EntryNo | - | EntryNo ASC | YES | - | Unique Constraint Enforcement | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_JournalEntries_Org_Date | acc.JournalEntries | OrganizationId, EntryDate, CreatedAtUtc | - | OrganizationId ASC, EntryDate DESC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__JournalL__C4D84425DBDED869 | acc.JournalLines | JournalLineId | - | JournalLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_JournalLines_Entry | acc.JournalLines | JournalEntryId | - | JournalEntryId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_JournalLines_Account | acc.JournalLines | AccountCode | - | AccountCode ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__InboxMes__61A99C6CB5EFB07C | msg.InboxMessages | InboxId | - | InboxId ASC | YES | - | Primary Key Clustered/Lookup | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_AccInbox_MessageConsumer | msg.InboxMessages | MessageId, ConsumerName | - | MessageId ASC, ConsumerName ASC | YES | - | Unique Constraint Enforcement | Shop_AccountingDb.sys.indexes (VERIFIED_RUNTIME) |
