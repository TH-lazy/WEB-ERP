# Kho Tài Liệu Tập Trung — Dự Án ERP ELITE (`docs/`)

Thư mục này gom toàn bộ các tài liệu phân tích nghiệp vụ, thiết kế kiến trúc, cấu trúc dữ liệu, giải thuật, phương án triển khai và cẩm nang phỏng vấn của dự án **ERP ELITE (V5.1 Production-Ready · Bộ tài liệu V2.0)** vào một nơi duy nhất để dễ tra cứu và quản trị phiên bản.

---

## Danh mục tài liệu trong `docs/`

| STT | Tài liệu | Định dạng | Mã / Vai trò |
| :-: | :--- | :---: | :--- |
| 1 | [ERP_ELITE_Tai_Lieu_Phan_Tich_Nghiep_Vu_BA.docx](ERP_ELITE_Tai_Lieu_Phan_Tich_Nghiep_Vu_BA.docx) | Word (`.docx`) | **BA-ERP-ELITE-001 (v2.1)** — Tài liệu Phân tích Nghiệp vụ & Đặc tả Hệ thống đạt chuẩn **Level 4 (V6.0)** (12 Projects, 10 Runtime Services, 9 DBs, 16 Web Ports + Handheld PWA, Sổ cái GL TT200, Platform Hub, `UC-01 → UC-23`). |
| 2 | [ERP_ELITE_Thiet_Ke_Giai_Doan_Tiep_Theo.docx](ERP_ELITE_Thiet_Ke_Giai_Doan_Tiep_Theo.docx) | Word (`.docx`) | **ARCH-ERP-ELITE-002 (v2.7)** — Hiện trạng Kiến trúc **Level 4 (V6.0)** đã hoàn tất & Kế hoạch vận hành thực tế (V5.2/V5.3: Visual QA, k6 Benchmark, Sandbox VNPay/GHN/HĐĐT, Grafana/K8s). |
| 3 | [ERP_ELITE_Cam_Nang_Phong_Van_Microservices.docx](ERP_ELITE_Cam_Nang_Phong_Van_Microservices.docx) | Word (`.docx`) | **IV-ERP-ELITE-003 (v3.6)** — Cẩm nang Phỏng vấn Suy luận ngược từ Hệ thống Microservices (**12 Chương, 107 câu hỏi thực chiến** — bổ sung Q12.26–Q12.28 về Platform Hub 4 Schema, Sổ cái Kế toán Kép GL TT200 & Handheld PWA Offline-First). |
| 4 | [PROJECT_DOCUMENTATION.md](PROJECT_DOCUMENTATION.md) | Markdown | Bản tổng hợp kỹ thuật **V2.1 (Level 4 — V6.0)** (12 project, 10 services, 9 DBs, 16 Web Ports + Handheld PWA, 100% Stored Procedures, 46 xUnit tests). |
| 5 | [NEXT_PHASE_EXECUTION_BLUEPRINT.md](NEXT_PHASE_EXECUTION_BLUEPRINT.md) | Markdown | Bản thiết kế & kế hoạch **V5.2–V5.3 (Sprint 8–9)** — chỉ chứa các hạng mục thực sự còn cần triển khai (Visual QA 16 cổng, Playwright E2E, k6 Benchmark, Broker Fan-out, Sandbox VNPay/GHN/HĐĐT, Subdomain/K8s/Grafana/PWA). |
| 6 | [docs/identity/](identity/IDENTITY_GAP_ANALYSIS.md) | 5 Markdown Files | Bộ tài liệu Kiểm toán & Nâng cấp Bảo mật **`IdentityService` (V6.1)**: [AS-IS](identity/IDENTITY_AS_IS.md) · [GAP Analysis](identity/IDENTITY_GAP_ANALYSIS.md) · [TO-BE](identity/IDENTITY_TO_BE.md) · [Upgrade Roadmap](identity/IDENTITY_UPGRADE_ROADMAP.md) · [Security Test Plan](identity/IDENTITY_SECURITY_TEST_PLAN.md). |
| 7 | [SYSTEM_SECURITY_BUSINESS_AUDIT.md](SYSTEM_SECURITY_BUSINESS_AUDIT.md) | Markdown | Báo cáo Kiểm toán Bảo mật & Nghiệp vụ Toàn Hệ thống (**V6.2 System Hardening**) trên 9 Microservices + `ApiGateway` + `WEB` (10 lỗ hổng P0/P1 đã đóng kín & 69/69 xUnit Tests). |
| 8 | [ERP_ELITE_SYSTEM_DOSSIER.md](ERP_ELITE_SYSTEM_DOSSIER.md) | Markdown | **Hồ Sơ Toàn Cảnh & Phân Tích Chuyên Sâu Hệ Thống (Bản viết mới hoàn toàn — V6.2)**: Khảo sát trực tiếp mã nguồn thực tế (12 projects, 10 services, 9 DBs, 161 endpoints, 184 SPs, 69 tests), sơ đồ kiến trúc, luồng nghiệp vụ khép kín, 8 giải thuật, 4 lớp bảo mật & đánh giá thẳng thắn các khoảng trống trước Production. |
| 9 | [ERP_ELITE_Ho_So_Kien_Truc_Va_Nghiep_Vu_Toan_Dien_V6_2.docx](ERP_ELITE_Ho_So_Kien_Truc_Va_Nghiep_Vu_Toan_Dien_V6_2.docx) | Word (`.docx`) | **DOSSIER-ERP-ELITE-V6.2 (Bản Word viết mới hoàn toàn)** — 10 Chương đầy đủ quy trình nghiệp vụ, 6 sơ đồ/biểu đồ độ phân giải 300 DPI, 7 ví dụ minh chứng số thực từ SQL Server `ADMIN`, bảng đối chiếu 10 lỗ hổng bảo mật V6.2 & Mục lục tự động đã cập nhật số trang. |

---

## Tài liệu quản trị sống tại thư mục gốc (``)

- [Rules.md](../Rules.md) — Quy chuẩn code, kiến trúc 4 tầng & quy định bắt buộc **100% Stored Procedures (Zero Inline T-SQL)**.
- [task_plan.md](../task_plan.md) — Checklist công việc hiện hành (V5.2 → V5.3).
- [findings.md](../findings.md) — Nhật ký phát hiện kỹ thuật còn tồn đọng.
- [progress.md](../progress.md) — Nhật ký tiến độ từng phiên làm việc (16 mốc hoàn thành).
