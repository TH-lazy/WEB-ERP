# QA RUNTIME GAP ANALYSIS — Root-Cause Audit & Fixes (v2.1)

- **Audit Date**: `2026-11-28`
- **Workspace**: `<repo-root>`

---

## 1. Exact Root Causes Identified During Live Runtime Audit

| Observed Symptom | Root Cause Found in Code / Runtime | Fix Applied |
| :--- | :--- | :--- |
| **`System Health: 2/19 Online` & Wrong ERP Services/Ports** | `SystemHealthProbeService` previously hardcoded wrong service names/ports (`InventoryService:5103`, `OrderService:5104`, `AccountingService:5106`, non-existent `AnalyticsService:5108` & `NotificationService:5109`) and only probed 2 web ports (`5001`, `6001`). | Built unified `DynamicServiceDiscoveryService` parsing `deploy.manifest.json`, `ApiGateway/appsettings.json`, `API/**/launchSettings.json`, `docker-compose.yml`, and `scripts/multi-port-web-server.mjs`. Now discovers all **10 real ERP microservices** (including `PurchaseService:5104`, `SettingsService:5106`, `InventoryService:5165`, `AccountingService:5108`), **8 Storefronts (`:5001..:5008`)**, **8 Admin Portals (`:6001..:6008`)**, SQL, Redis, RabbitMQ, Meilisearch, Chrome/Edge, and k6 (`32` total checks). |
| **`Online Workers: 2` (Phantom Duplicate Worker)** | `JsonFileQaRepository.GetWorkersAsync()` only checked a 45-second heartbeat timeout without checking whether the local OS PID had already exited after a restart. | Added `IsLocalProcessAlive(hostName, pid)` using `Process.GetProcessById(pid)` for local workers — dead PIDs immediately mark `OFFLINE`. |
| **ERP Backend & 16 Web Portals Offline after `start-qa-platform.ps1`** | `start-qa-platform.ps1` only started `ERP.QA.Api` (`:5200`) and `QA/web` (`:5273`); it never launched ERP microservices or `scripts/multi-port-web-server.mjs`. | Created `QA/scripts/start-full-qa-stack.ps1` supporting `QA_ONLY`, `FULL_STACK`, `ATTACH_EXISTING`, `SMOKE`, `FULL_SYSTEM_AUDIT` + `-StopAll`, starting all 10 ERP services + 16 Web portals + QA Control Plane + QA Dashboard in dependency order without duplicating active ports or mutating protected shared DBs. |
| **No Execution Triggered on Subsequent Restarts** | `AutoStartSmokeExecuted` in `qa-state.json` remained `true` from prior runs, suppressing `AutoStartSmokeTest` on fresh startups; also `LOCAL-QA-ISOLATED.BaseUrl` pointed to `:5199` instead of real Gateway `:5100`. | Fixed `AutoStartSmokeTest` to dispatch once per fresh API startup (strictly safe non-destructive checks) and unified `LOCAL-QA-ISOLATED.BaseUrl` to `http://127.0.0.1:5100`. |
| **Basic Storefront Playwright Check Only** | `erp-storefront-portal` only loaded homepage and clicked one generic nav element. | Added full **`erp-storefront-journey`** (Homepage -> Search `"iPhone"` -> Product Detail -> Safe Client-Side Cart UI -> Screenshots + `.zip` trace + optional `.webm` video) and expanded `ERP-PW-MULTIPORT-01` to all **16 ports (`5001..5008`, `6001..6008`)**. |
| **PowerShell 5.1 Parse Error in `qa.ps1`** | UTF-8 em-dash (`—`) without BOM caused Windows PowerShell 5.1 CP1252 parser error. | Enforced pure ASCII (`0` non-ASCII bytes) across `qa.ps1`, `start-qa-platform.ps1`, and `start-full-qa-stack.ps1`. |

---

## 2. Verification of the 9 Registered Runners (Real vs Stub Audit)
All 9 adapters in `AllowlistedRunnerRegistry` were audited line-by-line: **0 stubs, 0 mock-result generators**:
- 8 runners execute real external tools/databases/browsers/HTTP/oracles on this host (`xunit-dotnet`, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion`, `playwright-e2e`, `business-scenario`, `security-probe`, `ai-tester-agent`).
- 1 runner (`k6-performance`) executes real `k6` CLI when installed and honestly returns `BLOCKED` (`Runner not installed: 'k6' executable not found in system PATH`) on this host.

## 3. AI Tester Agent Provider Audit (Nhiệm vụ 6)
- **Provider Configuration Status**: `QA_AI_PROVIDER_ENDPOINT` is **not configured** on host -> explicitly logs `AI_PROVIDER_NOT_CONFIGURED` (never fakes LLM calls, never sends secrets/customer PII to external APIs).
- **Tool Registry & Loop**: Uses allowlisted tools (`sql.readonly_assertion`, `security.rls_probe`, `financial.oracle`, `api.probe_safe`, `browser.inspect`) with bounded `maxSteps <= 20`, 110s time budget, audit logging, and real deterministic `OBSERVE -> PLAN -> ACT -> OBSERVE -> ASSERT -> RECORD -> REVIEW` execution.
