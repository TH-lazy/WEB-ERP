# Hướng Dẫn Sử Dụng Hệ Thống ERP ELITE (`V18.0`)

## 01. Document Control

| Thuộc tính | Giá trị |
| :--- | :--- |
| **Document Title** | Hướng Dẫn Sử Dụng Hệ Thống ERP ELITE (`V18.0`) |
| **Document ID** | `ERP-UM-002` |
| **Version** | `18.0.0` |
| **Status** | `Review` |
| **Author** | `DEV-01` |
| **Reviewer** | `Project Owner` |
| **Supersedes** | `ERP_ELITE_USER_MANUAL_V10_1.md` (`V10.1`) |

## 02. Revision History

| Phiên bản | Ngày | Tác giả | Mô tả thay đổi |
| :--- | :--- | :--- | :--- |
| `10.1.0` | `2026-10-15` | `DEV-01` | Bản hướng dẫn gốc 8 ngành hàng & 16 cổng. |
| `18.0.0` | `2026-12-16` | `DEV-01` | Bổ sung đầy đủ Print Designer, F&B Floor/KDS/QR, Multi-Theme/Showcase, VAS Accounting/Periods, POS Shifts, RMA/Assembly, Purchase Returns/Landed Cost, Handheld Offline Sync, Customer Addresses & E-Invoice NĐ 123, VNPay/MoMo/VietQR. |

## 03. Approval History

| Vai trò | Trạng thái | Ghi chú |
| :--- | :--- | :--- |
| `Project Owner` | Pending Review | Chờ nghiệm thu cùng bộ tài liệu `V18.0`. |

## 04. Table of Contents
1. [Executive Summary](#05-executive-summary)
2. [Purpose & Scope](#06-purpose--scope)
3. [Definitions & Abbreviations](#07-definitions--abbreviations)
4. [Storefront, Multi-Theme & Showcase Mode](#08-storefront-multi-theme--showcase-mode)
5. [POS Shifts, F&B Floor/KDS/QR & Print Designer](#09-pos-shifts-fb-floorkdsqr--print-designer)
6. [WMS, Handheld Offline Sync, RMA/Assembly & Purchase Returns](#10-wms-handheld-offline-sync-rmaassembly--purchase-returns)
7. [E-Invoice NĐ 123, Payments (VNPay/MoMo/VietQR) & VAS Accounting](#11-e-invoice-nđ-123-payments-vnpaymomovietqr--vas-accounting)
8. [Security, Privacy & Troubleshooting](#12-security-privacy--troubleshooting)

---

## 05. Executive Summary

Tài liệu này hướng dẫn người dùng cuối (Khách hàng Storefront, Thu ngân POS, Thủ kho WMS, Nhân viên Mua hàng, Kế toán và Quản trị viên hệ thống) vận hành đầy đủ các phân hệ `IMPLEMENTED` của **ERP ELITE V18.0** trên 8 ngành hàng và 16 cổng (`:5001..:5008`, `:6001..:6008`).

## 06. Purpose & Scope

- **Đối tượng đọc**: End Users, Store Managers, Warehouse Staff, Accountants, Tenant Admins.
- **Phạm vi**: Toàn bộ quy trình vận hành chuẩn tại mốc `V18.0` (`IMPLEMENTED`). Các phân hệ V19.0/V20.0+ (Fixed Assets, MRP, Payroll, Bank Auto-Reconcile) được ghi chú rõ là `NOT_IMPLEMENTED` tại phiên bản hướng dẫn này.
- **Bảo mật**: Tài liệu không chứa mật khẩu mặc định, Connection String, JWT Key hay API Secret.

## 07. Definitions & Abbreviations

| Thuật ngữ | Giải nghĩa |
| :--- | :--- |
| **GRN** | Goods Receipt Note — Phiếu nhập kho từ Đơn mua hàng (PO). |
| **KDS** | Kitchen Display System — Màn hình điều phối bếp/quầy pha chế F&B. |
| **NĐ 123 / TT 78** | Nghị định 123/2020/NĐ-CP & Thông tư 78/2021/TT-BTC về Hóa đơn điện tử Việt Nam. |
| **RMA** | Return Merchandise Authorization — Quy trình bảo hành / sửa chữa / đổi trả theo Serial/IMEI. |
| **SHOWCASE_CATALOG** | Chế độ hiển thị trưng bày sản phẩm (ẩn nút Giỏ hàng & Thanh toán trực tuyến). |

---

## 08. Storefront, Multi-Theme & Showcase Mode

1. **Cấu hình Giao diện & Chế độ Trưng bày (`StorefrontDisplayManagement`)**:
   - Truy cập Backoffice → **Cài đặt Giao diện Storefront**.
   - Hỗ trợ quy trình 3 nút chuẩn: **Lưu nháp (Draft)** → **Xuất bản (Publish)** → **Khôi phục (Rollback)**.
   - Khi bật `SHOWCASE_CATALOG`, Storefront tự động ẩn nút Giỏ hàng và chuyển sang chế độ xem danh mục/liên hệ tư vấn.
2. **Tìm kiếm thông minh & Giỏ hàng**:
   - Thanh tìm kiếm Storefront gọi trực tiếp API phân trang (`catalogService.getProductsPaged`) với debounce, hỗ trợ tiếng Việt không dấu.
   - Tại `CartPage`, mã khuyến mãi `FREESHIP` hiển thị rõ dòng **Giảm phí vận chuyển (`shippingDiscount`)** tách biệt với giảm giá hàng hóa.
3. **Cổng Khách hàng (`CustomerPortalPage`)**:
   - Quản lý **Sổ địa chỉ giao hàng** thực tế (`/api/customers/me/addresses`, hỗ trợ thêm/sửa/xóa và chọn địa chỉ mặc định).
   - Tra cứu **Bảo hành điện tử theo Serial/IMEI** từ dữ liệu sống (`inventoryService.getCustomerSerialWarranties`).

## 09. POS Shifts, F&B Floor/KDS/QR & Print Designer

1. **Quản trị Ca bán hàng (`POS Shifts`)**:
   - Thu ngân mở ca khai báo tiền đầu ca, ghi nhận thu/chi phát sinh trong ca và đóng ca kèm kiểm đếm tiền mặt thực tế để tính chênh lệch ca.
2. **Phân hệ F&B (Sơ đồ bàn, Open Tab, KDS & QR Menu)**:
   - Nhân viên chọn bàn trên sơ đồ tầng, mở đơn Open Tab, gọi món đẩy tức thời sang màn hình bếp **KDS** và cho phép khách quét **QR Menu** tại bàn.
3. **Thiết kế Mẫu in Động (`PrintService :5109`)**:
   - Tùy biến mẫu in Hóa đơn GTGT A4, Bill POS K80, Phiếu giao hàng và Phiếu bếp theo từng cửa hàng hoặc từng người dùng.

## 10. WMS, Handheld Offline Sync, RMA/Assembly & Purchase Returns

1. **Nhập hàng & Phê duyệt PO**:
   - Hệ thống kiểm tra trạng thái phê duyệt PO trước khi cho phép nhập kho GRN (chặn nhập kho khi PO đang `PENDING_APPROVAL` hoặc `REJECTED`).
   - Hỗ trợ **Trả hàng Nhà cung cấp (Purchase Return)** tự động bù trừ công nợ AP theo FIFO và **Phân bổ Chi phí mua hàng (Landed Cost)** theo tỷ lệ giá trị do máy chủ tính toán chính xác đến đơn vị nhỏ nhất.
2. **Kiểm kê Mù (Blind Count) & Handheld PWA Offline (`HandheldScannerPage`)**:
   - Thủ kho có thể quét mã vạch/Serial khi mất mạng; dữ liệu được xếp hàng cục bộ có khóa chống trùng (`IdempotencyKey`) và đồng bộ thực qua `POST` khi có kết nối trở lại.
3. **Quản lý Ca làm việc & Chấm công (`StaffShiftsAttendancePage`)**:
   - Quản lý chọn nhân viên trực tiếp từ danh sách IAM thực (`iamAdminService.getUsers()`). Nhân viên thường chỉ xem được dữ liệu chấm công của chính mình và thông tin địa chỉ IP nội bộ được ẩn tự động.

## 11. E-Invoice NĐ 123, Payments (VNPay/MoMo/VietQR) & VAS Accounting

1. **Hóa đơn điện tử NĐ 123 (`InvoicePage`)**:
   - Hỗ trợ ký số XMLDSig RSA-SHA256, phát hành qua adapter nhà cung cấp và thao tác **Điều chỉnh (Adjust)** hoặc **Hủy hóa đơn (Cancel)** trực tiếp trên giao diện kèm lý do và khóa idempotency.
2. **Thanh toán Đa kênh & Vận chuyển 3PL (`CheckoutPage`)**:
   - Hỗ trợ tạo liên kết thanh toán **VNPay**, **MoMo**, **VietQR** và đối soát webhook chữ ký HMAC tự động; kết nối tạo vận đơn **GHN / GHTK / ViettelPost**.
3. **Kế toán VAS (`AccountingLedger`)**:
   - Xem Sổ cái Kép, Bảng Cân đối Phát sinh (Trial Balance), Báo cáo Lãi lỗ (P&L), Bảng Cân đối Kế toán (Balance Sheet), Sổ quỹ tiền mặt và Khóa kỳ kế toán (`THROW 50012` chặn ghi vào kỳ đã khóa).

## 12. Security, Privacy & Troubleshooting

- **Phân quyền**: Thanh tìm kiếm nhanh `Ctrl+K` trên Header tuân thủ nghiêm ngặt quyền và ngành hàng giống thanh Sidebar.
- **Sự cố mạng / Phiên đăng nhập**: Nếu gặp lỗi `401/403`, đăng xuất và đăng nhập lại đúng cổng cửa hàng được cấp quyền; nếu gặp `429 Too Many Requests`, chờ theo header `Retry-After` của bộ giới hạn lưu lượng theo tenant.
- **Lưu ý triển khai**: Mọi cấu hình chứng thư số HĐĐT, khóa bí mật VNPay/MoMo/3PL và chuỗi kết nối SQL phải nạp qua biến môi trường hoặc `.NET User Secrets`.
