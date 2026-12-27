# ERP ELITE — Hồ Sơ Toàn Cảnh & Phân Tích Chuyên Sâu Hệ Thống

> **Document ID**: `ERP-SAD-001` · **Phiên bản**: `18.0.0 (V18.0 Enterprise Ready — Phase 1 & Phase 2 Complete)` · **Trạng thái**: `Review`  
> **Tác giả**: `DEV-01` · **Người duyệt**: `Project Owner` · **Ngày đồng bộ**: `2026-12-16`  
> **Phương pháp biên soạn**: Đối chiếu trực tiếp từ mã nguồn thực tế (`SQL/`, `API/`, `WEB/`, `QA/`, `infra/`, `scripts/`, `deploy.manifest.json`, `.github/workflows/ci.yml`), phân tách rõ `IMPLEMENTED` và `NOT_IMPLEMENTED` theo chuẩn Mục 12.3 ERP ELITE. Zero Secrets.

---

## 1. Bản Chất & Định Vị Của Dự Án

**ERP ELITE** không phải một ứng dụng bán hàng đơn lẻ (monolith POS), mà là một **nền tảng Thương mại Điện tử & Quản trị Nguồn lực Doanh nghiệp Đa tổ chức (Multi-Tenant Omnichannel Retail ERP & SaaS Platform)** được thiết kế theo kiến trúc **Microservices thuần túy (Database-per-Service)**.

Điểm đặc biệt nhất tạo nên bản sắc của hệ thống là mô hình kinh doanh **Multi-Store Single-Industry kết hợp Hệ sinh thái (Ecosystem)**:
- **Cô lập theo từng chuỗi/ngành hàng**: Một codebase duy nhất vận hành đồng thời **8 thương hiệu cửa hàng chuyên biệt theo ngành** (`Điện thoại`, `PC & Gear`, `Điện máy`, `Thời trang`, `Giày & Túi`, `Trang sức`, `Mỹ phẩm & Spa`, `F&B`), mỗi cửa hàng có **Storefront mua sắm riêng** (`:5001–:5008`) và **Cổng quản trị Backoffice riêng** (`:6001–:6008`), dữ liệu cô lập hoàn toàn theo `OrganizationId`.
- **Liên kết thông minh ở tầng Hệ sinh thái**: 3 chuỗi công nghệ (`STORE-MOBILE`, `STORE-PC`, `STORE-APPLIANCE`) hoạt động theo chế độ **`ECOSYSTEM_SSO`** — khách hàng VIP dùng chung một tài khoản và **một Ví điểm thưởng liên chuỗi**, tích điểm ở cửa hàng này và tiêu điểm ở cửa hàng khác, kèm sổ cái bù trừ công nợ điểm (Inter-store Settlement) bằng VND. 5 chuỗi còn lại chạy chế độ **`ISOLATED`** tách biệt tuyệt đối.
- **Khép kín chuỗi giá trị từ Khách hàng → Kho → Mua hàng → Kế toán Kép**: Một đơn hàng không dừng lại ở việc lưu bảng `Orders`, mà tự động điều phối giữ/xuất tồn kho (chống bán âm), chụp giá vốn thực tế (`Exact COGS`), tích/thu hồi điểm thưởng (`Loyalty Clawback`), mở công nợ phải thu/phải trả (`AR/AP`), gửi thông báo và tự động sinh bút toán sổ cái kép chuẩn Thông tư 200 (`Double-Entry GL`).

---

## 2. Bức Tranh Hệ Thống Qua Số Liệu Đo Đếm Thực Tế

Mọi con số dưới đây được thống kê trực tiếp từ mã nguồn đang tồn tại trong workspace `<repo-root>`:

| Thành phần | Chỉ số thực tế hiện hành (`V18.0` — `IMPLEMENTED`) | Ý nghĩa kỹ thuật |
| :--- | :--- | :--- |
| **Solution Backend (`API/`)** | **13 `.csproj`** (`11` dịch vụ chạy thực gồm `ApiGateway` + `10` Microservices + `1` BuildingBlocks + `1` `ERP.UnitTests`) | Biên dịch Release đạt **`0 Warning(s), 0 Error(s)`** |
| **Dịch vụ Runtime (`deploy.manifest.json`)** | **11 Backend Services** (`:5100..:5109`, `:5165`) + **1 FrontendWeb** (`:5173`) | Bổ sung đầy đủ `PrintService (:5109 / Shop_PrintDb)` & Dynamic Print Designer |
| **Background Workers & Scale Safety** | **7 Background Workers** đều bọc `IDistributedLockProvider` (Redis `SET NX PX` + Lua fencing) | `OrderExpirationWorker`, `OutboxRelayWorker`, `InventoryOutboxRelayWorker`, `OrphanReservationSweeperWorker`, `IdentityOutboxWorker`, `ProductOutboxRelayWorker`, `LicenseLifecycleHostedService` |
| **Messaging, Cache & Observability** | **RabbitMQ AMQP 6.8.1** + `HybridCacheService` Redis Pub/Sub (`erp:cache:invalidate`) + `RedisTenantRateLimiterMiddleware` + **OpenTelemetry W3C & Prometheus Histograms** | Xóa cache L1 đa replica, quota RPM riêng từng tenant, truy vết `traceparent` + SLO Alerts (`infra/observability/prometheus-alerts.yml`) |
| **Cơ sở dữ liệu (`SQL/`)** | **10 SQL Server Runtime Databases** + **`Shop_QaDb`** · **68 SQL scripts** đăng ký trong `deploy.manifest.json` | **0 câu Inline T-SQL** trên toàn bộ `API/**/*.cs` (Gate 4 CI), Fail-Closed SQL RLS (`FILTER` + `BLOCK`) |
| **Tích hợp Việt Nam (`V18.0`)** | **HĐĐT NĐ 123** (`XmlDsigEInvoiceSigner` + `VietnamEInvoiceProviderClient` + Adjust/Cancel) · **VNPay / MoMo / VietQR** · **3PL GHN / GHTK / VTP** | Chữ ký số XMLDSig RSA-SHA256, đối soát webhook idempotent (sandbox adapter `IMPLEMENTED`; chứng thư/credential live của từng doanh nghiệp cấu hình qua env/User Secrets) |
| **Hạ tầng Ops & QA (`QA/`, `infra/`)** | **K8s Manifests 11 Backend + Frontend + TLS** (`infra/k8s/erp-elite-cluster.yaml`), Edition-aware `scripts/backup-sql-pitr.ps1`, **`infra/docker-compose.qa.yml`**, **7/7 `Shop_QaDb` SP Adapter** | Đóng `DEF-V17-015`; `ERP.QA.PlatformTests` **18/18 PASS**; `ERP.UnitTests` + Vitest + 7-Gate `verify-project.ps1` |

---

## 3. Kiến Trúc Tổng Thể & Bản Đồ Dịch Vụ

### 3.1. Sơ đồ Kiến trúc Runtime

```mermaid
flowchart TB
    subgraph Clients["Tầng Ứng Dụng (1 Build React 19 + Vite 8)"]
        SF["8 Storefronts (:5001–:5008)\nMua sắm · Giỏ · Checkout · Bảo hành"]
        AD["8 Admin Portals (:6001–:6008)\n4 Nhóm quyền: PURCHASE · MANAGE · REPORT · SALES"]
        PWA["Handheld PWA (/admin/handheld)\nQuét Barcode/IMEI · Offline Queue (sw.js)"]
        HUB["Dev Hub (:5173)\nMôi trường phát triển hợp nhất"]
    end

    GW["ApiGateway (:5100)\nRound-Robin LB · Passive Failover (20s) · Rate Limit\nOWASP Headers · Chặn /events nội bộ · Giới hạn Body 15MB"]

    SF --> GW
    AD --> GW
    PWA --> GW
    HUB --> GW

    subgraph Platform["Nhóm Platform Services"]
        ID["IdentityService (:5101)\nShop_IdentityDb (iam)"]
        CFG["SettingsService (:5106)\nShop_SettingsDb (cfg)"]
        PLT["PlatformService (:5107)\nShop_PlatformDb (ntf, fil, sub, wf)"]
    end

    subgraph Business["Nhóm Business Services"]
        PRD["ProductService (:5102)\nShop_CatalogDb (cat, sec RLS)"]
        INV["InventoryService (:5165)\nShop_InventoryDb (inv)"]
        ORD["OrderService (:5103)\nShop_OrderDb (ord, msg)"]
        PUR["PurchaseService (:5104)\nShop_PurchaseDb (pur)"]
        CRM["CrmService (:5105)\nShop_CrmDb (crm, msg)"]
        ACC["AccountingService (:5108)\nShop_AccountingDb (acc, msg)"]
    end

    subgraph Infra["Hạ Tầng Hỗ Trợ (Docker Compose)"]
        SQL[("SQL Server 2022\n9 Databases · 100% SP")]
        RED[("Redis 7\nHybridCache & Revoked SID")]
        RMQ[("RabbitMQ\nEvent Bus (Topic)")]
        MEI[("Meilisearch\nFull-Text Search")]
    end

    GW --> ID & CFG & PLT & PRD & INV & ORD & PUR & CRM & ACC
    ORD -- "Saga HTTP (Reserve/Issue/Release/AvgCost)" --> INV
    ORD -- "OutboxRelayWorker (OrderPaid / OrderReturned)" --> RMQ
    ORD -. "Internal Event Bridge (erp.internal JWT)" .-> CRM & ACC & PLT
    PRD -. "Catalog Sync / Search Sync" .-> MEI
    ID & CFG & PRD --> RED
    ID & CFG & PLT & PRD & INV & ORD & PUR & CRM & ACC --> SQL
```

### 3.2. Danh Mục Chi Tiết 10 Runtime Services & 9 Cơ Sở Dữ Liệu

| Dịch vụ | Cổng | Database / Schema | Số Endpoints | Trách nhiệm nghiệp vụ chính |
| :--- | :---: | :--- | :---: | :--- |
| **`ApiGateway`** | `5100` | *(Không có DB)* | Proxy + `/health` | Cửa ngõ duy nhất: Load Balancing Round-Robin, Passive Failover, Rate Limit (`180/phút` chung, `20/phút` `/login`), Correlation-Id, OWASP Headers, chặn route `/events` công cộng, giới hạn body `15 MB`. |
| **`IdentityService`** | `5101` | `Shop_IdentityDb` (`iam`, `msg`) | **37** (`Auth`: 18, `Admin`: 19) | Xác thực JWT (HS256/RS256 + JWKS), Refresh Token Rotation chống Reuse Attack, TOTP MFA + Recovery Codes, Quản lý Session & Thu hồi tức thời, RBAC/PBAC (48 quyền), Explicit Deny, `UserRoleScopes`, Multi-Organization & Ecosystem SSO, Audit Log bất biến. |
| **`ProductService`** | `5102` | `Shop_CatalogDb` (`cat`, `sec`) | **21** (`Products`: 13, `Categories`: 4, `Brands`: 2, `Units`: 2) | Quản lý Sản phẩm, Biến thể (SKU/Barcode), Lịch sử giá append-only, Quy đổi Đơn vị tính đa cấp (BFS), Tìm kiếm tiếng Việt không dấu Multi-Token, Đồng bộ Meilisearch, Field-Level Cost Redaction, SQL Server RLS (`sec.TenantSecurityPolicy`). |
| **`InventoryService`** | `5165` | `Shop_InventoryDb` (`inv`, `msg`) | **26** | Tồn kho đa kho (`OnHand`, `Reserved`, `Available`, `InTransit`), Giữ chỗ/Nhả/Xuất nguyên tử (`UPDLOCK, HOLDLOCK`), Nhập kho TVP tính giá vốn bình quân gia quyền (**MWAC**), Chuyển kho 2 bước, Kiểm kê/Điều chỉnh, Quản lý Lô & Hạn dùng (**FEFO**), Quản lý **IMEI/Serial & Bảo hành điện tử**. |
| **`OrderService`** | `5103` | `Shop_OrderDb` (`ord`, `msg`) | **15** (`Orders`: 12, `Payments`: 3) | Đơn hàng V2 (State Machine + Voucher Proration + Optimistic Lock `RowVersion`), Saga đặt/hủy/giao hàng (tự hoàn tác tồn kho khi lỗi giữa chừng), Split Shipment, Partial Line Return & Restock, Chụp giá vốn thật (`UnitCostSnapshot`), Hóa đơn GTGT, Thanh toán Split/Webhook HMAC+Timestamp, Hoàn tiền nhiều đợt, `OrderExpirationWorker` & `OutboxRelayWorker`. |
| **`PurchaseService`** | `5104` | `Shop_PurchaseDb` (`pur`) | **13** | Quản lý Nhà cung cấp, Đơn đặt hàng (PO), Khép kín PO ↔ GRN (chặn Over-Receiving, tự cập nhật `ReceivedQty`/`PoStatus`), Tự động sinh & thanh toán **Công nợ Phải trả NCC (Supplier AP)**. |
| **`CrmService`** | `5105` | `Shop_CrmDb` (`crm`, `msg`) | **14** (`Customers`: 9, `Loyalty`: 3, `Events`: 2) | Hồ sơ khách hàng 360°, Phân hạng thành viên, Công nợ Phải thu khách hàng (AR), **Ví điểm thưởng Hệ sinh thái** + Bảng đối soát bù trừ điểm liên chuỗi, Inbox Consumer Idempotent xử lý `OrderPaid` & `OrderReturned` (**Loyalty Clawback**). |
| **`SettingsService`** | `5106` | `Shop_SettingsDb` (`cfg`) | **13** | Cấu hình phân cấp kế thừa **User > Branch > Tenant > System > Default**, khóa ghi đè chính sách bảo mật (`IsUserOverridable = 0`), Quản trị 8 Feature Flags theo từng cửa hàng, Lưu lịch sử phiên bản thay đổi. |
| **`PlatformService`** | `5107` | `Shop_PlatformDb` (`ntf`, `fil`, `sub`, `wf`, `msg`) | **15** | **4 phân hệ nền tảng SaaS**: Trung tâm Thông báo Idempotent (`ntf`), Kho lưu trữ File kiểm tra SHA-256 & định dạng an toàn (`fil`), Quản trị Gói thuê bao & Quota SaaS (`STARTER`/`GROWTH`/`ENTERPRISE` — `sub`), Động cơ Phê duyệt Đa cấp (`PO_HIGH_VALUE`, `STOCK_ADJUST`, `REFUND_LARGE` — `wf`). |
| **`AccountingService`** | `5108` | `Shop_AccountingDb` (`acc`, `msg`) | **7** | Kế toán tổng hợp chuẩn **Thông tư 200/TT133**: 12 tài khoản kế toán, Sổ cái Bút toán Kép (TVP ép `SUM(Debit) = SUM(Credit)`), Tự động hạch toán Idempotent từ `OrderPaid`/`OrderReturned`, Bảng Cân đối Phát sinh (Trial Balance) & Báo cáo Lãi/Lỗ (**P&L**). |

> **Tổng cộng**: **161 REST endpoints nghiệp vụ** (chưa tính các endpoint vận hành `/health`, `/metrics`, `/.well-known/jwks.json`).

---

## 4. Các Luồng Nghiệp Vụ Khép Kín Trọng Tâm

### 4.1. Luồng Order-to-Cash, Exact COGS, Loyalty & Hạch toán Tự động (GL TT200)

```mermaid
sequenceDiagram
    autonumber
    actor Customer as Khách hàng / POS
    participant GW as ApiGateway (:5100)
    participant ORD as OrderService (:5103)
    participant INV as InventoryService (:5165)
    participant RELAY as OutboxRelayWorker
    participant CRM as CrmService (:5105)
    participant ACC as AccountingService (:5108)
    participant PLT as PlatformService (:5107)

    Customer->>GW: POST /api/orders (IdempotencyKey)
    GW->>ORD: Forward + JWT + Correlation-Id
    ORD->>INV: POST /reserve (Atomic UPDLOCK, HOLDLOCK)
    alt Hết hàng hoặc lỗi giữ chỗ
        ORD->>INV: POST /release (Compensating Saga)
        ORD-->>Customer: 400 BusinessException (0 Oversell)
    else Giữ chỗ thành công
        ORD-->>Customer: 200 Order Created (PENDING_PAYMENT)
    end

    Customer->>GW: POST /api/payments (hoặc IPN Webhook HMAC + Timestamp)
    GW->>ORD: RecordPaymentAsync / HandleWebhookAsync
    ORD->>ORD: Lưu Payment + Enqueue OrderPaid (OrgId, CustomerRef, Tax, Exact COGS)

    ORD->>INV: POST /issue + GET /avg-cost (khi xuất giao hàng)
    INV-->>ORD: Xuất kho & trả về giá vốn MWAC thực tế
    ORD->>ORD: Lưu UnitCostSnapshot vào SalesOrderLines

    RELAY->>CRM: POST /api/events/order-paid (Internal JWT erp.internal)
    CRM->>CRM: Inbox Idempotent -> Cộng điểm Ví Liên chuỗi / Mở nợ AR
    RELAY->>ACC: POST /api/accounting/events/order-paid
    ACC->>ACC: Tự định khoản Kép: Nợ 111/112/131 · Có 511/3331 & Nợ 632 · Có 156
    RELAY->>PLT: POST /api/platform/events/order-paid
    PLT->>PLT: Tạo thông báo đẩy lên Chuông Admin Header
```

### 4.2. Luồng Trả hàng, Hoàn tiền & Thu hồi Điểm (Return → Restock → Clawback)
1. Nhân viên tạo phiếu trả hàng 1 phần (`POST /api/orders/{id}/returns`) — SQL chặn trả vượt quá số lượng đã giao (`Error 50004`).
2. `OrderService` tự động hoàn nhập kho vào `InventoryService` theo trạng thái hàng (`SELLABLE` về tồn bán được, `DAMAGED` về kho lỗi).
3. Sự kiện `OrderReturned` được đưa vào `msg.OutboxMessages` → `OutboxRelayWorker` đẩy sang:
   - `CrmService`: chạy `crm.usp_Event_HandleOrderReturned` tự động **thu hồi điểm đã tặng (Loyalty Clawback)** tương ứng số tiền trả.
   - `AccountingService`: tự sinh bút toán đảo doanh thu/thuế và hoàn nhập giá vốn.
4. Khi hoàn tiền (`POST /api/payments/{id}/refunds`), SQL kiểm soát tổng hoàn nhiều đợt không vượt quá số tiền đã thu (`Error 50005`).

### 4.3. Luồng Procure-to-Pay (PO → Phê duyệt Đa cấp → GRN → MWAC → Supplier AP)
1. Bộ phận mua hàng tạo PO tại `PurchaseService` (`POST /api/purchaseorders`). Nếu giá trị PO vượt ngưỡng cấu hình, kích hoạt luồng **Workflow Phê duyệt 2 cấp** tại `PlatformService` (`PO_HIGH_VALUE`).
2. Khi hàng về kho, thủ kho lập Phiếu nhập kho (`POST /api/InventoryBalance/receipt-po` dùng TVP `inv.tt_ReceiptLine`):
   - `InventoryService` cộng tồn, ghi thẻ kho và tính lại ngay **Giá vốn bình quân gia quyền di động (MWAC)**.
   - `PurchaseService` gọi `pur.usp_PurchaseOrder_RecordReceipt` chặn nhập dư quá số lượng đặt (Over-Receiving), tự chuyển trạng thái `PARTIAL_RECEIVED` / `COMPLETED`, đồng thời **tự động tạo hoặc cộng dồn Công nợ Phải trả NCC** vào `pur.SupplierDebts`.
3. Kế toán thanh toán công nợ NCC trên tab **Công nợ Phải trả (AP)** trong `DebtManagement.jsx`.

---

## 5. Thiết Kế Dữ Liệu & 8 Giải Thuật Kỹ Thuật Cốt Lõi

### 5.1. Triết lý "Zero Inline T-SQL — 100% Stored Procedures"
Toàn bộ hệ thống tuân thủ nghiêm ngặt quy chuẩn kỹ thuật kiến trúc dữ liệu (được cổng kiểm chứng tự động kiểm soát):
- **0 câu lệnh SQL nội tuyến** trong toàn bộ 92 file C#; mọi Repository chỉ gọi Dapper qua `CommandType.StoredProcedure` + `DynamicParameters` / TVP (`AsTableValuedParameter`).
- **Chuẩn hóa mã lỗi SQL `50001..50099`**: `50001` → HTTP `404 NotFound`, `50002/50004/50005` → HTTP `400 BusinessException`, `50003/50009` → HTTP `409/400 Conflict` (xung đột trạng thái hoặc Optimistic Lock `RowVersion`).
- **Multi-ResultSet Optimization**: Các màn hình chi tiết (như Chi tiết Đơn hàng 6 bảng con hay Chi tiết Sản phẩm 3 bảng con) được trả về trong **1 lần gọi SP duy nhất** qua `QueryMultipleAsync`, giảm tối đa network roundtrip.
- **Không Foreign Key xuyên Database**: Tách rời hoàn toàn 9 DB; lưu `VariantRef`, `ProductRef`, `WarehouseRef` kèm snapshot cục bộ (`CatalogVariantSnapshots`, `UnitCostSnapshot`) để mỗi service sống độc lập.

### 5.2. 8 Giải Thuật & Cơ Chế Đáng Chú Ý Trong Mã Nguồn

| # | Giải thuật / Cơ chế | Vị trí triển khai | Bài toán giải quyết |
| :-: | :--- | :--- | :--- |
| **1** | **BFS Quy đổi Đơn vị tính 2 chiều** | `ProductCatalogService` | Quy đổi linh hoạt đa cấp (VD: `1 Thùng = 15 Vỉ = 180 Viên`) theo cả chiều xuôi và chiều ngược mà không tạo vòng lặp vô hạn. |
| **2** | **MWAC (Moving Weighted Average Cost)** | `06_InventoryReceipt_Procedures.sql` | Tự tính lại giá vốn bình quân gia quyền tức thời ngay trong transaction nhập kho; dùng làm nguồn cho `Exact COGS` khi xuất bán. |
| **3** | **Atomic Reserve (`UPDLOCK, HOLDLOCK`)** | `InventoryDb_01_Tables.sql` | Chống race condition & bán âm (Overselling) khi hàng chục giao dịch cùng đặt mua 1 SKU còn ít tồn. |
| **4** | **FEFO & IMEI/Serial Tracking** | `04_V4_Workflows_Serial_Fefo_Reports.sql` | Tự động phân bổ lô hàng có hạn sử dụng gần nhất (Ngành Dược/F&B) và theo dõi từng số IMEI + ngày hết hạn bảo hành điện tử (Ngành Mobile/PC). |
| **5** | **Voucher Proration Algorithm** | `OrderDomainRules.cs` | Phân bổ số tiền giảm giá toàn đơn về từng dòng hàng theo tỷ trọng và dồn phần dư làm tròn vào dòng cuối — bảo đảm không lệch 1 đồng khi trả hàng từng phần. |
| **6** | **Vietnamese Diacritic-Insensitive Multi-Token Search** | `SQL/Indexing/index.sql` | Chuẩn hóa cột `SearchNormalized` qua `cat.fn_NormalizeVietnamese`, tìm chính xác mọi tổ hợp từ không dấu (VD: `"sua vinamilk"`, `"gao 5kg"`). |
| **7** | **Outbox / Inbox + Saga Compensation** | `OrderBackgroundWorkers.cs`, `CrmEventsController`, `AccountingController` | Đảm bảo gửi nhận sự kiện liên dịch vụ ít nhất 1 lần (At-least-once) nhưng xử lý đúng 1 lần (Exactly-once effect) nhờ bảng `msg.InboxMessages`; tự nhả kho khi đơn quá hạn (`OrderExpirationWorker`) hoặc xuất kho lỗi giữa chừng (`CompensateIssuedLinesAsync`). |
| **8** | **Double-Entry GL Guard + Resilience** | `07_V6_AccountingDb_Level4.sql`, `ResilientHttpDelegatingHandler.cs`, `ApiGateway` | Ép cứng `SUM(Debit) = SUM(Credit)` ở tầng SQL TVP; HTTP nội bộ có Exponential Backoff Retry + Circuit Breaker; Gateway có Round-Robin + Passive Health Failover 20s. |

---

## 6. Kiến Trúc Bảo Mật Đa Lớp (Defense-in-Depth · V6.1 + V6.2)

Dự án đã trải qua **2 đợt kiểm toán bảo mật chuyên sâu** (`IdentityService` V6.1 và toàn bộ 9 service + Gateway + Frontend V6.2), hình thành 4 lớp phòng vệ khép kín:

1. **Lớp Biên (`ApiGateway :5100`)**:
   - Rate Limiting Sliding Window (`180 req/phút` toàn cục, `20 req/phút` riêng cho `/api/auth/login`).
   - Bộ **OWASP Security Headers** (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`).
   - Chặn tuyệt đối truy cập từ Internet vào các route sự kiện nội bộ (`/api/events*`, `*/events/*` → `HTTP 403 ERR_INTERNAL_ROUTE_BLOCKED`).
   - Giới hạn kích thước body tối đa **15 MB** (`HTTP 413`) trước khi buffer cho cơ chế failover, chống tấn công OOM DoS.
2. **Lớp Định danh & Phiên (`IdentityService` + `WEB/apiClient.js`)**:
   - Mật khẩu băm **PBKDF2** (đã xóa bỏ hoàn toàn nhánh plaintext fallback ở mọi môi trường).
   - Access Token ngắn hạn (**15 phút**), hỗ trợ ký **HS256 / RS256** và công bố khóa công khai chuẩn `/.well-known/jwks.json`.
   - **Refresh Token Rotation + Reuse Attack Detection (`50008`)** kết hợp tự động xoay vòng token khi gặp `HTTP 401` trên `apiClient.js`.
   - **TOTP MFA (RFC 6238)** + 10 mã dự phòng (`UserRecoveryCodes`), **Instant Session Revocation** qua khóa cache `iam:revoked_sid:{sid}` và màn hình tự quản trị bảo mật `SecurityCenterPage.jsx`.
   - Token giao tiếp giữa các dịch vụ (`InternalServiceTokenHelper`) tách riêng audience `erp.internal` theo nguyên tắc đặc quyền tối thiểu (Least Privilege).
3. **Lớp Phân quyền Chi tiết (RBAC + PBAC + Field-Level + Anti-Abuse)**:
   - **48 mã quyền chuẩn** `{module}.{resource}.{action}` theo cơ chế **Default Deny** và **Explicit Deny > Allow**.
   - Bảng `iam.UserRoleScopes` gắn quyền với phạm vi chi nhánh/kho theo từng lần gán vai trò — triệt tiêu lỗi trộn phạm vi chéo (nhân viên là Sales ở Chi nhánh A + Kế toán ở Chi nhánh B không thể tạo đơn ở Chi nhánh B).
   - **Privilege Ceiling**: Chặn quản trị viên tự nâng quyền, cấp quyền vượt tập quyền mình đang giữ, hoặc tự khóa tài khoản `SYS_ADMIN` cuối cùng.
   - **Field-Level Security**: `ProductsController` tự động lược bỏ `CostPrice`, `AvgCost`, `UnitCost` nếu người gọi không có quyền `product.products.view_cost`; `InventoryBalanceController` khóa `GET /avg-cost` khỏi `CUSTOMER` và chặn dump danh sách IMEI trên `GET /serials`.
   - **Chống gian lận tài chính**: `LoyaltyController` chặn tuyệt đối khách hàng tự cộng điểm (`PointsDelta >= 0`) hoặc đọc/tiêu ví của khách hàng khác (`Horizontal IDOR`); `PaymentsController` xác thực **HMAC-SHA256** (so sánh hằng thời gian `FixedTimeEquals`) kết hợp **Replay Protection Timestamp Window (±5 phút)**.
4. **Lớp Dữ liệu & Cô lập Đa Tổ chức (Multi-Tenant Isolation)**:
   - Luôn ưu tiên tuyệt đối `org_id` trong JWT hơn tham số query/header cho mọi luồng quản trị (`STAFF`).
   - Kiểm tra **Object-Level Ownership** trước khi thao tác trên Đơn hàng (`GetById`, `Cancel`, `Ship`, `CreateReturn`, `IssueInvoice`) và Đơn mua hàng (`PurchaseOrdersController`).
   - **Fail-Closed Warehouse Scope**: Nhân viên kho không được gán danh sách kho sẽ bị chặn thay vì mặc định xem tất cả.
   - **SQL Server Row-Level Security** (`sec.TenantSecurityPolicy`) đang hoạt động trên `Shop_CatalogDb.cat.Products`.
   - Trigger bất biến `TR_IAM_AuthAuditLogs_Immutable` ngăn sửa/xóa nhật ký kiểm toán xác thực; **0 mật khẩu SA hardcode** trong cấu hình ứng dụng.

---

## 7. Kiến Trúc Frontend Dual-Experience, 16 Cổng & Handheld PWA

Thay vì phải tách làm nhiều repo Frontend rời rạc, `WEB/` áp dụng thiết kế **Single-Build Multi-Portal SPA**:
- **Cơ chế khóa ngữ cảnh theo cổng (`resolveRuntimePortContext` + `scripts/multi-port-web-server.mjs`)**: Một bản build `WEB/dist` duy nhất được phục vụ đồng thời trên **16 cổng** tốn gần như 0 RAM dư thừa:
  - `:5001–:5008`: Chỉ cho phép giao diện **Storefront Khách hàng** (khóa cứng cửa hàng & ngành tương ứng, tự redirect mọi đường dẫn `/admin/*` về `/`, ẩn bộ chuyển cửa hàng).
  - `:6001–:6008`: Chỉ cho phép giao diện **Admin Backoffice** của đúng cửa hàng đó (chặn truy cập Storefront).
  - `:5173`: Chế độ **Dev Hub** chạy song song cả hai để lập trình viên kiểm thử nhanh.
- **Phân nhóm Backoffice rõ ràng theo 4 vai trò vận hành**:
  1. **`PURCHASE` (Nhập hàng)**: Nhà cung cấp, Đơn đặt hàng (PO), Phiếu nhập kho (GRN).
  2. **`MANAGE` (Quản lý & Vận hành)**: Sản phẩm, Kho, Tồn kho, Xuất kho, Giao hàng, Chuyển kho, Kiểm kê, Người dùng, Phân quyền, Thiết lập, Nhật ký kiểm toán, Quy trình phê duyệt & File, Gói thuê bao SaaS, Trung tâm Bảo mật, **Handheld PWA Scanner**.
  3. **`REPORT` (Báo cáo & Kế toán)**: Tổng quan, Dashboard kho, Báo cáo Doanh thu & Exact COGS, Báo cáo Định giá kho MWAC/FEFO, Chốt ca, **Sổ cái Kế toán Kép GL TT200 (Nhật ký chung / Cân đối phát sinh / P&L)**.
  4. **`SALES` (Bán hàng & CRM)**: POS tạo đơn quét mã vạch, Danh sách đơn, Hóa đơn GTGT, Trả hàng & Hoàn tiền, Khách hàng, Tích điểm & Đối soát Liên chuỗi, Công nợ 2 chiều AR/AP.
- **Trải nghiệm trực quan & Ngoại tuyến**: Tách biệt hoàn toàn bộ giao diện **Bright Retail / Dark Luxe** cho Storefront với **Enterprise Slate / Pure Light / Carbon Dark** cho Admin; tích hợp `manifest.webmanifest` + `sw.js` hỗ trợ quét mã vạch và xếp hàng đợi thao tác kho ngoại tuyến (`Offline-First Queue`).

---

## 8. Đánh Giá Kỹ Thuật: Điểm Mạnh & Lộ Trình Hoàn Thiện Production

### 8.1. Các Điểm Mạnh Kiến Trúc Cốt Lõi
- **Kỷ luật kiến trúc cao**: 12+ project `.NET 8`, 10+ dịch vụ độc lập, Database-per-Service, **0 câu Inline T-SQL** và **0 thông tin xác thực SQL hardcode** được kiểm soát tự động.
- **Chiều sâu nghiệp vụ thực tiễn**: Giải quyết trọn vẹn các bài toán cốt lõi của bán lẻ/ERP (chống bán âm đồng thời, hoàn tác Saga, Voucher Proration, Exact COGS, MWAC, FEFO/IMEI, Loyalty Clawback, Công nợ 2 chiều AR/AP, Bút toán kép TT200 cân đối Nợ–Có).
- **Thiết kế bảo mật chuẩn Enterprise**: Hỗ trợ TOTP MFA, Refresh Token Reuse Detection, Revoked Session Cache, `UserRoleScopes`, Privilege Ceiling, Field-Level Redaction, Replay Window và Object-Level Tenant Check — kèm bộ kiểm thử tự động chạy nhanh.
- **Tự động hóa vận hành nhất quán**: Có `deploy.manifest.json` làm nguồn chân lý duy nhất, script Pure-ASCII tương thích Windows PowerShell 5.1, SHA-256 incremental SQL deploy, Docker Compose trọn bộ và 16-port web server.

### 8.2. Lộ Trình Mở Rộng Trước Khi Go-Live Production

| # | Hạng mục mở rộng | Thực trạng tại mốc V6.2 | Định hướng hoàn thiện |
| :-: | :--- | :--- | :--- |
| **1** | **Broker Consumer Đa Node (RabbitMQ)** | `OrderService` đã có `RabbitMqEventPublisher`, nhưng luồng đồng bộ hiện tại chủ yếu đi qua HTTP Internal Event Bridge; chưa có RabbitMQ Consumer chạy nền trên các service để fan-out sự kiện `RolePermissionsChanged` (xóa cache đồng loạt khi scale nhiều replica). | Triển khai `BackgroundService` consume RabbitMQ cho `Identity`/`Crm`/`Accounting`/`Platform` để tách hoàn toàn synchronous coupling giữa các dịch vụ. |
| **2** | **ProductService Auto-Outbox** | Đã có endpoint `POST /api/InventoryBalance/catalog-sync` và `POST /api/products/sync-search`, nhưng đồng bộ Catalog → Inventory Snapshot & Meilisearch vẫn đang kích hoạt theo lệnh gọi thay vì Worker Outbox tự động khi sản phẩm đổi giá/tên. | Bổ sung `OutboxRelayWorker` cho `ProductService` tương tự `OrderService` và `IdentityService`. |
| **3** | **Phủ kín SQL Server RLS trên toàn cụm DB** | Đã triển khai SQL RLS (`sec.TenantSecurityPolicy`) trên `Shop_CatalogDb.cat.Products`; giai đoạn tiếp theo nhân rộng xuống toàn bộ cụm DB kèm tự động gọi `sp_set_session_context` trong `DbConnectionFactory`. | Nhân rộng chính sách RLS Fail-Closed sang toàn bộ DB nghiệp vụ để tăng cường phòng vệ tầng dữ liệu. |
| **4** | **Kiểm thử Trình duyệt (Visual/E2E) & Chịu tải (k6)** | Đã xây dựng sẵn khung `tests/e2e/multi-store.spec.mjs` và `tests/load/k6-oversell-test.js`; cần mở rộng tích hợp tự động trên CI và ghi nhận báo cáo đo p95/p99 thực tế cùng QA trực quan đủ 16 cổng × các theme. | Chạy trọn bộ Playwright E2E + k6 benchmark (50–100 VU) và lưu báo cáo hiệu năng chuẩn hóa. |
| **5** | **Tích hợp Sandbox Đối tác Việt Nam** | Các luồng VNPay/MoMo, GHN/GHTK và Hóa đơn điện tử hiện ở mức sẵn sàng giao diện & Webhook nội bộ có xác thực HMAC/Timestamp, sẵn sàng kết nối Sandbox nhà cung cấp. | Kết nối Sandbox VNPay/VietQR, GHN và chữ ký số XML HĐĐT theo Nghị định 123/TT 78. |
| **6** | **Hạ tầng Cloud Production & Giám sát** | Đã có `Dockerfile`, `docker-compose.yml` và `/metrics` (Prometheus format); giai đoạn tiếp theo bổ sung Kubernetes/Helm Chart, Reverse Proxy Subdomain + TLS (thay `:5001–:6008`), và stack Prometheus + Grafana + OpenTelemetry tập trung. | Đóng gói Helm Chart (HPA, readiness/liveness probes, External Secrets) và nối Grafana dashboard. |

---

## 9. Cẩm Nang Khởi Chạy & Kiểm Chứng Nhanh

### 9.1. Khởi chạy môi trường phát triển Local (Windows + SQL Server)
```powershell
# 1. Triển khai toàn bộ DB (SHA-256 incremental), build & bật 10 services + Frontend Dev Hub (:5173)
npm run deploy

# 2. Hoặc chạy chế độ tự động reload khi sửa code (.NET watch + Vite HMR + SQL watcher)
npm run deploy:watch

# 3. Chạy mô phỏng đầy đủ 16 cổng sản phẩm (8 Storefronts :5001–5008 + 8 Admin Portals :6001–6008)
cd WEB; npm run build; cd ..; node scripts/multi-port-web-server.mjs

# 4. Dừng sạch toàn bộ dịch vụ local
npm run stop
```

### 9.2. Khởi chạy trọn bộ hạ tầng bằng Docker Compose
```powershell
docker compose up --build -d
# Gateway: http://localhost:5100 | Web: http://localhost:5173 | RabbitMQ UI: http://localhost:15672 | Meilisearch: http://localhost:7700
```

### 9.3. Cổng kiểm chứng chất lượng bắt buộc (giống `.github/workflows/ci.yml`)
```powershell
# Kiểm tra tổng hợp (Pure-ASCII scripts, Manifest, Zero Inline SQL, Build, Test)
.\scripts\verify-project.ps1

# Hoặc chạy trực tiếp Build Release + 69 xUnit Tests + Frontend Lint/Build
dotnet build API\ERP_ELITE.sln -c Release --nologo
dotnet test API\TESTS\ERP.UnitTests\ERP.UnitTests.csproj -c Release --no-build --nologo
cd WEB; npm run lint; npm run build
```

---

## 10. Bản Đồ Tài Liệu Liên Quan Trong Dự Án

- Nguồn chân lý triển khai (Services + Ports): [deploy.manifest.json](../deploy.manifest.json)
- Mục lục tài liệu hệ thống: [docs/README.md](./README.md)
- Bộ tài liệu bảo mật `IdentityService` (V6.1 — 5 tài liệu): [IDENTITY_GAP_ANALYSIS.md](./identity/IDENTITY_GAP_ANALYSIS.md)
- Báo cáo kiểm toán & nâng cấp bảo mật toàn hệ thống (V6.2): [SYSTEM_SECURITY_BUSINESS_AUDIT.md](./SYSTEM_SECURITY_BUSINESS_AUDIT.md)
- Kiến trúc & Đặc tả Cơ sở dữ liệu: [docs/database/README.md](./database/README.md)
- Tài liệu Nền tảng Kiểm thử Độc lập (QA Platform): [QA/README.md](../QA/README.md)
