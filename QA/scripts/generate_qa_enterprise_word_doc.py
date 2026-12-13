# -*- coding: utf-8 -*-
"""
Generator for ERP ELITE V6.2 Comprehensive QA Process, Business Specifications,
Test Cases, Pass/Fail/Blocked Analysis, Bug Register & Evidence Word Document (.docx).
"""
import os
from pathlib import Path
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

WORKSPACE = Path(__file__).resolve().parents[2]
OUT_DOCX = WORKSPACE / "QA" / "docs" / "ERP_ELITE_V6.2_Ho_So_Kiem_Thu_Va_Nghiep_Vu_Toan_Dien.docx"
IMG_DASHBOARD = WORKSPACE / "QA" / "reports" / "qa_dashboard_fullstack_live.png"
IMG_STOREFRONT = WORKSPACE / "QA" / "reports" / "erp_storefront_homepage_live.png"

NAVY = RGBColor(0x0F, 0x25, 0x4A)
BLUE = RGBColor(0x1D, 0x4E, 0xD8)
SLATE = RGBColor(0x33, 0x41, 0x55)
MUTED = RGBColor(0x64, 0x74, 0x8B)
GREEN = RGBColor(0x16, 0x65, 0x34)
RED = RGBColor(0x99, 0x1B, 0x1B)
AMBER = RGBColor(0x92, 0x40, 0x0E)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)

HEX_NAVY = "0F254A"
HEX_BLUE_LIGHT = "EFF6FF"
HEX_ZEBRA = "F8FAFC"
HEX_BORDER = "CBD5E1"
HEX_PASS_BG = "DCFCE7"
HEX_FAIL_BG = "FEE2E2"
HEX_WARN_BG = "FEF3C7"
HEX_INFO_BG = "E0F2FE"


def set_cell_shading(cell, fill_hex):
    shading = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    cell._tc.get_or_add_tcPr().append(shading)


def set_cell_margins(cell, top=80, bottom=80, left=110, right=110):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement('w:tcMar')
    for m, val in [('top', top), ('bottom', bottom), ('left', left), ('right', right)]:
        node = OxmlElement(f'w:{m}')
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        tcMar.append(node)
    tcPr.append(tcMar)


def set_table_borders(table, color=HEX_BORDER):
    tblPr = table._tbl.tblPr
    borders = parse_xml(f'''
        <w:tblBorders {nsdecls("w")}>
            <w:top w:val="single" w:sz="6" w:space="0" w:color="{color}"/>
            <w:bottom w:val="single" w:sz="8" w:space="0" w:color="{HEX_NAVY}"/>
            <w:left w:val="single" w:sz="4" w:space="0" w:color="{color}"/>
            <w:right w:val="single" w:sz="4" w:space="0" w:color="{color}"/>
            <w:insideH w:val="single" w:sz="4" w:space="0" w:color="{color}"/>
            <w:insideV w:val="single" w:sz="4" w:space="0" w:color="{color}"/>
        </w:tblBorders>
    ''')
    tblPr.append(borders)


def add_page_number_footer(section):
    footer = section.footer
    p = footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
    r1 = p.add_run("ERP ELITE V6.2 — Hồ Sơ Nghiệp Vụ & Kiểm Thử Doanh Nghiệp (QA Audit & Autonomous Engine v2.1)   |   Trang ")
    r1.font.name = "Calibri"
    r1.font.size = Pt(8.5)
    r1.font.color.rgb = MUTED

    fld1 = OxmlElement('w:fldSimple')
    fld1.set(qn('w:instr'), 'PAGE')
    p._p.append(fld1)

    r2 = p.add_run(" / ")
    r2.font.name = "Calibri"
    r2.font.size = Pt(8.5)
    r2.font.color.rgb = MUTED

    fld2 = OxmlElement('w:fldSimple')
    fld2.set(qn('w:instr'), 'NUMPAGES')
    p._p.append(fld2)

    header = section.header
    hp = header.paragraphs[0]
    hp.alignment = WD_ALIGN_PARAGRAPH.LEFT
    hr = hp.add_run("TÀI LIỆU CHÍNH THỨC — KIỂM THỬ & ĐẶC TẢ NGHIỆP VỤ ERP ELITE V6.2 (NO EVIDENCE — NO PASS)")
    hr.font.name = "Calibri"
    hr.font.size = Pt(8)
    hr.font.color.rgb = MUTED


def add_callout(doc, title, lines, bg_hex=HEX_BLUE_LIGHT, border_hex="2563EB", title_rgb=NAVY):
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    set_cell_shading(cell, bg_hex)
    set_cell_margins(cell, top=120, bottom=120, left=180, right=160)
    tcPr = cell._tc.get_or_add_tcPr()
    borders = parse_xml(f'''
        <w:tcBorders {nsdecls("w")}>
            <w:top w:val="single" w:sz="4" w:space="0" w:color="{border_hex}"/>
            <w:bottom w:val="single" w:sz="4" w:space="0" w:color="{border_hex}"/>
            <w:left w:val="single" w:sz="24" w:space="0" w:color="{border_hex}"/>
            <w:right w:val="single" w:sz="4" w:space="0" w:color="{border_hex}"/>
        </w:tcBorders>
    ''')
    tcPr.append(borders)
    p = cell.paragraphs[0]
    p.paragraph_format.space_after = Pt(4)
    rt = p.add_run(title)
    rt.bold = True
    rt.font.size = Pt(10.5)
    rt.font.color.rgb = title_rgb
    for line in lines:
        lp = cell.add_paragraph()
        lp.paragraph_format.space_before = Pt(1)
        lp.paragraph_format.space_after = Pt(2)
        rr = lp.add_run(line)
        rr.font.size = Pt(9.5)
        rr.font.color.rgb = SLATE
    doc.add_paragraph().paragraph_format.space_after = Pt(2)


def add_h1(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14)
    p.paragraph_format.space_after = Pt(6)
    p.paragraph_format.keep_with_next = True
    pPr = p._p.get_or_add_pPr()
    pbdr = parse_xml(f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="12" w:space="4" w:color="{HEX_NAVY}"/></w:pBdr>')
    pPr.append(pbdr)
    r = p.add_run(text)
    r.bold = True
    r.font.size = Pt(15)
    r.font.color.rgb = NAVY
    return p


def add_h2(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(10)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.bold = True
    r.font.size = Pt(12)
    r.font.color.rgb = BLUE
    return p


def add_h3(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(7)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.bold = True
    r.font.size = Pt(10.5)
    r.font.color.rgb = NAVY
    return p


def add_para(doc, text, bold_prefix=None, space_after=4):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(space_after)
    p.paragraph_format.line_spacing = 1.15
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.bold = True
        rb.font.size = Pt(10)
        rb.font.color.rgb = NAVY
    r = p.add_run(text)
    r.font.size = Pt(10)
    r.font.color.rgb = SLATE
    return p


def add_bullet(doc, text, bold_prefix=None):
    p = doc.add_paragraph(style='List Bullet')
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.line_spacing = 1.12
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.bold = True
        rb.font.size = Pt(9.8)
        rb.font.color.rgb = NAVY
    r = p.add_run(text)
    r.font.size = Pt(9.8)
    r.font.color.rgb = SLATE
    return p


def add_styled_table(doc, headers, rows, col_widths=None, status_col_idx=None):
    tbl = doc.add_table(rows=1 + len(rows), cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl)

    # Repeat header row across pages
    trPr = tbl.rows[0]._tr.get_or_add_trPr()
    trPr.append(OxmlElement('w:tblHeader'))

    for j, h in enumerate(headers):
        cell = tbl.cell(0, j)
        set_cell_shading(cell, HEX_NAVY)
        set_cell_margins(cell, top=90, bottom=90, left=90, right=90)
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        p = cell.paragraphs[0]
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(h)
        r.bold = True
        r.font.size = Pt(9)
        r.font.color.rgb = WHITE

    for i, row in enumerate(rows):
        trPr_r = tbl.rows[i + 1]._tr.get_or_add_trPr()
        trPr_r.append(OxmlElement('w:cantSplit'))
        bg = HEX_ZEBRA if i % 2 == 1 else "FFFFFF"
        for j, val in enumerate(row):
            cell = tbl.cell(i + 1, j)
            cell_bg = bg
            txt_color = SLATE
            is_bold = (j == 0)

            if status_col_idx is not None and j == status_col_idx:
                u = str(val).upper()
                is_bold = True
                if "PASS" in u and "FAIL" not in u and "PARTIAL" not in u:
                    cell_bg = HEX_PASS_BG
                    txt_color = GREEN
                elif "FAIL" in u or "NO-GO" in u or "NO_GO" in u or "BLOCKER" in u or "CRITICAL" in u:
                    cell_bg = HEX_FAIL_BG
                    txt_color = RED
                elif "BLOCKED" in u or "PARTIAL" in u or "MAJOR" in u or "OFFLINE" in u or "WARN" in u:
                    cell_bg = HEX_WARN_BG
                    txt_color = AMBER

            set_cell_shading(cell, cell_bg)
            set_cell_margins(cell, top=65, bottom=65, left=85, right=85)
            cell.vertical_alignment = WD_ALIGN_VERTICAL.TOP
            p = cell.paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.1
            r = p.add_run(str(val))
            r.bold = is_bold
            r.font.size = Pt(8.6)
            r.font.color.rgb = txt_color

    if col_widths:
        for row_obj in tbl.rows:
            for j, w in enumerate(col_widths):
                row_obj.cells[j].width = Inches(w)

    doc.add_paragraph().paragraph_format.space_after = Pt(3)
    return tbl


def build_document():
    doc = Document()

    # Page setup: A4 with clean margins
    for sec in doc.sections:
        sec.page_width = Inches(8.27)
        sec.page_height = Inches(11.69)
        sec.top_margin = Inches(0.75)
        sec.bottom_margin = Inches(0.75)
        sec.left_margin = Inches(0.65)
        sec.right_margin = Inches(0.65)
        sec.different_first_page_header_footer = True
        add_page_number_footer(sec)

    normal = doc.styles['Normal']
    normal.font.name = 'Calibri'
    normal.font.size = Pt(10)
    normal.font.color.rgb = SLATE

    # ==================== COVER PAGE ====================
    p_top = doc.add_paragraph()
    p_top.paragraph_format.space_before = Pt(28)
    r_org = p_top.add_run("ERP ELITE ENTERPRISE QUALITY ENGINEERING & SYSTEM AUDIT")
    r_org.bold = True
    r_org.font.size = Pt(11)
    r_org.font.color.rgb = BLUE

    p_title = doc.add_paragraph()
    p_title.paragraph_format.space_before = Pt(16)
    p_title.paragraph_format.space_after = Pt(8)
    r_t = p_title.add_run("HỒ SƠ ĐẶC TẢ NGHIỆP VỤ, QUY TRÌNH KIỂM THỬ,\nBỘ TEST CASE & BÁO CÁO ĐÁNH GIÁ CHẤT LƯỢNG")
    r_t.bold = True
    r_t.font.size = Pt(22)
    r_t.font.color.rgb = NAVY

    p_sub = doc.add_paragraph()
    p_sub.paragraph_format.space_after = Pt(22)
    r_s = p_sub.add_run("Hệ thống ERP ELITE V6.2 / V6.3 — Kiến trúc Microservices Đa Tổ Chức (.NET 8, SQL Server, React 19, PWA)\nTích hợp Nền tảng Kiểm thử Tự động Độc lập (Autonomous QA Execution Engine v2.1)")
    r_s.font.size = Pt(11.5)
    r_s.font.color.rgb = MUTED

    add_styled_table(
        doc,
        ["Thuộc tính Hồ sơ", "Thông tin Chi tiết"],
        [
            ["Dự án mục tiêu", "ERP ELITE V6.2 / V6.3"],
            ["Phạm vi tài liệu", "Quy trình kiểm thử Enterprise QA, Đặc tả 10 phân hệ nghiệp vụ ERP, Toàn bộ Test Cases (Business, Financial, Security, Database, API, UI 16 Ports), Phân tích PASS/FAIL/BLOCKED, Sổ đăng ký 39 lỗi, Bằng chứng thực thi thật & Lộ trình Go-Live"],
            ["Nền tảng QA tự động", "ERP.QA.sln (.NET 8) + Live Execution Center (React 19 + Vite + SSE) + 9 Allowlisted Real Runners"],
            ["Ngày phát hành / Kiểm toán", "28/11/2026"],
            ["Đơn vị thực hiện", "Independent Principal QA Architect, SDET, Security, Database & ERP Business Analyst Team"],
            ["Nguyên tắc bắt buộc", "NO EXECUTION — NO RESULT | NO EVIDENCE — NO PASS | ZERO MOCK DATA AS REAL QA RESULTS"],
            ["Kết luận Production Readiness", "NO-GO (CHƯA ĐẠT ĐIỀU KIỆN LÊN PRODUCTION — Còn 6 Blocker & 13 Critical cần khắc phục)"]
        ],
        col_widths=[2.3, 4.65],
        status_col_idx=1
    )

    add_callout(
        doc,
        "KẾT LUẬN ĐIỀU HÀNH (EXECUTIVE VERDICT): NO-GO CHO PRODUCTION ERP ELITE V6.2",
        [
            "• Nền tảng kiến trúc ERP ELITE có kỷ luật cao: 12 project .NET 8 build 0 Warning/0 Error, 100% Stored Procedures không Inline T-SQL, 19/19 user dùng PBKDF2, 10 microservices + 16 cổng web khởi chạy thành công.",
            "• Tuy nhiên, kiểm toán độc lập đã xác nhận 39 khiếm khuyết (6 Blocker, 13 Critical, 12 Major, 7 Minor, 1 Trivial) ảnh hưởng trực tiếp tới tiền, thuế VAT, giá vốn COGS/MWAC, sổ cái Thông tư 200, cô lập Multi-Tenant, đặc quyền SYS_ADMIN, mất dữ liệu kiểm kho PWA và lỗ hổng DoS đánh sập 16 cổng web chỉ bằng 1 gói tin.",
            "• Hệ thống QA Tự động (Autonomous QA Engine v2.1) đã vượt qua 100% kiểm chứng thực tế (9/9 Platform Self-Tests, 15/15 Autonomous Engine Checks, 8/8 Full Stack Live Checks trên 10 ERP services + 16 cổng Web, có video .webm, Playwright trace .zip và screenshot thật)."
        ],
        bg_hex=HEX_FAIL_BG, border_hex="DC2626", title_rgb=RED
    )

    doc.add_page_break()

    # ==================== CHƯƠNG 1 ====================
    add_h1(doc, "CHƯƠNG 1. TỔNG QUAN HỆ THỐNG ERP ELITE V6.2 & KẾT QUẢ KIỂM KÊ THỰC TẾ")
    add_para(doc, "Toàn bộ số liệu trong tài liệu này không sao chép thụ động từ hồ sơ cũ mà được kiểm kê trực tiếp từ mã nguồn thực tế (deploy.manifest.json, ApiGateway/appsettings.json, docker-compose.yml, SQL/ và WEB/), đồng thời đối chiếu trực tiếp với Shared SQL Server ở chế độ chỉ đọc (Read-Only).")

    add_h2(doc, "1.1. Chênh lệch giữa Tài liệu Baseline và Thực tế Mã nguồn")
    add_styled_table(
        doc,
        ["Hạng mục kiểm kê", "Số liệu hồ sơ cũ", "Số liệu thực tế xác minh", "Ghi chú kiểm toán"],
        [
            ["Backend Microservices (.NET 8)", "10 services", "10 services (12 .csproj)", "Khớp tên & cổng với deploy.manifest.json"],
            ["REST API Endpoints", "161 endpoints", "168 business + 21 operational", "Tăng 7 endpoints mới trong V6.2/V6.3"],
            ["SQL Server Databases", "9 databases", "9 databases (shared SQL)", "Tách riêng theo bounded context"],
            ["SQL Tables triển khai", "140 tables", "123 tables deployed (115 DDL)", "Chênh lệch 17 bảng so với tài liệu cũ"],
            ["Stored Procedures triển khai", "184 SPs", "193 SPs deployed (182 DDL)", "100% SP được gọi từ C# đều tồn tại (PASS)"],
            ["Frontend Portals & Routes", "16 cổng / 54 .jsx", "8 Storefront + 8 Admin / 57 routes", "Single-build multi-port SPA + Handheld PWA"],
            ["Dữ liệu danh mục & tồn kho (shared SQL)", "75.770 / 1.499 dòng", "43.235 SP (34.849 active); 55.675 dòng tồn", "Phát hiện 11 dòng tồn > 0 nhưng AvgCost = 0"],
            ["Bộ ERP.UnitTests hiện có", "69 tests", "74 tests (100% pass khi chạy)", "Cảnh báo: 16/74 (21,6%) là fake/mirror test!"]
        ],
        col_widths=[1.8, 1.25, 1.75, 2.15]
    )

    add_h2(doc, "1.2. Danh mục 10 Microservices & 16 Cổng Web (Dynamic Service Discovery)")
    add_styled_table(
        doc,
        ["Service / Thành phần", "Host Port", "Container Port", "Database sở hữu", "Vai trò nghiệp vụ chính"],
        [
            ["ApiGateway", "5100", "8080", "—", "Reverse proxy YARP, OWASP headers, Rate Limiting, chặn /events"],
            ["IdentityService", "5101", "8080", "Shop_IdentityDb", "Đăng nhập, JWT, MFA, Refresh Rotation, RBAC/PBAC, Audit Log"],
            ["ProductService", "5102", "8080", "Shop_CatalogDb", "Danh mục, Sản phẩm, Biến thể SKU, Đơn vị quy đổi, Bảng giá"],
            ["OrderService", "5103", "8080", "Shop_OrderDb", "Tạo đơn, POS, Giao hàng từng phần, Trả hàng, Thanh toán, Webhook"],
            ["PurchaseService", "5104", "8080", "Shop_PurchaseDb", "Nhà cung cấp, Đơn mua hàng (PO), Nhận hàng (GRN), Công nợ AP"],
            ["CrmService", "5105", "8080", "Shop_CrmDb", "Khách hàng, Công nợ phải thu (AR), Ecosystem Loyalty & Settlement"],
            ["SettingsService", "5106", "8080", "Shop_SettingsDb", "Cấu hình tổ chức, Feature Flags, Tham số hệ thống"],
            ["PlatformService", "5107", "8080", "Shop_PlatformDb", "Workflow phê duyệt, File Upload, Thông báo, Gói SaaS & Quota"],
            ["AccountingService", "5108", "8080", "Shop_AccountingDb", "Sổ cái GL (TT200), Bút toán kép, COGS, Trial Balance, P&L"],
            ["InventoryService", "5165", "8080", "Shop_InventoryDb", "Kho hàng, Reserve/Release/Issue, MWAC, Transfer, FEFO, IMEI"],
            ["8 Storefronts (Khách hàng)", "5001–5008", "—", "—", "Mobile, PC, Điện máy (SSO); Fashion, Footwear, Jewelry, Beauty, F&B (Isolated)"],
            ["8 Admin Portals (Nội bộ)", "6001–6008", "—", "—", "Cổng quản trị ERP tương ứng từng cửa hàng + Handheld PWA"]
        ],
        col_widths=[1.45, 0.75, 0.75, 1.25, 2.75]
    )

    # ==================== CHƯƠNG 2 ====================
    add_h1(doc, "CHƯƠNG 2. QUY TRÌNH KIỂM THỬ DOANH NGHIỆP (ENTERPRISE QA PROCESS)")
    add_para(doc, "Quy trình kiểm thử ERP ELITE được thiết kế theo mô hình Risk-Based Testing kết hợp nền tảng thực thi tự động độc lập (Autonomous QA Execution Engine v2.1) chạy hoàn toàn tách biệt với hệ thống Production.")

    add_h2(doc, "2.1. Vòng đời Kiểm thử 8 Giai đoạn Chuẩn Enterprise")
    add_styled_table(
        doc,
        ["Giai đoạn", "Tên quy trình", "Đầu vào & Hoạt động thực thi", "Đầu ra bắt buộc / Cổng kiểm soát"],
        [
            ["Bước 1", "System & Service Discovery", "Tự động quét source code (deploy.manifest.json, Controllers, SQL SP/Tables, React Routes, Existing Tests) & kiểm tra Health thực tế.", "Catalog snapshot, Coverage Gap Report, SystemHealthSnapshot (32 mục)."],
            ["Bước 2", "Risk-Based Test Planning", "Phân loại rủi ro P0/Critical (Tiền, Thuế, Tồn kho, Multi-Tenant, AuthZ) -> chọn Test Suite & Mode thực thi phù hợp.", "Test Execution Plan gắn mã yêu cầu & TestRunId duy nhất."],
            ["Bước 3", "Environment Guard (Fail-Closed)", "Kiểm tra quyền QA RBAC (chặn cứng CUSTOMER) và kiểm tra môi trường đích trước từng test case.", "Chặn tuyệt đối test ghi/phá hoại/load/chaos trên Production hoặc ADMIN Read-Only."],
            ["Bước 4", "Queue Dispatch & Worker Execution", "Đẩy job vào hàng đợi có cơ chế lease; Background Worker đã đăng ký OS PID nhận job và gọi Allowlisted Runner thật.", "Trạng thái thời gian thực qua SSE (/api/qa/stream/events) lên Live Execution Center."],
            ["Bước 5", "Independent Oracle Assertion", "So sánh Actual Result với Expected Result tính độc lập (Financial Oracle, SQL Read-Only, DOM/Playwright, HTTP Contract).", "NormalizedTestResult: PASS / FAIL / BLOCKED / SKIPPED / ERROR (không suy đoán)."],
            ["Bước 6", "Evidence Collection & SHA-256", "Thu thập tệp .trx, HTTP JSON đã ẩn mật khẩu, SQL JSON, ảnh chụp .png, Playwright trace .zip, video .webm.", "Lưu LocalEvidenceStore kèm mã băm SHA-256 chống chỉnh sửa bằng chứng."],
            ["Bước 7", "Failure Triage & Defect Candidate", "Phân loại trung thực: Product Bug / Test Bug / Infra Error / Requirement Gap / Env Issue; tự đề xuất Defect chống trùng theo fingerprint.", "Bản ghi Defect (NEW -> TRIAGED -> FIXED -> VERIFIED -> CLOSED)."],
            ["Bước 8", "Release Quality Gate", "Đánh giá tự động điều kiện lên Production: 0 Blocker/Critical mở, 0 lỗi tài chính/bảo mật, đủ test critical bắt buộc, pass rate >= 95%.", "Phán quyết tự động: GO / CONDITIONAL_GO / NO_GO / INSUFFICIENT_EVIDENCE."]
        ],
        col_widths=[0.65, 1.35, 2.65, 2.3]
    )

    add_h2(doc, "2.2. 6 Chế độ Thực thi Tự động & 9 Allowlisted Real Runners")
    add_bullet(doc, "QUICK_SMOKE: Kiểm tra nhanh không phá hoại (Health 32 mục, 74 xUnit, ApiGateway :5100, Storefront Playwright Journey, SQL Read-Only).", "1. ")
    add_bullet(doc, "FULL_SYSTEM_AUDIT: Chạy toàn bộ bộ test đã duyệt (Unit, Independent Audit, API, SQL, Financial, Security, Business O2C/P2P, Playwright 16 Ports).", "2. ")
    add_bullet(doc, "AUTONOMOUS_EXPLORATORY: Kích hoạt Autonomous QA Planner Agent theo vòng lặp 9 bước (DISCOVER -> UNDERSTAND -> PLAN -> VALIDATE -> ACT -> OBSERVE -> ASSERT -> RECORD -> REVIEW) có giới hạn bước/thời gian và fallback deterministic khi chưa cấu hình LLM.", "3. ")
    add_bullet(doc, "MODULE_AUDIT / REGRESSION / CONTINUOUS_QA: Kiểm thử tập trung theo từng microservice/suite, chạy hồi quy lỗi P0, hoặc chạy định kỳ có Pause/Resume/Cancel/Emergency Stop.", "4. ")

    add_styled_table(
        doc,
        ["Runner Adapter Key", "Công nghệ thực thi thật", "Trạng thái trên Host (28/11/2026)", "Bằng chứng đầu ra"],
        [
            ["xunit-dotnet", "dotnet test -c Release + TRX XML Parser", "VERIFIED PASS (74 ERP + 9 QA tests)", "File .trx (SHA-256)"],
            ["http-api-probe", "HttpClient thật + kiểm tra ngữ nghĩa JSON", "VERIFIED PASS (ApiGateway :5100)", "HTTP Request/Response JSON"],
            ["playwright-e2e", "playwright-core điều khiển Chrome/Edge thật (Headless/Headed/SlowMo)", "VERIFIED PASS (Storefront Journey + 16 Ports)", "Screenshot .png, Trace .zip, Video .webm, Console/Net JSON"],
            ["sql-readonly-assertion", "SqlClient ApplicationIntent=ReadOnly (Allowlist SELECT)", "VERIFIED PASS (Shared SQL 9 DBs)", "SQL Assertion JSON"],
            ["business-scenario", "Đối soát chuỗi O2C & P2P liên nhiều DB + Financial Oracle", "VERIFIED EXECUTED (bắt lỗi thật DB)", "Chained SQL/Business JSON"],
            ["financial-oracle", "Bộ tính độc lập decimal chuẩn TT200 / Exact COGS / MWAC", "VERIFIED PASS + NEGATIVE DETECT", "Financial Audit JSON"],
            ["security-probe", "Kiểm tra sống OWASP/Auth Gateway & SQL RLS NULL context", "VERIFIED EXECUTED (bắt lỗi RLS)", "Security Evidence JSON"],
            ["ai-tester-agent", "Vòng lặp 9 bước có allowlist tool (báo AI_PROVIDER_NOT_CONFIGURED nếu thiếu LLM)", "VERIFIED EXECUTED (Deterministic)", "AI Exploration Report JSON"],
            ["k6-performance", "Wrapper gọi k6 CLI thật (k6-erp-enterprise-suite.js)", "BLOCKED (Chưa cài k6 trong PATH)", "Báo rõ BLOCKED, không giả lập"]
        ],
        col_widths=[1.35, 2.15, 1.75, 1.7],
        status_col_idx=2
    )

    add_h2(doc, "2.3. Chính sách An toàn Môi trường & Cơ sở dữ liệu")
    add_bullet(doc, "Shared SQL Server chứa dữ liệu nền (43.235 sản phẩm, 55.675 tồn kho) — bị khóa cứng ở chế độ READ-ONLY trong toàn bộ quá trình QA Audit (tuyệt đối không reset, không ghi đơn thử nghiệm, không tạo giao dịch tài chính phá hoại).", "Bảo vệ DB ADMIN: ")
    add_bullet(doc, "Instance ADMIN\\MSSQLSERVER25 đã được xác minh đang ONLINE và hoàn toàn trống (UserDbCount = 0) — sẵn sàng để triển khai bộ DB QA cô lập (Shop_QaDb + bản sao Shop_*) cho kiểm thử ghi/concurrency/deadlock khi đội ngũ phê duyệt.", "Môi trường DB cô lập: ")
    add_bullet(doc, "EnvironmentGuard chạy fail-closed trước mọi test case: chặn mọi bài test DESTRUCTIVE, LOAD, CHAOS hoặc MUTATING nhắm vào môi trường Production/ReadOnly.", "Lá chắn Fail-Closed: ")

    doc.add_page_break()

    # ==================== CHƯƠNG 3 ====================
    add_h1(doc, "CHƯƠNG 3. ĐẶC TẢ CHI TIẾT 10 PHÂN HỆ NGHIỆP VỤ PHẦN MỀM ERP ELITE")
    add_para(doc, "Chương này mô tả đầy đủ từng nghiệp vụ lõi của phần mềm ERP ELITE V6.2 theo góc nhìn Business Analyst & QA Architect: mục tiêu nghiệp vụ, tác nhân, quy tắc bắt buộc và tình trạng chất lượng thực tế sau kiểm toán.")

    modules_spec = [
        (
            "3.1. Phân hệ IAM, Xác thực, Phân quyền & Đa tổ chức (IdentityService — :5101 / Shop_IdentityDb)",
            "Quản lý định danh nhân viên nội bộ (STAFF) và khách hàng (CUSTOMER) trên 11 tổ chức (8 cửa hàng bán lẻ + cấp tập đoàn/hệ sinh thái), cấp phát JWT, MFA (TOTP), Refresh Token Rotation chống tái sử dụng, phân quyền 56 quyền RBAC/PBAC và Nhật ký kiểm toán bất biến (AuthAuditLogs).",
            [
                "Mọi mật khẩu phải mã hóa PBKDF2$ (đã xác minh 19/19 user trên ADMIN đạt chuẩn; 0 plaintext).",
                "Phân tách cứng 2 mô hình đăng nhập: ECOSYSTEM_SSO (Mobile, PC, Điện máy dùng chung định danh khách VIP) và ISOLATED (Fashion, Footwear, Jewelry, Beauty, F&B cô lập tuyệt đối theo cửa hàng).",
                "Khi thu hồi quyền hoặc Force-Logout, JWT cũ phải bị vô hiệu ngay lập tức qua Redis cache / session revocation (iam:revoked_sid:{sid}).",
                "Privilege Ceiling: Quản lý cửa hàng không bao giờ được gán vai trò có quyền cao hơn quyền mình đang có (đặc biệt cấm gán SYS_ADMIN)."
            ],
            "PHÁT HIỆN NGHIÊM TRỌNG (FAIL): BUG-SEC-01 (Khách ISOLATED spoof header X-Organization-Id sang cửa hàng khác), BUG-SEC-02 (xóa cache quyền làm JWT cũ tiếp tục vượt quyền), BUG-SEC-03 (endpoint [Authorize] trơn bỏ qua revoked_sid), BUG-SEC-08 (leo thang đặc quyền lên SYS_ADMIN), BUG-SEC-10 (JWT secret fallback không fail-closed ở Production), BUG-MT-01 (BOLA Users/Roles xuyên tenant)."
        ),
        (
            "3.2. Phân hệ Danh mục Sản phẩm, Biến thể & Bảng giá Công thức (ProductService — :5102 / Shop_CatalogDb)",
            "Quản lý danh mục đa ngành hàng (43.235 sản phẩm, 34.849 đang kinh doanh), SKU biến thể, đơn vị tính quy đổi, bảng giá theo thời gian và công cụ định giá công thức FormulaPricingEngine (vàng bạc theo chỉ/tuổi vàng/tiền công, thực phẩm tươi sống cân ký có hao hụt & phí sơ chế).",
            [
                "Mọi sản phẩm thuộc về OrganizationId/IndustryCode cụ thể; SQL Server Row-Level Security (sec.TenantSecurityPolicy) bảo vệ lớp DB.",
                "Khách ẩn danh/CUSTOMER chỉ thấy giá bán, tuyệt đối không lộ giá vốn (CostPrice/AvgCost).",
                "FormulaPricingEngine làm tròn chuẩn VND và chặn biên âm / VAT > 30%."
            ],
            "PHÁT HIỆN: FormulaPricingEngine tính toán đúng ở tầng unit (FIN-12 PASS), nhưng BUG-DB-01 (SQL RLS chưa bao giờ gọi sp_set_session_context trong C# nên lộ đủ 43.235 SP), BUG-SEC-11 (GetById & LookupByCode lộ giá vốn), BUG-MT-04 (Update/Deactivate/Pricing thiếu kiểm tra sở hữu tenant), và BUG-FIN-03 (lệch đơn vị VAT 100x khi chuyển sang OrderService)."
        ),
        (
            "3.3. Phân hệ Bán hàng, POS, Thanh toán & Order-to-Cash (OrderService — :5103 / Shop_OrderDb)",
            "Xử lý toàn bộ vòng đời đơn hàng: Tạo đơn Online/POS/Formula POS -> Giữ chỗ tồn kho (Reserve) -> Thanh toán (1 lần, Split Payment nhiều phương thức, hoặc Webhook IPN VNPay/VietQR) -> Giao hàng 1 phần hoặc toàn phần (Ship + chụp UnitCostSnapshot) -> Trả hàng (Return) & Hoàn tiền (Refund) -> Hủy tự động quá hạn (OrderExpirationWorker).",
            [
                "Giá bán, chiết khấu dòng, phân bổ Voucher (proration 0.00 drift) và thuế VAT phải do SERVER quyết định từ Catalog/Promotion.",
                "Mỗi đơn hàng có thể giao nhiều đợt và trả hàng 1 phần nhưng vẫn phải giao tiếp phần còn lại.",
                "Split Payment nhiều lần chỉ được ghi nhận Doanh thu/VAT/COGS trên Sổ cái ĐÚNG 1 LẦN; tổng tiền hoàn không vượt ActualReceivedAmount.",
                "Payment Webhook phải xác thực chữ ký HMAC bao gồm cả Timestamp và chống gửi lặp (Idempotency theo ProviderEventId)."
            ],
            "PHÁT HIỆN NGHIÊM TRỌNG (4 BLOCKER): BUG-FIN-00 (tin UnitPrice=0 từ client -> mua hàng 0đ!), BUG-FIN-03 & BUG-FE-01 (Formula POS vỡ 100% HTTP 400 non-GUID & thiếu 99% VAT), BUG-FIN-06 (Split Payment nhân đôi Doanh thu/VAT/COGS & Loyalty), BUG-FIN-01 (chấp nhận VAT âm -50%), BUG-FIN-04 (thanh toán trước giao hàng ghi COGS giả 0.72; 12/12 dòng DB thật NULL UnitCostSnapshot), BUG-SEC-04/05 (Webhook replay bypass), BUG-ORD-01 (trả hàng 1 phần khóa cứng đơn thành RETURNED), BUG-SEC-07 (PaymentsController thiếu TenantContext)."
        ),
        (
            "3.4. Phân hệ Quản lý Kho, Tồn kho, MWAC, Điều chuyển & Serial/FEFO (InventoryService — :5165 / Shop_InventoryDb)",
            "Theo dõi 55.675 bản ghi tồn kho theo Kho/Vị trí kệ (QtyOnHand, QtyReserved, QtyAvailable, AvgCost MWAC), hỗ trợ giữ hàng/nhả hàng/xuất bán, nhập kho từ PO, điều chuyển 2 bước giữa 2 kho (IN_TRANSIT -> COMPLETED), kiểm kê điều chỉnh, xuất theo hạn dùng (FEFO) và bảo hành IMEI/Serial.",
            [
                "Ràng buộc bất biến: QtyOnHand >= QtyReserved >= 0 (đã xác minh 0 dòng âm tồn trên ADMIN).",
                "Mọi giao dịch xuất/nhập kho phải ghi đầy đủ Sổ thẻ kho (InventoryDocuments / InventoryTxns / InventoryTxnLines) để đối chiếu kiểm toán.",
                "Giá vốn bình quân gia quyền di động (MWAC) phải tính lại chính xác kể cả khi nhập hàng khuyến mãi/0 đồng theo chuẩn VAS 02.",
                "Các API ghi nhạy cảm (/reserve, /release, /issue) chỉ dành cho nội bộ (internal.system), không lộ cho CUSTOMER."
            ],
            "PHÁT HIỆN: Số dư hiện tại trên ADMIN không có dòng âm tồn (PASS), nhưng có 11 dòng tồn > 0 có AvgCost = 0 và 18 dòng Outbox Pending bị kẹt vĩnh viễn do không có Outbox Worker! Lỗi mã nguồn nghiêm trọng: BUG-SEC-06 (CUSTOMER gọi trực tiếp /reserve khóa sạch kho & endpoint ẩn danh lộ AvgCost), BUG-DB-02 (inv.usp_Issue không ghi sổ thẻ kho InventoryTxnLines), BUG-DB-03 (nhập PO không khóa UPDLOCK khi tính MWAC), BUG-FIN-05 (nhập hàng 0đ bỏ qua tính lại MWAC), BUG-MT-03 (lộ chứng từ kho xuyên tenant)."
        ),
        (
            "3.5. Phân hệ Mua hàng & Công nợ Nhà cung cấp — Procure-to-Pay (PurchaseService — :5104 / Shop_PurchaseDb)",
            "Quản lý Nhà cung cấp, tạo Đơn mua hàng (PO), trình duyệt PO vượt ngưỡng (> 50 triệu VND), nhập hàng nhiều đợt (GRN chống Over-Receiving) và thanh toán Công nợ phải trả Nhà cung cấp (AP).",
            [
                "PO vượt ngưỡng bắt buộc đi qua quy trình phê duyệt 2 cấp (Tách biệt trách nhiệm SoD) trước khi nhập kho.",
                "Tổng số lượng nhận qua các đợt GRN không bao giờ được vượt số lượng đặt trên PO ngay cả khi 2 nhân viên nhận hàng đồng thời.",
                "Thanh toán công nợ AP không được vượt số dư nợ thực tế và phải cô lập chặt theo OrganizationId."
            ],
            "PHÁT HIỆN: Dữ liệu hiện tại trên ADMIN không có NULL org hay overpaid AP (PASS), nhưng mã nguồn tồn tại: BUG-DB-05 (pur.usp_PurchaseOrder_RecordReceipt đặt UPDLOCK NGOÀI BEGIN TRAN -> lọt Over-Receiving đồng thời), BUG-MT-02 (GetPaged PO trả đơn của cả 8 cửa hàng), BUG-PUR-02 (UpdateStatus không có State Machine), BUG-PLT-01 (PO không bị ép đi qua Workflow phê duyệt)."
        ),
        (
            "3.6. Phân hệ CRM, Công nợ Phải thu & Ecosystem Loyalty (CrmService — :5105 / Shop_CrmDb)",
            "Quản lý hồ sơ khách hàng, công nợ phải thu (AR), ví điểm thưởng tích lũy liên cửa hàng (Ecosystem Loyalty) và đối soát bù trừ công nợ điểm thưởng (Settlement) giữa 3 cửa hàng thuộc hệ sinh thái Tech (Mobile, PC, Điện máy).",
            [
                "Mua hàng tích điểm FLOOR(PaidAmount / 10.000); trả hàng thu hồi đúng số điểm đã thưởng của đơn đó.",
                "Thao tác cộng/trừ điểm thủ công (AdjustLoyalty) và thu công nợ (PayDebt) phải yêu cầu quyền ghi (manage), không dùng quyền chỉ xem (.view).",
                "Chỉ 3 cửa hàng ECOSYSTEM_SSO được dùng chung ví điểm; 5 cửa hàng ISOLATED phải tách biệt."
            ],
            "PHÁT HIỆN: BUG-SEC-07 (AdjustLoyalty dùng crm.loyalty.view & PayDebt dùng crm.debt.view), BUG-MT-02 (GetDebts lộ công nợ AR của cả 8 cửa hàng; Event HandleOrderPaid tìm khách không lọc OrganizationId), BUG-ORD-03 (hardcode Tech ecosystemId cho cả 5 cửa hàng ISOLATED), BUG-FIN-09 (lệch chiều làm tròn FLOOR lúc tích vs CEILING lúc thu hồi điểm)."
        ),
        (
            "3.7. Phân hệ Kế toán Tổng hợp Thông tư 200 (AccountingService — :5108 / Shop_AccountingDb)",
            "Tự động hạch toán bút toán kép từ sự kiện bán hàng/trả hàng (TK 111 Tiền mặt, 112 Ngân hàng, 131 Phải thu, 156 Hàng hóa, 3331 Thuế GTGT, 511 Doanh thu, 521 Giảm trừ doanh thu, 632 Giá vốn), nhập bút toán thủ công, lập Bảng cân đối số phát sinh (Trial Balance) và Báo cáo kết quả kinh doanh (P&L).",
            [
                "Mọi chứng từ kế toán phải cân đối tuyệt đối: SUM(DebitAmount) == SUM(CreditAmount).",
                "Mỗi dòng chi tiết chỉ được ghi Nợ HOẶC Có (không đồng thời Debit > 0 và Credit > 0).",
                "Trả hàng phải ghi đủ bút toán kép TT200: Nợ 521 (Doanh thu thuần), Nợ 3331 (Thuế VAT) / Có 111|112|131 VÀ hoàn nhập giá vốn Nợ 156 / Có 632."
            ],
            "PHÁT HIỆN: 3 bút toán đang lưu trên ADMIN cân đối (328.490.000 = 328.490.000, SQL-RO-04 PASS), NHƯNG có 3 lỗi nghiêm trọng: BUG-ACC-02 (trả hàng thiếu đảo VAT 3331, thiếu hoàn nhập giá vốn 156/632, hardcode TK 112), BUG-ACC-01 (chấp nhận 1 dòng vừa Nợ > 0 vừa Có > 0), BUG-FIN-06 (Split Payment hạch toán trùng 2-3 lần doanh thu/COGS), BUG-DB-06 (sai chính tả cột LineNumte)."
        ),
        (
            "3.8. Phân hệ Nền tảng SaaS: Workflow, File, Thông báo & Quota (PlatformService — :5107 / Shop_PlatformDb)",
            "Cung cấp hạ tầng dùng chung: Quy trình phê duyệt 2 cấp (Workflows), lưu trữ tải lên/tải xuống tệp đính kèm (Files), thông báo nội bộ (Notifications) và quản lý gói thuê bao SaaS / hạn mức tài nguyên (Subscriptions & Quotas).",
            [
                "Workflow phê duyệt phải đảm bảo Separation of Duties (người tạo không tự duyệt; 1 người không duyệt cả 2 cấp; kiểm tra đúng Role & Tenant).",
                "Upload tệp phải kiểm tra Magic Bytes, chống Path Traversal và tuyệt đối không tin Content-Type client gửi lên để chống Stored XSS.",
                "Hệ thống phải chặn tạo thêm User/Kho/Sản phẩm/Dung lượng khi vượt Quota của gói thuê bao."
            ],
            "PHÁT HIỆN: BUG-SEC-09 (Stored XSS qua untrusted Content-Type text/html khi download file), BUG-PLT-01 (Workflow không chặn tự duyệt, không kiểm tra Role/Tenant), BUG-PLT-02 (Quota chưa được thực thi ở bất kỳ service nào; xóa file không hoàn dung lượng), BUG-SEC-07 (Workflows.Submit dùng quyền .view)."
        ),
        (
            "3.9. Phân hệ Cấu hình & Feature Flags (SettingsService — :5106 / Shop_SettingsDb)",
            "Quản lý tham số vận hành theo từng tổ chức, bật/tắt tính năng theo gói thuê bao (Feature Flags) và thông số thuế/hóa đơn mặc định.",
            [
                "Mọi cấu hình phải cô lập theo OrganizationId và kiểm soát quyền settings.manage khi thay đổi."
            ],
            "ĐÁNH GIÁ: Service khởi chạy ổn định (:5106 ONLINE trong Full Stack). Cần bổ sung kiểm thử ghi/isolation trên môi trường QA SQL cô lập."
        ),
        (
            "3.10. API Gateway, 16 Cổng Web (Storefront/Admin) & Handheld PWA (ApiGateway :5100 + WEB)",
            "ApiGateway định tuyến YARP tới 9 service nghiệp vụ, gắn 4 OWASP security headers, giới hạn tần suất (Rate Limit 180 req/phút, /login 20 req/phút) và chặn route nội bộ /events. Frontend React 19 phục vụ đồng thời 8 Storefront (:5001–:5008), 8 Admin Portal (:6001–:6008) và ứng dụng kiểm kho Handheld PWA (/admin/handheld).",
            [
                "Gateway phải chặn payload vượt 15MB cho cả Content-Length lẫn Transfer-Encoding: chunked.",
                "Server web tĩnh 16 cổng phải xử lý an toàn mọi URL lỗi encoding và gắn đủ OWASP headers.",
                "Handheld PWA khi Offline phải lưu hàng đợi cục bộ và đẩy dữ liệu ghi thật lên InventoryService khi Online lại."
            ],
            "PHÁT HIỆN: Gateway PASS ở /health, OWASP headers, chặn /events (403), chặn Content-Length > 15MB (413), Rate Limit /login (429 ở req #21), NHƯNG FAIL ở BUG-GW-01 (chunked 16MB vượt rào gây OOM). Phía Web: 16/16 cổng render React sạch qua Chrome Playwright (PASS), NHƯNG có 3 BLOCKER: BUG-WEB-01 (1 request /%E0%A4%A đánh sập cả 16 cổng), BUG-PWA-01 (Handheld Sync giả lập làm mất 100% dữ liệu kiểm kho), BUG-FE-01 (Formula POS vỡ checkout) và BUG-WEB-02 (thiếu OWASP headers trên 16 cổng)."
        ),
    ]

    for title, desc, rules, status_note in modules_spec:
        add_h2(doc, title)
        add_para(doc, desc, bold_prefix="Mục tiêu & Phạm vi: ")
        for r in rules:
            add_bullet(doc, r)
        is_bad = ("FAIL" in status_note or "BLOCKER" in status_note or "BUG-" in status_note)
        add_callout(
            doc,
            "Trạng thái kiểm toán phân hệ",
            [status_note],
            bg_hex=HEX_FAIL_BG if is_bad else HEX_INFO_BG,
            border_hex="DC2626" if is_bad else "0284C7",
            title_rgb=RED if is_bad else NAVY
        )

    doc.add_page_break()

    # ==================== CHƯƠNG 4 ====================
    add_h1(doc, "CHƯƠNG 4. BỘ TEST CASE NGHIỆP VỤ LIÊN HOÀN (END-TO-END BUSINESS FLOWS)")
    add_para(doc, "Bảng dưới đây tổng hợp 14 bộ Test Case nghiệp vụ đa bước (không giới hạn ở CRUD đơn lẻ), đối chiếu Expected Result độc lập với kết quả kiểm toán & thực thi thực tế:")

    bus_rows = [
        ["BUS-O2C-01", "Order-to-Cash chuẩn", "Tạo đơn 2 SKU (VAT 10%/8% + Voucher 150k) -> Reserve -> Thanh toán -> Ship -> Đối chiếu Outbox/GL/Loyalty", "Giá lấy server; QtyOnHand giảm & ghi sổ thẻ kho; Exact COGS = MWAC; GL cân đối; Loyalty = FLOOR(Paid/10k)", "FAIL", "BUG-FIN-00, BUG-FIN-04, BUG-DB-02, BUG-DIST-01"],
        ["BUS-O2C-02", "Split Shipment + Partial Return + Multi Refund", "Đơn SL 5 -> Giao đợt 1 SL 3 -> Trả 1 cái -> Giao tiếp đợt 2 SL 2 -> Hoàn tiền 2 đợt", "Trả 1 phần vẫn giao tiếp được phần còn lại; đảo VAT 3331 & hoàn nhập 156/632; chặn hoàn vượt mức", "FAIL", "BUG-ORD-01, BUG-ACC-02, BUG-ORD-02"],
        ["BUS-O2C-03", "Split Payment (TM + CK)", "Đơn 10tr -> Thu đợt 1: 4tr tiền mặt -> Thu đợt 2: 6tr chuyển khoản -> Kiểm tra GL & Loyalty", "GL chỉ ghi nhận 1 lần doanh thu/VAT/COGS; Nợ 111=4M, Nợ 112=6M; Loyalty = 1.000 điểm", "FAIL", "BUG-FIN-06 (Nhân đôi GL & cộng 1.400 điểm)"],
        ["BUS-O2C-04", "Order Expiration & Saga", "Tạo đơn SL 3 không thanh toán -> Quá hạn 5 phút -> Hủy tự động + thử hủy đồng thời (RowVersion)", "Đơn CANCELLED, QtyReserved về 0; luồng hủy thứ 2 nhận 409/400 (50009)", "BLOCKED", "Chờ Isolated QA DB"],
        ["BUS-O2C-05", "Payment Webhook IPN & Late Payment", "Gửi Webhook hợp lệ -> Gửi lặp ProviderEventId -> Gửi cho đơn đã CANCELLED", "Lần 1 đúng Org/COGS/VAT; lần 2 bỏ qua; lần 3 chuyển PAID_OUT_OF_STOCK", "FAIL", "BUG-SEC-04, BUG-SEC-05, BUG-FIN-07"],
        ["BUS-P2P-01", "Procure-to-Pay (PO -> Approval -> GRN -> AP)", "PO 200tr (>50tr) -> Duyệt 2 cấp -> Nhập kho 2 đợt -> Thử Over-Receiving -> Trả nợ NCC", "Bắt buộc duyệt 2 người khác nhau; MWAC đúng; chặn Over-Receiving đồng thời; AP chính xác", "FAIL", "BUG-PLT-01, BUG-DB-05, BUG-DB-03, BUG-PUR-01"],
        ["BUS-INV-01", "Warehouse Transfer 2-Step", "Xuất Kho A -> Kho B SL 10 (IN_TRANSIT) -> Xác nhận nhập Kho B -> Thử Complete lần 2", "Kho A giảm, Kho B tăng đúng 10, InTransit về 0; lần 2 bị chặn 400/409", "BLOCKED", "Chờ Isolated QA DB + BUG-MT-03"],
        ["BUS-INV-02", "Stocktaking & Adjustment", "Kiểm kê lệch (Hệ thống 10, Thực tế 8) -> Tạo điều chỉnh -> Thử chỉnh thấp hơn QtyReserved", "Tồn cập nhật về 8; chặn QtyOnHand < QtyReserved", "BLOCKED", "Chờ Isolated QA DB"],
        ["BUS-INV-03", "FEFO Lot & IMEI Warranty", "Nhập 2 lô còn hạn + 1 lô hết hạn -> Xuất FEFO -> Gán IMEI & tra cứu bảo hành (<6 ký tự vs 15 ký tự)", "FEFO ưu tiên hạn gần nhất, bỏ lô hết hạn; tra cứu <6 ký tự bị chặn 400", "BLOCKED", "Chờ Isolated QA DB (S08 chỉ là mirror test)"],
        ["BUS-CRM-01", "Ecosystem SSO & Loyalty Settlement", "Khách VIP Mobile đăng nhập PC (SSO), tích/tiêu điểm & bù trừ Settlement -> Thử vào Fashion (ISOLATED)", "SSO & Settlement khớp; cửa hàng ISOLATED chặn 401/403", "FAIL", "BUG-SEC-01, BUG-ORD-03"],
        ["BUS-ACC-01", "Manual GL, Trial Balance & P&L", "Post bút toán cân đối -> Lệch Nợ/Có -> Dòng vừa Nợ > 0 vừa Có > 0 -> Kiểm tra Trial Balance & P&L", "Chặn lệch & chặn dòng vừa Nợ vừa Có; P&L chuẩn TT200", "FAIL", "BUG-ACC-01 (Reproduced FIN05)"],
        ["BUS-PLT-01", "SaaS Subscription & Quota", "Gán gói STARTER (MaxWarehouses=2, MaxUsers=10) -> Tạo kho thứ 3 / user thứ 11 / vượt Storage", "Hệ thống chặn vượt hạn mức Quota", "FAIL", "BUG-PLT-02 (Chưa triển khai Quota)"],
        ["BUS-POS-01", "Formula POS (Vàng bạc / Cân ký)", "Chọn vàng 18K + công + VAT 10% -> Bấm Chốt đơn & Thu tiền", "Tạo đơn thành công qua POST /api/orders với VAT 10% chính xác", "FAIL", "BUG-FE-01 (HTTP 400 non-GUID), BUG-FIN-03 (Lệch VAT 100x)"],
        ["BUS-PWA-01", "Handheld PWA Offline Stock Count", "Tắt mạng -> Quét 3 SKU lưu queue -> Bật mạng -> Bấm Đồng bộ ngay -> Kiểm tra Shop_InventoryDb", "Đẩy đủ 3 phiếu kiểm kê thật vào DB (idempotent)", "FAIL", "BUG-PWA-01 (Đồng bộ giả, mất 100% dữ liệu)"]
    ]
    add_styled_table(
        doc,
        ["Mã TC", "Nghiệp vụ", "Kịch bản thực hiện", "Expected Result (Độc lập)", "Status", "Bug ID / Ghi chú"],
        bus_rows,
        col_widths=[0.85, 1.1, 1.65, 1.55, 0.65, 1.15],
        status_col_idx=4
    )

    # ==================== CHƯƠNG 5 ====================
    add_h1(doc, "CHƯƠNG 5. BỘ TEST CASE ĐỘ CHÍNH XÁC TÀI CHÍNH & KẾ TOÁN (FINANCIAL ORACLE)")
    add_para(doc, "Mọi bài kiểm tra tài chính được xác minh bằng bộ Financial Oracle độc lập (ERP.QaAuditTests & FinancialOracleRunnerAdapter) theo chuẩn Thông tư 200, VAS 02 và VAS 14:")

    fin_rows = [
        ["FIN-01", "Voucher Proration (7 dòng đa thuế suất)", "7 dòng lệch giá, VAT 0/5/8/10%, Voucher 150.000đ", "SUM(AllocatedDiscount) = 150.000,00đ (0.00 drift)", "Khớp tuyệt đối 150.000,00đ (0.00 drift)", "PASS", "—"],
        ["FIN-02", "Negative VAT Exploit", "1 iPhone 30tr, TaxRate = -50%", "Từ chối HTTP 400 (VAT trong [0..30])", "Chấp nhận -> VAT = -15tr, GrandTotal = 15tr (-50%!)", "FAIL", "BUG-FIN-01"],
        ["FIN-03", "LineDiscount > Gross", "Dòng 1: 100k giảm 250k; Dòng 2: 200k giảm 0", "Chặn giảm > giá trị dòng; SubTotal - Disc + Tax = GrandTotal", "300k - 250k + 20k = 70k != GrandTotal 220k (lệch 150k)", "FAIL", "BUG-FIN-02"],
        ["FIN-04", "Formula POS -> OrderService VAT", "Nhẫn vàng 10tr, TaxRate = 0.10 (10%)", "VAT = 1.000.000đ; GrandTotal = 11.000.000đ", "Chia thêm 100 -> VAT chỉ 10.000đ (thiếu 99% VAT!)", "FAIL", "BUG-FIN-03"],
        ["FIN-05", "Client Price Manipulation", "CUSTOMER gửi UnitPrice = 0 cho SKU 34,99tr", "Server tự tra giá từ Catalog, bỏ qua giá client", "OrderAppService chấp nhận UnitPrice = 0 -> mua 0đ!", "FAIL", "BUG-FIN-00"],
        ["FIN-06", "Exact COGS (Trả tiền trước Ship)", "Đơn 30tr (MWAC 21tr), thanh toán trước khi xuất kho", "GL ghi COGS đúng 21tr tại thời điểm xuất kho", "Ghi COGS giả 0.72 = 21,6tr (+600k); 12/12 dòng DB NULL", "FAIL", "BUG-FIN-04"],
        ["FIN-07", "MWAC nhập hàng tặng 0đ", "Tồn 10 @ 100k + nhập 10 @ 0đ", "MWAC mới = (1tr + 0) / 20 = 50.000đ", "SP bỏ qua vì @UnitCost > 0 -> giữ nguyên 100.000đ (+100%)", "FAIL", "BUG-FIN-05"],
        ["FIN-08", "Split Payment -> GL & Loyalty", "Đơn 10tr trả 2 đợt (4tr TM + 6tr CK)", "GL ghi 1 lần 511/3331/632; Loyalty = 1.000 điểm", "Bắn 2 OrderPaid -> GL nhân đôi (20tr), Loyalty 1.400 điểm", "FAIL", "BUG-FIN-06"],
        ["FIN-09", "Webhook Payment GL", "IPN 10,8tr (VAT 8%, COGS 7,5tr, STORE-FNB)", "Ghi đúng OrgId, VAT 800k, COGS 7,5tr", "Gửi OrgId=Empty, COGS=0, VAT cứng /11 = 981.818đ", "FAIL", "BUG-FIN-07"],
        ["FIN-10", "Trả hàng kế toán TT200", "Trả SP 11tr (VAT 1tr), COGS 8tr, mua TM 111", "Dr 521 10M, Dr 3331 1M / Cr 111 11M + Dr 156 / Cr 632 8M", "Chỉ ghi Dr 521 11M / Cr 112 11M (mất VAT & COGS!)", "FAIL", "BUG-ACC-02"],
        ["FIN-11", "Double-Entry Same-Line", "Dòng {Account: 111, Debit: 5M, Credit: 5M}", "Từ chối HTTP 400 (chỉ Nợ HOẶC Có)", "Chấp nhận -> thổi phồng số phát sinh Trial Balance", "FAIL", "BUG-ACC-01"],
        ["FIN-12", "FormulaPricingEngine Boundary", "2.345 kg x 319.500, hao hụt 3.5%, sơ chế 15k, VAT 8%", "GrandTotal tính đúng & biên âm throw exception", "Khớp 100% (FIN06 PASS)", "PASS", "—"],
        ["FIN-13", "Partial Return Rounding Drift", "SL 3 = 100.000đ; trả 3 lần mỗi lần 1 cái", "Tổng hoàn 3 lần = chính xác 100.000,00đ", "33.333,33 x 3 = 99.999,99đ (lệch ±0.01đ)", "FAIL", "BUG-FIN-08"],
        ["FIN-14", "Loyalty Earn vs Clawback", "Mua 105k (FLOOR=10đ); trả lại 105k", "Thu hồi tối đa đúng 10 điểm đã thưởng", "CEILING(105k/10k) = trừ 11 điểm (trừ lẹm ví khách!)", "FAIL", "BUG-FIN-09"]
    ]
    add_styled_table(
        doc,
        ["Mã TC", "Hạng mục tài chính", "Dữ liệu kiểm thử", "Expected (Oracle)", "Actual (Production)", "Status", "Bug ID"],
        fin_rows,
        col_widths=[0.6, 1.15, 1.15, 1.35, 1.45, 0.55, 0.7],
        status_col_idx=5
    )

    doc.add_page_break()

    # ==================== CHƯƠNG 6 ====================
    add_h1(doc, "CHƯƠNG 6. BỘ TEST CASE BẢO MẬT & CÔ LẬP ĐA TỔ CHỨC (SECURITY & MULTI-TENANT)")
    sec_rows = [
        ["SEC-01", "Multi-Tenant Isolation", "Khách ISOLATED (Fashion) gửi header X-Organization-Id: Jewelry", "Khóa cứng theo org_id trong JWT / trả 403", "Reproduced (SEC01): Middleware ghi đè thành Jewelry!", "FAIL", "BUG-SEC-01"],
        ["SEC-02", "Permission Revocation", "Thu hồi quyền order.orders.cancel -> dùng JWT cũ gọi API", "Trả 403 Forbidden ngay lập tức", "Reproduced (SEC02): Xóa cache làm handler tin lại JWT cũ!", "FAIL", "BUG-SEC-02"],
        ["SEC-03", "Session Revocation", "Force-logout (revoked_sid=true) -> gọi endpoint [Authorize] trơn", "Trả 401/403 trên 100% endpoint", "Reproduced (SEC03): Bỏ qua hoàn toàn kiểm tra revoked_sid!", "FAIL", "BUG-SEC-03"],
        ["SEC-04", "Webhook Replay", "Gửi POST /api/payments/webhook không có X-Webhook-Timestamp", "Trả 401 Unauthorized", "Reproduced (SEC04): Timestamp null trả true!", "FAIL", "BUG-SEC-04"],
        ["SEC-05", "Webhook HMAC Binding", "Gửi lại chữ ký HMAC cũ kèm Timestamp mới + check dev secret", "Trả 401 & Fail-Closed nếu thiếu secret", "Reproduced (SEC05): Timestamp không ký + hardcode dev secret", "FAIL", "BUG-SEC-05"],
        ["SEC-06", "Inventory BFLA & Cost Leak", "1) CUSTOMER gọi /reserve & /release; 2) Ẩn danh GET tồn kho", "1) Chặn 403; 2) Ẩn hoàn toàn AvgCost", "Reproduced (SEC06): Customer khóa sạch kho; lộ AvgCost!", "FAIL", "BUG-SEC-06"],
        ["SEC-07", "BOLA & Misconfigured Policy", "1) Staff Tenant A gọi Payments Tenant B; 2) Quyền .view ghi tiền", "1) Chặn 403; 2) Yêu cầu quyền write", "Reproduced (SEC07): Payments thiếu TenantContext; .view ghi tiền!", "FAIL", "BUG-SEC-07"],
        ["SEC-08", "Privilege Escalation", "Non-SYS_ADMIN gán vai trò SYS_ADMIN qua PUT /api/users/{id}/roles", "Privilege Ceiling chặn 403", "Reproduced (SEC08): Truyền mảng quyền rỗng -> cho phép!", "FAIL", "BUG-SEC-08"],
        ["SEC-09", "File Upload Stored XSS", "Upload evil.txt chứa <script> với Content-Type: text/html", "Kiểm tra magic bytes & ép MIME an toàn", "Reproduced (SEC09): Lưu & trả nguyên text/html -> Stored XSS!", "FAIL", "BUG-SEC-09"],
        ["SEC-10", "Hardcoded JWT Secret", "Chạy Production thiếu ERP_JWT_SECRET", "Fail-Closed (throw khi khởi động)", "Code Confirmed: In cảnh báo rồi dùng tiếp secret cứng!", "FAIL", "BUG-SEC-10"],
        ["SEC-11", "Catalog Cost Leak", "Ẩn danh gọi GET /api/products/{id} & /lookup", "Lược bỏ CostPrice/AvgCost", "Code Confirmed: Chỉ redact ở GetAll/GetPaged, sót 2 API này", "FAIL", "BUG-SEC-11"],
        ["SEC-12", "MFA Disable Guard", "Gọi POST /api/me/mfa/disable không cần mật khẩu/TOTP", "Bắt buộc xác thực lại mật khẩu/TOTP", "Reproduced (SEC07): Tắt MFA bằng 0 tham số", "FAIL", "BUG-SEC-12"],
        ["SEC-13", "Change Password Revoke", "Đổi mật khẩu -> kiểm tra Access Token cũ còn hiệu lực không", "Ghi revoked_sid vô hiệu token cũ", "Code Confirmed: Không ghi iam:revoked_sid vào cache", "FAIL", "BUG-SEC-13"],
        ["SEC-14", "Password Hash Policy", "Kiểm tra PBKDF2, Plaintext và Legacy SHA-256", "Chỉ chấp nhận PBKDF2", "Reproduced (SEC10): Chặn plaintext OK; Dev còn bật SHA-256", "PARTIAL", "BUG-SEC-14"],
        ["SEC-15", "Cross-Service Tenant BOLA", "Staff Tenant A thao tác Users/PO/AR/Inventory/Products Tenant B", "Lọc bắt buộc @OrganizationId từ JWT", "Code Confirmed: Lỗ hổng BOLA trên 6/9 services", "FAIL", "BUG-MT-01..04"],
        ["SEC-16", "SQL Server RLS", "Truy vấn Shop_CatalogDb.cat.Products với SESSION_CONTEXT NULL", "App luôn set sp_set_session_context", "Reproduced Live: 0 lời gọi trong API/; lộ 43.235 dòng!", "FAIL", "BUG-DB-01"],
        ["SEC-17", "ApiGateway Edge Protection", "Live probe /events (403), OWASP headers, >15MB (413), Chunked 16MB", "Cả 4 tiêu chí đạt", "Live Probed: (1)(2)(3) PASS; Chunked 16MB vượt rào OOM!", "FAIL", "BUG-GW-01"],
        ["SEC-18", "16-Port Web DoS & Headers", "Live probe GET /%E0%A4%A & kiểm tra OWASP headers 16 cổng", "Trả 400 không sập; đủ OWASP headers", "Live Probed: SẬP TOÀN BỘ 16 CỔNG! Thiếu headers 16/16!", "FAIL", "BUG-WEB-01/02"],
        ["SEC-19", "Client Price Tampering", "Gửi đơn hàng UnitPrice=0 / Discount=99%", "Server tính giá độc lập từ Catalog", "Code Confirmed: Tin hoàn toàn số liệu client gửi lên", "FAIL", "BUG-FIN-00"],
        ["SEC-20", "Existing Unit Test Quality", "Kiểm toán 74 bài test trong ERP.UnitTests", "100% test gọi production code thật", "Code Confirmed: 16/74 (21.6%) là fake/mirror tests!", "FAIL", "BUG-QA-01"]
    ]
    add_styled_table(
        doc,
        ["Mã TC", "Danh mục bảo mật", "Kịch bản kiểm thử", "Expected Result", "Actual & Bằng chứng", "Status", "Bug ID"],
        sec_rows,
        col_widths=[0.6, 1.05, 1.35, 1.15, 1.55, 0.55, 0.7],
        status_col_idx=5
    )

    # ==================== CHƯƠNG 7 ====================
    add_h1(doc, "CHƯƠNG 7. BỘ TEST CASE TOÀN VẸN CƠ SỞ DỮ LIỆU & STORED PROCEDURES")
    add_para(doc, "Kiểm chứng Read-Only trực tiếp trên 9 databases thuộc Shared SQL Server (bằng chứng: QA/reports/sql_readonly_integrity_audit.txt) kết hợp phân tích giao dịch/khóa của 26 Stored Procedures trọng yếu:")

    db_rows = [
        ["SQL-RO-01", "Cả 9 Databases", "Đối chiếu 100% SP gọi từ C# Repositories với sys.procedures", "0 SP bị thiếu", "0 missing SP (193 SP deployed, CONTRACT06 PASS)", "PASS"],
        ["SQL-RO-02", "Shop_IdentityDb", "100% mật khẩu user định dạng PBKDF2$ (0 plaintext/SHA-256)", "19/19 PBKDF2$", "19 PBKDF2, 0 Legacy, 0 Plaintext", "PASS"],
        ["SQL-RO-03", "Shop_IdentityDb", "Trigger TR_IAM_AuthAuditLogs_Immutable tồn tại & kích hoạt", "1 active trigger", "1 active trigger xác nhận trên DB", "PASS"],
        ["SQL-RO-04", "Shop_AccountingDb", "Tổng Nợ == Tổng Có trên toàn bộ JournalEntries, 0 dòng lỗi", "0 bút toán lệch", "3 bút toán (328.490.000 = 328.490.000), 0 lệch", "PASS"],
        ["SQL-RO-05", "Shop_InventoryDb", "QtyOnHand >= QtyReserved >= 0; AvgCost > 0 khi có tồn; 0 Outbox kẹt", "0 vi phạm, 0 kẹt", "0 âm tồn, NHƯNG 11 dòng AvgCost=0 có tồn > 0 & 18 Outbox Pending kẹt!", "FAIL"],
        ["SQL-RO-06", "Shop_OrderDb", "Refunded <= Paid; GrandTotal >= 0; có UnitCostSnapshot", "0 vi phạm, có COGS", "0 vi phạm thanh toán, NHƯNG 12/12 dòng đơn hàng có UnitCostSnapshot IS NULL!", "FAIL"],
        ["SQL-RO-07", "Purchase & CrmDb", "0 NULL OrganizationId; 0 overpaid AR/AP", "0 bản ghi lỗi", "0 NULL org, 0 overpaid AR/AP", "PASS"],
        ["SQL-RO-08", "Shop_CatalogDb", "SQL Server RLS chặn lộ dữ liệu khi SESSION_CONTEXT NULL", "Fail-closed / luôn set context", "Trả đủ 43.235 sản phẩm với context NULL; 0 lời gọi sp_set_session_context!", "FAIL"]
    ]
    add_styled_table(
        doc,
        ["Mã TC", "Database", "Nội dung kiểm chứng Read-Only", "Expected Invariant", "Actual Result (Live ADMIN)", "Status"],
        db_rows,
        col_widths=[0.75, 1.05, 1.65, 1.1, 1.8, 0.6],
        status_col_idx=5
    )

    add_h2(doc, "7.1. Các lỗi nghiêm trọng phát hiện ở tầng Stored Procedure & Concurrency")
    add_bullet(doc, "ord.usp_Order_Create & ord.usp_Payment_Record: Kiểm tra IdempotencyKey bên ngoài BEGIN TRAN -> 2 request trùng song song gây double reserve và SQL 2627 (HTTP 500).", "BUG-DB-04: ")
    add_bullet(doc, "ord.usp_Order_Ship_Create: C# gọi HTTP /issue sang InventoryService TRƯỚC khi vào khóa UPDLOCK của SP -> 2 request Ship đồng thời xuất kho 2 lần!", "BUG-CONC-02: ")
    add_bullet(doc, "inv.usp_Issue: Dùng UPDATE TOP(1) không ORDER BY và KHÔNG ghi InventoryDocuments / InventoryTxns / InventoryTxnLines -> sổ thẻ kho sai lệch hoàn toàn.", "BUG-DB-02: ")
    add_bullet(doc, "pur.usp_PurchaseOrder_RecordReceipt: Đặt SELECT WITH (UPDLOCK, HOLDLOCK) NGOÀI BEGIN TRAN -> mất khóa trước khi cập nhật, lọt Over-Receiving khi nhập hàng đồng thời!", "BUG-DB-05: ")
    add_bullet(doc, "inv.usp_ReceiptPO_Create: Cập nhật MWAC bằng CURSOR không UPDLOCK/ORDER BY (dễ deadlock/lost update) và bỏ qua tính MWAC khi @UnitCost = 0.", "BUG-DB-03 / BUG-FIN-05: ")

    doc.add_page_break()

    # ==================== CHƯƠNG 8 ====================
    add_h1(doc, "CHƯƠNG 8. KẾT QUẢ THỰC THI FULL STACK TRỰC TIẾP & BẰNG CHỨNG CHỤP MÀN HÌNH")
    add_para(doc, "Đội ngũ đã trực tiếp khởi chạy toàn bộ Full Stack ERP ELITE (10 Microservices + 16 Cổng Web + Shared SQL Server Read-Only) cùng Nền tảng QA Tự động (ERP.QA.Api :5200 + QA Dashboard :5273) thông qua script QA/scripts/start-full-qa-stack.ps1 và QA/scripts/verify-full-stack-live.mjs.")

    fs_rows = [
        ["FS-01", "Dynamic Service Discovery", "GET /api/qa/service-catalog", "Khám phá đúng 10 ERP services + 8 Storefronts + 8 Admin Portals từ 4 tệp cấu hình thật (0 service ảo)", "PASS"],
        ["FS-02", "QA Doctor Full Stack", "qa.ps1 doctor", "28/32 ONLINE (10/10 Backend, 16/16 Portals, Shared SQL, Chrome); báo trung thực 4 mục OFFLINE/MISSING (Redis, RabbitMQ, Meilisearch, k6)", "PASS"],
        ["FS-03", "Worker OS PID Liveness", "GET /api/qa/workers", "Chính xác 1 Worker thật đang chạy (qa-api-worker-ADMIN-32100/3240), 0 worker ảo, heartbeat sống", "PASS"],
        ["FS-04", "AutoStart Smoke Run", "TestRunId: 9d20e6f8-a626-4d14-ad94-92cf53ea866c", "COMPLETED trong 15,5s: 78 PASS / 0 FAIL / 0 BLOCKED (74 xUnit .trx + ApiGateway :5100 + Shared SQL + Chrome Storefront Journey 5/5 assertions + Video .webm 1.13MB + Trace .zip 5.47MB)", "PASS"],
        ["FS-05", "16 Portals + Gateway Security", "TestRunId: e85bec0f-06db-4699-84ca-70b155fabfe7", "Playwright Chrome xác minh 16/16 cổng Storefront (:5001–:5008) & Admin (:6001–:6008) render sạch + Gateway OWASP & /events PASS", "PASS"],
        ["FS-06", "Chained O2C & AI Agent", "O2C: c7ba213b-... / AI: 88954cd0-...", "O2C bắt đúng lỗi thật trên ADMIN (12/12 NULL UnitCostSnapshot, 18 Outbox Pending) -> tự đề xuất Defect; AI Agent chạy 6 bước thật (4 PASS, 2 PRODUCT_BUG, 9 artifacts)", "PASS"],
        ["FS-07", "Empty Test Guard", "POST /api/qa/autonomous/start (module không tồn tại)", "Trả trung thực NO_EXECUTABLE_TESTS thay vì báo thành công giả", "PASS"],
        ["FS-08", "Live Execution Center UI", "Playwright capture QA Dashboard", "Hiển thị READY_FULL_STACK (10/10 backend, 16/16 portals), SSE: CONNECTED, 104 live runtime log events, links tải bằng chứng SHA-256", "PASS"]
    ]
    add_styled_table(
        doc,
        ["Mã", "Hạng mục kiểm chứng Live", "Lệnh / TestRunId", "Kết quả thực tế đo được", "Status"],
        fs_rows,
        col_widths=[0.55, 1.35, 1.55, 2.9, 0.6],
        status_col_idx=4
    )

    add_h2(doc, "8.1. Chi tiết Luồng Người dùng Storefront do Chrome Playwright Thực thi Thật")
    add_styled_table(
        doc,
        ["Bước", "Hành động Chrome Playwright thật", "Assertion & Kết quả thực tế", "Status"],
        [
            ["1", "Mở trang chủ ELITE Mobile (http://127.0.0.1:5001)", "HTTP 200, rootLen = 44.335 ký tự, tải danh sách sản phẩm thật từ ProductService :5102", "PASS"],
            ["2", "Nhập từ khóa tìm kiếm sản phẩm", "Điền \"iPhone\" vào ô tìm kiếm thật -> inputValue = \"iPhone\"", "PASS"],
            ["3", "Mở trang chi tiết sản phẩm", "Mở URL thật http://127.0.0.1:5001/products/40000000-0000-0000-0000-000000000103, 0 lỗi JS", "PASS"],
            ["4", "Thao tác giỏ hàng an toàn phía client", "Bấm nút \"Thêm vào giỏ\" (localStorage cart, 0 ghi DB ADMIN), 0 lỗi JS", "PASS"],
            ["5", "Kiểm tra Console, Network & Lưu bằng chứng", "0 pageerror, 0 network 5xx; lưu 2 ảnh .png, Trace .zip (5.47MB) & Video .webm (1.13MB)", "PASS"]
        ],
        col_widths=[0.45, 2.25, 3.65, 0.6],
        status_col_idx=3
    )

    # Embed real screenshots!
    if IMG_DASHBOARD.exists():
        add_h2(doc, "8.2. Bằng chứng Ảnh chụp Màn hình Thực tế — Live Execution Center Dashboard")
        p_img1 = doc.add_paragraph()
        p_img1.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_img1.add_run().add_picture(str(IMG_DASHBOARD), width=Inches(6.6))
        cap1 = doc.add_paragraph("Hình 1: Giao diện Live Execution Center đang chạy thực tế (READY_FULL_STACK, 28/32 ONLINE, 1 Worker Online, SSE: CONNECTED, 104 dòng log runtime thật). Nguồn: QA/reports/qa_dashboard_fullstack_live.png")
        cap1.alignment = WD_ALIGN_PARAGRAPH.CENTER
        cap1.runs[0].italic = True
        cap1.runs[0].font.size = Pt(8.5)
        cap1.runs[0].font.color.rgb = MUTED

    if IMG_STOREFRONT.exists():
        doc.add_page_break()
        add_h2(doc, "8.3. Bằng chứng Ảnh chụp Màn hình Thực tế — Storefront ELITE Mobile (:5001) do Playwright Điều khiển")
        p_img2 = doc.add_paragraph()
        p_img2.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_img2.add_run().add_picture(str(IMG_STOREFRONT), width=Inches(6.6))
        cap2 = doc.add_paragraph("Hình 2: Trang chủ Storefront ELITE Mobile (:5001) tải dữ liệu trực tiếp từ ApiGateway (:5100) -> ProductService (:5102) -> Shared SQL Server, do Chrome Playwright chụp tự động trong luồng kiểm thử. Nguồn: QA/reports/erp_storefront_homepage_live.png")
        cap2.alignment = WD_ALIGN_PARAGRAPH.CENTER
        cap2.runs[0].italic = True
        cap2.runs[0].font.size = Pt(8.5)
        cap2.runs[0].font.color.rgb = MUTED

    doc.add_page_break()

    # ==================== CHƯƠNG 9 ====================
    add_h1(doc, "CHƯƠNG 9. SỔ ĐĂNG KÝ LỖI TỔNG HỢP (BUG REGISTER — 39 LỖI)")
    add_para(doc, "Toàn bộ 39 lỗi được phân loại độc lập theo Mức độ nghiêm trọng (Severity) và Độ ưu tiên (Priority), phân biệt rõ lỗi đã tái hiện trực tiếp [REPRODUCED], lỗi xác nhận từ mã nguồn/SQL [CODE-ANALYSIS] và tính năng thiếu [MISSING-FEATURE].")

    add_styled_table(
        doc,
        ["Mức độ (Severity)", "Số lượng", "Danh sách Bug ID"],
        [
            ["Blocker (Chặn phát hành)", "6", "BUG-FIN-00, BUG-FIN-03, BUG-FE-01, BUG-FIN-06, BUG-WEB-01, BUG-PWA-01"],
            ["Critical (Nghiêm trọng)", "13", "BUG-SEC-01..10, BUG-MT-01, BUG-MT-02, BUG-ACC-02"],
            ["Major (Lớn)", "12", "BUG-FIN-01, BUG-FIN-02, BUG-FIN-04, BUG-FIN-05, BUG-FIN-07, BUG-ACC-01, BUG-GW-01, BUG-DB-01, BUG-DB-02, BUG-DB-03, BUG-DB-05, BUG-DIST-01"],
            ["Minor (Nhỏ)", "7", "BUG-ORD-01, BUG-PLT-01, BUG-PLT-02, BUG-SEC-11, BUG-SEC-12, BUG-WEB-02, BUG-QA-01"],
            ["Trivial (Rất nhỏ)", "1", "BUG-DB-06 (sai chính tả cột LineNumte trong acc.JournalLines)"],
            ["TỔNG CỘNG", "39", "19 lỗi Blocker/Critical (P0) — KHÔNG ĐẠT PRODUCTION READY"]
        ],
        col_widths=[1.75, 0.8, 4.4],
        status_col_idx=0
    )

    add_h2(doc, "9.1. Danh mục Chi tiết 19 Lỗi Blocker & Critical (Bắt buộc Vá trước Go-Live)")
    bc_rows = [
        ["BUG-FIN-00", "Blocker", "OrderService", "[CODE-ANALYSIS]", "POST /api/orders tin UnitPrice/Discount từ client -> khách đặt mua hàng giá 0 VND.", "Tra cứu giá & voucher ở server; cấm CUSTOMER ghi đè giá."],
        ["BUG-FIN-03 / FE-01", "Blocker", "WEB + Order", "[REPRODUCED]", "FormulaPosPage gửi string non-GUID (HTTP 400 100%) & lệch đơn vị VAT 100x (mất 99% thuế VAT).", "Dùng Guid thật & đồng nhất đơn vị thuế suất (10 vs 0.10)."],
        ["BUG-FIN-06", "Blocker", "Order+Acc+CRM", "[CODE-ANALYSIS]", "Split Payment bắn nhiều OrderPaid mang toàn bộ GrandTotal -> nhân đôi GL & thổi phồng Loyalty.", "Tách PaymentCaptured (delta) và OrderInvoiced (1 lần/đơn)."],
        ["BUG-WEB-01", "Blocker", "WEB Server", "[REPRODUCED LIVE]", "1 request GET /%E0%A4%A gây URIError chưa bắt -> sập toàn bộ 16 cổng Web!", "Bọc try/catch decodeURIComponent trả HTTP 400 + path guard."],
        ["BUG-PWA-01", "Blocker", "Handheld PWA", "[REPRODUCED]", "Offline Sync chỉ gọi GET getBalances rồi báo thành công giả -> mất 100% dữ liệu kiểm kho!", "Gọi API ghi thật createAdjustment kèm clientMutationId."],
        ["BUG-SEC-01", "Critical", "BuildingBlocks", "[REPRODUCED]", "Khách ISOLATED spoof header X-Organization-Id vượt rào sang cửa hàng khác.", "Chỉ cho đổi org với ECOSYSTEM_SSO cùng hệ sinh thái."],
        ["BUG-SEC-02", "Critical", "IAM + AuthZ", "[REPRODUCED]", "Thu hồi quyền gọi RemoveAsync cache -> handler thấy null liền tin lại JWT cũ!", "Write-through snapshot mới vào Redis với TTL >= AccessToken."],
        ["BUG-SEC-03", "Critical", "BuildingBlocks", "[REPRODUCED]", "Endpoint [Authorize] trơn bỏ qua hoàn toàn kiểm tra iam:revoked_sid (force-logout vô hiệu).", "Kiểm tra revoked_sid ngay tại JwtBearerEvents.OnTokenValidated."],
        ["BUG-SEC-04 / 05", "Critical", "OrderService", "[REPRODUCED]", "Webhook bỏ trống Timestamp vẫn pass; Timestamp không nằm trong HMAC; có dev secret cứng.", "Bắt buộc Timestamp trong chuỗi ký HMAC & fail-closed secret."],
        ["BUG-SEC-06", "Critical", "InventoryService", "[REPRODUCED]", "CUSTOMER gọi trực tiếp /reserve khóa sạch kho toàn chuỗi; endpoint ẩn danh lộ AvgCost.", "Khóa /reserve cho internal.system; tạo DTO ẩn danh bỏ AvgCost."],
        ["BUG-SEC-07", "Critical", "Order/CRM/Plt", "[REPRODUCED]", "PaymentsController thiếu TenantContext; AdjustLoyalty/PayDebt/Workflows.Submit dùng quyền .view!", "Thêm TenantContext check & tách quyền ghi (.manage/.submit)."],
        ["BUG-SEC-08", "Critical", "IdentityService", "[REPRODUCED]", "UpdateUserRoles truyền mảng quyền rỗng vào PrivilegeCeiling -> leo thang lên SYS_ADMIN!", "Nạp đủ quyền của RoleIds & chặn non-SYS_ADMIN gán system role."],
        ["BUG-SEC-09", "Critical", "PlatformService", "[REPRODUCED]", "Upload tệp lưu nguyên Content-Type client -> Stored XSS khi download.", "Kiểm tra magic bytes, map MIME cố định, thêm Content-Disposition."],
        ["BUG-SEC-10", "Critical", "BuildingBlocks", "[CODE-ANALYSIS]", "Hardcoded JWT secret fallback vẫn chạy ở Production nếu thiếu biến môi trường.", "Throw InvalidOperationException (Fail-Closed) khi không phải Dev."],
        ["BUG-MT-01..04", "Critical", "6 Microservices", "[CODE-ANALYSIS]", "BOLA xuyên tenant trên Users, Roles, POs, Suppliers, AR Debts, Products, Inventory, Workflows.", "Bắt buộc lọc @OrganizationId từ JWT trong mọi SP & Controller."],
        ["BUG-ACC-02", "Critical", "AccountingDb", "[CODE-ANALYSIS]", "acc.usp_Event_PostOrderReturned thiếu đảo VAT 3331, thiếu hoàn nhập 156/632, hardcode TK 112.", "Truyền đủ NetReturn, VatReturn, CogsReturn, PaymentMethod."]
    ]
    add_styled_table(
        doc,
        ["Bug ID", "Severity", "Module", "Loại", "Mô tả lỗi & Tác động", "Khuyến nghị khắc phục"],
        bc_rows,
        col_widths=[0.95, 0.65, 0.85, 0.9, 1.95, 1.65],
        status_col_idx=1
    )

    add_h2(doc, "9.2. Tóm tắt 20 Lỗi Major, Minor & Trivial")
    mm_rows = [
        ["BUG-FIN-01 / 02", "Major", "OrderService", "Chấp nhận VAT âm (-50%) & LineDiscount > Gross làm lệch phương trình GrandTotal."],
        ["BUG-FIN-04 / 05 / 07", "Major", "Order & Inventory", "COGS giả 0.72 khi trả tiền trước Ship (12/12 DB NULL); MWAC bỏ qua hàng tặng 0đ (11 dòng AvgCost=0); Webhook ghi OrgId=Empty & COGS=0."],
        ["BUG-ACC-01", "Major", "AccountingService", "Chấp nhận 1 dòng bút toán đồng thời có Debit > 0 và Credit > 0 (thổi phồng Trial Balance)."],
        ["BUG-GW-01", "Major", "ApiGateway", "Transfer-Encoding: chunked (16MB) vượt rào 15MB vào RAM gây OOM DoS (đã tái hiện live)."],
        ["BUG-DB-01 / 02 / 03 / 05", "Major", "Catalog/Inv/Pur", "SQL RLS chưa nối sp_set_session_context; usp_Issue không ghi sổ thẻ kho; GRN thiếu lock MWAC; PO RecordReceipt đặt UPDLOCK ngoài BEGIN TRAN."],
        ["BUG-DIST-01", "Major", "Order & Inventory", "OutboxRelayWorker nuốt lỗi HTTP đánh dấu Processed giả; InventoryService kẹt 18 Outbox Pending vì thiếu worker."],
        ["BUG-ORD-01 / PLT-01 / 02", "Minor", "Order & Platform", "Trả hàng 1 phần khóa cứng RETURNED; Workflow thiếu SoD; SaaS Quota chưa thực thi."],
        ["BUG-SEC-11 / 12 / WEB-02 / QA-01", "Minor", "Multi-Module", "Sót redact Cost ở GetById/Lookup; tắt MFA không cần mật khẩu; 16 cổng web thiếu OWASP headers; 16/74 existing unit tests là fake tests."],
        ["BUG-DB-06", "Trivial", "AccountingDb", "Lỗi chính tả tên cột LineNumte thay vì LineNote trong acc.JournalLines & TVP."]
    ]
    add_styled_table(
        doc,
        ["Nhóm Bug ID", "Severity", "Module", "Tóm tắt khiếm khuyết"],
        mm_rows,
        col_widths=[1.45, 0.7, 1.15, 3.65],
        status_col_idx=1
    )

    doc.add_page_break()

    # ==================== CHƯƠNG 10 & 11 ====================
    add_h1(doc, "CHƯƠNG 10. TỔNG HỢP PASS / FAIL / BLOCKED & RỦI RO TỒN ĐỌNG")
    add_styled_table(
        doc,
        ["Tầng / Phạm vi kiểm thử", "Tổng", "PASS", "FAIL (Xác nhận lỗi)", "BLOCKED / NOT RUN", "Ghi chú minh bạch"],
        [
            ["Existing Unit Tests (ERP.UnitTests)", "74", "58 thật (+16 mirror)", "0 (16 gắn cờ fake)", "0", "16/74 là fake/mirror test (BUG-QA-01)"],
            ["Static Verify & Lint (verify-project / ESLint)", "5", "5", "0", "0", "0 Warning, 0 Error, 0 Inline T-SQL"],
            ["Independent QA Audit (ERP.QaAuditTests)", "23", "8 chuẩn đạt", "15 bug-repro", "0", "Tái hiện 15 lỗi trên assembly thật"],
            ["SQL Read-Only Integrity (9 DBs ADMIN)", "8", "5", "3", "0", "Fail: AvgCost=0/Outbox, NULL COGS, RLS"],
            ["Live ApiGateway Security Probe", "8", "7", "1", "0", "Fail: BUG-GW-01 (Chunked 16MB)"],
            ["Live 16-Port Web + Playwright Journey", "22", "20 (gồm 16/16 ports + 5/5 journey)", "2", "0", "Fail: BUG-WEB-01 (DoS), BUG-WEB-02 (Headers)"],
            ["QA Platform v2.1 Self-Tests + Live Checks", "24", "24 (9 unit + 15 live)", "0", "0", "100% PASS (kèm video, trace, screenshot)"],
            ["Isolated SQL Write / Concurrency / Deadlock", "25", "0", "0", "25 BLOCKED", "Chờ seed DB cô lập trên ADMIN\\MSSQLSERVER25"],
            ["k6 Performance / 50-VU Anti-Oversell / Chaos", "6", "0", "0", "6 BLOCKED", "Chưa cài k6; Docker Redis/RabbitMQ/Meili tắt"],
            ["User Acceptance Testing (UAT)", "6", "0", "0", "6 NOT RUN", "Thực hiện sau khi vá 19 lỗi P0"]
        ],
        col_widths=[1.85, 0.5, 1.15, 1.0, 1.0, 1.45]
    )

    add_h1(doc, "CHƯƠNG 11. KẾT LUẬN PRODUCTION READINESS & LỘ TRÌNH KHẮC PHỤC (3 SPRINT)")
    add_callout(
        doc,
        "PHÁN QUYẾT RELEASE QUALITY GATE: NO-GO (CHẶN TRIỂN KHAI PRODUCTION)",
        [
            "Theo chính sách Quality Gate Policy (QGP-v1.0): KHÔNG ĐƯỢC PHÉP GO hoặc CONDITIONAL GO khi còn bất kỳ lỗi Blocker/Critical mở nào ảnh hưởng đến Tiền, Thuế, Sổ cái Kế toán, Tồn kho, Bảo mật hoặc Đa tổ chức.",
            "Hiện trạng: 6 Blocker mở + 13 Critical mở + 31 bài test Write Concurrency/Load/Chaos đang BLOCKED."
        ],
        bg_hex=HEX_FAIL_BG, border_hex="DC2626", title_rgb=RED
    )

    add_styled_table(
        doc,
        ["Giai đoạn", "Trọng tâm khắc phục", "Tiêu chí thoát (Exit Criteria)"],
        [
            ["Sprint 1 (P0 Khẩn cấp)", "Vá toàn bộ 6 Blocker & 13 Critical: Server-side pricing (BUG-FIN-00), Formula POS GUID & VAT (BUG-FIN-03/FE-01), tách sự kiện Split Payment (BUG-FIN-06), sửa trả hàng TT200 (BUG-ACC-02), vá 1-request Web DoS (BUG-WEB-01), làm thật Handheld Sync (BUG-PWA-01), vá toàn bộ Multi-Tenant BOLA, Cache Revocation, revoked_sid, Privilege Ceiling, Webhook HMAC, Stored XSS, Fail-Closed JWT.", "0 Blocker mở; 0 Critical mở; 100% bài test tái hiện lỗi trong ERP.QaAuditTests chuyển xanh theo chuẩn mới."],
            ["Sprint 2 (Data & Distributed)", "Đưa UPDLOCK vào trong BEGIN TRAN (Purchase GRN), ghi InventoryTxnLines ở usp_Issue, khóa MWAC + Idempotency ở ReceiptPO, sửa OutboxRelayWorker không nuốt lỗi + thêm Outbox Worker cho InventoryService, nối sp_set_session_context cho SQL RLS, vá Chunked 15MB trên ApiGateway.", "0 Outbox Pending kẹt; 0 dòng NULL UnitCostSnapshot; 0 lỗ hổng concurrency trên isolated SQL."],
            ["Sprint 3 (Re-Audit & Go-Live)", "Seed DB QA cô lập (ADMIN\\MSSQLSERVER25 hoặc Docker :1434), bật Docker Redis/RabbitMQ/Meilisearch, cài k6, thay thế 16 fake unit tests, chạy full isolated_sp_and_concurrency_suite.sql + k6 6 kịch bản + Playwright 16 cổng + UAT.", "Quality Gate trả GO; 0 Blocker/Critical; 0 lỗi tải 50-VU oversell; ký duyệt Production Readiness."]
        ],
        col_widths=[1.25, 3.6, 2.1]
    )

    # ==================== CHƯƠNG 12 ====================
    add_h1(doc, "CHƯƠNG 12. HƯỚNG DẪN VẬN HÀNH NHANH HỆ THỐNG QA TỰ ĐỘNG & DANH MỤC BẰNG CHỨNG")
    add_para(doc, "Các lệnh PowerShell 5.1+ chạy trực tiếp từ thư mục gốc của repository:")
    add_bullet(doc, "powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode FULL_STACK -NoBuild -HeadedBrowser -SlowMoMs 300", "Khởi chạy Full Stack + Xem Chrome tự thao tác: ")
    add_bullet(doc, "powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -Mode FULL_SYSTEM_AUDIT -NoBuild", "Chạy Full System Audit: ")
    add_bullet(doc, "powershell -ExecutionPolicy Bypass -File QA/scripts/qa.ps1 doctor | discover | smoke -Sync | run -Suite OrderToCash -Sync | status | report", "Điều khiển qua CLI không cần trình duyệt: ")
    add_bullet(doc, "powershell -ExecutionPolicy Bypass -File QA/scripts/start-full-qa-stack.ps1 -StopAll", "Tắt sạch toàn bộ ERP + QA Stack: ")

    add_h2(doc, "12.1. Danh mục Tệp Bằng chứng Đính kèm trong Thư mục QA/reports/")
    add_styled_table(
        doc,
        ["Tên tệp bằng chứng", "Nội dung xác minh"],
        [
            ["qa_audit_dotnet_results.trx", "23/23 bài kiểm toán độc lập ERP.QaAuditTests (Financial, Security, Contract)"],
            ["qa_platform_self_tests.trx", "9/9 tự kiểm chứng nền tảng QA (EnvironmentGuard, RBAC, QualityGate, TRX, Tamper)"],
            ["qa_fullstack_live_verification.json", "8/8 kiểm chứng Full Stack (10 ERP Services + 16 Web Portals + Worker + Runners)"],
            ["qa_doctor_fullstack_output.txt", "Log QA Doctor thực tế (28/32 ONLINE, 4 mục OFFLINE/NOT_INSTALLED trung thực)"],
            ["qa_dashboard_fullstack_live.png", "Ảnh chụp màn hình Live Execution Center đang chạy thực tế"],
            ["erp_storefront_homepage_live.png", "Ảnh chụp màn hình Storefront ELITE Mobile (:5001) do Chrome Playwright chụp"],
            ["erp_storefront_journey_trace.zip", "Playwright Trace 2.92MB (mở bằng npx playwright show-trace)"],
            ["erp_storefront_journey_video.webm", "Video quay thật Chrome chạy luồng trang chủ -> tìm iPhone -> chi tiết -> thêm giỏ (1.13MB)"],
            ["o2c_chained_sql_business_evidence.json", "Bằng chứng đối soát liên DB chuỗi Order-to-Cash trên Shared SQL Server"],
            ["sql_readonly_integrity_audit.txt", "Bằng chứng kiểm toán Read-Only toàn bộ 9 databases & 193 Stored Procedures"]
        ],
        col_widths=[2.65, 4.3]
    )

    OUT_DOCX.parent.mkdir(parents=True, exist_ok=True)
    doc.save(str(OUT_DOCX))
    print(f"[OK] Generated Word document: {OUT_DOCX} ({OUT_DOCX.stat().st_size:,} bytes)")


if __name__ == "__main__":
    build_document()
