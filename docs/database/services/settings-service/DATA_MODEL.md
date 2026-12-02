# SettingsService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Hierarchical Configuration & Feature Flags
- **Aggregate Roots chính:** Không có Aggregate Root riêng (Configuration/Utility tables).
- Toàn bộ thực thể thuộc miền `SettingsService` được cô lập hoàn toàn trong `Shop_SettingsDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **6** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (6):** `cfg.usp_FeatureFlag_GetAll`, `cfg.usp_FeatureFlag_SetTenant`, `cfg.usp_Setting_GetDefinitions`, `cfg.usp_Setting_GetEffective`, `cfg.usp_Setting_UpsertBatch`, `cfg.usp_SettingAudit_GetPaged`
  - **Table-Valued Parameters (1):** `cfg.tt_SettingKeyValue`
  - **Views (0):** None
  - **Functions (0):** None
  - **Triggers (0):** None

## 19. Master Data
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 20. Reference Data
| Table | Mô tả nghiệp vụ | Soft Delete / Active | Approx Rows |
| --- | --- | --- | --- |
| cfg.SettingGroups | Bảng dữ liệu nghiệp vụ cfg.SettingGroups thuộc SettingsService (Shop_SettingsDb). | IsActive Flag (Logical Deactivation) | 10 |
