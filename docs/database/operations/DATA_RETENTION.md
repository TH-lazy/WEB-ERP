# Data Retention, Archiving & Anonymization Policy — ERP ELITE

## 1. Hiện trạng (AS-IS)
- **Chính sách Retention thực tế:** **CHƯA TRIỂN KHAI (`UNKNOWN / NOT CONFIGURED`)** trên cả 9 ERP DBs.
- Ngoại lệ duy nhất: `Shop_QaDb.qaf.EvidenceFiles` có cột `RetentionUntilUtc DATETIME2(0) NOT NULL` (nhưng chưa có worker tự xóa tệp hết hạn).

## 2. Chính sách Mục tiêu Đề xuất (`PROPOSED` TO-BE)
| Nhóm dữ liệu | Lưu nóng (OLTP) | Lưu lạnh (Archive) | Xóa / Ẩn danh hóa |
|---|---|---|---|
| Chứng từ Kế toán & Hóa đơn (`acc.JournalEntries`, `ord.SalesInvoices`) | 24 tháng | 10 năm (Luật Kế toán VN) | Không xóa trong kỳ lưu trữ bắt buộc |
| Đơn hàng, Thanh toán, Thẻ kho (`ord.*`, `inv.InventoryTxns`) | 18–24 tháng | 5–10 năm | Partition & archive sang cold storage |
| Nhật ký Kiểm toán (`iam.AuthorizationAuditLogs`) | 12 tháng | 5 năm (Append-only export) | Chỉ purge sau khi archive có chữ ký SHA-256 |
| Outbox / Inbox / Webhook Logs (`msg.*`, `ord.PaymentWebhookLogs`) | 30–90 ngày | 1 năm | Batch purge định kỳ |
| Token tạm (`PasswordResetTokens`, `RefreshTokens` hết hạn) | 7–30 ngày | Không cần | Hard delete định kỳ |
| PII Khách hàng ngừng hoạt động (`crm.Customers`, `iam.Users`) | Theo vòng đời tài khoản | — | Ẩn danh hóa (Mask Phone/Email/Address/IdentityNo) theo yêu cầu xóa dữ liệu cá nhân (NĐ 13/2023) |
