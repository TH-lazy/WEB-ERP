# ProductService — 34-39. Data Quality, Testing, Risks, Recommendations & References

## 34. Data Quality
- Kiểm tra tự động read-only qua `QA/automation/sql/readonly_integrity_audit.sql` và bộ quy tắc `DQ-001..DQ-008` tại [DATA_GOVERNANCE.md](../../architecture/DATA_GOVERNANCE.md).

## 35. Database Testing
| Test ID | Category | Priority | Target Object | Expected Result |
| --- | --- | --- | --- | --- |
| TEST-SCH-001 | Schema Validation | P0 | All 138 Tables | 100% bảng/cột khớp không thiếu đối tượng bắt buộc |
| TEST-MAP-001 | Entity Mapping Validation | P0 | All 169 C# SP Calls | 0 SP gọi bị thiếu trên runtime DB (verified 0 missing) |
| TEST-PK-001 | Primary Key Test | P0 | All 138 Tables | 138/138 bảng có PK; chèn trùng ném lỗi 2627 |
| TEST-UQ-001 | Unique Constraint Test | P1 | cat.Products, cat.ProductVariants | Lần 2 bị chặn với THROW 50003 / Unique violation |
| TEST-TNT-001 | Tenant Isolation Test | P0 | cat.Products, crm.Customers, pur.Suppliers | API chặn cross-tenant; ghi nhận lỗ hổng Fail-Open RLS khi SESSION_CONTEXT=NULL (hiện lộ 43,235 dòng) |
| TEST-MIG-001 | Migration Test | P1 | deploy.manifest.json (32 scripts) | 0 lỗi ở lần 1 và lần 2; mọi đối tượng tạo đầy đủ |
| TEST-BWC-001 | Backward Compatibility Test | P1 | cat.usp_Product_GetAll, pur.usp_Supplier_GetAll | SP thực thi thành công không lỗi thiếu tham số |
| TEST-PRF-001 | Performance Test | P1 | cat.Products (43k), inv.InventoryBalances (55k) | Ghi nhận baseline p95; phát hiện scan từ LIKE '%...%' |


## 36. Risks and Technical Debt
| Risk ID | Severity | Title | Description | Priority |
| --- | --- | --- | --- | --- |
| RISK-SEC-001 | Critical | Fail-Open SQL RLS & Zero SESSION_CONTEXT Wiring | sec.fn_TenantAccessPredicate trả về 1 (cho phép xem toàn bộ 43,235 sản phẩm của mọi tenant) khi SESSION_CONTEXT(N'OrganizationId') IS NULL; 0/10 service gọi sp_set_session_context; 8 DB còn lại không có RLS và không có BLOCK PREDICATE. | P0 |
| RISK-OPS-001 | Critical | No Automated Backup Strategy & SIMPLE Recovery Model on SQL Express | Tất cả 9 DB vận hành ở Recovery Model = SIMPLE trên SQL Server 2019 Express (không hỗ trợ Transaction Log Backup / PITR); không có script/job sao lưu định kỳ, kiểm thử khôi phục hay định nghĩa RPO/RTO thực tế. | P0 |
| RISK-SEC-003 | High | Missing Least-Privilege DB Accounts & Hardcoded Dev Fallback Secrets | Tất cả 9 DB không có SQL User/Role riêng theo service (docker-compose dùng tài khoản sa cho cả 9 service; local dùng Integrated Security). Mã nguồn chứa chuỗi fallback secret mặc định (JWT, Webhook HMAC, Meilisearch, RabbitMQ, SA password trong compose) và Jwt:UseRsaSigning=false. | P0 |
| RISK-PERF-001 | Medium | SQL Server Express 10GB Limit, Large Unpartitioned Tables & Leading-Wildcard LIKE Search | SQL Server 2019 Express giới hạn 10GB/DB và 1GB RAM; Shop_CatalogDb đã chiếm 328MB data + 584MB log (~103k ProductAttributeMappings, ~96k ProductImages, ~74k Variants). cat.usp_Product_GetAll sử dụng LIKE N'%' + @tok + N'%' (không dùng được B-Tree index seek) và 3 OUTER APPLY trên mỗi dòng khi Meilisearch bị tắt. | P2 |
| RISK-GOV-001 | Medium | Ad-Hoc SQL Script Execution & Lack of Formal Versioned Migration Engine | Hệ thống dùng deploy.manifest.json + .deploy-state.json (SHA-256) thay vì migration table chuẩn trên từng DB (chỉ Shop_IdentityDb có iam.MigrationHistory 1 dòng); xảy ra drift khi chạy thủ công 13_V6, trùng dòng manifest, còn SSMS sysdiagrams và 12_V6 có cross-DB JOIN. | P2 |
| RISK-GOV-002 | Medium | No Archiving, Retention Policy or Hard-Delete/Anonymization Workflow | Chỉ 1 bảng duy nhất (fil.StoredFiles) có cờ IsDeleted; chưa có chính sách lưu trữ/xóa dữ liệu lịch sử (AuditLogs, OutboxMessages, InboxMessages, PaymentWebhookLogs, InventoryTxnLines) hay quy trình ẩn danh hóa PII theo yêu cầu tuân thủ. | P2 |


## 37. Improvement Recommendations (`PROPOSED`)
- Áp dụng kết nối DB Least Privilege riêng cho `ProductService` trên `Shop_CatalogDb`.
- Bổ sung `TenantAwareSqlConnectionFactory` thiết lập `SESSION_CONTEXT` và bật SQL RLS Fail-Closed kèm `BLOCK PREDICATE`.
- Chuyển Recovery Model sang `FULL` (khi nâng cấp khỏi SQL Express) và thiết lập lịch Full + Diff + Log Backup kèm Restore Drill định kỳ.
- Khắc phục triệt để các rủi ro ưu tiên P0/P1 liệt kê ở mục 36.

## 38. Source Code References
- **Project:** `API/PRODUCT_SERVICE/ProductService/ProductService.csproj`
- **DbContext:** `API/PRODUCT_SERVICE/ProductService/Data/CatalogDbContext.cs`
- **Stored Procedures được C# gọi (24):** `cat.usp_Brand_Create`, `cat.usp_Brand_GetAll`, `cat.usp_Category_Create`, `cat.usp_Category_GetAll`, `cat.usp_Category_Merge`, `cat.usp_Category_Update`, `cat.usp_PriceSchedule_Deactivate`, `cat.usp_PriceSchedule_GetActive`, `cat.usp_PriceSchedule_Upsert`, `cat.usp_PricingFormula_GetAll`, `cat.usp_PricingFormula_Upsert`, `cat.usp_Product_Create`, `cat.usp_Product_Deactivate`, `cat.usp_Product_GetAll`, `cat.usp_Product_GetById`, `cat.usp_Product_LookupByCode`, `cat.usp_Product_Update`, `cat.usp_UnitConversion_GetByProduct`, `cat.usp_UnitConversion_Upsert`, `cat.usp_Unit_Create`, `cat.usp_Unit_GetAll`, `cat.usp_Variant_Create`, `cat.usp_Variant_GetPriceHistory`, `cat.usp_Variant_SetPrice`

## 39. Verification Status
- **Trạng thái tổng thể:** `VERIFIED_RUNTIME`
- **Bằng chứng:** Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json
