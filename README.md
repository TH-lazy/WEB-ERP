# ERP ELITE — Multi-Tenant ERP & Omnichannel Commerce Platform

Enterprise multi-tenant, multi-industry ERP and omnichannel commerce platform built on **.NET 8 Microservices**, **React 19 + Vite 8**, **Microsoft SQL Server (Database-per-Service)**, and an isolated **Autonomous QA Platform**.

---

## Architecture Overview

- **Backend (`API/`)**: .NET 8.0 microservices following `Controllers -> Services -> Repositories -> Dapper` with 100% Stored Procedure execution (zero inline T-SQL) and Database-per-Service isolation.
- **API Gateway (`API/API_GATEWAY`)**: YARP reverse proxy exposing a single entry point on port `5100` with JWT authentication, RBAC/ABAC policy enforcement, and tenant context propagation.
- **Frontend (`WEB/`)**: React 19 + Vite 8 single-page application using custom CSS design tokens (`WEB/src/styles/tokens.css`, `industryThemes.css`) supporting dual-surface Storefront and ERP Admin experiences.
- **QA Platform (`QA/`)**: Decoupled enterprise QA engine (`ERP.QA.Api` on port `5200`), xUnit audit suites, Playwright E2E runners, and k6 load-testing scripts.
- **Messaging & Infra**: SQL Server, Redis, RabbitMQ, and Meilisearch (configured via `docker-compose.yml`).

---

## Services & Default Ports

| Service | Stack | Default Port | Directory |
|---|---|---:|---|
| **ApiGateway** | .NET 8 (YARP) | `5100` | `API/API_GATEWAY/ApiGateway` |
| **IdentityService** | .NET 8 / Dapper | `5101` | `API/IDENTITY_SERVICE/IdentityService/IdentityService` |
| **ProductService** | .NET 8 / Dapper | `5102` | `API/PRODUCT_SERVICE/ProductService` |
| **OrderService** | .NET 8 / Dapper | `5103` | `API/ORDER_SERVICE/OrderService` |
| **PurchaseService** | .NET 8 / Dapper | `5104` | `API/PURCHASE_SERVICE/PurchaseService` |
| **CrmService** | .NET 8 / Dapper | `5105` | `API/CRM_SERVICE/CrmService` |
| **SettingsService** | .NET 8 / Dapper | `5106` | `API/SETTINGS_SERVICE/SettingsService` |
| **PlatformService** | .NET 8 / Dapper | `5107` | `API/PLATFORM_SERVICE/PlatformService` |
| **AccountingService** | .NET 8 / Dapper | `5108` | `API/ACCOUNTING_SERVICE/AccountingService` |
| **InventoryService** | .NET 8 / Dapper | `5165` | `API/INVENTORY_SERVICE/InventoryService` |
| **FrontendWeb** | React 19 / Vite 8 | `5173` | `WEB` |
| **QA Platform API** | .NET 8 | `5200` | `QA/src/ERP.QA.Api` |

---

## Repository Structure

```text
.
├── API/                  # .NET 8 microservices, shared building blocks & xUnit tests
├── WEB/                  # React 19 + Vite 8 frontend (Storefront & ERP Admin)
├── QA/                   # Isolated QA Platform (API, Worker, Web UI, Playwright, k6)
├── docs/                 # System architecture, BA specs, security audits & DB documentation
├── scripts/              # Local orchestration, verification & scraper tooling
├── tests/                # Cross-stack E2E and k6 load tests
├── deploy.manifest.json  # Service topology & deployment manifest
└── docker-compose.yml    # Containerized microservices & infrastructure stack
```

> **Note**: Database DDL/stored-procedure scripts (`SQL/`) and local secret overrides (`.env`, `appsettings.Development.json`) are intentionally excluded from version control via `.gitignore`.

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/) & npm
- Microsoft SQL Server (local instance or Docker)
- Docker Desktop *(optional, for containerized run)*

### 1. Configure Local Environment

1. Copy `WEB/.env.example` to `WEB/.env` and verify the Gateway URL:
   ```env
   VITE_API_BASE_URL=http://localhost:5100
   ```
2. Configure database connection strings and secrets via `appsettings.Development.json` (gitignored), `.NET User Secrets`, or environment variables (`ERP_JWT_SECRET`, `ERP_SQL_PASSWORD`, `ERP_WEBHOOK_HMAC_SECRET`).

### 2. Build & Verify

```powershell
# Run full verification gate (PowerShell scripts, manifest, zero-inline-SQL, dotnet build/test, web lint/build)
npm run verify
```

### 3. Run Locally

```powershell
# Start all backend services and Vite frontend
npm run deploy

# Stop all running dev services
npm run stop
```

### 4. Run with Docker Compose

Provide `ERP_SQL_PASSWORD` in your shell or a local `.env` file before starting:

```bash
ERP_SQL_PASSWORD="<strong-password>" docker compose up --build -d
```

---

## Documentation

- System Documentation Index: [`docs/README.md`](docs/README.md)
- Database Architecture & Specifications: [`docs/database/README.md`](docs/database/README.md)
- QA Platform Startup Guide: [`QA/docs/QA_STARTUP_GUIDE.md`](QA/docs/QA_STARTUP_GUIDE.md)
