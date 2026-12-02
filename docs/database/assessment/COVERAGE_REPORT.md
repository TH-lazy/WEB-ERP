# Documentation Coverage Report — ERP ELITE

> Tính dựa trên toàn bộ đối tượng phát hiện trong phạm vi workspace `<repo-root>` và máy chủ SQL Server `ADMIN`.

| Hạng mục | Phát hiện được | Đã lập tài liệu | Tỷ lệ Coverage | Ghi chú phạm vi |
|---|---:|---:|---:|---|
| Microservices & Platform Services | 11 | 11 | **100.0%** | 9 ERP DB Services + `ERP.QA` + `ApiGateway` |
| Databases | 10 | 10 | **100.0%** | 9 `VERIFIED_RUNTIME` + 1 `VERIFIED_MIGRATION` (`Shop_QaDb`) |
| Schemas | 36 | 36 | **100.0%** | Đầy đủ tất cả schema nghiệp vụ, messaging & QA |
| Tables (Data Dictionary) | 138 | 138 | **100.0%** | Bao gồm cả 2 bảng `dbo.sysdiagrams` gắn nhãn drift |
| Columns (Full Column Spec) | 1567 | 1567 | **100.0%** | 100% cột có đủ kiểu, nullable, default, PK/FK, nhạy cảm, ví dụ giả lập |
| Constraints (PK/FK/UQ/CK/DF) | 847 | 847 | **100.0%** | Trích xuất đầy đủ từ catalog & DDL |
| Indexes | 283 | 283 | **100.0%** | Trích xuất đầy đủ từ catalog & DDL |
| Cross-Service References | 19 | 19 | **100.0%** | Đã ánh xạ đầy đủ từ C# HTTP clients, Outbox & SQL |
| Integration Events | 5 | 5 | **100.0%** | Bao gồm cả Inventory Outbox mồ côi |
| Database Test Categories | 25 | 25 | **100.0%** | Đủ 25 nhóm chuẩn trong `test-catalog.yaml` |
| **Giới hạn chưa xác minh** | — | — | Xem `UNRESOLVED_ITEMS.md` | Production query stats/execution plans, backup SLA, triển khai `Shop_QaDb` trên SQL 2022 container |
