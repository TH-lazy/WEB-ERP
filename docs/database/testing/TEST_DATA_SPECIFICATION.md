# Test Data Specification — ERP ELITE

- **Nguyên tắc bảo mật dữ liệu kiểm thử:** 100% dữ liệu kiểm thử là **dữ liệu giả lập (Synthetic Test Data)** — tuyệt đối không trích xuất hay dùng dữ liệu cá nhân (PII) khách hàng thật.
- **Bộ Seed chuẩn hóa sẵn có:**
  - `SQL/Table/Dữ liệu mẫu/00_MultiIndustry_Seed_AllDb.sql`: 8 cửa hàng đơn ngành (`70000000-...-0001` đến `0008`), 1 Ecosystem (`79000000-...-0001`), kho hàng, tài khoản mẫu.
  - `SQL/Table/Dữ liệu mẫu/02_Scraped_Catalog_Seed.sql`: Dữ liệu danh mục sản phẩm công khai 8 ngành hàng.
  - `SQL/Table/13_V6_MasterData_Business_Enrichment.sql`: Bổ sung nhà cung cấp theo ngành và cấu hình thuộc tính kỹ thuật JSON.
- **Định danh kiểm thử cách ly:** Mọi bản ghi sinh ra trong bài test tự động trên môi trường QA phải dùng tiền tố `QA-TEST-` và được dọn sạch hoặc rollback sau khi kết thúc suite.
