# IdentityService — 18. Data Lifecycle (`Shop_IdentityDb`)

- **Luồng vòng đời chuẩn:** `Created → Active → Inactive (IsActive=0 / Status) → Archived (CHƯA TRIỂN KHAI) → Purged (CHƯA TRIỂN KHAI)`.
- **Hiện trạng xóa dữ liệu:** Không dùng cờ `IsDeleted`; các thực thể danh mục dùng vô hiệu hóa mềm `IsActive = 0`, chứng từ tài chính/audit giữ vĩnh viễn theo nguyên tắc bất biến.

| Table | Soft Delete / Deactivation | Audit Fields | Read/Write Pattern | Retention Policy |
| --- | --- | --- | --- | --- |
| iam.AuditLogs | None (Append-only or Hard/Status-based) | CreatedAtUtc | Append-Only (Immutable Trigger) | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.AuthorizationAuditLogs | None (Append-only or Hard/Status-based) | CreatedAtUtc | Append-Only (Immutable Trigger) | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.DataScopes | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Ecosystems | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.LoginAuditLogs | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Menus | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.MigrationHistory | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Modules | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.OrganizationIndustries | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Organizations | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.PasswordHistories | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.PasswordResetTokens | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Permissions | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.RefreshTokens | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Resources | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.RoleDataScopes | IsActive Flag (Logical Deactivation) | UpdatedAtUtc, UpdatedBy | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.RolePermissions | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Roles | IsActive Flag (Logical Deactivation) | CreatedAtUtc, CreatedBy, UpdatedAtUtc, UpdatedBy | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.SecurityPolicies | IsActive Flag (Logical Deactivation) | CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserBranches | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserDataScopes | IsActive Flag (Logical Deactivation) | UpdatedAtUtc, UpdatedBy | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserMfaMethods | None (Append-only or Hard/Status-based) | CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserPermissions | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserRecoveryCodes | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserRoles | IsActive Flag (Logical Deactivation) | CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserRoleScopes | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.Users | IsActive Flag (Logical Deactivation) | CreatedAtUtc, CreatedBy, UpdatedAtUtc, UpdatedBy | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserSessions | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserTenants | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| iam.UserWarehouses | IsActive Flag (Logical Deactivation) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| msg.OutboxMessages | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
