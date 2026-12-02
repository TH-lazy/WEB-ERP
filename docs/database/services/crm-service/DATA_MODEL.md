# CrmService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Customer Master, Loyalty Wallets (Single-Store & Cross-Store Ecosystem) & Accounts Receivable (AR)
- **Aggregate Roots chính:** `crm.Customers`, `crm.EcosystemLoyaltyWallets`.
- Toàn bộ thực thể thuộc miền `CrmService` được cô lập hoàn toàn trong `Shop_CrmDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **5** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (14):** `crm.usp_Customer_Create`, `crm.usp_Customer_GetPaged`, `crm.usp_Customer_Update`, `crm.usp_CustomerDebt_GetAll`, `crm.usp_CustomerDebt_Pay`, `crm.usp_CustomerGroup_Create`, `crm.usp_CustomerGroup_GetAll`, `crm.usp_CustomerGroup_Update`, `crm.usp_EcosystemLoyalty_GetSettlement`, `crm.usp_EcosystemLoyalty_GetWallet`, `crm.usp_EcosystemLoyalty_Transact`, `crm.usp_Event_HandleOrderPaid`, `crm.usp_Event_HandleOrderReturned`, `crm.usp_Loyalty_AdjustPoints`
  - **Table-Valued Parameters (0):** None
  - **Views (0):** None
  - **Functions (0):** None
  - **Triggers (0):** None

## 19. Master Data
| Table | Mô tả nghiệp vụ | Tenant Isolation | Approx Rows |
| --- | --- | --- | --- |
| crm.Customers | Hồ sơ khách hàng (B2C/B2B, SĐT, Email, CCCD/IdentityNo, MST, công ty, hạn mức công nợ, hạng thành viên). | OrganizationId Column (App/SP Filter) | 5 |


## 20. Reference Data
| Table | Mô tả nghiệp vụ | Soft Delete / Active | Approx Rows |
| --- | --- | --- | --- |
| crm.CustomerGroups | Nhóm khách hàng kèm tỷ lệ chiết khấu mặc định. | IsActive Flag (Logical Deactivation) | 6 |
