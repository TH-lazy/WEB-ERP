# Trung Tâm Tài Liệu Dự Án — ERP ELITE (`docs/`)

Thư mục `docs/` tập trung hệ thống tài liệu kiến trúc, đặc tả nghiệp vụ, thiết kế cơ sở dữ liệu, tài liệu bảo mật và hướng dẫn sử dụng của nền tảng **ERP ELITE**.

> **Lưu ý quản trị nguồn**: Các tài liệu bàn giao nội bộ, cấu hình bí mật cục bộ (`.env`, `appsettings.Development.json`) và mã SQL triển khai nội bộ (`SQL/`) được tách riêng ngoài repository công khai theo chuẩn bảo mật dự án.

Quyết định giữ, thêm hoặc ngừng theo dõi từng nhóm được ghi trong [bảng phân loại tài liệu Git](DOCUMENT_TRACKING_REVIEW.md). Tài liệu mang baseline V6.2/V10.1/V17.1 được giữ làm lịch sử; số liệu và kết luận của các bản này cần đối chiếu mã nguồn và bằng chứng mới trước khi dùng cho nghiệm thu hiện tại.

---

## 1. Kiến trúc & Đặc tả Hệ thống

| Tài liệu | Định dạng | Nội dung trọng tâm |
| :--- | :---: | :--- |
| [**Hồ sơ Kiến trúc & Phân tích Chuyên sâu**](ERP_ELITE_SYSTEM_DOSSIER.md) | Markdown | Toàn cảnh kiến trúc Microservices, luồng nghiệp vụ khép kín (O2C, P2P, GL TT200), 8 giải thuật lõi, 4 lớp bảo mật và lộ trình Production. |
| [**Các Bài toán ERP Khó Kinh điển & Khoảng trống Còn lại (`ERP-GAP-001`, V17.1)**](ERP_ELITE_CLASSIC_CHALLENGES_AND_GAP_ANALYSIS.md) | Markdown | Kiểm kê chuyên sâu **55 bài toán ERP kinh điển** trên mã nguồn V17.1: **25 bài toán đã giải quyết (`IMPLEMENTED`)**, **16 bài toán mới làm một phần/stub/còn lỗi (`PARTIAL`)**, và **14 bài toán chưa có (`NOT_IMPLEMENTED`)** kèm lộ trình 4 giai đoạn. |
| [**Tổng hợp Kỹ thuật Hệ thống**](PROJECT_DOCUMENTATION.md) | Markdown | Ma trận 8 cửa hàng đơn ngành (16 cổng), chế độ định danh `ECOSYSTEM_SSO` / `ISOLATED`, danh mục microservices và hướng dẫn vận hành. |
| [**Nâng cấp Mô-đun Hàng hóa & Vị trí Kho**](PRODUCT_MODULE_UPGRADE_GUIDE.md) | Markdown | Thiết kế Rich Product Profile v2, thư viện đa hình ảnh, sơ đồ vị trí kệ kho (`StorageLocations`) và giao diện cấu hình Storefront. |
| [**Lộ trình Giai đoạn Tiếp theo**](NEXT_PHASE_EXECUTION_BLUEPRINT.md) | Markdown | Định hướng mở rộng E2E/Load Testing, Broker Fan-out, Sandbox thanh toán/vận chuyển/HĐĐT Việt Nam và hạ tầng Kubernetes/Observability. |

---

## 2. Hướng dẫn Sử dụng (User Manual)

| Tài liệu | Định dạng | Nội dung trọng tâm |
| :--- | :---: | :--- |
| [**Hướng dẫn Sử dụng ERP ELITE (`V18.0` — Hiện hành)**](ERP_ELITE_USER_MANUAL_V18_0.md) | Markdown | Hướng dẫn vận hành chuẩn `V18.0` (`ERP-UM-002`): Multi-Theme/Showcase, POS Shifts, F&B Floor/KDS/QR, Print Designer, Handheld Offline Sync, Purchase Returns/Landed Cost, HĐĐT NĐ 123, VNPay/MoMo/VietQR & Kế toán VAS. |
| [**Hướng dẫn Sử dụng ERP ELITE (V10.1 — Lưu trữ)**](ERP_ELITE_USER_MANUAL_V10_1.md) | Markdown | Hướng dẫn thao tác chi tiết phiên bản `V10.1` kèm **50+ ảnh chụp màn hình thực tế** (`docs/images/user-manual/`). |

Bản Word/PDF V10.1 được lưu cục bộ và ngừng theo dõi trong Git vì đã được V18.0 thay thế. Markdown V10.1 cùng ảnh minh họa vẫn được theo dõi để tra cứu lịch sử.

---

## 3. Thiết kế Bảo mật & Định danh (`Identity & Hardening`)

| Tài liệu | Phạm vi | Nội dung trọng tâm |
| :--- | :--- | :--- |
| [**Tổng hợp Nâng cấp Bảo mật Toàn Hệ thống**](SYSTEM_SECURITY_BUSINESS_AUDIT.md) | Cross-Services | 10 hạng mục gia cố bảo mật & nghiệp vụ (Loyalty IDOR, Webhook Replay Window, Field-Level Cost Redaction, BOLA/Tenant Precedence, Gateway Edge Guards, Refresh Token Rotation). |
| [**Kiến trúc Định danh AS-IS**](identity/IDENTITY_AS_IS.md) | `IdentityService` | Mô tả hiện trạng xác thực, phân quyền RBAC/PBAC và quản trị phiên trước đợt nâng cấp bảo mật. |
| [**Phân tích Khoảng trống IAM**](identity/IDENTITY_GAP_ANALYSIS.md) | `IdentityService` | Đối chiếu các lỗ hổng IAM đã phát hiện và bằng chứng khắc phục. |
| [**Kiến trúc Định danh TO-BE**](identity/IDENTITY_TO_BE.md) | `IdentityService` | Thiết kế mục tiêu cho JWT HS256/RS256 + JWKS, TOTP MFA, Explicit Deny và `UserRoleScopes`. |
| [**Lộ trình Nâng cấp IAM**](identity/IDENTITY_UPGRADE_ROADMAP.md) | `IdentityService` | Phân pha triển khai không gián đoạn (Zero-Downtime Rollout). |
| [**Kế hoạch Kiểm thử Bảo mật IAM**](identity/IDENTITY_SECURITY_TEST_PLAN.md) | `IdentityService` | Ma trận kiểm thử tự động `T01–T18` và quy trình rollback an toàn. |

---

## 4. Các Phân hệ Tài liệu Chuyên biệt Khác

- **Kiến trúc & Quản trị Cơ sở Dữ liệu**: [`docs/database/README.md`](database/README.md) — Đặc tả Database-per-Service, sơ đồ ERD Mermaid, Data Dictionary và quy chuẩn Stored Procedures.
- **Kiến trúc Frontend (`WEB/`)**: [`WEB/README.md`](../WEB/README.md) — Kiến trúc React 19 + Vite 8, 14 mô-đun nghiệp vụ, hệ thống Design Tokens và Handheld PWA.
- **Nền tảng Kiểm thử Độc lập (`QA/`)**: [`QA/README.md`](../QA/README.md) — Kiến trúc QA Control Plane, 9 runner thực thi và chính sách `EnvironmentGuard`.
- **Tổng quan Dự án (Root)**: [`README.md`](../README.md) — Tổng quan nhanh, hình ảnh minh họa, kiến trúc tổng thể và hướng dẫn khởi chạy.
- **Khởi tạo môi trường**: [PROJECT_BOOTSTRAP.md](PROJECT_BOOTSTRAP.md) — Hướng dẫn và snapshot self-check ngày 2026-12-20; evidence/memory cục bộ được chỉ rõ, không thay thế nghiệm thu QA.
- **Phân loại tài liệu Git**: [DOCUMENT_TRACKING_REVIEW.md](DOCUMENT_TRACKING_REVIEW.md) — Danh sách giữ Git, ngừng theo dõi nhưng giữ local, tài liệu nội bộ và tệp thêm mới.
