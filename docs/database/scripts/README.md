# Continuous Documentation & Automation Scripts — ERP ELITE

Bộ script trong `docs/database/scripts/` triển khai cơ chế **Single Source of Truth** giúp tái tạo và kiểm tra toàn bộ tài liệu Markdown, JSON Schema, CSV, YAML, Mermaid, hình ảnh sơ đồ và tài liệu Word `.docx` một cách lặp lại (idempotent — chạy nhiều lần không tạo nội dung trùng lặp).

## 1. Cấu trúc Thư mục Script

- `scripts/metadata/extract_runtime_metadata.py`: Truy vấn **chỉ đọc (`sys.*`)** tới SQL Server `ADMIN` (không đọc dữ liệu PII, không sửa đổi schema/dữ liệu).
- `scripts/metadata/extract_source_metadata.py`: Phân tích tĩnh mã nguồn C# (`API/`, `QA/src/`) và 51 file SQL (`SQL/`, `QA/sql/`).
- `scripts/metadata/build_canonical_metadata.py`: Hợp nhất metadata thành nguồn chuẩn duy nhất, sinh `schemas/*.schema.json`, 7 file `exports/*.csv` và `testing/test-catalog.yaml`.
- `scripts/documentation/generate_diagrams.py`: Sinh 18 sơ đồ Mermaid (`diagrams/*.mmd`) và kết xuất hình ảnh vector PNG độ phân giải cao.
- `scripts/documentation/generate_markdown_docs.py`: Sinh toàn bộ cây tài liệu Markdown chuẩn hóa trong `docs/database/`.
- `scripts/documentation/generate_word_report.py`: Sinh file Microsoft Word chuyên nghiệp `reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx` và cập nhật `DOCUMENT_MANIFEST.json` kèm SHA-256 checksums.
- `scripts/validation/validate_framework.py`: Chạy toàn bộ **Coverage Gate, Integrity Gate, Word Quality Gate và Safety Gate** (kiểm tra trùng ID, tính hợp lệ JSON/CSV/YAML/DOCX, liên kết nội bộ, phát hiện lộ secret, đồng bộ số liệu giữa Markdown và Word).

## 2. Quy trình Cập nhật Tài liệu Tự động (Khi có Thay đổi Schema / Code)

```powershell
# Bước 1: Trích xuất metadata read-only từ SQL Server & mã nguồn
python docs/database/scripts/metadata/extract_runtime_metadata.py
python docs/database/scripts/metadata/extract_source_metadata.py

# Bước 2: Xây dựng nguồn metadata chuẩn + JSON/CSV/YAML
python docs/database/scripts/metadata/build_canonical_metadata.py

# Bước 3: Sinh sơ đồ Mermaid & ảnh PNG + Markdown + Word DOCX
python docs/database/scripts/documentation/generate_diagrams.py
python docs/database/scripts/documentation/generate_markdown_docs.py
python docs/database/scripts/documentation/generate_word_report.py

# Bước 4: Chạy Quality Gates & Schema Drift Check
python docs/database/scripts/validation/validate_framework.py
```

## 3. Đề xuất Tích hợp CI/CD (`PROPOSED` — Chưa tự ý sửa `.github/workflows/ci.yml`)

Khuyến nghị bổ sung một workflow GitHub Actions riêng (VD `.github/workflows/db-docs-check.yml`) kích hoạt khi có PR thay đổi `SQL/**`, `API/**/Data/**`, `API/**/Models/**`, `API/**/Repositories/**`, `QA/sql/**` để chạy `extract_source_metadata.py` + `validate_framework.py`, tự động phát hiện **Schema Drift** và **Documentation Drift** trước khi merge.
