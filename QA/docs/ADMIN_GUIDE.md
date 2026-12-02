# ADMIN GUIDE — Environment Governance, Security & Data Retention

## 1. Environment Registry & Fail-Closed Protection
Every target environment in `GET /api/qa/environments` carries:
- `EnvTier`: `LOCAL`, `ISOLATED_QA`, `PROTECTED_SHARED`, `STAGING`, `PRODUCTION`.
- `IsProductionLike`: Boolean safety flag.
- `IsVerified`: Only verified environments may accept non-trivial runs.
- `TargetFingerprint`: Host + DB/URL identifier.
- `AllowedTestTypes`: Explicit allowlist of test categories (`UNIT`, `FINANCIAL`, `SQL_READONLY`, `API_PROBE`, `E2E`, `PERFORMANCE`, `SECURITY`, `DESTRUCTIVE`, `CHAOS`).

### Hard Guard Rules (`EnvironmentGuard.Evaluate`)
1. If `EnvTier == PRODUCTION` or `IsProductionLike == true` -> **BLOCK** any mutating, destructive, concurrency, load, chaos, or write-DB test.
2. If `!IsVerified` -> **BLOCK** execution.
3. If `TestType` is not in `AllowedTestTypes` -> **BLOCK** execution.
4. No UI button or role header can override `EnvironmentGuard` for `PRODUCTION` destructive workloads.

## 2. Secret Redaction & PII Protection
- `SecretRedactor.Redact()` automatically scrubs Bearer tokens, JWTs, `Password=...`, `Pwd=...`, API keys, and connection credentials before saving logs, error messages, or evidence files.
- Never paste plaintext credentials into `AdapterConfig` JSON; reference environment variable keys or named secrets only.

## 3. Evidence Integrity & Tamper Detection
- Every artifact stored by `LocalEvidenceStore` is hashed with `SHA-256` at write time.
- On download (`GET /api/qa/evidence/{evidenceId}`), `ReadVerifiedAsync` recomputes the file hash and throws `InvalidOperationException` if bytes on disk were altered or truncated.

## 4. Audit Logging & Retention
- All privileged actions (`DISCOVERY_SCAN`, `ENVIRONMENT_UPSERT`, `TEST_RUN_TRIGGERED`, `TEST_RUN_CANCELLED`, `DEFECT_STATUS_CHANGE`, `QUALITY_GATE_EVALUATED`) append immutable entries to `QaAuditLogRecord` (and in `Shop_QaDb`, `aud.TR_AUD_AuditLogs_Immutable` blocks `UPDATE`/`DELETE`).
- Recommended retention: 90 days for raw `.trx`/trace artifacts, 365 days for Quality Gate verdicts and Audit Logs.
