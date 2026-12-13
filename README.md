<div align="center">

# ERP ELITE

**Enterprise Multi-Tenant ERP, POS & Omnichannel Commerce Platform**

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![React 19](https://img.shields.io/badge/React-19-61DAFB?style=flat-square&logo=react&logoColor=black)](https://react.dev/)
[![Vite 8](https://img.shields.io/badge/Vite-8-646CFF?style=flat-square&logo=vite&logoColor=white)](https://vite.dev/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-100%25%20Stored%20Procedures-CC2927?style=flat-square&logo=microsoftsqlserver&logoColor=white)](#data--concurrency-architecture)
[![Microservices](https://img.shields.io/badge/Architecture-11%20Runtime%20Services-0F766E?style=flat-square)](#system-architecture)
[![Tests](https://img.shields.io/badge/xUnit%20Tests-334%20Passing-16A34A?style=flat-square)](#verification--testing)
[![Docker](https://img.shields.io/badge/Docker-Compose%20Ready-2496ED?style=flat-square&logo=docker&logoColor=white)](#run-with-docker-compose)

*A production-oriented microservices platform powering multi-industry retail, POS, warehouse operations, F&B dining/KDS, formula-based pricing, and TT200 double-entry accounting from a single cohesive architecture.*

[Overview](#-project-at-a-glance) · [Visual Tour](#-visual-product-tour) · [Architecture](#-system-architecture) · [Key Engineering Highlights](#-key-engineering-highlights) · [Services](#-microservices--port-topology) · [Quick Start](#-getting-started) · [Documentation](#-documentation-hub)

</div>

---

## Project at a Glance

**ERP ELITE** demonstrates how an enterprise **Multi-Tenant, Multi-Industry SaaS ERP & Omnichannel Commerce** system is engineered end-to-end — from customer-facing storefronts and high-speed POS terminals to atomic inventory reservations, inter-service Saga orchestration, and Vietnamese GAAP (**Thông tư 200 / TT133**) double-entry general ledger accounting.

| Dimension | Verified Scope |
| :--- | :--- |
| **Backend Services** | **11 runtime services** (`ApiGateway` + **10 domain microservices**) across **13 `.NET 8` projects** |
| **Data Access Discipline** | **100% Stored Procedures (Zero Inline T-SQL)** via Dapper + Table-Valued Parameters (TVP), enforced by static CI checks |
| **Data Isolation** | **Database-per-Service** architecture with zero cross-database foreign keys and multi-tenant `OrganizationId` isolation |
| **Frontend Surfaces** | **React 19 + Vite 8** SPA (**14 domain modules**, custom CSS design tokens) serving **8 Storefronts**, **8 Admin Portals**, **Handheld Offline-First PWA**, **Customer Display**, and **Live Price Board** |
| **Industry Coverage** | **8 specialized retail & service verticals** (Mobile, PC & Gear, Appliances, Fashion, Footwear, Fine Jewelry, Beauty & Spa, Gourmet F&B) |
| **Quality Assurance** | **334 passing xUnit tests** in `ERP.UnitTests` + decoupled **Autonomous QA Platform (`QA/`)** with Playwright E2E, financial oracles, and k6 load testing |

---

## Visual Product Tour

> Captured directly from the running **ERP ELITE** application (`docs/images/user-manual/`).

| Omnichannel Storefront | ERP Executive Dashboard |
| :---: | :---: |
| ![Storefront Home](docs/images/user-manual/01_storefront_home.png) | ![ERP Admin Dashboard](docs/images/user-manual/14_admin_dashboard.png) |
| **High-Speed Retail POS** | **Formula Pricing POS (Gold & Jewelry)** |
| ![Sales POS](docs/images/user-manual/15_sales_pos.png) | ![Formula POS](docs/images/user-manual/16_sales_formula_pos.png) |
| **TT200 Double-Entry General Ledger** | **Warehouse Handheld Offline-First PWA** |
| ![Accounting Ledger](docs/images/user-manual/44_accounting_ledger.png) | ![Handheld PWA](docs/images/user-manual/38_handheld_pwa.png) |

<details>
<summary><strong>Explore more screens (Live Price Board, Pricing Engine, Approval Workflows & Ecosystem Flow)</strong></summary>

| Live Jewelry Price Board | Multi-Tier Pricing Management |
| :---: | :---: |
| ![Jewelry Price Board](docs/images/user-manual/10_price_board_jewelry.png) | ![Pricing Management](docs/images/user-manual/22_pricing_management.png) |
| **Multi-Level Approval Workflows** | **Ecosystem Flow Overview** |
| ![Approval Workflows](docs/images/user-manual/48_platform_workflows.png) | ![Ecosystem Diagram](docs/images/user-manual/54_diagram_ecosystem_overview.png) |

</details>

---

## System Architecture

ERP ELITE separates **public storefront experiences** from **internal ERP backoffice operations** while routing all traffic through a lightweight `.NET 8` reverse-proxy **API Gateway (`:5100`)** with round-robin load balancing, passive failover, sliding-window rate limiting, OWASP security headers, and internal `/events` route blocking.

```mermaid
flowchart TB
    subgraph Clients["Frontend Surfaces (Single React 19 + Vite 8 Codebase)"]
        SF["8 Industry Storefronts (:5001–:5008)\nCatalog · Cart · Checkout · Warranty"]
        AD["8 Admin Backoffice Portals (:6001–:6008)\nPOS · Inventory · Purchase · CRM · GL"]
        PWA["Handheld PWA & Live Displays\nBarcode/IMEI · Offline Queue · Price Board"]
    end

    GW["ApiGateway (:5100)\nCustom .NET 8 Reverse Proxy · Round-Robin LB\nPassive Failover · Rate Limiter · OWASP Headers"]

    SF --> GW
    AD --> GW
    PWA --> GW

    subgraph Platform["Platform & Governance Services"]
        ID["IdentityService (:5101)\nIAM · RBAC/PBAC · MFA · SaaS Tenancy"]
        CFG["SettingsService (:5106)\n5-Level Inheritance · Feature Flags · Terminology"]
        PLT["PlatformService (:5107)\nNotifications · SHA-256 Files · Licensing · Approvals"]
        PRT["PrintService (:5109)\nDynamic Print Templates · Per-User Designer"]
    end

    subgraph Commerce["Core Commerce & ERP Services"]
        PRD["ProductService (:5102)\nCatalog · Rich Profiles · Pricing · UoM BFS · Recipes"]
        INV["InventoryService (:5165)\nMulti-Warehouse · MWAC · FEFO · IMEI · Bins"]
        ORD["OrderService (:5103)\nPOS · Trading Grid · F&B Dining/KDS · Saga · Outbox"]
        PUR["PurchaseService (:5104)\nSuppliers · PO <-> GRN Guard · Supplier AP"]
        CRM["CrmService (:5105)\nCustomer 360 · Ecosystem Loyalty · AR · Inbox"]
        ACC["AccountingService (:5108)\nDouble-Entry GL (TT200) · Trial Balance · P&L"]
    end

    subgraph Infra["Infrastructure & Data Layer"]
        SQL[("SQL Server\nDatabase-per-Service · 100% Stored Procedures")]
        BUS[("Redis · RabbitMQ · Meilisearch\nCaching · Event Bus · Full-Text Search")]
    end

    GW --> ID & CFG & PLT & PRT & PRD & INV & ORD & PUR & CRM & ACC
    ORD -- "Saga HTTP (Reserve / Issue / Release / AvgCost)" --> INV
    INV -- "PO Receipt Sync -> Auto Supplier AP" --> PUR
    ORD -- "Transactional Outbox -> Idempotent Inbox" --> CRM & ACC & PLT
    ID & CFG & PLT & PRT & PRD & INV & ORD & PUR & CRM & ACC --> SQL
    ORD & PRD & ID -. "Optional Async & Search Infra" .-> BUS
```

---

## Key Engineering Highlights

### 1. Data & Concurrency Architecture
- **100% Stored Procedures (Zero Inline T-SQL)**: Every repository in `API/` invokes SQL Server exclusively via Dapper `CommandType.StoredProcedure` and Table-Valued Parameters (`TVP`). An automated static verification gate (`scripts/verify-project.ps1`) rejects any inline SQL strings in C#.
- **Anti-Overselling & Exact Costing**: Inventory reservations and deductions execute atomically under SQL Server `WITH (UPDLOCK, HOLDLOCK)` locking, while stock receipts compute real-time **Moving Weighted Average Cost (MWAC)** and orders capture `UnitCostSnapshot` for **Exact COGS** reporting.
- **Database-per-Service & Eventual Consistency**: Each microservice owns its dedicated SQL Server database (no cross-DB foreign keys). Cross-service workflows use **Saga compensation** (automatic stock release on failed fulfillment) and **Transactional Outbox / Idempotent Inbox** messaging (`OrderPaid`, `OrderReturned`) to drive CRM loyalty clawback and automated accounting entries.

### 2. Enterprise Security & Multi-Tenancy
- **Dual Identity & Ecosystem Modes**: Supports **`ECOSYSTEM_SSO`** (shared VIP member identity and cross-store loyalty settlement across linked brands) alongside strict **`ISOLATED`** tenant boundaries for standalone brands.
- **Layered Authorization**: Combines JWT authentication (HS256 / RS256 + JWKS), Refresh Token Rotation with reuse detection, TOTP MFA + recovery codes, granular **RBAC/PBAC** with explicit `DENY` overrides, warehouse/branch **Data Scopes**, field-level cost redaction (`product.products.view_cost`), and HMAC-SHA256 + timestamp-window payment webhooks.
- **Zero Secrets in Source Control**: All passwords, JWT signing keys, webhook HMAC keys, and local SQL overrides are injected via environment variables, `.NET User Secrets`, or gitignored local overrides.

### 3. Deep Vertical ERP Capabilities
- **Double-Entry Accounting (TT200 / TT133)**: Enforces `SUM(Debit) = SUM(Credit)` across service, stored procedure, and database check layers; produces General Journal, Trial Balance, and P&L statements.
- **Specialized Retail & F&B Engines**:
  - **Formula Pricing & Daily Price Board** (carry-forward gold/commodity pricing, spread rules, live customer display).
  - **F&B Operations** (BOM recipe explosion, modifiers, waste/stocktake, floor/table management, Open Tab, Kitchen Display System, QR menu).
  - **Trading Grid & Multi-Settlement** (high-throughput order entry and multi-method settlement).
  - **Dynamic Print Engine** (`PrintService` + visual drag-and-drop invoice/label designer).
  - **Warehouse Intelligence** (storage bins/locations, 2-step inter-warehouse transfers, FEFO lot allocation, IMEI/Serial warranty tracking, and offline-first Handheld PWA).

### 4. Independent Autonomous QA Platform (`QA/`)
- Decoupled `.NET 8` QA Control Plane (`ERP.QA.Api :5200` + `ERP.QA.Worker`) and React 19 Live Execution Center (`:5273`) with **9 allowlisted real runners** (xUnit, HTTP Probe, Financial Oracle, Read-Only SQL Reconciliation, Playwright E2E, Security Probe, Business Scenario, k6 Performance, Autonomous Exploratory Planner).
- Protected by a fail-closed **`EnvironmentGuard`** that hard-blocks mutating, load, or chaos tests against protected shared databases.

---

## Microservices & Port Topology

| Service | Tech Stack | Default Port | Directory | Core Responsibility |
| :--- | :--- | :---: | :--- | :--- |
| **ApiGateway** | .NET 8 (Custom Proxy) | `5100` | [`API/API_GATEWAY/ApiGateway`](API/API_GATEWAY/ApiGateway) | Single entry point, round-robin LB, failover, rate limiting, OWASP headers |
| **IdentityService** | .NET 8 / Dapper SP | `5101` | [`API/IDENTITY_SERVICE`](API/IDENTITY_SERVICE) | Auth, JWT/JWKS, MFA, RBAC/PBAC, multi-org & SaaS licensing |
| **ProductService** | .NET 8 / Dapper SP | `5102` | [`API/PRODUCT_SERVICE`](API/PRODUCT_SERVICE) | Multi-industry catalog, rich profiles, pricing engine, UoM BFS, F&B recipes |
| **OrderService** | .NET 8 / Dapper SP | `5103` | [`API/ORDER_SERVICE`](API/ORDER_SERVICE) | Orders, POS, Trading Grid, F&B Dining/KDS, invoices, payments, Outbox |
| **PurchaseService** | .NET 8 / Dapper SP | `5104` | [`API/PURCHASE_SERVICE`](API/PURCHASE_SERVICE) | Suppliers, Purchase Orders, PO ↔ GRN over-receiving guard, Supplier AP |
| **CrmService** | .NET 8 / Dapper SP | `5105` | [`API/CRM_SERVICE`](API/CRM_SERVICE) | Customer 360°, Ecosystem Loyalty wallets & settlement, Customer AR, Inbox |
| **SettingsService** | .NET 8 / Dapper SP | `5106` | [`API/SETTINGS_SERVICE`](API/SETTINGS_SERVICE) | 5-level setting inheritance, feature flags, industry terminology |
| **PlatformService** | .NET 8 / Dapper SP | `5107` | [`API/PLATFORM_SERVICE`](API/PLATFORM_SERVICE) | Notifications, SHA-256 document store, SaaS quota/licensing, approval workflows |
| **AccountingService** | .NET 8 / Dapper SP | `5108` | [`API/ACCOUNTING_SERVICE`](API/ACCOUNTING_SERVICE) | TT200 double-entry general ledger, auto-posting, Trial Balance, P&L |
| **PrintService** | .NET 8 / Dapper SP | `5109` | [`API/PRINT_SERVICE`](API/PRINT_SERVICE) | Dynamic print template storage, per-user customization & rendering |
| **InventoryService** | .NET 8 / Dapper SP | `5165` | [`API/INVENTORY_SERVICE`](API/INVENTORY_SERVICE) | Multi-warehouse stock, MWAC, bins, transfers, FEFO, IMEI/Serial, F&B waste |
| **FrontendWeb** | React 19 / Vite 8 | `5173` | [`WEB`](WEB) | Unified Dev Hub (`:5173`) & 16-port Storefront/Admin build (`:5001–:6008`) |
| **QA Control Plane** | .NET 8 / React 19 | `5200` / `5273` | [`QA`](QA) | Independent QA execution engine, SSE dashboard & automated audit suites |

---

## Multi-Industry Storefront & Admin Matrix

One compiled frontend bundle serves **8 specialized brands** across **16 isolated origins** (`npm run web:multiport`):

| Brand (`OrganizationCode`) | Industry Vertical | Storefront | Admin Portal | Identity Mode |
| :--- | :--- | :---: | :---: | :---: |
| **ELITE Mobile** (`STORE-MOBILE`) | `IND-MOBILE` (Smartphones & IMEI) | `:5001` | `:6001` | `ECOSYSTEM_SSO` |
| **ELITE PC & Gear** (`STORE-PC`) | `IND-PC` (Custom PC & Components) | `:5002` | `:6002` | `ECOSYSTEM_SSO` |
| **ELITE Appliances** (`STORE-APPLIANCE`) | `IND-APPLIANCE` (Home Electronics) | `:5003` | `:6003` | `ECOSYSTEM_SSO` |
| **ELITE Fashion Studio** (`STORE-FASHION`) | `IND-FASHION` (Apparel Matrix) | `:5004` | `:6004` | `ISOLATED` |
| **ELITE Shoes & Bags** (`STORE-FOOTWEAR`) | `IND-FOOTWEAR` (Footwear & Accessories) | `:5005` | `:6005` | `ISOLATED` |
| **ELITE Fine Jewelry** (`STORE-JEWELRY`) | `IND-JEWELRY` (Formula Gold & Gems) | `:5006` | `:6006` | `ISOLATED` |
| **ELITE Beauty & Spa** (`STORE-BEAUTY`) | `IND-BEAUTY` (Cosmetics & FEFO) | `:5007` | `:6007` | `ISOLATED` |
| **ELITE Gourmet F&B** (`STORE-FNB`) | `IND-FNB` (Dining, KDS, BOM & QR Menu) | `:5008` | `:6008` | `ISOLATED` |

---

## Repository Structure

```text
.
├── API/                  # 11 .NET 8 services, ERP.BuildingBlocks & ERP.UnitTests (334 tests)
├── WEB/                  # React 19 + Vite 8 frontend (14 modules, custom design tokens, PWA)
├── QA/                   # Decoupled Autonomous QA Platform (API, Worker, Web UI, Playwright, k6)
├── docs/                 # System architecture, user manual (with screenshots), security & DB specs
├── scripts/              # Local orchestration, verification gate, multi-port server & catalog tooling
├── tests/                # Cross-stack Playwright E2E and k6 load test scripts
├── deploy.manifest.json  # Single source of truth for service topology & port configuration
├── docker-compose.yml    # Full containerized stack (Microservices, SQL Server, Redis, RabbitMQ, Meilisearch)
└── ERP_ELITE.sln         # Root .NET 8 solution file
```

> **Security Note**: Proprietary database DDL/stored-procedure scripts (`SQL/`), local `.env` files, and `appsettings.Development.json` overrides are intentionally excluded via `.gitignore` to keep credentials and schema secrets out of public version control.

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/) & npm
- Microsoft SQL Server (local instance or Docker container)
- Docker Desktop *(optional, for containerized execution)*

### 1. Configure Local Environment

1. Copy `WEB/.env.example` to `WEB/.env` and confirm the API Gateway endpoint:
   ```env
   VITE_API_BASE_URL=http://localhost:5100
   ```
2. Supply connection strings and runtime secrets via gitignored `appsettings.Development.json`, `.NET User Secrets`, or environment variables:
   - `ERP_JWT_SECRET`
   - `ERP_SQL_PASSWORD`
   - `ERP_WEBHOOK_HMAC_SECRET`
   - `InternalService__ApiKey`

### 2. Verification & Testing

```powershell
# Build full .NET 8 solution (Release)
dotnet build API/ERP_ELITE.sln -c Release

# Run backend unit & domain test suite (334 xUnit tests)
dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj -c Release --no-build

# Lint & build React 19 frontend
cd WEB; npm install; npm run lint; npm run build

# Run workspace static verification gate (when local SQL scripts & .env are present)
npm run verify:quick
```

### 3. Run Locally

```powershell
# Start all backend services + Vite Dev Hub (:5173)
npm run deploy

# Or run full 16-port Storefront/Admin matrix (:5001–:5008 & :6001–:6008)
npm run deploy:multiport

# Stop all local dev processes cleanly
npm run stop
```

### 4. Run with Docker Compose

Provide required secrets via shell environment variables or a local `.env` file before starting:

```bash
ERP_SQL_PASSWORD="<strong-password>" ERP_JWT_SECRET="<32+char-secret>" docker compose up --build -d
```

---

## Documentation Hub

| Document | Audience | Description |
| :--- | :--- | :--- |
| [**Documentation Portal (`docs/README.md`)**](docs/README.md) | All Readers | Central index for system specifications, business workflows, security audits, and manuals |
| [**Frontend Architecture (`WEB/README.md`)**](WEB/README.md) | Frontend Engineers | React 19 + Vite 8 dual-surface architecture, 14 modules, CSS tokens & Handheld PWA |
| [**Database Architecture (`docs/database/README.md`)**](docs/database/README.md) | Backend / Data Engineers | Database-per-Service inventory, ERDs, data ownership, indexing & multi-tenancy |
| [**QA Platform Guide (`QA/README.md`)**](QA/README.md) | QA / SDET Engineers | Autonomous QA Control Plane, 9 runners, `EnvironmentGuard` & CLI workflows |
| [**System Dossier (`docs/ERP_ELITE_SYSTEM_DOSSIER.md`)**](docs/ERP_ELITE_SYSTEM_DOSSIER.md) | Architects / Tech Leads | Deep-dive architecture, business flows, core algorithms & scalability roadmap |
| [**User Manual (`docs/ERP_ELITE_USER_MANUAL_V10_1.md`)**](docs/ERP_ELITE_USER_MANUAL_V10_1.md) | Product / Operations | Complete end-user guide with 50+ annotated UI screenshots |
