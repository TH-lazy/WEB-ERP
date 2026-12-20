# ERP ELITE — ENTERPRISE DOCUMENTATION
# Khởi tạo môi trường phát triển và bộ nhớ dự án

| Thuộc tính | Giá trị |
| :--- | :--- |
| Document ID | `ERP-OPS-020` |
| Version | `1.0.0` |
| Status | `Review` |
| Author | `DEV-01` |
| Reviewer | `Project Owner` |
| Ngày | `2026-12-20` |
| Source of Truth | Markdown; không xuất bản Word/PDF trong nhiệm vụ này |

## 01. Document Control

Tài liệu dành cho Project Owner, DEV-01 và QA-02, ghi nhận môi trường đã kiểm tra và cách tiếp tục làm việc. Kết quả bên dưới là developer self-check tại baseline `3d5c7b6ad6eaef70a9679e9beb2ab5d810cdbb03`, nhánh local `chore/project-bootstrap`; không thay thế nghiệm thu độc lập.

**Phạm vi xuất bản Git**: hướng dẫn và snapshot lịch sử được theo dõi. Governance, memory, báo cáo QA nội bộ và thư mục evidence được nhắc bằng đường dẫn trong code là tài nguyên cục bộ bị ignore; clone repository không bao gồm chúng. Các kết quả PASS dưới đây thuộc phiên bootstrap, không phải kết quả chạy lại ở thời điểm người đọc mở tài liệu.

## 02. Revision History

| Version | Ngày | Tác giả | Thay đổi |
| :--- | :--- | :--- | :--- |
| `1.0.0` | `2026-12-20` | DEV-01 | Khảo sát, kiểm chứng môi trường, khởi tạo memory local và frontend/Gateway |

## 03. Approval History

| Vai trò | Quyết định | Ghi chú |
| :--- | :--- | :--- |
| Project Owner | Pending | Review tài liệu |
| QA-02 | NOT_VERIFIED | Chưa có nghiệm thu độc lập trong nhiệm vụ này |

## 04. Table of Contents

[05 Tóm tắt](#05-executive-summary) · [06 Phạm vi](#06-purpose--scope) · [07 Thuật ngữ](#07-definitions--abbreviations) · [08 Hiện trạng](#08-current-state-analysis) · [09 Yêu cầu](#09-requirements) · [10 Hướng dẫn](#10-detailed-specification) · [11 Sơ đồ](#11-diagrams--data-models) · [12 Quy tắc](#12-business-rules) · [13 Giới hạn](#13-risks--constraints) · [14 Nghiệm chứng](#14-acceptance-criteria) · [15 Đề xuất](#15-recommendations) · [16 Tham chiếu](#16-references--appendices).

## 05. Executive Summary

`IMPLEMENTED`: đã nạp governance, xác minh dependencies hiện có, chạy verification/build/tests và tạo memory cục bộ. Frontend và Gateway đã trả HTTP 200 trên loopback.

`NOT_IMPLEMENTED` trong nhiệm vụ này: khởi chạy 10 domain services, QA runtime, provisioning/migration DB, memory cloud/MCP. Các hosted workers có khả năng ghi DB khi khởi động; cần xác định môi trường dữ liệu trước khi bật toàn bộ backend.

Build/tests đạt không đồng nghĩa hệ thống đã sẵn sàng release: báo cáo QA ngày 2026-12-17 ghi nhận 12 lỗi live còn mở, chưa được tái kiểm chứng hoặc sửa trong nhiệm vụ khởi tạo.

## 06. Purpose & Scope

- Trong phạm vi: đọc hiểu kiến trúc, kiểm tra công cụ/dependencies, build/self-test, chạy frontend/Gateway, ghi memory và evidence không chứa secret.
- Ngoài phạm vi: thay đổi nghiệp vụ, SQL deployment/seed, load/chaos/DR, merchant integration, nghiệm thu QA hoặc production deployment.
- Không cài thêm memory server hoặc thư viện; tái sử dụng dependencies và nền tảng QA hiện hữu.

## 07. Definitions & Abbreviations

| Thuật ngữ | Ý nghĩa |
| :--- | :--- |
| Memory local | Các file chỉ mục/ngữ cảnh được lưu trong workspace, cần được đọc đầu phiên |
| App shell | Frontend và Gateway; chưa có đầy đủ domain runtime |
| Evidence | Output thực thi, TRX và HTTP snapshot có thời điểm |
| BLOCKED / NOT_VERIFIED | Bị chặn do điều kiện thực thi / chưa có bằng chứng kiểm chứng |

## 08. Current State Analysis

### Công cụ và dependencies

| Thành phần | Quan sát ngày 2026-12-20 |
| :--- | :--- |
| Node / npm | `v26.13.1` / `11.20.0` |
| .NET | Có SDK `8.0.420`, `9.0.102`, `10.0.201`, `10.0.300`; projects target `net8.0` |
| WEB | React `19.2.4`, Vite `8.0.7`; lint/build chạy được |
| Python / uv | `3.12.10` / `0.13.9`; scraper đã có virtualenv |
| npm dependencies | Root, WEB, QA dashboard và Playwright runner đều qua `npm ls --depth=0 --offline` |
| SQL Server | Windows services đang chạy; chưa kết nối hoặc kiểm tra schema/quyền DB |
| Docker | Có CLI; daemon chưa hoạt động |

### Topology đã đối chiếu manifest

`IMPLEMENTED` ở cấu trúc source: 13 API projects, 11 runtime .NET services; manifest có 1 SQL bootstrap entry và 87 SQL script entries. Đây là số entry, không phải số DB hoặc bằng chứng migration đã chạy.

| Service | Port |
| :--- | ---: |
| ApiGateway | 5100 |
| IdentityService | 5101 |
| ProductService | 5102 |
| OrderService | 5103 |
| PurchaseService | 5104 |
| CrmService | 5105 |
| SettingsService | 5106 |
| PlatformService | 5107 |
| AccountingService | 5108 |
| PrintService | 5109 |
| InventoryService | 5165 |
| FrontendWeb | 5173 |

Nguồn chuẩn vẫn là `deploy.manifest.json`. QA platform dùng API `5200`, dashboard `5273` theo `QA/README.md`; chưa khởi chạy trong nhiệm vụ này.

## 09. Requirements

| ID | Yêu cầu | Trạng thái |
| :--- | :--- | :--- |
| BOOT-01 | Đọc quy tắc, role, workflow và khảo sát hiện trạng | IMPLEMENTED |
| BOOT-02 | Kiểm tra môi trường bằng lệnh thực thi | IMPLEMENTED |
| BOOT-03 | Lưu memory có nguồn, ngày, giới hạn và cách nạp lại | IMPLEMENTED |
| BOOT-04 | Ghi nhận đầy đủ blockers và trạng thái runtime | IMPLEMENTED |

## 10. Detailed Specification

### Khởi động phiên và memory

Đọc lần lượt `AGENTS.md`, `Rules.md`, profile được giao, `.agents/rules/`, `task_plan.md`, `progress.md`, `findings.md`, `.ai/memory/MEMORY.md` và `.ai/memory/active-context.md`.

Memory `IMPLEMENTED` gồm:

| File local | Vai trò |
| :--- | :--- |
| `.ai/memory/MEMORY.md` | Chỉ mục nguồn chuẩn, facts ổn định, quy tắc bảo trì |
| `.ai/memory/active-context.md` | Snapshot phiên, lệnh/kết quả, giới hạn và công việc tiếp theo |
| `.tmp/bootstrap-20261220/environment.json` | Metadata công cụ và topology, không có credentials |

Các liên kết memory được thêm vào task_plan/progress. Không có cam kết harness tự động nạp thư mục memory; agent phải đọc các file theo hướng dẫn. `.ai/` và `.tmp/` đang Git ignore, nên memory/evidence local không được đồng bộ khi clone sang máy khác.

### Lệnh kiểm tra đã thực thi

Chạy từ root repository:

```powershell
npm run verify
dotnet build API/ERP_ELITE.sln -c Release --no-restore --nologo -v minimal
dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj -c Release --no-build --no-restore --logger 'trx;LogFileName=unit-release.trx' --results-directory .tmp/bootstrap-20261220
node node_modules/vitest/vitest.mjs run WEB/src/modules/handheld/pages/__tests__/HandheldSync.test.js WEB/src/components/__tests__/HeaderAndShowcaseGating.test.js WEB/src/utils/__tests__/productUpgrade.test.mjs
```

`npm run verify` đã bao gồm Debug build/unit tests, WEB lint/build và các gate cấu hình. `--no-restore` chỉ phù hợp khi đã có assets/packages như môi trường được khảo sát. Nếu thiếu dependencies, restore theo manifests/lockfiles và chính sách supply chain; không chạy script cài đặt bên ngoài chưa được audit.

### Chạy app shell

`IMPLEMENTED`: Gateway đã được khởi chạy bằng `dotnet bin/Debug/net8.0/ApiGateway.dll --urls http://127.0.0.1:5100` từ thư mục Gateway, environment `Development`; WEB bằng `node node_modules/vite/bin/vite.js --host 127.0.0.1 --port 5173 --strictPort` từ `WEB/`. Windows background launcher dùng `Start-Process -WindowStyle Hidden`; stdout/stderr và PID/startTime được lưu dưới thư mục evidence.

Kiểm tra trực tiếp:

```powershell
Invoke-WebRequest http://127.0.0.1:5100/health -UseBasicParsing
Invoke-WebRequest http://127.0.0.1:5173/ -UseBasicParsing
```

Để dừng riêng tiến trình phiên này: đọc `app-shell-processes.json`, đối chiếu PID, executable và startTime với tiến trình đang chạy, rồi dùng `Stop-Process -Id <pid>`. Không dừng PID đã tái sử dụng. Trạng thái online phải kiểm tra lại mỗi phiên.

### Full stack

`NOT_IMPLEMENTED` trong nhiệm vụ này. `npm run deploy` có bước dừng tiến trình, áp dụng SQL và bật workers. Cờ `-SkipSql` trong `scripts/deploy-local.ps1` chỉ bỏ bước migration; **không ngăn workers ghi DB khi chạy**. Không dùng cờ đó như bảo đảm read-only.

Target DB và quyền provisioning/credentials phải phù hợp `.ai/policies/access-control-matrix.md`. Secrets chỉ được nạp qua env/User Secrets hoặc cấu hình local bị ignore; không chép giá trị vào tài liệu/memory/logs. Dùng QA platform hiện hữu khi thực hiện nhiệm vụ QA được giao.

## 11. Diagrams & Data Models

```mermaid
flowchart LR
    A[Rules và profile] --> B[task_plan và progress]
    B --> C[Memory local]
    C --> D[Đối chiếu source và manifest]
    D --> E[Self-check có evidence]
    E --> F[Cập nhật findings và active-context]
```

Không có thay đổi data model hoặc API contract.

## 12. Business Rules

| Quy tắc áp dụng | Nguồn / cách thực hiện |
| :--- | :--- |
| 100% Stored Procedures, Database-per-Service | Rules.md; nhiệm vụ không sửa source SQL/C# |
| Gateway 5100, scripts Pure ASCII | Manifest và verification gate |
| DEV không tự duyệt QA | Chỉ báo developer self-check |
| Không ghi thử vào DB dùng chung | Không chạy SQL hoặc bật domain workers |
| Không thêm nền tảng QA trùng lặp | Tái sử dụng `QA/`; không thêm runner/server |
| Memory không có secrets | Chỉ ghi metadata, source pointers và kết quả |

Không bổ sung hoặc thay đổi quy tắc nghiệp vụ ERP.

## 13. Risks & Constraints

| Nội dung | Trạng thái / ảnh hưởng |
| :--- | :--- |
| Lần verify trong sandbox lỗi certificate store | FAIL lần đầu: 434/435; chạy lại ngoài sandbox PASS 435/435, không sửa tests |
| WEB chunks >500 kB | Build warning hiện có; chưa thực hiện tối ưu ngoài phạm vi |
| Domain services và DB readiness | NOT_VERIFIED; HTTP 200 của Gateway không kiểm chứng sức khỏe các upstream |
| Docker QA/chaos/DR | BLOCKED trong phiên này: daemon chưa hoạt động, target cách ly chưa được xác nhận |
| Báo cáo QA ngày 2026-12-17 | Báo cáo ghi FAIL và 12 lỗi Open; chưa tái kiểm chứng live, không được tự đóng theo kết quả unit tests |
| Header tài liệu cũ | Có số liệu V17/334 tests; ưu tiên source và evidence có thời điểm |
| Local memory bị ignore | Không đồng bộ qua Git; cần mang theo hoặc tái tạo khi đổi workspace |

## 14. Acceptance Criteria

| ID | Tiêu chí | Kết quả và evidence |
| :--- | :--- | :--- |
| AC-01 | Đọc và áp dụng startup governance | Đã đọc; DEV-01, không thay production source |
| AC-02 | Verification gate có output thật | PASS, exit 0; `verify-host.log` |
| AC-03 | Release build/unit tests | PASS, 0 warnings/errors; 435/435 tests; build log + test log/TRX |
| AC-04 | Frontend hiện có hoạt động ở mức build/tests | PASS; lint/build trong verify, Vitest 3 files / 10 tests |
| AC-05 | Frontend/Gateway trả HTTP | PASS tại thời điểm snapshot; `http-health.json` |
| AC-06 | Memory đọc được và gắn vào startup workflow | MEMORY.md/active-context.md; liên kết từ task_plan/progress |
| AC-07 | Không suy diễn release readiness | Full stack/live E2E/QA độc lập được ghi NOT_VERIFIED |

Evidence ở `.tmp/bootstrap-20261220/`: `verify.log` (lần sandbox thất bại), `verify-host.log`, `backend-release-build.log`, `backend-release-tests.log`, `unit-release.trx`, `frontend-tests.log`, `environment.json`, `http-health.json`, `app-shell-processes.json`. File checksums được lưu trong `evidence-sha256.json`.

## 15. Recommendations

Không tạo hoặc triển khai đề xuất cải tiến mới trong nhiệm vụ này. Các `IMP-*` trong báo cáo QA vẫn giữ trạng thái đề xuất, cần phê duyệt phạm vi riêng. Bước tiếp theo là xác định môi trường dữ liệu cho runtime và chọn task xử lý báo cáo QA; đây không phải phê duyệt release.

## 16. References & Appendices

- `Rules.md`, `AGENTS.md`, `.agents/rules/00-erp-core-rules.md` đến `05-git-branching-workflow.md`.
- `.ai/profiles/DEV-01.md`, `.ai/profiles/QA-02.md`, `.ai/policies/`, `.ai/workflows/`, `.ai/checklists/`.
- Template gốc: `.ai/templates/docs/OPERATIONS_RUNBOOK.md`.
- `deploy.manifest.json`, `scripts/verify-project.ps1`, `scripts/deploy-local.ps1`, `scripts/start-all-dev.ps1`.
- `API/ERP_ELITE.sln`, `API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj`, `WEB/package.json`.
- `QA/README.md`, `QA/scripts/qa.ps1`, `QA/src/ERP.QA.Domain/Security/QaSecurityPolicies.cs`.
- Báo cáo local đã tồn tại trước nhiệm vụ: `docs/ERP_ELITE_Bao_Cao_Loi_Va_De_Xuat_Gui_DEV_2026.md` (`ERP-DEF-DEV-2026-001`, 2026-12-17) và `docs/ERP_ELITE_Danh_Gia_Chuc_Nang_Va_Huong_Dan_E2E_2026.md` (`ERP-UAT-GUIDE-2026-001`). Hai bộ Markdown/Word/PDF này được giữ nguyên cục bộ và đã được ignore trong đợt phân loại tài liệu ngày 2026-12-20.

Không xuất bản Word/PDF mới nên yêu cầu đồng bộ bản xuất, header/footer và số trang không áp dụng ở phiên này. Phê duyệt tài liệu và nghiệm thu QA còn Pending/NOT_VERIFIED.
