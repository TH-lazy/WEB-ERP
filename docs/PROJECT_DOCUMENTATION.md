# Tài Liệu Kỹ Thuật Tổng Hợp V2.1 — Dự Án ERP ELITE (Level 4 — V6.0 Enterprise SaaS Platform)

> **Phiên bản tài liệu**: `V2.1 (Level 4 / V6.0)` · **Cập nhật**: `2026-11-26`  
> **Kiến trúc**: Enterprise SaaS Microservices (**12 Projects `.NET 8` · 10 Runtime Services · 9 DBs SQL Server · 100% Stored Procedures / 0 Inline T-SQL** · SQL Server RLS · React 19 / Vite 8 + 16 Web Ports + Mobile Handheld PWA Offline-First · **Sổ cái Kế toán Kép GL TT200** · **Platform Hub: Notification / File SHA-256 / SaaS Subscription & Quota / Multi-Level Approval Workflow** · **46/46 xUnit Tests**)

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

## 3. Cấu trúc Giải pháp Backend (`API/ERP_ELITE.sln` — 10 Projects, 8 Runtime Services)

| STT | Project | Cổng | Database / Schema | Năng lực hoàn thiện đến V5.1 |
| :-: | :--- | :---: | :--- | :--- |
| 1 | `API/INFRASTRUCTURE/ERP.BuildingBlocks` | Lib | — | `AddErpSecurity()`, `DynamicPermissionPolicyProvider`, `PermissionAuthorizationHandler`, `TenantAuthPolicy`, `InternalServiceTokenHelper`, `TenantContextMiddleware`, `RabbitMqEventPublisher`, `ResilientHttpDelegatingHandler` + `CircuitBreakerState`, `ServiceMetricsMiddleware` (`/metrics`), `HmacSignatureHelper`, `VietnameseTextNormalizer`. |
| 2 | `API/API_GATEWAY/ApiGateway` | `5100` | Stateless | **Round-Robin Load Balancer** đa node, **Passive Health Failover (20s)**, **Sliding Window Rate Limiter**, Multi-Port CORS (`localhost:*`), Prometheus `/metrics`. |
| 3 | `API/IDENTITY_SERVICE/.../IdentityService` | `5101` | `Shop_IdentityDb` (`iam`) | Dual Auth (`STAFF` vs `CUSTOMER`), `TenantAuthPolicy` (`ECOSYSTEM_SSO` vs `ISOLATED`), RBAC + PBAC (39 mã quyền), Explicit Deny, 9 Data Scopes, `PermissionVersion`, Audit Logs. |
| 4 | `API/SETTINGS_SERVICE/SettingsService` | `5106` | `Shop_SettingsDb` (`cfg`) | Kế thừa cấu hình 5 cấp **User > Branch > Tenant > System > Default**, khóa ghi đè bảo mật (`IsUserOverridable = 0`), 8 Feature Flags theo Organization, lịch sử & version. |
| 5 | `API/PRODUCT_SERVICE/ProductService` | `5102` | `Shop_CatalogDb` (`cat`, `sec` RLS) | **18 SP** lọc `@OrganizationId` & `@IndustryCode`, tìm kiếm tiếng Việt không dấu, BFS quy đổi UoM 2 chiều, HybridCache, `POST /api/products/sync-search` (Meilisearch), **SQL Server RLS (`sec.TenantSecurityPolicy`)**, `/metrics`. |
| 6 | `API/INVENTORY_SERVICE/InventoryService` | `5165` | `Shop_InventoryDb` (`inv`) | 100% SP + Data Scope `WAREHOUSE`, Atomic `Reserve`/`Release`/`Issue`, **`GET /avg-cost`** (Exact COGS), **`POST /catalog-sync`**, Nhập PO + MWAC + đồng bộ ngược `PurchaseService`, Chuyển kho 2 bước (`QtyInTransit`), Kiểm kê (`StockAdjustments`), Return Restock (`SELLABLE`/`DAMAGED`), IMEI/Serial, FEFO Auto-Lot, Báo cáo Định giá tồn kho, `/metrics`. |
| 7 | `API/ORDER_SERVICE/OrderService` | `5103` | `Shop_OrderDb` (`ord`, `msg`) | 12 bảng + TVP, `ShipAsync` chụp **`UnitCostSnapshot` (Exact COGS)** + Compensating Rollback, `Return` tự Restock + Enqueue **`OrderReturned`**, Strict HMAC Webhook + Enqueue **`OrderPaid`**, Hóa đơn GTGT, DO, Báo cáo **Exact COGS** & Kết ca ngày, `OrderExpirationWorker` (Internal JWT) + `OutboxRelayWorker` (RabbitMQ + CRM Event Bridge), `/metrics`. |
| 8 | `API/PURCHASE_SERVICE/PurchaseService` | `5104` | `Shop_PurchaseDb` (`pur`) | Nhà cung cấp (`/api/suppliers`), Đơn mua hàng PO (`/api/purchaseorders`), khép kín **`PO ↔ GRN` (`record-receipt`)** chặn Over-Receiving & **tự động ghi nhận Công nợ Phải trả NCC (`pur.SupplierDebts`)**, API `GET/POST /api/suppliers/debts`. |
| 9 | `API/CRM_SERVICE/CrmService` | `5105` | `Shop_CrmDb` (`crm`, `msg`) | Khách hàng phân trang, Ví điểm Liên chuỗi (`UPDLOCK, HOLDLOCK`) + Đối soát Bù trừ VND, Công nợ AR, **`CrmEventsController` (`msg.InboxMessages` Idempotency)** tự xử lý `OrderPaid` (tích điểm + mở nợ AR) và `OrderReturned` (**Loyalty Clawback**). |
| 10 | `API/PLATFORM_SERVICE/PlatformService` | `5107` | `Shop_PlatformDb` (`ntf`, `fil`, `sub`, `wf`, `msg`) | **Platform SaaS Hub (4 Schema độc lập)**: Trung tâm Thông báo Idempotent + Chuông Header, Kho File & Chứng từ (Whitelist MIME + SHA-256 + tự cộng Quota), Gói thuê bao SaaS (`STARTER`/`GROWTH`/`ENTERPRISE`) & Hạn mức tài nguyên, Động cơ Phê duyệt Đa cấp (PO/Kiểm kê/Hoàn tiền khóa `UPDLOCK`). |
| 11 | `API/ACCOUNTING_SERVICE/AccountingService` | `5108` | `Shop_AccountingDb` (`acc`, `msg`) | **Sổ cái Kế toán Kép (General Ledger TT200/TT133)**: 12 Tài khoản cốt lõi, ép bất biến `SUM(Debit) = SUM(Credit)` ở 3 tầng (Service/SP/CHECK), tự động hạch toán Idempotent từ `OrderPaid`/`OrderReturned`, Bảng Cân đối Phát sinh (Trial Balance) & Báo cáo Lãi lỗ (P&L). |
| 12 | `API/TESTS/ERP.UnitTests` | Test | xUnit | **46/46 Test Cases Pass**: Toàn bộ thuật toán lõi V1–V5 + **Level 4 (Double-Entry GL Balance, P&L Net Profit, File Security Validator, Multi-Level Workflow, SaaS Quota Guard & Offline Handheld Queue Dedup)**. |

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
