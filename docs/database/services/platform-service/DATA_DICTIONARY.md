# PlatformService — 13. Data Dictionary Đầy đủ (`Shop_PlatformDb`)

> Bao phủ **100%** đối tượng phát hiện: **8 bảng** và **88 cột** (`VERIFIED_RUNTIME`).

## TBL-PLATFORM-STOREDFILES — `fil.StoredFiles`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `fil` / `StoredFiles` |
| Entity Name / Owner Service | `StoredFile` / `PlatformService` |
| Business Description | Metadata tệp tải lên (tên gốc, đường dẫn vật lý theo OrganizationId, SHA-256 hash, Soft Delete IsDeleted). |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `FileId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsDeleted (Soft Delete) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L71` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `FileId` | StoredFileDto.FileId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng StoredFiles. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (fil.StoredFiles.FileId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | NotificationEventRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (fil.StoredFiles.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `Category` | NotificationEventRequest.Category | `string` | `VARCHAR(40)` | 40 | - | - | NO | ('DOCUMENT') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Category của thực thể StoredFiles. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (fil.StoredFiles.Category, VERIFIED_RUNTIME) |
| 4 | `OriginalFileName` | StoredFileDto.OriginalFileName | `string` | `NVARCHAR(260)` | 260 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OriginalFileName của thực thể StoredFiles. | NOT NULL | `Mẫu StoredFiles` | Shop_PlatformDb.sys.columns (fil.StoredFiles.OriginalFileName, VERIFIED_RUNTIME) |
| 5 | `StoredPath` | StoredFileDto.StoredPath | `string` | `NVARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StoredPath của thực thể StoredFiles. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (fil.StoredFiles.StoredPath, VERIFIED_RUNTIME) |
| 6 | `ContentType` | StoredFileDto.ContentType | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ContentType của thực thể StoredFiles. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (fil.StoredFiles.ContentType, VERIFIED_RUNTIME) |
| 7 | `SizeBytes` | StoredFileDto.SizeBytes | `long` | `BIGINT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SizeBytes của thực thể StoredFiles. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (fil.StoredFiles.SizeBytes, VERIFIED_RUNTIME) |
| 8 | `Sha256Hash` | StoredFileDto.Sha256Hash | `string` | `VARCHAR(64)` | 64 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Sha256Hash của thực thể StoredFiles. | NOT NULL | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_PlatformDb.sys.columns (fil.StoredFiles.Sha256Hash, VERIFIED_RUNTIME) |
| 9 | `ReferenceType` | NotificationEventRequest.ReferenceType | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReferenceType của thực thể StoredFiles. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (fil.StoredFiles.ReferenceType, VERIFIED_RUNTIME) |
| 10 | `ReferenceId` | StoredFileDto.ReferenceId | `string?` | `NVARCHAR(80)` | 80 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReferenceId của thực thể StoredFiles. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (fil.StoredFiles.ReferenceId, VERIFIED_RUNTIME) |
| 11 | `UploadedBy` | StoredFileDto.UploadedBy | `string` | `NVARCHAR(100)` | 100 | - | - | NO | (N'system') | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (fil.StoredFiles.UploadedBy, VERIFIED_RUNTIME) |
| 12 | `IsDeleted` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | IX | - | NO | Cờ xóa mềm (Soft Delete: 1 = Đã xóa logic, 0 = Còn hiệu lực). | NOT NULL | `0 (false)` | Shop_PlatformDb.sys.columns (fil.StoredFiles.IsDeleted, VERIFIED_RUNTIME) |
| 13 | `CreatedAtUtc` | StoredFileDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (fil.StoredFiles.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PLATFORM-INBOXMESSAGES — `msg.InboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `msg` / `InboxMessages` |
| Entity Name / Owner Service | `InboxMessage` / `PlatformService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.InboxMessages thuộc PlatformService (Shop_PlatformDb). |
| Data Classification / Aggregate Root | Integration Data (Inbox) / **No** |
| Primary Key / FKs / Indexes | `InboxId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L31` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (4 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InboxId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng InboxMessages. | NOT NULL; PK | `1` | Shop_PlatformDb.sys.columns (msg.InboxMessages.InboxId, VERIFIED_RUNTIME) |
| 2 | `MessageId` | NotificationEventRequest.MessageId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (msg.InboxMessages.MessageId, VERIFIED_RUNTIME) |
| 3 | `ConsumerName` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ConsumerName của thực thể InboxMessages. | NOT NULL; UNIQUE | `Mẫu InboxMessages` | Shop_PlatformDb.sys.columns (msg.InboxMessages.ConsumerName, VERIFIED_RUNTIME) |
| 4 | `ProcessedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ProcessedAtUtc của thực thể InboxMessages. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (msg.InboxMessages.ProcessedAtUtc, VERIFIED_RUNTIME) |

## TBL-PLATFORM-NOTIFICATIONS — `ntf.Notifications`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `ntf` / `Notifications` |
| Entity Name / Owner Service | `Notification` / `PlatformService` |
| Business Description | Trung tâm thông báo in-app/hệ thống theo tổ chức và trạng thái đã đọc. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `NotificationId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `4` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L46` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `NotificationId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Notifications. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (ntf.Notifications.NotificationId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | NotificationEventRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (ntf.Notifications.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `RecipientRef` | NotificationEventRequest.RecipientRef | `string?` | `NVARCHAR(120)` | 120 | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (RecipientRef, không có Foreign Key vật lý). | Optional | `127.0.0.1` | Shop_PlatformDb.sys.columns (ntf.Notifications.RecipientRef, VERIFIED_RUNTIME) |
| 4 | `Channel` | NotificationEventRequest.Channel | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('IN_APP') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Channel của thực thể Notifications. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (ntf.Notifications.Channel, VERIFIED_RUNTIME) |
| 5 | `Category` | NotificationEventRequest.Category | `string` | `VARCHAR(40)` | 40 | - | - | NO | ('SYSTEM') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Category của thực thể Notifications. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (ntf.Notifications.Category, VERIFIED_RUNTIME) |
| 6 | `Severity` | NotificationEventRequest.Severity | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('INFO') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Severity của thực thể Notifications. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (ntf.Notifications.Severity, VERIFIED_RUNTIME) |
| 7 | `Title` | NotificationEventRequest.Title | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Title của thực thể Notifications. | NOT NULL | `Mẫu Notifications` | Shop_PlatformDb.sys.columns (ntf.Notifications.Title, VERIFIED_RUNTIME) |
| 8 | `Body` | NotificationEventRequest.Body | `string` | `NVARCHAR(1000)` | 1000 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Body của thực thể Notifications. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (ntf.Notifications.Body, VERIFIED_RUNTIME) |
| 9 | `ReferenceType` | NotificationEventRequest.ReferenceType | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReferenceType của thực thể Notifications. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (ntf.Notifications.ReferenceType, VERIFIED_RUNTIME) |
| 10 | `ReferenceNo` | NotificationEventRequest.ReferenceNo | `string?` | `NVARCHAR(80)` | 80 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReferenceNo của thực thể Notifications. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (ntf.Notifications.ReferenceNo, VERIFIED_RUNTIME) |
| 11 | `IsRead` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ IsRead của thực thể Notifications. | NOT NULL | `0 (false)` | Shop_PlatformDb.sys.columns (ntf.Notifications.IsRead, VERIFIED_RUNTIME) |
| 12 | `ReadAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReadAtUtc của thực thể Notifications. | Optional | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (ntf.Notifications.ReadAtUtc, VERIFIED_RUNTIME) |
| 13 | `DeliveryStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('DELIVERED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DeliveryStatus của thực thể Notifications. | NOT NULL | `ACTIVE` | Shop_PlatformDb.sys.columns (ntf.Notifications.DeliveryStatus, VERIFIED_RUNTIME) |
| 14 | `CreatedAtUtc` | StoredFileDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (ntf.Notifications.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PLATFORM-PLANS — `sub.Plans`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `sub` / `Plans` |
| Entity Name / Owner Service | `Plan` / `PlatformService` |
| Business Description | Danh mục các gói thuê bao SaaS (Starter, Growth, Enterprise) kèm giới hạn quota. |
| Data Classification / Aggregate Root | Master / Configuration Data / **No** |
| Primary Key / FKs / Indexes | `PlanCode` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `3` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L95` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PlanCode` | ChangePlanRequest.PlanCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Plans. | NOT NULL; PK | `PLA-001` | Shop_PlatformDb.sys.columns (sub.Plans.PlanCode, VERIFIED_RUNTIME) |
| 2 | `PlanName` | Dynamic / SP-mapped | `string` | `NVARCHAR(120)` | 120 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PlanName của thực thể Plans. | NOT NULL | `Mẫu Plans` | Shop_PlatformDb.sys.columns (sub.Plans.PlanName, VERIFIED_RUNTIME) |
| 3 | `Description` | Dynamic / SP-mapped | `string?` | `NVARCHAR(400)` | 400 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể Plans. | Optional | `127.0.0.1` | Shop_PlatformDb.sys.columns (sub.Plans.Description, VERIFIED_RUNTIME) |
| 4 | `PriceMonthlyVnd` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PriceMonthlyVnd của thực thể Plans. | NOT NULL | `150000.00` | Shop_PlatformDb.sys.columns (sub.Plans.PriceMonthlyVnd, VERIFIED_RUNTIME) |
| 5 | `MaxUsers` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((10)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MaxUsers của thực thể Plans. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.Plans.MaxUsers, VERIFIED_RUNTIME) |
| 6 | `MaxWarehouses` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((2)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MaxWarehouses của thực thể Plans. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.Plans.MaxWarehouses, VERIFIED_RUNTIME) |
| 7 | `MaxProducts` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((500)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MaxProducts của thực thể Plans. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.Plans.MaxProducts, VERIFIED_RUNTIME) |
| 8 | `MaxStorageMb` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1024)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MaxStorageMb của thực thể Plans. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.Plans.MaxStorageMb, VERIFIED_RUNTIME) |
| 9 | `IncludesAccounting` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IncludesAccounting của thực thể Plans. | NOT NULL | `0 (false)` | Shop_PlatformDb.sys.columns (sub.Plans.IncludesAccounting, VERIFIED_RUNTIME) |
| 10 | `IncludesWorkflow` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IncludesWorkflow của thực thể Plans. | NOT NULL | `0 (false)` | Shop_PlatformDb.sys.columns (sub.Plans.IncludesWorkflow, VERIFIED_RUNTIME) |
| 11 | `IncludesEcosystem` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IncludesEcosystem của thực thể Plans. | NOT NULL | `0 (false)` | Shop_PlatformDb.sys.columns (sub.Plans.IncludesEcosystem, VERIFIED_RUNTIME) |
| 12 | `SortOrder` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SortOrder của thực thể Plans. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.Plans.SortOrder, VERIFIED_RUNTIME) |
| 13 | `IsActive` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_PlatformDb.sys.columns (sub.Plans.IsActive, VERIFIED_RUNTIME) |

## TBL-PLATFORM-TENANTSUBSCRIPTIONS — `sub.TenantSubscriptions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `sub` / `TenantSubscriptions` |
| Entity Name / Owner Service | `TenantSubscription` / `PlatformService` |
| Business Description | Trạng thái đăng ký gói thuê bao hiện hành và chu kỳ thanh toán của từng doanh nghiệp. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `SubscriptionId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `8` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L115` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SubscriptionId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng TenantSubscriptions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.SubscriptionId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | NotificationEventRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `OrganizationCode` | ChangePlanRequest.OrganizationCode | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrganizationCode của thực thể TenantSubscriptions. | NOT NULL | `TEN-001` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.OrganizationCode, VERIFIED_RUNTIME) |
| 4 | `PlanCode` | ChangePlanRequest.PlanCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | sub.Plans.PlanCode | - | - | - | NO | Khóa ngoại tham chiếu tới sub.Plans.PlanCode. | NOT NULL | `TEN-001` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.PlanCode, VERIFIED_RUNTIME) |
| 5 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('ACTIVE') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể TenantSubscriptions. | NOT NULL | `ACTIVE` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.Status, VERIFIED_RUNTIME) |
| 6 | `BillingCycle` | ChangePlanRequest.BillingCycle | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('MONTHLY') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BillingCycle của thực thể TenantSubscriptions. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.BillingCycle, VERIFIED_RUNTIME) |
| 7 | `CurrentPeriodStartUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ CurrentPeriodStartUtc của thực thể TenantSubscriptions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.CurrentPeriodStartUtc, VERIFIED_RUNTIME) |
| 8 | `CurrentPeriodEndUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (dateadd(day,(30),sysutcdatetime())) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ CurrentPeriodEndUtc của thực thể TenantSubscriptions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.CurrentPeriodEndUtc, VERIFIED_RUNTIME) |
| 9 | `UsedUsers` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((3)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UsedUsers của thực thể TenantSubscriptions. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.UsedUsers, VERIFIED_RUNTIME) |
| 10 | `UsedWarehouses` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UsedWarehouses của thực thể TenantSubscriptions. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.UsedWarehouses, VERIFIED_RUNTIME) |
| 11 | `UsedProducts` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((20)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UsedProducts của thực thể TenantSubscriptions. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.UsedProducts, VERIFIED_RUNTIME) |
| 12 | `UsedStorageMb` | Dynamic / SP-mapped | `decimal` | `DECIMAL(10,2)` | - | 10 | 2 | NO | ((12.5)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UsedStorageMb của thực thể TenantSubscriptions. | NOT NULL | `150000.00` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.UsedStorageMb, VERIFIED_RUNTIME) |
| 13 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (sub.TenantSubscriptions.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PLATFORM-APPROVALACTIONS — `wf.ApprovalActions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `wf` / `ApprovalActions` |
| Entity Name / Owner Service | `ApprovalAction` / `PlatformService` |
| Business Description | Nhật ký hành động phê duyệt/từ chối theo từng bước. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ActionId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L178` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ActionId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng ApprovalActions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (wf.ApprovalActions.ActionId, VERIFIED_RUNTIME) |
| 2 | `RequestId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | wf.ApprovalRequests.RequestId | - | - | - | NO | Khóa ngoại tham chiếu tới wf.ApprovalRequests.RequestId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (wf.ApprovalActions.RequestId, VERIFIED_RUNTIME) |
| 3 | `LevelNo` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LevelNo của thực thể ApprovalActions. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (wf.ApprovalActions.LevelNo, VERIFIED_RUNTIME) |
| 4 | `Decision` | DecideApprovalRequest.Decision | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Decision của thực thể ApprovalActions. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalActions.Decision, VERIFIED_RUNTIME) |
| 5 | `Actor` | DecideApprovalRequest.Actor | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Actor của thực thể ApprovalActions. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalActions.Actor, VERIFIED_RUNTIME) |
| 6 | `Comment` | DecideApprovalRequest.Comment | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Comment của thực thể ApprovalActions. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalActions.Comment, VERIFIED_RUNTIME) |
| 7 | `ActionAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ActionAtUtc của thực thể ApprovalActions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (wf.ApprovalActions.ActionAtUtc, VERIFIED_RUNTIME) |

## TBL-PLATFORM-APPROVALREQUESTS — `wf.ApprovalRequests`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `wf` / `ApprovalRequests` |
| Entity Name / Owner Service | `ApprovalRequest` / `PlatformService` |
| Business Description | Yêu cầu phê duyệt chứng từ đang chờ hoặc đã xử lý. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `RequestId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc, UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `3` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L155` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (15 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RequestId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng ApprovalRequests. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.RequestId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | NotificationEventRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `WorkflowCode` | SubmitApprovalRequest.WorkflowCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | wf.WorkflowDefinitions.WorkflowCode | - | - | - | NO | Khóa ngoại tham chiếu tới wf.WorkflowDefinitions.WorkflowCode. | NOT NULL | `APP-001` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.WorkflowCode, VERIFIED_RUNTIME) |
| 4 | `DocumentNo` | SubmitApprovalRequest.DocumentNo | `string` | `NVARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DocumentNo của thực thể ApprovalRequests. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.DocumentNo, VERIFIED_RUNTIME) |
| 5 | `DocumentType` | Dynamic / SP-mapped | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DocumentType của thực thể ApprovalRequests. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.DocumentType, VERIFIED_RUNTIME) |
| 6 | `Amount` | SubmitApprovalRequest.Amount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Amount của thực thể ApprovalRequests. | NOT NULL | `150000.00` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.Amount, VERIFIED_RUNTIME) |
| 7 | `Summary` | SubmitApprovalRequest.Summary | `string` | `NVARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Summary của thực thể ApprovalRequests. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.Summary, VERIFIED_RUNTIME) |
| 8 | `RequestedBy` | SubmitApprovalRequest.RequestedBy | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequestedBy của thực thể ApprovalRequests. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.RequestedBy, VERIFIED_RUNTIME) |
| 9 | `CurrentLevel` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CurrentLevel của thực thể ApprovalRequests. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.CurrentLevel, VERIFIED_RUNTIME) |
| 10 | `TotalLevels` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TotalLevels của thực thể ApprovalRequests. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.TotalLevels, VERIFIED_RUNTIME) |
| 11 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('PENDING') | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Status của thực thể ApprovalRequests. | NOT NULL | `ACTIVE` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.Status, VERIFIED_RUNTIME) |
| 12 | `DecisionNotes` | Dynamic / SP-mapped | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DecisionNotes của thực thể ApprovalRequests. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.DecisionNotes, VERIFIED_RUNTIME) |
| 13 | `LastActor` | Dynamic / SP-mapped | `string?` | `NVARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastActor của thực thể ApprovalRequests. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.LastActor, VERIFIED_RUNTIME) |
| 14 | `CreatedAtUtc` | StoredFileDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.CreatedAtUtc, VERIFIED_RUNTIME) |
| 15 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PlatformDb.sys.columns (wf.ApprovalRequests.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PLATFORM-WORKFLOWDEFINITIONS — `wf.WorkflowDefinitions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PlatformDb` / `wf` / `WorkflowDefinitions` |
| Entity Name / Owner Service | `WorkflowDefinition` / `PlatformService` |
| Business Description | Định nghĩa quy trình phê duyệt theo loại chứng từ và ngưỡng giá trị. |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `DefinitionId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `3` |
| DDL / Migration Source Paths | `SQL/Table/06_V6_PlatformDb_Level4.sql:L139` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `DefinitionId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng WorkflowDefinitions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.DefinitionId, VERIFIED_RUNTIME) |
| 2 | `WorkflowCode` | SubmitApprovalRequest.WorkflowCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ WorkflowCode của thực thể WorkflowDefinitions. | NOT NULL; UNIQUE | `WOR-001` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.WorkflowCode, VERIFIED_RUNTIME) |
| 3 | `WorkflowName` | Dynamic / SP-mapped | `string` | `NVARCHAR(160)` | 160 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WorkflowName của thực thể WorkflowDefinitions. | NOT NULL | `Mẫu WorkflowDefinitions` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.WorkflowName, VERIFIED_RUNTIME) |
| 4 | `DocumentType` | Dynamic / SP-mapped | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DocumentType của thực thể WorkflowDefinitions. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.DocumentType, VERIFIED_RUNTIME) |
| 5 | `ThresholdAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ThresholdAmount của thực thể WorkflowDefinitions. | NOT NULL | `150000.00` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.ThresholdAmount, VERIFIED_RUNTIME) |
| 6 | `TotalLevels` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TotalLevels của thực thể WorkflowDefinitions. | NOT NULL | `1` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.TotalLevels, VERIFIED_RUNTIME) |
| 7 | `Level1Role` | Dynamic / SP-mapped | `string` | `VARCHAR(60)` | 60 | - | - | NO | ('STORE_MANAGER') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Level1Role của thực thể WorkflowDefinitions. | NOT NULL | `sample_value` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.Level1Role, VERIFIED_RUNTIME) |
| 8 | `Level2Role` | Dynamic / SP-mapped | `string?` | `VARCHAR(60)` | 60 | - | - | YES | ('FINANCE_DIRECTOR') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Level2Role của thực thể WorkflowDefinitions. | Optional | `sample_value` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.Level2Role, VERIFIED_RUNTIME) |
| 9 | `IsActive` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_PlatformDb.sys.columns (wf.WorkflowDefinitions.IsActive, VERIFIED_RUNTIME) |
