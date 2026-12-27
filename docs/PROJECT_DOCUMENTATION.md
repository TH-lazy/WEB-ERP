# Tài Liệu Kỹ Thuật Tổng Hợp V18.0 — Dự Án ERP ELITE (Enterprise SaaS & Vietnam Ecosystem Ready)

> **Document ID**: `ERP-TECH-001` · **Phiên bản tài liệu**: `18.0.0` · **Trạng thái**: `Review` · **Tác giả**: `DEV-01` · **Người duyệt**: `Project Owner` · **Cập nhật**: `2026-12-16`  
> **Kiến trúc (`IMPLEMENTED`)**: Enterprise SaaS Microservices (**13 Projects `.NET 8` · 11 Runtime Backend Services + FrontendWeb · 10 Runtime DBs SQL Server + `Shop_QaDb` · 100% Stored Procedures / 0 Inline T-SQL** · Fail-Closed SQL RLS · React 19 / Vite 8 + 16 Web Ports + Multi-Theme Showcase + F&B Floor/KDS/QR + Handheld PWA Offline Sync · **Dynamic PrintService `:5109`** · **VAS Accounting + POS Shifts + RMA/Assembly + Purchase Return/Landed Cost** · **NĐ 123 XMLDSig E-Invoice + VNPay/MoMo/VietQR + 3PL Shipping** · **RabbitMQ AMQP + Saga Crash Recovery + Redis Distributed Lock + Pub/Sub L1 Cache + OpenTelemetry/Prometheus**).  
> **Phạm vi chưa bật tại mốc V18.0 (`NOT_IMPLEMENTED` — Lộ trình V19.0 / V20.0+)**: Full VAS Cash Flow/911 Closing/Immutability, 3-Way Matching, Credit Limit Enforcement/Dunning, Multi-Currency FX, Fixed Assets, MRP/Manufacturing, HRM Payroll, Standard Costing, Controlling/Budgeting, Bank Auto-Reconcile & Consolidation.

---

## 1. Tổng quan Kiến trúc Hệ thống & Phân luồng Kép (Dual-Experience)

**ERP ELITE** là nền tảng bán lẻ & ERP đa cửa hàng đơn ngành (Single-Industry Multi-Store SaaS) phục vụ **8 ngành hàng tiêu chuẩn** trên **1 codebase duy nhất**, nhưng **cô lập dữ liệu tuyệt đối theo từng `OrganizationId`** từ tầng Database Engine (SQL Server Row-Level Security) → Backend Microservices → API Gateway → Frontend Origin (16 Ports).

Hệ thống tách rạch ròi **2 trải nghiệm độc lập**:
1. **8 Kênh Khách hàng Storefront (`:5001..:5008` — `/`, `/products`, `/products/:id`, `/cart`, `/checkout`, `/account`)**:
   - Giao diện TMĐT độc lập (`StorefrontLayout`), khóa cứng 1 cửa hàng & 1 ngành hàng duy nhất theo cổng (ẩn nút Quản trị, ẩn bộ chọn tổ chức, chặn truy cập `/admin/*`).
   - Tìm kiếm tiếng Việt không dấu + đồng bộ Meilisearch (`/api/products/sync-search`), bộ lọc thuộc tính động theo từng ngành, tồn kho từng chi nhánh, giỏ hàng Voucher Proration, thanh toán đa kênh (COD / VietQR / MoMo / Thẻ / Trả góp 0%), Customer Portal (Đơn hàng, Ví Điểm Liên Chuỗi, Bảo hành điện tử theo IMEI/Serial).
2. **8 Cổng Quản trị Backoffice (`:6001..:6008` — `/admin/login`, `/admin/*`)**:
   - Đăng nhập bắt buộc `AccountType = 'STAFF'`, kiểm soát chống đăng nhập chéo cửa hàng (`TenantAuthPolicy`) và ưu tiên tuyệt đối `org_id` từ JWT (`TenantContextMiddleware`).
   - Phân nhóm nghiệp vụ theo **4 Nhóm quyền** + **RBAC/PBAC 39 mã quyền** + **Explicit DENY** + **9 Data Scopes**:
     1. **Nhập hàng (`PURCHASE`)**: Nhà cung cấp, Đơn mua hàng (PO), Nhập kho (GRN ↔ PO Over-Receiving Guard ↔ Supplier AP).
     2. **Quản lý (`MANAGE`)**: Danh mục sản phẩm, Kho hàng, Tồn kho, Xuất kho, Giao hàng (DO), Điều chuyển 2 bước (`QtyInTransit`), Kiểm kê (`StockAdjustments`), Phân quyền RBAC, Cài đặt Tổ chức & Feature Flags.
     3. **Báo cáo (`REPORT`)**: Tổng quan ERP, Tổng quan kho, Báo cáo Doanh thu & **Exact COGS**, Báo cáo Tồn kho MWAC & FEFO, Kết ca ngày.
     4. **Bán hàng (`SALES`)**: POS tại quầy, Danh sách đơn hàng, Hóa đơn GTGT NĐ 123/TT 78, Trả hàng Restock & **Loyalty Clawback**, Khách hàng CRM, Điểm thưởng Liên chuỗi & Đối soát VND, Công nợ 2 chiều **AR (Khách hàng) & AP (Nhà cung cấp)**.

```mermaid
flowchart LR
    SF["8 Storefronts Đơn ngành (:5001..:5008)\n1 Build WEB/dist · Khóa Port · X-Organization-Id"] --> GW["API Gateway (:5100)\nRound-Robin LB · Failover · Rate Limit · /metrics"]
    AD["8 Admin Portals (:6001..:6008 — 4 Nhóm quyền)\nJWT org_id + account_type=STAFF"] --> GW
    GW --> ID["IdentityService (:5101)\nShop_IdentityDb (iam)\nRBAC/PBAC · Explicit Deny · Ecosystem SSO/ISOLATED"]
    GW --> CFG["SettingsService (:5106)\nShop_SettingsDb (cfg)\n5-Level Inheritance · Feature Flags"]
    GW --> CAT["ProductService V2 (:5102)\nShop_CatalogDb (cat + sec RLS)\nTenantContext · HybridCache · Meilisearch Sync"]
    GW --> INV["InventoryService (:5165)\nShop_InventoryDb (inv)\nAvgCost · StockTransfer · Stocktake · IMEI/Serial · FEFO · Catalog Sync"]
    GW --> ORD["OrderService V2 (:5103)\nShop_OrderDb (ord + msg)\nExact COGS · Invoices · Reports · RabbitMQ Outbox · Event Bridge"]
    GW --> PUR["PurchaseService (:5104)\nShop_PurchaseDb (pur)\nSuppliers · PO <-> GRN Guard · Supplier AP Debts"]
    GW --> CRM["CrmService (:5105)\nShop_CrmDb (crm + msg Inbox)\nInbox Consumers (OrderPaid/OrderReturned) · Loyalty Clawback · AR Debts"]
    ORD -- "Saga + Internal System JWT + Exact COGS" --> INV
    INV -- "PO Receipt Sync -> Auto AP Debt" --> PUR
    ORD -- "Outbox -> RabbitMQ + Event Bridge (Idempotent)" --> CRM
```

---

## 2. Ma trận 8 Cửa hàng Đơn ngành (16 Cổng) & Định danh Khách hàng Kép

- **`ECOSYSTEM_SSO` (`ECO-ELITE-GROUP` — `:5001/:5002/:5003`)**: Tài khoản thành viên liên kết dùng chung giữa 3 chuỗi công nghệ & điện máy, chia sẻ **Ví Điểm Liên Chuỗi (`crm.EcosystemLoyaltyWallets`)** và **Sổ cái Đối soát Bù trừ Công nợ VND (`crm.EcosystemLoyaltyLedger`)**, trong khi Giỏ hàng, Đơn hàng, Kho và Admin vẫn cô lập 100% theo `OrganizationId`.
- **`ISOLATED` (`:5004..:5008`)**: Tài khoản khách hàng và điểm thưởng cô lập hoàn toàn theo từng cửa hàng, từ chối đăng nhập chéo cửa hàng (tuân thủ NĐ 13/2023/NĐ-CP).

| Cửa hàng (`OrganizationCode`) | Ngành độc quyền | Storefront (KH) | Admin (STAFF) | Chế độ KH | Khởi tạo tài khoản thử nghiệm |
| :--- | :--- | :---: | :---: | :---: | :--- |
| **ELITE Mobile** (`STORE-MOBILE`) | `IND-MOBILE` | `:5001` | `:6001` | `ECOSYSTEM_SSO` | Cấu hình qua local seed / biến môi trường |
| **ELITE PC & Gear** (`STORE-PC`) | `IND-PC` | `:5002` | `:6002` | `ECOSYSTEM_SSO` | Cấu hình qua local seed / biến môi trường |
| **ELITE Điện Máy** (`STORE-APPLIANCE`) | `IND-APPLIANCE` | `:5003` | `:6003` | `ECOSYSTEM_SSO` | Cấu hình qua local seed / biến môi trường |
| **ELITE Fashion Studio** (`STORE-FASHION`) | `IND-FASHION` | `:5004` | `:6004` | `ISOLATED` | Cấu hình qua local seed / biến môi trường |
| **ELITE Shoes & Bags** (`STORE-FOOTWEAR`) | `IND-FOOTWEAR` | `:5005` | `:6005` | `ISOLATED` | Cấu hình qua local seed / biến môi trường |
| **ELITE Fine Jewelry** (`STORE-JEWELRY`) | `IND-JEWELRY` | `:5006` | `:6006` | `ISOLATED` | Cấu hình qua local seed / biến môi trường |
| **ELITE Beauty & Spa** (`STORE-BEAUTY`) | `IND-BEAUTY` | `:5007` | `:6007` | `ISOLATED` | Cấu hình qua local seed / biến môi trường |
| **ELITE Gourmet F&B** (`STORE-FNB`) | `IND-FNB` | `:5008` | `:6008` | `ISOLATED` | Cấu hình qua local seed / biến môi trường |

---

## 3. Cấu trúc Giải pháp Backend (`API/ERP_ELITE.sln` — 13 Projects, 11 Runtime Backend Services)

| STT | Project | Cổng | Database / Schema | Năng lực hoàn thiện đến `V18.0` (`IMPLEMENTED`) |
| :-: | :--- | :---: | :--- | :--- |
| 1 | `API/INFRASTRUCTURE/ERP.BuildingBlocks` | Lib | — | `AddErpSecurity()`, `AddErpObservability()` (OpenTelemetry W3C + Prometheus Histograms), `RabbitMqEventPublisher` (AMQP 6.8.1) + `AmqpEventBusConsumerBase`, `HybridCacheService` (Redis Pub/Sub L1 Invalidation), `IDistributedLockProvider` (Redis `SET NX PX` + Lua fencing), `RedisTenantRateLimiterMiddleware`, `ResilientHttpDelegatingHandler`, `HmacSignatureHelper`. |
| 2 | `API/API_GATEWAY/ApiGateway` | `5100` | Stateless | Round-Robin LB, Passive Health Failover, Distributed Per-Tenant Rate Limiter (`429` + `Retry-After`), OWASP Headers, chặn `/events` nội bộ, `/health` & `/metrics`. |
| 3 | `API/IDENTITY_SERVICE/.../IdentityService` | `5101` | `Shop_IdentityDb` (`iam`) | Dual Auth (`STAFF` vs `CUSTOMER`), RBAC/PBAC + Explicit Deny + 9 Data Scopes, `HrmShiftsAppService` (self-scoping + IP redaction), `IdentityOutboxWorker` (distributed lock). |
| 4 | `API/SETTINGS_SERVICE/SettingsService` | `5106` | `Shop_SettingsDb` (`cfg`) | Kế thừa 5 cấp, Feature Flags, Storefront Multi-Theme & Showcase Config (Draft/Publish/Rollback). |
| 5 | `API/PRODUCT_SERVICE/ProductService` | `5102` | `Shop_CatalogDb` (`cat`, `sec` RLS) | 100% SP + Fail-Closed RLS, tiếng Việt không dấu, BFS UoM, BOM F&B/Assembly, `ProductOutboxRelayWorker` (distributed lock). |
| 6 | `API/INVENTORY_SERVICE/InventoryService` | `5165` | `Shop_InventoryDb` (`inv`) | 100% SP + Fail-Closed RLS, Atomic Bulk Reserve (`reserve-bulk`), Reservation Lease Commit & `OrphanReservationSweeperWorker`, QuickStockIn Cost Layers (`SourceType='QUICK_IN'`), Explicit Lot Issue, Landed Cost Allocation, Purchase Return Issue, Blind Count & Handheld Offline Sync, RMA/Assembly, `InventoryOutboxRelayWorker`. |
| 7 | `API/ORDER_SERVICE/OrderService` | `5103` | `Shop_OrderDb` (`ord`, `msg`) | Order Saga State Machine (`OrderSagaStateMachine`), Bulk Reserve, POS Shifts & Cash Count, F&B Floor/KDS/QR Menu, E-Invoice NĐ 123 (`XmlDsigEInvoiceSigner`, `VietnamEInvoiceProviderClient`, Adjust/Cancel), Payment Gateways (VNPay/MoMo/VietQR) & 3PL Shipping (GHN/GHTK/VTP), `OrderExpirationWorker` & `OutboxRelayWorker` (fail-strict compensation + distributed lock). |
| 8 | `API/PURCHASE_SERVICE/PurchaseService` | `5104` | `Shop_PurchaseDb` (`pur`) | Suppliers, PO ↔ GRN Guard (`EnsurePoCanReceiveGoods` chặn GRN khi PO chưa duyệt), `PurchaseV17AppService` (Purchase Returns FIFO AP offset, Server-Side Landed Cost Pro-Rata). |
| 9 | `API/CRM_SERVICE/CrmService` | `5105` | `Shop_CrmDb` (`crm`, `msg`) | Customers, Ecosystem Loyalty & Clawback, AR Debts, `crm.CustomerAddresses` CRUD (`/api/customers/me/addresses` với Fail-Closed RLS), `msg.InboxMessages`. |
| 10 | `API/PLATFORM_SERVICE/PlatformService` | `5107` | `Shop_PlatformDb` (`ntf`, `fil`, `sub`, `wf`, `msg`) | Notifications, SHA-256 File Store, SaaS Subscriptions & Grace Lifecycle (`LicenseLifecycleHostedService` với distributed lock), Approval Workflows (`ApprovalWorkflowGatePolicy` enforce role claims). |
| 11 | `API/ACCOUNTING_SERVICE/AccountingService` | `5108` | `Shop_AccountingDb` (`acc`, `msg`) | VAS GL TT200, Period Lock (`50012`), Trial Balance, P&L, Balance Sheet, Cashbook, Auto GL Events (`OrderPaid`, `OrderReturned`, `PurchaseReturn`, `LandedCost`). |
| 12 | `API/PRINT_SERVICE/PrintService` | `5109` | `Shop_PrintDb` (`prt`) | Dynamic Print Designer, per-user & tenant print templates (A4 GTGT, K80 Bill, Shipping Label, KDS Ticket). |
| 13 | `API/TESTS/ERP.UnitTests` | Test | xUnit | Bộ unit/domain/security tests phủ V1–V18.0 (`0 Warning(s), 0 Error(s)`), phối hợp cùng `QA/tests/ERP.QA.PlatformTests` (18/18 PASS) & Root Vitest. |

---

## 4. Hướng dẫn Triển khai, Chạy hệ thống & Kiểm chứng

```powershell
# 1. Chạy đồng bộ 1 lệnh (Dừng cũ -> Chỉ chạy SQL thay đổi -> Build -> Bật 9 Services -> Health Check)
npm run deploy

# 2. Khởi chạy toàn bộ 8 Microservices + 16 cổng Web (Storefront :5001..:5008 & Admin :6001..:6008)
.\scripts\start-all-dev.ps1 -MultiPort

# 3. Kiểm chứng nhanh Release Build + 40 Unit Tests + WEB Lint/Build
dotnet build API\ERP_ELITE.sln -c Release --nologo
dotnet test API\TESTS\ERP.UnitTests\ERP.UnitTests.csproj -c Release --no-build --nologo
cd WEB; npm run lint; npm run build

# 4. Chạy toàn cụm bằng Docker Compose
docker compose up --build -d
```
