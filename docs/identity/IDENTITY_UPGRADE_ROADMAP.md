# IdentityService — Lộ trình Nâng cấp (Upgrade Roadmap)

| Phase | Hạng mục | Trạng thái | Kết quả nghiệm thu |
| :---: | :--- | :---: | :--- |
| **Phase 0** | Discovery & Read-Only Audit (43 tiêu chí, 15 modules IAM) | **DONE** | Xác định rõ 5 lỗi P0 & 6 lỗ hổng P1 có bằng chứng `file:line`. |
| **Phase 1** | Secure Core (`TASK-001` → `TASK-007`): Refresh Token Fix, Strict Policies (`accounting.*`/`platform.*`/`internal.system`), xóa Plaintext/SA Password, BOLA Tenant Check, Fail-Closed Warehouse Scope, Privilege Ceiling, Anti-Enumeration, User Lock/Unlock/Reset Password | **DONE** | 0 lỗi P0 còn mở; CI chặn SA password; `dotnet build 12/12` = 0 warning/error. |
| **Phase 2** | Enterprise Authorization (`TASK-008` → `TASK-010`): Session List/Revoke/Force Logout, `IdentityOutboxWorker` + `iam:revoked_sid:{sid}`, `iam.UserRoleScopes` chống T05, Frontend `SecurityCenterPage.jsx` | **DONE** | Thu hồi phiên & đổi quyền cập nhật qua Outbox/Cache < 5s; T05 pass. |
| **Phase 3** | Security & Operations (`TASK-011` → `TASK-014`): TOTP MFA + Recovery Codes, JWKS `/.well-known/jwks.json` + RS256 dual-key, Least-Privilege `InternalServiceTokenHelper` (`erp.internal`), Immutable Audit Trigger, Bộ kiểm thử bảo mật `T01–T18` | **DONE** | Đầy đủ test bảo mật tự động trong `ERP.UnitTests`, `/metrics` bật trên `IdentityService`. |
| **Phase 4** | Production Secret Manager & External Federation (Vault/KMS RS256 rotation, OIDC/SAML/SCIM với IdP ngoài) | **DEFERRED** | Kích hoạt khi triển khai Cloud/Kubernetes (V5.3) hoặc có đối tác Enterprise SSO ngoài. |
