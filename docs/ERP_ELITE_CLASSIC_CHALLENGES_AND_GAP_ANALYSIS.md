# ERP ELITE — ENTERPRISE DOCUMENTATION

# PHÂN TÍCH CHUYÊN SÂU CÁC BÀI TOÁN KHÓ KINH ĐIỂN TRONG ERP: ĐÃ GIẢI QUYẾT & KHOẢNG TRỐNG CÒN LẠI (V17.1)

> **Document Title**: Phân tích Chuyên sâu Các Bài toán Khó Kinh điển trong Hệ thống ERP — Hiện trạng Đã giải quyết (`IMPLEMENTED`) và Danh mục Vấn đề Chưa giải quyết / Chưa có (`PARTIAL` / `NOT_IMPLEMENTED`)  
> **Document ID**: `ERP-GAP-001`  
> **Version**: `1.0.0`  
> **Status**: `Review`  
> **Author**: `DEV-01` (Principal Enterprise Engineering Agent)  
> **Reviewer**: `Project Owner`  
> **Codebase Baseline**: **ERP ELITE V17.1** (nhánh `feat/v17-enterprise-saas-hardening-themes-erp`, đối chiếu báo cáo nghiệm thu `ERP-QAR-V17-002`)  
> **Ngày phát hành**: `2026-12-15`

---

## 01. Document Control

| Thuộc tính | Giá trị |
| :--- | :--- |
| **Mã tài liệu (Document ID)** | `ERP-GAP-001` |
| **Tên tài liệu** | Phân tích Các Bài toán Khó Kinh điển trong ERP: Đã giải quyết & Khoảng trống Còn lại |
| **Phiên bản (SemVer)** | `1.0.0` |
| **Trạng thái (Status)** | `Review` |
| **Tác giả (Author)** | `DEV-01` |
| **Người phê duyệt (Reviewer)** | `Project Owner` |
| **Phạm vi đối chiếu mã nguồn** | `API/` (13 projects, 11 runtime services, 357 REST endpoints), `SQL/` (11 DBs, 179 bảng, 374 Stored Procedures), `WEB/` (72 trang JSX, 16 API services), `QA/`, `infra/`, `scripts/`, `docs/` |
| **Nguồn chân lý (Source of Truth)** | `docs/ERP_ELITE_CLASSIC_CHALLENGES_AND_GAP_ANALYSIS.md` (Markdown trong Git) |
| **Bảo mật tài liệu** | **Zero Secrets** — không chứa mật khẩu, chuỗi kết nối, JWT secret, API key hay thông tin máy chủ nội bộ |

---

## 02. Revision History

| Phiên bản | Ngày | Tác giả | Mô tả thay đổi |
| :---: | :---: | :---: | :--- |
| `1.0.0` | `2026-12-15` | `DEV-01` | Phát hành bản đầu tiên kiểm kê toàn diện **55 bài toán ERP kinh điển** dựa trên mã nguồn thực tế V17.1: **25 bài toán đã giải quyết (`IMPLEMENTED`)**, **16 bài toán mới đạt một phần / còn lỗi kết nối (`PARTIAL` / `STUB` / `OPEN_DEFECT`)**, và **14 bài toán hoàn toàn chưa có (`NOT_IMPLEMENTED`)**. |

---

## 03. Approval History

| Vai trò | Người phụ trách | Quyết định | Ngày | Ghi chú |
| :--- | :--- | :---: | :---: | :--- |
| Technical Author | `DEV-01` | `Submitted` | `2026-12-15` | Đã đối chiếu trực tiếp mã nguồn `API/`, `SQL/`, `WEB/`, `QA/` và báo cáo `ERP-QAR-V17-002`. |
| Independent QA Reviewer | `QA-02` | `Pending` | — | Chờ đối chiếu độc lập (nếu Project Owner yêu cầu). |
| Project Owner | `Human PO` | `Pending` | — | Phê duyệt làm tài liệu chiến lược & chọn ưu tiên cho các phase tiếp theo. |

---

## 04. Table of Contents

1. [01. Document Control](#01-document-control)
2. [02. Revision History](#02-revision-history)
3. [03. Approval History](#03-approval-history)
4. [05. Executive Summary — Bảng điểm Tổng thể 55 Bài toán ERP Kinh điển](#05-executive-summary--bảng-điểm-tổng-thể-55-bài-toán-erp-kinh-điển)
5. [06. Purpose & Scope](#06-purpose--scope)
6. [07. Definitions & Abbreviations](#07-definitions--abbreviations)
7. [08. Current State Analysis — Quy mô Thực tế ERP ELITE V17.1](#08-current-state-analysis--quy-mô-thực-tế-erp-elite-v171)
8. [09. Requirements & Evaluation Rubric](#09-requirements--evaluation-rubric)
9. [10. Detailed Specification — 25 Bài toán Khó Kinh điển ĐÃ GIẢI QUYẾT (`IMPLEMENTED`)](#10-detailed-specification--25-bài-toán-khó-kinh-điển-đã-giải-quyết-implemented)
10. [11. Diagrams & Architecture Maps](#11-diagrams--architecture-maps)
11. [12. Business Rules & Gap Inventory — 30 Vấn đề Chưa giải quyết Triệt để hoặc Chưa có](#12-business-rules--gap-inventory--30-vấn-đề-chưa-giải-quyết-triệt-để-hoặc-chưa-có)
12. [13. Risks & Constraints](#13-risks--constraints)
13. [14. Acceptance Criteria — Tiêu chí Đóng Khoảng trống theo Cấp độ Trưởng thành](#14-acceptance-criteria--tiêu-chí-đóng-khoảng-trống-theo-cấp-độ-trưởng-thành)
14. [15. Recommendations — Lộ trình Khắc phục 4 Giai đoạn (Prioritized Roadmap)](#15-recommendations--lộ-trình-khắc-phục-4-giai-đoạn-prioritized-roadmap)
15. [16. References & Appendices](#16-references--appendices)

---

## 05. Executive Summary — Bảng điểm Tổng thể 55 Bài toán ERP Kinh điển

Mọi dự án **Enterprise Resource Planning (ERP)** quy mô doanh nghiệp — dù xây bằng SAP, Odoo, ERPNext, MISA hay kiến trúc Microservices tự phát triển — đều bắt buộc phải đối mặt với một tập hợp các **bài toán khó kinh điển** về đồng thời (concurrency), toàn vẹn kế toán (financial integrity), giao dịch phân tán (distributed transactions), cô lập đa khách thuê (multi-tenancy), chuỗi cung ứng (supply chain), bảo mật, tuân thủ pháp lý và vận hành quy mô lớn.

Qua kiểm toán trực tiếp toàn bộ mã nguồn thực tế **ERP ELITE V17.1** (`11` runtime services, `11` SQL Server databases, `374` Stored Procedures duy nhất, `179` bảng dữ liệu, `357` REST endpoints, `72` trang React JSX, và nền tảng `QA/` v3.0), hệ thống được đánh giá công bằng trên khung **55 bài toán ERP kinh điển**:

| Trạng thái phân loại | Số lượng | Tỷ trọng | Ý nghĩa thực tế |
| :--- | :---: | :---: | :--- |
| **`IMPLEMENTED`** — Đã giải quyết triệt để | **25** | **45.5%** | Đã thiết kế chuẩn kiến trúc, triển khai đầy đủ từ SQL/API/UI và có bằng chứng mã nguồn / kiểm thử rõ ràng. |
| **`PARTIAL` / `STUB` / `OPEN_DEFECT`** — Mới làm một phần / Mô phỏng / Còn lỗi kết nối | **16** | **29.1%** | Đã có nền tảng, hợp đồng hoặc module nhưng còn đứt gãy liên service, thiếu nhánh xử lý, đang stub, hoặc còn điều kiện mở (`DEF-V17-013..015`, `COND-04`). |
| **`NOT_IMPLEMENTED`** — Hoàn toàn chưa có | **14** | **25.5%** | Chưa có bảng dữ liệu, Stored Procedure, dịch vụ hay luồng nghiệp vụ tương ứng trong hệ thống. |
| **Tổng cộng phạm vi khảo sát** | **55** | **100%** | **Tổng số vấn đề còn phải tiếp tục giải quyết hoặc xây mới: `30` vấn đề (`16` hoàn thiện + `14` xây mới).** |

### Phân bổ theo 8 Miền Năng lực ERP

| # | Miền Năng lực ERP | Tổng | `IMPLEMENTED` | `PARTIAL` / `STUB` | `NOT_IMPLEMENTED` | Mức độ trưởng thành hiện tại |
| :-: | :--- | :---: | :---: | :---: | :---: | :--- |
| 1 | Đồng thời, Tồn kho & Chống Lạm dụng | 5 | **4** | 1 | 0 | **Rất cao** (sẵn sàng tải tranh chấp kho & chống spam) |
| 2 | Giao dịch Phân tán & Kiến trúc Sự kiện | 6 | **4** | 1 | 1 | **Cao** (cần hoàn thiện AMQP consumer & Crash Recovery) |
| 3 | Kế toán, Giá vốn & Toàn vẹn Tài chính | 11 | **5** | 3 | 3 | **Khá → Cao** (mạnh về GL/Cost Layers/VAS 14; thiếu Cash Flow, FX, TSCĐ, Ngân sách) |
| 4 | Kho vận, Mua hàng, Bán hàng & Đa ngành | 11 | **5** | 3 | 3 | **Cao cho Bán lẻ/F&B/Vàng**; thiếu 3-Way Matching, Credit Limit/Aging, Sản xuất MRP |
| 5 | Multi-Tenant SaaS, Bảo mật & Phân quyền | 6 | **4** | 1 | 1 | **Rất cao** (RLS 9/9 DB, Zero Inline T-SQL, AES-256-GCM; cần Least-Privilege DB & GDPR) |
| 6 | Nhân sự (HRM), Phê duyệt (Workflow) & In ấn | 4 | **1** | 2 | 1 | **Trung bình** (Print cực mạnh; Workflow chưa gắn chứng từ; HRM mới Lite) |
| 7 | Tích hợp Hệ sinh thái VN (Thanh toán, 3PL, HĐĐT, Ngân hàng) | 3 | **0** | 2 | 1 | **Thấp (Stub/Contract)** — nút thắt lớn nhất để Go-Live thương mại tại VN |
| 8 | Hiệu năng, Hạ tầng Production, Quan sát & QA | 9 | **2** | 3 | 4 | **Trung bình → Khá** (QA Platform & HybridCache tốt; cần K8s/OTel/Distributed Lock/Live Load) |
| | **TỔNG CỘNG** | **55** | **25** | **16** | **14** | **Vững lõi Bán lẻ / Thương mại / F&B / SaaS; cần 30 hạng mục để đạt Enterprise Full-Suite** |

### Nhận định Cốt lõi cho Project Owner
1. **Điểm sáng vượt trội**: ERP ELITE đã giải quyết thành công gần như toàn bộ các **bài toán kỹ thuật "sát thủ" khó nhất** mà đa số dự án ERP tự xây thất bại ở giai đoạn đầu: chống bán âm nguyên tử, chống deadlock theo thứ tự khóa, Saga bù trừ không giữ khóa DB xuyên HTTP, Fail-Closed SQL RLS phủ `9/9` DB, `100%` Stored Procedures không Inline T-SQL, tính giá vốn 4 phương pháp (FIFO/FEFO/MWAC/Specific ID), VAS 14 Advance Payment, khóa kỳ kế toán, Blind Cash Count, 6 lớp chống spam giữ kho, MFA mã hóa phong bì AES-256-GCM, và động cơ định giá công thức/F&B BOM/Print Governance.
2. **Nút thắt để chạy Production thực tế cho khách hàng SME/Chuỗi bán lẻ (8–10 hạng mục ưu tiên cao)**: Nối hoàn chỉnh các điểm đứt gãy (`GAP-P01`, `GAP-P03`, `GAP-P06`, `GAP-P08`, `GAP-P10`, `GAP-P11`, `GAP-P14`, `GAP-P15`) và tích hợp thật cổng thanh toán/3PL/HĐĐT (`GAP-P05`, `GAP-P07`).
3. **Nút thắt để cạnh tranh phân khúc Enterprise / Tập đoàn (14 hạng mục `NOT_IMPLEMENTED`)**: 3-Way Matching, Credit Limit & Aging/Dunning, Đa tiền tệ/FX, TSCĐ & Khấu hao, Sản xuất MRP, Payroll, Cost Center/Budgeting, OpenTelemetry, Distributed Locking, Partitioning/GDPR, và Hợp nhất liên công ty.

---

## 06. Purpose & Scope

### 6.1 Mục đích (Purpose)
- Cung cấp một **tài liệu kiểm toán năng lực kỹ thuật & nghiệp vụ chuyên biệt** tách riêng khỏi tài liệu tổng quan kiến trúc, giúp Project Owner, Kiến trúc sư, Đội ngũ phát triển và nhà đầu tư/đối tác nhìn rõ:
  1. **Dự án đã chinh phục được những bài toán khó kinh điển nào của thế giới ERP**, giải quyết bằng cơ chế cụ thể gì và nằm ở đâu trong mã nguồn.
  2. **Chính xác còn bao nhiêu bài toán chưa giải quyết triệt để (`16`) hoặc hoàn toàn chưa có (`14`)**, ảnh hưởng ra sao và lộ trình lấp đầy theo mức độ ưu tiên.
- Làm tài liệu chuẩn phục vụ **lập kế hoạch roadmap V18+**, **bảo vệ kiến trúc / phỏng vấn chuyên sâu**, và **nghiệm thu năng lực sản phẩm**.

### 6.2 Đối tượng Độc giả (Target Audience)
- **Project Owner / Founder**: Ra quyết định ưu tiên đầu tư tính năng, xác định phân khúc khách hàng phù hợp ở từng giai đoạn.
- **Solution Architect / Tech Lead (`DEV-01`)**: Nắm rõ các điểm nợ kiến trúc cần xử lý trước khi scale ngang hoặc onboarding doanh nghiệp lớn.
- **Independent QA (`QA-02`)**: Đối chiếu các khoảng trống thực tế vào kế hoạch kiểm thử hồi quy, kiểm thử tải và bảo mật.

### 6.3 Phạm vi (In-Scope & Out-of-Scope)
- **In-Scope**: Toàn bộ mã nguồn hiện hữu tính đến mốc `V17.1` trong `API/`, `SQL/`, `WEB/src/`, `QA/`, `infra/`, `scripts/`, `deploy.manifest.json`, và báo cáo nghiệm thu `ERP-QAR-V17-002`.
- **Out-of-Scope**: Không triển khai sửa mã nguồn trong tài liệu này; không giả định các tính năng mới nằm trên giấy nhưng chưa có code thực tế; không chạy thử nghiệm tải phá hủy trên cơ sở dữ liệu dùng chung.

---

## 07. Definitions & Abbreviations

| Thuật ngữ / Nhãn | Định nghĩa chuẩn trong tài liệu |
| :--- | :--- |
| **`IMPLEMENTED`** | Đã triển khai hoàn chỉnh logic cốt lõi trong SQL/API (và UI khi áp dụng), tuân thủ quy chuẩn dự án, có bằng chứng mã nguồn xác minh trực tiếp. |
| **`PARTIAL`** | Đã triển khai một phần khung hoặc chức năng nhưng còn đứt gãy tích hợp liên service, thiếu nhánh xử lý biên, hoặc còn lỗi `S2` mở. |
| **`STUB`** | Mới có contract, lớp giả lập, hoặc xuất dữ liệu xem trước (preview), chưa kết nối đối tác/hạ tầng thực thi thật. |
| **`OPEN_DEFECT`** | Đã được ghi nhận thành lỗi cụ thể (`DEF-V17-013..015`, `COND-04`) trong báo cáo QA độc lập `ERP-QAR-V17-002`. |
| **`NOT_IMPLEMENTED`** | Chưa có thiết kế dữ liệu, Stored Procedure, API hay giao diện trong hệ thống. |
| **RLS** | Row-Level Security — Cơ chế bảo mật mức dòng của SQL Server với `FILTER PREDICATE` (chặn đọc) và `BLOCK PREDICATE` (chặn ghi/sửa/xóa). |
| **VAS 14 / TT200** | Chuẩn mực kế toán Việt Nam số 14 (Doanh thu & Thu nhập khác) và Chế độ kế toán doanh nghiệp Thông tư 200/2014/TT-BTC. |
| **MWAC / FIFO / FEFO** | Moving Weighted Average Cost (Bình quân gia quyền di động), First-In First-Out, First-Expired First-Out. |
| **O2C / P2P / R2R** | Order-to-Cash (Bán hàng thu tiền), Procure-to-Pay (Mua hàng trả tiền), Record-to-Report (Kế toán tổng hợp báo cáo). |
| **DLQ** | Dead-Letter Queue — Hàng đợi chứa sự kiện lỗi vượt quá ngưỡng retry để kiểm tra và phát lại thủ công. |
| **3-Way Matching** | Đối chiếu 3 chiều giữa Đơn mua hàng (`PO`), Phiếu nhập kho (`GRN`) và Hóa đơn nhà cung cấp (`Vendor Invoice`). |

---

## 08. Current State Analysis — Quy mô Thực tế ERP ELITE V17.1

> **Ghi chú về chênh lệch tài liệu lịch sử (`GAP-P16`)**: Một số tài liệu tổng quan cũ trong `docs/` như `ERP_ELITE_SYSTEM_DOSSIER.md` (V6.2) hay `ERP_ELITE_USER_MANUAL_V10_1.md` (V10.1) phản ánh quy mô nhỏ hơn nhiều so với hệ thống hiện hành. Số liệu dưới đây được quét trực tiếp từ mã nguồn thực tế `V17.1`:

| Thành phần hệ thống | Số liệu xác minh thực tế (V17.1) | Bằng chứng cấu trúc |
| :--- | :--- | :--- |
| **Backend Solution** | **13 projects `.NET 8.0`** (`11` runtime services + `ERP.BuildingBlocks` + `ERP.UnitTests`) | `API/ERP_ELITE.sln`, `deploy.manifest.json` |
| **HTTP REST Endpoints** | **357 endpoints** trên 10 dịch vụ nghiệp vụ + API Gateway (`:5100`) | Toàn bộ `*Controller*.cs` trong `API/` |
| **Databases & Schemas** | **11 SQL Server DBs** (`10` runtime + `Shop_QaDb`), **9/9 DB tenant bật Fail-Closed RLS** | `SQL/Table/*.sql`, `24_V12_FailClosed_Rls_AllDbs.sql`, `31_V17...sql` |
| **Schema & Stored Procedures** | **179 bảng duy nhất**, **374 Stored Procedures duy nhất**, **0 Inline T-SQL** | `SQL/Table/`, `SQL/Func/`, `scripts/verify-project.ps1` |
| **Frontend Multi-Portal** | **72 file trang/module JSX**, **52 route Admin** chuẩn hóa, **16 API services thật**, **9 ngành dọc** | `WEB/src/modules/`, `WEB/src/services/`, `WEB/src/config/adminNavigation.js` |
| **Automated Test Suites** | **359/359** Unit Test cases (`ERP.UnitTests`, 20 files), **16/16** `ERP.QA.PlatformTests`, **28** `ERP.QaAuditTests` | `API/TESTS/`, `QA/tests/`, `QA/automation/dotnet/`, `ERP-QAR-V17-002` |
| **Trạng thái QA gần nhất** | **`PASS_WITH_CONDITIONS`** (`0` lỗi S0, `0` lỗi S1; còn `3` lỗi S2 mở & kiểm thử Live E2E/k6 bị `BLOCKED`) | `ERP-QAR-V17-002` (báo cáo nghiệm thu nội bộ) |

---

## 09. Requirements & Evaluation Rubric

Để tránh đánh giá cảm tính, mỗi bài toán ERP kinh điển trong tài liệu này được kiểm tra theo **4 tiêu chuẩn bắt buộc**:

1. **Tính nguyên tử & Bất biến dữ liệu (Invariant Enforcement)**: Ràng buộc có được bảo vệ ở tầng DB/Domain hay chỉ kiểm tra lỏng lẻo ở UI?
2. **Tính khép kín liên dịch vụ (End-to-End Continuity)**: Khi phát sinh nghiệp vụ ở service A (ví dụ Mua hàng / POS / Workflow), dữ liệu có thực sự chảy thông suốt sang Kho (`InventoryService`) và Kế toán (`AccountingService`) không?
3. **Tính an toàn trước lỗi mạng & tấn công (Failure & Threat Resilience)**: Có chống retry trùng, chống race condition, chống rò rỉ xuyên Tenant và xử lý khi service đối tác sập không?
4. **Tính sẵn sàng vận hành Production (Operational Readiness)**: Có chạy được đa replica, có giám sát, sao lưu và kiểm thử tự động thực tế không?

> Nếu một bài toán đạt cả tiêu chuẩn 1–3 trong phạm vi nghiệp vụ đã cam kết thì xếp **`IMPLEMENTED`**. Nếu đã có mã nguồn nhưng đứt gãy ở tiêu chuẩn 2, mới stub đối tác, hoặc còn lỗi `S2` mở thì xếp **`PARTIAL` / `STUB` / `OPEN_DEFECT`**. Nếu chưa có mã nguồn thực thi thì xếp **`NOT_IMPLEMENTED`**.

---

## 10. Detailed Specification — 25 Bài toán Khó Kinh điển ĐÃ GIẢI QUYẾT (`IMPLEMENTED`)

Dưới đây là **25 bài toán khó, kinh điển** mà hầu hết mọi hệ thống ERP doanh nghiệp đều phải đối mặt và **ERP ELITE V17.1 đã giải quyết được trong mã nguồn thực tế**.

### 10.1 Nhóm 1 — Đồng thời, Tồn kho & Chống Bán Âm / Deadlock / Lạm dụng (4 Cases)

| Mã | Bài toán ERP kinh điển | Tại sao bài toán này khó? | Cách ERP ELITE giải quyết (`IMPLEMENTED`) | Bằng chứng mã nguồn xác minh |
| :---: | :--- | :--- | :--- | :--- |
| **`CASE-01`** | **Chống bán âm tồn kho & Race Condition (Overselling Prevention)** | 50 khách mua cùng 1 sản phẩm còn tồn = 1 tại cùng mili-giây; đọc-kiểm tra-ghi tách rời ở tầng ứng dụng chắc chắn gây âm kho. | Cập nhật điều kiện nguyên tử `WHERE (QtyOnHand - QtyReserved - QtyBlocked - QtyDamaged) >= @Qty` kết hợp khóa bi quan `WITH (UPDLOCK, HOLDLOCK)` trên số dư, lớp giá vốn, serial và ràng buộc cứng DB `CK_inv_Balances_NonNegative`. | `SQL/Table/InventoryDb_01_Tables.sql` (`inv.usp_Reserve`, `inv.usp_Release`), `SQL/Table/15_V7_Costing_Pricing_Analytics.sql` (`inv.usp_Issue`), `SQL/Func/05_Inventory.sql` (`inv.usp_Inventory_Reserve`). |
| **`CASE-02`** | **Chống Deadlock khi đặt chéo nhiều SKU / nhiều kho (Deterministic Lock Ordering)** | Đơn A đặt `[SKU-1, SKU-2]` cùng lúc đơn B đặt `[SKU-2, SKU-1]` gây vòng khóa chết (SQL Error `1205`). | Bắt buộc sắp xếp thứ tự tài nguyên tất định `OrderBy(WarehouseRef).ThenBy(VariantRef)` trước khi khóa ở cả tầng C# Orchestrator lẫn SQL TVP set-based và động cơ tách định mức BOM. | `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs` (`CreateAsync`, `ConfirmAsync`), `SQL/Func/17_V17_SaaS_Themes_Promotions_Procedures.sql` (`inv.usp_Reserve_Bulk`, `inv.usp_Assembly_Create`), `API/PRODUCT_SERVICE/ProductService/Services/BomExploderEngine.cs`. |
| **`CASE-03`** | **Xung đột cập nhật đồng thời (Optimistic Concurrency Control)** | Hai nhân viên cùng mở 1 đơn hàng / mẫu in / bàn F&B, người sau ghi đè làm mất trạng thái hoặc hủy nhầm đơn vừa giao. | Trang bị cột `ROWVERSION` trên các thực thể trọng yếu; SP kiểm tra `WHERE ... AND RowVersion = @RowVersion`, ném `THROW 50009` ánh xạ chuẩn sang HTTP `409 Conflict`. | `SQL/Table/OrderDb_01_Tables.sql`, `InventoryDb_01_Tables.sql`, `IdentityDb_01_Tables.sql`, `20_V11_PrintDb_Foundation.sql`, `23_V12...sql`, `27_V15...sql`, `SQL/Func/07_Sales.sql` (`ord.usp_Order_Cancel`). |
| **`CASE-04`** | **Chống "ôm hàng ảo", Reservation Sniping & Sybil Flood (6-Layer Anti-Abuse)** | Đối thủ tạo hàng loạt nick/IP đặt đơn COD để khóa sạch tồn kho Flash Sale hoặc làm ngập hàng đợi xử lý. | Triển khai `AntiAbuseGuardEngine` 6 lớp dùng Redis Lua atomic (`INCRBY+PEXPIRE`) theo Velocity `(IP/Device/Phone/Address + SKU)`, giới hạn số lượng khi tồn thấp, ép `RequirePayToLock` (chặn COD), phạt IP Cooldown khi hủy/quá hạn; kết hợp **Deferred Reserve** cho kênh Web, `OrderExpirationWorker` TTL 24h và hàng đợi `Quarantine`. | `API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/AntiAbuseGuardEngine.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Caching/ErpDistributedCacheExtensions.cs`, `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs`, `SQL/Func/17_V17...sql` (`ord.usp_Order_ApplyRiskMetadata`, `ord.usp_Order_DecideQuarantine`). |

### 10.2 Nhóm 2 — Giao dịch Phân tán, Microservices & Tính Idempotent (4 Cases)

| Mã | Bài toán ERP kinh điển | Tại sao bài toán này khó? | Cách ERP ELITE giải quyết (`IMPLEMENTED`) | Bằng chứng mã nguồn xác minh |
| :---: | :--- | :--- | :--- | :--- |
| **`CASE-05`** | **Giao dịch phân tán không giữ khóa DB xuyên HTTP (Saga Orchestration & Compensation)** | Trong Database-per-Service, dùng 2PC gây nghẽn toàn cụm; giữ transaction SQL trong lúc gọi HTTP dễ làm cạn connection pool và deadlock. | Tách hoàn toàn cuộc gọi HTTP khỏi SQL transaction; thực hiện Saga Orchestration có các nhánh bù trừ rõ ràng (`ReleaseReservedLinesAsync`, `ReleaseConfirmedLinesAsync`, `CompensateIssuedLinesAsync`) và ghi sự kiện lỗi bù trừ vào Outbox. | `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs` (`CreateAsync`, `ConfirmAsync`, `ShipAsync`, `CancelAsync`). |
| **`CASE-06`** | **Chống ghi trùng giao dịch & Replay Attack (End-to-End Idempotency)** | Mạng yếu khiến POS/Web/Cổng thanh toán gửi lặp cùng 1 yêu cầu tạo đơn, thanh toán hoặc hoàn tiền gây trừ tiền/trừ kho 2 lần. | Áp dụng `IdempotencyKey` duy nhất trên `SalesOrders`, `Payments`, `PaymentRefunds`, `inv.ActionIdempotency`, `ord.FnbActionIdempotency`; Webhook IPN kiểm tra chữ ký HMAC-SHA256 + cửa sổ thời gian ±5 phút + chống trùng bảng `ord.PaymentWebhookLogs`. | `SQL/Func/07_Sales.sql`, `SQL/Func/17_V17...sql` (`inv.usp_QuickStockIn`), `SQL/Table/27_V15...sql`, `API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs` (`HandleWebhookAsync`). |
| **`CASE-07`** | **Truyền sự kiện tin cậy & Chống xử lý đúp (Transactional Outbox + Idempotent Inbox + DLQ Replay)** | Ghi DB thành công nhưng gọi sang Accounting/CRM bị rớt mạng gây lệch sổ cái; hoặc retry khiến sổ cái hạch toán 2 lần. | Ghi sự kiện `msg.OutboxMessages` trong cùng SQL transaction nghiệp vụ; Consumer kiểm tra `msg.InboxMessages WITH (UPDLOCK, HOLDLOCK)` theo `UNIQUE(MessageId, ConsumerName)`. Có 3 Relay Worker (`Order`, `Inventory`, `Identity`) và màn hình/API xem & Replay DLQ cô lập theo Tenant. | `SQL/Table/00_Common_Messaging.sql`, `API/ORDER_SERVICE/OrderService/Workers/OrderBackgroundWorkers.cs`, `API/INVENTORY_SERVICE/InventoryService/Workers/InventoryOutboxRelayWorker.cs`, `API/IDENTITY_SERVICE/.../IdentityOutboxWorker.cs`, `SQL/Func/18_V17_CoreErp_Procedures.sql` (`ord.usp_Outbox_GetDeadLetters`, `ord.usp_Outbox_ReplayMessage`). |
| **`CASE-08`** | **Chịu lỗi liên dịch vụ & Bảo vệ Biên hệ thống (Resilient HTTP & Gateway Failover)** | Một service chậm hoặc chết có thể gây hiệu ứng domino sập toàn bộ cụm ERP; hoặc kẻ tấn công giả mạo IP / gọi thẳng tuyến nội bộ. | `ResilientHttpDelegatingHandler` tích hợp Exponential Backoff 3 lần + `CircuitBreakerState` theo host; `ApiGateway` hỗ trợ Round-Robin + Passive Failover 20s, `ClientIpResolver` chống giả mạo `X-Forwarded-For`/`CF-Connecting-IP`, chặn tuyến `/api/events`, giới hạn body 15MB, tiêm OWASP headers & `X-Correlation-Id`. | `API/INFRASTRUCTURE/ERP.BuildingBlocks/Resilience/ResilientHttpDelegatingHandler.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/ClientIpResolver.cs`, `API/API_GATEWAY/ApiGateway/Program.cs`. |

### 10.3 Nhóm 3 — Kế toán, Giá vốn & Toàn vẹn Tài chính (5 Cases)

| Mã | Bài toán ERP kinh điển | Tại sao bài toán này khó? | Cách ERP ELITE giải quyết (`IMPLEMENTED`) | Bằng chứng mã nguồn xác minh |
| :---: | :--- | :--- | :--- | :--- |
| **`CASE-09`** | **Hạch toán kép bất biến Nợ = Có & Báo cáo tài chính cô lập theo Tenant** | Sai lệch chỉ 1 đồng làm vỡ Bảng cân đối thử và Bảng cân đối kế toán; lọc thiếu `OrganizationId` gây rò rỉ số liệu tài chính giữa các công ty. | Ràng buộc cứng `CK_JournalEntries_Balanced CHECK (TotalDebit = TotalCredit AND TotalDebit > 0)`; `acc.usp_Journal_Post` (TVP, ≥2 dòng, xác thực COA); các báo cáo `TrialBalance`, `IncomeStatement`, `BalanceSheet` fail-closed theo `OrganizationId` và tự động cân đối lợi nhuận chưa phân phối vào TK `421` (đã xác minh cân đối tuyệt đối từng đồng trong `ERP-QAR-V17-002`). | `SQL/Table/07_V6_AccountingDb_Level4.sql`, `SQL/Table/31_V17_CoreErp_VasAccounting_PosShift_Wms_Hrm.sql`, `SQL/Func/18_V17_CoreErp_Procedures.sql` (`acc.usp_Report_BalanceSheet`), `WEB/src/modules/accounting/pages/AccountingLedger.jsx`. |
| **`CASE-10`** | **Khóa kỳ kế toán ngăn hạch toán hồi tố (Accounting Period Locking)** | Sau khi đã nộp báo cáo tài chính tháng/quý, nếu người dùng hoặc sự kiện kho/bán hàng cũ chèn bút toán ngược về kỳ đã đóng sẽ phá vỡ báo cáo đã khóa. | Bảng `acc.AccountingPeriods` với vòng đời `OPEN → CLOSED → LOCKED` (cấm mở lại `LOCKED`); kiểm tra khóa kỳ và ném `THROW 50012` → HTTP `409 Conflict` đồng bộ trên cả bút toán tay, phiếu thu/chi OPEX và đủ 5/5 SP sự kiện kế toán. | `SQL/Table/31_V17...sql`, `SQL/Func/18_V17_CoreErp_Procedures.sql` (`acc.usp_Period_SetStatus`, `acc.usp_Journal_Post`, `acc.usp_CashVoucher_Create`, 5 SP `acc.usp_Event_Post*`), `ERP.BuildingBlocks` (`SqlErrorMapper`). |
| **`CASE-11`** | **Ghi nhận doanh thu đúng thời điểm VAS 14 & Chống ghi đúp Doanh thu / COGS** | Khách đặt cọc/trả trước khi chưa giao hàng không được ghi ngay vào doanh thu `511`; khách thanh toán nhiều đợt (Split Payment) hoặc bán lại đồ cũ (Buyback) rất dễ bị ghi đúp doanh thu/giá vốn. | `ResolveVas14AccountingEventName` tách rạch ròi `AdvancePaymentReceived` (`Nợ 111/112 · Có 1311`) với `OrderPaid`; khi giao hàng, `acc.usp_Event_PostOrderShipped` đồng thời ghi COGS (`632/156`) và kết chuyển `Nợ 1311 (+131) / Có 511 + 3331` có `UPDLOCK, HOLDLOCK`. Split Payment chỉ phát `OrderPaid` 1 lần khi đủ tiền; `OUTBOUND` buyback bị cấm ghi vào `511`. | `API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs`, `SQL/Func/18_V17_CoreErp_Procedures.sql` (`acc.usp_Event_PostAdvancePayment`, `acc.usp_Event_PostOrderShipped`, `acc.usp_Event_PostOrderPaid`). |
| **`CASE-12`** | **Tính giá vốn chính xác đa phương pháp (FIFO / FEFO / MWAC / Specific ID) & Margin Guard** | Mỗi ngành hàng yêu cầu cách tính giá vốn khác nhau (Điện thoại theo IMEI, Thực phẩm theo FEFO, Tạp hóa theo Bình quân); khi khách trả hàng, hàng còn bán được và hàng hỏng phải xử lý COGS khác nhau. | Lưu lớp giá nhập `inv.InventoryCostLayers` và chi tiết phân bổ `inv.InventoryCostAllocations`; `inv.usp_Issue` khóa từng lớp `UPDLOCK, ROWLOCK` hỗ trợ đủ 4 phương pháp **FIFO / FEFO / MWAC / SPECIFIC_ID**; `inv.usp_Return_Restock` tái tạo lớp giá gốc cho `SELLABLE` và không đảo COGS cho `DAMAGED`. `CostLayerPricingEngine` kiểm soát biên lợi nhuận (`BLOCK` / `REQUIRE_MANAGER_APPROVAL` / `ALLOW_WITH_WARNING`). | `SQL/Table/15_V7_Costing_Pricing_Analytics.sql`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/CostLayerPricingEngine.cs`, `WEB/src/modules/pricing/pages/CostLayersPage.jsx`. |
| **`CASE-13`** | **Kiểm soát gian lận thu ngân POS & Sổ quỹ OPEX (Blind Cash Count & Net Profit)** | Nếu phần mềm hiện sẵn số tiền mặt hệ thống trước khi đóng ca, thu ngân dễ nhập khớp đối phó thay vì đếm thật; thiếu chi phí vận hành khiến báo cáo lãi lỗ bị "ảo". | Gắn `PosShiftId` vào từng khoản `ord.Payments`; Server chủ động che giấu `ExpectedCash`/`TotalCashSales` suốt trạng thái ca `OPEN` (`PosShiftsController` & `ord.usp_PosShift_GetCurrent`) buộc thu ngân đếm tiền mù; Sổ quỹ OPEX `acc.CashVouchers` hạch toán thẳng vào `641/642` lên Báo cáo KQKD. | `SQL/Table/31_V17...sql`, `SQL/Func/18_V17_CoreErp_Procedures.sql`, `API/ORDER_SERVICE/OrderService/Controllers/PromotionsAndShiftsController.cs`, `WEB/src/modules/reports/pages/DailyClosing.jsx`. |

### 10.4 Nhóm 4 — Kho vận, Chuỗi cung ứng & Nghiệp vụ Đa ngành Đặc thù (5 Cases)

| Mã | Bài toán ERP kinh điển | Tại sao bài toán này khó? | Cách ERP ELITE giải quyết (`IMPLEMENTED`) | Bằng chứng mã nguồn xác minh |
| :---: | :--- | :--- | :--- | :--- |
| **`CASE-14`** | **Đa đơn vị tính (UoM) & Server-Side Repricing chống sửa giá / lạm dụng Voucher** | Nhập theo Thùng, bán theo Lốc/Hộp/Cái rất dễ sai số làm tròn; khách hàng có thể sửa payload HTTP gửi giá `1₫`, sửa hệ số quy đổi hoặc đua nhau dùng vượt hạn mức mã giảm giá. | Thuật toán BFS quy đổi UoM; `RepriceCustomerWebLinesFromServerAsync` Fail-Closed bỏ qua hoàn toàn đơn giá, chiết khấu và `ConversionFactorSnapshot` từ client (lấy trực tiếp từ `ProductService`); đánh giá khuyến mãi và ghi nhận lượt dùng nguyên tử (`ord.usp_Promotion_Evaluate`, `ord.usp_Promotion_RecordUsage` với `UPDLOCK, HOLDLOCK`). | `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs`, `SQL/Table/29_V16_Catalog_Uom_Pricing_Sync.sql`, `SQL/Func/17_V17_SaaS_Themes_Promotions_Procedures.sql`, `WEB/src/modules/sales/pages/PromotionsManagementPage.jsx`. |
| **`CASE-15`** | **WMS chuyên sâu: Lô/HSD (FEFO), Serial/IMEI, Vị trí kệ kho, Điều chuyển 2 bước, RMA & Kitting** | Hàng cận date phải xuất trước; thiết bị điện tử phải truy vết vòng đời từng IMEI; điều chuyển kho phải phản ánh hàng đang đi đường (`In-Transit`); lắp ráp PC/Combo phải trừ linh kiện đồng bộ. | Triển khai đầy đủ `inv.InventoryLots` (FEFO), `inv.SerialItems` (IMEI), `inv.StorageLocations` (sơ đồ kệ), `inv.StockTransfers` (Out/In 2 bước), `inv.StocktakeHeaders`/`StockAdjustments`, bảo hành `inv.RmaTickets` và lắp ráp `inv.AssemblyOrders` (`inv.usp_Assembly_Create` trừ linh kiện + ghi thẻ kho nguyên tử). | `SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql`, `19_V10_1...sql`, `31_V17...sql`, `SQL/Func/05_Inventory_Api_Queries.sql`, `17_V17...sql`, `WEB/src/modules/inventory/pages/RmaAssemblyPage.jsx`. |
| **`CASE-16`** | **Giao hàng từng phần, Trả hàng hỗn hợp & Hoàn tiền nhiều đợt chống vượt trần** | Một đơn 10 sản phẩm có thể giao 3 đợt, khách trả 2 cái nguyên vẹn + 1 cái hỏng và hoàn tiền 2 lần; tính sai hạn mức dẫn tới thất thoát tiền mặt hoặc lệch tồn kho. | Hỗ trợ đa vận đơn (`ord.Shipments`/`ShipmentLines`), tính toán kế toán trả hàng hỗn hợp `SELLABLE + DAMAGED` (`ComputeReturnAccountingSummary`), khóa cứng ở SQL `THROW 50004` (số trả vượt số đã giao) và `THROW 50005` (tiền hoàn vượt phần còn lại có thể hoàn). | `SQL/Func/07_Sales.sql` (`ord.usp_Order_Ship_Create`, `ord.usp_Payment_CreateRefund`), `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs`. |
| **`CASE-17`** | **Định giá công thức đa ngành (Vàng/Cân ký/Cắt mét) & Thu đổi Cấn trừ (Trading Grid)** | Ngành Vàng bạc tính theo `TLV = TLT − TLH`, quy đổi Lượng/Chỉ/Phân/Ly/Gram, tuổi vàng, tiền công; ngành bán lẻ thường xuyên có giao dịch bán máy mới kèm thu cũ bù tiền trong cùng 1 hóa đơn. | `FormulaPricingEngine` chuẩn hóa công thức tính giá Vàng, hàng cân tươi sống (mã vạch cân EAN-13), cắt mét/m²; `TradingGridDomainEngine` & `ord.usp_TradingOrder_CreateAndSettle` xử lý bán mới + thu đổi cấn trừ net settlement trong 1 giao dịch khép kín. | `API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/FormulaPricingEngine.cs`, `TradingGridDomainEngine.cs`, `SQL/Func/12_TradingGrid_Order_Settlement.sql`, `WEB/src/modules/sales/pages/FormulaPosPage.jsx`, `TradingGridPosPage.jsx`. |
| **`CASE-18`** | **Định mức F&B 2 cấp, Modifiers, Backflush kho tự động, Sơ đồ bàn, KDS & QR Menu** | Một ly đồ uống có nhiều biến thể (Size L nhân 1.5x công thức, đổi sữa hạt thay sữa tươi, thêm topping) — nếu không bóc tách BOM tự động thì kho nguyên liệu luôn lệch. | `BomExploderEngine` hỗ trợ định mức 2 cấp + modifiers (`ADD`/`MULTIPLY_RECIPE`/`REPLACE_INGREDIENT`), `inv.usp_Backflush_IssueByBom` tự trừ kho nguyên liệu, `inv.WasteDocuments` & `inv.usp_Report_IngredientVariance` đối soát thất thoát; kèm Sơ đồ bàn, Open-Tab, tách/gộp hóa đơn, KDS và QR Menu tại bàn. | `API/PRODUCT_SERVICE/ProductService/Services/BomExploderEngine.cs`, `SQL/Table/26_V14...sql`, `27_V15...sql`, `SQL/Func/13_Fnb...sql`, `14_Fnb...sql`, `WEB/src/modules/fnb/pages/*`. |

### 10.5 Nhóm 5 — Đa khách thuê (Multi-Tenant SaaS) & Bảo mật Chiều sâu (4 Cases)

| Mã | Bài toán ERP kinh điển | Tại sao bài toán này khó? | Cách ERP ELITE giải quyết (`IMPLEMENTED`) | Bằng chứng mã nguồn xác minh |
| :---: | :--- | :--- | :--- | :--- |
| **`CASE-19`** | **Cô lập dữ liệu Đa khách thuê tuyệt đối tận tầng SQL (Fail-Closed RLS 9/9 DB)** | Quên 1 điều kiện `WHERE OrganizationId = @OrgId` trong 1 SP duy nhất là đủ gây thảm họa lộ dữ liệu giữa các công ty; kết nối tái sử dụng trong SQL Connection Pool có thể bị nhiễm ngữ cảnh cũ (pool bleed). | Áp dụng SQL Row-Level Security với cả `FILTER PREDICATE` lẫn `BLOCK PREDICATE` trên toàn bộ **9/9 DB tenant**; `TenantSessionContextHelper` gọi `sys.sp_set_session_context` reset cả `OrganizationId` & `IsSystemBypass` trên mọi kết nối mở; `TenantContextMiddleware` khóa chặt `STAFF` theo claim `org_id` trong JWT chống giả mạo header. | `SQL/Table/24_V12_FailClosed_Rls_AllDbs.sql`, `SQL/Table/31_V17...sql`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Tenancy/TenantSessionContextHelper.cs`, `TenantContext.cs`. |
| **`CASE-20`** | **Chống SQL Injection tuyệt đối bằng kiến trúc 100% Stored Procedures (Zero Inline T-SQL)** | Hệ thống ERP có hàng trăm bộ lọc động phức tạp; nối chuỗi SQL dễ mở cửa cho SQL Injection và khó kiểm soát kế hoạch thực thi. | Đóng gói toàn bộ `374` thao tác CSDL thành Stored Procedure + Table-Valued Parameter (`CommandType.StoredProcedure`), cưỡng chế tự động qua cổng kiểm chứng tĩnh `scripts/verify-project.ps1` (`0` vi phạm). | `SQL/Func/*.sql`, `scripts/verify-project.ps1`. |
| **`CASE-21`** | **Bảo mật Định danh & Phân quyền Doanh nghiệp (Token Rotation, MFA AES-256-GCM, PBAC Explicit Deny & Privilege Ceiling)** | Trộm Refresh Token, lộ bí mật TOTP dạng chữ rõ trong DB, nhân viên tự nâng quyền cho mình hoặc sửa/xóa log kiểm toán là những lỗ hổng chí mạng của ERP. | `iam.usp_Auth_RotateRefreshToken` phát hiện tái sử dụng token và thu hồi toàn bộ phiên ngay lập tức; `EnvelopeSecretProtector` mã hóa MFA bằng **AES-256-GCM** (`ENCv2:{kid}:...`) hỗ trợ xoay khóa & Fail-Closed Production; `PermissionEvaluator` áp dụng `Default Deny`, `DENY > ALLOW`, `perm_ver`, `Privilege Ceiling`, DataScope theo kho/chi nhánh; trigger bất biến `iam.TR_IAM_AuthAuditLogs_Immutable` chặn sửa/xóa log. | `SQL/Table/08_V6_Iam_Security_Hardening.sql`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/EnvelopeSecretProtector.cs`, `PermissionAuthorization.cs`, `API/IDENTITY_SERVICE/.../AuthService.cs`. |
| **`CASE-22`** | **Nền tảng SaaS Composable Đa ngành & Quản trị Vòng đời Bản quyền (License, Feature Gating & Multi-Theme)** | Cùng 1 mã nguồn nhưng phải phục vụ 9 ngành dọc với thuật ngữ khác nhau, tách biệt cửa hàng độc lập (`ISOLATED`) vs chuỗi (`ECOSYSTEM_SSO`), mở/khóa tính năng theo gói cước và chuyển chế độ hết hạn mượt mà. | `LicenseGuardMiddleware` + `[RequireFeature]` + `LicenseLifecycleHostedService` (`TRIAL → ACTIVE → GRACE_PERIOD → READ_ONLY → LOCKED`); `Multi-Theme Engine` tách `ThemeCode` khỏi `IndustryCode`; `HeadlessStorefrontApiKeyMiddleware`; `Terminology CMS` 3 tầng và `AdminUxMode = LITE_CATALOG`. | `API/INFRASTRUCTURE/ERP.BuildingBlocks/Tenancy/LicenseGuardMiddleware.cs`, `HeadlessStorefrontApiKeyMiddleware.cs`, `API/PLATFORM_SERVICE/.../LicenseLifecycleHostedService.cs`, `WEB/src/context/TerminologyContext.jsx`, `WEB/src/components/StorefrontLayout.jsx`. |

### 10.6 Nhóm 6 — Kiểm soát In ấn Doanh nghiệp & Hiệu năng / Tìm kiếm (2 Cases)

| Mã | Bài toán ERP kinh điển | Tại sao bài toán này khó? | Cách ERP ELITE giải quyết (`IMPLEMENTED`) | Bằng chứng mã nguồn xác minh |
| :---: | :--- | :--- | :--- | :--- |
| **`CASE-23`** | **Kiểm soát In ấn Chống gian lận Chứng từ & Trình thiết kế Mẫu in Động** | Nhân viên in lặp phiếu xuất kho / hóa đơn nhiều lần để gian lận hàng hoặc sửa mẫu in theo đặc thù từng chi nhánh mà phải sửa code deploy lại. | Dịch vụ chuyên biệt `PrintService (:5109)` quản lý phiên bản mẫu in, định tuyến theo chi nhánh/máy in/user (kể cả ZPL/BarTender), giới hạn số bản in + quy trình phê duyệt in lại (`prt.usp_PrintJob_ReserveAndEvaluate`/`DecideReprint`), mã xác thực chống giả và trình thiết kế kéo thả trực quan. | `API/PRINT_SERVICE/PrintService/`, `SQL/Table/20_V11...sql`, `22_V11_1...sql`, `SQL/Func/10_Print.sql`, `WEB/src/modules/print/pages/PrintCenterPage.jsx`, `TemplateVisualDesigner.jsx`. |
| **`CASE-24`** | **Hiệu năng Truy vấn, Tìm kiếm tiếng Việt & Hybrid Cache L1+L2 Phân tán** | Danh sách đơn hàng lớn chậm dần khi dùng `OFFSET/FETCH`; tìm kiếm tiếng Việt không dấu gặp khó khăn; đọc lặp cấu hình/quyền/license gây bão truy vấn N+1 giữa các microservice. | Keyset Pagination index (`IX_ord_SalesOrders_Keyset`), covering/filtered indexes, Multi-ResultSet SP (`QueryMultipleAsync`), chuẩn hóa tiếng Việt (`cat.fn_NormalizeVietnamese`) + tùy chọn Meilisearch; `HybridCacheService` kết hợp L1 `IMemoryCache` + L2 `StackExchange.Redis` TLS có circuit breaker 15s và Lua atomic. | `SQL/Indexing/index.sql`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Caching/HybridCacheService.cs`, `ErpDistributedCacheExtensions.cs`, `API/PRODUCT_SERVICE/.../MeilisearchSyncService.cs`. |

### 10.7 Nhóm 7 — Tự động hóa Kiểm thử & Bảo vệ An toàn Môi trường (1 Case)

| Mã | Bài toán ERP kinh điển | Tại sao bài toán này khó? | Cách ERP ELITE giải quyết (`IMPLEMENTED`) | Bằng chứng mã nguồn xác minh |
| :---: | :--- | :--- | :--- | :--- |
| **`CASE-25`** | **Nền tảng QA Độc lập Tự động có Cơ chế Bảo vệ DB Fail-Closed (`EnvironmentGuard`)** | Chạy test tự động, test tải hoặc security probe rất dễ vô tình ghi rác hoặc phá dữ liệu môi trường thật nếu không có tường lửa kiểm soát mục tiêu. | Xây dựng `Autonomous QA Platform v3.0` (`QA/`, `ERP.QA.Api :5200`) với 9 allowlisted runner adapters (`XunitDotnet`, `HttpApiProbe`, `FinancialOracle`, `SqlReadOnlyAssertion`, `PlaywrightE2e`, `BusinessScenario`, `SecurityProbe`, `K6Performance`, `AiTesterAgent`) và `EnvironmentGuard` fail-closed trả HTTP `403 ERR_ENV_GUARD_BLOCKED` khi bị chỉ vào DB được bảo vệ. | `QA/src/ERP.QA.Core/Security/QaSecurityPolicies.cs`, `QA/tests/ERP.QA.PlatformTests/`, `API/TESTS/ERP.UnitTests/` (`359/359` pass). |

---

## 11. Diagrams & Architecture Maps

### 11.1 Bản đồ Năng lực ERP ELITE V17.1: Đã giải quyết vs Còn khoảng trống

```mermaid
flowchart TB
    subgraph SOLVED["DA GIAI QUYET TRIET DE - 25 CASES (IMPLEMENTED)"]
        S1["Dong thoi & Chong Ban Am<br/>UPDLOCK/HOLDLOCK · Lock Ordering<br/>RowVersion · 6-Layer Anti-Abuse"]
        S2["Giao dich Phan tan<br/>Saga + Compensation · Idempotency<br/>Outbox/Inbox + DLQ · Resilient HTTP"]
        S3["Ke toan & Gia von Loi<br/>Double-Entry GL · Period Lock<br/>VAS 14 · FIFO/FEFO/MWAC/IMEI · Blind Count"]
        S4["Kho van & Da nganh<br/>Multi-UoM Repricing · WMS/FEFO/RMA<br/>Partial Ship/Refund · Formula/Gold · F&B BOM/KDS"]
        S5["SaaS & Bao mat Chieu sau<br/>Fail-Closed RLS 9/9 DB · Zero Inline SQL<br/>JWT Rotation · MFA AES-256-GCM · Print Gov"]
    end

    subgraph PARTIAL["MOI LAM MOT PHAN / STUB / CON LOI S2 - 16 GAPS"]
        P1["Lien ket & Dong bo<br/>3 Event bu tru bi bo sot · Chua AMQP Consumer<br/>Landed Cost & Purchase Return dut mach"]
        P2["Nghiep vu & UI chua kin<br/>VAS thieu CashFlow/Closing · Workflow chua gan PO<br/>Handheld Sync gia lap · Showcase/FREESHIP S2"]
        P3["Doi tac & Ha tang VN<br/>VNPay/3PL/HDDT moi Stub · K8s/Backup chua full<br/>Live E2E/k6 dang BLOCKED · Docs Drift V6-V17"]
    end

    subgraph MISSING["HOAN TOAN CHUA CO - 14 GAPS (NOT_IMPLEMENTED)"]
        M1["Enterprise Supply Chain & Finance<br/>3-Way Matching · Credit Limit/Aging/Dunning<br/>Multi-Currency/FX · Fixed Assets · Cost Center"]
        M2["Enterprise Modules Mo rong<br/>Manufacturing MRP/WIP · HRM Payroll/Tax<br/>Standard Costing · Bank Reconcile & Consolidation"]
        M3["Enterprise Scale & Resilience<br/>Saga Crash Recovery · Distributed Lock<br/>OpenTelemetry Tracing · Partitioning/GDPR · Chaos"]
    end

    SOLVED -->|"Hoan thien 16 diem dut gay<br/>(Go-Live Thuong mai)"| PARTIAL
    PARTIAL -->|"Xay moi 14 nang luc Enterprise<br/>(Phan khuc Tap doan)"| MISSING
```

### 11.2 Điểm Đứt gãy Thực tế trên Luồng Giao dịch Phân tán (Minh họa `GAP-P01`, `GAP-P06`, `GAP-N01`)

```mermaid
sequenceDiagram
    autonumber
    participant Client as Web / POS Client
    participant Ord as OrderService (:5103)
    participant Inv as InventoryService (:5165)
    participant Pur as PurchaseService (:5104)
    participant Acc as AccountingService (:5108)

    Note over Ord,Inv: CASE-05 (IMPLEMENTED) vs GAP-N01 & GAP-P01
    Client->>Ord: POST /api/orders (IdempotencyKey)
    Ord->>Inv: Loop HTTP /reserve (chua dung reserve-bulk: GAP-P02)
    alt OrderService sap truoc khi commit SQL
        Note over Inv: GAP-N01: Khong co Orphan Reservation Sweeper!
    end
    Ord->>Ord: Commit ord.usp_Order_Create + msg.OutboxMessages
    Ord-->>Inv: OutboxRelayWorker (HTTP Polling 15s)
    Note over Ord: GAP-P01: 3 event InventoryReleaseRetry /<br/>SagaRestockFailed / PosAutoIssueFailed bi bo sot

    Note over Pur,Acc: GAP-P06 (DEF-V17-014): Dut gay P2P
    Client->>Pur: POST /api/purchaseorders/returns & landed-costs
    Pur->>Pur: Luu pur.PurchaseReturns / pur.LandedCostAllocations
    Pur--xInv: KHONG goi xuat tra kho / cap nhat InventoryCostLayers
    Pur--xAcc: KHONG goi hach toan giam 156/331/1331
```

---

## 12. Business Rules & Gap Inventory — 30 Vấn đề Chưa giải quyết Triệt để hoặc Chưa có

Tổng số vấn đề dự án **chưa giải quyết xong hoặc chưa có** tính đến mốc V17.1 là chính xác **30 vấn đề**, được tách bạch thành **16 vấn đề làm dở / stub / còn lỗi kết nối (`GAP-P01` → `GAP-P16`)** và **14 bài toán ERP kinh điển hoàn toàn chưa có (`GAP-N01` → `GAP-N14`)**.

### 12.1 Nhóm B1 — 16 Vấn đề Mới làm Một phần, Mô phỏng hoặc Còn Lỗi Kết nối (`PARTIAL` / `STUB` / `OPEN_DEFECT`)

| Mã | Vấn đề tồn đọng | Trạng thái | Mức ưu tiên | Hiện trạng cụ thể & Bằng chứng mã nguồn | Ảnh hưởng nghiệp vụ / kỹ thuật |
| :---: | :--- | :---: | :---: | :--- | :--- |
| **`GAP-P01`** | **Outbox Relay bỏ sót 3 sự kiện bù trừ & Chưa có AMQP Broker Consumer thật** | `PARTIAL` | **Critical** | `OrderAppService` & `PaymentAppService` ghi 3 sự kiện `InventoryReleaseRetry`, `SagaRestockFailed`, `PosAutoIssueFailed` nhưng `OutboxRelayWorker` (`OrderBackgroundWorkers.cs` L135–300) không có nhánh xử lý; `RabbitMqEventPublisher` mới gọi HTTP Management API, chưa có AMQP Consumer (`RabbitMQ.Client`/MassTransit); `ProductService` chưa có Outbox Worker đồng bộ Catalog sang Inventory/Meilisearch. | Khi lỗi bù trừ xảy ra ở chế độ không dùng RabbitMQ, sự kiện bị đánh dấu `Processed` mà không thực sự bù trừ, dẫn tới kẹt kho/lệch đơn; khó mở rộng fan-out đa node. |
| **`GAP-P02`** | **Chưa dùng `inv.usp_Reserve_Bulk` trong luồng đặt hàng & Chưa chọn đích danh `LotNumber` khi giao** | `PARTIAL` | **High** | `inv.usp_Reserve_Bulk` đã xây ở V17 nhưng `OrderAppService.CreateAsync`/`ConfirmAsync` vẫn gọi HTTP `/reserve` từng dòng; `ShipAsync` chưa cho chọn đích danh `LotNumber` trên từng dòng giao hàng. | Tăng độ trễ và nguy cơ lỗi nửa chừng với giỏ hàng nhiều dòng; khó đáp ứng khách hàng B2B yêu cầu xuất đúng số lô chỉ định. |
| **`GAP-P03`** | **`inv.usp_QuickStockIn` không ghi vào bảng lớp giá vốn (`inv.InventoryCostLayers`)** | `PARTIAL` | **High** | `SQL/Func/17_V17_SaaS_Themes_Promotions_Procedures.sql` (`inv.usp_QuickStockIn`) chỉ cập nhật `AvgCost` trên `InventoryBalances` mà không tạo bản ghi `inv.InventoryCostLayers`. | Tenant sử dụng phương pháp giá vốn FIFO/FEFO sẽ bị thiếu lớp giá vốn khi dùng tính năng Nhập nhanh 1 bước. |
| **`GAP-P04`** | **Kế toán VAS TT200/TT133 mới dừng ở 17 tài khoản lõi & Thiếu Báo cáo/Khóa sổ nâng cao** | `PARTIAL` | **High** | `acc.ChartOfAccounts` mới có 17 TK lõi; thiếu **Báo cáo Lưu chuyển tiền tệ (Cash Flow)**, **Bút toán kết chuyển cuối kỳ tự động** (`5xx/6xx/7xx/8xx → 911 → 421`), quy trình **Bút toán đảo / Void**, thực thể **Năm tài chính (`FiscalYear`)**, **Trigger bất biến** cho `acc.JournalEntries`/`inv.InventoryTxns`, và `CK_JournalLines_NonNeg` chưa chặn 1 dòng vừa `Debit > 0` vừa `Credit > 0`. | Chưa thể thay thế hoàn toàn phần mềm kế toán thuế chuyên sâu cho doanh nghiệp áp dụng đầy đủ TT200/TT133. |
| **`GAP-P05`** | **Hóa đơn điện tử Việt Nam (NĐ 123/TT78) mới dừng ở xuất XML xem trước** | `STUB` | **Critical** | `VietnamEInvoiceXmlBuilder.BuildNd123Xml` (`PartnerConnectorContracts.cs`, `POST /api/integrations/einvoice/preview-xml`) chỉ xuất XML thô chưa ký số; chưa có XMLDSig (USB Token/HSM), chưa kết nối MISA/VNPT/Viettel/CQT, chưa có mã `MCCQT` và hóa đơn điều chỉnh/thay thế/hủy. | Bắt buộc phải hoàn thiện trước khi triển khai thương mại chính thức cho doanh nghiệp Việt Nam theo quy định thuế. |
| **`GAP-P06`** | **Phân bổ Chi phí mua hàng (`Landed Cost`) & Trả hàng NCC (`Purchase Return`) đứt mạch liên service (`DEF-V17-014`)** | `OPEN_DEFECT` | **High** | `pur.usp_LandedCost_Allocate` chỉ ghi log `pur.LandedCostAllocations` mà không cập nhật ngược `inv.InventoryCostLayers`/`AvgCost` hay GL; `pur.usp_PurchaseReturn_Create` không kiểm tra `SupplierId` theo `OrganizationId`, không trừ tồn kho `InventoryService`, không hạch toán giảm `156/331/1331`, và `UPDATE TOP (1) pur.SupplierDebts` thiếu `ORDER BY` + rơi phần dư. | Gây sai lệch giữa Sổ mua hàng, Tồn kho và Sổ cái khi doanh nghiệp có trả hàng nhà cung cấp hoặc chi phí vận chuyển/nhập khẩu. |
| **`GAP-P07`** | **Cổng Thanh toán (VNPay/MoMo/VietQR) & Vận chuyển 3PL (GHN/GHTK/VTP) chưa nối Live/Sandbox** | `STUB` | **High** | `VnPayConnector` mới có unit test, chưa gắn vào `PaymentsController`/`PaymentAppService`; chưa có connector MoMo/VietQR auto-reconcile; `VietnamShippingRateCalculator` mới là công thức ước tính hardcode nội bộ, chưa tạo vận đơn hay nhận webhook giao vận 3PL thật. | Chưa thu tiền tự động và đồng bộ trạng thái vận đơn thật cho kênh thương mại điện tử. |
| **`GAP-P08`** | **Approval Workflow Engine chạy độc lập, chưa móc vào chứng từ & thiếu kiểm tra Role duyệt** | `PARTIAL` | **High** | `PlatformService` có `wf.ApprovalRequests` 2 cấp nhưng PO/Kho/Đơn hàng chưa tự kích hoạt khi vượt `ThresholdAmount`, không khóa trạng thái chứng từ khi đang `PENDING`, không callback sau khi duyệt, và `wf.usp_Approval_Decide` chưa đối chiếu `Level1Role`/`Level2Role` với role trong JWT. | Kiểm soát nội bộ theo hạn mức phê duyệt chưa thực sự có hiệu lực ràng buộc trên quy trình nghiệp vụ. |
| **`GAP-P09`** | **HRM Lite còn lỗi phân quyền/UI & Vi phạm kiến trúc 4 tầng ở 2 Controller (`DEF-V17-014`)** | `OPEN_DEFECT` | **Medium** | `StaffShiftsAttendancePage.jsx` (L43) gán nhầm `adminUser.userId` khi xếp ca cho nhân viên khác; `GET /api/hrm/attendance` dùng `staff.only` lộ chấm công & IP đồng nghiệp; `HrmShiftsController` & `PurchaseV17Controller` gọi thẳng Repository bỏ qua lớp `Service`. | Lộ dữ liệu cá nhân nội bộ giữa nhân viên và giảm khả năng kiểm thử/bảo trì ở tầng ứng dụng. |
| **`GAP-P10`** | **Handheld PWA Offline Sync giả lập & 2 tab `CustomerPortalPage` chưa nối API thật** | `PARTIAL` | **High** | `HandheldScannerPage.jsx` (L120–148) bấm *"Đồng bộ ngay"* chỉ gọi `GET` read-only rồi đánh dấu toàn bộ queue `synced: true` mà không gửi `POST` kiểm kê; `CustomerPortalPage.jsx` lưu Sổ địa chỉ in-memory (F5 mất) và tab Bảo hành không gọi `SerialItems`. | Nhân viên kho dùng máy quét cầm tay tưởng đã đồng bộ dữ liệu nhưng thực tế không ghi vào DB; trải nghiệm khách hàng bị hụt ở sổ địa chỉ & tra cứu bảo hành IMEI. |
| **`GAP-P11`** | **Frontend Storefront/Showcase/Cart/Header còn lỗi S2 (`DEF-V17-013`) & Hằng số Mock Fallback** | `OPEN_DEFECT` | **Medium** | `StorefrontLayout.jsx` chưa ẩn nút Giỏ hàng khi `SHOWCASE_CATALOG`; `App.jsx` chưa đồng bộ `storefrontMode`; `CartPage.jsx` bỏ qua `shippingDiscount` nên mã `FREESHIP` hiện `0₫`; thiếu UI Draft/Publish layout; `Header.jsx` `Ctrl+K` thiếu gating feature/UX-mode/F&B; `ReturnRefund.jsx` rơi về `SEED_ORDERS` ngay cả khi API trả mảng rỗng; 7 trang Admin còn `FALLBACK_*` khi API lỗi; autocomplete thanh tìm kiếm lọc từ seed cục bộ. | Gây nhầm lẫn dữ liệu giả khi API sự cố hoặc chưa có đơn hàng, và thiếu nhất quán UX ở chế độ Showcase/Lite. |
| **`GAP-P12`** | **HybridCache thiếu Redis Pub/Sub Backplane & Rate Limiter chưa phân tán theo Tenant** | `PARTIAL` | **Medium** | `HybridCacheService` chưa có Redis Pub/Sub backplane để xóa tức thời L1 cache giữa nhiều replica (chấp nhận cửa sổ stale tối đa 30s); `ApiGateway` dùng `PartitionedRateLimiter` in-memory theo IP+Route thay vì phân tán qua Redis theo `OrganizationId` và hạn mức gói SaaS. | Khi chạy nhiều replica, có cửa sổ trễ 30s cho cache quyền/cấu hình và 1 tenant lớn có thể tiêu thụ băng thông ảnh hưởng tenant khác (noisy neighbor). |
| **`GAP-P13`** | **Database thiếu Least-Privilege DB Accounts, Versioned Migration Governance & Còn Legacy Drift** | `PARTIAL` | **Medium** | Chưa tách SQL Login/User riêng quyền tối thiểu cho từng DB (9/9 DB); thiếu bảng lịch sử phiên bản migration thống nhất; còn `sysdiagrams`/legacy SP chưa dọn; `inv.Organizations` không tự đồng bộ khi tạo tenant mới; `cat.usp_Product_GetAll` dùng `LIKE N'%...%'` + 3 `OUTER APPLY` gây scan khi tắt Meilisearch. | Gia tăng bán kính ảnh hưởng nếu lộ credential DB và rủi ro lệch schema khi nâng cấp nhiều môi trường. |
| **`GAP-P14`** | **Hạ tầng Kubernetes, TLS & Backup PITR mới ở dạng khung khởi tạo (`DEF-V17-015`)** | `OPEN_DEFECT` | **High** | `infra/k8s/erp-elite-cluster.yaml` thiếu `kind: Service`, `spec.tls`, 10 microservice lõi và Secret refs; `scripts/backup-sql-pitr.ps1` dùng đường dẫn tương đối và bật `COMPRESSION` sẽ lỗi trên SQL Server Express (vốn giới hạn 10GB & `SIMPLE` recovery model). | Chưa thể triển khai Production Kubernetes + sao lưu khôi phục tại thời điểm (PITR) ngay từ manifest hiện có. |
| **`GAP-P15`** | **Kiểm thử Live Full-Stack E2E, Load k6 & CI/CD Security Scan chưa chạy định kỳ (`COND-04`)** | `PARTIAL` | **High** | Script Playwright (`erp-v17-themes-showcase-blindcount`) và k6 (`k6-erp-enterprise-suite.js` 6 mode) đã biên soạn nhưng bị `BLOCKED` do thiếu cụm runtime + Docker/k6/Chromium trên máy trạm; `SqlQaStoredProcedureClient` mới bọc 2/7 SP của `Shop_QaDb`; CI chưa tích hợp đủ QA Platform Tests, Frontend Tests & SAST/Secret Scan (`IMP-FWK-004`, `IMP-FWK-006`). | Thiếu bằng chứng hiệu năng chịu tải thực tế (50–100 VU) và kiểm thử E2E hồi quy tự động trước khi Go-Live. |
| **`GAP-P16`** | **Lệch phiên bản Tài liệu Hệ thống (Documentation Drift V5/V6/V10 vs V17.1)** | `PARTIAL` | **Medium** | `ERP_ELITE_SYSTEM_DOSSIER.md` (V6.2), `PROJECT_DOCUMENTATION.md` (V6.0), `NEXT_PHASE_EXECUTION_BLUEPRINT.md` (V5.1) và `ERP_ELITE_USER_MANUAL_V10_1.md` (V10.1) chưa phản ánh các năng lực V11–V17 (Print, F&B Floor/KDS, Multi-Theme, VAS BalanceSheet/Cashbook/Periods, POS Shifts, RMA/Assembly, HRM Lite, Quarantine/Promotions). | Gây hiểu nhầm năng lực hệ thống khi bàn giao, đào tạo hoặc kiểm toán kiến trúc. |

### 12.2 Nhóm B2 — 14 Bài toán ERP Kinh điển HOÀN TOÀN CHƯA CÓ (`NOT_IMPLEMENTED`)

| Mã | Bài toán ERP kinh điển chưa có | Phân hệ | Mức ưu tiên theo phân khúc | Mô tả khoảng trống cụ thể (xác minh không tồn tại trong code/SQL) |
| :---: | :--- | :--- | :---: | :--- |
| **`GAP-N01`** | **Saga State Machine bền vững & Orphan Reservation Sweeper (Crash Recovery)** | Distributed / Inventory | **Critical** (Production Scale) | Không có bảng `SagaInstances` lưu tiến trình Saga và không có Worker bên `InventoryService` tự động quét nhả các reservation mồ côi nếu `OrderService` bị kill/crash giữa vòng lặp `/reserve` trước khi commit `ord.SalesOrders`. |
| **`GAP-N02`** | **Đối chiếu 3 chiều Mua hàng (3-Way Matching: PO − GRN − Vendor Invoice / AP Bill)** | Purchase / AP | **High** (Mid-Market / Enterprise) | Chưa có thực thể Hóa đơn mua hàng (`VendorInvoices`), không có quy tắc kiểm tra dung sai số lượng/đơn giá 3 chiều trước khi ghi nhận nợ phải trả nhà cung cấp (hiện `SupplierDebts` phát sinh thẳng từ nhận hàng PO). |
| **`GAP-N03`** | **Cưỡng chế Hạn mức Tín dụng, Báo cáo Tuổi nợ (AR/AP Aging) & Dunning** | CRM / Finance | **High** (B2B / Phân phối) | `CreditLimit` mới chỉ là cột lưu trữ trên `crm.Customers`/`pur.Suppliers`, không kiểm tra/chặn khi tạo đơn hàng hay PO; chưa có báo cáo tuổi nợ (`0–30 / 31–60 / 61–90 / >90 ngày`) và quy trình nhắc nợ/tự động khóa bán nợ quá hạn. |
| **`GAP-N04`** | **Đa tiền tệ & Đánh giá lại Chênh lệch Tỷ giá (Multi-Currency & FX Revaluation)** | Accounting / Sales / Purchase | **High** (Xuất nhập khẩu / FDI) | Mới có cột thụ động `CurrencyCode='VND'` và `ExchangeRate=1`; chưa có bảng tỷ giá theo ngày, không hạch toán song song nguyên tệ/quy đổi trên `acc.JournalLines`, chưa tính lãi/lỗ tỷ giá đã thực hiện và đánh giá lại cuối kỳ (TK `413/515/635`). |
| **`GAP-N05`** | **Quản trị Tài sản Cố định & Khấu hao Tự động (Fixed Assets & Depreciation)** | Accounting / Assets | **Medium** (Enterprise) | Hoàn toàn chưa có quản lý thẻ TSCĐ, ghi tăng/giảm, khấu hao đường thẳng/số dư giảm dần hàng tháng, thanh lý TSCĐ và cặp tài khoản `211/214`. |
| **`GAP-N06`** | **Sản xuất Công nghiệp (Manufacturing: MRP, Work Order, Routing, WIP TK 154 & Scrap)** | Manufacturing | **Medium** (Doanh nghiệp Sản xuất) | Mới có F&B Recipe/BOM & Assembly nhẹ (`inv.ProductionBatches` tạo bảng nhưng 0 SP dùng); chưa có MRP hoạch định nhu cầu NVL, lệnh sản xuất đa công đoạn, Work Center/Routing, tính giá thành sản phẩm dở dang (`154`) và phế liệu (Scrap). |
| **`GAP-N07`** | **Nhân sự & Tính lương Toàn diện (HRM Core, Leave/OT, Payroll, BHXH & Thuế TNCN)** | HRM / Payroll | **Medium** (Doanh nghiệp >50 NV) | Mới dừng ở chấm công/xếp ca cơ bản; chưa có hồ sơ nhân sự, hợp đồng lao động, nghỉ phép, tăng ca, động cơ tính lương (Payroll Engine), trích BHXH/BHYT/BHTN, thuế TNCN, phiếu lương và hạch toán lương GL (`334/338`). |
| **`GAP-N08`** | **Giá thành Chuẩn & Phân tích Chênh lệch (Standard Costing & PPV)** | Costing | **Low → Medium** (Sản xuất / Chuỗi lớn) | Chưa hỗ trợ định giá theo chi phí chuẩn (Standard Costing) và hạch toán phân tích chênh lệch giá mua (`Purchase Price Variance`) / chênh lệch định mức. |
| **`GAP-N09`** | **Kế toán Quản trị Đa chiều (Cost Center / Profit Center / Project) & Quản trị Ngân sách (Budgeting)** | Finance / Controlling | **Medium** (Enterprise) | `acc.JournalLines` chưa có chiều phân tích phòng ban/trung tâm chi phí/dự án; chưa có lập ngân sách và cảnh báo/chặn chi vượt ngân sách (`Budget vs Actual`). |
| **`GAP-N10`** | **Quản trị Vòng đời Dữ liệu lớn (Table Partitioning, Archiving) & Tuân thủ Dữ liệu cá nhân (NĐ 13 / GDPR)** | Data Governance / Legal | **High** (Vận hành >2 năm / SaaS lớn) | Chưa có SQL Table Partitioning, chính sách lưu trữ/nén dữ liệu lịch sử cho bảng tăng trưởng nhanh (`InventoryTxns`, `JournalEntries`, `OutboxMessages`, `AuditLogs`), và chưa có công cụ xuất/ẩn danh PII theo NĐ 13/2023/NĐ-CP & GDPR. |
| **`GAP-N11`** | **Quan sát Phân tán Chuẩn Công nghiệp (OpenTelemetry Tracing, Prometheus Histogram & SLO Alerting)** | Observability / SRE | **High** (Production Microservices) | Mới có `X-Correlation-Id` và 4 counter `/metrics` cơ bản; chưa có OpenTelemetry SDK, W3C `traceparent`, xuất trace sang Jaeger/Tempo, Prometheus histogram p95/p99 theo từng endpoint và hệ thống cảnh báo SLO. |
| **`GAP-N12`** | **Khóa Phân tán Redis (Distributed Locking) & Lập lịch Tác vụ Nền Chống Chạy Đúp** | Platform / Scalability | **High** (Multi-Replica Scale-Out) | Chưa có Redis Distributed Lock (`LockTakeAsync`/RedLock) hay Quartz/Hangfire leader election; khi scale ngang ≥2 replica mỗi service, các `BackgroundService` (`OutboxRelayWorker`, `OrderExpirationWorker`, `LicenseLifecycleHostedService`) sẽ cạnh tranh/chạy trùng cùng thời điểm. |
| **`GAP-N13`** | **Kiểm thử Hỗn loạn & Diễn tập Thảm họa (Chaos Engineering / Toxiproxy & DR Failover Drill)** | SRE / QA | **Medium** (High Availability) | Chưa có kịch bản tiêm lỗi mạng/độ trễ giữa microservice (Toxiproxy — `LIM-05`) và chưa có quy trình diễn tập khôi phục thảm họa (DR) đo thực tế RPO/RTO. |
| **`GAP-N14`** | **Đối soát Sao kê Ngân hàng Tự động & Hợp nhất Liên công ty (Bank Auto-Reconcile & Intercompany Consolidation)** | Treasury / Conglomerate | **Low → Medium** (Tập đoàn đa pháp nhân) | Chưa có nhập/API sao kê ngân hàng tự khớp sổ phụ `112`, và chưa có loại trừ giao dịch nội bộ / lập báo cáo tài chính hợp nhất đa pháp nhân. |

---

## 13. Risks & Constraints

| Mã rủi ro | Mô tả rủi ro nếu bỏ qua các Gap trọng yếu | Mức độ | Gap liên quan | Biện pháp giảm thiểu |
| :---: | :--- | :---: | :---: | :--- |
| **`RSK-01`** | **Rò rỉ tồn kho "mồ côi" hoặc lỗi bù trừ bị nuốt im lặng**: Crash giữa vòng reserve hoặc 3 sự kiện bù trừ bị bỏ qua trong `OutboxRelayWorker` làm tồn khả dụng bị giảm giả theo thời gian. | **High** | `GAP-P01`, `GAP-N01` | Bổ sung ngay handler cho 3 event bị thiếu + chuyển sang `inv.usp_Reserve_Bulk` + thêm TTL cho reservation chưa gắn `OrderId`. |
| **`RSK-02`** | **Lệch Sổ cái ↔ Tồn kho ↔ Công nợ NCC** ở luồng Mua hàng nâng cao và Nhập nhanh. | **High** | `GAP-P03`, `GAP-P06` | Nối sự kiện `PurchaseReturn` và `LandedCost` sang Inventory & Accounting; sửa `usp_QuickStockIn` ghi đủ `InventoryCostLayers`. |
| **`RSK-03`** | **Cản trở pháp lý & thương mại tại Việt Nam**: Thiếu ký số HĐĐT NĐ 123 và đối soát thanh toán thật khiến khách hàng không thể vận hành độc lập mà không dùng phần mềm thứ hai. | **Critical** | `GAP-P05`, `GAP-P07` | Tích hợp ít nhất 1 nhà cung cấp HĐĐT (MISA meInvoice/VNPT/Viettel) và 1 cổng thanh toán (VNPay/VietQR) qua Sandbox trước Go-Live. |
| **`RSK-04`** | **Chạy đúp Background Worker khi scale ngang đa replica** trên Kubernetes. | **High** | `GAP-N12`, `GAP-P12`, `GAP-P14` | Thêm Redis Distributed Lock cho các `BackgroundService`, Redis Pub/Sub cho L1 cache và hoàn thiện K8s manifests + TLS. |
| **`RSK-05`** | **Ảo giác đồng bộ ở Handheld PWA & Dữ liệu giả trên UI Admin khi API lỗi**. | **Medium** | `GAP-P10`, `GAP-P11` | Thay `GET` giả lập ở `HandheldScannerPage.jsx` bằng API `POST` thật; chặn rơi về `SEED_ORDERS` khi API trả 200 OK mảng rỗng. |

---

## 14. Acceptance Criteria — Tiêu chí Đóng Khoảng trống theo Cấp độ Trưởng thành

| Cấp độ trưởng thành | Nhóm mục tiêu phải đóng | Tiêu chí nghiệm thu đo lường được |
| :--- | :--- | :--- |
| **Level A — Production-Ready Retail / F&B / Multi-Tenant SaaS (V17.2 → V18.0)** | Đóng toàn bộ **12/16** Gap nhóm `PARTIAL` trọng yếu (`GAP-P01`..`P03`, `P05`..`P11`, `P14`..`P15`) + **`GAP-N01`**, **`GAP-N11`**, **`GAP-N12`** | 1. `0` lỗi S0/S1/S2 mở trong báo cáo QA.<br/>2. Chạy sống 100% Playwright E2E + k6 50–100 VU (`0` oversell, p95 < 500ms).<br/>3. Xuất được 1 hóa đơn điện tử NĐ 123 có chữ ký số sandbox + 1 giao dịch VNPay/VietQR thật.<br/>4. Tắt đột ngột `OrderService` giữa lúc reserve → Sweeper tự nhả tồn sau TTL.<br/>5. Chạy 2 replica mỗi service không trùng Outbox/Cron nhờ Distributed Lock. |
| **Level B — Mid-Market Enterprise ERP (V19.0)** | Đóng thêm **`GAP-P04`**, **`GAP-P12`**, **`GAP-P13`**, **`GAP-P16`** + **`GAP-N02`**, **`GAP-N03`**, **`GAP-N04`**, **`GAP-N10`** | 1. Đủ bộ 4 báo cáo tài chính VAS TT200 (gồm Lưu chuyển tiền tệ + Kết chuyển tự động `911`).<br/>2. Chặn tạo đơn vượt `CreditLimit` + báo cáo tuổi nợ 4 khung ngày.<br/>3. Đối chiếu 3 chiều PO–GRN–Vendor Invoice tự động giữ thanh toán khi lệch dung sai.<br/>4. Hạch toán đa tiền tệ & đánh giá lại chênh lệch tỷ giá TK `413/515/635`.<br/>5. Least-Privilege SQL User trên 9/9 DB + quy trình ẩn danh hóa PII NĐ 13. |
| **Level C — Full-Suite Conglomerate ERP (V20.0+)** | Đóng nốt **`GAP-N05`**, **`GAP-N06`**, **`GAP-N07`**, **`GAP-N08`**, **`GAP-N09`**, **`GAP-N13`**, **`GAP-N14`** | Hoàn thiện TSCĐ & Khấu hao, Sản xuất MRP/WIP `154`, HRM/Payroll chuẩn VN, Cost Center/Budgeting, Bank Auto-Reconcile, Hợp nhất liên công ty và diễn tập Chaos/DR định kỳ. |

---

## 15. Recommendations — Lộ trình Khắc phục 4 Giai đoạn (Prioritized Roadmap)

```mermaid
flowchart LR
    P0["Phase 1: Stabilization (2-3 tuan)<br/>Fix GAP-P01, P02, P03, P06, P08,<br/>P09, P10, P11, N01"]
    P1["Phase 2: VN Go-Live & Ops (4-6 tuan)<br/>Fix GAP-P05, P07, P12, P14, P15,<br/>N11, N12, P16"]
    P2["Phase 3: Mid-Market Core (6-8 tuan)<br/>Fix GAP-P04, P13, N02, N03,<br/>N04, N10"]
    P3["Phase 4: Enterprise Full-Suite (Roadmap dai han)<br/>GAP-N05, N06, N07, N08, N09,<br/>N13, N14"]

    P0 --> P1 --> P2 --> P3
```

### Khuyến nghị Triển khai Ngay (Ưu tiên cao nhất — ROI lớn nhất)
1. **Giai đoạn 1 — Khép kín 100% lỗi kết nối & S2 mở (2–3 tuần)**:
   - Xử lý ngay `GAP-P01` (bổ sung 3 handler bù trừ trong `OutboxRelayWorker`), `GAP-P02` (nối `inv.usp_Reserve_Bulk`), `GAP-P03` (sửa `inv.usp_QuickStockIn` tạo lớp giá vốn), `GAP-N01` (Orphan Reservation Sweeper).
   - Đóng triệt để 2 nhóm lỗi S2 từ `ERP-QAR-V17-002`: `GAP-P06`/`GAP-P09` (`DEF-V17-014` Purchase Return/Landed Cost/HRM), `GAP-P11` (`DEF-V17-013` Showcase/FREESHIP/Mock Fallback) và `GAP-P10` (nối API sync thật cho Handheld PWA & 2 tab CustomerPortal).
   - Gắn `Approval Workflow` (`GAP-P08`) vào PO/Điều chỉnh kho vượt hạn mức và xác thực role duyệt theo JWT.
2. **Giai đoạn 2 — Sẵn sàng Go-Live Thương mại Việt Nam & Scale-Out (4–6 tuần)**:
   - Tích hợp Sandbox/Live cho **HĐĐT NĐ 123** (`GAP-P05`) và **VNPay / VietQR / 3PL** (`GAP-P07`).
   - Hoàn thiện hạ tầng Production: **K8s Service/TLS + Backup PITR** (`GAP-P14`), **OpenTelemetry Tracing** (`GAP-N11`), **Redis Distributed Lock + Pub/Sub L1 Invalidation + Per-Tenant Rate Limit** (`GAP-N12`, `GAP-P12`).
   - Chạy thông suốt **Playwright E2E + k6 100 VU** (`GAP-P15`) và đồng bộ lại toàn bộ tài liệu kiến trúc/User Manual lên mốc V17/V18 (`GAP-P16`).
3. **Giai đoạn 3 — Nâng hạng Mid-Market Enterprise (6–8 tuần)**:
   - Hoàn thiện **VAS TT200 Full** (`GAP-P04`: Cash Flow, Kết chuyển `911`, Void, Trigger bất biến GL), **3-Way Matching** (`GAP-N02`), **Credit Limit + AR/AP Aging + Dunning** (`GAP-N03`), **Multi-Currency/FX** (`GAP-N04`), **Least-Privilege DB Accounts** (`GAP-P13`), và **Partitioning/Archiving/NĐ 13** (`GAP-N10`).
4. **Giai đoạn 4 — Mở rộng Tập đoàn / Đa lĩnh vực theo nhu cầu khách hàng thực tế**:
   - Chỉ đầu tư theo hợp đồng/phân khúc mục tiêu cho **TSCĐ (`GAP-N05`)**, **Sản xuất MRP (`GAP-N06`)**, **Payroll (`GAP-N07`)**, **Standard Costing (`GAP-N08`)**, **Cost Center/Budgeting (`GAP-N09`)**, **Chaos/DR (`GAP-N13`)** và **Bank Auto-Reconcile/Consolidation (`GAP-N14`)**.

---

## 16. References & Appendices

### 16.1 Tài liệu Tham chiếu Nội bộ
- [Chỉ mục Tài liệu Dự án (`docs/README.md`)](README.md)
- [Hồ sơ Kiến trúc & Phân tích Chuyên sâu (V6.2)](ERP_ELITE_SYSTEM_DOSSIER.md)
- [Tổng hợp Kiểm toán Bảo mật & Nghiệp vụ](SYSTEM_SECURITY_BUSINESS_AUDIT.md)
- [Lộ trình Giai đoạn Tiếp theo (Baseline cũ V5.1)](NEXT_PHASE_EXECUTION_BLUEPRINT.md)
- [Kiến trúc & Quản trị Cơ sở Dữ liệu](database/README.md)
- [Phân tích Khoảng trống CSDL](database/assessment/GAP_ANALYSIS.md)
- Báo cáo Tái Nghiệm thu QA Độc lập V17.0 (`ERP-QAR-V17-002`) và nhật ký tiến độ nội bộ dự án (`deploy.manifest.json`).

### 16.2 Phụ lục — Tóm tắt Nhanh bằng Con số (Executive Cheat Sheet)

| Chỉ số | Con số xác minh |
| :--- | :---: |
| **Tổng số bài toán ERP khó kinh điển được đánh giá** | **55** |
| **Đã giải quyết triệt để (`IMPLEMENTED`)** | **25** (`CASE-01` → `CASE-25`) |
| **Tổng số vấn đề chưa giải quyết triệt để hoặc chưa có** | **30** |
| — Trong đó: Mới làm một phần / Mô phỏng / Còn lỗi kết nối (`PARTIAL` / `STUB` / `OPEN_DEFECT`) | **16** (`GAP-P01` → `GAP-P16`) |
| — Trong đó: Hoàn toàn chưa có (`NOT_IMPLEMENTED`) | **14** (`GAP-N01` → `GAP-N14`) |
| **Quy mô mã nguồn đối chiếu (Baseline V17.1)** | `11` Services · `11` DBs · `179` Bảng · `374` SPs (`0` Inline SQL) · `357` Endpoints · `72` Trang Web · `359/359` Unit Tests |
