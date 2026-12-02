# AccountingService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_AccountingDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    acc_ChartOfAccounts {
        varchar AccountCode PK
        nvarchar AccountName
        varchar AccountType
        varchar NormalSide
        bit IsActive
    }
    acc_JournalEntries {
        uniqueidentifier JournalEntryId PK
        uniqueidentifier OrganizationId
        varchar EntryNo
        date EntryDate
        varchar SourceType
        varchar Status
    }
    acc_JournalLines {
        uniqueidentifier JournalLineId PK
        uniqueidentifier JournalEntryId FK
        int LineNum
        varchar AccountCode FK
        decimal DebitAmount
    }
    msg_InboxMessages {
        bigint InboxId PK
        uniqueidentifier MessageId
        varchar ConsumerName
        datetime2 ProcessedAtUtc
    }
    acc_ChartOfAccounts ||--}| acc_JournalLines : "AccountCode"
    acc_JournalEntries ||--}| acc_JournalLines : "JournalEntryId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (2 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| acc.JournalLines | AccountCode | acc.ChartOfAccounts | AccountCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| acc.JournalLines | JournalEntryId | acc.JournalEntries | JournalEntryId | 1..N : 1 | No | Physical FK | NO_ACTION |
