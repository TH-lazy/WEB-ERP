# Database Testing Strategy & QA Platform Integration — ERP ELITE

## 1. Kiến trúc Kiểm thử CSDL Hiện có
Dự án đã có nền tảng kiểm thử độc lập **ERP.QA** (`QA/src/ERP.QA.sln`) cùng 3 bộ kiểm thử thực tế:
- `API/TESTS/ERP.UnitTests`: Kiểm thử quy tắc thuần túy (`OrderDomainRules`, `FormulaPricingEngine`, `PermissionEvaluator`, `TenantAuthPolicy`, `MasterDataValidator`).
- `QA/automation/dotnet/ERP.QaAuditTests`: Kiểm thử Financial Oracle TT200, COGS và Security/Multi-Tenant Audit.
- `QA/automation/sql/`: `readonly_integrity_audit.sql` (an toàn chạy read-only), `isolated_sp_and_concurrency_suite.sql` (chỉ chạy trên môi trường QA cô lập).

## 2. Phạm vi 25 Nhóm Kiểm thử CSDL Bắt buộc
Bộ đặc tả này định nghĩa **25 Test Cases** trải đủ **25 nhóm chuẩn** (Schema, Mapping, PK, FK, Unique, Check, Default, Nullability, Business Rule, Transaction, Concurrency, Tenant Isolation, Security, Audit, Lifecycle, Migration, Backward Compatibility, Idempotency, Event Integration, Distributed Transaction, Data Consistency, Reconciliation, Performance, Backup/Restore, Schema Drift).
- Danh mục máy đọc chuẩn YAML: [test-catalog.yaml](./test-catalog.yaml).
- **Nguyên tắc an toàn:** Tuyệt đối KHÔNG chạy destructive test hay concurrency write test trên database đang vận hành; mọi test ghi chỉ chạy trên instance QA cô lập (`docker-compose.qa.yml` hoặc DB sandbox).
- **Trạng thái thực thi:** Không tuyên bố `PASSED` cho các test case chưa thực thi trong phiên này; chỉ ghi nhận bằng chứng từ truy vấn read-only đã chạy (`VERIFIED_RUNTIME`).
