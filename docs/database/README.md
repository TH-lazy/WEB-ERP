# ERP ELITE — Kiến Trúc & Quản Trị Cơ Sở Dữ Liệu (`docs/database/`)

> **Phiên bản tài liệu:** `1.0.0` · **Kiến trúc:** Database-per-Service trên Microsoft SQL Server (100% Stored Procedures / Zero Inline T-SQL)  
> **Nguồn xác minh:** Trích xuất metadata chỉ đọc từ runtime catalog và đối chiếu với `deploy.manifest.json`.

---

## 1. Tóm tắt Số liệu Kiến trúc Dữ liệu (Baseline Snapshot)

| Chỉ số | Giá trị | Ghi chú |
| :--- | ---: | :--- |
| **Microservices & Nền tảng** | 11 | 10 service sở hữu CSDL độc lập + 1 Stateless API Gateway |
| **Hệ thống lưu trữ Phụ trợ** | 5 | Redis (Caching), RabbitMQ (Event Bus), Meilisearch (Search), File Storage, QA Evidence Store |
| **Cơ sở Dữ liệu SQL Server** | 10 | 9 ERP Runtime DBs (`Shop_*`) + 1 QA Control Plane DB (`Shop_QaDb`) |
| **Tổng số Schema** | 36 | 28 runtime schemas + 8 schemas `Shop_QaDb` |
| **Tổng số Bảng (Tables)** | 138 | 100% bảng đều có Primary Key; **0 Foreign Key xuyên Database** |
| **Tổng số Cột (Columns)** | 1,567 | 1,407 cột runtime + 160 cột `Shop_QaDb` |
| **Constraints & Indexes** | 847 / 283 | PK: 138 · FK: 135 · UNIQUE: 47 · CHECK: 35 · DEFAULT: 492 · Indexes: 283 |
| **Stored Procedures / TVPs / Triggers** | 200 / 13 / 2 | 100% truy cập qua Stored Procedures (`CommandType.StoredProcedure`) & Immutable Audit Triggers |
| **Quan hệ Dữ liệu** | 154 | 135 Physical FK (nội bộ service) + 19 Logical Cross-Service References |
| **Business Rules & DB Test Cases** | 29 / 25 | Bao phủ toàn vẹn tài chính, tồn kho, khóa đồng thời và cô lập đa tổ chức |

> *Lưu ý: Các phiên bản sau (V7–V16) tiếp tục mở rộng thêm schema cho `PrintService`, SaaS Licensing, Fail-Closed RLS toàn cụm, Trading Grid và F&B Dining/KDS theo cùng chuẩn Database-per-Service và 100% Stored Procedures.*

---

## 2. Điều hướng Bộ Tài liệu

- **Tài liệu Tổng hợp Word (`.docx`):** [DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx](./reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx)
- **Kiến trúc & Quản trị (`architecture/`):**
  - [DATABASE_ARCHITECTURE.md](./architecture/DATABASE_ARCHITECTURE.md) · [SERVICE_INVENTORY.md](./architecture/SERVICE_INVENTORY.md) · [DATABASE_INVENTORY.md](./architecture/DATABASE_INVENTORY.md) · [DATA_OWNERSHIP.md](./architecture/DATA_OWNERSHIP.md) · [DATA_DESIGN_STANDARDS.md](./architecture/DATA_DESIGN_STANDARDS.md) · [MULTI_TENANCY.md](./architecture/MULTI_TENANCY.md) · [DATA_GOVERNANCE.md](./architecture/DATA_GOVERNANCE.md)
- **Đặc tả theo từng Microservice (`services/`):**
  - [identity-service](./services/identity-service/OVERVIEW.md) (`Shop_IdentityDb`) · [settings-service](./services/settings-service/OVERVIEW.md) (`Shop_SettingsDb`) · [product-service](./services/product-service/OVERVIEW.md) (`Shop_CatalogDb`) · [inventory-service](./services/inventory-service/OVERVIEW.md) (`Shop_InventoryDb`) · [order-service](./services/order-service/OVERVIEW.md) (`Shop_OrderDb`) · [purchase-service](./services/purchase-service/OVERVIEW.md) (`Shop_PurchaseDb`) · [crm-service](./services/crm-service/OVERVIEW.md) (`Shop_CrmDb`) · [platform-service](./services/platform-service/OVERVIEW.md) (`Shop_PlatformDb`) · [accounting-service](./services/accounting-service/OVERVIEW.md) (`Shop_AccountingDb`) · [qa-platform](./services/qa-platform/OVERVIEW.md) (`Shop_QaDb`) · [api-gateway](./services/api-gateway/OVERVIEW.md) *(Stateless)*
- **Tích hợp & Giao dịch Phân tán (`integration/`):**
  - [CROSS_SERVICE_REFERENCES.md](./integration/CROSS_SERVICE_REFERENCES.md) · [EVENT_CATALOG.md](./integration/EVENT_CATALOG.md) · [DATA_SYNCHRONIZATION.md](./integration/DATA_SYNCHRONIZATION.md) · [DISTRIBUTED_TRANSACTIONS.md](./integration/DISTRIBUTED_TRANSACTIONS.md) · [DATA_CONSISTENCY.md](./integration/DATA_CONSISTENCY.md) · [DATA_LINEAGE.md](./integration/DATA_LINEAGE.md)
- **Vận hành, Bảo mật & Hiệu năng (`operations/`):**
  - [SECURITY.md](./operations/SECURITY.md) · [AUDIT.md](./operations/AUDIT.md) · [PERFORMANCE.md](./operations/PERFORMANCE.md) · [MONITORING.md](./operations/MONITORING.md) · [BACKUP_RESTORE.md](./operations/BACKUP_RESTORE.md) · [DISASTER_RECOVERY.md](./operations/DISASTER_RECOVERY.md) · [DATA_RETENTION.md](./operations/DATA_RETENTION.md)
- **Kiểm thử & Chất lượng Dữ liệu (`testing/`):**
  - [DATABASE_TEST_STRATEGY.md](./testing/DATABASE_TEST_STRATEGY.md) · [DATABASE_TEST_CASES.md](./testing/DATABASE_TEST_CASES.md) · [DATA_QUALITY_RULES.md](./testing/DATA_QUALITY_RULES.md) · [TEST_DATA_SPECIFICATION.md](./testing/TEST_DATA_SPECIFICATION.md) · [test-catalog.yaml](./testing/test-catalog.yaml)
- **Đánh giá & Lộ trình Cải tiến (`assessment/`):**
  - [CURRENT_STATE.md](./assessment/CURRENT_STATE.md) · [ARCHITECTURE_SCORECARD.md](./assessment/ARCHITECTURE_SCORECARD.md) · [SCHEMA_DRIFT.md](./assessment/SCHEMA_DRIFT.md) · [GAP_ANALYSIS.md](./assessment/GAP_ANALYSIS.md) · [RISK_REGISTER.md](./assessment/RISK_REGISTER.md) · [TECHNICAL_DEBT.md](./assessment/TECHNICAL_DEBT.md) · [COVERAGE_REPORT.md](./assessment/COVERAGE_REPORT.md) · [IMPROVEMENT_ROADMAP.md](./assessment/IMPROVEMENT_ROADMAP.md)
- **Truy vết & Metadata Máy đọc (`evidence/`, `schemas/`, `exports/`, `diagrams/`, `scripts/`):**
  - [SOURCE_REFERENCES.md](./evidence/SOURCE_REFERENCES.md) · [VERIFICATION_LOG.md](./evidence/VERIFICATION_LOG.md) · [UNRESOLVED_ITEMS.md](./evidence/UNRESOLVED_ITEMS.md) · [DOCUMENT_MANIFEST.json](./DOCUMENT_MANIFEST.json) · [scripts/README.md](./scripts/README.md)
