# IdentityService — Kiến trúc Mục tiêu (TO-BE Enterprise IAM)

## 1. Kiến trúc Mục tiêu Đã Hiện thực hóa (V6.1)
```mermaid
flowchart TD
    WEB["16 Web Ports + Handheld PWA\n(Access Token 15p + Refresh + Server Logout)"] --> GW["ApiGateway :5100\nRate Limit 20/m Login · /.well-known/jwks.json"]
    GW --> ID["IdentityService :5101\nPBKDF2 100k · TOTP MFA · JWKS RS256/HS256\nPrivilege Ceiling · Sessions · Outbox Worker"]
    GW --> BIZ["9 Services còn lại\nStrict Policies · internal.system · Fail-Closed Scopes\nObject-Level Tenant Check"]
    ID --> IDB[("Shop_IdentityDb\nUserRoleScopes · UserMfaMethods\nImmutable AuditLogs · Outbox")]
    ID --> RMQ[("RabbitMQ\nRolePermissionsChanged\nUserSessionRevoked")]
    ID --> CACHE[("HybridCache (Redis/Memory)\niam:perm:{userId} · iam:revoked_sid:{sid}")]
    BIZ -. "Verify JWT + Check revoked_sid & perm_ver" .-> CACHE
```

## 2. Hai Giai đoạn Tiến hóa Tiếp theo (Tùy chọn khi có nhu cầu B2B quy mô lớn)
1. **Production RS256 Full Cutover**: Bật `Jwt:UseRsaSigning = true`, nạp `Jwt:RsaPrivateKeyPem` cho `IdentityService` và `Jwt:RsaPublicKeyPem` (hoặc fetch `/.well-known/jwks.json`) cho 9 service còn lại từ Vault/External Secrets.
2. **OIDC Federation & BFF HttpOnly Cookie**: Chỉ triển khai OpenIddict/Keycloak + BFF Cookie khi mở nền tảng cho ứng dụng bên thứ 3 (Third-party OAuth2 Clients) hoặc kết nối Azure AD / Okta doanh nghiệp.
