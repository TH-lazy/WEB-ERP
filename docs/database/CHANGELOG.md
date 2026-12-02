# Changelog — Database Documentation & Governance Framework

## [v1.0.0] — 2026-11-29

### Added
- Khởi tạo toàn bộ bộ tài liệu **Database Documentation & Governance Framework** cho dự án **ERP ELITE**.
- Trích xuất metadata read-only trực tiếp từ SQL Server 2019 Express (`ADMIN`) cho **9 cơ sở dữ liệu runtime** (`VERIFIED_RUNTIME`: 123 bảng, 1,407 cột, 127 FK, 253 indexes, 193 SPs) và phân tích DDL cho `Shop_QaDb` (`VERIFIED_MIGRATION`: 15 bảng, 160 cột, 8 FK, 7 SPs).
- Hoàn thiện 11 hồ sơ đặc tả dịch vụ (10 service sở hữu CSDL + `ApiGateway` stateless), đầy đủ 39 hạng mục chuẩn cho từng service.
- Xây dựng hệ thống metadata máy đọc (`schemas/*.schema.json`, 7 file `exports/*.csv`, `testing/test-catalog.yaml`, `DOCUMENT_MANIFEST.json`).
- Tạo 18 sơ đồ Mermaid (`diagrams/*.mmd`) và kết xuất hình ảnh vector độ phân giải cao nhúng vào tài liệu Word `reports/DATABASE_ARCHITECTURE_AND_DESIGN_SPECIFICATION.docx`.
- Xây dựng bộ script tự động hóa Continuous Documentation & Quality Gate tại `docs/database/scripts/`.
