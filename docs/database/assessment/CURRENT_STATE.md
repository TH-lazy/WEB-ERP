# Đánh giá Hiện trạng Kiến trúc CSDL (AS-IS Executive Summary)

- **Tổng quan:** ERP ELITE đã xây dựng nền tảng Microservices **Database-per-Service** tương đối bài bản với **10 database** (9 online runtime + 1 isolated QA), **138 bảng**, **1567 cột**, **200 Stored Procedures**, tuân thủ kỷ luật **Zero Inline T-SQL** được bảo vệ bởi CI.
- **Điểm trưởng thành tổng hợp:** **3.01 / 5.00** (Level 2.9 — Cơ bản đến Khá về thiết kế lõi, còn lỗ hổng nghiêm trọng ở Multi-Tenancy RLS, Distributed Consistency & Backup Operations).
- **Các điểm sáng đã kiểm chứng:**
  - 100% bảng có Primary Key (`138/138`); 0 FK untrusted; 0 lỗi cân đối Sổ cái kép TT200; 0 lỗi bất biến số dư tồn kho trên 55,675 dòng; 19/19 mật khẩu chuẩn PBKDF2 100k; 2 Immutable Audit Triggers hoạt động đúng.
- **4 Rủi ro Nghiêm trọng (Critical — P0) cần xử lý trước khi vận hành Production:**
  1. `RISK-SEC-001`: SQL RLS Fail-Open trên `cat.Products` (lộ 43,235 dòng khi `SESSION_CONTEXT IS NULL`), 0/10 service thiết lập `SESSION_CONTEXT`, 8 DB khác chưa có RLS.
  2. `RISK-SEC-002`: Redis chưa được nối vào C# DI (`IMemoryCache` only) → thu hồi phiên/quyền ở `IdentityService` không lan tỏa tới 8 service còn lại.
  3. `RISK-TXN-001`: Outbox ghi tách rời ngoài giao dịch SQL + `OutboxRelayWorker` nuốt lỗi HTTP tới Accounting/CRM/Platform vẫn đánh dấu `Processed` + Webhook gán `OrganizationId = Guid.Empty`.
  4. `RISK-OPS-001`: Recovery Model = `SIMPLE` trên cả 9 DB SQL Server 2019 Express + không có chiến lược Backup/PITR/Restore Drill tự động.
