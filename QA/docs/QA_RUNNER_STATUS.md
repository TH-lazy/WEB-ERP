# QA RUNNER STATUS — Audited Real Runner Matrix (v2.1)

- **Audit Date**: `2026-11-28`
- **Verification Standard**: Every runner below was inspected at source-code level AND executed in runtime. Registration alone is NEVER counted as PASS.

| Adapter Key | Implementation | Real vs Stub Audit | Runtime Verification Status | Artifacts / Evidence |
| :--- | :--- | :---: | :---: | :--- |
| `xunit-dotnet` | `XunitDotnetRunnerAdapter` | **REAL** (`dotnet test -c Release` + XML TRX parser) | **VERIFIED PASS** (74/74 `ERP.UnitTests`, 9/9 `PlatformTests`) | `.trx` XML (103,762B, SHA-256) |
| `http-api-probe` | `HttpApiProbeRunnerAdapter` | **REAL** (`HttpClient` + semantic JSON assertions) | **VERIFIED PASS** (`http://127.0.0.1:5100/health` live ApiGateway) | Redacted HTTP JSON |
| `playwright-e2e` | `PlaywrightE2eRunnerAdapter` + `run-playwright-scenario.mjs` | **REAL** (`playwright-core` driving `chrome.exe` / `msedge.exe`; Headless, Headed, SlowMo, Video, Trace) | **VERIFIED PASS** (`erp-storefront-journey` on `:5001` + `erp-multiport-audit` across all 16 ports `:5001..:5008`, `:6001..:6008`) | `.png` Screenshots, `.zip` Trace (`1.4MB+`), Console/Network JSON, optional `.webm` |
| `sql-readonly-assertion` | `SqlReadOnlyAssertionRunnerAdapter` | **REAL** (`SqlClient` Read-Only, allowlisted `SELECT` only) | **VERIFIED PASS** (`ADMIN` `Shop_AccountingDb` GL balance) | SQL Assertion JSON |
| `business-scenario` | `BusinessScenarioRunnerAdapter` | **REAL** (Chained O2C & P2P cross-DB SQL + Financial Oracle) | **VERIFIED EXECUTED** (caught real `12/12` `UnitCostSnapshot IS NULL` & `18` stuck Outbox rows on protected shared SQL instance) | Chained SQL & Business JSON |
| `financial-oracle` | `FinancialOracleRunnerAdapter` | **REAL** (Independent decimal TT200 GL, Exact COGS, MWAC) | **VERIFIED PASS + NEGATIVE DETECT** | Financial Audit JSON |
| `security-probe` | `SecurityProbeRunnerAdapter` | **REAL** (Live Gateway OWASP/auth/`/events` + SQL RLS NULL context) | **VERIFIED EXECUTED** (Gateway PASS; caught real SQL RLS NULL-context exposure on protected shared SQL instance) | Security Evidence JSON |
| `ai-tester-agent` | `AiTesterAgentRunnerAdapter` | **REAL** (9-step bounded loop `DISCOVER->REVIEW` using allowlisted tools; `AI_PROVIDER_NOT_CONFIGURED` honestly logged when no LLM endpoint set) | **VERIFIED EXECUTED** (deterministic senior-tester mode + real tool evidence) | AI Exploration Report JSON + Sub-artifacts |
| `k6-performance` | `K6PerformanceRunnerAdapter` | **REAL CLI WRAPPER** (`k6 run --summary-export`) | **HONESTLY BLOCKED** (`k6` binary not installed in host PATH) | Reports exact `BLOCKED` diagnostic |
