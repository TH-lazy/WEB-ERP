# QA AUTONOMOUS TESTER DESIGN — Senior AI Tester Agent

## 1. Purpose & Operating Philosophy
The `AiTesterAgent` (`ai-tester-agent` allowlisted adapter) models a disciplined Senior QA Engineer executing bounded exploratory testing against ERP ELITE. It **never fabricates PASS verdicts** and **never executes arbitrary shell commands, arbitrary SQL mutations, or arbitrary code**.

## 2. Mandatory 9-Step Execution Cycle
Every exploratory session strictly walks through all 9 auditable stages and streams each stage to the Live Execution Log:

1. **`DISCOVER`**: Queries `SystemDiscoveryService` catalog & coverage gaps (untested API endpoints, uncovered SPs, uncovered React routes, open defects) and live `SystemHealth`.
2. **`UNDERSTAND`**: Evaluates module risk (`CRITICAL`/`HIGH`/`MEDIUM`), target environment constraints (`EnvironmentGuard`), and available runtime targets (e.g., live Gateway URL, live Storefront/Admin URLs, read-only Shared SQL Server).
3. **`PLAN`**: Generates a bounded, deterministic or LLM-assisted `ExploratoryActionPlan` (e.g., verify Storefront DOM/navigation/console errors, verify Gateway OWASP headers & unauthorized endpoints, verify read-only SQL financial/inventory invariants, verify independent MWAC/COGS rules).
4. **`VALIDATE`**: Validates every planned tool invocation against:
   - Tool allowlist (`browser.navigate`, `browser.inspect_dom`, `browser.screenshot`, `api.request_safe`, `sql.readonly_assertion`, `source.inspect`, `coverage.analyze`).
   - Resource & Safety Budgets (`MaxSteps <= 20`, `MaxDurationSeconds <= 120`, `MaxHttpRequests <= 25`, `AllowMutations = false`).
   - `EnvironmentGuard` fail-closed policy.
5. **`ACT`**: Executes each validated action via the real allowlisted runner adapters (Playwright Chrome/Edge, HttpClient, Read-Only SQL, Financial Oracle).
6. **`OBSERVE`**: Captures raw Actual Results (HTTP status/headers/body, DOM title/console errors/failed network requests, SQL scalar values, screenshot/trace artifacts) with secret redaction.
7. **`ASSERT`**: Compares observed results against independent expected assertions (never assuming HTTP 200 == business pass).
8. **`RECORD`**: Persists `NormalizedTestResult` records, SHA-256 verified evidence files, and structured `LiveExecutionLogEntry` audit entries.
9. **`REVIEW`**: Classifies every anomaly honestly into one of 6 categories:
   - `PRODUCT_BUG`
   - `TEST_BUG`
   - `INFRASTRUCTURE_ERROR`
   - `REQUIREMENT_GAP`
   - `ENVIRONMENT_ISSUE`
   - `INSUFFICIENT_EVIDENCE`
   Creates deduplicated **Defect Candidates** (`Status = NEW`) for triage and recommends follow-up **Regression Test Candidates**.

## 3. LLM Provider Fallback Policy (Zero Fake AI)
- Reads optional provider configuration (`QaPlatform:AiProvider:Endpoint` / `QA_AI_API_KEY`).
- When **no AI LLM provider is configured**, the agent explicitly logs `AI_PROVIDER_NOT_CONFIGURED — Running deterministic heuristic exploratory planner + real allowlisted tool checks` and proceeds with deterministic gap-driven exploration rather than faking LLM reasoning or blocking execution.
- High-risk/mutating actions always require explicit operator approval and an `ISOLATED_QA` environment; they are automatically rejected on `PRODUCTION` / `PRODUCTION_READONLY`.
