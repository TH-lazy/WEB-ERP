# SettingsService — 18. Data Lifecycle (`Shop_SettingsDb`)

- **Luồng vòng đời chuẩn:** `Created → Active → Inactive (IsActive=0 / Status) → Archived (CHƯA TRIỂN KHAI) → Purged (CHƯA TRIỂN KHAI)`.
- **Hiện trạng xóa dữ liệu:** Không dùng cờ `IsDeleted`; các thực thể danh mục dùng vô hiệu hóa mềm `IsActive = 0`, chứng từ tài chính/audit giữ vĩnh viễn theo nguyên tắc bất biến.

| Table | Soft Delete / Deactivation | Audit Fields | Read/Write Pattern | Retention Policy |
| --- | --- | --- | --- | --- |
| cfg.BranchSettings | None (Append-only or Hard/Status-based) | UpdatedAtUtc, UpdatedBy | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.FeatureFlags | IsActive Flag (Logical Deactivation) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.SettingAuditLogs | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.SettingDefinitions | None (Append-only or Hard/Status-based) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.SettingGroups | IsActive Flag (Logical Deactivation) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.SettingVersions | None (Append-only or Hard/Status-based) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.SystemSettings | None (Append-only or Hard/Status-based) | UpdatedAtUtc, UpdatedBy | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.TenantFeatures | None (Append-only or Hard/Status-based) | UpdatedAtUtc, UpdatedBy | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.TenantSettings | None (Append-only or Hard/Status-based) | UpdatedAtUtc, UpdatedBy | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cfg.UserSettings | None (Append-only or Hard/Status-based) | UpdatedAtUtc | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
