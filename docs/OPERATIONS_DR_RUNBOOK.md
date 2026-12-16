# ERP ELITE — Operations, Chaos Engineering & Disaster Recovery Runbook

## 01. Document Control

| Thuộc tính | Giá trị |
| :--- | :--- |
| **Document Title** | Operations, Chaos Engineering & Disaster Recovery (DR) Runbook |
| **Document ID** | `ERP-OPS-001` |
| **Version** | `20.0.0` |
| **Status** | `Review` |
| **Author** | `DEV-01` |
| **Reviewer** | `Project Owner` |

## 02. Mục tiêu RPO / RTO & Phạm vi

| Chỉ số | Mục tiêu Enterprise | Cơ chế kỹ thuật (`IMPLEMENTED`) |
| :--- | :---: | :--- |
| **RPO (Recovery Point Objective)** | `<= 15 phút` | SQL Server FULL + DIFF + LOG PITR (`scripts/backup-sql-pitr.ps1` trên SQL Standard/Enterprise) |
| **RTO (Recovery Time Objective)** | `<= 30 phút` | K8s multi-replica manifests (`infra/k8s/erp-elite-cluster.yaml`) + `QA/automation/chaos/dr-restore-drill.ps1` |
| **An toàn Môi trường** | Fail-Closed `100%` | `EnvironmentGuard.EvaluateChaosRunner` chỉ cho phép Chaos/DR trên `EnvTier = QA_ISOLATED`, chặn cứng `ADMIN`/`PRODUCTION` (`ERR_ENV_GUARD_BLOCKED`) |

## 03. Quy trình Diễn tập Khôi phục Thảm họa (DR Drill)

1. Khởi chạy bản kiểm tra kế hoạch không tác động dữ liệu (`DryRun`):
   ```powershell
   powershell -ExecutionPolicy Bypass -File QA/automation/chaos/dr-restore-drill.ps1 -DryRun
   ```
2. Trên môi trường SQL cách ly (`sqlserver-qa`), chạy khôi phục thật vào cơ sở dữ liệu tạm (`Shop_DrDrill_Scratch`), kiểm tra toàn vẹn vật lý bằng `DBCC CHECKDB` và xác minh bất biến kế toán `TotalDebit == TotalCredit`:
   ```powershell
   powershell -ExecutionPolicy Bypass -File QA/automation/chaos/dr-restore-drill.ps1 -SqlServer "localhost,14339" -BackupFile "<abs-path-to-bak>" -ScratchDb "Shop_DrDrill_Scratch"
   ```
3. Thu thập bằng chứng JSON đo `measuredRtoSeconds` tại `QA/reports/dr-drill-latest.json`.

## 04. Quy trình Kiểm thử Hỗn loạn (Toxiproxy Chaos Suite)

1. Khởi chạy Dry-Run xác minh danh sách kịch bản lỗi:
   ```powershell
   node QA/automation/chaos/toxiproxy-erp-faults.mjs --dry-run
   ```
2. Chỉ thực thi live trên cụm cách ly khi đã đặt tường minh biến môi trường `ERP_CHAOS_ENV_TIER=QA_ISOLATED` và đã qua cổng kiểm tra `EnvironmentGuard.EvaluateChaosRunner`:
   - **Scenario 1**: `order-to-inventory-latency-2000ms` — kiểm chứng `ResilientHttpDelegatingHandler` & `OrphanReservationSweeperWorker`.
   - **Scenario 2**: `order-to-inventory-tcp-reset` — kiểm chứng `OrderSagaStateMachine` compensating & `OutboxRelayWorker`.
   - **Scenario 3**: `redis-outage-failover` — kiểm chứng `HybridCacheService` fallback & `RedisDistributedLockProvider`.

## 05. Chính sách Bảo mật Vận hành (Zero Secrets)

- Không bao giờ ghi mật khẩu SQL, JWT key hay API token vào Runbook, YAML hay JSON báo cáo DR.
- Toàn bộ tài khoản dịch vụ runtime sử dụng nguyên tắc tối thiểu quyền (`scripts/provision-least-privilege-db-users.ps1`), không gán `db_owner` cho ứng dụng.
