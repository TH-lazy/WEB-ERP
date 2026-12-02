# Backup & Recovery Strategy — ERP ELITE

## 1. Hiện trạng Đã Xác minh (AS-IS — `VERIFIED_RUNTIME`)
- **Recovery Model:** Toàn bộ **9/9 cơ sở dữ liệu runtime** đang ở chế độ **`SIMPLE`** (`sys.databases.recovery_model_desc = 'SIMPLE'`).
- **Transaction Log Backup / Point-in-Time Recovery (PITR):** **KHÔNG KHẢ DỤNG** ở chế độ `SIMPLE`.
- **Automated Backup Jobs / Scripts:** **KHÔNG TỒN TẠI** trong workspace (`0` script backup/restore; SQL Server Express không đi kèm SQL Server Agent).
- **Backup Verification / Restore Drill:** **CHƯA THỰC HIỆN (`UNKNOWN`)**.

## 2. Chiến lược Mục tiêu Đề xuất (`PROPOSED` TO-BE)
- Nâng cấp Production DBMS sang SQL Server Standard/Enterprise (hoặc Azure SQL / RDS SQL Server) và chuyển toàn bộ 9 DB sang **`FULL` Recovery Model**.
- **Lịch sao lưu đề xuất:** Full Backup hàng ngày (02:00 UTC), Differential Backup mỗi 6 giờ, Transaction Log Backup mỗi 15 phút (hỗ trợ PITR).
- **Định vị lưu trữ:** Quy tắc 3-2-1 (bản sao mã hóa ngoài máy chủ DB / Object Storage bất biến).
- **Kiểm thử khôi phục (Restore Drill):** Tự động khôi phục 9 DB sang môi trường staging hàng tuần và chạy `readonly_integrity_audit.sql` xác minh 0 lỗi toàn vẹn.
