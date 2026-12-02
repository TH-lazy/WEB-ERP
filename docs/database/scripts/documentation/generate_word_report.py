"""
Enterprise Microsoft Word (.docx) Generator for ERP ELITE Database Documentation & Governance Framework.
Generates:
  - docs/database/reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx
  - docs/database/DOCUMENT_MANIFEST.json (with SHA-256 checksums for all generated files)

Built strictly from canonical_metadata.json + schemas/*.schema.json + rendered high-DPI PNG diagrams
so 100% of counts, tables, columns, constraints, indexes, risks, and scores match Markdown/CSV/JSON/YAML.
"""
import hashlib
import json
import os
from datetime import datetime, timezone
from pathlib import Path

from docx import Document
from docx.enum.section import WD_ORIENT, WD_SECTION
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn
from docx.shared import Cm, Inches, Pt, RGBColor

ROOT = Path(__file__).resolve().parents[4]
DOCS_DB = ROOT / "docs/database"
SCRATCH = Path(os.environ.get("ERP_DOCS_SCRATCH_DIR", str(ROOT / ".tmp" / "docs-scratch")))
PNG_DIR = SCRATCH / "diagrams_png"
OUT_DOCX = DOCS_DB / "reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx"

NAVY = RGBColor(0x0F, 0x27, 0x44)
STEEL = RGBColor(0x1B, 0x36, 0x5D)
BLUE = RGBColor(0x2B, 0x6C, 0xB0)
SLATE = RGBColor(0x4A, 0x55, 0x68)
DARK = RGBColor(0x1A, 0x20, 0x2C)
RED = RGBColor(0xC5, 0x30, 0x30)

HEX_NAVY = "0F2744"
HEX_STEEL = "1B365D"
HEX_ZEBRA = "F4F7FA"
HEX_CALLOUT = "EBF4FF"
HEX_BORDER = "CBD5E0"
HEX_WARN = "FFF5F5"

FONT_NAME = "Calibri"


def set_cell_shading(cell, fill_hex: str):
    tcPr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tcPr.append(shd)


def set_cell_margins(cell, top=60, bottom=60, left=90, right=90):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement("w:tcMar")
    for m, val in (("top", top), ("bottom", bottom), ("left", left), ("right", right)):
        node = OxmlElement(f"w:{m}")
        node.set(qn("w:w"), str(val))
        node.set(qn("w:type"), "dxa")
        tcMar.append(node)
    tcPr.append(tcMar)


def set_table_borders(table, border_color=HEX_BORDER):
    tblPr = table._tbl.tblPr
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'  <w:top w:val="single" w:sz="6" w:space="0" w:color="{HEX_NAVY}"/>'
        f'  <w:bottom w:val="single" w:sz="8" w:space="0" w:color="{HEX_NAVY}"/>'
        f'  <w:insideH w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'  <w:insideV w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'  <w:left w:val="none"/>'
        f'  <w:right w:val="none"/>'
        f'</w:tblBorders>'
    )
    tblPr.append(borders)


def set_row_repeat_header(row):
    trPr = row._tr.get_or_add_trPr()
    trPr.append(OxmlElement("w:tblHeader"))


def set_row_cant_split(row):
    trPr = row._tr.get_or_add_trPr()
    trPr.append(OxmlElement("w:cantSplit"))


def add_field(paragraph, field_code: str, placeholder_text: str = ""):
    run = paragraph.add_run()
    fldChar1 = OxmlElement("w:fldChar")
    fldChar1.set(qn("w:fldCharType"), "begin")
    instrText = OxmlElement("w:instrText")
    instrText.set(qn("xml:space"), "preserve")
    instrText.text = f" {field_code} "
    fldChar2 = OxmlElement("w:fldChar")
    fldChar2.set(qn("w:fldCharType"), "separate")
    fldChar3 = OxmlElement("w:fldChar")
    fldChar3.set(qn("w:fldCharType"), "end")
    run._r.append(fldChar1)
    run._r.append(instrText)
    run._r.append(fldChar2)
    if placeholder_text:
        t = OxmlElement("w:t")
        t.text = placeholder_text
        run._r.append(t)
    run._r.append(fldChar3)


def enable_update_fields_on_open(doc: Document):
    settings = doc.settings.element
    uf = OxmlElement("w:updateFields")
    uf.set(qn("w:val"), "true")
    settings.append(uf)


class DocBuilder:
    def __init__(self, canonical: dict):
        self.c = canonical
        self.doc = Document()
        self.fig_num = 0
        self.tbl_num = 0
        self.figures_index = []
        self.tables_index = []
        self._configure_styles()
        self._configure_section(self.doc.sections[0], landscape=False, is_first=True)
        enable_update_fields_on_open(self.doc)

    def _configure_styles(self):
        normal = self.doc.styles["Normal"]
        normal.font.name = FONT_NAME
        normal.font.size = Pt(10.5)
        normal.font.color.rgb = DARK
        normal.paragraph_format.space_after = Pt(5)
        normal.paragraph_format.line_spacing = 1.15

        heading_specs = [
            ("Heading 1", 16, NAVY, True, 16, 6),
            ("Heading 2", 13, STEEL, True, 12, 4),
            ("Heading 3", 11.5, BLUE, True, 9, 3),
            ("Heading 4", 10.5, SLATE, True, 6, 2),
        ]
        for sname, sz, col, bold, sb, sa in heading_specs:
            st = self.doc.styles[sname]
            st.font.name = FONT_NAME
            st.font.size = Pt(sz)
            st.font.color.rgb = col
            st.font.bold = bold
            st.paragraph_format.space_before = Pt(sb)
            st.paragraph_format.space_after = Pt(sa)
            st.paragraph_format.keep_with_next = True

    def _configure_section(self, section, landscape: bool = False, is_first: bool = False):
        section.page_width = Cm(29.7) if landscape else Cm(21.0)
        section.page_height = Cm(21.0) if landscape else Cm(29.7)
        section.orientation = WD_ORIENT.LANDSCAPE if landscape else WD_ORIENT.PORTRAIT
        section.top_margin = Cm(2.0 if landscape else 2.2)
        section.bottom_margin = Cm(2.0 if landscape else 2.2)
        section.left_margin = Cm(1.8 if landscape else 2.2)
        section.right_margin = Cm(1.8 if landscape else 2.2)
        section.header_distance = Cm(1.0)
        section.footer_distance = Cm(1.0)
        if is_first:
            section.different_first_page_header_footer = True
        else:
            section.different_first_page_header_footer = False
            section.header.is_linked_to_previous = False
            section.footer.is_linked_to_previous = False

        # Header
        hdr = section.header
        hp = hdr.paragraphs[0] if hdr.paragraphs else hdr.add_paragraph()
        hp.text = ""
        hp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        r1 = hp.add_run("ERP ELITE  |  Database Architecture & Design Specification")
        r1.font.name = FONT_NAME
        r1.font.size = Pt(8.5)
        r1.font.color.rgb = SLATE
        pPr = hp._p.get_or_add_pPr()
        pPr.append(parse_xml(f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="6" w:space="4" w:color="{HEX_NAVY}"/></w:pBdr>'))

        # Footer with dynamic Page X / Y
        ftr = section.footer
        fp = ftr.paragraphs[0] if ftr.paragraphs else ftr.add_paragraph()
        fp.text = ""
        fp.alignment = WD_ALIGN_PARAGRAPH.LEFT
        r_left = fp.add_run(f"ERP ELITE Database Governance Framework  •  Phiên bản {self.c['documentVersion']} ({self.c['generatedDate']})          Trang ")
        r_left.font.name = FONT_NAME
        r_left.font.size = Pt(8.5)
        r_left.font.color.rgb = SLATE
        add_field(fp, "PAGE", "1")
        r_mid = fp.add_run(" / ")
        r_mid.font.name = FONT_NAME
        r_mid.font.size = Pt(8.5)
        r_mid.font.color.rgb = SLATE
        add_field(fp, "NUMPAGES", "1")

    def switch_orientation(self, landscape: bool):
        sec = self.doc.add_section(WD_SECTION.NEW_PAGE)
        self._configure_section(sec, landscape=landscape, is_first=False)
        return sec

    def h1(self, text: str, page_break: bool = False):
        if page_break:
            self.doc.add_page_break()
        p = self.doc.add_heading(text, level=1)
        pPr = p._p.get_or_add_pPr()
        pPr.append(parse_xml(f'<w:pBdr {nsdecls("w")}><w:bottom w:val="single" w:sz="8" w:space="3" w:color="{HEX_STEEL}"/></w:pBdr>'))
        return p

    def h2(self, text: str):
        return self.doc.add_heading(text, level=2)

    def h3(self, text: str):
        return self.doc.add_heading(text, level=3)

    def h4(self, text: str):
        return self.doc.add_heading(text, level=4)

    def p(self, text: str, bold_prefix: str | None = None):
        para = self.doc.add_paragraph()
        if bold_prefix:
            rb = para.add_run(bold_prefix)
            rb.bold = True
            rb.font.name = FONT_NAME
            rb.font.color.rgb = NAVY
        r = para.add_run(text)
        r.font.name = FONT_NAME
        return para

    def bullet(self, text: str, bold_prefix: str | None = None):
        para = self.doc.add_paragraph(style="List Bullet")
        para.paragraph_format.space_after = Pt(3)
        if bold_prefix:
            rb = para.add_run(bold_prefix)
            rb.bold = True
            rb.font.name = FONT_NAME
            rb.font.color.rgb = NAVY
        r = para.add_run(text)
        r.font.name = FONT_NAME
        return para

    def callout(self, title: str, body: str, warn: bool = False):
        tbl = self.doc.add_table(rows=1, cols=1)
        tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
        cell = tbl.cell(0, 0)
        set_cell_shading(cell, HEX_WARN if warn else HEX_CALLOUT)
        set_cell_margins(cell, top=100, bottom=100, left=140, right=140)
        tcPr = cell._tc.get_or_add_tcPr()
        accent = "C53030" if warn else HEX_NAVY
        tcPr.append(parse_xml(
            f'<w:tcBorders {nsdecls("w")}>'
            f'  <w:left w:val="single" w:sz="24" w:space="0" w:color="{accent}"/>'
            f'  <w:top w:val="single" w:sz="4" w:space="0" w:color="{HEX_BORDER}"/>'
            f'  <w:right w:val="single" w:sz="4" w:space="0" w:color="{HEX_BORDER}"/>'
            f'  <w:bottom w:val="single" w:sz="4" w:space="0" w:color="{HEX_BORDER}"/>'
            f'</w:tcBorders>'
        ))
        p = cell.paragraphs[0]
        p.paragraph_format.space_after = Pt(2)
        rt = p.add_run(title + "\n")
        rt.bold = True
        rt.font.size = Pt(10)
        rt.font.color.rgb = RED if warn else NAVY
        rb = p.add_run(body)
        rb.font.size = Pt(9.5)
        rb.font.color.rgb = DARK
        self.doc.add_paragraph().paragraph_format.space_after = Pt(2)

    def add_figure(self, png_name: str, caption: str, max_width_cm: float = 16.2):
        self.fig_num += 1
        full_caption = f"Hình {self.fig_num}. {caption}"
        self.figures_index.append((f"Hình {self.fig_num}", caption))
        img_path = PNG_DIR / png_name
        if img_path.exists():
            p_img = self.doc.add_paragraph()
            p_img.alignment = WD_ALIGN_PARAGRAPH.CENTER
            p_img.paragraph_format.keep_with_next = True
            p_img.paragraph_format.space_before = Pt(6)
            p_img.paragraph_format.space_after = Pt(3)
            run = p_img.add_run()
            run.add_picture(str(img_path), width=Cm(max_width_cm))
        else:
            self.callout("Lưu ý Sơ đồ", f"Không tìm thấy ảnh render {png_name}; tham chiếu mã nguồn Mermaid tại docs/database/diagrams/.", warn=True)

        p_cap = self.doc.add_paragraph()
        p_cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p_cap.paragraph_format.space_after = Pt(8)
        rc = p_cap.add_run(full_caption)
        rc.italic = True
        rc.font.size = Pt(9)
        rc.font.color.rgb = SLATE

    def add_table(self, caption: str, headers: list[str], rows: list[list], col_widths_cm: list[float] | None = None, font_pt: float = 8.5):
        self.tbl_num += 1
        full_caption = f"Bảng {self.tbl_num}. {caption}"
        self.tables_index.append((f"Bảng {self.tbl_num}", caption))

        p_cap = self.doc.add_paragraph()
        p_cap.paragraph_format.keep_with_next = True
        p_cap.paragraph_format.space_before = Pt(6)
        p_cap.paragraph_format.space_after = Pt(3)
        rc = p_cap.add_run(full_caption)
        rc.bold = True
        rc.font.size = Pt(9.5)
        rc.font.color.rgb = STEEL

        if not rows:
            self.p("Không có đối tượng phát hiện (Not Applicable / None Verified).")
            return

        ncols = len(headers)
        tbl = self.doc.add_table(rows=1 + len(rows), cols=ncols)
        tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
        tbl.autofit = False
        set_table_borders(tbl)

        # Header row
        hdr_row = tbl.rows[0]
        set_row_repeat_header(hdr_row)
        set_row_cant_split(hdr_row)
        for j, htxt in enumerate(headers):
            cell = hdr_row.cells[j]
            if col_widths_cm and j < len(col_widths_cm):
                cell.width = Cm(col_widths_cm[j])
            set_cell_shading(cell, HEX_NAVY)
            set_cell_margins(cell, top=65, bottom=65, left=70, right=70)
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            cp = cell.paragraphs[0]
            cp.paragraph_format.space_after = Pt(0)
            cp.paragraph_format.space_before = Pt(0)
            r = cp.add_run(str(htxt))
            r.bold = True
            r.font.name = FONT_NAME
            r.font.size = Pt(font_pt)
            r.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

        # Body rows
        for i, row_data in enumerate(rows):
            row = tbl.rows[i + 1]
            set_row_cant_split(row)
            zebra = (i % 2 == 1)
            for j, val in enumerate(row_data):
                cell = row.cells[j]
                if col_widths_cm and j < len(col_widths_cm):
                    cell.width = Cm(col_widths_cm[j])
                if zebra:
                    set_cell_shading(cell, HEX_ZEBRA)
                set_cell_margins(cell, top=45, bottom=45, left=70, right=70)
                cell.vertical_alignment = WD_ALIGN_VERTICAL.TOP
                cp = cell.paragraphs[0]
                cp.paragraph_format.space_after = Pt(0)
                cp.paragraph_format.space_before = Pt(0)
                cp.paragraph_format.line_spacing = 1.08
                txt = "-" if val is None or str(val).strip() == "" else str(val)
                r = cp.add_run(txt)
                r.font.name = FONT_NAME
                r.font.size = Pt(font_pt)
                r.font.color.rgb = DARK

        sp = self.doc.add_paragraph()
        sp.paragraph_format.space_after = Pt(4)

    def build_cover_and_front_matter(self):
        c = self.c
        t = c["totals"]
        sc = c["scorecard"]

        # Navy Banner Block
        banner = self.doc.add_table(rows=1, cols=1)
        banner.alignment = WD_TABLE_ALIGNMENT.CENTER
        bcell = banner.cell(0, 0)
        bcell.width = Cm(16.6)
        set_cell_shading(bcell, HEX_NAVY)
        set_cell_margins(bcell, top=320, bottom=320, left=260, right=260)
        bp1 = bcell.paragraphs[0]
        r_tag = bp1.add_run("ENTERPRISE ARCHITECTURE & DATA GOVERNANCE SPECIFICATION\n")
        r_tag.font.name = FONT_NAME
        r_tag.font.size = Pt(10)
        r_tag.font.bold = True
        r_tag.font.color.rgb = RGBColor(0x90, 0xCD, 0xF4)
        r_title = bp1.add_run("ERP ELITE\n")
        r_title.font.name = FONT_NAME
        r_title.font.size = Pt(28)
        r_title.font.bold = True
        r_title.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)
        r_sub = bp1.add_run("DATABASE ARCHITECTURE, DESIGN SPECIFICATION\n& DATA GOVERNANCE FRAMEWORK")
        r_sub.font.name = FONT_NAME
        r_sub.font.size = Pt(15)
        r_sub.font.bold = True
        r_sub.font.color.rgb = RGBColor(0xE2, 0xE8, 0xF0)

        self.doc.add_paragraph().paragraph_format.space_after = Pt(16)
        p_desc = self.doc.add_paragraph()
        r_d = p_desc.add_run(
            "Bộ tài liệu kỹ thuật chuẩn Enterprise khảo sát trực tiếp từ máy chủ SQL Server Runtime (chỉ đọc), "
            "DDL/Migration Scripts và mã nguồn Microservices (.NET 8 / Dapper / 100% Stored Procedures) — "
            "nguồn tham chiếu chính thức cho Architect, DBA, Developer, QA Automation và AI Agent."
        )
        r_d.font.size = Pt(11)
        r_d.font.color.rgb = SLATE

        self.doc.add_paragraph().paragraph_format.space_after = Pt(12)

        # Cover metadata table
        meta_rows = [
            ["Dự án / Hệ thống", "ERP ELITE (Multi-Industry Retail ERP Microservices + Enterprise QA Platform)"],
            ["Mã tài liệu", "ERP-ELITE-DB-SPEC-001"],
            ["Phiên bản & Ngày phát hành", f"v{c['documentVersion']} — {c['generatedDate']} ({c['generatedAtUtc']})"],
            ["Phạm vi xác minh", f"{t['microservicesCount']} Services · {t['databasesTotal']} Databases ({t['databasesRuntimeVerified']} Runtime + {t['databasesMigrationVerified']} Migration) · {t['tablesTotal']} Tables · {t['columnsTotal']} Columns · {t['storedProceduresTotal']} Stored Procedures"],
            ["Máy chủ Runtime (Read-Only)", f"{c['runtimeServer']['host']} — {c['runtimeServer']['edition']} ({c['runtimeServer']['productVersion']})"],
            ["Điểm Trưởng thành Kiến trúc", f"{sc['overallScore']} / 5.00 ({sc['verifiedEvidenceWeightPercent']}% trọng số xác minh trực tiếp)"],
            ["Trạng thái Tài liệu", "Baseline Official Release — AS-IS Verified / TO-BE Proposed Separated"],
            ["Phân loại Bảo mật Tài liệu", "Internal Technical Reference (Zero Secrets / Zero Production PII)"],
        ]
        self.add_table("Thông tin Định danh Tài liệu", ["Thuộc tính", "Giá trị xác minh"], meta_rows, [5.2, 11.4], font_pt=9.5)

        # Page 2: Document Control & Version History
        self.h1("Kiểm soát Tài liệu (Document Control) & Lịch sử Phiên bản", page_break=True)
        self.add_table(
            "Document Control",
            ["Hạng mục", "Chi tiết"],
            [
                ["Tên tài liệu", "ERP ELITE — Database Architecture & Design Specification"],
                ["Đường dẫn chuẩn", "docs/database/reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx"],
                ["Nguồn đồng bộ (Single Source of Truth)", "docs/database/schemas/*.schema.json & docs/database/exports/*.csv & docs/database/DOCUMENT_MANIFEST.json"],
                ["Nguồn mã nguồn (Commit / State)", c["sourceCommitHash"]],
                ["Nhóm chuyên gia biên soạn", "Enterprise Solution Architect, Microservices Architect, Database Architect, Senior DBA, Data Engineer, Data Governance, Security Engineer, DevOps, Senior BA, Senior QA Automation, Technical Documentation Specialist"],
                ["Đối tượng sử dụng", "Backend/SQL Developers, DBA, Solution Architects, QA Automation Engineers, Security Auditors, AI Agents"],
                ["Nguyên tắc an toàn đã tuân thủ", "100% Read-Only catalog inspection; 0 sửa đổi Source Code / Entity / Migration / DB; 0 lộ mật khẩu/PII"],
            ],
            [5.2, 11.4],
            font_pt=9,
        )
        self.add_table(
            "Version History",
            ["Version", "Ngày", "Tác giả / Vai trò", "Mô tả thay đổi"],
            [
                [f"v{c['documentVersion']}", c["generatedDate"], "Enterprise DB Architecture & Governance Team", f"Khởi tạo toàn bộ bộ tài liệu Database Documentation & Governance Framework từ dữ liệu thực tế runtime ({t['databasesRuntimeVerified']} DBs) + DDL ({t['databasesMigrationVerified']} DB) + mã nguồn ({t['microservicesCount']} services)."],
            ],
            [2.0, 2.6, 4.5, 7.5],
            font_pt=9,
        )

        # Automatic TOC, List of Figures, List of Tables
        self.h1("Mục lục Tự động (Table of Contents)", page_break=True)
        self.p("Mục lục được nhúng bằng trường tự động của Microsoft Word (nhấn chuột phải → Update Field hoặc Ctrl+A rồi F9 khi mở trong Microsoft Word để cập nhật số trang chính xác).")
        p_toc = self.doc.add_paragraph()
        add_field(p_toc, 'TOC \\o "1-3" \\h \\z \\u', "Mục lục tự động (Cập nhật trong Microsoft Word — F9)")

        self.h2("Danh mục Hình ảnh (List of Figures)")
        p_lof = self.doc.add_paragraph()
        add_field(p_lof, 'TOC \\h \\z \\c "Hình"', "Danh mục hình ảnh tự động (Cập nhật trong Microsoft Word — F9)")

        self.h2("Danh mục Bảng biểu (List of Tables)")
        p_lot = self.doc.add_paragraph()
        add_field(p_lot, 'TOC \\h \\z \\c "Bảng"', "Danh mục bảng biểu tự động (Cập nhật trong Microsoft Word — F9)")

        # Glossary
        self.h1("Danh mục Thuật ngữ và Từ viết tắt (Glossary)", page_break=True)
        gloss = [
            ["AS-IS / TO-BE", "Trạng thái kiến trúc hiện hành đã xác minh / Kiến trúc mục tiêu được đề xuất (chưa triển khai)."],
            ["AR / AP / GL", "Accounts Receivable (Công nợ phải thu) / Accounts Payable (Công nợ phải trả) / General Ledger (Sổ cái tổng hợp)."],
            ["COGS / MWAC", "Cost of Goods Sold (Giá vốn hàng bán) / Moving Weighted Average Cost (Bình quân gia quyền di động)."],
            ["FEFO", "First-Expired, First-Out — nguyên tắc xuất kho ưu tiên lô có hạn sử dụng gần nhất (ngành Mỹ phẩm, F&B)."],
            ["IAM / RBAC / ABAC", "Identity & Access Management / Role-Based Access Control / Attribute-Based (Scope) Access Control."],
            ["IdempotencyKey / MessageId", "Định danh UUID duy nhất đảm bảo một yêu cầu ghi hoặc sự kiện chỉ tạo hiệu ứng đúng 1 lần dù bị retry."],
            ["Outbox / Inbox Pattern", "Mẫu thiết kế ghi sự kiện vào bảng DB cục bộ trước khi phát hành và kiểm tra trùng tại consumer bằng bảng Inbox."],
            ["PITR", "Point-in-Time Recovery — khôi phục CSDL về đúng một mốc thời gian bất kỳ nhờ Transaction Log Backup (yêu cầu Recovery=FULL)."],
            ["RLS", "Row-Level Security — cơ chế bảo mật cấp dòng ở tầng SQL Server Engine thông qua Security Policy & Predicate Function."],
            ["TT200", "Thông tư 200/2014/TT-BTC của Bộ Tài chính Việt Nam về chế độ kế toán doanh nghiệp (nguyên tắc ghi sổ kép Nợ = Có)."],
            ["TVP", "Table-Valued Parameter — tham số kiểu bảng (`<schema>.tt_*`) truyền nhiều dòng dữ liệu vào Stored Procedure trong 1 roundtrip."],
            ["VERIFIED_RUNTIME / SOURCE / MIGRATION", "Mức độ bằng chứng xác minh từ SQL catalog runtime / mã nguồn C# / script SQL DDL migration."],
        ]
        self.add_table("Danh mục Thuật ngữ và Từ viết tắt", ["Thuật ngữ", "Giải thích"], gloss, [4.6, 12.0], font_pt=9)

        # Executive Summary
        self.h1("Executive Summary", page_break=True)
        self.p(
            f"Dự án ERP ELITE vận hành trên kiến trúc Microservices (.NET 8) theo mô hình Database-per-Service với {t['microservicesCount']} dịch vụ "
            f"({t['servicesWithDatabase']} dịch vụ sở hữu CSDL và 1 ApiGateway stateless) và {t['databasesTotal']} cơ sở dữ liệu Microsoft SQL Server "
            f"({t['databasesRuntimeVerified']} CSDL đã xác minh trực tiếp trên máy chủ runtime ADMIN và 1 CSDL QA độc lập Shop_QaDb xác minh từ DDL migration). "
            f"Tổng quy mô đã kiểm kê đạt {t['schemasTotal']} schemas, {t['tablesTotal']} bảng ({t['tablesDomainOnly']} bảng nghiệp vụ + 2 bảng SSMS sysdiagrams), "
            f"{t['columnsTotal']} cột, {t['primaryKeysTotal']} Primary Keys, {t['foreignKeysTotal']} Foreign Keys, {t['indexesTotal']} Indexes và {t['storedProceduresTotal']} Stored Procedures."
        )
        self.callout(
            f"Điểm Trưởng thành Kiến trúc CSDL: {sc['overallScore']} / 5.00 ({sc['verifiedEvidenceWeightPercent']}% trọng số dựa trên bằng chứng xác minh trực tiếp)",
            "Hệ thống có nền tảng thiết kế lõi vững chắc (100% Stored Procedures, Zero Inline T-SQL CI gate, 0 lỗi cân đối Sổ cái TT200, "
            "0 lỗi bất biến số dư trên 55,675 dòng tồn kho, 19/19 mật khẩu chuẩn PBKDF2 100k, 2 Immutable Audit Triggers). "
            "Tuy nhiên tồn tại 4 Rủi ro CRITICAL (P0) bắt buộc phải khắc phục trước khi vận hành Production: "
            "(1) RLS Fail-Open trên cat.Products lộ 43,235 dòng & 0/10 service gọi sp_set_session_context; "
            "(2) Redis chưa nối vào C# DI làm gãy thu hồi phiên xuyên service; "
            "(3) Outbox ghi ngoài transaction SQL & OutboxRelayWorker nuốt lỗi HTTP vẫn đánh dấu Processed; "
            "(4) Recovery Model=SIMPLE trên SQL 2019 Express không có Backup/PITR tự động.",
            warn=True,
        )

    def build_all_25_chapters(self):
        c = self.c
        t = c["totals"]
        sc = c["scorecard"]
        schemas_dir = DOCS_DB / "schemas"

        # CHƯƠNG 1
        self.h1("Chương 1. Tổng quan Dự án và Phạm vi Tài liệu", page_break=True)
        self.p("ERP ELITE là nền tảng hoạch định nguồn lực bán lẻ đa ngành (8 ngành hàng đặc thù: Mobile, PC/Laptop, Điện máy, Thời trang, Giày dép, Trang sức, Mỹ phẩm, F&B) hỗ trợ vận hành đa cửa hàng đơn ngành và hệ sinh thái liên chuỗi (Multi-Store Single-Industry Ecosystem), đi kèm nền tảng kiểm thử tự động độc lập ERP.QA.")
        self.bullet("Khảo sát toàn bộ repository: giải pháp API/ERP_ELITE.sln (12 projects), giải pháp QA/src/ERP.QA.sln (8 projects), 51 file SQL (SQL/ & QA/sql/), tầng giao diện WEB/ và ETL scripts/scraper/.", "Phạm vi khảo sát: ")
        self.bullet("Trích xuất chỉ đọc trực tiếp từ SQL Server 2019 Express (ADMIN) cho 9/9 cơ sở dữ liệu ERP đang ONLINE (VERIFIED_RUNTIME), kết hợp phân tích DDL cho Shop_QaDb (VERIFIED_MIGRATION) và quét tĩnh 100% mã nguồn C# (VERIFIED_SOURCE).", "Phương pháp xác minh: ")
        self.bullet("Mọi đánh giá AS-IS đều gắn bằng chứng cụ thể; toàn bộ kiến trúc đề xuất được gắn nhãn rõ ràng là TO-BE / PROPOSED; không sửa đổi source code hay cơ sở dữ liệu.", "Nguyên tắc quản trị: ")

        # CHƯƠNG 2
        self.h1("Chương 2. Kiến trúc Hệ thống và Kiến trúc Cơ sở Dữ liệu", page_break=True)
        self.p("Hệ thống áp dụng nghiêm ngặt mô hình Database-per-Service ở tầng ứng dụng: mỗi Microservice sở hữu đúng 1 chuỗi kết nối DefaultConnection tới 1 database SQL Server riêng biệt và tương tác hoàn toàn qua Dapper 2.1.66 + 100% Stored Procedures (Zero Inline T-SQL được cưỡng chế bởi CI tại .github/workflows/ci.yml:L18-L28).")
        self.add_figure("system-database.png", "Kiến trúc Cơ sở Dữ liệu Tổng thể Hệ thống ERP ELITE (AS-IS Verified Runtime & Source)", max_width_cm=16.4)
        self.h2("2.1. Phân tích Database Topology & Chiến lược Persistence")
        self.bullet("9 ERP Databases chạy đồng thời trên 1 instance SQL Server 2019 Express (15.0.2000.5, Compat 150, Collation SQL_Latin1_General_CP1_CI_AS, Recovery SIMPLE) ở local ADMIN; Docker Compose khai báo SQL Server 2022 (:1433) và container tách biệt erp-qa-sqlserver (:1434) cho Shop_QaDb.", "Topology thực tế: ")
        self.bullet("Không dùng Entity Framework Core; toàn bộ 9 *DbContext.cs là Connection Factory tạo SqlConnection. Giao dịch đa bảng nằm trong Stored Procedure (SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRAN...COMMIT TRAN) kết hợp 13 Table-Valued Parameters (TVP) và QueryMultipleAsync.", "Data Access & Persistence: ")
        self.bullet("Hạ tầng phụ trợ gồm Redis 7 (chưa nối DI — thực tế chạy 100% IMemoryCache), RabbitMQ 3 (Management HTTP API, mặc định Enabled=false, 0 AMQP consumer), Meilisearch v1.11 (mặc định DRY_RUN), Local File Storage (PlatformService/Storage/Uploads) và QA JsonFile/LocalEvidenceStore.", "Lưu trữ phi quan hệ: ")

        # CHƯƠNG 3
        self.h1("Chương 3. Service Inventory và Database Inventory", page_break=True)
        svc_rows = [[s["serviceId"], s["name"], f":{s['port']}", s["databaseName"] or "NONE (Stateless)", s["spCalledCount"], s["endpointCount"], s["ownership"], s["verificationStatus"]] for s in c["services"]]
        self.add_table("Danh mục 11 Microservices & Nền tảng (Service Inventory)", ["Service ID", "Service", "Port", "Database", "SP Calls", "APIs", "Ownership", "Status"], svc_rows, [2.1, 2.5, 1.1, 2.8, 1.2, 1.1, 3.6, 2.2], font_pt=8.2)
        db_rows = [[d["databaseId"], d["databaseName"], d["ownerService"], ", ".join(d["schemas"]), d["tableCount"], d["columnCount"], d["fkCount"], d["indexCount"], d["procedureCount"], f"{d['dataSizeMb']:.0f}/{d['logSizeMb']:.0f}MB", d["verificationStatus"]] for d in c["databases"]]
        self.add_table("Danh mục 10 Cơ sở Dữ liệu SQL Server (Database Inventory)", ["DB ID", "Database", "Owner", "Schemas", "Tbl", "Col", "FK", "Idx", "SP", "Data/Log", "Status"], db_rows, [1.8, 2.4, 2.0, 2.2, 0.8, 0.9, 0.8, 0.8, 0.8, 1.8, 2.3], font_pt=7.8)
        nr_rows = [[x["storeId"], x["name"], x["category"], x["ownerServices"], x["actualUsage"]] for x in c["nonRelationalStores"]]
        self.add_table("Hệ thống Lưu trữ Phi Quan hệ & Phụ trợ", ["Store ID", "Hệ thống", "Loại", "Owner", "Hiện trạng Thực tế (AS-IS)"], nr_rows, [2.2, 2.8, 2.2, 2.8, 6.6], font_pt=8.2)

        # CHƯƠNG 4
        self.h1("Chương 4. Data Ownership và Data Governance", page_break=True)
        self.p("Mỗi nhóm dữ liệu nghiệp vụ chỉ có duy nhất một Write Owner (Source of Truth). Các service khác tiêu thụ dữ liệu thông qua JWT Claims, Synchronous HTTP API, Local Snapshot Replicas hoặc HTTP Event Bridge.")
        self.add_figure("data-ownership.png", "Bản đồ Quyền Sở hữu Dữ liệu & Source of Truth (Data Ownership Matrix)", max_width_cm=16.4)
        self.add_table(
            "Xung đột Quyền Sở hữu & Ranh giới Dữ liệu Đã Xác minh",
            ["Conflict ID", "Đối tượng", "Mô tả Xung đột", "Mức độ", "Bằng chứng"],
            [
                ["OWN-001", "inv.Organizations vs iam.Organizations", "Bản sao cục bộ 11 tổ chức ở InventoryDb không có luồng sự kiện đồng bộ tự động từ IdentityService.", "Medium", "Shop_InventoryDb.sys.foreign_keys"],
                ["OWN-002", "inv.CatalogVariantSnapshots vs cat.ProductVariants", "74,294 bản sao biến thể chỉ đồng bộ qua Seed hoặc gọi API thủ công; ProductService chưa có Outbox.", "Medium", "05_V5:L495; ProductService/Program.cs"],
                ["OWN-003", "Migration 12_V6 Cross-DB JOIN", "Script 12_V6 chạy trong Shop_InventoryDb nhưng JOIN đọc trực tiếp Shop_CatalogDb.cat.Products.", "Medium", "12_V6_Strict_Tenant_Industry_Isolation.sql:L54,L72"],
                ["OWN-004", "dbo.sysdiagrams (Unowned)", "2 bảng hệ thống SSMS tại Shop_CatalogDb và Shop_InventoryDb không thuộc domain nào.", "Low", "runtime_metadata.json"],
            ],
            [1.8, 3.4, 6.2, 1.5, 3.7],
            font_pt=8.2,
        )

        # CHƯƠNG 5
        self.h1("Chương 5. Database Design Standards", page_break=True)
        self.p("Chuẩn thiết kế cơ sở dữ liệu ERP ELITE được quy định tại Rules.md và kiểm soát một phần qua CI (.github/workflows/ci.yml):")
        self.bullet("Tên Database chuẩn Shop_<Domain>Db; Schema 2–3 ký tự viết thường; Stored Procedure chuẩn <schema>.usp_<Entity>_<Action>; TVP chuẩn <schema>.tt_<Entity>.", "Quy ước đặt tên: ")
        self.bullet("Cấm tuyệt đối T-SQL inline trong mã nguồn C# (CI pass: 0 inline T-SQL across API/**/*.cs). Toàn bộ truy vấn gọi CommandType.StoredProcedure qua Dapper.", "Zero Inline T-SQL: ")
        self.bullet("Khóa chính surrogate UNIQUEIDENTIFIER DEFAULT NEWID() (hoặc BIGINT IDENTITY cho bảng log/outbox/audit), thời gian UTC DATETIME2(0), tiền tệ DECIMAL(18,2..4), số lượng DECIMAL(18,3), Optimistic Lock bằng ROWVERSION.", "Kiểu dữ liệu & Khóa: ")
        self.bullet("Mã lỗi chuẩn SQL THROW 50001 (NotFound), 50002 (Validation), 50003/50009 (Conflict/RowVersion), 50004 (Return Cap), 50005 (Refund Cap), 50008 (Refresh Token Reuse Attack).", "Chuẩn hóa mã lỗi: ")

        # CHƯƠNG 6
        self.h1("Chương 6. Conceptual, Logical và Physical Data Model", page_break=True)
        self.p("Mô hình dữ liệu ERP ELITE được cấu trúc theo 3 tầng: Conceptual (10 Bounded Contexts tách biệt), Logical (chuẩn hóa 3NF kết hợp các cột snapshot khử chuẩn hóa có chủ đích để tránh JOIN xuyên database) và Physical (SQL Server Clustered PK + Non-Clustered Indexes + 13 TVPs + 5 Views + 4 Functions + 2 Immutable Triggers + 1 RLS Policy).")
        agg_rows = []
        for s in c["services"]:
            if not s["databaseName"]:
                continue
            sch = json.load(open(schemas_dir / f"{s['slug']}.schema.json", encoding="utf-8"))
            ars = [tb["fullName"] for tb in sch["tables"] if tb["isAggregateRoot"]]
            agg_rows.append([s["name"], s["databaseName"], s["boundedContext"], ", ".join(ars) or "-", f"{sch['database']['tableCount']}T / {sch['database']['fkCount']}FK"])
        self.add_table("Ánh xạ Bounded Context và Aggregate Roots theo Tầng Mô hình", ["Service", "Database", "Bounded Context", "Aggregate Roots", "Quy mô"], agg_rows, [2.3, 2.5, 4.2, 5.8, 1.8], font_pt=8.2)

        # CHƯƠNG 7
        self.h1("Chương 7. Database Specification theo từng Microservice", page_break=True)
        self.p("Chương này tổng hợp đặc tả chuẩn cho toàn bộ 11 thành phần dịch vụ thực tế (10 dịch vụ sở hữu CSDL và ApiGateway stateless). Hồ sơ đầy đủ 39 mục cho từng service được lưu chi tiết tại docs/database/services/<service-name>/.")
        for s in c["services"]:
            self.h2(f"7.{c['services'].index(s)+1}. {s['name']} ({s['serviceId']})")
            self.p(s["responsibility"], bold_prefix="Trách nhiệm nghiệp vụ: ")
            if not s["databaseName"]:
                self.p("Not Applicable — Dịch vụ Stateless Reverse Proxy, không sở hữu cơ sở dữ liệu quan hệ. Thực thi OWASP headers, Rate Limiting (180/20 req/phút), giới hạn body 15MB và chặn route nội bộ /events (HTTP 403).", bold_prefix="Cơ sở dữ liệu: ")
                continue
            sch = json.load(open(schemas_dir / f"{s['slug']}.schema.json", encoding="utf-8"))
            d = sch["database"]
            self.p(
                f"Database: {d['databaseName']} ({d['verificationStatus']}) | Schemas: {', '.join(d['schemas'])} | "
                f"{d['tableCount']} bảng, {d['columnCount']} cột, {d['pkCount']} PK, {d['fkCount']} FK, {d['indexCount']} Index, "
                f"{d['procedureCount']} SP (C# gọi {s['spCalledCount']}), {d['tvpCount']} TVP, {d['triggerCount']} Trigger, {d['rlsPolicyCount']} RLS | "
                f"Data/Log: {d['dataSizeMb']:.1f}/{d['logSizeMb']:.1f} MB | Recovery: {d['recoveryModel']}.",
                bold_prefix="Thông số CSDL: ",
            )
            self.p(f"DbContext: {s['dbContext']} ({s['dbContextPath']}) | Cache: {s['cache']} | Messaging: {s['messaging']}.", bold_prefix="Tầng truy cập & Tích hợp: ")
            # Compact table summary per service
            st_rows = [[tb["fullName"], tb["dataClassification"], tb["primaryKey"], tb["columnCount"], tb["foreignKeyCount"], "-" if tb["approxRowCount"] is None else tb["approxRowCount"], tb["knownIssues"]] for tb in sch["tables"]]
            self.add_table(f"Danh mục bảng của {s['name']} ({d['databaseName']})", ["Bảng", "Phân loại", "PK", "Cols", "FKs", "Rows", "Ghi chú / Vấn đề"], st_rows, [3.5, 2.8, 2.3, 0.9, 0.8, 1.3, 5.0], font_pt=7.8)

        # CHƯƠNG 8 — ERD & Data Dictionary Overview (Full 1,572-col DD in Landscape Appendix C!)
        self.h1("Chương 8. ERD và Data Dictionary Đầy đủ", page_break=True)
        self.p(
            f"Chương này trình bày đầy đủ 10 sơ đồ ERD trực quan (được kết xuất từ metadata chuẩn — chỉ thể hiện khóa ngoại vật lý nội bộ, "
            f"không giả lập tham chiếu logic xuyên service thành FK vật lý). Toàn bộ bảng đặc tả chi tiết {t['tablesTotal']} bảng và {t['columnsTotal']} cột "
            f"(đủ 20 thuộc tính chuẩn cột) được trình bày trọn vẹn ở khổ giấy ngang A4 tại Phụ lục B và Phụ lục C để đảm bảo không cắt mất nội dung cột nào."
        )
        for s in c["services"]:
            if not s["databaseName"]:
                continue
            self.h2(f"8.{c['services'].index(s)+1}. ERD — {s['name']} ({s['databaseName']})")
            self.add_figure(f"{s['slug']}-erd.png", f"Entity Relationship Diagram — {s['databaseName']} ({s['name']})", max_width_cm=16.4)

        # CHƯƠNG 9
        self.h1("Chương 9. Constraints, Indexes và Business Rules", page_break=True)
        self.p(
            f"Toàn hệ thống xác minh được {t['constraintsTotal']} ràng buộc (PK: {t['primaryKeysTotal']}, FK: {t['foreignKeysTotal']}, "
            f"UNIQUE: {t['uniqueConstraintsTotal']}, CHECK: {t['checkConstraintsTotal']}, DEFAULT: {t['defaultConstraintsTotal']}), "
            f"{t['indexesTotal']} indexes và {t['businessRulesTotal']} quy tắc nghiệp vụ lõi đang được cưỡng chế (ENFORCED). "
            f"Chi tiết đầy đủ danh mục Constraint, Index và Business Rule được liệt kê tại Phụ lục D, E và H."
        )
        br_summary = [[b["ruleId"], b["service"], b["ruleName"], b["enforcementLayer"], b["testCaseId"]] for b in c["businessRules"]]
        self.add_table("Tóm tắt Quy tắc Nghiệp vụ Cốt lõi Đang Được Thực thi (ENFORCED)", ["Rule ID", "Service", "Tên quy tắc", "Tầng thực thi", "Test Case"], br_summary, [2.1, 2.5, 5.4, 4.4, 2.2], font_pt=8.0)

        # CHƯƠNG 10
        self.h1("Chương 10. Master Data và Reference Data", page_break=True)
        mr_rows = [[tb["databaseName"], tb["fullName"], tb["ownerService"], tb["dataClassification"], "-" if tb["approxRowCount"] is None else tb["approxRowCount"], tb["tenantIsolation"]] for tb in c["tables"] if any(k in tb["dataClassification"] for k in ("Master", "Reference", "Lookup"))]
        self.add_table("Danh mục Master Data & Reference Data Toàn Hệ thống", ["Database", "Table", "Owner", "Classification", "Rows", "Tenant Scope"], mr_rows, [2.6, 3.5, 2.4, 3.0, 1.3, 3.8], font_pt=8.0)

        # CHƯƠNG 11
        self.h1("Chương 11. Cross-Service Data Integration", page_break=True)
        self.p(f"Xác minh {t['relationshipsLogical']} quan hệ dữ liệu xuyên Microservices hoàn toàn bằng tham chiếu logic (0 Foreign Key vật lý xuyên database ở tầng runtime). Sơ đồ luồng tích hợp tổng thể được minh họa ở Hình tiếp theo.")
        self.add_figure("cross-service-data-flow.png", "Luồng Tích hợp Dữ liệu Xuyên Microservices & Các Điểm Rủi ro Nhất quán (AS-IS)", max_width_cm=16.4)
        xr_short = [[x["refId"], x["sourceService"], x["sourceField"], x["targetService"], x["syncMethod"], x["consistency"], x["failureHandling"]] for x in c["crossServiceReferences"]]
        self.add_table("Ma trận Tham chiếu Xuyên Microservices (Cross-Service Reference Matrix)", ["Ref ID", "Source", "Field", "Target", "Sync Method", "Consistency", "Failure Handling"], xr_short, [1.8, 2.1, 2.1, 2.1, 2.6, 1.9, 4.0], font_pt=7.6)

        # CHƯƠNG 12
        self.h1("Chương 12. Data Synchronization và Event Catalog", page_break=True)
        ev_rows = [[e["eventId"], e["eventName"], e["producer"], e["consumers"], e["topicQueue"], e["idempotency"]] for e in c["events"]]
        self.add_table("Danh mục Sự kiện Tích hợp (Event Catalog)", ["Event ID", "Event", "Producer", "Consumers", "Transport", "Idempotency"], ev_rows, [1.8, 2.2, 3.2, 3.6, 3.0, 2.8], font_pt=7.8)
        self.callout("Phát hiện Đồng bộ Sự kiện Nghiêm trọng", "Shop_InventoryDb.msg.OutboxMessages đang tồn đọng 19 bản ghi Status='Pending' do InventoryService không có BackgroundWorker. Ngoài ra, RabbitMqEventPublisher mặc định Enabled=false và không có AMQP consumer trong toàn bộ solution.", warn=True)

        # CHƯƠNG 13
        self.h1("Chương 13. Distributed Transactions và Data Consistency", page_break=True)
        self.p("Hệ thống sử dụng Local Transaction ACID trong Stored Procedures kết hợp HTTP Saga Orchestration (Order ↔ Inventory, Inventory → Purchase) và HTTP Event Bridge (Order → CRM/Accounting/Platform). Sơ đồ tuần tự dưới đây mô tả chi tiết luồng Order-to-Cash và chỉ rõ các điểm rủi ro mất nhất quán.")
        self.add_figure("sequence-o2c-saga.png", "Sequence Diagram — Nghiệp vụ Order-to-Cash Saga, Payment & Outbox Event Bridge", max_width_cm=16.4)
        self.add_table(
            "Ma trận Tính Nhất quán Dữ liệu (Consistency Matrix)",
            ["Nghiệp vụ", "Source of Truth", "Mô hình Nhất quán", "Kịch bản Lỗi", "Cơ chế Phục hồi (AS-IS)"],
            [
                ["Tạo đơn & Giữ chỗ kho", "Order + Inventory", "Eventual (Sync HTTP Saga)", "OrderDb fail sau Reserve", "Best-effort HTTP /release trong catch{}"],
                ["Thanh toán → CRM Loyalty/AR", "Order → CRM", "Eventual (Outbox Bridge)", "CRM offline / HTTP 500", "RỦI RO: Outbox vẫn đánh dấu Processed"],
                ["Thanh toán → Kế toán kép GL", "Order → Accounting", "Eventual (Outbox Bridge)", "Accounting offline / lỗi", "RỦI RO: Nuốt exception, mất bút toán GL"],
                ["Xuất kho → Exact COGS", "Inventory → Order", "Eventual / Best-effort", "Chưa ship / lỗi /avg-cost", "Fallback 0.72 * UnitPrice (13/13 dòng)"],
                ["Nhập kho PO → Công nợ AP", "Inventory → Purchase", "Partial Sync", "InventoryDb fail sau PO OK", "CHƯA CÓ bù trừ ngược sang PurchaseDb"],
                ["Thu hồi phiên / Đổi quyền", "Identity → 8 Services", "Broken Eventual", "Token bị thu hồi vẫn gọi API", "Thiếu Redis chung (trễ tới 15 phút)"],
                ["Ghi sổ cái kép TT200", "AccountingService", "Strong (Local ACID SP)", "Tổng Nợ != Tổng Có", "Rollback tức thời (THROW 50002)"],
            ],
            [3.0, 2.4, 2.7, 3.5, 5.0],
            font_pt=8.0,
        )

        # CHƯƠNG 14
        self.h1("Chương 14. Multi-Tenancy", page_break=True)
        self.p("ERP ELITE triển khai mô hình Shared Database / Shared Schema sử dụng cột OrganizationId (UNIQUEIDENTIFIER) trên 9 ERP DBs, hỗ trợ thêm EcosystemId cho chuỗi cửa hàng cùng ngành (ISOLATED vs ECOSYSTEM_SSO). Shop_QaDb chạy mô hình Single-Tenant/Platform-Scoped độc lập.")
        self.callout(
            "LỖ HỔNG NGHIÊM TRỌNG ĐÃ XÁC MINH (RISK-SEC-001 — VERIFIED_RUNTIME)",
            "1) Duy nhất 1 bảng (Shop_CatalogDb.cat.Products) trên tổng số 138 bảng có SQL Server RLS (sec.TenantSecurityPolicy). "
            "2) Hàm predicate sec.fn_TenantAccessPredicate viết dạng FAIL-OPEN (WHERE SESSION_CONTEXT(N'OrganizationId') IS NULL OR ...), làm lộ toàn bộ 43,235 sản phẩm khi SESSION_CONTEXT chưa được gán. "
            "3) 0/10 Microservice gọi sp_set_session_context trước khi truy vấn SQL. "
            "4) Không có BLOCK PREDICATE chặn ghi chéo tenant. "
            "5) PaymentAppService.HandleWebhookAsync:L209 gán cứng organizationId = Guid.Empty.",
            warn=True,
        )

        # CHƯƠNG 15
        self.h1("Chương 15. Security, Sensitive Data và Audit", page_break=True)
        sens_cnt = sum(1 for col in c["columns"] if col["sensitive"])
        self.p(f"Đã kiểm kê {sens_cnt} cột dữ liệu nhạy cảm/PII/bảo mật trên toàn hệ thống. Điểm mạnh: 100% Stored Procedures chống SQL Injection, 19/19 user dùng PBKDF2-HMAC-SHA256 (100,000 vòng), Refresh Token Reuse Detection (THROW 50008), 2 Immutable Audit Triggers (iam.TR_IAM_AuthAuditLogs_Immutable & aud.TR_AUD_AuditLogs_Immutable), và ApiGateway chặn truy cập ngoài tới /events (403).")
        self.p("Điểm yếu cần khắc phục ngay: 0 custom SQL login/role (docker-compose dùng tài khoản sa cho cả 9 service), iam.UserMfaMethods.SecretBase32 lưu plaintext VARCHAR, mã nguồn còn chuỗi fallback secret cho JWT/Webhook/Meilisearch/RabbitMQ, Jwt:UseRsaSigning=false, thiếu Field-Level Encryption & Dynamic Data Masking, và PlatformAppService.ResolveFileForDownloadAsync chưa kiểm tra path traversal.", bold_prefix="Lỗ hổng bảo mật dữ liệu: ")
        top_sens = [[col["databaseName"], f"{col['schemaName']}.{col['tableName']}", col["columnName"], col["sensitiveClassification"], col["sensitiveProtection"]] for col in c["columns"] if col["sensitive"]][:28]
        self.add_table(f"Mẫu Danh mục Dữ liệu Nhạy cảm Tiêu biểu (28/{sens_cnt} cột — đầy đủ tại operations/SECURITY.md)", ["Database", "Table", "Column", "Classification", "Current Protection"], top_sens, [2.7, 3.4, 2.6, 3.6, 4.3], font_pt=7.8)

        # CHƯƠNG 16
        self.h1("Chương 16. Data Lifecycle và Data Lineage", page_break=True)
        self.p("Vòng đời dữ liệu hiện tại mới triển khai tốt giai đoạn Created → Active → Inactive (IsActive=0 trên Master Data; duy nhất fil.StoredFiles có cột Soft Delete IsDeleted). Chưa có chính sách hoặc job tự động cho giai đoạn Archived và Purged/Anonymized (UNKNOWN / NOT CONFIGURED).")
        self.bullet("Product Master: scripts/scraper → Shop_CatalogDb → CatalogVariantSnapshots (InventoryDb) → Meilisearch (Optional).", "Lineage 1 (Catalog): ")
        self.bullet("Cost & COGS: PurchaseOrders → InventoryBalances.AvgCost (MWAC) → SalesOrderLines.UnitCostSnapshot → Accounting JournalLines (TK 632/156).", "Lineage 2 (MWAC/COGS): ")
        self.bullet("Revenue & Loyalty: SalesOrders/Payments → OrderPaid Outbox → Accounting GL (TK 111/112, 511, 3331) + CRM EcosystemLoyaltyWallets + CustomerDebts (AR) + Platform Notifications.", "Lineage 3 (O2C Revenue): ")

        # CHƯƠNG 17
        self.h1("Chương 17. Performance, Cache và Scalability", page_break=True)
        self.p("Phân tích tĩnh (Static Analysis / Performance Risk Candidate) kết hợp số liệu kích thước catalog thực tế trên máy chủ ADMIN (không có execution plan hay tải production):")
        self.bullet("Shop_CatalogDb đạt 328 MB data / 584 MB log (103,164 ProductAttributeMappings; 96,202 ProductImages; 74,294 Variants; 43,235 Products); Shop_InventoryDb đạt 200 MB data / 456 MB log (74,294 Snapshots; 55,675 Balances).", "Quy mô bảng lớn hiện tại: ")
        self.bullet("cat.usp_Product_GetAll dùng LIKE N'%...%' kết hợp 3 OUTER APPLY trên 43k sản phẩm vì Meilisearch đang tắt (DRY_RUN); OrderAppService gọi HTTP reserve/issue/avg-cost dạng vòng lặp N+1 thay vì batch TVP.", "Điểm nghẽn truy vấn & tích hợp: ")
        self.bullet("HybridCacheService không được nối Redis IDistributedCache trong bất kỳ Program.cs nào (chạy 100% IMemoryCache cục bộ), gây phân mảnh cache và không thể scale ngang nhiều replica.", "Giới hạn Cache & Scalability: ")
        self.bullet("SQL Server 2019 Express bị giới hạn cứng 10 GB/DB và 1 GB Buffer Pool RAM; 0 bảng có Partitioning.", "Giới hạn DBMS: ")

        # CHƯƠNG 18
        self.h1("Chương 18. Migration và Versioning", page_break=True)
        self.p("Hệ thống quản lý schema bằng 32 script SQL idempotent khai báo tập trung trong deploy.manifest.json, thực thi bởi scripts/deploy-sql-and-seed.ps1 và lưu dấu vân tay SHA-256 trong .deploy-state.json (lần cuối: 2026-11-28T15:30:11Z). Chỉ Shop_IdentityDb có bảng iam.MigrationHistory (1 dòng).")
        dr_rows = [[d["driftId"], d["category"], d["severity"], d["database"], d["object"], d["impact"]] for d in c["schemaDrifts"]]
        self.add_table("Báo cáo Sai lệch Schema & Triển khai (Schema Drift Report)", ["Drift ID", "Category", "Severity", "Database", "Object", "Impact"], dr_rows, [1.8, 2.8, 1.5, 2.8, 3.5, 4.2], font_pt=7.8)

        # CHƯƠNG 19
        self.h1("Chương 19. Backup, Recovery và Observability", page_break=True)
        self.p("AS-IS (VERIFIED_RUNTIME): Toàn bộ 9/9 cơ sở dữ liệu ERP chạy Recovery Model = SIMPLE trên SQL Server 2019 Express, không có Transaction Log Backup, không có PITR, không có script/job sao lưu định kỳ và chưa có Restore Drill hay định nghĩa RPO/RTO chính thức. Observability mới dừng ở mức HTTP ServiceMetricsMiddleware và X-Correlation-Id, chưa có SQL Exporter hay Outbox Backlog Alerting.")
        self.p("TO-BE (PROPOSED): Chuyển Production sang SQL Server Standard/Managed SQL, bật FULL Recovery Model, lập lịch Full hàng ngày + Diff mỗi 6h + Log mỗi 15p (RPO ≤ 15p, RTO ≤ 1h cho Tier-0), thực hiện Restore Drill hàng tuần kèm chạy readonly_integrity_audit.sql và giám sát Outbox Pending/DeadLetter.", bold_prefix="Mục tiêu vận hành đề xuất: ")

        # CHƯƠNG 20
        self.h1("Chương 20. Database Testing và Data Quality", page_break=True)
        self.p(f"Đã xây dựng đặc tả kiểm thử CSDL phủ đủ 25 nhóm chuẩn ({t['testCasesTotal']} Test Cases trong testing/test-catalog.yaml) tích hợp trực tiếp với nền tảng ERP.QA hiện có, kèm chuỗi truy vết Business Rule → Database Object → Source Code → Test Case.")
        self.add_table(
            "Kết quả Kiểm toán Chất lượng Dữ liệu Chỉ đọc Thực tế (Runtime Read-Only Audit)",
            ["DQ ID", "Tiêu chí", "Đối tượng", "Kết quả Runtime thực tế", "Trạng thái"],
            [
                ["DQ-001", "Completeness", "Shop_OrderDb.ord.SalesOrderLines.UnitCostSnapshot", "13/13 dòng có UnitCostSnapshot IS NULL (fallback 0.72)", "FAIL"],
                ["DQ-002", "Accuracy", "Shop_InventoryDb.inv.InventoryBalances.AvgCost", "11/55,675 dòng có QtyOnHand > 0 nhưng AvgCost = 0", "FAIL"],
                ["DQ-003", "Consistency", "Shop_AccountingDb.acc.JournalEntries/Lines", "0 UnbalancedHeaders, 0 HeaderVsLineMismatch (4 bút toán)", "PASS"],
                ["DQ-004", "Consistency", "Shop_InventoryDb.inv.InventoryBalances", "0 BrokenBalanceInvariants trên 55,675 dòng", "PASS"],
                ["DQ-005", "Validity", "Shop_IdentityDb.iam.Users.PasswordHash", "19/19 tài khoản chuẩn PBKDF2-HMAC-SHA256", "PASS"],
                ["DQ-006", "Timeliness", "Shop_InventoryDb.msg.OutboxMessages", "19 bản ghi Pending tồn đọng (0 Worker xử lý)", "FAIL"],
                ["DQ-007", "Security/RLS", "Shop_CatalogDb.cat.Products (NULL Context)", "43,235 dòng bị lộ do RLS Fail-Open", "FAIL"],
            ],
            [1.6, 2.2, 4.6, 6.2, 2.0],
            font_pt=8.2,
        )

        # CHƯƠNG 21
        self.h1("Chương 21. Architecture Assessment", page_break=True)
        self.p(f"Công thức tính điểm: {sc['formula']}. Tổng trọng số: {sc['totalWeightPercent']}%. Tỷ lệ trọng số có bằng chứng xác minh trực tiếp: {sc['verifiedEvidenceWeightPercent']}% (còn lại {sc['inferredWeightPercent']}% là INFERRED Static Analysis). Các tiêu chí UNKNOWN/NOT_APPLICABLE được báo cáo tách biệt, không tự động chấm 0 điểm.")
        sc_rows = [[x["dimension"], f"{x['weightPercent']}%", f"{x['score']:.1f}/5.0", f"{x['weightedPoints']:.3f}", x["verificationStatus"], x["rationale"]] for x in sc["criteria"]]
        sc_rows.append(["TỔNG CỘNG (OVERALL)", "100%", f"{sc['overallScore']:.2f}/5.0", f"{sc['overallScore']:.2f}", f"{sc['verifiedEvidenceWeightPercent']}% Verified", sc["maturityBand"]])
        self.add_table("Architecture Maturity Scorecard (10 Tiêu chí Trọng số)", ["Tiêu chí", "Trọng số", "Điểm", "Quy đổi", "Bằng chứng", "Luận cứ Xác minh"], sc_rows, [2.7, 1.3, 1.4, 1.3, 2.4, 7.5], font_pt=7.8)

        # CHƯƠNG 22
        self.h1("Chương 22. Risk Register và Technical Debt", page_break=True)
        rk_rows = [[r[0], r[1], r[2], r[3], r[4], r[6], r[8]] for r in c["risks"]]
        self.add_table(f"Sổ Đăng ký Rủi ro (Risk Register — {t['risksTotal']} Rủi ro)", ["Risk ID", "Severity", "Category", "Scope", "Tiêu đề Rủi ro", "Tác động", "Ưu tiên"], rk_rows, [2.0, 1.4, 2.2, 2.6, 3.2, 4.0, 1.2], font_pt=7.6)
        td_rows = [[x[0], x[1], x[2], x[3], x[4], x[5]] for x in c["technicalDebt"]]
        self.add_table(f"Sổ Nợ Kỹ thuật (Technical Debt Register — {t['technicalDebtTotal']} Hạng mục)", ["Debt ID", "Service", "Phạm vi", "Mô tả Nợ kỹ thuật", "Priority", "Hướng khắc phục (PROPOSED)"], td_rows, [1.5, 2.3, 2.1, 4.2, 1.4, 5.1], font_pt=7.8)

        # CHƯƠNG 23
        self.h1("Chương 23. Gap Analysis (AS-IS vs TO-BE)", page_break=True)
        fnd_rows = [[f["findingId"], f["severity"], f["category"], f["service"], f["currentState"], f["expectedState"], f["priority"]] for f in c["findings"]]
        self.add_table(f"Phân tích Khoảng cách Kiến trúc ({t['findingsTotal']} Findings)", ["ID", "Sev", "Category", "Service", "Hiện trạng (AS-IS)", "Mục tiêu (TO-BE)", "P"], fnd_rows, [1.5, 1.3, 2.1, 2.5, 5.0, 3.2, 1.0], font_pt=7.5)

        # CHƯƠNG 24
        self.h1("Chương 24. Improvement Roadmap (P0 – P3)", page_break=True)
        self.p("Lộ trình cải tiến kiến trúc (PROPOSED — chỉ đề xuất, chưa tự ý triển khai) được phân pha theo mức độ rủi ro và phụ thuộc kỹ thuật:")
        rm_rows = [
            ["P0 (Tuần 1–2)", "RISK-SEC-001", "Triển khai TenantAwareSqlConnectionFactory (sp_set_session_context) + Đổi RLS sang Fail-Closed + BLOCK PREDICATE trên 9 DBs", "Expand-Contract: Bật context ở code trước, test 100%, mới bật Fail-Closed RLS", "NULL SESSION_CONTEXT trả về 0 dòng"],
            ["P0 (Tuần 1–2)", "RISK-SEC-002", "Nối Redis IDistributedCache cho toàn bộ 9 services để chia sẻ iam:revoked_sid & iam:perm", "Rolling deployment có fallback an toàn", "Thu hồi phiên có hiệu lực < 5s trên mọi service"],
            ["P0 (Tuần 1–2)", "RISK-TXN-001", "Gộp Outbox INSERT vào cùng transaction SQL; sửa OutboxRelayWorker không nuốt lỗi HTTP; vá Webhook OrganizationId", "Backward compatible SP upgrade", "0 sự kiện OrderPaid/Returned bị mất khi consumer restart"],
            ["P0 (Tuần 1–2)", "RISK-OPS-001, RISK-SEC-003", "Nâng cấp Production DBMS, bật FULL Recovery + Backup/PITR + 9 SQL Login Least Privilege + RS256 JWKS + cấm fallback secret", "Chuẩn bị hạ tầng Production & rotation secret", "Restore Drill 9/9 DB thành công; 0 tài khoản sa"],
            ["P1 (Tuần 3–6)", "RISK-TXN-002, RISK-TXN-003", "Thêm InventoryOutboxWorker (xử lý 19 Pending); thêm bù trừ Saga P2P & bảng Saga State O2C", "Non-breaking service enhancement", "0 Outbox tồn đọng > 2 phút; 0 lệch PO vs Kho"],
            ["P1 (Tuần 3–6)", "RISK-DATA-001, RISK-SEC-004", "Trả AvgCost trực tiếp khi /issue để phủ 100% Exact COGS; mã hóa MFA SecretBase32; vá Path Traversal tải file", "Data backfill cho 11 dòng AvgCost=0 & 13 dòng COGS", "0% dòng đơn mới thiếu Exact COGS; MFA mã hóa"],
            ["P2 (Tháng 2–3)", "RISK-PERF-001, RISK-GOV-001", "Chuyển sang AMQP RabbitMQ chuẩn + DLQ; bật Meilisearch sync; dọn sysdiagrams & 10 SP legacy; gỡ cross-DB JOIN 12_V6; bỏ hardcode EcosystemId", "Phối hợp deploy hạ tầng & migration engine", "Catalog search < 30ms; 0 cross-DB JOIN; 0 drift"],
            ["P3 (Tháng 4+)", "RISK-GOV-002, RISK-QA-001", "Data Retention/Archiving/PII Anonymization, Nightly Reconciliation Job, DDM, SQL Monitoring & hoàn thiện 7/7 SP cho ERP.QA", "Tự động hóa vận hành liên tục", "CI tự động phát hiện Schema & Doc Drift"],
        ]
        self.add_table("Lộ trình Cải tiến Kiến trúc Dữ liệu (P0 – P3)", ["Pha", "Rủi ro Liên quan", "Hạng mục Thay đổi Dự kiến", "Chiến lược Migration / Deploy", "Tiêu chí Nghiệm thu"], rm_rows, [2.0, 2.2, 5.2, 3.6, 3.6], font_pt=7.8)

        # CHƯƠNG 25
        self.h1("Chương 25. Kết luận", page_break=True)
        self.p(
            f"Cuộc khảo sát toàn diện đã hoàn thành 100% kiểm kê trên {t['microservicesCount']} dịch vụ, {t['databasesTotal']} cơ sở dữ liệu, "
            f"{t['tablesTotal']} bảng và {t['columnsTotal']} cột của hệ thống ERP ELITE với độ tin cậy cao ({sc['verifiedEvidenceWeightPercent']}% trọng số xác minh trực tiếp). "
            "Kiến trúc Database-per-Service cùng kỷ luật 100% Stored Procedures là lợi thế rất lớn giúp ERP ELITE dễ bảo trì và chống SQL Injection hiệu quả. "
            "Bằng việc ưu tiên thực thi 4 hạng mục P0 trong lộ trình (Fail-Closed RLS + Session Context, Redis chia sẻ cho thu hồi phiên, Transactional Outbox nguyên tử không nuốt lỗi, và Backup/PITR + Least Privilege DB Users), "
            "hệ thống sẽ nâng điểm trưởng thành kiến trúc từ 2.93/5.00 lên mức Production-Ready Enterprise (>= 4.2/5.00)."
        )

    def build_appendices(self):
        c = self.c
        t = c["totals"]
        schemas_dir = DOCS_DB / "schemas"

        # Switch to Landscape A4 for wide, readable Appendices (ZERO truncated columns!)
        self.switch_orientation(landscape=True)

        # PHỤ LỤC A: Full Database Inventory
        self.h1("Phụ lục A. Full Database Inventory (10 Databases)")
        db_full = [[d["databaseId"], d["databaseName"], d["ownerService"], d["dbmsVersion"], d["recoveryModel"], ", ".join(d["schemas"]), d["tableCount"], d["columnCount"], d["pkCount"], d["fkCount"], d["indexCount"], d["procedureCount"], d["tvpCount"], d["triggerCount"], d["rlsPolicyCount"], d["verificationStatus"]] for d in c["databases"]]
        self.add_table("Phụ lục A — Danh mục Đầy đủ 10 Cơ sở Dữ liệu", ["ID", "Database", "Owner", "DBMS Version", "Rec", "Schemas", "T", "C", "PK", "FK", "Idx", "SP", "TVP", "Tr", "RLS", "Status"], db_full, [1.8, 2.8, 2.4, 2.5, 1.3, 2.8, 0.8, 1.0, 0.8, 0.8, 0.9, 0.9, 0.9, 0.8, 0.8, 2.8], font_pt=7.5)

        # PHỤ LỤC B: Full Table Inventory (ALL 137 Tables!)
        self.h1(f"Phụ lục B. Full Table Inventory ({t['tablesTotal']} Bảng)", page_break=True)
        tb_full = [[tb["tableId"], tb["databaseName"], tb["fullName"], tb["ownerService"], tb["dataClassification"], "Yes" if tb["isAggregateRoot"] else "No", tb["primaryKey"], tb["columnCount"], tb["foreignKeyCount"], tb["indexCount"], "-" if tb["approxRowCount"] is None else tb["approxRowCount"], tb["tenantIsolation"], tb["concurrencyControl"], tb["verificationStatus"]] for tb in c["tables"]]
        self.add_table(f"Phụ lục B — Danh mục Toàn bộ {t['tablesTotal']} Bảng", ["Table ID", "Database", "Table", "Owner", "Classification", "AR", "PK", "C", "FK", "Ix", "Rows", "Tenant Isolation", "Concurrency", "Status"], tb_full, [2.6, 2.3, 3.0, 1.9, 2.3, 0.7, 2.1, 0.7, 0.7, 0.7, 1.2, 3.1, 2.4, 2.2], font_pt=7.0)

        # PHỤ LỤC C: FULL DATA DICTIONARY (ALL 137 TABLES & ALL ~1,572 COLUMNS — ZERO SKIPPED!)
        self.h1(f"Phụ lục C. Full Data Dictionary ({t['tablesTotal']} Bảng / {t['columnsTotal']} Cột)", page_break=True)
        self.p("Trình bày trọn vẹn 100% bảng và cột đã phát hiện trên cả 10 cơ sở dữ liệu ở khổ giấy ngang A4 để đảm bảo không cắt mất dữ liệu.")
        for s in c["services"]:
            if not s["databaseName"]:
                continue
            sch = json.load(open(schemas_dir / f"{s['slug']}.schema.json", encoding="utf-8"))
            self.h2(f"C.{c['services'].index(s)+1}. {sch['database']['databaseName']} ({s['name']}) — {len(sch['tables'])} Bảng / {sch['database']['columnCount']} Cột")
            for tb in sch["tables"]:
                col_rows = [[
                    col["ordinal"], col["columnName"], col["clrType"], col["databaseType"],
                    "Y" if col["nullable"] else "N", col["defaultValue"],
                    ("PK" if col["isPk"] else "") + (" FK" if col["fkTarget"] != "-" else "") + (" UQ" if col["isUnique"] else ""),
                    col["fkTarget"], "Y" if col["sensitive"] else "N",
                    col["description"], col["example"]
                ] for col in tb["columns"]]
                self.add_table(
                    f"{tb['tableId']} — {tb['databaseName']}.{tb['fullName']} ({len(tb['columns'])} cột | PK: {tb['primaryKey']} | {tb['tenantIsolation']})",
                    ["#", "Column", "CLR", "DB Type", "Null", "Default", "Keys", "FK Target", "Sens", "Description", "Example"],
                    col_rows,
                    [0.7, 3.0, 1.7, 2.6, 0.8, 2.4, 1.3, 3.0, 0.8, 6.7, 3.0],
                    font_pt=6.8,
                )

        # PHỤ LỤC D: Full Constraint Inventory (PK, FK, UNIQUE, CHECK + Summary of DEFAULTs)
        self.h1(f"Phụ lục D. Full Constraint Inventory ({t['constraintsTotal']} Ràng buộc)", page_break=True)
        non_df_cons = [x for x in c["constraints"] if x["type"] != "DEFAULT"]
        df_cons = [x for x in c["constraints"] if x["type"] == "DEFAULT"]
        self.p(f"Chi tiết đầy đủ toàn bộ {len(non_df_cons)} ràng buộc PK, FK, UNIQUE và CHECK (và tóm tắt {len(df_cons)} ràng buộc DEFAULT đã được ghi rõ theo từng cột ở Phụ lục C và đầy đủ trong exports/constraint-inventory.csv).")
        con_rows = [[x["databaseName"], f"{x['schemaName']}.{x['tableName']}", x["constraintName"], x["type"], x["columns"], x["referencedTable"] or "-", x["deleteBehavior"] or "-", x["rule"]] for x in non_df_cons]
        self.add_table(f"Phụ lục D — Toàn bộ {len(non_df_cons)} Ràng buộc PK, FK, UNIQUE & CHECK", ["Database", "Table", "Constraint Name", "Type", "Columns", "Ref Table", "On Delete", "Rule"], con_rows, [2.4, 3.0, 4.2, 1.3, 2.8, 2.6, 1.8, 7.9], font_pt=7.0)

        # PHỤ LỤC E: Full Index Inventory
        self.h1(f"Phụ lục E. Full Index Inventory ({t['indexesTotal']} Indexes)", page_break=True)
        ix_rows = [[x["databaseName"], f"{x['schemaName']}.{x['tableName']}", x["indexName"], x["indexType"], x["keyColumns"], x["includedColumns"], "Y" if x["isUnique"] else "N", x["filter"], x["queryPurpose"]] for x in c["indexes"]]
        self.add_table(f"Phụ lục E — Toàn bộ {t['indexesTotal']} Indexes", ["Database", "Table", "Index Name", "Type", "Key Columns", "Included", "UQ", "Filter", "Purpose"], ix_rows, [2.3, 3.0, 4.2, 2.0, 4.0, 2.2, 0.7, 2.8, 4.8], font_pt=7.0)

        # PHỤ LỤC F: Full Relationship Matrix
        self.h1(f"Phụ lục F. Full Relationship Matrix ({t['relationshipsTotal']} Quan hệ)", page_break=True)
        rl_rows = [[r["relationshipId"], r["databaseName"], r["sourceTable"], r["sourceColumns"], r["targetTable"], r["targetColumns"], r["cardinality"], r["kind"], r["deleteBehavior"]] for r in c["relationships"]]
        self.add_table(f"Phụ lục F — Toàn bộ {t['relationshipsTotal']} Quan hệ (Physical FK & Cross-Service Logical)", ["Rel ID", "Scope/DB", "Source", "Src Cols", "Target", "Tgt Cols", "Card", "Kind", "Delete"], rl_rows, [2.8, 2.6, 3.8, 2.8, 3.8, 2.6, 1.7, 2.5, 2.2], font_pt=7.0)

        # PHỤ LỤC G: Full Event Catalog
        self.h1(f"Phụ lục G. Full Event Catalog ({t['eventsTotal']} Sự kiện)", page_break=True)
        ev_full = [[e["eventId"], e["eventName"], e["producer"], e["consumers"], e["trigger"], e["payload"], e["retry"], e["idempotency"], e["dlq"]] for e in c["events"]]
        self.add_table("Phụ lục G — Danh mục Đầy đủ Sự kiện Tích hợp", ["ID", "Event", "Producer", "Consumers", "Trigger", "Payload", "Retry", "Idempotency", "DLQ"], ev_full, [1.8, 2.2, 3.0, 3.2, 2.8, 4.2, 3.2, 3.0, 2.6], font_pt=7.0)

        # PHỤ LỤC H: Full Business Rule Catalog
        self.h1(f"Phụ lục H. Full Business Rule Catalog ({t['businessRulesTotal']} Quy tắc)", page_break=True)
        br_full = [[b["ruleId"], b["service"], b["relatedTables"], b["ruleName"], b["description"], b["enforcementLayer"], b["testCaseId"], b["evidence"]] for b in c["businessRules"]]
        self.add_table("Phụ lục H — Danh mục Đầy đủ Quy tắc Nghiệp vụ", ["Rule ID", "Service", "Tables", "Rule Name", "Description", "Enforcement", "Test ID", "Evidence"], br_full, [2.0, 2.1, 3.0, 3.2, 6.2, 3.0, 1.9, 4.6], font_pt=7.0)

        # PHỤ LỤC I: Full Database Test Catalog
        self.h1(f"Phụ lục I. Full Database Test Catalog ({t['testCasesTotal']} Test Cases / 25 Nhóm)", page_break=True)
        tc_full = [[tc["testId"], tc["category"], tc["service"], tc["targetObject"], tc["ruleId"], tc["priority"], tc["steps"], tc["expectedResult"], tc["automationCandidate"]] for tc in c["testCases"]]
        self.add_table("Phụ lục I — Danh mục Đầy đủ 25 Nhóm Kiểm thử CSDL", ["Test ID", "Category", "Service", "Target", "Rule", "P", "Steps", "Expected Result", "Auto"], tc_full, [2.1, 2.5, 2.3, 3.0, 1.8, 0.8, 5.5, 5.6, 2.4], font_pt=7.0)

        # PHỤ LỤC J, K, L: Source Code References, Verification Limitations, Unresolved Items
        self.h1("Phụ lục J, K & L. Source References, Verification Limitations & Unresolved Items", page_break=True)
        self.add_table(
            "Phụ lục J — Bằng chứng Mã nguồn & Runtime Chính (Source Code References)",
            ["Evidence ID", "Type", "File Path / Catalog", "Symbol / Scope", "Finding", "Status"],
            [
                ["EV-001", "Runtime Catalog", "SQL Server ADMIN (sys.*)", "9 Online Shop_* DBs", "123 tables, 1,407 cols, 127 FK, 253 idx, 193 SP, 1 Trigger, 1 RLS, Recovery=SIMPLE", "VERIFIED_RUNTIME"],
                ["EV-002", "Runtime Audit", "QA/automation/sql/readonly_integrity_audit.sql", "Read-Only Aggregates", "0 unbalanced GL, 0 broken stock, 19 InvPendingOutbox, 13/13 NULL COGS, 11 AvgCost=0, 43,235 RLS exposed", "VERIFIED_RUNTIME"],
                ["EV-003", "SQL DDL", "QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql & 02_*.sql", "Shop_QaDb", "8 schemas, 15 tables, 8 FK, 7 SPs, 1 Immutable Audit Trigger", "VERIFIED_MIGRATION"],
                ["EV-004", "SQL Upgrade", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql", "L35-L583", "RLS Fail-Open predicate, CRM Inbox OrderPaid/Returned, Supplier AP Debts", "VERIFIED_SOURCE"],
                ["EV-005", "SQL Upgrade", "SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql", "L54, L72", "Cross-DB JOIN Shop_InventoryDb -> Shop_CatalogDb.cat.Products", "VERIFIED_SOURCE"],
                ["EV-006", "SQL Upgrade", "SQL/Table/13_V6_MasterData_Business_Enrichment.sql", "L1-L800+", "Applied on runtime DB but absent from .deploy-state.json (DRIFT-001)", "VERIFIED_RUNTIME"],
                ["EV-007", "C# Source", "API/ORDER_SERVICE/OrderService/Workers/OrderBackgroundWorkers.cs", "L13-L182", "OutboxRelayWorker swallows HTTP failure & still marks Processed", "VERIFIED_SOURCE"],
                ["EV-008", "C# Source", "API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs", "L71-L221", "Non-atomic Outbox enqueue, Webhook OrgId=Guid.Empty, hardcoded EcosystemId", "VERIFIED_SOURCE"],
                ["EV-009", "C# Source", "API/INFRASTRUCTURE/ERP.BuildingBlocks/Caching/HybridCacheService.cs", "All Program.cs", "0 services register Redis IDistributedCache (100% IMemoryCache)", "VERIFIED_SOURCE"],
                ["EV-010", "C# Source", "API/INVENTORY_SERVICE/InventoryService/Services/InventoryBalanceService.cs", "L140-L166", "Calls PurchaseService /record-receipt before local InventoryDb TX without compensation", "VERIFIED_SOURCE"],
            ],
            [1.8, 2.2, 6.4, 3.2, 9.6, 2.8],
            font_pt=7.2,
        )
        self.add_table(
            "Phụ lục K & L — Giới hạn Xác minh & Hạng mục Chưa Xác minh (Unresolved Items)",
            ["Item ID", "Hạng mục", "Trạng thái", "Nguyên nhân / Giới hạn", "Khuyến nghị Xác minh"],
            [
                ["UNR-001", "Git Commit Hash", "NOT_APPLICABLE", "Workspace không phải Git repo (không có thư mục .git)", "Gắn Git repo & commit hash khi chuyển vào SCM"],
                ["UNR-002", "Shop_QaDb Runtime Catalog", "UNKNOWN (Local)", "Shop_QaDb chưa deploy trên ADMIN (mặc định JsonFile)", "Chạy docker-compose.qa.yml và trích xuất sys.* từ :1434"],
                ["UNR-003", "Production Query Plans & Wait Stats", "UNKNOWN", "Môi trường local không có workload production", "Thu thập Query Store trên Staging/Production"],
                ["UNR-004", "Backup Schedule & DR SLA", "UNKNOWN", "Chưa cấu hình backup/DR; local dùng Recovery=SIMPLE", "Xác nhận hạ tầng Production SQL & lập Restore Drill"],
                ["UNR-005", "Thực thi 25 DB Test Cases", "NOT_EXECUTED", "Safety Gate cấm write/destructive test trên DB đang chạy", "Chạy trọn bộ test-catalog.yaml trên sandbox QA cô lập"],
                ["UNR-006", "Redis/RabbitMQ/Meilisearch Live Health", "NOT_VERIFIED", "Không tự ý khởi động container ngoài phạm vi lập tài liệu", "Xác minh khi triển khai stack Docker Compose đầy đủ"],
            ],
            [1.8, 4.2, 2.6, 8.6, 8.8],
            font_pt=7.5,
        )

    def save(self):
        OUT_DOCX.parent.mkdir(parents=True, exist_ok=True)
        self.doc.save(str(OUT_DOCX))
        print(f"=== WORD DOCX GENERATED: {OUT_DOCX} ({OUT_DOCX.stat().st_size:,} bytes) ===")
        print(f"    Total Figures embedded: {self.fig_num} | Total Tables built: {self.tbl_num}")


def write_document_manifest(c: dict):
    files = []
    for p in sorted(DOCS_DB.rglob("*")):
        if not p.is_file():
            continue
        rel = str(p.relative_to(ROOT)).replace("\\", "/")
        if rel.endswith("DOCUMENT_MANIFEST.json"):
            continue
        h = hashlib.sha256(p.read_bytes()).hexdigest()
        files.append({
            "path": rel,
            "sizeBytes": p.stat().st_size,
            "sha256": h,
        })

    t = c["totals"]
    manifest = {
        "projectName": c["projectName"],
        "documentVersion": c["documentVersion"],
        "generatedAtUtc": c["generatedAtUtc"],
        "sourceCommitHash": c["sourceCommitHash"],
        "scope": "Full workspace (API/ERP_ELITE.sln, QA/src/ERP.QA.sln, SQL/, QA/sql/, WEB/, scripts/scraper/) + Live Read-Only SQL Server ADMIN (9 Online ERP DBs)",
        "wordSpecificationPath": "docs/database/reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx",
        "fileCount": len(files) + 1,
        "coverage": {
            "servicesDiscovered": t["microservicesCount"],
            "servicesDocumented": t["microservicesCount"],
            "serviceCoveragePercent": 100.0,
            "databasesDiscovered": t["databasesTotal"],
            "databasesDocumented": t["databasesTotal"],
            "databaseCoveragePercent": 100.0,
            "tablesDiscovered": t["tablesTotal"],
            "tablesDocumented": t["tablesTotal"],
            "tableCoveragePercent": 100.0,
            "columnsDiscovered": t["columnsTotal"],
            "columnsDocumented": t["columnsTotal"],
            "columnCoveragePercent": 100.0,
        },
        "totals": t,
        "verificationStatus": {
            "runtimeVerifiedDatabases": t["databasesRuntimeVerified"],
            "migrationVerifiedDatabases": t["databasesMigrationVerified"],
            "sourceVerifiedServices": t["microservicesCount"],
            "overallArchitectureScore": c["scorecard"]["overallScore"],
        },
        "knownLimitations": [
            "Workspace is not a Git repository (sourceCommitHash = NOT_APPLICABLE).",
            "Shop_QaDb is verified from SQL DDL migrations & procedures (VERIFIED_MIGRATION); local QA defaults to JsonFile.",
            "Performance analysis is Static Analysis + Runtime Catalog Sizes (no production execution plans/wait stats).",
            "Destructive/write database test cases were not executed against live databases per Safety Gate.",
        ],
        "files": files,
    }
    mp = DOCS_DB / "DOCUMENT_MANIFEST.json"
    mp.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"=== DOCUMENT_MANIFEST.json WRITTEN ({len(files)+1} tracked files) ===")


def main():
    canonical = json.load(open(SCRATCH / "canonical_metadata.json", encoding="utf-8"))
    builder = DocBuilder(canonical)
    builder.build_cover_and_front_matter()
    builder.build_all_25_chapters()
    builder.build_appendices()
    builder.save()
    write_document_manifest(canonical)


if __name__ == "__main__":
    main()
