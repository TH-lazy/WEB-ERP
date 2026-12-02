# IdentityService — 34-39. Data Quality, Testing, Risks, Recommendations & References

## 34. Data Quality
- Kiểm tra tự động read-only qua `QA/automation/sql/readonly_integrity_audit.sql` và bộ quy tắc `DQ-001..DQ-008` tại [DATA_GOVERNANCE.md](../../architecture/DATA_GOVERNANCE.md).

## 35. Database Testing
| Test ID | Category | Priority | Target Object | Expected Result |
| --- | --- | --- | --- | --- |
| TEST-SCH-001 | Schema Validation | P0 | All 138 Tables | 100% bảng/cột khớp không thiếu đối tượng bắt buộc |
| TEST-MAP-001 | Entity Mapping Validation | P0 | All 169 C# SP Calls | 0 SP gọi bị thiếu trên runtime DB (verified 0 missing) |
| TEST-PK-001 | Primary Key Test | P0 | All 138 Tables | 138/138 bảng có PK; chèn trùng ném lỗi 2627 |
| TEST-TNT-001 | Tenant Isolation Test | P0 | cat.Products, crm.Customers, pur.Suppliers | API chặn cross-tenant; ghi nhận lỗ hổng Fail-Open RLS khi SESSION_CONTEXT=NULL (hiện lộ 43,235 dòng) |
| TEST-SEC-001 | Security Test | P0 | iam.Users, iam.RefreshTokens | Refresh reuse ném 50008 + thu hồi toàn bộ phiên; Gateway trả 403 |
| TEST-AUD-001 | Audit Test | P0 | iam.AuthorizationAuditLogs, aud.AuditLogs | Trigger INSTEAD OF chặn và ném lỗi (append-only) |
| TEST-MIG-001 | Migration Test | P1 | deploy.manifest.json (32 scripts) | 0 lỗi ở lần 1 và lần 2; mọi đối tượng tạo đầy đủ |
| TEST-DRF-001 | Schema Drift Test | P1 | Deployed vs Migration vs Source | Báo cáo chính xác mọi bảng/cột/SP chênh lệch (VD DRIFT-001..DRIFT-007) |


## 36. Risks and Technical Debt
| Risk ID | Severity | Title | Description | Priority |
| --- | --- | --- | --- | --- |
| RISK-SEC-001 | Critical | Fail-Open SQL RLS & Zero SESSION_CONTEXT Wiring | sec.fn_TenantAccessPredicate trả về 1 (cho phép xem toàn bộ 43,235 sản phẩm của mọi tenant) khi SESSION_CONTEXT(N'OrganizationId') IS NULL; 0/10 service gọi sp_set_session_context; 8 DB còn lại không có RLS và không có BLOCK PREDICATE. | P0 |
| RISK-SEC-002 | Critical | Broken Cross-Service Session & Permission Revocation | Redis IDistributedCache không được đăng ký ở bất kỳ service nào; 6 service không đăng ký IAppCacheService. Khi IdentityService thu hồi phiên (iam:revoked_sid:{sid}) hoặc đổi quyền, các service khác chỉ đọc IMemoryCache cục bộ hoặc claims JWT cũ -> token đã thu hồi vẫn dùng được tới 15 phút. | P0 |
| RISK-OPS-001 | Critical | No Automated Backup Strategy & SIMPLE Recovery Model on SQL Express | Tất cả 9 DB vận hành ở Recovery Model = SIMPLE trên SQL Server 2019 Express (không hỗ trợ Transaction Log Backup / PITR); không có script/job sao lưu định kỳ, kiểm thử khôi phục hay định nghĩa RPO/RTO thực tế. | P0 |
| RISK-SEC-003 | High | Missing Least-Privilege DB Accounts & Hardcoded Dev Fallback Secrets | Tất cả 9 DB không có SQL User/Role riêng theo service (docker-compose dùng tài khoản sa cho cả 9 service; local dùng Integrated Security). Mã nguồn chứa chuỗi fallback secret mặc định (JWT, Webhook HMAC, Meilisearch, RabbitMQ, SA password trong compose) và Jwt:UseRsaSigning=false. | P0 |
| RISK-SEC-004 | High | Unencrypted MFA SecretBase32/PII & Missing Path Traversal Guard on File Download | iam.UserMfaMethods.SecretBase32 lưu plaintext VARCHAR; PII (Phone/Email/IdentityNo/BankAccountNo) không mã hóa hoặc Dynamic Data Masking; PlatformAppService.ResolveFileForDownloadAsync chưa kiểm tra prefix Path.GetFullPath (khác với LocalEvidenceStore). | P1 |
| RISK-GOV-001 | Medium | Ad-Hoc SQL Script Execution & Lack of Formal Versioned Migration Engine | Hệ thống dùng deploy.manifest.json + .deploy-state.json (SHA-256) thay vì migration table chuẩn trên từng DB (chỉ Shop_IdentityDb có iam.MigrationHistory 1 dòng); xảy ra drift khi chạy thủ công 13_V6, trùng dòng manifest, còn SSMS sysdiagrams và 12_V6 có cross-DB JOIN. | P2 |
| RISK-GOV-002 | Medium | No Archiving, Retention Policy or Hard-Delete/Anonymization Workflow | Chỉ 1 bảng duy nhất (fil.StoredFiles) có cờ IsDeleted; chưa có chính sách lưu trữ/xóa dữ liệu lịch sử (AuditLogs, OutboxMessages, InboxMessages, PaymentWebhookLogs, InventoryTxnLines) hay quy trình ẩn danh hóa PII theo yêu cầu tuân thủ. | P2 |


## 37. Improvement Recommendations (`PROPOSED`)
- Áp dụng kết nối DB Least Privilege riêng cho `IdentityService` trên `Shop_IdentityDb`.
- Bổ sung `TenantAwareSqlConnectionFactory` thiết lập `SESSION_CONTEXT` và bật SQL RLS Fail-Closed kèm `BLOCK PREDICATE`.
- Chuyển Recovery Model sang `FULL` (khi nâng cấp khỏi SQL Express) và thiết lập lịch Full + Diff + Log Backup kèm Restore Drill định kỳ.
- Khắc phục triệt để các rủi ro ưu tiên P0/P1 liệt kê ở mục 36.

## 38. Source Code References
- **Project:** `API/IDENTITY_SERVICE/IdentityService/IdentityService/IdentityService.csproj`
- **DbContext:** `API/IDENTITY_SERVICE/IdentityService/IdentityService/Data/IdentityDbContext.cs`
- **Stored Procedures được C# gọi (42):** `iam.usp_Admin_GetOverview`, `iam.usp_AuditLog_GetPaged`, `iam.usp_Audit_WriteSecurityEvent`, `iam.usp_Auth_ChangePassword`, `iam.usp_Auth_ConsumeResetToken`, `iam.usp_Auth_CreateResetToken`, `iam.usp_Auth_CreateSessionAndRefreshToken`, `iam.usp_Auth_GetUserByNormalizedUsername`, `iam.usp_Auth_GetUserRoles`, `iam.usp_Auth_LogoutByTokenHash`, `iam.usp_Auth_RecordLoginFailure`, `iam.usp_Auth_RecordLoginSuccess`, `iam.usp_Auth_RotateRefreshToken`, `iam.usp_DataScope_GetAll`, `iam.usp_GetUserMenus`, `iam.usp_GetUserPermissions`, `iam.usp_Mfa_ConsumeRecoveryCode`, `iam.usp_Mfa_Disable`, `iam.usp_Mfa_GetByUser`, `iam.usp_Mfa_SaveRecoveryCode`, `iam.usp_Mfa_UpsertTotp`, `iam.usp_Organization_GetAll`, `iam.usp_Organization_GetById`, `iam.usp_Organization_GetIndustries`, `iam.usp_Outbox_GetPending`, `iam.usp_Outbox_MarkProcessed`, `iam.usp_Permission_GetAll`, `iam.usp_Role_Create`, `iam.usp_Role_GetAll`, `iam.usp_Role_GetMatrix`, `iam.usp_Role_UpdateDataScopes`, `iam.usp_Role_UpdatePermissions`, `iam.usp_Session_GetByUser`, `iam.usp_Session_RevokeAll`, `iam.usp_Session_RevokeOne`, `iam.usp_User_Create`, `iam.usp_User_GetAll`, `iam.usp_User_GetEffectiveAuthorization`, `iam.usp_User_SetPermissionOverride`, `iam.usp_User_SetStatus`, `iam.usp_User_UpdateRoles`, `iam.usp_User_UpdateScopeTargets`

## 39. Verification Status
- **Trạng thái tổng thể:** `VERIFIED_RUNTIME`
- **Bằng chứng:** Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json
