# QA KNOWN LIMITATIONS & ENVIRONMENT BLOCKERS

| ID | Category | Limitation / Blocker | Impact | Mitigation / Next Action |
| :--- | :--- | :--- | :--- | :--- |
| `LIM-01` | Infrastructure | Docker Desktop daemon is offline on audit host | Cannot spin up isolated `docker-compose.qa.yml` (SQL Server, Redis, RabbitMQ, Meilisearch) | Use `JsonFile` persistence for MVP control plane & isolated `:5199` Gateway / 16-port web probes; start Docker to enable full-stack runs |
| `LIM-02` | Database | protected shared SQL Server holds existing `Shop_*` DBs; no approval to mutate or deploy `Shop_QaDb` directly on protected shared SQL instance | SQL write/concurrency tests and live `Shop_QaDb` SP execution are safety-locked | Deploy `QA/sql/` to isolated Docker SQL `:1434` or approved `<ISOLATED_SQL_INSTANCE>` instance |
| `LIM-03` | Tooling | `k6` CLI is not installed in `PATH` | Cannot execute live k6 load/stress/oversell runs on host | Suite authored at `QA/automation/perf/k6-erp-enterprise-suite.js`; install k6 or run via Docker `grafana/k6` |
| `LIM-04` | Tooling | Playwright Chromium is not installed in local `node_modules` | Visual browser screenshots/traces blocked | Run `npm i -D playwright && npx playwright install chromium` in `QA/web` or root to unlock full browser E2E |
| `LIM-05` | Scope (Phase 2) | Modules 15 (Concurrency Chaos), 16 (k6 Runner UI), 17 (Toxiproxy), 22 (Cron Scheduler), 23 (AI Provider) are scheduled for Phases 3–6 | Displayed honestly as "Phase 3–6 Planned / Unavailable" in QA Dashboard — zero fake stubs | Execute according to `QA_ROADMAP.md` |
