# ERP ELITE — Database Documentation & Governance Framework

> **Phiên bản tài liệu:** `1.0.0` | **Ngày sinh:** `2026-11-29` (`2026-11-28T17:03:22Z`)
> **Hệ thống mục tiêu:** `ERP ELITE` | **Trạng thái nguồn:** `NOT_APPLICABLE (Workspace is not a Git repository; verified via deploy.manifest.json & .deploy-state.json lastSqlDeployUtc=2026-11-28T15:30:11Z)`
> **Máy chủ xác minh Runtime (Read-Only):** `ADMIN` — `Microsoft SQL Server 2019 (RTM) Express Edition (64-bit) on Windows 10 Pro` (`15.0.2000.5`)

## 1. Tóm tắt Số liệu Xác minh Thực tế (Single Source of Truth)

| Chỉ số | Giá trị thực tế | Ghi chú xác minh |
|---|---:|---|
| Tổng số Microservices & Nền tảng | 11 | 10 service có CSDL + 1 Stateless Gateway (`ApiGateway`) |
| Thành phần liên quan dữ liệu khác | 4 | `ERP.BuildingBlocks`, `WEB`, `scripts/scraper`, Unit/Audit Test Suites |
| Hệ thống lưu trữ Phi quan hệ / Phụ trợ | 5 | Redis 7 (chưa nối DI), RabbitMQ 3 (optional), Meilisearch (dry-run), File Storage, QA JSON/Evidence |
| Tổng số Cơ sở Dữ liệu SQL Server | 10 | 9 `VERIFIED_RUNTIME` (`ADMIN`) + 1 `VERIFIED_MIGRATION` (`Shop_QaDb`) |
| Tổng số Schema | 36 | 28 runtime schemas + 8 schemas `Shop_QaDb` |
| Tổng số Bảng (Tables) | 138 | 136 bảng nghiệp vụ/messaging + 2 bảng `dbo.sysdiagrams` (SSMS drift) |
| Tổng số Cột (Columns) | 1567 | 1407 cột runtime + 160 cột `Shop_QaDb` |
| Primary Keys / Foreign Keys | 138 / 135 | 100% bảng đều có Primary Key; 0 FK xuyên Database tại runtime |
| Tổng số Constraints | 847 | PK: 138, FK: 135, UNIQUE: 47, CHECK: 35, DEFAULT: 492 |
| Tổng số Indexes | 283 | Bao gồm Clustered PK, Unique Constraint và Non-Clustered Indexes |
| Stored Procedures / TVPs / Triggers / RLS | 200 / 13 / 2 / 1 | 100% Zero Inline T-SQL; 2 Immutable Audit Triggers; 1 Fail-Open RLS Policy |
| Quan hệ Dữ liệu (Physical / Cross-Service Logical) | 154 | 135 Physical FK + 19 Logical Cross-Service |
| Business Rules / Integration Events / Test Cases | 29 / 5 / 25 | Bao phủ đủ 25 nhóm kiểm thử CSDL |
| Risks / Technical Debt / Schema Drifts | 14 / 8 / 7 | Critical: 4, High: 5, Medium: 4, Low: 1 |
| Điểm Trưởng thành Kiến trúc (0–5) | **3.01 / 5.00** | 90% trọng số dựa trên bằng chứng xác minh trực tiếp |

## 2. Điều hướng Bộ Tài liệu

- **Tài liệu Tổng hợp Microsoft Word (.docx):** [DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx](./reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx)
- **Kiến trúc & Quản trị (`architecture/`):** [DATABASE_ARCHITECTURE.md](./architecture/DATABASE_ARCHITECTURE.md) · [SERVICE_INVENTORY.md](./architecture/SERVICE_INVENTORY.md) · [DATABASE_INVENTORY.md](./architecture/DATABASE_INVENTORY.md) · [DATA_OWNERSHIP.md](./architecture/DATA_OWNERSHIP.md) · [DATA_DESIGN_STANDARDS.md](./architecture/DATA_DESIGN_STANDARDS.md) · [MULTI_TENANCY.md](./architecture/MULTI_TENANCY.md) · [DATA_GOVERNANCE.md](./architecture/DATA_GOVERNANCE.md)
- **Đặc tả theo từng Microservice (`services/`):**
  - [identity-service](./services/identity-service/OVERVIEW.md) (`Shop_IdentityDb`) · [settings-service](./services/settings-service/OVERVIEW.md) (`Shop_SettingsDb`) · [product-service](./services/product-service/OVERVIEW.md) (`Shop_CatalogDb`) · [inventory-service](./services/inventory-service/OVERVIEW.md) (`Shop_InventoryDb`) · [order-service](./services/order-service/OVERVIEW.md) (`Shop_OrderDb`) · [purchase-service](./services/purchase-service/OVERVIEW.md) (`Shop_PurchaseDb`) · [crm-service](./services/crm-service/OVERVIEW.md) (`Shop_CrmDb`) · [platform-service](./services/platform-service/OVERVIEW.md) (`Shop_PlatformDb`) · [accounting-service](./services/accounting-service/OVERVIEW.md) (`Shop_AccountingDb`) · [qa-platform](./services/qa-platform/OVERVIEW.md) (`Shop_QaDb`) · [api-gateway](./services/api-gateway/OVERVIEW.md) (Stateless)
- **Tích hợp & Giao dịch Phân tán (`integration/`):** [CROSS_SERVICE_REFERENCES.md](./integration/CROSS_SERVICE_REFERENCES.md) · [EVENT_CATALOG.md](./integration/EVENT_CATALOG.md) · [DATA_SYNCHRONIZATION.md](./integration/DATA_SYNCHRONIZATION.md) · [DISTRIBUTED_TRANSACTIONS.md](./integration/DISTRIBUTED_TRANSACTIONS.md) · [DATA_CONSISTENCY.md](./integration/DATA_CONSISTENCY.md) · [DATA_LINEAGE.md](./integration/DATA_LINEAGE.md)
- **Vận hành, Bảo mật & Hiệu năng (`operations/`):** [SECURITY.md](./operations/SECURITY.md) · [AUDIT.md](./operations/AUDIT.md) · [PERFORMANCE.md](./operations/PERFORMANCE.md) · [MONITORING.md](./operations/MONITORING.md) · [BACKUP_RESTORE.md](./operations/BACKUP_RESTORE.md) · [DISASTER_RECOVERY.md](./operations/DISASTER_RECOVERY.md) · [DATA_RETENTION.md](./operations/DATA_RETENTION.md)
- **Kiểm thử & Chất lượng Dữ liệu (`testing/`):** [DATABASE_TEST_STRATEGY.md](./testing/DATABASE_TEST_STRATEGY.md) · [DATABASE_TEST_CASES.md](./testing/DATABASE_TEST_CASES.md) · [DATA_QUALITY_RULES.md](./testing/DATA_QUALITY_RULES.md) · [TEST_DATA_SPECIFICATION.md](./testing/TEST_DATA_SPECIFICATION.md) · [test-catalog.yaml](./testing/test-catalog.yaml)
- **Đánh giá & Lộ trình Cải tiến (`assessment/`):** [CURRENT_STATE.md](./assessment/CURRENT_STATE.md) · [ARCHITECTURE_SCORECARD.md](./assessment/ARCHITECTURE_SCORECARD.md) · [SCHEMA_DRIFT.md](./assessment/SCHEMA_DRIFT.md) · [GAP_ANALYSIS.md](./assessment/GAP_ANALYSIS.md) · [RISK_REGISTER.md](./assessment/RISK_REGISTER.md) · [TECHNICAL_DEBT.md](./assessment/TECHNICAL_DEBT.md) · [COVERAGE_REPORT.md](./assessment/COVERAGE_REPORT.md) · [IMPROVEMENT_ROADMAP.md](./assessment/IMPROVEMENT_ROADMAP.md)
- **Bằng chứng & Truy vết (`evidence/`):** [SOURCE_REFERENCES.md](./evidence/SOURCE_REFERENCES.md) · [VERIFICATION_LOG.md](./evidence/VERIFICATION_LOG.md) · [UNRESOLVED_ITEMS.md](./evidence/UNRESOLVED_ITEMS.md)
- **Metadata Máy đọc (`schemas/`, `exports/`, `diagrams/`, `scripts/`):** [DOCUMENT_MANIFEST.json](./DOCUMENT_MANIFEST.json) · [scripts/README.md](./scripts/README.md)
