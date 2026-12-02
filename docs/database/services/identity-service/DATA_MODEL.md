# IdentityService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Identity, Authentication, Multi-Org Tenancy, RBAC/ABAC Authorization & Security Audit
- **Aggregate Roots chính:** `iam.Organizations`, `iam.Roles`, `iam.Users`.
- Toàn bộ thực thể thuộc miền `IdentityService` được cô lập hoàn toàn trong `Shop_IdentityDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **26** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (47):** `iam.usp_Admin_GetOverview`, `iam.usp_Audit_WriteSecurityEvent`, `iam.usp_AuditLog_GetPaged`, `iam.usp_Auth_ChangePassword`, `iam.usp_Auth_ConsumeResetToken`, `iam.usp_Auth_CreateResetToken`, `iam.usp_Auth_CreateSessionAndRefreshToken`, `iam.usp_Auth_GetUserByNormalizedUsername`, `iam.usp_Auth_GetUserRoles`, `iam.usp_Auth_LogoutByTokenHash`, `iam.usp_Auth_RecordLoginFailure`, `iam.usp_Auth_RecordLoginSuccess`, `iam.usp_Auth_RotateRefreshToken`, `iam.usp_CheckPermission`, `iam.usp_DataScope_GetAll`, `iam.usp_GetUserMenus`, `iam.usp_GetUserPermissions`, `iam.usp_GetUserPermissionsByScope`, `iam.usp_GrantUserRoleScoped`, `iam.usp_Mfa_ConsumeRecoveryCode`, `iam.usp_Mfa_Disable`, `iam.usp_Mfa_GetByUser`, `iam.usp_Mfa_SaveRecoveryCode`, `iam.usp_Mfa_UpsertTotp`, `iam.usp_Organization_GetAll` ...
  - **Table-Valued Parameters (4):** `iam.tt_CodeList`, `iam.tt_GuidList`, `iam.tt_PermissionCodeList`, `iam.tt_RoleDataScopeList`
  - **Views (3):** `iam.vwUserMenus`, `iam.vwUserPermissions`, `iam.vwUserPermissionsScoped`
  - **Functions (0):** None
  - **Triggers (1):** `iam.TR_IAM_AuthAuditLogs_Immutable ON AuthorizationAuditLogs`

## 19. Master Data
| Table | Mô tả nghiệp vụ | Tenant Isolation | Approx Rows |
| --- | --- | --- | --- |
| iam.Ecosystems | Định nghĩa hệ sinh thái liên chuỗi (VD: ELITE Group) cho phép SSO khách hàng và ví điểm chung. | Shared / Child-via-FK / Global | 1 |
| iam.Organizations | Nguồn chân lý (Source of Truth) cho danh sách tổ chức/cửa hàng (8 cửa hàng đơn ngành + HQ), chế độ xác thực khách hàng (ISOLATED/ECOSYSTEM_SSO). | OrganizationId Column (App/SP Filter) | 11 |
| iam.Users | Lưu thông tin tài khoản người dùng (STAFF và CUSTOMER), mật khẩu PBKDF2, trạng thái khóa, PermissionVersion và liên kết cửa hàng/hệ sinh thái. | OrganizationId Column (App/SP Filter) | 19 |


## 20. Reference Data
_Không có đối tượng phát hiện (Not Applicable / None Verified)._
