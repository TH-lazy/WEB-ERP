# Kiến trúc Đa Doanh nghiệp (Multi-Tenancy) — ERP ELITE

## 1. Kiến trúc Thực tế (AS-IS)
- **Mô hình:** **Shared Database / Shared Schema** trên cả 9 cơ sở dữ liệu ERP (`OrganizationId UNIQUEIDENTIFIER` làm Tenant Discriminator), mở rộng thêm mô hình **Multi-Store Single-Industry Ecosystem** (`iam.Ecosystems`, `CustomerAuthMode = ISOLATED | ECOSYSTEM_SSO`).
- **Số bảng có cột Tenant (`OrganizationId` / `SourceOrganizationId`):** **42** bảng trên 9 ERP DBs (các bảng con kế thừa cô lập qua FK tới bảng cha; `Shop_QaDb` là **Single-Tenant / Platform-Scoped**).

## 2. Cơ chế Phân giải Tenant (Tenant Resolution)
- Thực hiện tại `ERP.BuildingBlocks/Tenancy/TenantContext.cs` (`TenantContextMiddleware`), chạy **SAU** `UseAuthentication()`:
  1. **STAFF (Backoffice):** Ưu tiên tuyệt đối claim JWT `org_id` → **bỏ qua** header `X-Organization-Id` để chống giả mạo tenant (Header Spoofing Protection).
  2. **CUSTOMER / Storefront công khai:** Đọc `X-Organization-Id` tương ứng cổng cửa hàng đang duyệt (`:5001..:5008`), kết hợp `TenantAuthPolicy.EvaluateLoginScope()` kiểm soát chặt `ISOLATED` vs `ECOSYSTEM_SSO`.

## 3. Phân tích Chi tiết Các Lớp Bảo vệ & Lỗ hổng Đã Xác minh

| Lớp kiểm soát | Hiện trạng (AS-IS) | Trạng thái xác minh | Rủi ro |
|---|---|---|---|
| **Tenant Resolution Middleware** | Đã triển khai trên cả 9 ERP services (`Program.cs`) | `VERIFIED_SOURCE` | Thấp (thiết kế tốt) |
| **SQL Server Row-Level Security (RLS)** | Chỉ có **1 Security Policy duy nhất** (`Shop_CatalogDb.sec.TenantSecurityPolicy`) trên duy nhất **1 bảng** (`cat.Products`). 8 DB khác & 16 bảng còn lại của `Shop_CatalogDb` = **0 RLS**. | `VERIFIED_RUNTIME` | **CRITICAL (`RISK-SEC-001`)** |
| **RLS Predicate Fail-Open** | `sec.fn_TenantAccessPredicate` chứa `WHERE SESSION_CONTEXT(N'OrganizationId') IS NULL OR ...` → Khi `SESSION_CONTEXT` chưa set, trả về **43,235 sản phẩm của toàn bộ tenant**! | `VERIFIED_RUNTIME` | **CRITICAL (`RISK-SEC-001`)** |
| **RLS Write Block Predicate** | **KHÔNG CÓ** `ADD BLOCK PREDICATE` (chỉ có `FILTER PREDICATE`). | `VERIFIED_RUNTIME` | **High** |
| **`sp_set_session_context` trong C#** | **0 / 10 service** gọi `sp_set_session_context` trước khi mở kết nối Dapper (`sessCtx = 0`). | `VERIFIED_SOURCE` | **CRITICAL (`RISK-SEC-001`)** |
| **Tenant-aware Unique Constraints** | Một số mã (`ProductCode`, `SupplierCode`, `CustomerCode`) đang kiểm tra trùng toàn bảng (chưa ghép `OrganizationId`), gây xung đột mã giữa 2 doanh nghiệp khác nhau. | `VERIFIED_SOURCE` | **Medium** |
| **Background Worker Tenant Context** | `OrderExpirationWorker` và `OutboxRelayWorker` chạy ngoài HTTP context (không có `TenantContext`); `PaymentAppService.HandleWebhookAsync:L209` gán cứng `organizationId = Guid.Empty`! | `VERIFIED_SOURCE` | **High (`RISK-TXN-001`)** |
| **Cache Tenant Isolation** | `SettingsService` tách key theo `cfg:eff:{orgId}:*` và `cfg:features:{orgId}`; `IdentityService` dùng `iam:perm:{userId}`. Tốt về key prefix, nhưng thiếu Redis chia sẻ. | `VERIFIED_SOURCE` | **Medium** |
| **Event Tenant Isolation** | Payload `OrderPaid`/`OrderReturned` mang `organizationId` và `ecosystemId`, nhưng `ecosystemId` bị hardcode `'79000000-...-0001'` tại `PaymentAppService.cs:L148` & `OrderAppService.cs:L386`. | `VERIFIED_SOURCE` | **Medium (`RISK-DATA-002`)** |
| **File Storage Tenant Isolation** | `PlatformService` tách thư mục vật lý theo `Uploads/<OrganizationId>/`, nhưng `ResolveFileForDownloadAsync` không kiểm tra `file.OrganizationId == currentTenant` và thiếu prefix boundary check. | `VERIFIED_SOURCE` | **High (`RISK-SEC-004`)** |
| **Tenant Migration & Backup/Restore** | Shared DB nên không thể restore riêng 1 tenant mà không ảnh hưởng các tenant khác. | `VERIFIED_RUNTIME` | **High (`RISK-OPS-001`)** |

## 4. Khuyến nghị Mục tiêu (TO-BE / `PROPOSED`)
1. Triển khai `TenantAwareSqlConnectionFactory` trong `ERP.BuildingBlocks` gọi `EXEC sp_set_session_context N'OrganizationId', @OrgId, @read_only = 1` (và cờ `@IsSystemWorker` chỉ dành cho worker nội bộ được kiểm soát).
2. Sửa `sec.fn_TenantAccessPredicate` sang **Fail-Closed** (trả 0 dòng khi `SESSION_CONTEXT IS NULL`), bổ sung `ADD BLOCK PREDICATE AFTER INSERT/UPDATE/BEFORE DELETE` và nhân rộng RLS sang toàn bộ bảng đa tenant trên 9 ERP DBs.
3. Khắc phục `PaymentAppService.HandleWebhookAsync:L209` để tra cứu đúng `OrganizationId` của đơn hàng gốc thay vì `Guid.Empty`.
