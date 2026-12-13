# QA SERVICE DISCOVERY — Unified ERP ELITE Runtime Catalog

- **Single Source of Truth**: `DynamicServiceDiscoveryService` (`QA/src/ERP.QA.Application/DynamicServiceDiscoveryService.cs`)
- **REST Endpoint**: `GET /api/qa/service-catalog`
- **Parsed Configuration Sources**:
  1. `deploy.manifest.json` (Host ports, service directories, `sqlServer`, `gatewayPort`)
  2. `API/API_GATEWAY/ApiGateway/appsettings.json` (Reverse-proxy clusters, route prefixes, downstream destinations)
  3. `API/**/Properties/launchSettings.json` (Local Visual Studio / Kestrel dev launch ports)
  4. `docker-compose.yml` (Host-to-Container port mappings & infrastructure services)
  5. `scripts/multi-port-web-server.mjs` (All 8 Storefronts + 8 Admin Portals)

---

## 1. Backend Microservices & API Gateway (10 Services)

| Service Name | Category | Host Port (`deploy.manifest.json`) | Docker Container Port | `launchSettings.json` Dev URLs | Gateway Cluster / Prefixes |
| :--- | :--- | :---: | :---: | :--- | :--- |
| `ApiGateway` | GATEWAY | `5100` | `8080` | `22828` / `22825` | Health: `http://127.0.0.1:5100/health` |
| `IdentityService` | SERVICE | `5101` | `8080` | `5167` / `7170` | `Identity` (`/api/auth`, `/api/users`, `/api/iam`, ...) |
| `ProductService` | SERVICE | `5102` | `8080` | `22826` / `22824` | `Product` (`/api/products`, `/api/categories`, `/api/pricing`, ...) |
| `OrderService` | SERVICE | `5103` | `8080` | `22827` / `22823` | `Order` (`/api/orders`, `/api/payments`) |
| `PurchaseService` | SERVICE | `5104` | `8080` | `65468` / `65466` | `Purchase` (`/api/suppliers`, `/api/purchaseorders`) |
| `CrmService` | SERVICE | `5105` | `8080` | `65467` / `65465` | `Crm` (`/api/customers`, `/api/loyalty`) |
| `SettingsService` | SERVICE | `5106` | `8080` | `13688` / `13687` | `Settings` (`/api/settings`, `/api/features`) |
| `PlatformService` | SERVICE | `5107` | `8080` | `10244` / `10241` | `Platform` (`/api/notifications`, `/api/files`, `/api/workflows`, ...) |
| `AccountingService` | SERVICE | `5108` | `8080` | `10245` / `10242` | `Accounting` (`/api/accounting`) |
| `InventoryService` | SERVICE | `5165` | `8080` | `5165` / `7010` | `Inventory` (`/api/inventorybalance`, `/api/warehouses`, ...) |

---

## 2. Frontend Multi-Port Web Portals (8 Storefronts + 8 Admin Portals)

| Store Code | Store Name | Industry | Storefront Port | Admin Portal Port |
| :--- | :--- | :--- | :---: | :---: |
| `STORE-MOBILE` | ELITE Mobile | `IND-MOBILE` | `5001` | `6001` |
| `STORE-PC` | ELITE PC & Gear | `IND-PC` | `5002` | `6002` |
| `STORE-APPLIANCE` | ELITE Dien May | `IND-APPLIANCE` | `5003` | `6003` |
| `STORE-FASHION` | ELITE Fashion Studio | `IND-FASHION` | `5004` | `6004` |
| `STORE-FOOTWEAR` | ELITE Shoes & Bags | `IND-FOOTWEAR` | `5005` | `6005` |
| `STORE-JEWELRY` | ELITE Fine Jewelry | `IND-JEWELRY` | `5006` | `6006` |
| `STORE-BEAUTY` | ELITE Beauty & Spa | `IND-BEAUTY` | `5007` | `6007` |
| `STORE-FNB` | ELITE Gourmet F&B | `IND-FNB` | `5008` | `6008` |

*(Optional Vite single-port dev server: `FrontendWeb` host `5173`, container `80`.)*

---

## 3. Infrastructure & Runners

| Component | Host Port | Container Port | Notes |
| :--- | :---: | :---: | :--- |
| SQL Server (`<SQL_SERVER_HOST>`) | `1433` | `1433` | **READ-ONLY PROTECTED** — 9 `Shop_*` databases |
| Redis Cache | `6379` | `6379` | Optional in local dev (Docker `erp-redis`) |
| RabbitMQ Broker | `5672` | `5672` | Optional in local dev (Docker `erp-rabbitmq`) |
| Meilisearch | `7700` | `7700` | Optional in local dev (Docker `erp-meilisearch`) |
| Playwright Browser | Local | N/A | System Chromium / Chrome / Microsoft Edge executable |
| k6 CLI | Local | N/A | Optional local CLI installation for load testing |
