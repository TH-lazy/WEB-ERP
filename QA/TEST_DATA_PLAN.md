# TEST DATA PLAN — ERP ELITE V6.2

> **Mục tiêu**: Đảm bảo dữ liệu kiểm thử tách biệt tuyệt đối khỏi cơ sở dữ liệu dùng chung, tái tạo được (`deterministic`), truy vết được theo `TestRunId`, không chứa thông tin nhạy cảm thật (PII/secrets) và dọn dẹp sạch sau mỗi lần chạy.

---

## 1. Quy Tắc Cô Lập Dữ Liệu Bắt Buộc

1. **Cấm tuyệt đối** chạy write/destructive/concurrency/load test vào các database `Shop_*` trên máy chủ SQL dùng chung được bảo vệ.
2. **Môi trường Database QA mục tiêu** (khi được phê duyệt cấp phát):
   - Phương án 1 (Khuyến nghị): Docker Compose cô lập (`mcr.microsoft.com/mssql/server:2022-latest` + `redis:7-alpine` + `rabbitmq:3-management-alpine` + `meilisearch:v1.11`) với volume tạm `qa_ephemeral_sql`.
   - Phương án 2: Instance SQL Server cục bộ cô lập (`<ISOLATED_SQL_INSTANCE>`) chỉ dành riêng cho QA.
3. **Gắn nhãn `TestRunId`**: Mọi đơn hàng (`Notes`), PO (`Remarks`), chứng từ kho (`Remarks`), và HTTP header (`X-Correlation-Id`) sinh ra bởi bộ QA đều gắn `TestRunId = QA-<SUITE>-<YYYYMMDDHHMMSS>`.
4. **Che giấu dữ liệu nhạy cảm**: Không lưu mật khẩu thật, JWT thật, khóa RSA thật hay số CCCD/SĐT người thật trong `QA/reports/` hoặc mã nguồn test.

---

## 2. Bộ Dữ Liệu Tenant & Tài Khoản Kiểm Thử Độc Lập (QA Personas)

| Nhóm Tenant | OrganizationId (QA) | Store Code | Auth Mode | Tài khoản QA cần tạo riêng | Vai trò / Quyền kiểm thử |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Tenant A (Tech Eco)** | `70000000-0000-0000-0000-000000000001` | `STORE-MOBILE` | `ECOSYSTEM_SSO` | Synthetic QA fixtures (`qa_admin_*`, `qa_sales_*`, `qa_wh_*`, `qa_acc_*`, `qa_viewer_*`, `qa_cust_*`) | Đủ 4 nhóm quyền + 1 user chỉ có `.view` + 1 thủ kho gán 1 kho duy nhất (`WH-QA-A1`) + 1 thủ kho chưa gán kho (test Fail-Closed) |
| **Tenant B (Tech Eco)** | `70000000-0000-0000-0000-000000000002` | `STORE-PC` | `ECOSYSTEM_SSO` | Synthetic QA fixtures (`qa_admin_*`, `qa_sales_*`) | Test Ecosystem SSO, Inter-store Loyalty Settlement và Cross-Tenant BOLA giữa Tenant A ↔ Tenant B |
| **Tenant C (Isolated)** | `70000000-0000-0000-0000-000000000004` | `STORE-FASHION` | `ISOLATED` | Synthetic QA fixtures (`qa_admin_*`, `qa_cust_*`) | Test cô lập tuyệt đối `ISOLATED` (chặn đăng nhập chéo và chặn spoof `X-Organization-Id`) |
| **Tenant D (Formula/Gold)** | `70000000-0000-0000-0000-000000000006` | `STORE-JEWELRY` | `ISOLATED` | Synthetic QA fixtures (`qa_admin_*`, `qa_cust_*`) | Test Formula Pricing vàng phiên + định danh khách hàng + VAT 10% |
| **Tenant E (F&B/FEFO/Starter)** | `70000000-0000-0000-0000-000000000008` | `STORE-FNB` | `ISOLATED` | Synthetic QA fixtures (`qa_admin_*`) | Test FEFO hạn dùng gần/hết hạn + gói `STARTER` quota limits |

---

## 3. Bộ Vector Dữ Liệu Tài Chính & Biên (Boundary & Edge Vectors)

| Vector | Mục đích kiểm thử | Giá trị cụ thể |
| :--- | :--- | :--- |
| **Multi-line Proration** | Làm tròn voucher không lệch xu | 7 dòng giá lẻ (`.78`, `.99`, `.33`, `.77`), VAT `0/5/8/10%`, Voucher `150,000.00` |
| **Exploit Inputs** | Chặn gian lận giá & thuế | `UnitPrice = 0`, `TaxRate = -50`, `LineDiscount > Qty * UnitPrice`, `OrderDiscountAmount = -1` |
| **MWAC & Free Goods** | Giá vốn bình quân gia quyền | Lô 1: `10 @ 100,000`; Lô 2: `10 @ 120,000` (`MWAC = 110,000`); Lô 3 khuyến mãi: `10 @ 0` (`MWAC = 73,333.3333`) |
| **Partial Return Penny Drift** | Chia lẻ không chia hết | `1` dòng SL `3`, `LineTotal = 100,000.00` & `200,000.00`, trả 3 lần mỗi lần SL `1` |
| **Concurrency Limited Stock** | Anti-overselling 50 VU | `1` SKU duy nhất tại `WH-QA-A1` có `QtyOnHand = 5`, `QtyReserved = 0`; 50 concurrent buyers mỗi người mua SL `1` -> đúng `5` thành công, `45` bị từ chối `400` |
| **Malformed Payloads** | Edge & File security | Chunked 16MB body; URI `/%E0%A4%A`; tệp `xss.txt` với `Content-Type: text/html`; tệp `shell.exe`; JWT hết hạn/sai chữ ký/bị thu hồi `sid` |

---

## 4. Chiến Lược Setup & Teardown

- **Unit / In-Process Tests**: Sử dụng `Guid.NewGuid()` và `MemoryCache` mới cho mỗi test -> 0 trạng thái chia sẻ, 100% song song được.
- **SQL Isolated SP Tests**: Bọc trong `BEGIN TRAN ... ROLLBACK TRAN` hoặc xóa theo `TestRunId` trong khối `FINALLY`.
- **E2E / Load Tests**: Mỗi phiên chạy lưu báo cáo vào `QA/reports/` kèm `TestRunId`, dừng sạch tiến trình nền (`multi-port-web-server.mjs`, `ApiGateway.dll`) trong khối `finally`.
