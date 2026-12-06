# ERP ELITE — ENTERPRISE DOCUMENTATION
# Tài liệu Hướng dẫn Sử dụng Phần mềm ERP ELITE (Phiên bản V10.1 — Có Hình ảnh Minh họa)

| Thuộc tính | Giá trị |
| :--- | :--- |
| **Document ID** | `ERP-UM-001` |
| **Document Title** | Tài liệu Hướng dẫn Sử dụng Toàn diện Phần mềm ERP ELITE — Dành cho Khách hàng, Nhân viên & Quản lý (V10.1) |
| **Version** | `2.0.0` |
| **Status** | `Review` |
| **Author** | `DEV-01` (Enterprise Engineering & Product Documentation) |
| **Reviewer / Approver** | `Project Owner` |
| **Source of Truth** | Markdown in Git (`docs/ERP_ELITE_USER_MANUAL_V10_1.md`) — Đồng bộ Word (`.docx`) & PDF (`.pdf`) |
| **Verified Baseline** | Hệ thống ERP ELITE V10.1 (50 màn hình thực tế + 57 hình ảnh minh họa chụp trực tiếp từ hệ thống) |

> **Lời ngỏ dành cho người đọc:** Tài liệu này được biên soạn theo phong cách **dễ hiểu, gần gũi, cầm tay chỉ việc**, phù hợp với **tất cả mọi người** — từ khách hàng lần đầu mua sắm trực tuyến, nhân viên bán hàng/thu ngân mới nhận việc, thủ kho, kế toán cho đến quản lý cửa hàng và chủ doanh nghiệp. Mọi chức năng hiện có trong phần mềm đều đi kèm **hình ảnh chụp màn hình thật** và **các bước bấm nút cụ thể**. Toàn bộ nội dung được đối chiếu từ hệ thống thực tế, phân loại rõ trạng thái **`IMPLEMENTED`** (đã có và đang dùng) và **`PROPOSED`** (đề xuất nâng cấp sau), tuyệt đối không chứa mật khẩu hay thông tin bảo mật nhạy cảm.

---

## 01. Kiểm soát Tài liệu (Document Control)

| Thuộc tính | Chi tiết |
| :--- | :--- |
| **Tên tài liệu** | Tài liệu Hướng dẫn Sử dụng Phần mềm ERP ELITE — Toàn diện 100% Chức năng có Minh họa |
| **Mã tài liệu** | `ERP-UM-001` |
| **Phiên bản áp dụng** | ERP ELITE V10.1 (8 Cửa hàng Chuyên ngành · Web Khách hàng · Màn hình Quầy/TV · Cổng Quản trị · Máy quét Handheld) |
| **Đối tượng sử dụng** | Khách hàng mua sắm trực tuyến · Nhân viên Bán hàng & Thu ngân · Nhân viên Xử lý Đơn hàng · Nhân viên Mua hàng · Thủ kho & Giao vận · Kế toán · Quản trị viên Hệ thống · Chủ cửa hàng / Ban Giám đốc |
| **Tệp đồng bộ** | `docs/ERP_ELITE_USER_MANUAL_V10_1.md` · `docs/ERP_ELITE_Huong_Dan_Su_Dung_V10_1.docx` · `docs/ERP_ELITE_Huong_Dan_Su_Dung_V10_1.pdf` |
| **Thư mục hình ảnh** | `docs/images/user-manual/` (`57` hình ảnh minh họa thực tế & sơ đồ quy trình) |
| **Phân loại tài liệu** | Nội bộ & Đào tạo Người dùng — ERP ELITE |

---

## 02. Lịch sử Phiên bản (Revision History)

| Phiên bản | Ngày | Người biên soạn | Trạng thái | Nội dung cập nhật |
| :---: | :---: | :--- | :---: | :--- |
| `1.0.0` | `2026-12-06` | `QA-02` | `Review` | Phát hành bản hướng dẫn đầu tiên tổng hợp 50 màn hình sau kiểm thử trực tiếp phiên bản V10.1. |
| `1.0.1` | `2026-12-06` | `QA-02` | `Review` | Xuất đồng bộ bản Word và PDF chuẩn ERP ELITE. |
| `2.0.0` | `2026-12-06` | `DEV-01` | `Review` | **Nâng cấp toàn diện cho mọi đối tượng người dùng:** Viết lại bằng câu từ gần gũi, dễ hiểu; bổ sung hướng dẫn từng bước chi tiết cho **100% toàn bộ 50 màn hình/chức năng**; chèn **57 hình ảnh minh họa sắc nét** (54 ảnh chụp màn hình thật + 3 sơ đồ quy trình tiếng Việt trực quan); bổ sung Mẹo hay, Lưu ý tránh sai sót, Bảng phím tắt in dán tại quầy và Hỏi đáp xử lý sự cố (FAQ); đồng bộ hoàn chỉnh Markdown, Word và PDF. |

---

## 03. Lịch sử Phê duyệt (Approval History)

| Vai trò | Người phụ trách | Trạng thái | Ngày | Ghi chú |
| :--- | :--- | :---: | :---: | :--- |
| Biên soạn | `DEV-01` | Đã nộp duyệt | `2026-12-06` | Hoàn tất 100% chức năng, 57 hình ảnh minh họa, xuất đồng bộ Markdown/Word/PDF |
| Kiểm tra & Phê duyệt | `Project Owner` | Chờ duyệt | — | Chờ duyệt phát hành chính thức cho đào tạo & vận hành |

---

## 04. Mục lục nhanh (Table of Contents)

- [01. Kiểm soát Tài liệu (Document Control)](#01-kiểm-soát-tài-liệu-document-control)
- [02. Lịch sử Phiên bản (Revision History)](#02-lịch-sử-phiên-bản-revision-history)
- [03. Lịch sử Phê duyệt (Approval History)](#03-lịch-sử-phê-duyệt-approval-history)
- [05. Tóm tắt Dành cho Người mới Bắt đầu (Executive Summary)](#05-tóm-tắt-dành-cho-người-mới-bắt-đầu-executive-summary)
- [06. Mục đích và Phạm vi Hướng dẫn (Purpose & Scope)](#06-mục-đích-và-phạm-vi-hướng-dẫn-purpose--scope)
- [07. Giải thích Thuật ngữ Dễ hiểu (Definitions & Abbreviations)](#07-giải-thích-thuật-ngữ-dễ-hiểu-definitions--abbreviations)
- [08. Giới thiệu 8 Cửa hàng & Cách Truy cập Đúng Cổng (Current State Analysis)](#08-giới-thiệu-8-cửa-hàng--cách-truy-cập-đúng-cổng-current-state-analysis)
- [09. Ai Dùng Chức năng Nào? — Bảng Phân công theo Vai trò (Requirements)](#09-ai-dùng-chức-năng-nào--bảng-phân-công-theo-vai-trò-requirements)
- [10. Hướng dẫn Chi tiết Từng Chức năng (Detailed Specification)](#10-hướng-dẫn-chi-tiết-từng-chức-năng-detailed-specification)
  - [10.1 Phần 1 — Hướng dẫn Mua sắm Online cho Khách hàng (7 màn hình)](#101-phần-1--hướng-dẫn-mua-sắm-online-cho-khách-hàng-7-màn-hình)
  - [10.2 Phần 2 — Màn hình Phụ tại Quầy & Bảng Giá TV Công khai (2 màn hình)](#102-phần-2--màn-hình-phụ-tại-quầy--bảng-giá-tv-công-khai-2-màn-hình)
  - [10.3 Phần 3 — Đăng nhập Nhân viên, Làm quen Menu & Đổi Giao diện](#103-phần-3--đăng-nhập-nhân-viên-làm-quen-menu--đổi-giao-diện)
  - [10.4 Phần 4 — Bảng Tổng quan Điều hành cho Quản lý (Dashboard)](#104-phần-4--bảng-tổng-quan-điều-hành-cho-quản-lý-dashboard)
  - [10.5 Phần 5 — Bán hàng tại Quầy, Xử lý Đơn Online, Hóa đơn Đỏ & Trả hàng (5 màn hình)](#105-phần-5--bán-hàng-tại-quầy-xử-lý-đơn-online-hóa-đơn-đỏ--trả-hàng-5-màn-hình)
  - [10.6 Phần 6 — Quản lý Sản phẩm, Danh mục, Giá bán & Trang Web Bán hàng (7 màn hình)](#106-phần-6--quản-lý-sản-phẩm-danh-mục-giá-bán--trang-web-bán-hàng-7-màn-hình)
  - [10.7 Phần 7 — Mua hàng từ Nhà cung cấp & Nhập kho (4 màn hình)](#107-phần-7--mua-hàng-từ-nhà-cung-cấp--nhập-kho-4-màn-hình)
  - [10.8 Phần 8 — Quản lý Kho vận, Tồn kho, Vị trí Kệ & Máy quét Cầm tay (8 màn hình)](#108-phần-8--quản-lý-kho-vận-tồn-kho-vị-trí-kệ--máy-quét-cầm-tay-8-màn-hình)
  - [10.9 Phần 9 — Chăm sóc Khách hàng, Điểm thưởng & Công nợ Phải thu (3 màn hình)](#109-phần-9--chăm-sóc-khách-hàng-điểm-thưởng--công-nợ-phải-thu-3-màn-hình)
  - [10.10 Phần 10 — Báo cáo Kinh doanh, Sổ sách Kế toán & Kết ca Cuối ngày (4 màn hình)](#1010-phần-10--báo-cáo-kinh-doanh-sổ-sách-kế-toán--kết-ca-cuối-ngày-4-màn-hình)
  - [10.11 Phần 11 — Quản trị Hệ thống, Phân quyền, Bảo mật & Tùy biến Tên gọi (8 màn hình)](#1011-phần-11--quản-trị-hệ-thống-phân-quyền-bảo-mật--tùy-biến-tên-gọi-8-màn-hình)
- [11. Sơ đồ Luồng Công việc Dễ nhớ (Diagrams & Data Models)](#11-sơ-đồ-luồng-công-việc-dễ-nhớ-diagrams--data-models)
- [12. Những Quy tắc Vàng Bắt buộc Ghi nhớ (Business Rules)](#12-những-quy-tắc-vàng-bắt-buộc-ghi-nhớ-business-rules)
- [13. Xử lý Nhanh Các Tình huống Thường gặp — FAQ (Risks & Constraints)](#13-xử-lý-nhanh-các-tình-huống-thường-gặp--faq-risks--constraints)
- [14. Tiêu chí Kiểm chứng Độ chính xác Tài liệu (Acceptance Criteria)](#14-tiêu-chí-kiểm-chứng-độ-chính-xác-tài-liệu-acceptance-criteria)
- [15. Gợi ý Khai thác Hiệu quả & Hướng Phát triển (Recommendations)](#15-gợi-ý-khai-thác-hiệu-quả--hướng-phát-triển-recommendations)
- [16. Tài liệu Tham khảo & Bảng Phím tắt Tiện ích (References & Appendices)](#16-tài-liệu-tham-khảo--bảng-phím-tắt-tiện-ích-references--appendices)

---

## 05. Tóm tắt Dành cho Người mới Bắt đầu (Executive Summary)

**ERP ELITE (Phiên bản V10.1)** là phần mềm quản lý bán hàng và vận hành cửa hàng **trọn gói từ A đến Z**. Thay vì phải dùng nhiều phần mềm rời rạc (một chỗ để bán online, một chỗ để tính tiền tại quầy, một file Excel để đếm kho, một phần mềm khác để làm kế toán), ERP ELITE kết nối tất cả vào một hệ thống duy nhất:

1. **Cho Khách hàng mua sắm (`Storefront`):** Có trang web mua hàng riêng cho từng cửa hàng, xem được sản phẩm chính hãng, kiểm tra hàng còn hay hết, chọn phiên bản/màu sắc, bỏ vào giỏ, gửi yêu cầu đặt hàng nhanh gọn (**không bắt chuyển khoản trước**), theo dõi đơn hàng, tích điểm thưởng và tra cứu bảo hành điện tử.
2. **Cho Cửa hàng trưng bày tại chỗ (`Màn hình Quầy & Bảng Giá TV`):** Có màn hình phụ hướng về phía khách tại quầy thu ngân để khách kiểm tra món hàng và tổng tiền đang tính; có bảng giá lớn chiếu lên TV tại sảnh (rất tiện cho tiệm vàng bạc, thực phẩm tươi sống hoặc trưng bày sản phẩm nổi bật).
3. **Cho Nhân viên và Quản lý (`Backoffice`):** Có đủ 40 màn hình chuyên nghiệp chia thành 7 nhóm rõ ràng: **Bán hàng tại quầy & Xử lý đơn Online** · **Sản phẩm & Giá bán** · **Mua hàng từ Nhà cung cấp** · **Kho vận & Máy quét cầm tay** · **Khách hàng & Điểm thưởng** · **Báo cáo & Sổ sách Kế toán** · **Quản trị Hệ thống & Bảo mật**.

> **Mẹo đọc tài liệu nhanh:** Bạn không cần đọc hết toàn bộ tài liệu cùng một lúc! Hãy xem **Mục 09** để biết vai trò của mình cần dùng những chức năng nào, rồi mở thẳng đến phần hướng dẫn tương ứng trong **Mục 10**.

---

## 06. Mục đích và Phạm vi Hướng dẫn (Purpose & Scope)

- **Mục đích:** Giúp bất kỳ ai — dù chưa từng sử dụng phần mềm quản trị doanh nghiệp trước đây — đều có thể tự tin mở đúng màn hình, hiểu rõ ý nghĩa từng nút bấm và thực hiện trôi chảy công việc hàng ngày trên **ERP ELITE V10.1**.
- **Trong phạm vi tài liệu:**
  - Hướng dẫn chi tiết **100% các chức năng đang hoạt động (`IMPLEMENTED`)**: 7 màn hình khách hàng mua sắm online, 2 màn hình công khai tại quầy/TV và toàn bộ 40 màn hình làm việc trong cổng Quản trị.
  - Hình ảnh chụp màn hình thật, sơ đồ luồng công việc trực quan, bảng phím tắt nhanh và cách tự xử lý các lỗi thường gặp.
- **Ngoài phạm vi tài liệu:**
  - Hướng dẫn cài đặt máy chủ, cấu hình cơ sở dữ liệu hay lập trình (dành riêng cho kỹ sư CNTT trong tài liệu kỹ thuật).
  - Tuyệt đối không ghi mật khẩu đăng nhập thực tế hay khóa bảo mật vào tài liệu này (nhân viên nhận tài khoản và mật khẩu trực tiếp từ Quản trị viên cửa hàng).

---

## 07. Giải thích Thuật ngữ Dễ hiểu (Definitions & Abbreviations)

Nếu bạn thấy một vài từ tiếng Anh quen thuộc trong ngành bán lẻ xuất hiện trên phần mềm, đừng lo lắng — bảng dưới đây giải thích ngắn gọn bằng tiếng Việt đời thường:

| Từ viết tắt / Thuật ngữ | Nghĩa dễ hiểu hàng ngày |
| :--- | :--- |
| **Storefront (Web Khách hàng)** | Trang web bán hàng trực tuyến nơi khách hàng vào xem sản phẩm và đặt mua. |
| **Backoffice (Cổng Quản trị)** | Khu vực làm việc nội bộ chỉ dành cho nhân viên, thu ngân, thủ kho, kế toán và quản lý. |
| **POS (Bán hàng tại quầy)** | Màn hình tính tiền nhanh cho khách đến mua trực tiếp tại cửa hàng (quét mã vạch, thu tiền, in hóa đơn). |
| **Formula POS (Bán theo công thức)** | Màn hình tính tiền đặc biệt cho mặt hàng giá thay đổi theo ngày hoặc tính theo cân nặng/tuổi vàng + tiền công chế tác (ví dụ: tiệm vàng, thực phẩm cân ký). |
| **SKU / Barcode (Mã hàng / Mã vạch)** | Mã số định danh riêng của từng sản phẩm hoặc từng phiên bản (ví dụ: cùng là áo thun nhưng size M màu Đen có 1 mã SKU riêng). |
| **Serial / IMEI** | Mã số riêng duy nhất của từng chiếc máy (điện thoại, laptop, linh kiện...) để theo dõi bảo hành chính xác từng chiếc. |
| **Số Lô & Hạn dùng (Batch / FEFO)** | Cách quản lý hàng có hạn sử dụng (mỹ phẩm, thực phẩm): lô nào sắp hết hạn sẽ được ưu tiên xuất bán trước (**FEFO**). |
| **Đơn mua hàng (PO)** | Phiếu đặt hàng cửa hàng gửi cho Nhà cung cấp khi cần nhập thêm hàng về bán. |
| **Phiếu nhập kho (GRN)** | Phiếu xác nhận hàng đã thực sự về tới kho sau khi kiểm đếm, giúp tự động cộng tồn kho và tính giá vốn. |
| **Lệnh giao hàng (DO)** | Phiếu giao hàng cho khách hoặc đơn vị vận chuyển, kèm mã vận đơn và số Serial/IMEI của máy. |
| **VietQR** | Mã QR chuyển khoản ngân hàng chuẩn Việt Nam — khách chỉ cần mở app ngân hàng quét mã là tự điền đúng số tài khoản, số tiền và nội dung. |
| **Hóa đơn GTGT (Hóa đơn đỏ / VAT)** | Hóa đơn thuế hợp lệ theo quy định của cơ quan thuế (Nghị định 123 / Thông tư 78) xuất cho công ty hoặc cá nhân. |
| **Giá vốn (COGS / MWAC)** | Số tiền gốc cửa hàng bỏ ra để nhập món hàng đó (tự động tính bình quân sau mỗi lần nhập kho), giúp biết chính xác mỗi đơn lời hay lỗ bao nhiêu. |
| **Công nợ Phải thu (AR) / Phải trả (AP)** | **AR** là tiền khách hàng còn nợ cửa hàng; **AP** là tiền cửa hàng còn nợ nhà cung cấp. |
| **Sổ cái Kế toán (TT200)** | Hệ thống sổ sách ghi chép thu – chi – lời – lỗ theo chuẩn Thông tư 200 của Bộ Tài chính Việt Nam. |
| **Xác thực 2 bước (2FA / MFA)** | Lớp bảo vệ thêm ngoài mật khẩu: mỗi lần đăng nhập cần thêm mã 6 chữ số trên điện thoại để chống người lạ xâm nhập. |
| **Handheld PWA** | Giao diện gọn nhẹ mở trực tiếp trên điện thoại hoặc máy quét mã vạch cầm tay cho nhân viên kho đi kiểm hàng, dùng được cả khi rớt mạng Wi-Fi. |

---

## 08. Giới thiệu 8 Cửa hàng & Cách Truy cập Đúng Cổng (Current State Analysis)

### 8.1 Tổng quan Hệ sinh thái 8 Cửa hàng Chuyên ngành — `IMPLEMENTED`

ERP ELITE hỗ trợ vận hành đồng thời **8 cửa hàng thuộc 8 ngành hàng khác nhau**. Mỗi cửa hàng được tách thành **2 địa chỉ (cổng) độc lập**:
- **Cổng Khách hàng (`5001` đến `5008`):** Dành cho khách mua sắm trực tuyến.
- **Cổng Quản trị (`6001` đến `6008`):** Dành riêng cho nhân viên và quản lý của cửa hàng đó.

> **Lưu ý quan trọng:** Hệ thống bảo vệ dữ liệu riêng biệt cho từng cửa hàng. Nhân viên của cửa hàng Laptop (`:6002`) sẽ không thể đăng nhập nhầm vào cửa hàng Vàng bạc (`:6006`), và khách hàng cũng không bao giờ vào được trang Quản trị của nhân viên.

![Hình 1: Sơ đồ tổng quan Hệ sinh thái 8 Cửa hàng Chuyên ngành và 2 Cổng tách biệt trong ERP ELITE](images/user-manual/54_diagram_ecosystem_overview.png)

| STT | Tên cửa hàng | Ngành hàng chuyên biệt | Chính sách Tài khoản Khách hàng | Địa chỉ Khách mua hàng | Địa chỉ Nhân viên Quản trị |
| :-: | :--- | :--- | :--- | :---: | :---: |
| 1 | **ELITE Mobile** | Điện thoại & Máy tính bảng | Dùng chung tài khoản & ví điểm **ELITE Group** | `http://localhost:5001` | `http://localhost:6001` |
| 2 | **ELITE PC & Gear** | Laptop, Máy tính & Linh kiện | Dùng chung tài khoản & ví điểm **ELITE Group** | `http://localhost:5002` | `http://localhost:6002` |
| 3 | **ELITE Điện Máy** | Điện lạnh & Gia dụng | Dùng chung tài khoản & ví điểm **ELITE Group** | `http://localhost:5003` | `http://localhost:6003` |
| 4 | **ELITE Fashion Studio** | Thời trang Nam Nữ | Tài khoản & điểm thưởng **riêng cửa hàng** | `http://localhost:5004` | `http://localhost:6004` |
| 5 | **ELITE Shoes & Bags** | Giày dép & Túi xách | Tài khoản & điểm thưởng **riêng cửa hàng** | `http://localhost:5005` | `http://localhost:6005` |
| 6 | **ELITE Fine Jewelry** | Vàng bạc & Đá quý | Tài khoản & điểm thưởng **riêng cửa hàng** | `http://localhost:5006` | `http://localhost:6006` |
| 7 | **ELITE Beauty & Spa** | Mỹ phẩm Chính hãng | Tài khoản & điểm thưởng **riêng cửa hàng** | `http://localhost:5007` | `http://localhost:6007` |
| 8 | **ELITE Gourmet F&B** | Thực phẩm & Đồ uống | Tài khoản & điểm thưởng **riêng cửa hàng** | `http://localhost:5008` | `http://localhost:6008` |

### 8.2 Giao diện Tự động Thích ứng theo Ngành hàng — `IMPLEMENTED`

Một điểm rất thông minh của ERP ELITE là **mỗi ngành hàng sẽ có giao diện, màu sắc, bộ lọc và tên gọi riêng** phù hợp nhất với thói quen người mua:
- Cửa hàng **Laptop & PC** tập trung bộ lọc cấu hình (CPU, RAM, Card đồ họa) và bảo hành theo số Serial từng linh kiện.
- Cửa hàng **Vàng bạc & Đá quý** mang phong cách sang trọng, có bảng giá vàng theo ngày, bộ lọc tuổi vàng (18K/24K), đá đính (Kim cương GIA/Ngọc trai) và tính năng bán ra/thu đổi tại quầy.
- Cửa hàng **Thời trang / Giày dép** nổi bật bộ lọc kích cỡ (Size) và màu sắc; **Mỹ phẩm / Thực phẩm** quản lý chặt số Lô và Hạn sử dụng.

![Hình 2: Minh họa trang web Cửa hàng Vàng bạc (ELITE Fine Jewelry) tự động đổi màu sắc, bố cục và bộ lọc theo ngành](images/user-manual/08_storefront_jewelry_showcase.png)

---

## 09. Ai Dùng Chức năng Nào? — Bảng Phân công theo Vai trò (Requirements)

Tùy vào công việc của bạn, hệ thống sẽ chỉ hiển thị những menu cần thiết để giao diện luôn gọn gàng, tránh bấm nhầm:

| Vai trò của bạn | Bạn cần đọc phần nào trong tài liệu này? | Các công việc chính hàng ngày | Trạng thái |
| :--- | :--- | :--- | :---: |
| **Khách hàng mua sắm** | **Phần 1** (`10.1`) | Xem hàng, đăng ký/đăng nhập, bỏ giỏ hàng, gửi yêu cầu đặt hàng, theo dõi đơn, xem điểm thưởng & bảo hành. | `IMPLEMENTED` |
| **Nhân viên Bán hàng / Thu ngân** | **Phần 2, 3, 5, 9** (`10.2`, `10.3`, `10.5`, `10.9`) | Tính tiền tại quầy (POS / Formula POS), tiếp nhận & gọi xác nhận đơn Online, thu tiền, xuất hóa đơn GTGT, xử lý trả hàng, lưu hồ sơ khách. | `IMPLEMENTED` |
| **Nhân viên Mua hàng** | **Phần 3, 7** (`10.3`, `10.7`) | Quản lý nhà cung cấp, tạo đơn đặt hàng (PO), nhập hàng về kho (GRN), theo dõi tiền cần trả nhà cung cấp. | `IMPLEMENTED` |
| **Nhân viên / Quản lý Kho** | **Phần 3, 6, 8** (`10.3`, `10.6`, `10.8`) | Quản lý danh mục sản phẩm, theo dõi tồn kho, xếp vị trí kệ, xuất kho, giao hàng & gán Serial, chuyển kho, kiểm kê, dùng máy quét Handheld. | `IMPLEMENTED` |
| **Kế toán** | **Phần 3, 5, 7, 9, 10** (`10.3`, `10.5`, `10.7`, `10.9`, `10.10`) | Kiểm tra hóa đơn GTGT, theo dõi công nợ khách hàng & nhà cung cấp, xem Sổ cái TT200, báo cáo lời/lỗ, chốt ca cuối ngày. | `IMPLEMENTED` |
| **Quản lý / Chủ cửa hàng** | **Phần 4, 6, 10, 11** (`10.4`, `10.6`, `10.10`, `10.11`) | Xem bảng Tổng quan điều hành, quản lý giá bán & biên lợi nhuận, duyệt yêu cầu, phân quyền nhân viên, cài đặt VietQR, bảo mật & đổi thuật ngữ. | `IMPLEMENTED` |

---

## 10. Hướng dẫn Chi tiết Từng Chức năng (Detailed Specification)

### 10.1 Phần 1 — Hướng dẫn Mua sắm Online cho Khách hàng (7 màn hình) — `IMPLEMENTED`

Phần này dành cho **khách hàng mua sắm trên trang web cửa hàng** (cổng `:5001` đến `:5008`). Giao diện được thiết kế đơn giản như các sàn thương mại điện tử quen thuộc.

#### 10.1.1 Trang chủ Cửa hàng (`/`)
- **Dùng để làm gì?** Nơi đầu tiên bạn ghé thăm để xem các chương trình ưu đãi nổi bật, chọn nhanh ngành hàng hoặc gõ tên sản phẩm cần tìm.
- **Hình ảnh minh họa:**

![Hình 3: Trang chủ Cửa hàng trực tuyến (ví dụ ELITE PC & Gear)](images/user-manual/01_storefront_home.png)

- **Cách sử dụng từng bước:**
  1. **Tìm sản phẩm nhanh:** Gõ tên sản phẩm bạn muốn tìm (ví dụ: *MacBook*, *Laptop RTX*, *Nhẫn vàng*) vào ô tìm kiếm ở giữa thanh trên cùng rồi bấm nút **Tìm kiếm**.
  2. **Chọn theo danh mục:** Bấm vào các thẻ danh mục ngay bên dưới thanh tìm kiếm (ví dụ: *Laptop & Máy tính xách tay*, *Màn hình Máy tính*...) hoặc bấm nút **Khám phá Phần cứng** / **Tất cả sản phẩm**.
  3. **Đổi màu sáng/tối dịu mắt:** Ở góc trên bên phải, bấm nút **Sáng / Tối** để chuyển nền màn hình theo sở thích, hoặc bấm **Giao diện** để tùy chỉnh tông màu.
  4. **Mở tài khoản & Giỏ hàng:** Góc trên bên phải luôn có nút **Đăng nhập** và nút **Giỏ hàng** (hiển thị số lượng món đang chọn).

---

#### 10.1.2 Danh mục Sản phẩm & Bộ lọc Thông minh (`/products`)
- **Dùng để làm gì?** Giúp bạn thu hẹp hàng nghìn sản phẩm xuống đúng vài món phù hợp nhu cầu và túi tiền chỉ trong vài giây.
- **Cách mở:** Bấm **Tất cả sản phẩm** hoặc chọn bất kỳ danh mục nào trên thanh menu đầu trang.
- **Hình ảnh minh họa:**

![Hình 4: Trang Danh mục sản phẩm kèm bộ lọc theo thông số, mức giá và thương hiệu](images/user-manual/02_storefront_products.png)

- **Cách sử dụng từng bước:**
  1. **Lọc bên trái hoặc thanh trên:** Chọn **Danh mục**, **Thương hiệu**, **Mức giá** hoặc **Thông số riêng của ngành** (ví dụ với PC là CPU, RAM, Card màn hình; với Thời trang là Size, Màu sắc; với Vàng bạc là Tuổi vàng, Đá đính).
  2. **Sắp xếp danh sách:** Chọn sắp xếp theo *Mới nhất*, *Giá thấp đến cao* hoặc *Giá cao đến thấp*.
  3. **Xem chi tiết hoặc chọn mua nhanh:** Bấm trực tiếp vào ảnh/tên sản phẩm để xem kỹ thông số, hoặc bấm nút **Thêm nhanh vào giỏ** để bỏ ngay vào giỏ hàng.

---

#### 10.1.3 Trang Chi tiết Sản phẩm (`/products/:productId`)
- **Dùng để làm gì?** Xem đầy đủ hình ảnh, chọn đúng phiên bản/màu sắc/cấu hình, kiểm tra hàng còn sẵn tại showroom hay không, đọc thông số kỹ thuật và chính sách bảo hành trước khi đặt mua.
- **Hình ảnh minh họa:**

![Hình 5: Trang Chi tiết sản phẩm hiển thị ảnh, giá bán, tồn kho sẵn có và các nút đặt mua](images/user-manual/03_storefront_product_detail.png)

- **Cách sử dụng từng bước:**
  1. **Chọn phiên bản phù hợp:** Nếu sản phẩm có nhiều phiên bản (ví dụ màu sắc, dung lượng, kích cỡ), bấm vào từng ô phiên bản — giá tiền và tình trạng còn hàng sẽ tự cập nhật ngay lập tức.
  2. **Kiểm tra tồn kho & ưu đãi:** Xem số lượng hàng đang có sẵn tại cửa hàng, thời gian bảo hành và các cam kết đi kèm.
  3. **Xem thông số & hỏi tư vấn:** Kéo xuống dưới để xem bảng **Thông số kỹ thuật chi tiết**, mô tả nổi bật hoặc gửi câu hỏi cần tư vấn.
  4. **Chọn mua:** Bấm **Thêm vào giỏ** (nếu bạn muốn chọn thêm món khác) hoặc bấm **Đặt mua ngay** (để chuyển thẳng sang bước giỏ hàng/đặt hàng).

---

#### 10.1.4 Đăng nhập & Đăng ký Tài khoản Khách hàng (`/account/login`)
- **Dùng để làm gì?** Tạo tài khoản cá nhân để lưu giỏ hàng, gửi yêu cầu đặt hàng, theo dõi đơn hàng của riêng bạn, tích điểm thưởng và tra cứu bảo hành điện tử.
- **Cách mở:** Bấm nút **Khách hàng Đăng nhập** ở góc trên bên phải màn hình.
- **Hình ảnh minh họa:**

![Hình 6: Màn hình Đăng nhập dành cho khách hàng đã có tài khoản](images/user-manual/04_storefront_login.png)

![Hình 7: Tab Đăng ký tài khoản mới dành cho khách hàng lần đầu mua sắm](images/user-manual/04b_storefront_register.png)

- **Cách sử dụng từng bước:**
  - **Nếu bạn là khách hàng mới (chưa có tài khoản):**
    1. Bấm chuyển sang tab **Đăng ký tài khoản mới**.
    2. Nhập **Họ và tên** và **Số điện thoại** (10–11 chữ số để nhân viên liên hệ xác nhận đơn).
    3. Nhập **Tên đăng nhập** (có thể để trống, phần mềm tự dùng số điện thoại cho dễ nhớ) và **Email** (không bắt buộc).
    4. Tạo **Mật khẩu** (ít nhất 8 ký tự, có cả chữ cái và chữ số) và nhập lại mật khẩu xác nhận.
    5. Bấm **Đăng ký & Đăng nhập ngay**. Hệ thống tự động tạo hồ sơ khách hàng thân thiết trong cửa hàng để bạn nhận đầy đủ quyền lợi tích điểm và bảo hành.
  - **Nếu bạn đã có tài khoản:**
    1. Giữ nguyên ở tab **Đăng nhập**, nhập **Tài khoản / Số điện thoại** và **Mật khẩu**.
    2. Bấm **Đăng nhập & Tiếp tục mua sắm**.

> **Mẹo hay:** Với 3 cửa hàng công nghệ **ELITE Mobile, ELITE PC & Gear và ELITE Điện Máy**, bạn chỉ cần đăng ký **1 tài khoản duy nhất** là có thể đăng nhập và dùng chung ví điểm thưởng ở cả 3 nơi!

---

#### 10.1.5 Giỏ hàng & Áp dụng Mã giảm giá (`/cart`)
- **Dùng để làm gì?** Kiểm tra lại toàn bộ món hàng định mua, điều chỉnh số lượng, nhập mã giảm giá và xem tổng số tiền dự kiến (gồm thuế GTGT) trước khi gửi đơn.
- **Cách mở:** Bấm nút **Giỏ hàng** ở góc trên bên phải.
- **Hình ảnh minh họa:**

![Hình 8: Màn hình Giỏ hàng hiển thị sản phẩm đã chọn, thanh miễn phí vận chuyển, mã ưu đãi và tạm tính](images/user-manual/05_storefront_cart.png)

- **Cách sử dụng từng bước:**
  1. **Chỉnh số lượng hoặc xóa món:** Bấm nút **`+`** hoặc **`-`** bên cạnh sản phẩm để tăng/giảm số lượng; bấm biểu tượng **Thùng rác** nếu muốn bỏ món hàng đó ra khỏi giỏ.
  2. **Áp dụng mã ưu đãi (Voucher):** Gõ mã giảm giá vào ô *Nhập mã ưu đãi...* rồi bấm **Áp dụng**, hoặc bấm thẳng vào các thẻ mã gợi ý ngay bên dưới (ví dụ: **`+ Chọn ERP10 (-10%)`**, **`+ Chọn ELITE200K (-200K)`**).
  3. **Kiểm tra tổng tiền & tiếp tục:** Xem phần *Tóm tắt đơn hàng* bên phải (Tạm tính, Chiết khấu, Thuế GTGT, Tổng giá trị dự kiến), sau đó bấm nút **Tiến hành đặt hàng →**.

---

#### 10.1.6 Gửi Yêu cầu Đặt hàng (`/checkout`)
- **Dùng để làm gì?** Điền địa chỉ nhận hàng, chọn hình thức giao nhận và phương thức thanh toán dự kiến để gửi yêu cầu đặt hàng đến cửa hàng.
- **Hình ảnh minh họa:**

![Hình 9: Màn hình Gửi yêu cầu đặt hàng — rõ ràng 2 bước Nhận hàng và Phương thức thanh toán dự kiến](images/user-manual/06_storefront_checkout.png)

- **Cách sử dụng từng bước:**
  1. **Chọn hình thức nhận hàng (Mục 1):**
     - Chọn **Giao hàng tận nơi** nếu muốn cửa hàng gửi ship về nhà (miễn phí vận chuyển cho đơn đạt mức quy định).
     - Hoặc chọn **Nhận tại Showroom (Click & Collect)** nếu muốn ghé trực tiếp cửa hàng nhận máy.
  2. **Kiểm tra thông tin liên hệ:** Họ tên và Số điện thoại được điền sẵn từ tài khoản của bạn. Hãy nhập đầy đủ **Địa chỉ giao hàng chi tiết** (số nhà, đường, phường/xã, quận/huyện, tỉnh/thành) và thêm **Ghi chú** nếu cần (ví dụ: *"Cần xuất hóa đơn VAT công ty"*, *"Gọi trước 30 phút khi giao"*).
  3. **Chọn phương thức thanh toán dự kiến (Mục 2):** Chọn *Thanh toán khi nhận hàng (COD)*, *Chuyển khoản ngân hàng sau khi xác nhận*, *Thanh toán trực tiếp tại cửa hàng* hoặc *Tư vấn trả góp*.
  4. **Hoàn tất gửi yêu cầu:** Bấm nút **Gửi yêu cầu đặt hàng**. Màn hình sẽ hiển thị **Mã đơn hàng** (`SO-...`) kèm nút **Sao chép** và nút **Theo dõi đơn hàng của tôi**.

> **Lưu ý an tâm cho Khách hàng:** Tại bước gửi yêu cầu này, bạn **chưa cần chuyển khoản tiền ngay**. Cửa hàng sẽ nhận yêu cầu ở trạng thái **Chờ cửa hàng xác nhận**, nhân viên sẽ gọi điện cho bạn xác nhận còn hàng, thời gian giao và hướng dẫn thanh toán (hoặc gửi mã VietQR) sau khi bạn đồng ý.

---

#### 10.1.7 Cổng Khách hàng Cá nhân (`/account`)
- **Dùng để làm gì?** Quản lý toàn bộ lịch sử mua hàng, sổ địa chỉ giao nhận, điểm thưởng tích lũy và phiếu bảo hành điện tử của riêng bạn tại một nơi.
- **Cách mở:** Sau khi đăng nhập, bấm vào **Tên tài khoản** của bạn ở góc trên bên phải màn hình.
- **Hình ảnh minh họa:**

![Hình 10: Cổng Khách hàng cá nhân với 4 mục Lịch sử đơn hàng, Sổ địa chỉ, Ví Điểm và Bảo hành điện tử](images/user-manual/07_storefront_account.png)

- **Hướng dẫn sử dụng 4 tab tiện ích:**
  1. **Tab Lịch sử đơn hàng:** Xem toàn bộ đơn bạn đã đặt, trạng thái xử lý mới nhất và số tiền. Bấm nút **Chi tiết** trên từng đơn để xem danh sách món hàng và nhật ký xử lý theo giờ Việt Nam. Nếu đơn vẫn đang ở trạng thái **Chờ cửa hàng xác nhận** và bạn đổi ý, bạn có thể bấm nút **Hủy yêu cầu** ngay tại đây.
  2. **Tab Sổ địa chỉ:** Lưu sẵn địa chỉ nhà riêng, cơ quan để lần sau đặt hàng không phải gõ lại.
  3. **Tab Ví Điểm Liên Chuỗi / Điểm thưởng Cửa hàng:** Xem số dư điểm thưởng hiện có (tự động cộng sau khi đơn được xác nhận thanh toán) và lịch sử tích/đổi điểm.
  4. **Tab Bảo hành điện tử:** Tra cứu nhanh thời hạn bảo hành cho các sản phẩm đã mua theo số Serial/IMEI.

---

### 10.2 Phần 2 — Màn hình Phụ tại Quầy & Bảng Giá TV Công khai (2 màn hình) — `IMPLEMENTED`

Hai màn hình này không cần đăng nhập tài khoản, rất tiện để mở toàn màn hình (`F11`) trên màn hình phụ tại quầy thu ngân hoặc trên màn hình TV lớn treo tại sảnh cửa hàng.

#### 10.2.1 Màn hình Phụ tại Quầy cho Khách hàng (`/customer-display?org=<MÃ_CỬA_HÀNG>`)
- **Dùng để làm gì?** Đặt quay mặt ra phía khách hàng tại quầy thanh toán. Khi thu ngân quét sản phẩm trên máy POS, khách hàng nhìn thấy ngay từng món hàng, đơn giá, giảm giá và tổng tiền phải trả — tạo sự minh bạch và tin tưởng tuyệt đối. Khi quầy chưa có khách, màn hình tự động hiển thị danh sách sản phẩm nổi bật cùng đồng hồ trực tiếp.
- **Cách mở nhanh:** Ngay trên màn hình Bán hàng tại quầy (POS), thu ngân chỉ cần bấm nút **Màn hình Phụ ↗** rồi kéo cửa sổ vừa mở sang màn hình thứ hai hướng về phía khách hàng.
- **Hình ảnh minh họa:**

![Hình 11: Màn hình phụ tại quầy hướng về phía khách hàng — tự động hiển thị giỏ hàng đang tính tiền hoặc sản phẩm nổi bật](images/user-manual/09_customer_display.png)

---

#### 10.2.2 Bảng Giá TV Công khai treo tại Sảnh (`/price-board?org=<MÃ_CỬA_HÀNG>`)
- **Dùng để làm gì?** Chiếu trực tiếp lên TV lớn tại sảnh cửa hàng để khách dễ quan sát giá niêm yết và tự động cập nhật sau mỗi 30 giây mà nhân viên không cần làm mới thủ công.
  - Với ngành **Vàng bạc & Đá quý (`?org=STORE-JEWELRY`)**: Hiển thị Bảng giá mua vào / bán ra theo từng loại vàng (Vàng 9999, SJC, Vàng 18K, 14K...) cùng mũi tên biến động tăng/giảm rất bắt mắt.
  - Với ngành **Máy tính / Điện thoại / Bán lẻ (`?org=STORE-PC`)**: Tự động chuyển sang giao diện trưng bày sản phẩm nổi bật và giá bán mới nhất.
- **Cách mở nhanh:** Mở đường dẫn `/price-board?org=STORE-JEWELRY` (hoặc bấm nút **Mở màn hình TV** từ mục *Bảng Giá Ngày & Bảng Giá TV* trong trang Quản trị), sau đó nhấn phím **`F11`** để phóng to toàn màn hình TV.
- **Hình ảnh minh họa:**

![Hình 12: Bảng giá TV Công khai cho cửa hàng Vàng bạc — hiển thị rõ giá mua vào, giá bán ra và biến động trong ngày](images/user-manual/10_price_board_jewelry.png)

![Hình 13: Bảng giá TV Công khai cho cửa hàng Laptop & PC — tự động trình chiếu các sản phẩm cấu hình nổi bật](images/user-manual/11_price_board_pc.png)

---

### 10.3 Phần 3 — Đăng nhập Nhân viên, Làm quen Menu & Đổi Giao diện — `IMPLEMENTED`

#### 10.3.1 Đăng nhập Cổng Quản trị (`/admin/login`)
- **Dùng để làm gì?** Xác thực danh tính nhân viên và mở đúng không gian làm việc của cửa hàng bạn phụ trách.
- **Cách mở:** Truy cập đúng cổng Quản trị của cửa hàng bạn (từ `:6001` đến `:6008` theo bảng ở Mục 08).
- **Hình ảnh minh họa:**

![Hình 14: Màn hình Đăng nhập Cổng Quản trị — có thông báo rõ tên cửa hàng và khóa cô lập ngành hàng](images/user-manual/12_admin_login.png)

- **Cách thực hiện từng bước:**
  1. Kiểm tra dòng nhãn màu phía trên tiêu đề (ví dụ: *Cổng Quản trị Riêng :6002 · STORE-PC*) để chắc chắn bạn đang mở đúng cửa hàng của mình.
  2. Nhập **Tài khoản nhân viên** và **Mật khẩu xác thực** do Quản trị viên cấp.
  3. Bấm nút **Đăng nhập Hệ thống ERP**.
  4. *(Nếu tài khoản của bạn có bật xác thực 2 bước 2FA)*: Nhập mã 6 chữ số đang hiện trên ứng dụng Authenticator trên điện thoại để hoàn tất.

> **Lưu ý bảo mật:** Tuyệt đối không chia sẻ tài khoản nhân viên cho người khác. Khi rời khỏi máy tính tại quầy, hãy bấm biểu tượng **Đăng xuất** ở góc trên bên phải để tránh người khác thao tác nhầm dưới tên của bạn.

---

#### 10.3.2 Làm quen Thanh Menu, Tìm nhanh `Ctrl + K` & Cá nhân hóa Giao diện
- **Dùng để làm gì?** Giúp nhân viên di chuyển cực nhanh giữa 40 chức năng mà không cần nhớ vị trí từng menu, đồng thời tùy chỉnh màu sắc/cỡ chữ dịu mắt theo thói quen cá nhân.
- **Hình ảnh minh họa:**

![Hình 15: Bảng tùy chỉnh Phong cách giao diện (Sáng/Tối, màu nhấn, độ thoáng) cùng thanh điều hướng và hộp tìm nhanh Ctrl+K](images/user-manual/13_admin_appearance_navigation.png)

- **4 mẹo thao tác cực nhanh cho mọi nhân viên:**
  1. **2 nút ghim luôn ở đầu menu trái:** **Tổng quan điều hành** và **Bán hàng tại quầy (POS)** luôn nằm trên cùng để bạn mở chỉ bằng 1 cú bấm chuột.
  2. **Lọc menu gõ tiếng Việt không dấu:** Gõ vài chữ ngắn vào ô *Lọc menu* ở cột trái (ví dụ: gõ `hoa don`, `gia von`, `ton kho`) — menu sẽ lọc ngay ra đúng chức năng cần tìm.
  3. **Nhảy trang siêu tốc bằng `Ctrl + K`:** Dù đang ở bất kỳ màn hình nào, chỉ cần nhấn tổ hợp phím **`Ctrl + K`** (hoặc bấm ô *Tìm chức năng...* trên thanh trên cùng), gõ tên chức năng và nhấn `Enter` là chuyển thẳng tới nơi.
  4. **Đổi Phong cách giao diện:** Bấm nút **Phong cách** ở góc trên bên phải để chọn giao diện **Sáng** hoặc **Tối**, đổi tông màu nút bấm yêu thích, và chọn mật độ hiển thị (*Thoải mái* cho dễ đọc hoặc *Gọn* để xem được nhiều dòng bảng hơn). Ngoài ra, bấm nút **Storefront** ở kế bên để mở nhanh trang web bán hàng của cửa hàng.

---

### 10.4 Phần 4 — Bảng Tổng quan Điều hành cho Quản lý (`/admin/dashboard`) — `IMPLEMENTED`

- **Dùng để làm gì?** Giống như "bảng đồng hồ trên xe hơi" dành cho Quản lý và Chủ cửa hàng: chỉ cần nhìn vào 1 màn hình duy nhất là nắm ngay hôm nay bán được bao nhiêu tiền, lãi gộp bao nhiêu %, kho còn bao nhiêu hàng và có món nào sắp hết hoặc đang bán lỗ không.
- **Cách mở:** Bấm **Tổng quan điều hành** ở trên cùng thanh menu bên trái.
- **Hình ảnh minh họa:**

![Hình 16: Màn hình Tổng quan Điều hành hiển thị 6 thẻ chỉ số chính, bộ lọc thời gian/kho/kênh và biểu đồ Doanh thu – Giá vốn – Lãi gộp](images/user-manual/14_admin_dashboard.png)

- **Hướng dẫn đọc hiểu & thao tác từng bước:**
  1. **Chọn phạm vi muốn xem:** Ở khung bộ lọc trên cùng, bấm chọn nhanh khoảng thời gian (**Hôm nay**, **7 ngày**, **30 ngày**, **90 ngày**), chọn **Kho hàng** cụ thể hoặc **Kênh bán** (tại quầy, online, công thức...) rồi bấm **Làm mới**.
  2. **Đọc 6 thẻ chỉ số quan trọng nhất:**
     - **Doanh thu thuần:** Tổng tiền bán hàng thực tế (đã trừ thuế GTGT và hàng khách trả lại; không tính nhầm những đơn Web chưa gọi xác nhận).
     - **Giá vốn thực xuất:** Tổng tiền vốn của số hàng đã bán ra.
     - **Lợi nhuận gộp & Biên %:** Tiền lời trước chi phí vận hành và tỷ lệ % lời trên doanh thu.
     - **Đơn hàng hợp lệ & Giá trị đơn trung bình (AOV):** Số đơn đã chốt và trung bình mỗi khách mua bao nhiêu tiền.
     - **Giá trị Tồn kho hiện hành:** Tổng số tiền hàng đang nằm trong kho cùng tổng số lượng đơn vị và mã hàng.
     - **Cảnh báo vận hành cần xử lý:** Báo ngay có bao nhiêu mặt hàng sắp hết tồn kho hoặc đang đặt giá bán thấp hơn giá vốn.
  3. **Xem biểu đồ & kéo xuống xem chi tiết:**
     - Tick/bỏ tick ô **Giá vốn** và **Lãi/Lỗ gộp** để so sánh trực quan, hoặc bấm **Bảng số** nếu thích xem dạng con số từng ngày.
     - Xem **Cơ cấu theo Kênh bán** (biểu đồ tròn), bảng **Top sản phẩm sinh lời / Cảnh báo bán lỗ**, **Cảnh báo tồn kho thấp** và danh sách **Đơn bán hàng gần đây**.
  4. **Lối tắt nhanh:** Ngay dưới tiêu đề có 3 nút mở nhanh **Mở Quầy POS**, **Nhập GRN** và **Quản lý Giá**.

---

### 10.5 Phần 5 — Bán hàng tại Quầy, Xử lý Đơn Online, Hóa đơn Đỏ & Trả hàng (5 màn hình) — `IMPLEMENTED`

Đây là nhóm chức năng quan trọng nhất, được sử dụng liên tục mỗi ngày của đội ngũ Bán hàng và Thu ngân (nhóm menu **BÁN HÀNG & ĐƠN HÀNG**).

#### 10.5.1 Bán hàng tại Quầy (POS Tiêu chuẩn) — `/admin/orders/create`
- **Dùng để làm gì?** Tính tiền nhanh cho khách đến mua trực tiếp tại cửa hàng: quét mã vạch, lưu thông tin khách (hỗ trợ quét mã QR trên căn cước công dân gắn chip!), tạm giữ đơn treo khi khách chọn thêm đồ, thu tiền linh hoạt nhiều cách và in hóa đơn ngay lập tức.
- **Cách mở:** Bấm nút xanh **Bán hàng tại quầy (POS)** ở đầu menu trái.
- **Hình ảnh minh họa:**

![Hình 17: Màn hình Bán hàng tại quầy (POS) — bên trái là danh sách sản phẩm và tìm kiếm mã vạch, bên phải là thông tin khách hàng và thanh toán](images/user-manual/15_sales_pos.png)

- **Hướng dẫn bán một đơn hàng từng bước:**
  1. **Chọn Kho xuất hàng & Kiểu hiển thị:** Kiểm tra ô chọn **Kho** ở góc trên bên trái; chọn xem dạng **Tile** (ô hình ảnh to rõ) hoặc **Grid** (bảng danh sách gọn khi nhiều sản phẩm); bấm biểu tượng chiếc loa để bật/tắt tiếng *tít* khi quét mã vạch.
  2. **Thêm sản phẩm vào đơn:**
     - **Cách nhanh nhất:** Dùng súng quét mã vạch bắn vào tem sản phẩm (hoặc gõ tên / mã SKU / số Serial vào ô tìm kiếm rồi nhấn `Enter`).
     - **Cách bấm chuột:** Chạm/bấm trực tiếp vào ô sản phẩm trên màn hình.
  3. **Chọn thông tin Khách hàng (cột bên phải):**
     - Chọn **Khách lẻ** nếu khách mua nhanh không cần lưu thông tin, hoặc chọn **Khách đích danh** (bắt buộc với hàng điện tử/vàng bạc cần kích hoạt bảo hành).
     - Gõ SĐT hoặc tên khách vào ô *Tìm khách hàng* để chọn khách cũ.
     - **Tính năng cực tiện:** Nếu là khách mới, bấm biểu tượng **Quét mã QR CCCD** (đưa thẻ Căn cước công dân gắn chip vào camera/máy quét để tự động điền Họ tên, CCCD, Địa chỉ mà không cần gõ tay!), hoặc bấm biểu tượng **Thêm khách mới (`+`)** để tạo nhanh mã khách tự động.
  4. **Tạm giữ đơn treo khi khách đổi ý (`F8`):** Nếu đang tính dở mà khách muốn đi xem thêm đồ, nhấn phím **`F8`** (hoặc bấm nút **Lưu tạm (F8)**) để giữ tạm tối đa **5 đơn treo** cùng lúc và phục vụ khách tiếp theo.
  5. **Giảm giá & Thu tiền:**
     - Nhập **Mã ưu đãi** hoặc số tiền giảm giá (nếu có).
     - Chọn phương thức thanh toán: **Tiền mặt**, **VietQR** (hiện mã QR để khách quét chuyển khoản ngay), hoặc **Split** (thanh toán hỗn hợp: vừa đưa tiền mặt vừa chuyển khoản).
     - Bấm nút **Thu tiền & Xuất hóa đơn**. Hệ thống tự động trừ tồn kho, ghi nhận sổ kế toán và mở hộp thoại **In hóa đơn** đúng khổ giấy của cửa hàng.

---

#### 10.5.2 Bán hàng Theo Giá Phiên / Công thức / Cân ký (Formula POS) — `/admin/orders/formula-pos`
- **Dùng để làm gì?** Thiết kế riêng cho những ngành có cách tính giá đặc thù không cố định 1 con số:
  - **Cửa hàng Vàng bạc & Đá quý (`ELITE Fine Jewelry`):** Tự lấy giá vàng theo phiên mới nhất trong ngày, tính theo công thức *(Trọng lượng vàng × Giá vàng phiên + Tiền công chế tác)*, hỗ trợ cả **Bán ra** lẫn **Thu đổi (mua lại vàng cũ của khách)** trên cùng một hóa đơn!
  - **Cửa hàng Thực phẩm / Cân ký (`ELITE Gourmet F&B`):** Nhập trọng lượng cân thực tế (kg/gram) hoặc quét mã vạch cân điện tử, tự nhân theo đơn giá chợ trong ngày.
  - **Cửa hàng Điện máy / PC:** Bán kèm phí lắp đặt, phí dịch vụ cài đặt theo công thức.
- **Cách mở:** Menu **Bán hàng & Đơn hàng → Bán Vàng & Chế tác (Giá phiên)** (hoặc *Bán hàng Theo giá thời điểm* trong nhóm Cấu hình Giá nâng cao ở các ngành khác).
- **Hình ảnh minh họa:**

![Hình 18: Màn hình Bán hàng theo Giá phiên & Công thức (minh họa tại cửa hàng Vàng bạc với nút Bán ra / Thu đổi và chọn nhanh sản phẩm)](images/user-manual/16_sales_formula_pos.png)

- **Cách sử dụng từng bước:**
  1. Chọn loại giao dịch là **`+ Bán ra`** (khách mua mới) hoặc **`+ Thu đổi`** (khách bán lại / đổi cũ lấy mới).
  2. Quét tem trang sức / mã vạch vào ô tìm kiếm (phím tắt **`F2`** để đưa con trỏ về ô quét nhanh), hoặc bấm thẳng vào hàng nút **Chọn nhanh** ngay bên dưới để thêm món vào bảng tính.
  3. Trên từng dòng hàng, kiểm tra hoặc điều chỉnh **Trọng lượng (TLV/kg)**, **Đơn vị tính**, **Giá phiên** và **Tiền công / Phí dịch vụ** — thành tiền tự động tính ngay lập tức.
  4. Chọn khách hàng ở khung bên phải, chọn phương thức thanh toán (**Tiền mặt**, **VietQR**, **Thẻ / POS**, **Hỗn hợp**) rồi nhấn phím **`F9`** (hoặc bấm nút **Thu tiền & Xuất kho (F9)**) để hoàn tất.

> **Mẹo hay:** Trên thanh công cụ trên cùng có sẵn các nút mở nhanh **Mở Màn hình Phụ**, **Bảng Giá Ngày**, **Công thức** và **TV Board** để nhân viên kiểm tra giá phiên bất cứ lúc nào.

---

#### 10.5.3 Trung tâm Xử lý Đơn hàng — Đơn Web & Tại quầy (`/admin/orders/list`)
- **Dùng để làm gì?** Nơi tập trung toàn bộ đơn hàng bán tại quầy và **yêu cầu đặt hàng trực tuyến từ trang web khách hàng**. Nhân viên xử lý trọn vẹn vòng đời một đơn Online ngay tại đây: từ lúc khách vừa đặt → gọi xác nhận & giữ kho → thu tiền → giao hàng → hoàn tất → xuất hóa đơn GTGT.
- **Cách mở:** Menu **Bán hàng & Đơn hàng → Danh sách đơn hàng**.
- **Hình ảnh minh họa:**

![Hình 19: Trung tâm Xử lý Đơn hàng với thanh lọc trạng thái nổi bật tab "Đơn Web chờ xác nhận" và nút "Xử lý đơn"](images/user-manual/17_sales_order_list.png)

- **Hướng dẫn xử lý một Đơn đặt hàng Online từ A đến Z (5 bước chuẩn):**
  1. **Bước 1 — Tiếp nhận đơn mới:** Bấm vào tab **Đơn Web chờ xác nhận** (có chấm số màu cam báo đơn mới). Tìm đơn cần xử lý và bấm nút tím **Xử lý đơn**.
  2. **Bước 2 — Gọi xác nhận & Giữ hàng trong kho:**
     - Bấm vào số điện thoại khách để gọi xác nhận sản phẩm, địa chỉ và thời gian giao.
     - Nếu khách đồng ý mua: Bấm nút **Xác nhận đơn & Giữ tồn kho**, chọn **Kho xuất hàng**, điều chỉnh **Phí vận chuyển** hoặc **Giảm giá** (nếu có), nhập ghi chú rồi bấm xác nhận. Phần mềm sẽ tự động giữ phần hàng đó trong kho để không bị bán trùng cho người khác.
     - Nếu khách đổi ý hoặc hết hàng: Bấm **Từ chối / Hủy đơn** và nhập lý do rõ ràng (kho không bị trừ).
  3. **Bước 3 — Ghi nhận Thu tiền / Đối soát:**
     - Sau khi đơn đã chuyển sang **Đã xác nhận**, bấm **Thu tiền / Đối soát**.
     - Chọn cách thu (*Tiền mặt*, *Chuyển khoản VietQR*, *Thẻ*, hoặc *COD đã đối soát*), nhập số tiền thực nhận (có thể thu nhiều lần nếu khách đặt cọc trước) và mã giao dịch tham chiếu → bấm **Xác nhận đã thu tiền**. Phần mềm tự động hạch toán doanh thu và cộng điểm thưởng cho khách!
  4. **Bước 4 — Xuất kho & Giao hàng:**
     - Bấm **Xuất kho & Giao hàng**, chọn đơn vị giao (*Nhân viên cửa hàng*, *Khách nhận tại Showroom*, *GHN*, *GHTK*, *Viettel Post*), nhập **Mã vận đơn** và số **Serial/IMEI** của sản phẩm (nếu hàng có bảo hành) → bấm **Xuất kho & Tạo vận đơn**.
  5. **Bước 5 — Hoàn tất, Xuất Hóa đơn GTGT & In Phiếu:**
     - Khi khách đã nhận hàng và thanh toán đủ, bấm **Hoàn tất đơn**.
     - Khi cần xuất hóa đơn đỏ: Bấm **Xuất Hóa đơn GTGT**, nhập MST/Tên công ty/Địa chỉ/Email (hoặc tích chọn *Xuất hóa đơn cá nhân không MST*) → bấm **Phát hành Hóa đơn GTGT**.
     - Khi cần in phiếu giao hàng / hóa đơn nhiệt: Bấm **In Phiếu / Hóa đơn**, chọn khổ giấy phù hợp (ví dụ khổ K80 hóa đơn nhiệt hoặc khổ A5 Phiếu giao hàng & Bảo hành) → bấm **In ngay**.

---

#### 10.5.4 Hóa đơn Điện tử GTGT (`/admin/orders/invoices`)
- **Dùng để làm gì?** Quản lý tập trung toàn bộ Hóa đơn giá trị gia tăng (hóa đơn đỏ) đã phát hành theo chuẩn Nghị định 123 / Thông tư 78, tra cứu nhanh theo số hóa đơn hoặc mã số thuế, và phát hành hóa đơn cho các đơn chưa xuất.
- **Cách mở:** Menu **Bán hàng & Đơn hàng → Hóa đơn GTGT**.
- **Hình ảnh minh họa:**

![Hình 20: Màn hình Quản lý & Phát hành Hóa đơn Điện tử GTGT](images/user-manual/18_sales_invoices.png)

- **Cách sử dụng từng bước:**
  1. **Phát hành hóa đơn mới:** Chọn đơn hàng hợp lệ từ danh sách thả xuống (phần mềm tự động chỉ hiện những đơn đã xác nhận và chưa xuất hóa đơn để tránh xuất trùng), nhập thông tin người mua (Mã số thuế công ty hoặc chọn khách cá nhân), kiểm tra tiền hàng + thuế VAT rồi bấm **Phát hành Hóa đơn**.
  2. **Tra cứu & In sổ hóa đơn:** Dùng ô tìm kiếm để tìm theo số hóa đơn (`INV-...`), mã đơn hàng hoặc mã số thuế; bấm **In danh sách** hoặc xem chi tiết từng hóa đơn để gửi cho khách/kế toán.

---

#### 10.5.5 Trả hàng & Hoàn tiền (`/admin/orders/returns`)
- **Dùng để làm gì?** Xử lý minh bạch khi khách hàng mang sản phẩm quay lại trả hoặc đổi hàng — tự động tính lại số tiền cần hoàn, nhập lại kho (hoặc tách sang khu hàng lỗi), và điều chỉnh doanh thu/kế toán mà không bị lệch sổ.
- **Cách mở:** Menu **Bán hàng & Đơn hàng → Trả hàng & Hoàn tiền**.
- **Hình ảnh minh họa:**

![Hình 21: Màn hình Xử lý Trả hàng & Hoàn tiền cho khách hàng](images/user-manual/19_sales_returns.png)

- **Cách thực hiện từng bước:**
  1. Chọn **Đơn hàng** khách muốn trả từ danh sách các đơn đã giao/hoàn tất.
  2. Chọn từng sản phẩm khách trả lại và nhập **Số lượng trả**.
  3. Chọn **Tình trạng hàng trả về** rất quan trọng:
     - *Nhập lại kho bán tiếp* (hàng còn nguyên vẹn, mới 100%).
     - *Hàng lỗi / Cách ly* (hàng hỏng, trầy xước — không cộng vào số lượng bán được).
  4. Chọn **Phương thức hoàn tiền** (Tiền mặt / Chuyển khoản), ghi rõ lý do trả hàng rồi bấm **Xác nhận Trả hàng**.

---

### 10.6 Phần 6 — Quản lý Sản phẩm, Danh mục, Giá bán & Trang Web Bán hàng (7 màn hình) — `IMPLEMENTED`

Nhóm menu **SẢN PHẨM & QUẢN LÝ GIÁ** giúp bạn xây dựng kho hàng hóa gọn gàng, kiểm soát giá bán không bao giờ bị bán lỗ và trang trí trang web bán hàng thật chuyên nghiệp.

#### 10.6.1 Danh mục Sản phẩm (`/admin/master/products`)
- **Dùng để làm gì?** Quản lý toàn bộ danh sách mặt hàng của cửa hàng: thêm sản phẩm mới, chỉnh sửa thông tin, theo dõi trạng thái bán hàng (vòng đời) và quyết định món nào được hiện lên trang web bán online.
- **Cách mở:** Menu **Sản phẩm & Quản lý Giá → Danh mục sản phẩm**.
- **Hình ảnh minh họa:**

![Hình 22: Màn hình Danh mục Sản phẩm với thanh tìm kiếm đa năng, bộ lọc vòng đời, kênh hiển thị và nút Thêm sản phẩm](images/user-manual/20_master_products.png)

- **Cách sử dụng từng bước:**
  1. **Tìm kiếm & Lọc nhanh:** Gõ tên hàng, mã sản phẩm, SKU hoặc mã vạch vào ô tìm kiếm. Dùng 4 ô lọc ngay bên dưới để lọc theo **Danh mục ngành**, **Cách quản lý kho** (*Theo Serial/IMEI*, *Số lượng thường*, *Combo*), **Vòng đời sản phẩm** và **Kênh hiển thị**.
  2. **Hiểu rõ 5 trạng thái Vòng đời sản phẩm:**
     - *Bản nháp (`DRAFT`):* Đang soạn thông tin, chưa bán.
     - *Tạm giữ nhập kho (`HOLD`):* Hàng mới về đang kiểm tra chất lượng, chưa mở bán.
     - *Đang mở bán (`ACTIVE`):* Hàng đang kinh doanh bình thường.
     - *Tạm ngưng (`SUSPENDED`):* Tạm dừng bán một thời gian.
     - *Ngừng kinh doanh (`DISCONTINUED`):* Đã bỏ mẫu, chỉ giữ lịch sử tra cứu.
  3. **Kiểm soát hiển thị lên Web khách hàng:** Chọn kênh hiển thị (*Công khai trên Storefront*, *Sắp ra mắt*, *Chỉ bán tại quầy POS*, hoặc *Ẩn khỏi Storefront*).
  4. **Thêm sản phẩm mới:** Bấm nút xanh **`+ Thêm sản phẩm`**. Mã sản phẩm (`SP-000001`...) sẽ được **tự động sinh** để không bị trùng lặp (bạn vẫn có thể tích *Tự nhập mã* nếu muốn đặt mã riêng). Điền tên, danh mục, đơn vị tính, giá niêm yết, thời gian bảo hành và bấm **Lưu**.

---

#### 10.6.2 Quản lý Danh mục Ngành (`/admin/master/categories`)
- **Dùng để làm gì?** Sắp xếp sản phẩm thành các nhóm/cây danh mục gọn gàng (ví dụ: *Laptop → Laptop Gaming*, *Laptop Văn phòng*) để khách hàng dễ lọc trên trang web và cửa hàng dễ áp công thức giá theo nhóm.
- **Cách mở:** Menu **Sản phẩm & Quản lý Giá → Quản lý danh mục ngành**.
- **Hình ảnh minh họa:**

![Hình 23: Màn hình Quản lý Danh mục Ngành & Nhóm sản phẩm](images/user-manual/21_master_categories.png)

- **Cách sử dụng:** Bấm nút thêm danh mục mới, nhập tên danh mục, chọn danh mục cha (nếu là danh mục con), gán nhóm ngành và lưu lại. Khi cần sửa tên hoặc sắp xếp lại thứ tự hiển thị, bấm biểu tượng cây bút bên cạnh từng dòng.

---

#### 10.6.3 Quản lý Giá bán & Biên Lợi nhuận (`/admin/pricing/management`)
- **Dùng để làm gì?** Giúp quản lý kiểm soát giá bán lẻ, giá sỉ, giá khách VIP trên một bảng duy nhất và **tự động bật cảnh báo màu đỏ** ngay nếu có sản phẩm nào giá bán đang thấp hơn giá vốn (nguy cơ bán lỗ!).
- **Cách mở:** Menu **Sản phẩm & Quản lý Giá → Quản lý Giá & Biên lợi nhuận**.
- **Hình ảnh minh họa:**

![Hình 24: Màn hình Quản lý Giá bán & Biên lợi nhuận — đối chiếu trực tiếp Giá vốn, Giá bán và % Lợi nhuận từng mặt hàng](images/user-manual/22_pricing_management.png)

- **Cách sử dụng từng bước:**
  1. **Kiểm tra sản phẩm có biên lợi nhuận thấp / bán lỗ:** Xem các thẻ thống kê đầu trang và lọc các mặt hàng bị cảnh báo đỏ để điều chỉnh giá kịp thời.
  2. **Thiết lập Bảng giá đa cấp:** Chọn bảng giá muốn chỉnh (*Giá bán lẻ chuẩn*, *Giá sỉ / Đại lý*, *Giá thành viên VIP*).
  3. **Sửa từng món hoặc tính giá hàng loạt:** Nhập giá mới trực tiếp vào từng dòng sản phẩm, hoặc dùng tính năng **Áp công thức hàng loạt** (ví dụ: tự động lấy Giá vốn + 20% lợi nhuận) rồi bấm **Lưu bảng giá**.

---

#### 10.6.4 Bảng Giá Ngày & Bảng Giá TV (`/admin/pricing/daily-schedules`)
- **Dùng để làm gì?** Dành cho các cửa hàng có giá thay đổi mỗi ngày (như Tiệm vàng bạc, Thực phẩm tươi sống, Hải sản...). Nhân viên chỉ cần cập nhật giá mới buổi sáng và bấm công bố là **toàn bộ quầy tính tiền POS lẫn màn hình TV treo ngoài sảnh tự động nhảy sang giá mới ngay lập tức**.
- **Cách mở:** Menu **Sản phẩm & Quản lý Giá → Bảng Giá Ngày & Bảng Giá TV**.
- **Hình ảnh minh họa:**

![Hình 25: Màn hình Bảng Giá Ngày & Bảng Giá TV — nhập giá mua vào/bán ra, chọn hiển thị TV và công bố phiên mới](images/user-manual/23_pricing_daily_schedules.png)

- **Cách sử dụng từng bước:**
  1. Kiểm tra danh sách các mã giá biến động (ví dụ: *Vàng Nhẫn Tròn 9999*, *Vàng Miếng SJC*, *Vàng Trang Sức 18K*). Nếu hôm nay chưa công bố phiên mới, phần mềm tự động kế thừa giá phiên gần nhất để quầy bán hàng không bị gián đoạn.
  2. Nhập **Giá mua vào** và **Giá bán ra** mới cho từng loại, tích chọn ô hiển thị trên TV nếu muốn chiếu lên sảnh.
  3. Bấm **Công bố phiên mới** để áp dụng chính thức.
  4. Bấm **Copy link TV** hoặc **Mở màn hình TV** để mở bảng giá công khai chiếu lên TV cửa hàng.

---

#### 10.6.5 Công thức Tính giá & Nhóm hàng (`/admin/pricing/formulas`)
- **Dùng để làm gì?** Cho phép cửa hàng tự cài đặt quy tắc tính tiền theo đặc thù ngành (như tính tiền vàng theo tuổi + trọng lượng + công chế tác, tính hàng cân ký, hoặc tính giá máy + phí lắp đặt) và chọn những cột thông tin nào sẽ hiện ra trên màn hình bán hàng Formula POS.
- **Cách mở:** Menu **Sản phẩm & Quản lý Giá → Công thức Tính giá & Nhóm hàng**.
- **Hình ảnh minh họa:**

![Hình 26: Màn hình Cấu hình Công thức Tính giá & Nhóm hàng theo ngành](images/user-manual/24_pricing_formulas.png)

- **Cách sử dụng từng bước:**
  1. Bấm nút tạo công thức mới (mã công thức `CT-0001` tự động sinh).
  2. Chọn **Chế độ tính giá** phù hợp (Giá cố định, Trọng lượng × Giá phiên + Tiền công, Giá + Phí dịch vụ...).
  3. Tích chọn các cột cần hiển thị khi nhân viên bán hàng thao tác và gán công thức này cho nhóm danh mục sản phẩm tương ứng rồi bấm **Lưu**.

---

#### 10.6.6 Lịch sử Giá vốn & Lô nhập (`/admin/pricing/cost-layers`)
- **Dùng để làm gì?** Xem lại minh bạch từng đợt nhập hàng trong quá khứ: lô hàng đó nhập ngày nào, giá mua gốc bao nhiêu, cộng thêm bao nhiêu tiền vận chuyển/nhập khẩu và còn lại bao nhiêu cái trong kho.
- **Cách mở:** Menu **Sản phẩm & Quản lý Giá → Lịch sử Giá vốn & Lô nhập**.
- **Hình ảnh minh họa:**

![Hình 27: Màn hình Lịch sử Giá vốn & Lô nhập (Cost Layers) theo dõi chi tiết từng lô hàng nhập kho](images/user-manual/25_pricing_cost_layers.png)

- **Cách sử dụng:** Chọn kho hoặc tìm tên sản phẩm cần kiểm tra. Bảng sẽ liệt kê lần lượt từng lớp lô nhập, đơn giá nhập thực tế (đã cộng chi phí vận chuyển nếu có) và số lượng còn tồn của từng lô để kế toán và quản lý dễ dàng đối chiếu giá vốn.

---

#### 10.6.7 Thiết kế & Biên tập Hiển thị Web bán hàng (`/admin/master/storefront-display`)
- **Dùng để làm gì?** Giúp nhân viên marketing hoặc chủ cửa hàng tự chỉnh sửa giao diện trang web bán hàng và viết nội dung giới thiệu sản phẩm thật hấp dẫn (thêm ảnh đẹp, điểm nổi bật, thông số kỹ thuật, câu hỏi thường gặp) mà **không cần biết lập trình**.
- **Cách mở:** Menu **Sản phẩm & Quản lý Giá → Hiển thị Storefront**.
- **Hình ảnh minh họa:**

![Hình 28: Màn hình Quản trị Hiển thị Storefront gồm 3 tab Thiết lập bố cục, Biên tập nội dung sản phẩm và Xem trước trực tiếp](images/user-manual/26_master_storefront_display.png)

- **Cách sử dụng 3 tab trực quan:**
  1. **Tab 1 — Cấu hình Bố cục & Khối hiển thị:** Bật/tắt các mục hiển thị trên trang chi tiết sản phẩm phù hợp với ngành hàng (ví dụ: bảng thông số, chính sách bảo hành, sản phẩm tương tự, câu hỏi thường gặp).
  2. **Tab 2 — Biên tập Nội dung Chi tiết Sản phẩm:** Chọn một sản phẩm cụ thể để thêm thư viện ảnh, viết các điểm nổi bật, điền thông số kỹ thuật và các câu hỏi khách hay thắc mắc.
  3. **Tab 3 — Xem trước trực tiếp:** Xem ngay trang sản phẩm sẽ hiển thị thế nào trước mắt khách hàng. Khi thấy ưng ý, bấm **Lưu & Xuất bản cấu hình**.

---

### 10.7 Phần 7 — Mua hàng từ Nhà cung cấp & Nhập kho (4 màn hình) — `IMPLEMENTED`

Nhóm menu **MUA HÀNG & NHÀ CUNG CẤP** hỗ trợ trọn vẹn quy trình nhập hàng đầu vào: lưu thông tin nhà cung cấp → tạo đơn đặt mua → nhận hàng vào kho → theo dõi thanh toán cho nhà cung cấp.

#### 10.7.1 Quản lý Nhà cung cấp (`/admin/purchase/suppliers`)
- **Dùng để làm gì?** Lưu danh bạ tất cả các nhà cung cấp / hãng phân phối (tên công ty, mã số thuế, người liên hệ, số điện thoại, điều khoản thanh toán) để khi đặt mua hay nhập kho chỉ cần bấm chọn nhanh.
- **Cách mở:** Menu **Mua hàng & Nhà cung cấp → Nhà cung cấp**.
- **Hình ảnh minh họa:**

![Hình 29: Màn hình Quản lý Nhà cung cấp & Nhóm nhà cung cấp](images/user-manual/27_purchase_suppliers.png)

- **Cách sử dụng:** Bấm nút thêm nhà cung cấp mới (mã `NCC-00001` được tự động sinh), nhập Tên công ty, Mã số thuế, Số điện thoại, Email, Địa chỉ, chọn Nhóm nhà cung cấp và Hạn thanh toán (ví dụ: thanh toán ngay hoặc công nợ 30 ngày) rồi bấm **Lưu**.

---

#### 10.7.2 Đơn mua hàng gửi Nhà cung cấp — PO (`/admin/purchase/orders`)
- **Dùng để làm gì?** Lập phiếu đặt hàng chính thức gửi tới nhà cung cấp (ghi rõ mua món gì, số lượng bao nhiêu, giá nhập thỏa thuận và ngày hẹn giao) để bộ phận kho biết trước lịch hàng sắp về.
- **Cách mở:** Menu **Mua hàng & Nhà cung cấp → Đơn mua hàng (PO)**.
- **Hình ảnh minh họa:**

![Hình 30: Màn hình Lập & Theo dõi Đơn mua hàng (PO) gửi Nhà cung cấp](images/user-manual/28_purchase_orders.png)

- **Cách thực hiện từng bước:**
  1. Chọn **Nhà cung cấp** và **Kho dự kiến nhận hàng**.
  2. Thêm lần lượt các **Sản phẩm cần đặt**, nhập **Số lượng** và **Đơn giá nhập dự kiến**.
  3. Kiểm tra tổng giá trị đơn đặt hàng rồi bấm **Phát hành PO thật** (để gửi đơn đặt hàng và chuyển sang trạng thái chờ giao).
  4. Theo dõi tiến độ nhận hàng ngay trên danh sách PO bên dưới (chưa nhận / đã nhận một phần / đã nhận đủ).

---

#### 10.7.3 Nhập kho Hàng mua — GRN (`/admin/inventory/receipt`)
- **Dùng để làm gì?** Khi xe chở hàng từ nhà cung cấp đến kho và thủ kho đã kiểm đếm xong, bạn lập **Phiếu nhập kho (GRN)** tại đây. Ngay khi bấm ghi sổ, hệ thống tự động thực hiện 4 việc cùng lúc: **(1) Cộng tồn kho**, **(2) Cập nhật giá vốn mới nhất**, **(3) Ghi nhận công nợ cần trả nhà cung cấp**, và **(4) Hạch toán vào Sổ cái Kế toán**!
- **Cách mở:** Menu **Mua hàng & Nhà cung cấp → Nhập kho hàng mua (GRN)** (hoặc bấm nút **Nhập GRN** từ trang Tổng quan).
- **Hình ảnh minh họa:**

![Hình 31: Màn hình Lập Phiếu Nhập kho Hàng mua (GRN) hỗ trợ chọn từ PO, vị trí kệ, chi phí vận chuyển và số Lô/Serial](images/user-manual/29_inventory_receipt.png)

- **Cách thực hiện từng bước:**
  1. Chọn nhập hàng **Theo Đơn mua hàng (PO)** có sẵn hoặc chọn **Nhập trực tiếp**.
  2. Chọn **Kho nhận hàng** và **Vị trí kệ (Bin/Shelf)** nếu cửa hàng có sắp xếp kệ.
  3. Kiểm tra từng mặt hàng, nhập **Số lượng thực nhận**, **Đơn giá nhập**, và **Chi phí mua hàng cộng thêm** (tiền vận chuyển, bốc xếp, thuế nhập khẩu — phần mềm tự phân bổ đều vào giá vốn để tính lãi chính xác).
  4. Nếu hàng quản lý theo **Số Lô / Hạn sử dụng** (mỹ phẩm, thực phẩm) hoặc **Serial / IMEI** (điện thoại, laptop), nhập đầy đủ mã lô/hạn dùng hoặc danh sách Serial.
  5. Nếu chưa kiểm xong hết, bấm **Lưu nháp**; khi đã kiểm chính xác 100%, bấm **Ghi sổ & Nhập kho**.

---

#### 10.7.4 Công nợ Phải trả Nhà cung cấp — AP (`/admin/purchase/payables`)
- **Dùng để làm gì?** Theo dõi rõ ràng cửa hàng đang còn nợ từng nhà cung cấp bao nhiêu tiền, những phiếu nhập nào sắp đến hạn thanh toán và ghi nhận mỗi lần chuyển khoản/chi tiền trả nợ cho nhà cung cấp.
- **Cách mở:** Menu **Mua hàng & Nhà cung cấp → Công nợ Phải trả NCC (AP)**.
- **Hình ảnh minh họa:**

![Hình 32: Màn hình Quản lý Công nợ Phải trả Nhà cung cấp (AP)](images/user-manual/30_purchase_payables.png)

- **Cách sử dụng:** Xem tổng dư nợ đầu trang và bảng chi tiết theo từng nhà cung cấp. Khi thanh toán tiền cho nhà cung cấp, bấm vào nhà cung cấp / chứng từ tương ứng, nhập số tiền chi trả, chọn hình thức (Tiền mặt / Chuyển khoản) và ghi chú mã giao dịch ngân hàng để gạch nợ minh bạch.

---

### 10.8 Phần 8 — Quản lý Kho vận, Tồn kho, Vị trí Kệ & Máy quét Cầm tay (8 màn hình) — `IMPLEMENTED`

Nhóm menu **KHO VẬN & TỒN KHO** giúp thủ kho kiểm soát chặt chẽ từng chiếc máy, từng thùng hàng, biết chính xác hàng nằm ở kệ nào và không bao giờ lo thất thoát hay bán vượt quá số hàng đang có.

#### 10.8.1 Tổng quan Chứng từ Kho (`/admin/inventory/dashboard`)
- **Dùng để làm gì?** Xem nhật ký tổng hợp tất cả các phiếu kho vừa phát sinh (Phiếu nhập, Phiếu xuất, Phiếu chuyển kho, Phiếu kiểm kê) để quản lý kho nắm tình hình ra vào hàng trong ngày.
- **Cách mở:** Menu **Kho vận & Tồn kho → Tổng quan Chứng từ kho**.
- **Hình ảnh minh họa:**

![Hình 33: Màn hình Tổng quan Chứng từ Kho — theo dõi toàn bộ nhật ký nhập, xuất, chuyển và kiểm kê kho](images/user-manual/31_inventory_dashboard.png)

- **Cách sử dụng:** Lọc theo loại chứng từ hoặc kho hàng để rà soát nhanh từng phiếu; bấm nút **Lập phiếu nhập kho** ở đầu trang khi cần nhập gấp một lô hàng mới.

---

#### 10.8.2 Danh sách Tồn kho & Lô / Serial (`/admin/inventory/stock`)
- **Dùng để làm gì?** Tra cứu số lượng tồn kho chính xác từng giây của mọi sản phẩm, biết rõ **Tồn thực tế trong kho**, **Đang giữ chỗ cho đơn khách đã xác nhận** và **Số lượng thực sự còn bán được**; đồng thời hỗ trợ đổi vị trí kệ và xuất file Excel.
- **Cách mở:** Menu **Kho vận & Tồn kho → Danh sách tồn kho & Lô/Serial**.
- **Hình ảnh minh họa:**

![Hình 34: Sổ Số dư Tồn kho Thời gian thực hiển thị rõ Tồn thực tế, Đang giữ chỗ, Khả dụng và các nút Xuất Excel / Kiểm kê](images/user-manual/32_inventory_stock.png)

- **Cách đọc hiểu 3 con số quan trọng & thao tác:**
  - **Tồn thực tế (`QtyOnHand`):** Tổng số hàng đang nằm vật lý trong kho.
  - **Đang giữ chỗ (`QtyReserved`):** Số hàng đã giữ riêng cho các đơn khách đặt nhưng chưa giao đi.
  - **Khả dụng (`QtyAvailable`):** Số hàng **còn bán được ngay** (`Tồn thực tế - Đang giữ chỗ`).
  - **Thao tác nhanh:** Dùng bộ lọc để xem riêng các mặt hàng **Tồn thấp** (sắp hết hàng), bấm đổi **Vị trí kệ** khi dời hàng sang kệ khác (phần mềm chặn tự động nếu bạn chuyển vượt quá số hàng khả dụng), bấm **Xuất Excel** để gửi báo cáo hoặc bấm **Lập phiếu kiểm kê**.

---

#### 10.8.3 Xuất kho Nội bộ / Thủ công — Issue (`/admin/inventory/issue`)
- **Dùng để làm gì?** Dùng khi cần xuất hàng ra khỏi kho **không phải từ đơn bán hàng thông thường** — ví dụ: xuất hàng trưng bày tại showroom, xuất tặng mẫu, xuất đổi bảo hành cho khách, xuất hủy hàng hư hỏng hoặc giữ chỗ thủ công.
- **Cách mở:** Menu **Kho vận & Tồn kho → Xuất kho (Issue)**.
- **Hình ảnh minh họa:**

![Hình 35: Màn hình Lập Phiếu Xuất kho nội bộ / Giữ chỗ tồn kho](images/user-manual/33_inventory_issue.png)

- **Cách thực hiện:** Chọn chế độ **Giữ chỗ (Reserve)** hoặc **Xuất kho ngay (Issue)**, chọn **Kho xuất**, chọn **Sản phẩm & Số lượng**, ghi rõ lý do xuất kho rồi bấm **Xác nhận xuất kho**.

---

#### 10.8.4 Giao hàng & Kích hoạt Bảo hành — DO (`/admin/inventory/delivery-order`)
- **Dùng để làm gì?** Dành cho nhân viên đóng gói và giao vận: xem danh sách các lệnh giao hàng cần xuất đi, **quét/gán đúng số Serial hoặc IMEI** của từng chiếc máy giao cho khách để tự động kích hoạt bảo hành điện tử, và **in phiếu vận đơn** dán lên kiện hàng.
- **Cách mở:** Menu **Kho vận & Tồn kho → Giao hàng (DO)**.
- **Hình ảnh minh họa:**

![Hình 36: Màn hình Quản lý Lệnh giao hàng (DO), Gán Serial/IMEI kích hoạt bảo hành và In vận đơn](images/user-manual/34_inventory_delivery_order.png)

- **Cách thực hiện:** Chọn lệnh giao hàng cần xử lý → bấm **Gán Serial & Kích hoạt BH** để nhập/quét đúng số máy thực tế giao cho khách → bấm **In vận đơn** để dán lên gói hàng bàn giao cho shipper.

---

#### 10.8.5 Điều chuyển Hàng giữa Các Kho (`/admin/inventory/transfer`)
- **Dùng để làm gì?** Chuyển hàng an toàn từ kho này sang kho khác (ví dụ từ Kho Tổng ra Cửa hàng trưng bày) theo **quy trình 2 bước chặt chẽ** để không bao giờ bị thất lạc hàng trên đường vận chuyển.
- **Cách mở:** Menu **Kho vận & Tồn kho → Điều chuyển kho**.
- **Hình ảnh minh họa:**

![Hình 37: Màn hình Điều chuyển hàng giữa các kho theo quy trình 2 bước Xuất chuyển — Xác nhận nhận hàng](images/user-manual/35_inventory_transfer.png)

- **Quy trình 2 bước an toàn:**
  1. **Bước 1 (Tại Kho gửi):** Chọn **Kho xuất**, **Kho nhận**, thêm các sản phẩm và số lượng cần chuyển → bấm **Phát lệnh Xuất chuyển**. Hàng sẽ chuyển sang trạng thái **Đang trên đường chuyển (`IN_TRANSIT`)** — đã trừ ở kho gửi nhưng chưa cộng ở kho nhận.
  2. **Bước 2 (Tại Kho nhận):** Khi hàng thực sự đến nơi, thủ kho bên nhận mở đúng phiếu chuyển đó, kiểm đếm đủ số lượng và bấm **Xác nhận nhập hoàn tất** — lúc này hàng mới chính thức cộng vào kho nhận.

---

#### 10.8.6 Kiểm kê & Điều chỉnh Tồn kho (`/admin/inventory/adjustment`)
- **Dùng để làm gì?** Khi kiểm đếm định kỳ cuối tuần/cuối tháng mà phát hiện số lượng đếm thực tế trên kệ khác với số trên phần mềm (do thừa hoặc thiếu/hư hao), bạn dùng chức năng này để **cân bằng lại sổ kho cho khớp 100% với thực tế**.
- **Cách mở:** Menu **Kho vận & Tồn kho → Kiểm kê & Điều chỉnh**.
- **Hình ảnh minh họa:**

![Hình 38: Màn hình Kiểm kê & Điều chỉnh Tồn kho — nhập số đếm thực tế, tự tính chênh lệch và cân bằng tồn](images/user-manual/36_inventory_adjustment.png)

- **Cách thực hiện:** Chọn **Kho cần kiểm kê** và **Sản phẩm**, nhập **Số lượng đếm thực tế** ngoài kho. Phần mềm tự tính ngay số **Chênh lệch thừa (+)** hoặc **thiếu (-)**. Ghi rõ nguyên nhân kiểm kê rồi bấm **Chốt & Cân bằng tồn thật**.

---

#### 10.8.7 Quản lý Kho hàng & Sơ đồ Vị trí Kệ (`/admin/master/warehouses`)
- **Dùng để làm gì?** Khai báo các kho lưu trữ của cửa hàng (Kho chính, Kho trưng bày, Kho bảo hành...) và chia nhỏ từng kho thành các **Vị trí kệ / Ô ngăn (Bin/Shelf)** (ví dụ: *Dãy A – Kệ 01 – Tầng 2*) để nhân viên mới vào kho cũng tìm thấy món hàng ngay trong vài giây.
- **Cách mở:** Menu **Kho vận & Tồn kho → Kho hàng & Vị trí kệ**.
- **Hình ảnh minh họa:**

![Hình 39: Màn hình Quản lý Danh sách Kho hàng & Sơ đồ Vị trí Kệ lưu kho](images/user-manual/37_master_warehouses.png)

- **Cách sử dụng:** Bấm **Khai báo kho mới** để thêm kho (nhập tên kho, địa chỉ, chính sách tồn kho), sau đó chọn vào từng kho để thêm hoặc chỉnh sửa danh sách các **Vị trí kệ / Ngăn lưu kho**.

---

#### 10.8.8 Máy quét Cầm tay — Handheld PWA (`/admin/handheld`)
- **Dùng để làm gì?** Giao diện chữ to, nút lớn thiết kế riêng cho **điện thoại di động hoặc máy quét mã vạch cầm tay** của nhân viên kho. Đặc biệt hỗ trợ **làm việc cả khi mất mạng Wi-Fi (Offline-First)**: cứ quét hàng bình thường trong kho sâu, khi ra vùng có sóng chỉ cần bấm một nút để đẩy toàn bộ dữ liệu về máy chủ!
- **Cách mở:** Menu **Kho vận & Tồn kho → Handheld PWA (Quét mã)** (nên mở trực tiếp trên trình duyệt điện thoại).
- **Hình ảnh minh họa:**

![Hình 40: Giao diện Máy quét Cầm tay (Handheld PWA) tối ưu cho màn hình cảm ứng và hỗ trợ lưu tạm khi mất mạng](images/user-manual/38_handheld_pwa.png)

- **Cách sử dụng:**
  1. Quét mã vạch sản phẩm (hoặc gõ mã vào ô quét) để **Tra cứu nhanh** vị trí kệ và số lượng tồn kho hiện có.
  2. Ghi nhận các thao tác kiểm đếm / xuất nhập nhanh ngay khi đi dọc các dãy kệ.
  3. Nếu đang trong khu vực không có Wi-Fi, dữ liệu sẽ được lưu an toàn trong hàng đợi trên máy. Khi có mạng trở lại, bấm nút **Đồng bộ ngay** để cập nhật lên hệ thống.

---

### 10.9 Phần 9 — Chăm sóc Khách hàng, Điểm thưởng & Công nợ Phải thu (3 màn hình) — `IMPLEMENTED`

Nhóm menu **KHÁCH HÀNG (CRM)** giúp cửa hàng nhớ mặt, nhớ lịch sử mua hàng của từng khách, chăm sóc khách hàng thân thiết bằng điểm thưởng và quản lý công nợ rõ ràng với khách doanh nghiệp.

#### 10.9.1 Danh sách Khách hàng (`/admin/crm/list`)
- **Dùng để làm gì?** Lưu trữ toàn bộ hồ sơ khách lẻ, khách VIP và khách doanh nghiệp (kể cả những khách hàng vừa tự đăng ký trên trang web Storefront cũng tự động xuất hiện tại đây với mã `KH-xxxxxx`).
- **Cách mở:** Menu **Khách hàng (CRM) → Danh sách khách hàng**.
- **Hình ảnh minh họa:**

![Hình 41: Màn hình Danh sách Khách hàng với tính năng tìm kiếm, phân nhóm, Quét QR CCCD và Xuất danh sách CSV](images/user-manual/39_crm_customers.png)

- **Cách sử dụng:**
  - Tìm nhanh theo tên, số điện thoại, mã khách hàng hoặc mã số thuế.
  - Bấm **Thêm Khách hàng** để tạo hồ sơ mới, hoặc bấm **Quét QR CCCD** để quét thẻ Căn cước công dân tự điền họ tên/số CCCD/địa chỉ nhanh chóng.
  - Bấm **Thêm Nhóm KH** để tạo nhóm chiết khấu riêng (ví dụ: *Khách VIP*, *Đại lý cấp 1*, *Khách Doanh nghiệp*) và bấm **Xuất CSV** khi cần tải danh sách ra Excel.

---

#### 10.9.2 Chương trình Điểm thưởng Loyalty (`/admin/crm/loyalty`)
- **Dùng để làm gì?** Giữ chân khách hàng quay lại mua nhiều lần: theo dõi hạng thành viên, số điểm khách đang có, lịch sử cộng/trừ điểm, cài đặt quy tắc *"mua bao nhiêu tiền được mấy điểm"* và đối soát điểm dùng chung giữa 3 cửa hàng công nghệ ELITE Group.
- **Cách mở:** Menu **Khách hàng (CRM) → Điểm thưởng Loyalty**.
- **Hình ảnh minh họa:**

![Hình 42: Màn hình Quản lý Chương trình Điểm thưởng Loyalty & Hạng thành viên](images/user-manual/40_crm_loyalty.png)

- **Cách sử dụng:** Xem danh sách hội viên và số dư điểm, kiểm tra **Nhật ký quy đổi điểm** (điểm cộng từ đơn hàng nào, tiêu ở đơn nào) và điều chỉnh **Cấu hình tỷ lệ tích điểm** cho phù hợp chiến dịch khuyến mãi của cửa hàng.

---

#### 10.9.3 Công nợ Phải thu Khách hàng — AR (`/admin/crm/debt`)
- **Dùng để làm gì?** Theo dõi những khách hàng / công ty mua hàng trả chậm (công nợ), biết ai sắp quá hạn thanh toán, ai vượt hạn mức nợ và ghi nhận phiếu thu khi khách trả nợ.
- **Cách mở:** Menu **Khách hàng (CRM) → Công nợ Phải thu (AR)**.
- **Hình ảnh minh họa:**

![Hình 43: Màn hình Quản lý Công nợ Phải thu Khách hàng (AR) và đối chiếu Công nợ Phải trả](images/user-manual/41_crm_debt.png)

- **Cách sử dụng:** Bạn có thể chuyển nhanh giữa 2 tab **Công nợ Phải thu KH (TK 131)** và **Công nợ Phải trả NCC (TK 331)**. Kiểm tra hạn mức, số ngày quá hạn và bấm ghi nhận thanh toán ngay khi khách chuyển tiền trả nợ.

---

### 10.10 Phần 10 — Báo cáo Kinh doanh, Sổ sách Kế toán & Kết ca Cuối ngày (4 màn hình) — `IMPLEMENTED`

Nhóm menu **TÀI CHÍNH & BÁO CÁO** giúp Kế toán và Chủ cửa hàng nắm chắc dòng tiền, lợi nhuận thật và sổ sách kế toán chuẩn Thông tư 200 mà không phải cộng sổ thủ công bằng Excel.

#### 10.10.1 Báo cáo Doanh thu & Lời / Lỗ (`/admin/reports/sales`)
- **Dùng để làm gì?** Phân tích chi tiết tình hình bán hàng theo từng ngày, từng kênh bán (Web Online, Tại quầy POS, Bán theo công thức...) — tách rõ doanh thu, tiền khách trả hàng, giá vốn thực tế và tiền lãi gộp thu về.
- **Cách mở:** Menu **Tài chính & Báo cáo → Báo cáo Doanh thu & Lời/Lỗ**.
- **Hình ảnh minh họa:**

![Hình 44: Màn hình Báo cáo Doanh thu, Giá vốn và Lợi nhuận theo từng kênh bán](images/user-manual/42_reports_sales.png)

- **Cách sử dụng:** Chọn khoảng thời gian và kênh bán muốn phân tích, xem biểu đồ và bảng đối chiếu chi tiết để biết kênh nào bán chạy nhất và mặt hàng nào mang lại lợi nhuận cao nhất.

---

#### 10.10.2 Báo cáo Giá trị Tồn kho & Cảnh báo Hết hạn (`/admin/reports/inventory`)
- **Dùng để làm gì?** Tính chính xác tổng số tiền hàng cửa hàng đang "chôn vốn" trong từng kho theo phương pháp bình quân gia quyền di động, đồng thời liệt kê ngay danh sách **các lô hàng sắp hết hạn sử dụng** để kịp thời chạy khuyến mãi xả hàng, tránh bỏ đi gây lãng phí.
- **Cách mở:** Menu **Tài chính & Báo cáo → Báo cáo Giá trị Tồn kho**.
- **Hình ảnh minh họa:**

![Hình 45: Màn hình Báo cáo Định giá Tồn kho & Danh sách Lô hàng sắp hết hạn](images/user-manual/43_reports_inventory.png)

- **Cách sử dụng:** Xem bảng định giá tồn kho theo kho/nhóm hàng và theo dõi mục cảnh báo lô cận hạn sử dụng (đặc biệt quan trọng với ngành Mỹ phẩm và Thực phẩm – Đồ uống).

---

#### 10.10.3 Sổ cái Kế toán Tổng hợp chuẩn Thông tư 200 (`/admin/accounting/ledger`)
- **Dùng để làm gì?** Đây là bộ sổ kế toán tự động cực kỳ tiện lợi: mỗi khi nhân viên **Nhập kho**, **Thu tiền bán hàng** hay **Xuất kho giao hàng**, phần mềm **tự động ghi bút toán kép cân đối Nợ = Có** chuẩn Thông tư 200 (không cần kế toán gõ lại từng hóa đơn!). Kế toán vẫn có thể tự ghi thêm các bút toán chi phí điện nước, tiền thuê mặt bằng, lương nhân viên.
- **Cách mở:** Menu **Tài chính & Báo cáo → Sổ cái Kế toán (GL & P&L)**.
- **Hình ảnh minh họa:**

![Hình 46: Sổ cái Kế toán Tổng hợp chuẩn Thông tư 200 với 3 tab Nhật ký chung, Cân đối phát sinh và Báo cáo P&L](images/user-manual/44_accounting_ledger.png)

- **Cách sử dụng 3 sổ chính:**
  1. **Tab Sổ Nhật ký chung:** Xem toàn bộ bút toán tự động (ví dụ: thu tiền ghi Nợ TK 111/112 – Có TK 511/3331; xuất hàng ghi Nợ TK 632 – Có TK 156; nhập kho ghi Nợ TK 156/1331 – Có TK 331). Khi cần hạch toán chi phí ngoài, bấm nút xanh **`+ Ghi bút toán kép`**.
  2. **Tab Bảng Cân đối Phát sinh:** Kiểm tra nhanh số dư đầu kỳ, tổng phát sinh Nợ/Có và số dư cuối kỳ của từng tài khoản kế toán.
  3. **Tab Báo cáo Kết quả Kinh doanh (P&L):** Chọn kỳ xem (*30 ngày*, *90 ngày*, *365 ngày*) để thấy ngay Doanh thu thuần, Giá vốn, Lợi nhuận gộp và Lợi nhuận thuần của cửa hàng.

---

#### 10.10.4 Kết ca & Chốt sổ Cuối ngày (`/admin/reports/closing`)
- **Dùng để làm gì?** Giúp thu ngân bàn giao tiền minh bạch cuối ca hoặc cuối ngày: tổng hợp chính xác hôm nay thu bao nhiêu tiền mặt, bao nhiêu tiền chuyển khoản, bao nhiêu quẹt thẻ để đếm quỹ đối chiếu, in biên bản ký nhận và chốt ca.
- **Cách mở:** Menu **Tài chính & Báo cáo → Kết ca ngày**.
- **Hình ảnh minh họa:**

![Hình 47: Màn hình Kết ca & Đối chiếu Tiền quỹ Cuối ngày](images/user-manual/45_reports_closing.png)

- **Cách thực hiện cuối mỗi ca làm việc:**
  1. Kiểm tra tổng số tiền hiển thị trên phần mềm chia theo **Tiền mặt**, **Chuyển khoản** và **Thẻ**.
  2. Đếm số tiền mặt thực tế trong ngăn kéo thu ngân và đối chiếu xem có khớp không.
  3. Bấm **In biên bản** để hai bên giao – nhận ca cùng ký tên, sau đó bấm **Xác nhận Chốt ca**.

---

### 10.11 Phần 11 — Quản trị Hệ thống, Phân quyền, Bảo mật & Tùy biến Tên gọi (8 màn hình) — `IMPLEMENTED`

Nhóm menu **QUẢN TRỊ HỆ THỐNG** dành cho **Chủ cửa hàng và Quản trị viên (`ADMIN`)** để tạo tài khoản nhân viên, phân quyền chi tiết, cài đặt ngân hàng nhận tiền VietQR, đổi câu chữ hiển thị theo thói quen cửa hàng và bảo vệ an toàn tài khoản.

#### 10.11.1 Quản lý Nhân viên & Phạm vi Làm việc (`/admin/system/users`)
- **Dùng để làm gì?** Tạo tài khoản mới cho nhân viên khi có người mới nhận việc, gán vai trò phù hợp (Thu ngân, Thủ kho, Kế toán...), giới hạn nhân viên chỉ xem được kho mình phụ trách, hoặc khóa ngay tài khoản khi nhân viên nghỉ việc.
- **Cách mở:** Menu **Quản trị Hệ thống → Người dùng & Phạm vi**.
- **Hình ảnh minh họa:**

![Hình 48: Màn hình Quản lý Danh sách Nhân viên, Vai trò và Phạm vi truy cập kho](images/user-manual/46_system_users.png)

- **Cách sử dụng:** Bấm nút **Tạo tài khoản**, nhập Họ tên, Tên đăng nhập, Email/SĐT, chọn **Vai trò** và **Kho được phép thao tác**, đặt mật khẩu ban đầu (gửi riêng cho nhân viên và nhắc đổi mật khẩu ngay lần đầu đăng nhập). Khi cần khóa tạm thời tài khoản, bấm nút khóa ngay trên dòng nhân viên tương ứng.

---

#### 10.11.2 Vai trò & Bảng Phân quyền Chi tiết (`/admin/system/roles`)
- **Dùng để làm gì?** Quyết định từng chức danh được xem gì và được bấm nút nào — ví dụ: *Thu ngân* chỉ được bán hàng và xem đơn, không được xem giá vốn nhập hàng hay xóa sản phẩm; *Thủ kho* được nhập xuất kho nhưng không được xem báo cáo lợi nhuận.
- **Cách mở:** Menu **Quản trị Hệ thống → Vai trò & Ma trận quyền**.
- **Hình ảnh minh họa:**

![Hình 49: Màn hình Vai trò & Ma trận Phân quyền chi tiết cho phép tích chọn từng chức năng](images/user-manual/47_system_roles.png)

- **Cách sử dụng:** Chọn một vai trò có sẵn (hoặc bấm **Thêm vai trò** để tạo mới), sau đó tích/bỏ tích các ô quyền trong **Ma trận Quyền** (có sẵn nút *Chọn tất cả* / *Bỏ chọn hết* theo từng nhóm), thiết lập **Phạm vi dữ liệu** rồi bấm **Lưu**.

---

#### 10.11.3 Quy trình Phê duyệt Đa cấp & Kho Tài liệu (`/admin/platform/workflows`)
- **Dùng để làm gì?** Thay thế giấy tờ ký tay khi cần xin duyệt các đề xuất quan trọng (như duyệt đơn mua hàng giá trị lớn, duyệt giảm giá đặc biệt, duyệt hủy hàng) và lưu trữ gọn gàng các file hợp đồng, biên bản, hóa đơn PDF tại một nơi.
- **Cách mở:** Menu **Quản trị Hệ thống → Phê duyệt & Kho Tài liệu**.
- **Hình ảnh minh họa:**

![Hình 50: Màn hình Quy trình Phê duyệt Đa cấp & Kho lưu trữ Tài liệu chứng từ](images/user-manual/48_platform_workflows.png)

- **Cách sử dụng:**
  - **Tab Phê duyệt Đa cấp:** Nhân viên bấm **Tạo yêu cầu duyệt** và điền nội dung đề xuất; Quản lý xem danh sách chờ duyệt và bấm **Duyệt** hoặc **Từ chối** kèm lý do.
  - **Tab Kho File & Chứng từ:** Tải lên, tìm kiếm và tải về các hồ sơ, hợp đồng, phiếu bảo hành hoặc chứng từ kế toán.

---

#### 10.11.4 Thiết lập Cửa hàng, Ngân hàng VietQR & Tính năng (`/admin/system/settings`)
- **Dùng để làm gì?** Trung tâm cấu hình mọi thông số vận hành của cửa hàng — đặc biệt quan trọng là **khai báo tài khoản ngân hàng nhận tiền VietQR** để màn hình thu ngân tự hiện mã QR cho khách quét!
- **Cách mở:** Menu **Quản trị Hệ thống → Thiết lập & Tính năng**.
- **Hình ảnh minh họa:**

![Hình 51: Màn hình Thiết lập Hệ thống, Cài đặt Doanh nghiệp (VietQR), Bật/Tắt Tính năng và Sao lưu cấu hình](images/user-manual/49_system_settings.png)

- **Các mục cài đặt chính:**
  - **Studio Giao diện Cá nhân:** Tùy chỉnh màu sắc, phông chữ, độ thoáng giao diện.
  - **Doanh nghiệp (Tenant):** Cập nhật tên cửa hàng, địa chỉ, hotline và **3 thông tin tài khoản ngân hàng VietQR** (`Payment.BankBin` – Mã ngân hàng, `BankAccountNo` – Số tài khoản, `BankAccountName` – Tên chủ tài khoản).
  - **Hệ thống & Bảo mật:** Thời gian tự đăng xuất khi không thao tác, chính sách mật khẩu.
  - **Feature Flags (Bật/Tắt tính năng):** Bật hoặc tắt nhanh các tính năng như *Tích điểm Loyalty*, *Bảo hành điện tử*... chỉ bằng một nút gạt.
  - **Lịch sử & Xuất/Nhập JSON:** Xem lại ai đã thay đổi cài đặt nào, khôi phục phiên bản cũ hoặc sao lưu toàn bộ cấu hình ra file.

---

#### 10.11.5 Từ điển Thuật ngữ theo Ngành (`/admin/settings/terminology`)
- **Dùng để làm gì?** Cho phép chủ cửa hàng **tự đổi tên gọi bất kỳ nhãn chữ nào trên phần mềm** cho quen tai với nhân viên và khách hàng của mình (ví dụ: đổi *"Mã sản phẩm"* thành *"Mã tem trang sức"*, hoặc đổi *"Thông số kỹ thuật"* thành *"Cấu hình linh kiện"*) mà **không cần chờ lập trình viên sửa code**!
- **Cách mở:** Menu **Quản trị Hệ thống → Từ điển Thuật ngữ Ngành**.
- **Hình ảnh minh họa:**

![Hình 52: Màn hình Từ điển Thuật ngữ Ngành 3 tầng — gõ nhãn mong muốn, xem trước ngay và bấm Lưu tùy biến](images/user-manual/50_settings_terminology.png)

- **Cách sử dụng cực đơn giản:**
  1. Chọn nhóm phân hệ cần sửa ở hàng nút lọc trên cùng (*Sản phẩm*, *Bán hàng POS*, *Bảng giá & Công thức*, *Hóa đơn & Chứng từ*, *Storefront*, *Khách hàng CRM*) hoặc gõ từ khóa vào ô tìm kiếm.
  2. Gõ tên gọi mới bạn thích vào cột **Tùy biến của cửa hàng** rồi bấm nút **Lưu tùy biến**.
  3. Muốn quay lại tên gọi gốc của ngành bất cứ lúc nào? Chỉ cần xóa trống ô đó hoặc bấm **Khôi phục mặc định ngành**. Thay đổi chỉ áp dụng riêng cho cửa hàng của bạn, không ảnh hưởng cửa hàng khác.

---

#### 10.11.6 Nhật ký Hoạt động & Phân quyền (`/admin/system/audit-logs`)
- **Dùng để làm gì?** Giống như "camera giám sát lịch sử thao tác": ghi lại rõ ràng **ai** đã thay đổi quyền nhân viên, đổi cài đặt bảo mật hay khóa tài khoản, làm **vào giờ nào** để quản lý dễ dàng kiểm tra khi có thắc mắc.
- **Cách mở:** Menu **Quản trị Hệ thống → Nhật ký phân quyền**.
- **Hình ảnh minh họa:**

![Hình 53: Màn hình Nhật ký Phân quyền & Kiểm toán Hoạt động hệ thống](images/user-manual/51_system_audit_logs.png)

- **Cách sử dụng:** Lọc theo tài khoản thực hiện, loại thao tác hoặc ngày giờ để tra cứu lại lịch sử thay đổi một cách minh bạch.

---

#### 10.11.7 Bảo mật, Phiên đăng nhập & Xác thực 2 bước (`/admin/system/security`)
- **Dùng để làm gì?** Bảo vệ tài khoản của bạn an toàn tuyệt đối: đổi mật khẩu định kỳ, bật mã bảo vệ 6 chữ số (2FA) trên điện thoại, xem tài khoản của mình đang đăng nhập trên những máy tính/điện thoại nào và **đăng xuất từ xa ngay lập tức** nếu nghi ngờ bị quên đăng xuất ở máy lạ.
- **Cách mở:** Menu **Quản trị Hệ thống → Bảo mật, Phiên & MFA**.
- **Hình ảnh minh họa:**

![Hình 54: Màn hình Trung tâm Bảo mật — Đổi mật khẩu, Bật xác thực 2 bước (2FA) và Quản lý thiết bị đang đăng nhập](images/user-manual/52_system_security.png)

- **Cách sử dụng 3 tính năng bảo vệ chính:**
  1. **Bật Xác thực 2 bước (2FA):** Bấm **Khởi tạo TOTP Authenticator**, mở ứng dụng Google Authenticator hoặc Microsoft Authenticator trên điện thoại quét mã QR, nhập mã 6 số xác nhận là xong.
  2. **Đổi mật khẩu:** Nhập mật khẩu hiện tại và mật khẩu mới (nên dài từ 8 ký tự trở lên, có chữ hoa, chữ thường, số và ký tự đặc biệt) → bấm **Cập nhật mật khẩu**.
  3. **Kiểm soát thiết bị đang đăng nhập:** Xem danh sách các phiên đang hoạt động; bấm **Thu hồi** cho từng máy lạ hoặc bấm **Đăng xuất tất cả thiết bị** trong trường hợp khẩn cấp.

---

#### 10.11.8 Gói Dịch vụ & Hạn mức Sử dụng (`/admin/system/subscription`)
- **Dùng để làm gì?** Giúp chủ cửa hàng theo dõi cửa hàng đang dùng gói dịch vụ nào (*Starter*, *Growth* hay *Enterprise*) và hiện đã sử dụng bao nhiêu % hạn mức về số lượng nhân viên, sản phẩm, kho hàng và đơn hàng hàng tháng.
- **Cách mở:** Menu **Quản trị Hệ thống → Gói thuê bao SaaS**.
- **Hình ảnh minh họa:**

![Hình 55: Màn hình Gói dịch vụ & Theo dõi Hạn mức tài nguyên cửa hàng](images/user-manual/53_system_subscription.png)

- **Cách sử dụng:** Theo dõi các thanh tiến trình hạn mức sử dụng; khi quy mô cửa hàng mở rộng cần thêm nhân viên hoặc kho hàng, bạn có thể so sánh quyền lợi các gói và gửi yêu cầu nâng cấp ngay trên màn hình này.

---

## 11. Sơ đồ Luồng Công việc Dễ nhớ (Diagrams & Data Models)

Hai sơ đồ hình ảnh trực quan dưới đây tóm tắt toàn bộ quy trình vận hành quan trọng nhất — bạn có thể in ra treo tại quầy thu ngân hoặc văn phòng để nhân viên mới nhìn vào là hiểu ngay!

### 11.1 Quy trình Đặt hàng Online & Xử lý Đơn Trọn Vòng Đời

![Hình 56: Sơ đồ 7 bước Quy trình Đặt hàng Trực tuyến từ Khách hàng đến Hoàn tất & Xuất Hóa đơn GTGT](images/user-manual/55_diagram_online_order_flow.png)

```mermaid
flowchart LR
    A["1. Khách đăng ký / đăng nhập\n(/account/login)"] --> B["2. Chọn hàng & Giỏ hàng\n(/products -> /cart)"]
    B --> C["3. Gửi yêu cầu đặt hàng\n(/checkout)"]
    C -->|"Chờ xác nhận\n(Chưa trừ kho / Chưa thu tiền)"| D["4. Admin tiếp nhận\n(Đơn Web chờ xác nhận)"]
    D -->|"Khách hủy / Hết hàng"| X["Đã hủy\n(Không ảnh hưởng kho)"]
    D -->|"Gọi xác nhận & Chọn kho"| E["5. Đã xác nhận\n(Tự giữ hàng trong kho)"]
    E -->|"Ghi nhận Tiền mặt / VietQR"| F["6. Đã thanh toán\n(Tự hạch toán & Cộng điểm)"]
    F -->|"Xuất kho & Tạo vận đơn"| G["7. Đang giao hàng\n(Trừ tồn & Tính giá vốn)"]
    G -->|"Khách nhận hàng thành công"| H["8. Hoàn tất\n(Xuất Hóa đơn GTGT & In phiếu)"]
```

### 11.2 Chuỗi Vận hành Tự động: Mua hàng → Kho vận → Bán hàng → Kế toán

![Hình 57: Sơ đồ Chuỗi Vận hành Khép kín giữa 4 bộ phận Mua hàng, Kho vận, Bán hàng và Kế toán trong ERP ELITE](images/user-manual/56_diagram_purchase_inventory_flow.png)

```mermaid
flowchart LR
    P1["Nhà cung cấp"] --> P2["Đơn mua hàng (PO)"]
    P2 --> P3["Nhập kho (GRN) + Phí vận chuyển"]
    P3 --> P4["Tồn kho thời gian thực & Giá vốn"]
    P3 --> P5["Công nợ Phải trả NCC (TK 331)"]
    P3 --> P6["Sổ cái Kế toán tự động (TT200)"]
    P4 --> S1["Bán tại quầy (POS) & Online (Web)"]
    S1 --> P6
```

---

## 12. Những Quy tắc Vàng Bắt buộc Ghi nhớ (Business Rules)

Để vận hành trơn tru và không gặp thông báo lỗi, mọi nhân viên chỉ cần ghi nhớ **7 quy tắc vàng** sau đây:

| STT | Mã quy tắc | Quy tắc vàng dễ nhớ | Lý do hệ thống bảo vệ | Trạng thái |
| :-: | :--- | :--- | :--- | :---: |
| 1 | `BR-UM-001` | **Vào đúng cổng của cửa hàng mình** | Dữ liệu mỗi cửa hàng được khóa tách riêng; nhân viên cửa hàng A không đăng nhập được vào cửa hàng B. | `IMPLEMENTED` |
| 2 | `BR-UM-002` | **Đơn Online phải "Xác nhận" trước khi "Thu tiền" hoặc "Giao hàng"** | Đảm bảo nhân viên đã gọi xác nhận với khách và giữ chắc hàng trong kho trước khi nhận tiền. | `IMPLEMENTED` |
| 3 | `BR-UM-003` | **Khách chỉ xem và tự hủy đơn của chính mình khi còn "Chờ xác nhận"** | Bảo vệ quyền riêng tư khách hàng; khi đơn đã xác nhận và đang đóng gói, khách liên hệ hotline nếu muốn hủy. | `IMPLEMENTED` |
| 4 | `BR-UM-004` | **Đơn Web chưa xác nhận không cộng vào Doanh thu** | Giúp Giám đốc luôn nhìn thấy con số doanh thu và lãi thật trên Dashboard, không bị "doanh thu ảo". | `IMPLEMENTED` |
| 5 | `BR-UM-005` | **Không chuyển kệ vượt quá số lượng hàng khả dụng** | Bảo vệ số hàng đang giữ chỗ cho đơn khách đã xác nhận không bị thủ kho dời nhầm mất. | `IMPLEMENTED` |
| 6 | `BR-UM-006` | **Chỉ hàng "Đang mở bán" và "Công khai" mới lên Web khách hàng** | Sản phẩm bản nháp, đang tạm giữ kiểm tra, tạm ngưng hoặc chỉ bán tại quầy sẽ tự ẩn khỏi web mua sắm. | `IMPLEMENTED` |
| 7 | `BR-UM-007` | **Mọi ngày giờ hiển thị theo chuẩn giờ Việt Nam (`UTC+7`)** | Toàn bộ đơn hàng, lịch sử xử lý, hóa đơn và phiếu in đồng nhất đúng giờ địa phương Việt Nam. | `IMPLEMENTED` |

---

## 13. Xử lý Nhanh Các Tình huống Thường gặp — FAQ (Risks & Constraints)

Khi gặp sự cố nhỏ trong quá trình làm việc, bạn chỉ cần tra nhanh bảng này để tự xử lý trong 30 giây:

| STT | Bạn đang gặp tình huống gì? | Nguyên nhân & Cách xử lý ngay |
| :-: | :--- | :--- |
| 1 | **Đơn đặt Online không bấm được nút "Thu tiền" hoặc báo lỗi xung đột** | Đơn đang ở trạng thái **Chờ xác nhận**. Hãy bấm nút **Xác nhận đơn & Giữ tồn kho** trước, sau đó nút **Thu tiền / Đối soát** sẽ mở ra bình thường. |
| 2 | **Mở thanh toán VietQR nhưng báo *"Chưa cấu hình tài khoản ngân hàng VietQR"*** | Quản trị viên chưa nhập số tài khoản ngân hàng của cửa hàng. Hãy vào **Quản trị Hệ thống → Thiết lập & Tính năng → Doanh nghiệp (Tenant)** để điền Mã ngân hàng, Số tài khoản và Tên chủ tài khoản. Trong lúc chưa cài, thu ngân vẫn ghi nhận chuyển khoản thủ công bình thường. |
| 3 | **Nhập đúng tài khoản và mật khẩu nhưng bị từ chối đăng nhập** | Kiểm tra lại thanh địa chỉ xem bạn có vào nhầm cổng cửa hàng khác không (ví dụ nhân viên PC phải vào cổng `:6002`, không vào `:6006`). Nếu vào đúng cổng mà vẫn không mở được một trang cụ thể, hãy báo Quản trị viên kiểm tra **Vai trò & Ma trận quyền**. |
| 4 | **Tìm đơn hàng ở trang Hóa đơn GTGT nhưng không thấy trong danh sách chọn** | Để tránh xuất hóa đơn nhầm hoặc xuất trùng 2 lần, danh sách tự động ẩn các đơn **Chờ xác nhận**, đơn **Đã hủy** và đơn **đã xuất hóa đơn rồi**. |
| 5 | **Bấm tải trang liên tục quá nhanh và thấy thông báo giới hạn tần suất (`429`)** | Hệ thống có tường lửa bảo vệ tự động chống bấm lặp quá nhanh. Bạn chỉ cần chờ khoảng **30 giây** rồi bấm **Làm mới** là hoạt động bình thường trở lại. |
| 6 | **Sản phẩm vừa tạo xong nhưng không thấy hiện trên trang web khách hàng** | Vào **Danh mục sản phẩm**, kiểm tra 2 cột của sản phẩm đó: Vòng đời phải là **Đang mở bán** và Kênh hiển thị phải là **Công khai trên Storefront** (không để *Bản nháp* hay *Chỉ bán POS*). |
| 7 | **Muốn đổi tên gọi một nút bấm/nhãn cho dễ hiểu hơn với nhân viên cửa hàng** | Không cần gọi kỹ thuật viên! Quản trị viên vào **Quản trị Hệ thống → Từ điển Thuật ngữ Ngành**, nhập tên gọi mới và bấm **Lưu tùy biến**. |
| 8 | **Nghi ngờ quên đăng xuất trên máy tính công cộng hoặc mất điện thoại** | Vào ngay **Quản trị Hệ thống → Bảo mật, Phiên & MFA**, bấm **Đăng xuất tất cả thiết bị**, sau đó đổi mật khẩu mới và bật **Xác thực 2 bước (2FA)**. |

---

## 14. Tiêu chí Kiểm chứng Độ chính xác Tài liệu (Acceptance Criteria)

| Mã tiêu chí | Tiêu chí kiểm chứng | Cách đã kiểm tra | Trạng thái |
| :--- | :--- | :--- | :---: |
| `AC-UM-01` | Đầy đủ hướng dẫn chi tiết cho 100% chức năng thực tế của dự án (`7` Storefront + `2` Public/TV + `40` Admin Backoffice) | Đối chiếu trực tiếp từng route trong `WEB/src/App.jsx` và `WEB/src/config/adminNavigation.js` | `COMPLETED` |
| `AC-UM-02` | Toàn bộ 57 hình ảnh minh họa được chụp trực tiếp từ hệ thống đang chạy thật, sắc nét, không lỗi hiển thị và khớp đúng tên nút trong bài | Chụp tự động qua Playwright trên stack sống + kiểm tra hình ảnh trực quan | `COMPLETED` |
| `AC-UM-03` | Văn phong thân thiện, dễ hiểu cho mọi đối tượng người dùng nhưng vẫn đảm bảo đủ 16 mục chuẩn ERP ELITE Section 12.3 | Rà soát toàn văn theo checklist `erp-enterprise-docs` | `COMPLETED` |
| `AC-UM-04` | **Zero Secrets:** Không lộ bất kỳ mật khẩu, chuỗi kết nối SQL, khóa JWT hay Access Token nào trong cả chữ lẫn ảnh chụp | Kiểm tra toàn văn tài liệu và ảnh chụp màn hình đăng nhập | `COMPLETED` |
| `AC-UM-05` | Đồng bộ 100% giữa 3 định dạng: Markdown (`.md`), Word (`.docx`) và PDF (`.pdf`) kèm Trang bìa, Mục lục tự động và số trang chuẩn | Sinh Word & PDF trực tiếp từ Markdown nguồn và kiểm tra trực quan trang PDF | `COMPLETED` |

---

## 15. Gợi ý Khai thác Hiệu quả & Hướng Phát triển (Recommendations)

- **Cách sử dụng tài liệu hiệu quả cho đào tạo (`IMPLEMENTED`):**
  - Với nhân viên mới: In sẵn **Mục 11 (2 Sơ đồ quy trình)** và **Phụ lục A (Bảng Phím tắt POS)** dán tại quầy làm việc để tra cứu nhanh trong tuần đầu tiên.
  - Khi cập nhật phần mềm trong tương lai: Luôn cập nhật file Markdown nguồn (`docs/ERP_ELITE_USER_MANUAL_V10_1.md`) và ảnh trong `docs/images/user-manual/` trước, sau đó xuất lại đồng bộ bản Word và PDF.
- **Đề xuất nâng cấp Hóa đơn Điện tử doanh nghiệp (`OBS-V10_1-001` — `PROPOSED`):**
  - Hiện hộp thoại Xuất Hóa đơn GTGT đã cho phép nhập đầy đủ Tên công ty, Mã số thuế, Địa chỉ và Email nhận hóa đơn, tuy nhiên cơ sở dữ liệu hiện mới lưu Mã số thuế người mua. Ở phiên bản nâng cấp kế tiếp (khi kết nối trực tiếp nhà cung cấp HĐĐT như VNPT/Viettel/MISA), đề xuất lưu đầy đủ cả 4 thông tin người mua doanh nghiệp xuống cơ sở dữ liệu.

---

## 16. Tài liệu Tham khảo & Bảng Phím tắt Tiện ích (References & Appendices)

- **Nguồn đối chiếu trực tiếp từ dự án:**
  - Danh sách màn hình & điều hướng: `WEB/src/App.jsx`, `WEB/src/config/adminNavigation.js`, `WEB/src/data/organizationsConfig.js`
  - Quy chuẩn kỹ thuật & bảo mật dự án: `Rules.md`
  - Báo cáo kiểm thử thực tế V10.1: `.ai/reports/QA-LIVE-E2E-V10_1-002.md`
  - Thư mục ảnh minh họa gốc: `docs/images/user-manual/` (`57` tệp PNG độ phân giải cao)

### Phụ lục A — Bảng Phím tắt Tiện ích (Gợi ý in dán tại quầy thu ngân) — `IMPLEMENTED`

| Phím tắt | Dùng ở màn hình nào? | Tác dụng giúp làm việc siêu nhanh |
| :---: | :--- | :--- |
| **`Ctrl + K`** | Mọi màn hình trong Cổng Quản trị | Mở ô tìm nhanh để nhảy thẳng tới bất kỳ chức năng nào (gõ tiếng Việt không dấu vẫn hiểu). |
| **`Enter`** | Ô tìm kiếm / quét mã trên POS | Thêm ngay sản phẩm vừa quét mã vạch hoặc vừa gõ mã SKU vào giỏ tính tiền. |
| **`F2`** | Màn hình Bán theo Công thức / Vàng bạc | Đưa con trỏ chuột về ngay ô quét tem / mã sản phẩm để tiếp tục quét món tiếp theo. |
| **`F8`** | Màn hình POS & Bán theo Công thức | **Lưu tạm đơn treo** (giữ được tối đa 5 đơn cùng lúc) khi khách muốn chọn thêm hàng. |
| **`F9`** | Màn hình Bán theo Công thức / Vàng bạc | Xác nhận **Thu tiền & Xuất kho** nhanh không cần bấm chuột. |
| **`F11`** | Màn hình Phụ tại Quầy & Bảng Giá TV | Phóng to toàn màn hình trình duyệt để chiếu đẹp lên màn hình phụ hoặc TV tại sảnh. |
