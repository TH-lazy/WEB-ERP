# IdentityService — Báo cáo Phân tích Khoảng trống (Gap Analysis & Closure Log V6.1)

> **Cập nhật**: `2026-11-26` · Toàn bộ các lỗ hổng P0 và phần lớn P1 phát hiện trong đợt Audit Read-Only đã được khắc phục dứt điểm trong bản nâng cấp **V6.1**.

| Mã Gap | Mức độ | Mô tả lỗ hổng phát hiện lúc Audit | Trạng thái sau V6.1 | Bằng chứng khắc phục |
| :--- | :---: | :--- | :---: | :--- |
| **P0-1** | Critical | `GET /api/auth/permissions/{userId}` và `/menus/{userId}` thiếu `[Authorize]` | **CLOSED** | `AuthController.cs` gắn `[Authorize]` + kiểm tra `self \|\| identity.users.manage` |
| **P0-2** | Critical | Plaintext password fallback trong `VerifyPassword` & SA password hardcode trong `appsettings.json` | **CLOSED** | `JwtTokenService.cs` bỏ hoàn toàn plaintext; chuyển `Trusted_Connection=True`; thêm CI gate chặn SA password |
| **P0-3** | Critical | `RefreshTokenAsync` làm mất `OrganizationId`/`AccountType` (`CUSTOMER` biến thành `STAFF`) | **CLOSED** | `08_V6_Iam_Security_Hardening.sql` (`usp_Auth_RotateRefreshToken`) & `AuthService.cs` tái nạp đủ toàn bộ claims + `SessionId` |
| **P0-4** | Critical | `Accounting`, `Platform`, `CrmEvents`, `Inventory/restock` dùng `[Authorize]` trần & `Orders/GetById` thiếu tenant check | **CLOSED** | Thêm 9 mã quyền chuẩn `accounting.*`/`platform.*`/`internal.system`, gắn policy chặt & kiểm tra tenant ownership |
| **P0-5** | Critical | Frontend offline demo login chạy cả trên build Production & Logout không gọi `/api/auth/logout` | **CLOSED** | `TenantAuthContext.jsx` chặn offline fallback khi `import.meta.env.PROD`, lưu Refresh Token & gọi `/api/auth/logout` |
| **P1-1** | High | Thiếu chống Self-Escalation / Privilege Ceiling & khóa Admin cuối cùng | **CLOSED** | `PermissionEvaluator.EvaluatePrivilegeCeiling`, `IamAdminService.cs` chặn sửa `IsSystemRole`, `usp_User_SetStatus` chặn khóa Admin cuối |
| **P1-2** | High | Fail-open `WAREHOUSE` scope khi danh sách kho rỗng & multi-role scope leak (T05) | **CLOSED** | `PermissionEvaluator.CanAccessWarehouse` fail-closed, `iam.UserRoleScopes` + `IsAuthorizedForTargetScope` |
| **P1-3** | High | `IdentityService` thiếu Outbox Worker & chưa kiểm tra thu hồi phiên `sid` | **CLOSED** | `IdentityOutboxWorker.cs` đẩy `RolePermissionsChanged`/`UserSessionRevoked`, handler check `iam:revoked_sid:{sid}` |
| **P1-4** | High | Lộ Account Enumeration, thiếu Session Management API/UI, Change/Reset Password & TOTP MFA | **CLOSED** | Thống nhất lỗi login, thêm Session/Password/TOTP MFA API + `SecurityCenterPage.jsx` |
| **P1-5** | High | `InternalServiceTokenHelper` dùng chung audience & gộp quyền cứng | **CLOSED** | Tách `erp.internal` audience + `GetLeastPrivilegeScopes(serviceName)` |
| **P1-6** | Medium | Audit Logs chưa bất biến & thiếu `CorrelationId` / `Outcome` | **CLOSED** | Trigger `TR_IAM_AuthAuditLogs_Immutable` + `usp_Audit_WriteSecurityEvent` |
