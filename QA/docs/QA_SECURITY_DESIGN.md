# QA SECURITY DESIGN — ERP ELITE QA Platform

## 1. Dedicated QA RBAC Model (13 Roles · 26 `qa.*` Permissions)
- **Strict Separation from ERP Production**: QA roles (`QA_SUPER_ADMIN`, `QA_ADMIN`, `QA_MANAGER`, `QA_ARCHITECT`, `QA_ENGINEER`, `AUTOMATION_ENGINEER`, `MANUAL_TESTER`, `DEVELOPER`, `SECURITY_TESTER`, `PERFORMANCE_TESTER`, `RELEASE_MANAGER`, `AUDITOR`, `READ_ONLY_VIEWER`) do NOT grant ERP production database or admin privileges.
- **Customer Block**: Any principal with `account_type = CUSTOMER` is unconditionally rejected (`HTTP 403 ERR_QA_CUSTOMER_FORBIDDEN`).
- **Dual Authorization (Execution × Environment)**: Running security, performance, or chaos tests requires BOTH:
  1. Specific execution permission (`qa.security.execute`, `qa.performance.execute`, `qa.chaos.execute`), AND
  2. Target environment's `EnvironmentPolicy` explicitly allowing that test type AND verified non-production fingerprint!

## 2. Fail-Closed Environment Guard (`EnvironmentGuard`)
- Inspects **actual target URL, database server/name, and fingerprint** — NOT just the environment label!
- Hard-denies (`BlockedByEnvironmentGuard`) if:
  - Target host/DB contains production patterns (`prod`, `production`, `live`, or non-allowlisted host/DB) for any destructive, load, security, or chaos test type.
  - Target `Shop_*` database on protected shared SQL instance is targeted with write/destructive tests (only `READONLY` inspection permitted unless explicitly isolated QA DB).
  - Target environment is unverified (`IsVerified == false`) or not in `AllowedTestTypes`.
  - Default action on ambiguity: **DENY (Fail-Closed)**.

## 3. Runner Allowlist & Anti-Injection Controls
- `AllowlistedRunnerRegistry` only executes registered adapter keys (`xunit-dotnet`, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion`).
- Prohibits arbitrary shell executables (`cmd`, `powershell`, `bash`, `/bin/sh`), shell metacharacters (`;`, `&&`, `|`, `` ` ``, `$(`), path traversal (`..`), and evidence paths escaping `QA/artifacts/`.
- `SqlReadOnlyAssertionRunnerAdapter` parses and rejects any query containing `INSERT`, `UPDATE`, `DELETE`, `DROP`, `ALTER`, `TRUNCATE`, `MERGE`, `EXEC`, `CREATE`, `GRANT`, `REVOKE`, `XP_`, `SP_` — allowing strictly allowlisted parameterized `SELECT` templates.

## 4. Redaction & Privacy
- `SecretRedactor` scrubs `Bearer <jwt>`, `Password=...`, `Pwd=...`, `SecretKey`, `RefreshToken`, `X-Webhook-Signature`, and card/CCCD patterns before persisting any log, error message, evidence file, or AI prompt.
- Every sensitive QA action (run trigger, cancel, env edit, defect verify, gate override/approval) is written to `aud.AuditLogs`.
