# IdentityService — Kế hoạch Kiểm thử Bảo mật & Migration (Security Test Plan)

## 1. Ma trận Kiểm thử Tự động (`API/TESTS/ERP.UnitTests/IamSecurityAuditTests.cs`)

| Kịch bản | Tên Test Method | Tiêu chí kiểm chứng |
| :--- | :--- | :--- |
| **T01** | `T01_InvalidOrWrongAudienceToken_ShouldHaveCorrectClaimsAndShortExpiry` | Đủ `iss`, `aud`, `sid`, TTL ngắn 15 phút. |
| **T02 / T03** | `T02_T03_PermissionHandler_DefaultDenyAndGrantWhenPresent` | Default Deny khi thiếu policy, Allow khi đủ quyền. |
| **T04** | `T04_CrossTenantAccess_ShouldAlwaysDenyWhenOrgMismatch` | Chặn tuyệt đối khi lệch `OrganizationId`. |
| **T05** | `T05_MultiRoleDifferentScopes_SalesAtA_AccountantAtB_CannotCreateOrderAtB` | Kiểm tra theo từng `RoleAssignmentGrant`, không gộp chéo quyền & chi nhánh. |
| **T06 / T13** | `T06_T13_RevokedSessionInCache_ShouldImmediatelyDenyValidJwt` | JWT còn hạn nhưng `sid` đã vào `iam:revoked_sid` bị từ chối tức thời. |
| **T07** | `T07_PasswordVerifier_ShouldRejectPlaintextWhenProductionFlagOff` | Chỉ chấp nhận PBKDF2 100k, từ chối plaintext ở mọi môi trường. |
| **T08** | `T08_PrivilegeCeiling_ShouldBlockSelfEscalationAndExceedingActorPermissions` | Chặn tự sửa quyền bản thân & cấp quyền vượt quyền actor. |
| **T09 / T10** | `T09_T10_WarehouseScope_MustBeFailClosedWhenNoWarehouseAssigned` | Scope `WAREHOUSE` rỗng -> Fail-Closed (Deny), không mở toàn kho. |
| **T11 / T12** | `T11_T12_StaleTokenPermissionVersion_ShouldEvaluateAgainstLatestSnapshot` | `perm_ver` cũ bị ép đánh giá theo snapshot quyền mới nhất. |
| **T14** | `T14_CustomerToken_ShouldBeDeniedOnInternalSystemAndStaffOnlyPolicies` | Customer bị chặn trên `internal.system` và `staff.only`. |
| **T15** | `T15_InternalServiceToken_ShouldUseDedicatedAudienceAndLeastPrivilegeScopes` | Worker token dùng audience `erp.internal` & chỉ mang quyền tối thiểu. |
| **T16 / T17** | `T16_T17_TotpMfaAndJwks_ShouldVerifyCurrentCodeAndRejectTamperedCode` | TOTP RFC 6238, 8 recovery codes duy nhất, JWKS không lộ secret. |
| **T18** | `T18_RefreshTokenPreservesCustomerAccountType_ShouldNeverEscalateToStaff` | Refresh giữ nguyên `CUSTOMER` & `org_id`, không leo thang thành `STAFF`. |

## 2. Quy trình Rollout & Rollback An toàn
1. Chạy `.\scripts\deploy-sql-and-seed.ps1 -Server "<SQL_SERVER_HOST>" -OnlyChanged` nạp `08_V6_Iam_Security_Hardening.sql` (100% additive & idempotent).
2. Bật đồng thời xác thực Dual-Key (HS256 + RS256) trước khi chuyển `Jwt:UseRsaSigning = true` trên Production.
3. Rollback chỉ tắt cờ `UseRsaSigning` hoặc hoàn nguyên binary — tuyệt đối không tắt trigger bất biến audit hay khôi phục phiên đã thu hồi.
