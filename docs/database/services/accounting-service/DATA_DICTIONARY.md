# AccountingService — 13. Data Dictionary Đầy đủ (`Shop_AccountingDb`)

> Bao phủ **100%** đối tượng phát hiện: **4 bảng** và **28 cột** (`VERIFIED_RUNTIME`).

## TBL-ACCOUNTING-CHARTOFACCOUNTS — `acc.ChartOfAccounts`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_AccountingDb` / `acc` / `ChartOfAccounts` |
| Entity Name / Owner Service | `ChartOfAccount` / `AccountingService` |
| Business Description | Hệ thống tài khoản kế toán Việt Nam chuẩn Thông tư 200 (111, 112, 131, 156, 331, 3331, 511, 521, 632...). |
| Data Classification / Aggregate Root | Reference / Master Data (TT200) / **No** |
| Primary Key / FKs / Indexes | `AccountCode` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `12` |
| DDL / Migration Source Paths | `SQL/Table/07_V6_AccountingDb_Level4.sql:L36` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AccountCode` | JournalLineInput.AccountCode | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ChartOfAccounts. | NOT NULL; PK | `CHA-001` | Shop_AccountingDb.sys.columns (acc.ChartOfAccounts.AccountCode, VERIFIED_RUNTIME) |
| 2 | `AccountName` | Dynamic / SP-mapped | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AccountName của thực thể ChartOfAccounts. | NOT NULL | `Mẫu ChartOfAccounts` | Shop_AccountingDb.sys.columns (acc.ChartOfAccounts.AccountName, VERIFIED_RUNTIME) |
| 3 | `AccountType` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AccountType của thực thể ChartOfAccounts. | NOT NULL | `sample_value` | Shop_AccountingDb.sys.columns (acc.ChartOfAccounts.AccountType, VERIFIED_RUNTIME) |
| 4 | `NormalSide` | Dynamic / SP-mapped | `string` | `VARCHAR(10)` | 10 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ NormalSide của thực thể ChartOfAccounts. | NOT NULL | `sample_value` | Shop_AccountingDb.sys.columns (acc.ChartOfAccounts.NormalSide, VERIFIED_RUNTIME) |
| 5 | `IsActive` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_AccountingDb.sys.columns (acc.ChartOfAccounts.IsActive, VERIFIED_RUNTIME) |

## TBL-ACCOUNTING-JOURNALENTRIES — `acc.JournalEntries`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_AccountingDb` / `acc` / `JournalEntries` |
| Entity Name / Owner Service | `JournalEntrie` / `AccountingService` |
| Business Description | Chứng từ bút toán Sổ cái tổng hợp (General Ledger Header), kiểm soát TotalDebit = TotalCredit. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `JournalEntryId` · FKs: 0 · UQs: 1 · CHECKs: 1 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `4` |
| DDL / Migration Source Paths | `SQL/Table/07_V6_AccountingDb_Level4.sql:L48` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `JournalEntryId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng JournalEntries. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_AccountingDb.sys.columns (acc.JournalEntries.JournalEntryId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | PostJournalRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_AccountingDb.sys.columns (acc.JournalEntries.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `EntryNo` | Dynamic / SP-mapped | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ EntryNo của thực thể JournalEntries. | NOT NULL; UNIQUE | `sample_value` | Shop_AccountingDb.sys.columns (acc.JournalEntries.EntryNo, VERIFIED_RUNTIME) |
| 4 | `EntryDate` | PostJournalRequest.EntryDate | `DateTime` | `DATE` | - | - | - | NO | (CONVERT([date],getdate())) | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ EntryDate của thực thể JournalEntries. | NOT NULL | `2026-11-28` | Shop_AccountingDb.sys.columns (acc.JournalEntries.EntryDate, VERIFIED_RUNTIME) |
| 5 | `SourceType` | PostJournalRequest.SourceType | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('MANUAL') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SourceType của thực thể JournalEntries. | NOT NULL | `sample_value` | Shop_AccountingDb.sys.columns (acc.JournalEntries.SourceType, VERIFIED_RUNTIME) |
| 6 | `ReferenceNo` | PostJournalRequest.ReferenceNo | `string?` | `NVARCHAR(80)` | 80 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReferenceNo của thực thể JournalEntries. | Optional | `sample_value` | Shop_AccountingDb.sys.columns (acc.JournalEntries.ReferenceNo, VERIFIED_RUNTIME) |
| 7 | `Description` | PostJournalRequest.Description | `string` | `NVARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể JournalEntries. | NOT NULL | `127.0.0.1` | Shop_AccountingDb.sys.columns (acc.JournalEntries.Description, VERIFIED_RUNTIME) |
| 8 | `TotalDebit` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TotalDebit của thực thể JournalEntries. | NOT NULL; CHECK ([TotalDebit]=[TotalCredit] AND [TotalDebit]>(0)) | `150000.00` | Shop_AccountingDb.sys.columns (acc.JournalEntries.TotalDebit, VERIFIED_RUNTIME) |
| 9 | `TotalCredit` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TotalCredit của thực thể JournalEntries. | NOT NULL; CHECK ([TotalDebit]=[TotalCredit] AND [TotalDebit]>(0)) | `150000.00` | Shop_AccountingDb.sys.columns (acc.JournalEntries.TotalCredit, VERIFIED_RUNTIME) |
| 10 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('POSTED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể JournalEntries. | NOT NULL | `ACTIVE` | Shop_AccountingDb.sys.columns (acc.JournalEntries.Status, VERIFIED_RUNTIME) |
| 11 | `CreatedBy` | PostJournalRequest.CreatedBy | `string` | `NVARCHAR(100)` | 100 | - | - | NO | (N'system') | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | NOT NULL | `sample_value` | Shop_AccountingDb.sys.columns (acc.JournalEntries.CreatedBy, VERIFIED_RUNTIME) |
| 12 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_AccountingDb.sys.columns (acc.JournalEntries.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-ACCOUNTING-JOURNALLINES — `acc.JournalLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_AccountingDb` / `acc` / `JournalLines` |
| Entity Name / Owner Service | `JournalLine` / `AccountingService` |
| Business Description | Dòng định khoản Nợ/Có chi tiết của từng bút toán. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `JournalLineId` · FKs: 2 · UQs: 0 · CHECKs: 1 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `15` |
| DDL / Migration Source Paths | `SQL/Table/07_V6_AccountingDb_Level4.sql:L69` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `JournalLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng JournalLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_AccountingDb.sys.columns (acc.JournalLines.JournalLineId, VERIFIED_RUNTIME) |
| 2 | `JournalEntryId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | acc.JournalEntries.JournalEntryId | - | IX | - | NO | Khóa ngoại tham chiếu tới acc.JournalEntries.JournalEntryId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_AccountingDb.sys.columns (acc.JournalLines.JournalEntryId, VERIFIED_RUNTIME) |
| 3 | `LineNum` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineNum của thực thể JournalLines. | NOT NULL | `1` | Shop_AccountingDb.sys.columns (acc.JournalLines.LineNum, VERIFIED_RUNTIME) |
| 4 | `AccountCode` | JournalLineInput.AccountCode | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | acc.ChartOfAccounts.AccountCode | - | IX | - | NO | Khóa ngoại tham chiếu tới acc.ChartOfAccounts.AccountCode. | NOT NULL | `JOU-001` | Shop_AccountingDb.sys.columns (acc.JournalLines.AccountCode, VERIFIED_RUNTIME) |
| 5 | `DebitAmount` | JournalLineInput.DebitAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DebitAmount của thực thể JournalLines. | NOT NULL; CHECK ([DebitAmount]>=(0) AND [CreditAmount]>=(0) AND ([DebitAmount]>(0) OR [CreditAmount]>(0))) | `150000.00` | Shop_AccountingDb.sys.columns (acc.JournalLines.DebitAmount, VERIFIED_RUNTIME) |
| 6 | `CreditAmount` | JournalLineInput.CreditAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CreditAmount của thực thể JournalLines. | NOT NULL; CHECK ([DebitAmount]>=(0) AND [CreditAmount]>=(0) AND ([DebitAmount]>(0) OR [CreditAmount]>(0))) | `150000.00` | Shop_AccountingDb.sys.columns (acc.JournalLines.CreditAmount, VERIFIED_RUNTIME) |
| 7 | `LineNumte` | Dynamic / SP-mapped | `string?` | `NVARCHAR(300)` | 300 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineNumte của thực thể JournalLines. | Optional | `sample_value` | Shop_AccountingDb.sys.columns (acc.JournalLines.LineNumte, VERIFIED_RUNTIME) |

## TBL-ACCOUNTING-INBOXMESSAGES — `msg.InboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_AccountingDb` / `msg` / `InboxMessages` |
| Entity Name / Owner Service | `InboxMessage` / `AccountingService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.InboxMessages thuộc AccountingService (Shop_AccountingDb). |
| Data Classification / Aggregate Root | Integration Data (Inbox) / **No** |
| Primary Key / FKs / Indexes | `InboxId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/07_V6_AccountingDb_Level4.sql:L24` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (4 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InboxId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng InboxMessages. | NOT NULL; PK | `1` | Shop_AccountingDb.sys.columns (msg.InboxMessages.InboxId, VERIFIED_RUNTIME) |
| 2 | `MessageId` | AccountingOrderPaidEvent.MessageId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_AccountingDb.sys.columns (msg.InboxMessages.MessageId, VERIFIED_RUNTIME) |
| 3 | `ConsumerName` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ConsumerName của thực thể InboxMessages. | NOT NULL; UNIQUE | `Mẫu InboxMessages` | Shop_AccountingDb.sys.columns (msg.InboxMessages.ConsumerName, VERIFIED_RUNTIME) |
| 4 | `ProcessedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ProcessedAtUtc của thực thể InboxMessages. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_AccountingDb.sys.columns (msg.InboxMessages.ProcessedAtUtc, VERIFIED_RUNTIME) |
