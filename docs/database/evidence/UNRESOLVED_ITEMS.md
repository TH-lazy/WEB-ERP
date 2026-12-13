# Unresolved Items & Verification Limitations — ERP ELITE

| Item ID | Hạng mục | Trạng thái | Nguyên nhân / Giới hạn | Hành động đề xuất để xác minh |
|---|---|---|---|---|
| UNR-001 | Git Commit Hash | `NOT_APPLICABLE` | Workspace `<repo-root>` không chứa thư mục `.git` | Khởi tạo/đồng bộ Git repository và gắn commit hash vào `DOCUMENT_MANIFEST.json` |
| UNR-002 | Deployed Runtime của `Shop_QaDb` | `UNKNOWN` (Local) | `Shop_QaDb` chưa được triển khai trên máy chủ SQL dùng chung (môi trường local chạy `JsonFileQaRepository`) | Khởi chạy `docker compose -f QA/deployment/docker-compose.qa.yml up` và trích xuất `sys.*` từ cổng `:1434` |
| UNR-003 | Production Query Execution Plans & DMV Wait Stats | `UNKNOWN` | Không có tải production và không có dữ liệu giám sát thời gian dài trên máy local | Thu thập Query Store / `sys.dm_exec_query_stats` trên môi trường Staging/Production có tải thực |
| UNR-004 | Production Backup Schedule, RPO/RTO & DR Runbook | `UNKNOWN` | Không tìm thấy cấu hình backup/DR trong workspace; local chạy `SIMPLE` recovery | Xác nhận hạ tầng vận hành thực tế (Cloud Managed SQL / On-Premise Backup Agent) |
| UNR-005 | Kết quả Thực thi 25 Database Test Cases | `NOT_EXECUTED` | Tuân thủ Safety Gate: chỉ thực thi read-only catalog & audit, không chạy destructive/write tests | Thực thi trọn bộ `test-catalog.yaml` trên sandbox QA cô lập (`ERP.QA`) |
| UNR-006 | Trạng thái thực tế của Redis / RabbitMQ / Meilisearch Container | `NOT_VERIFIED` | Chỉ xác minh cấu hình trong `docker-compose.yml` và C# DI (không khởi động container mới) | Kiểm tra runtime khi triển khai stack Docker Compose đầy đủ |
