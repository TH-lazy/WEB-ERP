# PurchaseService — 26-29. Multi-Tenancy, Security, Audit & Cache

## 26. Multi-Tenancy
- **Chiến lược:** Shared Database / Shared Schema (OrganizationId discriminator)
- **Số lệnh gọi `sp_set_session_context` trong mã nguồn:** `0` (`VERIFIED_SOURCE`).
- **Số RLS Security Policy đang bật trên DB:** `0` (`VERIFIED_RUNTIME`).

## 27. Security & Sensitive Data Inventory (7 cột nhạy cảm)
- **Xác thực ứng dụng:** JWT Bearer (`AddErpSecurity`) + `DynamicPermissionPolicyProvider` + `PermissionAuthorizationHandler`.
- **Xác thực kết nối DB:** Local dùng Windows Integrated Security (protected shared SQL); Docker Compose dùng `sa` (**vi phạm Least Privilege** — 0 SQL user/role riêng theo service).
| Table | Column | Classification | Current Protection |
| --- | --- | --- | --- |
| pur.Suppliers | TaxCode | Confidential / Sensitive PII & Financial | Application RBAC + Tenant Filter (No DB encryption/masking) |
| pur.Suppliers | ContactName | Internal-Confidential / PII | Application RBAC + Tenant Filter |
| pur.Suppliers | PhoneNumber | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| pur.Suppliers | Email | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| pur.Suppliers | AddressLine | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| pur.Suppliers | BillingEmail | Confidential / PII | Application RBAC + Tenant Filter (No Dynamic Data Masking) |
| pur.Suppliers | BankAccountNo | Confidential / Sensitive PII & Financial | Application RBAC + Tenant Filter (No DB encryption/masking) |


## 28. Audit
- **Audit Tables / Triggers:** Không có Immutable Trigger trên DB này; theo dõi qua cột CreatedAtUtc/UpdatedAtUtc và X-Correlation-Id.

## 29. Cache
- **Hiện trạng Cache:** None
