# ERP ELITE — ENTERPRISE DOCUMENTATION
# Phân loại tài liệu và phạm vi theo dõi Git

| Thuộc tính | Giá trị |
| :--- | :--- |
| Document ID | `ERP-DOC-021` |
| Version | `1.0.0` |
| Status | `Review` |
| Author | `DEV-01` |
| Reviewer | `Project Owner` |
| Ngày rà soát | `2026-12-20` |
| Source of Truth | Markdown và CSV kiểm kê trong Git |

## 01. Document Control

Đối tượng: Project Owner, DEV-01, QA-02 và người bảo trì repository. Baseline: `3d5c7b6ad6eaef70a9679e9beb2ab5d810cdbb03`; nhánh xử lý: `codex/docs-git-hygiene`. Đây là báo cáo xử lý tài liệu, không phải phê duyệt chất lượng ứng dụng hoặc production release.

## 02. Revision History

| Version | Ngày | Tác giả | Nội dung |
| :--- | :--- | :--- | :--- |
| `1.0.0` | `2026-12-20` | DEV-01 | Kiểm kê, phân loại, cập nhật ignore và liên kết; chuẩn bị staged changes |

## 03. Approval History

| Vai trò | Trạng thái | Ghi chú |
| :--- | :--- | :--- |
| Project Owner | Pending | Review thay đổi cục bộ trước khi đưa lên remote |
| QA-02 | NOT_VERIFIED | Chưa có nghiệm thu độc lập cho thay đổi này |

## 04. Table of Contents

[05 Tóm tắt](#05-executive-summary) · [06 Phạm vi](#06-purpose--scope) · [07 Thuật ngữ](#07-definitions--abbreviations) · [08 Hiện trạng](#08-current-state-analysis) · [09 Yêu cầu](#09-requirements) · [10 Phân loại](#10-detailed-specification) · [11 Luồng xử lý](#11-diagrams--data-models) · [12 Quy tắc](#12-business-rules) · [13 Giới hạn](#13-risks--constraints) · [14 Kiểm chứng](#14-acceptance-criteria) · [15 Bàn giao](#15-recommendations) · [16 Phụ lục](#16-references--appendices).

## 05. Executive Summary

`IMPLEMENTED`: phân loại 292 tệp tại thời điểm bắt đầu: 285 tracked và 7 untracked. Giữ 280 tệp đã theo dõi, ngừng theo dõi 5 tệp nhưng giữ nguyên local, chuyển 6 tệp QA mới sang ignored và chọn thêm `PROJECT_BOOTSTRAP.md`. Tạo thêm báo cáo này và CSV kiểm kê.

Sửa 31 liên kết tương đối sai trong 4 tài liệu QA; bỏ 2 liên kết tới bản xuất V10.1 khỏi chỉ mục. Giữ Markdown V10.1 và bộ ảnh để tra cứu. Không có thay đổi nghiệp vụ, DB, API contract hoặc runner QA.

## 06. Purpose & Scope

- Trong phạm vi: văn bản Markdown/TXT; tài sản tài liệu JSON/CSV/YAML/Mermaid dưới `docs/` và `QA/docs/`; Word/PDF đang tracked hoặc mới xuất hiện; liên kết nội bộ trong Markdown.
- 292 tệp kiểm kê không bao gồm ảnh và script sinh tài liệu. Ảnh đang theo dõi và script sinh tài liệu được giữ nguyên; không chạy script trích xuất metadata hoặc truy cập DB.
- Ngoài phạm vi: xác minh lại mọi phát biểu nghiệp vụ trong các tài liệu lịch sử, kiểm thử live, xóa tệp vật lý, sửa Git history, commit/push/merge và xuất bản Word/PDF mới.
- Không kiểm tra trạng thái remote qua mạng; quyết định dựa trên index/worktree hiện tại. Thao tác Git cục bộ chỉ có hiệu lực trên GitHub sau commit và push.

## 07. Definitions & Abbreviations

| Nhãn | Ý nghĩa |
| :--- | :--- |
| `KEEP_TRACKED` | Tiếp tục theo dõi trong Git |
| `UNTRACK_KEEP_LOCAL` | Bỏ khỏi index, giữ tệp vật lý và thêm ignore |
| `IGNORE_LOCAL` | Tệp mới chỉ lưu nội bộ, không stage |
| `ADD` | Thêm vào staging để review |
| `IMPLEMENTED` / `PROPOSED` | Đã xử lý trong phạm vi / chỉ là đề xuất |
| `NOT_IMPLEMENTED` / `NOT_VERIFIED` | Chưa thực hiện / chưa có kiểm chứng tương ứng |

## 08. Current State Analysis

| Phát hiện tại baseline | Bằng chứng | Xử lý |
| :--- | :--- | :--- |
| 2 bản xuất V10.1 vẫn tracked | `ERP_ELITE_USER_MANUAL_V18_0.md` ghi Supersedes V10.1 | Giữ Markdown/ảnh, bỏ bản xuất khỏi index |
| 3 TXT là ghi chú nháp | Nội dung thuật ngữ, câu hỏi HTTP/idempotency và danh sách trang; không có metadata/baseline | Giữ local, ignore theo tên cụ thể |
| 6 báo cáo QA mới thuộc 2 bộ tài liệu | Báo cáo lỗi, hướng dẫn UAT, bản xuất Word/PDF và tham chiếu evidence cục bộ | Giữ trọn bộ local, không sửa verdict hoặc bản xuất |
| 31 đích liên kết sai | 11 trong SYSTEM_INVENTORY, 5 trong QA_CHANGELOG, 1 trong QA_DEPLOYMENT_DESIGN, 14 trong QA_IMPLEMENTATION_TRACKER | Sửa đường dẫn tương đối |
| 13 liên kết README trỏ tới thư mục hợp lệ | Các thư mục có tệp đang tracked | Giữ nguyên, không tính là lỗi |

Quét heuristic văn bản và XML Word không phát hiện dấu hiệu khớp đường dẫn máy cá nhân, credential assignment, connection string hoặc JWT/private key theo các mẫu đã dùng. Không xem đây là chứng nhận an toàn tuyệt đối. Nội dung PDF chưa được trích xuất do môi trường không có thư viện PDF; các PDF trong phạm vi đều được giữ ngoài index sau xử lý.

## 09. Requirements

| ID | Yêu cầu | Trạng thái |
| :--- | :--- | :--- |
| DOC-01 | Có quyết định cho từng tệp trong kiểm kê ban đầu | IMPLEMENTED |
| DOC-02 | Không xóa bản local khi ngừng theo dõi | IMPLEMENTED |
| DOC-03 | Không đưa báo cáo nội bộ, cấu hình local hoặc evidence vào staging | IMPLEMENTED |
| DOC-04 | Liên kết Markdown tương đối trỏ tới tệp/thư mục có trong repository | IMPLEMENTED |
| DOC-05 | Có bằng chứng verification mới và staged-content review | IMPLEMENTED |

## 10. Detailed Specification

### 10.1. Ngừng theo dõi, giữ nguyên cục bộ

| Tệp | Lý do |
| :--- | :--- |
| `docs/ERP_ELITE_Huong_Dan_Su_Dung_V10_1.docx` | Bản xuất cũ, 12.488.235 bytes, đã có Markdown nguồn và V18.0 thay thế |
| `docs/ERP_ELITE_Huong_Dan_Su_Dung_V10_1.pdf` | Bản xuất cũ, 7.787.424 bytes, cùng baseline V10.1 |
| `API/INVENTORY_SERVICE/MucTieu.txt` | Ghi chú thuật ngữ kiến trúc |
| `API/INVENTORY_SERVICE/Notes.txt` | Câu hỏi cá nhân về service/HTTP/idempotency |
| `WEB/CauTrucWeb.txt` | Danh sách màn hình phác thảo; tài liệu kiến trúc có trong WEB/README.md |

Lệnh xử lý dùng `git rm --cached` với tên tệp cụ thể. Tổng 20.275.659 bytes của hai bản xuất được loại khỏi snapshot tiếp theo; dữ liệu trong các commit cũ vẫn còn trong Git history.

### 10.2. Bộ tài liệu mới chỉ giữ nội bộ

| Tên gốc trong `docs/` | Các phần mở rộng giữ local | Lý do |
| :--- | :--- | :--- |
| `ERP_ELITE_Bao_Cao_Loi_Va_De_Xuat_Gui_DEV_2026` | `.md`, `.docx`, `.pdf` | Gói lỗi/bàn giao DEV và bằng chứng QA cục bộ |
| `ERP_ELITE_Danh_Gia_Chuc_Nang_Va_Huong_Dan_E2E_2026` | `.md`, `.docx`, `.pdf` | Snapshot UAT live liên kết báo cáo lỗi; chưa có bản phát hành độc lập khỏi evidence local |

Các tệp được ignore theo tên, không dùng wildcard chặn toàn bộ Markdown hoặc mọi PDF/Word tương lai. Báo cáo QA ngày 2026-12-17 giữ nguyên kết luận lịch sử; nhiệm vụ này không tái nghiệm thu các lỗi được ghi trong đó.

### 10.3. Các tệp thêm vào Git

| Tệp | Nội dung |
| :--- | :--- |
| [PROJECT_BOOTSTRAP.md](PROJECT_BOOTSTRAP.md) | Hướng dẫn bootstrap, snapshot lịch sử và giới hạn của evidence local |
| [DOCUMENT_TRACKING_REVIEW.md](DOCUMENT_TRACKING_REVIEW.md) | Quyết định phân loại và giới hạn kiểm chứng |
| [DOCUMENT_TRACKING_INVENTORY.csv](DOCUMENT_TRACKING_INVENTORY.csv) | Danh sách từng tệp, trạng thái ban đầu, action và lý do; 292 dòng baseline + 2 tệp tạo trong đợt này |

### 10.4. Giữ Git

Giữ tài liệu kiến trúc, nghiệp vụ, identity, QA platform, database documentation, Mermaid, CSV/schema JSON; các bản lịch sử vẫn phục vụ truy vết thiết kế. Tên baseline và ngày trong tài liệu không tự biến thành mô tả hiện trạng mới. Giữ nguyên ảnh `docs/images/user-manual/` vì README và Markdown V10.1 còn tham chiếu.

## 11. Diagrams & Data Models

```mermaid
flowchart LR
    A[Git index và tệp mới] --> B[Kiểm tra loại tệp và mục đích]
    B --> C[Giữ nguồn tài liệu trong Git]
    B --> D[Giữ bản xuất cũ và nháp ở local]
    B --> E[Ignore bộ báo cáo QA nội bộ]
    C --> F[Sửa chỉ mục và liên kết]
    D --> F
    E --> F
    F --> G[Kiểm chứng và stage danh sách cụ thể]
    G --> H[Project Owner review]
```

Data model/API contract không áp dụng: không thay đổi chức năng hệ thống.

## 12. Business Rules

Markdown là nguồn chuẩn. Không tự chuyển trạng thái tài liệu thành Approved; không tự đóng defect từ kết quả build/unit tests; không stage tài nguyên bị chính sách repository loại trừ. Ignore ngăn lần add tiếp theo nhưng không tự gỡ tệp đang tracked, vì vậy phải kiểm tra index sau `git rm --cached`.

## 13. Risks & Constraints

| Giới hạn | Ảnh hưởng |
| :--- | :--- |
| Lịch sử Git chưa thay đổi | Bản xuất cũ vẫn có thể tải từ commit cũ; không giảm kích thước lịch sử |
| Tệp ignored chỉ có ở local | Clone mới không có báo cáo QA, memory hoặc bằng chứng lịch sử |
| Secret scan theo mẫu, PDF chưa trích xuất | Không chứng nhận mọi tài liệu không thể chứa dữ liệu nhạy cảm |
| Nội dung nghiệp vụ tài liệu lịch sử chưa tái kiểm chứng | Không dùng số liệu cũ như kết quả kiểm thử hiện tại |
| Chưa commit/push | Remote chưa nhận thay đổi |

## 14. Acceptance Criteria

| Kiểm tra | Trạng thái | Bằng chứng |
| :--- | :--- | :--- |
| Danh mục phân loại đầy đủ | PASS | CSV 294 dòng: 280 giữ, 5 ngừng theo dõi, 6 ignore local, 3 thêm |
| Bản local của 11 tệp gỡ/ignore không thay đổi | PASS | So sánh SHA-256 trước/sau: 11/11 nguyên vẹn |
| Không còn liên kết Markdown tương đối sai | PASS | Quét lại sau staging: 0 đích sai trong phạm vi; không kiểm tra anchor hoặc URL mạng |
| Không stage tài liệu/cấu hình bị cấm | PASS | 14 đường dẫn: 6 sửa, 5 gỡ khỏi index, 3 thêm; không còn tracked file khớp ignore |
| Project verification | PASS sau khi chạy ngoài sandbox | Exit 0, đủ 7 gates; Debug unit tests 435/435, WEB lint/build PASS |
| Release build/unit tests | PASS | Build 0 warning/error; unit tests 435/435, exit 0 |

Lần verification trong sandbox: FAIL, 434/435 tests; lỗi certificate store khi test tạo chứng thư tạm. Chạy lại ngoài sandbox theo cùng script: PASS, 435/435; không sửa source hoặc assertion. Giữ cả hai log. WEB build còn cảnh báo chunk >500 kB, không phải lỗi build và chưa tối ưu trong phạm vi này.

## 15. Recommendations

Phạm vi phân loại đã được người dùng yêu cầu; không tạo hoặc triển khai cải tiến kiến trúc mới. Các `IMP-*` trong tài liệu cũ không được phê duyệt qua đợt rà soát này.

`NOT_IMPLEMENTED`: commit/push/merge. Tiêu đề PR bàn giao: `docs: classify tracked documents and repair documentation links`. DEV-01 chỉ cung cấp self-check; QA độc lập và quyền phát hành thuộc reviewer tương ứng.

## 16. References & Appendices

- [Chỉ mục tài liệu](README.md), [kiểm kê CSV](DOCUMENT_TRACKING_INVENTORY.csv), [V18.0 manual](ERP_ELITE_USER_MANUAL_V18_0.md).
- [Chính sách ignore](../.gitignore), [QA platform](../QA/README.md), [bootstrap](PROJECT_BOOTSTRAP.md).
- Governance và template local: `Rules.md`, `.agents/rules/02-documentation-std.md`, `.agents/rules/05-git-branching-workflow.md`, `.ai/workflows/doc-publish-pipeline.md`, `.ai/templates/docs/OPERATIONS_RUNBOOK.md`.
- Evidence local bị ignore: `.tmp/docs-git-review/` gồm inventory/hits trước và sau, SHA-256 bảo toàn tệp, verification logs và staged review. Không đưa nội dung evidence hoặc giá trị secret vào CSV/Markdown.
