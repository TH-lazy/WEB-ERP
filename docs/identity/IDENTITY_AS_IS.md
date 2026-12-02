# IdentityService — Kiến trúc Hiện trạng (AS-IS Baseline & Post-Hardening V6.1)

> **Cập nhật**: `2026-11-26` · **Database**: `Shop_IdentityDb` (`iam`, `msg`) · **Port**: `:5101` (qua `ApiGateway :5100`)

## 1. Tổng quan Kiến trúc IAM
- **Stack**: ASP.NET Core 8.0, Dapper, **100% Stored Procedures (Zero Inline T-SQL)**, SQL Server (`Shop_IdentityDb`), `ERP.BuildingBlocks` (`AddErpSecurity`, `DynamicPermissionPolicyProvider`, `PermissionAuthorizationHandler`, `TenantContextMiddleware`, `TenantAuthPolicy`, `TotpHelper`, `InternalServiceTokenHelper`).
- **Ranh giới dữ liệu**: Chỉ `IdentityService (:5101)` truy cập `Shop_IdentityDb`. Các Business Service xác thực JWT cục bộ, tách hoàn toàn khỏi `SettingsService (:5106)` và `PlatformService (:5107)`.
- **Phân luồng Đa Cửa hàng**: 8 cửa hàng đơn ngành trên 16 cổng (`:5001..:5008` Storefront ↔ `:6001..:6008` Admin); `STAFF` cô lập 100% theo `OrganizationId` trong JWT; `CUSTOMER` hỗ trợ song song `ECOSYSTEM_SSO` (`ECO-ELITE-GROUP`) và `ISOLATED`.

## 2. Cơ sở dữ liệu `Shop_IdentityDb`
- **Core IAM**: `iam.Users` (+ `PermissionVersion`), `iam.Roles` (+ `IsSystemRole`, `OrganizationId`), `iam.Permissions` (48 mã chuẩn `{module}.{resource}.{action}`), `iam.Resources`, `iam.Modules`, `iam.Menus`, `iam.UserRoles`, `iam.RolePermissions`, `iam.UserPermissions` (`ALLOW`/`DENY` + `ExpiresAtUtc`).
- **Tenant & Data Scope**: `iam.Organizations`, `iam.Ecosystems`, `iam.OrganizationIndustries`, `iam.UserTenants`, `iam.DataScopes` (9 cấp), `iam.RoleDataScopes`, `iam.UserDataScopes`, `iam.UserWarehouses`, `iam.UserBranches`, **`iam.UserRoleScopes`** (gắn phạm vi theo từng `RoleAssignment`).
- **Session, MFA & Recovery**: `iam.UserSessions`, `iam.RefreshTokens` (Rotation + Reuse Attack Detection), **`iam.UserMfaMethods` (TOTP)**, **`iam.UserRecoveryCodes`**, **`iam.PasswordResetTokens`**.
- **Audit & Messaging**: `iam.AuthorizationAuditLogs` (+ `CorrelationId`, `Outcome`, **Append-Only Trigger `TR_IAM_AuthAuditLogs_Immutable`**), `msg.OutboxMessages` (được xử lý bởi `IdentityOutboxWorker`).
