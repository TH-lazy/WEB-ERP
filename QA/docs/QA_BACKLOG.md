# QA PLATFORM BACKLOG (Prioritized)

## P0 — Immediate (Next Sprint after Phase 2 MVP)
1. Provision `Shop_QaDb` on isolated SQL Server (`<ISOLATED_SQL_INSTANCE>` or Docker `:1434`) and run live `SqlQaRepository` integration tests against all Stored Procedures.
2. Install Playwright Chromium and implement `PlaywrightE2eRunnerAdapter` capturing screenshots, videos, traces, and console/network logs across all 16 ERP ports (`:5001–:6008`).
3. Implement `BusinessScenarioRunnerAdapter` executing validated YAML/JSON Scenario DSL against an isolated full 10-service ERP stack.

## P1 — High Priority (Phases 4–5)
4. Implement `K6PerformanceRunnerAdapter` parsing k6 summary JSON into `qar.PerformanceRuns` with build-over-build comparison.
5. Implement `SecurityMatrixRunnerAdapter` automating Role × Permission × Org × Ownership × Operation verification.
6. Implement `GitDiffImpactAnalyzer` mapping changed source/SQL files to targeted regression suites.
7. Add GitHub Issues outbound sync adapter for `qad.Defects` and `RiskException` expiry notifications.

## P2 — Medium Priority (Phases 6–8)
8. Implement optional `IAiTestAssistantProvider` generating `DRAFT` test cases & root-cause hypotheses with strict redaction & prompt-injection fencing.
9. Implement scheduled CRON runner (`qae.ScheduledRuns`) with concurrency quotas and maintenance windows.
10. Add OpenTelemetry tracing/metrics export and PDF/Excel report export.
