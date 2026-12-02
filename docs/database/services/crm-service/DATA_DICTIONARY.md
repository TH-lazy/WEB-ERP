# CrmService — 13. Data Dictionary Đầy đủ (`Shop_CrmDb`)

> Bao phủ **100%** đối tượng phát hiện: **8 bảng** và **70 cột** (`VERIFIED_RUNTIME`).

## TBL-CRM-CUSTOMERDEBTS — `crm.CustomerDebts`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `crm` / `CustomerDebts` |
| Entity Name / Owner Service | `CustomerDebt` / `CrmService` |
| Business Description | Công nợ phải thu khách hàng (Accounts Receivable) tự động mở khi đơn B2B thanh toán một phần. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `DebtId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/Purchase_Crm_01_Tables.sql:L222` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `DebtId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng CustomerDebts. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.CustomerDebts.DebtId, VERIFIED_RUNTIME) |
| 2 | `CustomerId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | crm.Customers.CustomerId | - | - | - | NO | Khóa ngoại tham chiếu tới crm.Customers.CustomerId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.CustomerDebts.CustomerId, VERIFIED_RUNTIME) |
| 3 | `RefOrderNo` | AdjustLoyaltyRequest.RefOrderNo | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefOrderNo của thực thể CustomerDebts. | NOT NULL | `sample_value` | Shop_CrmDb.sys.columns (crm.CustomerDebts.RefOrderNo, VERIFIED_RUNTIME) |
| 4 | `OriginalAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OriginalAmount của thực thể CustomerDebts. | NOT NULL | `150000.00` | Shop_CrmDb.sys.columns (crm.CustomerDebts.OriginalAmount, VERIFIED_RUNTIME) |
| 5 | `PaidAmount` | OrderPaidEventRequest.PaidAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaidAmount của thực thể CustomerDebts. | NOT NULL | `150000.00` | Shop_CrmDb.sys.columns (crm.CustomerDebts.PaidAmount, VERIFIED_RUNTIME) |
| 6 | `RemainingAmount` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(19,2)` | - | 19 | 2 | YES | - | - | - | - | - | COMPUTED(([OriginalAmount]-[PaidAmount])) | NO | Cột tính toán tự động (Computed Column): ([OriginalAmount]-[PaidAmount]). | Optional | `150000.00` | Shop_CrmDb.sys.columns (crm.CustomerDebts.RemainingAmount, VERIFIED_RUNTIME) |
| 7 | `DueDate` | Dynamic / SP-mapped | `DateTime?` | `DATE` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DueDate của thực thể CustomerDebts. | Optional | `2026-11-28` | Shop_CrmDb.sys.columns (crm.CustomerDebts.DueDate, VERIFIED_RUNTIME) |
| 8 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('OPEN') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể CustomerDebts. | NOT NULL | `ACTIVE` | Shop_CrmDb.sys.columns (crm.CustomerDebts.Status, VERIFIED_RUNTIME) |
| 9 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CrmDb.sys.columns (crm.CustomerDebts.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-CRM-CUSTOMERGROUPS — `crm.CustomerGroups`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `crm` / `CustomerGroups` |
| Entity Name / Owner Service | `CustomerGroup` / `CrmService` |
| Business Description | Nhóm khách hàng kèm tỷ lệ chiết khấu mặc định. |
| Data Classification / Aggregate Root | Reference Data / **No** |
| Primary Key / FKs / Indexes | `GroupId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `6` |
| DDL / Migration Source Paths | `SQL/Table/Purchase_Crm_01_Tables.sql:L133` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `GroupId` | CreateCustomerRequest.GroupId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng CustomerGroups. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.CustomerGroups.GroupId, VERIFIED_RUNTIME) |
| 2 | `GroupCode` | CreateCustomerGroupRequest.GroupCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ GroupCode của thực thể CustomerGroups. | NOT NULL; UNIQUE | `CUS-001` | Shop_CrmDb.sys.columns (crm.CustomerGroups.GroupCode, VERIFIED_RUNTIME) |
| 3 | `GroupName` | CreateCustomerGroupRequest.GroupName | `string` | `NVARCHAR(150)` | 150 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ GroupName của thực thể CustomerGroups. | NOT NULL | `Mẫu CustomerGroups` | Shop_CrmDb.sys.columns (crm.CustomerGroups.GroupName, VERIFIED_RUNTIME) |
| 4 | `DiscountPercent` | CreateCustomerGroupRequest.DiscountPercent | `decimal` | `DECIMAL(5,2)` | - | 5 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DiscountPercent của thực thể CustomerGroups. | NOT NULL | `150000.00` | Shop_CrmDb.sys.columns (crm.CustomerGroups.DiscountPercent, VERIFIED_RUNTIME) |
| 5 | `MinPoints` | CreateCustomerGroupRequest.MinPoints | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MinPoints của thực thể CustomerGroups. | NOT NULL | `1` | Shop_CrmDb.sys.columns (crm.CustomerGroups.MinPoints, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateCustomerGroupRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CrmDb.sys.columns (crm.CustomerGroups.IsActive, VERIFIED_RUNTIME) |

## TBL-CRM-CUSTOMERS — `crm.Customers`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `crm` / `Customers` |
| Entity Name / Owner Service | `Customer` / `CrmService` |
| Business Description | Hồ sơ khách hàng (B2C/B2B, SĐT, Email, CCCD/IdentityNo, MST, công ty, hạn mức công nợ, hạng thành viên). |
| Data Classification / Aggregate Root | Master Data (PII) / **Yes** |
| Primary Key / FKs / Indexes | `CustomerId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `5` |
| DDL / Migration Source Paths | `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L294`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L1053`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L1055`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L1057`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L1059` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (19 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `CustomerId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Customers. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.Customers.CustomerId, VERIFIED_RUNTIME) |
| 2 | `CustomerCode` | CreateCustomerRequest.CustomerCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ CustomerCode của thực thể Customers. | NOT NULL; UNIQUE | `CUS-001` | Shop_CrmDb.sys.columns (crm.Customers.CustomerCode, VERIFIED_RUNTIME) |
| 3 | `FullName` | CreateCustomerRequest.FullName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ FullName của thực thể Customers. | NOT NULL | `Mẫu Customers` | Shop_CrmDb.sys.columns (crm.Customers.FullName, VERIFIED_RUNTIME) |
| 4 | `Phone` | CreateCustomerRequest.Phone | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | IX | - | YES | Thuộc tính nghiệp vụ Phone của thực thể Customers. | Optional | `0900-000-001` | Shop_CrmDb.sys.columns (crm.Customers.Phone, VERIFIED_RUNTIME) |
| 5 | `Email` | CreateCustomerRequest.Email | `string?` | `VARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ Email của thực thể Customers. | Optional | `user.sample@example.local` | Shop_CrmDb.sys.columns (crm.Customers.Email, VERIFIED_RUNTIME) |
| 6 | `GroupId` | CreateCustomerRequest.GroupId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | crm.CustomerGroups.GroupId | - | - | - | NO | Khóa ngoại tham chiếu tới crm.CustomerGroups.GroupId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.Customers.GroupId, VERIFIED_RUNTIME) |
| 7 | `AddressLine` | CreateCustomerRequest.AddressLine | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ AddressLine của thực thể Customers. | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.Customers.AddressLine, VERIFIED_RUNTIME) |
| 8 | `IsActive` | UpdateCustomerGroupRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CrmDb.sys.columns (crm.Customers.IsActive, VERIFIED_RUNTIME) |
| 9 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CrmDb.sys.columns (crm.Customers.CreatedAtUtc, VERIFIED_RUNTIME) |
| 10 | `OrganizationId` | CreateCustomerRequest.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.Customers.OrganizationId, VERIFIED_RUNTIME) |
| 11 | `IdentityNo` | CreateCustomerRequest.IdentityNo | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ IdentityNo của thực thể Customers. | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.Customers.IdentityNo, VERIFIED_RUNTIME) |
| 12 | `CustomerType` | CreateCustomerRequest.CustomerType | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('INDIVIDUAL') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CustomerType của thực thể Customers. | NOT NULL | `sample_value` | Shop_CrmDb.sys.columns (crm.Customers.CustomerType, VERIFIED_RUNTIME) |
| 13 | `Notes` | CreateCustomerRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể Customers. | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.Customers.Notes, VERIFIED_RUNTIME) |
| 14 | `CompanyName` | CreateCustomerRequest.CompanyName | `string?` | `NVARCHAR(250)` | 250 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CompanyName của thực thể Customers. | Optional | `Mẫu Customers` | Shop_CrmDb.sys.columns (crm.Customers.CompanyName, VERIFIED_RUNTIME) |
| 15 | `TaxCode` | CreateCustomerRequest.TaxCode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ TaxCode của thực thể Customers. | Optional | `CUS-001` | Shop_CrmDb.sys.columns (crm.Customers.TaxCode, VERIFIED_RUNTIME) |
| 16 | `InvoiceEmail` | CreateCustomerRequest.InvoiceEmail | `string?` | `VARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ InvoiceEmail của thực thể Customers. | Optional | `user.sample@example.local` | Shop_CrmDb.sys.columns (crm.Customers.InvoiceEmail, VERIFIED_RUNTIME) |
| 17 | `CreditLimit` | CreateCustomerRequest.CreditLimit | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CreditLimit của thực thể Customers. | NOT NULL | `150000.00` | Shop_CrmDb.sys.columns (crm.Customers.CreditLimit, VERIFIED_RUNTIME) |
| 18 | `LoyaltyTier` | CreateCustomerRequest.LoyaltyTier | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('BRONZE') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LoyaltyTier của thực thể Customers. | NOT NULL | `sample_value` | Shop_CrmDb.sys.columns (crm.Customers.LoyaltyTier, VERIFIED_RUNTIME) |
| 19 | `PreferenceNotes` | CreateCustomerRequest.PreferenceNotes | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PreferenceNotes của thực thể Customers. | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.Customers.PreferenceNotes, VERIFIED_RUNTIME) |

## TBL-CRM-ECOSYSTEMLOYALTYLEDGER — `crm.EcosystemLoyaltyLedger`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `crm` / `EcosystemLoyaltyLedger` |
| Entity Name / Owner Service | `EcosystemLoyaltyLedger` / `CrmService` |
| Business Description | Sổ cái giao dịch điểm thưởng liên chuỗi phục vụ đối soát bù trừ (Inter-store Settlement). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `LedgerId` · FKs: 1 · UQs: 0 · CHECKs: 1 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `4` |
| DDL / Migration Source Paths | `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql:L336` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `LedgerId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng EcosystemLoyaltyLedger. | NOT NULL; PK | `1` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.LedgerId, VERIFIED_RUNTIME) |
| 2 | `WalletId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | crm.EcosystemLoyaltyWallets.WalletId | - | - | - | NO | Khóa ngoại tham chiếu tới crm.EcosystemLoyaltyWallets.WalletId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.WalletId, VERIFIED_RUNTIME) |
| 3 | `EcosystemId` | EcosystemLoyaltyTransactRequest.EcosystemId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã hệ sinh thái liên chuỗi (tham chiếu logic tới Shop_IdentityDb.iam.Ecosystems). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.EcosystemId, VERIFIED_RUNTIME) |
| 4 | `SourceOrganizationId` | EcosystemLoyaltyTransactRequest.SourceOrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ SourceOrganizationId của thực thể EcosystemLoyaltyLedger. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.SourceOrganizationId, VERIFIED_RUNTIME) |
| 5 | `SourceOrganizationCode` | EcosystemLoyaltyTransactRequest.SourceOrganizationCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SourceOrganizationCode của thực thể EcosystemLoyaltyLedger. | NOT NULL | `ECO-001` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.SourceOrganizationCode, VERIFIED_RUNTIME) |
| 6 | `OrderRef` | EcosystemLoyaltyTransactRequest.OrderRef | `string?` | `VARCHAR(60)` | 60 | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (OrderRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.OrderRef, VERIFIED_RUNTIME) |
| 7 | `TxnType` | AdjustLoyaltyRequest.TxnType | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TxnType của thực thể EcosystemLoyaltyLedger. | NOT NULL; CHECK ([TxnType]='ADJUST' OR [TxnType]='REDEEM' OR [TxnType]='EARN') | `sample_value` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.TxnType, VERIFIED_RUNTIME) |
| 8 | `PointsDelta` | AdjustLoyaltyRequest.PointsDelta | `int` | `INT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PointsDelta của thực thể EcosystemLoyaltyLedger. | NOT NULL | `1` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.PointsDelta, VERIFIED_RUNTIME) |
| 9 | `VndEquivalent` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VndEquivalent của thực thể EcosystemLoyaltyLedger. | NOT NULL | `150000.00` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.VndEquivalent, VERIFIED_RUNTIME) |
| 10 | `SettlementStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('PENDING') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettlementStatus của thực thể EcosystemLoyaltyLedger. | NOT NULL | `ACTIVE` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.SettlementStatus, VERIFIED_RUNTIME) |
| 11 | `Notes` | CreateCustomerRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể EcosystemLoyaltyLedger. | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.Notes, VERIFIED_RUNTIME) |
| 12 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyLedger.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-CRM-ECOSYSTEMLOYALTYWALLETS — `crm.EcosystemLoyaltyWallets`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `crm` / `EcosystemLoyaltyWallets` |
| Entity Name / Owner Service | `EcosystemLoyaltyWallet` / `CrmService` |
| Business Description | Ví điểm thưởng liên chuỗi (Ecosystem-wide) dùng chung giữa các cửa hàng thuộc cùng Ecosystem. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `WalletId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `2` |
| DDL / Migration Source Paths | `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql:L318` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `WalletId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng EcosystemLoyaltyWallets. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.WalletId, VERIFIED_RUNTIME) |
| 2 | `EcosystemId` | EcosystemLoyaltyTransactRequest.EcosystemId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Mã hệ sinh thái liên chuỗi (tham chiếu logic tới Shop_IdentityDb.iam.Ecosystems). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.EcosystemId, VERIFIED_RUNTIME) |
| 3 | `CustomerIdentityRef` | EcosystemLoyaltyTransactRequest.CustomerIdentityRef | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Mã tham chiếu logic xuyên Microservice (CustomerIdentityRef, không có Foreign Key vật lý). | NOT NULL; UNIQUE | `sample_value` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.CustomerIdentityRef, VERIFIED_RUNTIME) |
| 4 | `CustomerName` | EcosystemLoyaltyTransactRequest.CustomerName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ CustomerName của thực thể EcosystemLoyaltyWallets. | NOT NULL | `Mẫu EcosystemLoyaltyWallets` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.CustomerName, VERIFIED_RUNTIME) |
| 5 | `Phone` | CreateCustomerRequest.Phone | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ Phone của thực thể EcosystemLoyaltyWallets. | Optional | `0900-000-001` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.Phone, VERIFIED_RUNTIME) |
| 6 | `PointsBalance` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PointsBalance của thực thể EcosystemLoyaltyWallets. | NOT NULL | `1` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.PointsBalance, VERIFIED_RUNTIME) |
| 7 | `LifetimePoints` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LifetimePoints của thực thể EcosystemLoyaltyWallets. | NOT NULL | `1` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.LifetimePoints, VERIFIED_RUNTIME) |
| 8 | `TierName` | Dynamic / SP-mapped | `string` | `NVARCHAR(50)` | 50 | - | - | NO | (N'VIP Kim Cương') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TierName của thực thể EcosystemLoyaltyWallets. | NOT NULL | `Mẫu EcosystemLoyaltyWallets` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.TierName, VERIFIED_RUNTIME) |
| 9 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CrmDb.sys.columns (crm.EcosystemLoyaltyWallets.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-CRM-LOYALTYTXNS — `crm.LoyaltyTxns`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `crm` / `LoyaltyTxns` |
| Entity Name / Owner Service | `LoyaltyTxn` / `CrmService` |
| Business Description | Lịch sử giao dịch cộng/trừ điểm thưởng cấp cửa hàng. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `LoyaltyTxnId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/Purchase_Crm_01_Tables.sql:L207` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `LoyaltyTxnId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng LoyaltyTxns. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.LoyaltyTxns.LoyaltyTxnId, VERIFIED_RUNTIME) |
| 2 | `WalletId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | crm.LoyaltyWallets.WalletId | - | - | - | NO | Khóa ngoại tham chiếu tới crm.LoyaltyWallets.WalletId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.LoyaltyTxns.WalletId, VERIFIED_RUNTIME) |
| 3 | `TxnType` | AdjustLoyaltyRequest.TxnType | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TxnType của thực thể LoyaltyTxns. | NOT NULL | `sample_value` | Shop_CrmDb.sys.columns (crm.LoyaltyTxns.TxnType, VERIFIED_RUNTIME) |
| 4 | `PointsDelta` | AdjustLoyaltyRequest.PointsDelta | `int` | `INT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PointsDelta của thực thể LoyaltyTxns. | NOT NULL | `1` | Shop_CrmDb.sys.columns (crm.LoyaltyTxns.PointsDelta, VERIFIED_RUNTIME) |
| 5 | `RefOrderNo` | AdjustLoyaltyRequest.RefOrderNo | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefOrderNo của thực thể LoyaltyTxns. | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.LoyaltyTxns.RefOrderNo, VERIFIED_RUNTIME) |
| 6 | `Notes` | CreateCustomerRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể LoyaltyTxns. | Optional | `sample_value` | Shop_CrmDb.sys.columns (crm.LoyaltyTxns.Notes, VERIFIED_RUNTIME) |
| 7 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CrmDb.sys.columns (crm.LoyaltyTxns.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-CRM-LOYALTYWALLETS — `crm.LoyaltyWallets`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `crm` / `LoyaltyWallets` |
| Entity Name / Owner Service | `LoyaltyWallet` / `CrmService` |
| Business Description | Ví điểm thưởng cấp cửa hàng gắn 1-1 với khách hàng. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `WalletId` · FKs: 1 · UQs: 1 · CHECKs: 1 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `5` |
| DDL / Migration Source Paths | `SQL/Table/Purchase_Crm_01_Tables.sql:L194` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `WalletId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng LoyaltyWallets. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.LoyaltyWallets.WalletId, VERIFIED_RUNTIME) |
| 2 | `CustomerId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | crm.Customers.CustomerId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới crm.Customers.CustomerId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (crm.LoyaltyWallets.CustomerId, VERIFIED_RUNTIME) |
| 3 | `PointBalance` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PointBalance của thực thể LoyaltyWallets. | NOT NULL; CHECK ([PointBalance]>=(0)) | `1` | Shop_CrmDb.sys.columns (crm.LoyaltyWallets.PointBalance, VERIFIED_RUNTIME) |
| 4 | `LifetimePoints` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LifetimePoints của thực thể LoyaltyWallets. | NOT NULL | `1` | Shop_CrmDb.sys.columns (crm.LoyaltyWallets.LifetimePoints, VERIFIED_RUNTIME) |
| 5 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CrmDb.sys.columns (crm.LoyaltyWallets.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-CRM-INBOXMESSAGES — `msg.InboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CrmDb` / `msg` / `InboxMessages` |
| Entity Name / Owner Service | `InboxMessage` / `CrmService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.InboxMessages thuộc CrmService (Shop_CrmDb). |
| Data Classification / Aggregate Root | Integration Data (Inbox) / **No** |
| Primary Key / FKs / Indexes | `MessageId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `3` |
| DDL / Migration Source Paths | `SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L24` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (3 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `MessageId` | OrderPaidEventRequest.MessageId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CrmDb.sys.columns (msg.InboxMessages.MessageId, VERIFIED_RUNTIME) |
| 2 | `EventName` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EventName của thực thể InboxMessages. | NOT NULL | `Mẫu InboxMessages` | Shop_CrmDb.sys.columns (msg.InboxMessages.EventName, VERIFIED_RUNTIME) |
| 3 | `ProcessedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ProcessedAtUtc của thực thể InboxMessages. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CrmDb.sys.columns (msg.InboxMessages.ProcessedAtUtc, VERIFIED_RUNTIME) |
