# Disaster Recovery & Cross-Service Reconciliation — ERP ELITE

## 1. Hiện trạng (AS-IS)
- **RPO / RTO hiện tại:** **CHƯA ĐỊNH NGHĨA (`UNKNOWN`)**; với Recovery `SIMPLE` và không có backup định kỳ, rủi ro mất dữ liệu thực tế là toàn bộ dữ liệu kể từ lần seed/nhập thủ công gần nhất.
- **Outbox/Inbox Recovery & Message Replay:** Chưa có công cụ replay tự động các bản ghi `DeadLetter` hoặc đồng bộ bù khi consumer gặp lỗi.
- **Cross-Service Reconciliation:** Chưa có scheduled reconciliation job giữa `OrderDb` ↔ `InventoryDb` ↔ `AccountingDb` ↔ `CrmDb` ↔ `PurchaseDb` (hiện mới có kịch bản kiểm toán thủ công trong `ERP.QA`).

## 2. Mục tiêu Khôi phục Đề xuất (`PROPOSED` TO-BE)
| Hạng mục | Tier-0 DBs (`Identity`, `Inventory`, `Order`, `Accounting`) | Tier-1/2 DBs (`Catalog`, `Purchase`, `CRM`, `Settings`, `Platform`) |
|---|---|---|
| **RPO Mục tiêu (`PROPOSED`)** | ≤ 15 phút (Transaction Log Backup / AG) | ≤ 1 giờ |
| **RTO Mục tiêu (`PROPOSED`)** | ≤ 1 giờ | ≤ 4 giờ |
| **Cross-Service Recovery** | Chạy job đối soát tự động sau khi restore đồng thời 9 DB về cùng mốc thời gian (Marked Transaction / Consistent PITR timestamp) | Đối chiếu số dư AR/AP/Points & chạy lại Outbox Replay idempotent |
