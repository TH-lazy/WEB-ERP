# INSTALLATION GUIDE — ERP ELITE Enterprise QA Platform

## 1. Prerequisites
- **.NET 8 SDK** (verified compatible on host with .NET 8/9/10 SDK).
- **Node.js 20+** and **npm 10+** (for `QA/web` React Dashboard and verification scripts).
- **Optional — Isolated SQL Server**: Only required when switching `QaStorage:Provider` from `JsonFile` (default local mode) to `SqlServer` (`Shop_QaDb`). **NEVER** deploy `Shop_QaDb` or run destructive QA tests against a Production SQL Server instance.
- **Optional — Docker Desktop**: Required for containerized sidecar deployment (`QA/deployment/docker-compose.qa.yml`).

## 2. Independent Build & Self-Test (Zero Impact on ERP Production)
```powershell
# 1. Build independent QA Platform solution
dotnet build QA/src/ERP.QA.sln -c Release --nologo

# 2. Run QA Platform self-test suite (verifies EnvironmentGuard, RBAC, QualityGate, Real TRX Runner, Discovery, Redaction, Tamper Detection)
dotnet test QA/tests/ERP.QA.PlatformTests/ERP.QA.PlatformTests.csproj -c Release --no-build --nologo

# 3. Build QA Web Dashboard
cd QA/web
npm install
npm run build
```

## 3. Running Locally (Local Dev / QA Workstation Mode)
### Terminal 1 — QA Control Plane API (`:5200`)
```powershell
dotnet run --project QA/src/ERP.QA.Api/ERP.QA.Api.csproj -c Release --urls http://127.0.0.1:5200
```
Health check: `GET http://127.0.0.1:5200/health`

### Terminal 2 — QA Web Dashboard (`:5273`)
```powershell
cd QA/web
npm run dev
```
Open: `http://localhost:5273` (Vite proxies `/api` and `/health` to `http://localhost:5200`).

### Terminal 3 (Optional) — Dedicated External Worker
`ERP.QA.Api` already runs an embedded `QaBackgroundExecutionWorker` for single-node local execution. For multi-worker horizontal scaling:
```powershell
dotnet run --project QA/src/ERP.QA.Worker/ERP.QA.Worker.csproj -c Release
```

## 4. Isolated SQL Server Deployment (`Shop_QaDb`)
Only run on an **isolated QA SQL Server instance** (e.g. Docker container on `:1434` or dedicated QA SQL instance):
```powershell
sqlcmd -S <ISOLATED_QA_SQL_SERVER> -U sa -P <PASSWORD> -i QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql
sqlcmd -S <ISOLATED_QA_SQL_SERVER> -U sa -P <PASSWORD> -i QA/sql/procedures/02_Shop_QaDb_StoredProcedures.sql
```
Then set `QaStorage:Provider = "SqlServer"` and provide `ConnectionStrings:ShopQaDb` via environment variable or user-secrets (never commit secrets).

## 5. Isolated Docker Sidecar Stack
```powershell
docker compose -f QA/deployment/docker-compose.qa.yml up --build -d
```
Network `erp-qa-net` is isolated from ERP production networks.
