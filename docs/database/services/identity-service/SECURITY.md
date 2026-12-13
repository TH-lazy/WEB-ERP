# IdentityService — 26-29. Multi-Tenancy, Security, Audit & Cache

## 26. Multi-Tenancy
- **Chiến lược:** Shared Database / Shared Schema (OrganizationId discriminator)
- **Số lệnh gọi `sp_set_session_context` trong mã nguồn:** `0` (`VERIFIED_SOURCE`).
- **Số RLS Security Policy đang bật trên DB:** `0` (`VERIFIED_RUNTIME`).

## 27. Security & Sensitive Data Inventory (30 cột nhạy cảm)
- **Xác thực ứng dụng:** JWT Bearer (`AddErpSecurity`) + `DynamicPermissionPolicyProvider` + `PermissionAuthorizationHandler`.
- **Xác thực kết nối DB:** Local dùng Windows Integrated Security (protected shared SQL); Docker Compose dùng `sa` (**vi phạm Least Privilege** — 0 SQL user/role riêng theo service).
| Table | Column | Classification | Current Protection |
| --- | --- | --- | --- |
| iam.AuditLogs | IpAddress | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.AuditLogs | UserAgent | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.AuthorizationAuditLogs | IpAddress | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.LoginAuditLogs | IpAddress | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.LoginAuditLogs | UserAgent | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.PasswordHistories | PasswordHistoryId | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.PasswordHistories | PasswordHash | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.PasswordResetTokens | TokenHash | Restricted / Security Token Hash | SHA-256 hash stored (not raw token) |
| iam.RefreshTokens | RefreshTokenId | Restricted / Security Token Hash | SHA-256 hash stored (not raw token) |
| iam.RefreshTokens | TokenHash | Restricted / Security Token Hash | SHA-256 hash stored (not raw token) |
| iam.RefreshTokens | IpAddress | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.RefreshTokens | UserAgent | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.SecurityPolicies | MinPasswordLength | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.SecurityPolicies | PasswordHistoryCount | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.SecurityPolicies | RefreshTokenDays | Restricted / Security Token Hash | SHA-256 hash stored (not raw token) |
| iam.UserMfaMethods | SecretBase32 | Restricted / Cryptographic Secret | Plaintext VARCHAR in DB — NEEDS Field-Level Encryption! |
| iam.UserRecoveryCodes | CodeHash | Restricted / Security Token Hash | SHA-256 hash stored (not raw token) |
| iam.Users | PasswordHash | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.Users | PasswordSalt | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.Users | DisplayName | Internal-Confidential / PII | Application RBAC + Tenant Filter |
| iam.Users | Email | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.Users | NormalizedEmail | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.Users | PhoneNumber | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.Users | PasswordChangedAtUtc | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.Users | MustChangePassword | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.Users | PasswordAlgo | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.Users | PasswordHashVersion | Restricted / Authentication Credential | PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash |
| iam.UserSessions | IpAddress | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.UserSessions | UserAgent | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| iam.UserSessions | RefreshTokenHash | Restricted / Security Token Hash | SHA-256 hash stored (not raw token) |


## 28. Audit
- **Audit Tables / Triggers:** `iam.TR_IAM_AuthAuditLogs_Immutable ON AuthorizationAuditLogs`

## 29. Cache
- **Hiện trạng Cache:** HybridCacheService (IMemoryCache ONLY — Redis IDistributedCache NOT registered in Program.cs)
