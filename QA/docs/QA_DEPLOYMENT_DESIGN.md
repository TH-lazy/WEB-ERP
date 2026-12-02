# QA DEPLOYMENT DESIGN — Isolated Sidecar Topology

## 1. Isolation Principles
- Separate Docker Compose stack ([QA/deployment/docker-compose.qa.yml](./QA/deployment/docker-compose.qa.yml)) on dedicated Docker network `erp-qa-net`.
- Separate SQL Server instance/volume (`qa-sqlserver` hosting `Shop_QaDb` on port `1434`, never colliding with ERP `:1433`).
- Dedicated ports:
  - `ERP.QA.Api` (Control Plane): `http://localhost:5200`
  - `QA Dashboard` (`QA/web`): `http://localhost:5273`
- Dedicated resource budgets (`mem_limit`, `cpus`) and separate environment secrets (`QA_SQL_PASSWORD`, `QA_API_KEY`).
- **Deactivation Test (Acceptance #17)**: Stopping `docker-compose.qa.yml` or `ERP.QA.Api` leaves all 10 ERP ELITE services (`:5100–5165`) and 16 web ports (`:5001–6008`) 100% operational.

## 2. Local Development Run Mode (Zero Docker Required for MVP)
- `ERP.QA.Api` supports dual persistence via `QaStorage:Provider`:
  - `SqlServer`: Connects to `Shop_QaDb` via Dapper + 100% Stored Procedures (`QA/sql/migrations/01_*` + `QA/sql/procedures/02_*`).
  - `JsonFile` (default fallback when `Shop_QaDb` is not yet provisioned): Persists live state transactionally in `QA/artifacts/qa-state.json` (zero hardcoded KPIs — every discovery scan, test case, run, defect, and gate evaluation persists across restarts!).
