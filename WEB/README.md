# ERP ELITE — Frontend Application (`WEB/`)

A unified **React 19 + Vite 8** Single-Page Application powering both **customer-facing Omnichannel Storefronts** and **enterprise ERP Backoffice Portals**, built on a zero-bloat custom CSS design token architecture.

---

## Architecture Highlights

- **Single Build, Multi-Surface Deployment**: One compiled `WEB/dist` artifact serves:
  - **8 Industry Storefronts (`:5001–:5008`)** — locked to a single store & industry vertical with storefront-only routing.
  - **8 ERP Admin Portals (`:6001–:6008`)** — role-segmented backoffice organized into **Purchase**, **Manage**, **Report**, and **Sales** workspaces.
  - **Warehouse Handheld PWA (`/admin/handheld`)** — barcode/IMEI camera scanning (`html5-qrcode`) and offline-first queue support (`manifest.webmanifest` + `sw.js`).
  - **Live Retail Displays** — Customer-Facing POS Display (`/customer-display`) and Real-Time Commodity/Jewelry Price Board (`/price-board`).
- **Custom Design System**: Semantic CSS variables (`src/styles/tokens.css`) paired with vertical-specific palettes (`src/styles/industryThemes.css`) supporting Storefront (*Bright Retail* / *Dark Luxe*) and Admin (*Enterprise Slate* / *Pure Light* / *Carbon Dark*) themes — without Tailwind CSS or heavy component library lock-in.
- **Resilient API Client (`src/services/apiClient.js`)**: Centralized HTTP layer targeting `VITE_API_BASE_URL` (`http://localhost:5100`) with automatic single-flight JWT Refresh Token rotation and tenant context headers.
- **Performance & Code Splitting**: Route-level lazy loading via `React.lazy` and `Suspense`.

---

## Tech Stack

| Package | Version | Role |
| :--- | :---: | :--- |
| `react` / `react-dom` | `19.2.x` | Component & concurrent UI rendering |
| `vite` | `8.0.x` | Fast HMR dev server & production bundler |
| `react-router-dom` | `7.14.x` | Dual-surface routing & role/tenant route guards |
| `recharts` | `3.11.x` | Executive KPI, revenue, COGS & inventory analytics charts |
| `lucide-react` | `1.7.x` | Crisp enterprise iconography |
| `html5-qrcode` | `2.3.x` | Camera-based Barcode, QR & IMEI scanning for POS & Handheld PWA |

---

## Feature Modules (`src/modules/`)

| Module | Scope |
| :--- | :--- |
| `shop/` | Storefront home, rich product detail pages (PDP), category filters, cart, checkout & customer portal |
| `sales/` | Grid-first POS, Formula Pricing POS, order fulfillment workbench, VAT invoices, returns & trading grid |
| `fnb/` | Floor & table management, Open Tab, Kitchen Display System (KDS), QR menu, BOM recipes & waste |
| `pricing/` | Multi-tier price lists, daily carry-forward price schedules, pricing formulas & cost layers |
| `masterdata/` | Products, categories, brands, UoM conversions, warehouses, storage bins & storefront display studio |
| `inventory/` | Stock balances, PO goods receipt (GRN), stock issue, delivery orders, 2-step transfers & stocktake |
| `purchase/` | Suppliers, Purchase Orders (PO) & Supplier Accounts Payable (AP) |
| `crm/` | Customer 360°, Ecosystem Loyalty wallets, cross-store settlement & Customer Accounts Receivable (AR) |
| `accounting/` | TT200 General Ledger journal entries, Trial Balance & P&L reporting |
| `reports/` | Executive dashboard, sales/COGS reports, MWAC/FEFO inventory valuation & end-of-day shift closing |
| `print/` | Visual drag-and-drop invoice/receipt/barcode print template designer |
| `platform/` | Notification center, SHA-256 document manager, SaaS subscriptions & multi-level approvals |
| `handheld/` | Mobile-first warehouse scanner & offline operation queue |
| `system/` | Users, RBAC/PBAC roles, terminology customization, system settings, security & audit logs |

---

## Local Development & Verification

### 1. Environment Setup

```powershell
Copy-Item .env.example .env
# Default gateway URL inside .env:
# VITE_API_BASE_URL=http://localhost:5100
```

### 2. Commands

```powershell
# Install dependencies
npm install

# Start Vite dev server (http://localhost:5173)
npm run dev

# Run ESLint verification
npm run lint

# Build optimized production bundle (WEB/dist)
npm run build

# Preview production bundle locally
npm run preview
```

### 3. Multi-Port Storefront & Admin Preview (from repository root)

```powershell
# Serves all 8 Storefronts (:5001–:5008) & 8 Admin Portals (:6001–:6008) from WEB/dist
npm run web:multiport
```
