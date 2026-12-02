# PlatformService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** SaaS Subscriptions, Notification Center, Document/File Storage & Approval Workflows
- **Aggregate Roots chính:** `fil.StoredFiles`, `ntf.Notifications`, `sub.TenantSubscriptions`, `wf.ApprovalRequests`.
- Toàn bộ thực thể thuộc miền `PlatformService` được cô lập hoàn toàn trong `Shop_PlatformDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **3** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (14):** `fil.usp_File_GetById`, `fil.usp_File_GetPaged`, `fil.usp_File_SaveMetadata`, `fil.usp_File_SoftDelete`, `ntf.usp_Notification_CreateIdempotent`, `ntf.usp_Notification_GetPaged`, `ntf.usp_Notification_MarkRead`, `sub.usp_Plan_GetAll`, `sub.usp_Subscription_ChangePlan`, `sub.usp_Subscription_GetByOrg`, `wf.usp_Approval_Decide`, `wf.usp_Approval_GetPaged`, `wf.usp_Approval_Submit`, `wf.usp_Workflow_GetDefinitions`
  - **Table-Valued Parameters (0):** None
  - **Views (0):** None
  - **Functions (0):** None
  - **Triggers (0):** None

## 19. Master Data
| Table | Mô tả nghiệp vụ | Tenant Isolation | Approx Rows |
| --- | --- | --- | --- |
| sub.Plans | Danh mục các gói thuê bao SaaS (Starter, Growth, Enterprise) kèm giới hạn quota. | Shared / Child-via-FK / Global | 3 |


## 20. Reference Data
_Không có đối tượng phát hiện (Not Applicable / None Verified)._
