# PlatformService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-PLT-001 | File Upload Security & SHA-256 Integrity | Chỉ cho phép 11 định dạng tệp an toàn (.png,.jpg,.jpeg,.webp,.pdf,.xlsx,.xls,.csv,.xml,.txt,.docx), dung lượng tối đa 10 MB, tính SHA-256 hash lưu DB, hỗ trợ Soft Delete IsDeleted. | POST /api/files/upload | PlatformAppService.ValidateFileUpload + UploadFileAsync | Application + Database SP | fil.StoredFiles | Chặn tải tệp thực thi mã độc (.exe, .sh, .js) | TEST-PLT-001 | PlatformAppService.cs:L12-L97 |
| BR-PLT-002 | Single-Decision Approval Workflow Integrity | Quyết định phê duyệt chỉ chấp nhận APPROVE hoặc REJECT; yêu cầu đã xử lý không thể quyết định lại lần thứ 2 (THROW 50002). | POST /api/workflows/approvals/{id}/decide | SP wf.usp_Approval_Decide | Database SP | wf.ApprovalRequests, wf.ApprovalActions | Ngăn phê duyệt trùng hoặc đổi trạng thái trái phép | TEST-PLT-002 | SQL/Table/06_V6_PlatformDb_Level4.sql:L605-L622 |


## 17. State Machine

```mermaid
stateDiagram-v2
    [*] --> PENDING : Submit Approval
    PENDING --> APPROVED : Decide APPROVE
    PENDING --> REJECTED : Decide REJECT
```
