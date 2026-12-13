# AccountingService — 26-29. Multi-Tenancy, Security, Audit & Cache

## 26. Multi-Tenancy
- **Chiến lược:** Shared Database / Shared Schema (OrganizationId discriminator)
- **Số lệnh gọi `sp_set_session_context` trong mã nguồn:** `0` (`VERIFIED_SOURCE`).
- **Số RLS Security Policy đang bật trên DB:** `0` (`VERIFIED_RUNTIME`).

## 27. Security & Sensitive Data Inventory (0 cột nhạy cảm)
- **Xác thực ứng dụng:** JWT Bearer (`AddErpSecurity`) + `DynamicPermissionPolicyProvider` + `PermissionAuthorizationHandler`.
- **Xác thực kết nối DB:** Local dùng Windows Integrated Security (protected shared SQL); Docker Compose dùng `sa` (**vi phạm Least Privilege** — 0 SQL user/role riêng theo service).
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 28. Audit
- **Audit Tables / Triggers:** Không có Immutable Trigger trên DB này; theo dõi qua cột CreatedAtUtc/UpdatedAtUtc và X-Correlation-Id.

## 29. Cache
- **Hiện trạng Cache:** IMemoryCache registered (no HybridCacheService)
