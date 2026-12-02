# QA PLATFORM ROADMAP — ERP ELITE Enterprise Quality Engineering Platform

| Phase | Scope & Key Deliverables | Exit Criteria | Status |
| :-: | :--- | :--- | :-: |
| **Phase 0** | Workspace Discovery, 74 Existing Test Audit, Gap Analysis, Reuse Candidates (0 prod edits) | Verified inventory + audit evidence saved | **DONE** |
| **Phase 1** | Logical/Physical Architecture, DB/Security/Execution/Deployment Designs, 4 ADRs, Policy, Roadmap | All specs & ADRs reviewed and committed under `QA/docs/` | **DONE** |
| **Phase 2** | **Foundation MVP Vertical Slice**: `Shop_QaDb` SQL DDL+SPs, `ERP.QA.sln` (Domain/Contracts/Adapters/Application/Infrastructure/Api/Worker), React Dashboard (`QA/web`), Real xUnit+TRX Runner, Discovery Scanner, Environment Guard, Defect Register, Quality Gate, QA Self-Tests | Build green, Self-Tests green, live run triggered from API producing real TRX evidence + normalized results + gate evaluation | **IN PROGRESS (Executing Now)** |
| **Phase 3** | Extended Runners: Playwright Chromium E2E Adapter, Declarative Business Scenario Engine (O2C/P2P/Inventory/CRM), Test Data Factories | Real Playwright screenshots/traces + multi-step business assertions on isolated QA stack | **PENDING** (Blocked on Playwright install + isolated QA stack) |
| **Phase 4** | Advanced QA: k6 Performance Runner, Security Matrix Runner, Concurrency/Anti-Oversell Runner, Toxiproxy/Chaos Runner, Contract Diff, Impact Analysis | Real p50/p95/p99 baseline + 50-VU oversell race verified on isolated Docker stack | **PENDING** (Blocked on Docker + k6) |
| **Phase 5** | Full Defect Workflow (GitHub Issues adapter, Retest/Regression links), Release Baselines, Risk Exceptions with Expiry/Audit | End-to-end defect -> fix -> retest -> release sign-off verified | **PARTIAL** (Core Defect CRUD & Gate in Phase 2) |
| **Phase 6** | Optional AI Test Engineering Assistant (Draft case generator, failure classifier, prompt-injection & redaction guard) | Works offline without AI; generates DRAFT cases only | **PENDING** |
| **Phase 7** | CI/CD Pipeline Integration (PR targeted, Nightly API/DB/E2E, Weekly full regression, Pre-release gate) | Automated GitHub Actions workflow enforcing QA gate | **PENDING** |
| **Phase 8** | Platform Hardening (Worker crash/lease recovery load test, OpenTelemetry, retention cleanup, full guides) | All 18 Acceptance Scenarios executed with saved evidence | **PARTIAL** (Core self-tests in Phase 2) |
