# API TEST MATRIX — ERP ELITE V6.2 (168 REST ENDPOINTS + 21 OPERATIONAL)

> **Ngày kiểm kê**: `2026-11-27`  
> **Nguồn chân lý**: Quét trực tiếp toàn bộ 17 tệp Controller trong `API/` và `ApiGateway/appsettings.json`.  
> **Bằng chứng thực thi**: [gateway_live_security_probe.json](./QA/reports/gateway_live_security_probe.json), [qa_audit_dotnet_results.trx](./QA/reports/qa_audit_dotnet_results.trx).  
> **Chú giải trạng thái**:
> - `PASS`: Đã thực thi thực tế và đạt Expected Result.
> - `FAIL`: Đã tái hiện lỗi thực tế (Live / Unit / Contract / Reflection).
> - `BLOCKED`: Chưa thể chạy HTTP End-to-End do 9 Backend DB services + Redis/RabbitMQ/Meilisearch đang offline trên môi trường audit an toàn (không dùng DB thật `ADMIN` để ghi).

---

## 1. API Gateway (`:5100` — Live Probe Executed on Isolated `:5199`)

| # | Method | Path | Auth / Guard | Applicable Test Dimensions | Audit Status | Findings / Bug ID |
| :-: | :--- | :--- | :--- | :--- | :-: | :--- |
| 1 | `GET` | `/health` | Public | Happy path, OWASP headers, Correlation-Id, cluster status | **PASS** | Đủ 4 OWASP headers, 9 clusters |
| 2 | `GET` | `/metrics` | Public | Prometheus format, request counters | **PASS** | Có `erp_http_requests_total` |
| 3 | `POST` | `/api/events/*`, `*/events/*` | Gateway Block (`403`) | Internal route protection (3 paths probed live) | **PASS** | Chặn `HTTP 403 ERR_INTERNAL_ROUTE_BLOCKED` |
| 4 | `POST` | `/api/orders` (`Content-Length > 15MB`) | Body Limit (`413`) | Boundary `Content-Length` 16MB | **PASS** | Chặn `HTTP 413 ERR_PAYLOAD_TOO_LARGE` |
| 5 | `POST` | `/api/orders` (`Transfer-Encoding: chunked` 16MB) | Body Limit (`413`) | Chunked OOM DoS bypass | **FAIL** | **`BUG-GW-01`**: Vượt rào 15MB, buffer hết 16MB vào RAM! |
| 6 | `POST` | `/api/auth/login` (22 req/min) | Sliding Rate Limit (`20/m`) | Brute-force throttling (`429`) | **PARTIAL** | Chặn 503 khi upstream tắt; cần kiểm tra lại 429 khi `IdentityService` bật |
| 7 | `ANY` | `/{**catchAll}` (Failover) | Round-Robin + 20s circuit | Non-idempotent retry safety (`POST`/`DELETE`) | **FAIL (Code)** | **`BUG-GW-02`**: Retry failover áp dụng cho cả `POST`/`DELETE` |

---

## 2. IdentityService (`:5101` — 37 Endpoints)

| # | Controller | Method | Route | Auth / Policy | Status | Findings / Bug ID |
| :-: | :--- | :--- | :--- | :--- | :-: | :--- |
| 1 | `Auth` | `GET` | `/.well-known/jwks.json` | `[AllowAnonymous]` | `BLOCKED` (Unit PASS `T16`) | Ephemeral RSA key nếu thiếu PEM khi `UseRsaSigning=true` |
| 2 | `Auth` | `POST` | `/api/auth/login` | `[AllowAnonymous]` | `BLOCKED` | `BUG-SEC-14` (Legacy SHA256 mở ở Dev); `T01/T07` Unit PASS |
| 3 | `Auth` | `POST` | `/api/auth/refresh` | `[AllowAnonymous]` | `BLOCKED` | SP `usp_Auth_RotateRefreshToken` có reuse detection `50008` |
| 4 | `Auth` | `POST` | `/api/auth/logout` | `[AllowAnonymous]` | `BLOCKED` | Revoke refresh token + cache `revoked_sid` nếu kèm JWT |
| 5 | `Auth` | `POST` | `/api/auth/change-password` | `[Authorize]` (bare) | **FAIL (Code/Unit)** | **`BUG-SEC-03`**, **`BUG-SEC-13`** (Không ghi `revoked_sid` vào cache sau đổi MK) |
| 6 | `Auth` | `POST` | `/api/auth/forgot-password` | `[AllowAnonymous]` | `BLOCKED` | Trả `devResetToken` nếu `IsDevelopment()` |
| 7 | `Auth` | `POST` | `/api/auth/reset-password` | `[AllowAnonymous]` | `BLOCKED` | One-time token hash + `UPDLOCK`; chưa ghi cache `revoked_sid` |
| 8 | `Auth` | `GET` | `/api/auth/me` | `[Authorize]` (bare) | **FAIL (Unit)** | **`BUG-SEC-03`** (Bỏ qua kiểm tra `iam:revoked_sid`) |
| 9 | `Auth` | `GET` | `/api/auth/permissions/{userId}` | `[Authorize]` + self/manage | **FAIL (Unit)** | **`BUG-SEC-03`**, thiếu check tenant khi Admin xem user org khác |
| 10 | `Auth` | `GET` | `/api/auth/menus/{userId}` | `[Authorize]` + self/manage | **FAIL (Unit)** | **`BUG-SEC-03`**, thiếu check tenant |
| 11 | `Auth` | `GET` | `/api/me/sessions` | `[Authorize]` (bare) | **FAIL (Unit)** | **`BUG-SEC-03`** |
| 12 | `Auth` | `DELETE` | `/api/me/sessions/{sessionId}` | `[Authorize]` (bare) | **FAIL (Unit)** | **`BUG-SEC-03`** |
| 13 | `Auth` | `POST` | `/api/me/sessions/revoke-all` | `[Authorize]` (bare) | **FAIL (Unit)** | **`BUG-SEC-03`** |
| 14 | `Auth` | `GET` | `/api/me/mfa` | `[Authorize]` (bare) | **FAIL (Unit)** | **`BUG-SEC-03`** |
| 15 | `Auth` | `POST` | `/api/me/mfa/enroll` | `[Authorize]` (bare) | **FAIL (Unit)** | **`BUG-SEC-03`** |
| 16 | `Auth` | `POST` | `/api/me/mfa/verify` | `[Authorize]` (bare) | **FAIL (Unit)** | **`BUG-SEC-03`** |
| 17 | `Auth` | `POST` | `/api/me/mfa/disable` | `[Authorize]` (bare) | **FAIL (Repro)** | **`BUG-SEC-12`** (Tắt MFA không cần mật khẩu hay mã TOTP!), **`BUG-SEC-03`** |
| 18 | `Auth` | `GET` | `/api/organizations` | `[AllowAnonymous]` | `BLOCKED` | Read-only catalog 11 orgs |
| 19 | `Users` | `GET` | `/api/users` | `identity.users.manage` | `BLOCKED` | Lọc theo `_tenant.OrganizationId` |
| 20 | `Users` | `POST` | `/api/users` | `identity.users.manage` | **FAIL (Code)** | **`BUG-MT-01`**: `req.OrganizationId ??= _tenant.OrganizationId` (đảo thứ tự ưu tiên -> tạo user sang Tenant B!); cho phép MK 6 ký tự |
| 21 | `Users` | `PATCH` | `/api/users/{id}/status` | `identity.users.manage` | **FAIL (Code)** | **`BUG-MT-01`**: Không kiểm tra target `id` thuộc `_tenant.OrganizationId`! |
| 22 | `Users` | `POST` | `/api/users/{id}/sessions/revoke-all` | `identity.sessions.manage` | **FAIL (Code)** | **`BUG-MT-01`**: Admin Tenant A cưỡng bức logout user Tenant B! |
| 23 | `Users` | `PUT` | `/api/users/{id}/roles` | `identity.users.manage` | **FAIL (Repro)** | **`BUG-SEC-08`** (Gán vai trò truyền `Array.Empty<string>()` -> leo thang `SYS_ADMIN`!), **`BUG-MT-01`**, **`BUG-SEC-02`** |
| 24 | `Users` | `PUT` | `/api/users/{id}/permissions/override` | `identity.permissions.manage` | **FAIL (Repro)** | **`BUG-MT-01`**, **`BUG-SEC-02`** (Cache invalidation inversion) |
| 25 | `Users` | `PUT` | `/api/users/{id}/scopes` | `identity.permissions.manage` | **FAIL (Code)** | **`BUG-MT-01`**, **`BUG-SEC-02`** |
| 26 | `Users` | `GET` | `/api/users/{id}/effective-authorization` | `identity.users.manage` | **FAIL (Code)** | **`BUG-MT-01`** |
| 27 | `Roles` | `GET` | `/api/roles` | `identity.roles.manage` | `BLOCKED` | Trả toàn bộ roles không lọc tenant |
| 28 | `Roles` | `POST` | `/api/roles` | `identity.roles.manage` | `BLOCKED` | Tạo vai trò theo `_tenant.OrganizationId` |
| 29 | `Roles` | `GET` | `/api/roles/{id}/matrix` | `identity.roles.manage` | **FAIL (Code)** | **`BUG-MT-01`**: Không kiểm tra role thuộc tenant |
| 30 | `Roles` | `PUT` | `/api/roles/{id}/permissions` | `identity.permissions.manage` | **FAIL (Code)** | **`BUG-MT-01`**: Không kiểm tra role thuộc tenant |
| 31 | `Roles` | `PUT` | `/api/roles/{id}/data-scopes` | `identity.permissions.manage` | **FAIL (Code)** | **`BUG-MT-01`**: Không kiểm tra role thuộc tenant |
| 32–37 | `PermissionsAndMe` | `GET` | `/api/permissions`, `/api/data-scopes`, `/api/iam/overview`, `/api/me/permissions`, `/api/me/navigation`, `/api/audit-logs` | `identity.*` / `[Authorize]` | `BLOCKED` / **FAIL (`BUG-SEC-03`)** | `/api/me/permissions` & `/api/me/navigation` dùng `[Authorize]` bỏ qua `revoked_sid` |

---

## 3. ProductService (`:5102` — 28 Endpoints)

| # | Controller | Method | Route | Auth / Policy | Status | Findings / Bug ID |
| :-: | :--- | :--- | :--- | :--- | :-: | :--- |
| 1–2 | `Products` | `GET` | `/api/products`, `/api/products/paged` | `[AllowAnonymous]` | `BLOCKED` | Có `RedactCostFieldsIfUnauthorized`, nhưng **`BUG-DB-01`** (SQL RLS không chạy) |
| 3–4 | `Products` | `GET` | `/api/products/{productId}`, `/api/products/lookup` | `[AllowAnonymous]` | **FAIL (Code)** | **`BUG-SEC-11`**: Không gọi `RedactCostFieldsIfUnauthorized`; thiếu kiểm tra tenant |
| 5 | `Products` | `POST` | `/api/products/sync-search` | `product.products.update` | `BLOCKED` | Chỉ sync `pageSize = 200` (trong khi DB có 34.849 SP active -> thiếu 99.4% sản phẩm!) |
| 6–12 | `Products` | `POST`/`PUT`/`DELETE`/`GET` | `/api/products`, `/{id}`, `/{id}/variants`, `/api/variants/{id}/price`, `/price-history`, `/{id}/unit-conversions` | `product.products.*` | **FAIL (Code)** | **`BUG-MT-04`**: Thiếu kiểm tra `OrganizationId` sở hữu sản phẩm/biến thể trước khi sửa/ngừng bán/đổi giá |
| 13 | `Products` | `GET` | `/api/products/{productId}/convert-unit` | `[AllowAnonymous]` | `BLOCKED` | Thuật toán BFS 2 chiều hợp lệ |
| 14–18 | `Categories` | `GET`/`POST`/`PUT`/`POST` | `/api/categories`, `/tree`, `/`, `/{id}`, `/merge` | Anon / `product.products.*` | `BLOCKED` | Đã truyền `_tenant.OrganizationId` vào SP |
| 19–20 | `Brands` | `GET`/`POST` | `/api/brands` | Anon / `product.products.create` | `BLOCKED` | Cần kiểm thử tạo trùng mã |
| 21–22 | `Units` | `GET`/`POST` | `/api/units` | Anon / `product.products.create` | `BLOCKED` | Cần kiểm thử tạo trùng mã |
| 23–28 | `Pricing` | `GET`/`POST`/`DELETE` | `/api/pricing/schedules`, `/schedules/{id}`, `/formulas`, `/calculate` | Anon / `product.products.update` | **PASS (Engine) / FAIL (Integration)** | `FIN06` PASS; **`BUG-FIN-03`** lệch đơn vị `TaxRate` (`0.10` vs `10`) với `OrderService` |

---

## 4. InventoryService (`:5165` — 26 Endpoints)

| # | Method | Route (`/api/InventoryBalance/...`) | Auth / Policy | Status | Findings / Bug ID |
| :-: | :--- | :--- | :--- | :-: | :--- |
| 1–3 | `GET` | `/`, `/paged`, `/warehouses` | `inventory.stock.view` | `BLOCKED` | Có Fail-Closed `WAREHOUSE` scope ở `/` và `/paged` |
| 4 | `GET` | `/documents` | `inventory.stock.view` | **FAIL (Code)** | **`BUG-MT-03`**: Không truyền `_tenant.OrganizationId` -> lộ chứng từ kho xuyên tenant! |
| 5 | `GET` | `/documents/paged` | `inventory.stock.view` | `BLOCKED` | Có lọc `_tenant.OrganizationId` |
| 6 | `GET` | `/warehouse/{warehouseRef}` | `inventory.stock.view` | **FAIL (Code)** | **`BUG-MT-03`**: Không kiểm tra `warehouseRef` thuộc `_tenant.OrganizationId` |
| 7 | `GET` | `/warehouse/{warehouseRef}/variant/{variantRef}` | `[AllowAnonymous]` | **FAIL (Repro)** | **`BUG-SEC-06`**: Trả `InventoryBalance` chứa trường `AvgCost` công khai cho khách ẩn danh! |
| 8–9 | `POST` | `/reserve`, `/release` | `[Authorize]` (bare!) | **FAIL (Repro)** | **`BUG-SEC-06`**: Bất kỳ `CUSTOMER` nào cũng gọi trực tiếp khóa 100% tồn kho hoặc nhả chỗ của người khác! **`BUG-SEC-03`**, **`BUG-DB-02`** |
| 10 | `POST` | `/issue` | `inventory.stock.issue` | **FAIL (Code)** | **`BUG-DB-02`** (Không ghi `InventoryTxns`/thẻ kho!), **`BUG-MT-03`** |
| 11 | `POST` | `/receipt-po` | `inventory.stock.receipt` | **FAIL (Code/Oracle)** | **`BUG-DB-03`** (Không khóa MWAC, không Idempotency, collision `% 999`), **`BUG-FIN-05`** (`UnitCost=0`), **`BUG-PUR-01`** (Nuốt lỗi 5xx của PurchaseService) |
| 12 | `POST` | `/restock` | `inventory.stock.receipt` | **FAIL (Code)** | **`BUG-MT-03`** (Không kiểm tra kho thuộc tenant) |
| 13–17 | `POST`/`GET` | `/warehouses`, `/transfers`, `/transfers/{id}/complete`, `/adjustments` | `inventory.stock.*` | **FAIL (Code)** | **`BUG-MT-03`**: `CompleteTransferIn` không check tenant; `UpsertWarehouse` không check SaaS `MaxWarehouses` |
| 18–20 | `GET`/`POST` | `/serials`, `/serials/assign` | Anon (`>=6 chars`) / `receipt` / `issue` | **FAIL (Code)** | **`BUG-MT-03`**: `AssignSerial` không kiểm tra tenant |
| 21–23 | `GET`/`POST` | `/lots/fefo`, `/lots/allocate-fefo`, `/reports/valuation` | `inventory.stock.*` | **FAIL (Code)** | **`BUG-MT-03`**: `AllocateFefo` không kiểm tra tenant |
| 24 | `GET` | `/avg-cost` | `inventory.stock.view` + `!IsCustomer` | **FAIL (Code)** | **`BUG-MT-03`** (Không kiểm tra `warehouseRef` thuộc tenant) |
| 25 | `POST` | `/catalog-sync` | `internal.system` | `BLOCKED` | Bảo vệ policy `internal.system` tốt |

*(Ghi chú: 26 HTTP attributes gồm GET/POST `/warehouses`, `/transfers`, `/adjustments`, `/serials`, `/lots/*`, `/documents*`, `/reports/valuation`, `/avg-cost`, `/catalog-sync`, `/reserve`, `/release`, `/issue`, `/receipt-po`, `/restock`, `/`, `/paged`, `/warehouse/{w}`, `/warehouse/{w}/variant/{v}`.)*

---

## 5. OrderService (`:5103` — 15 Endpoints)

| # | Controller | Method | Route | Auth / Policy | Status | Findings / Bug ID |
| :-: | :--- | :--- | :--- | :--- | :-: | :--- |
| 1–3 | `Orders` | `GET` | `/api/orders`, `/paged`, `/{orderId}` | `order.orders.view` | `BLOCKED` | Có tenant check ở `GetById`; thiếu luồng `CUSTOMER` tự xem lịch sử đơn của chính mình |
| 4 | `Orders` | `POST` | `/api/orders` | `[Authorize]` (bare!) | **FAIL (Repro)** | **`BUG-FIN-00` (BLOCKER: tin `UnitPrice`/`LineDiscount` từ client!)**, **`BUG-FIN-01`** (`TaxRate` âm), **`BUG-FIN-02`**, **`BUG-SEC-01`**, **`BUG-SEC-03`**, **`BUG-DB-04`** |
| 5 | `Orders` | `POST` | `/api/orders/{orderId}/cancel` | `order.orders.cancel` | `BLOCKED` | Có tenant check + `RowVersion`, nhưng rủi ro race với `Ship` khi release kho ngoài TX |
| 6 | `Orders` | `POST` | `/api/orders/{orderId}/ship` | `order.orders.update` | **FAIL (Code)** | **`BUG-CONC-02`** (Concurrent `Ship` gọi `/issue` song song trước khi SQL khóa `UPDLOCK`), **`BUG-FIN-04`** |
| 7 | `Orders` | `POST` | `/api/orders/{orderId}/returns` | `order.orders.approve` | **FAIL (Code)** | **`BUG-ORD-01`** (Trả 1 phần khóa đơn về `RETURNED`), **`BUG-ORD-02`** (Nuốt lỗi `/restock`), **`BUG-ORD-03`** (Hardcode `ecosystemId`) |
| 8–12 | `Orders` | `GET`/`POST` | `/deliveries`, `/invoices`, `/{id}/invoice`, `/reports/sales`, `/reports/daily-closing` | `order.*` / `report.*` | `BLOCKED` | SQL RO cho thấy 12/12 dòng thiếu `UnitCostSnapshot` |
| 13 | `Payments` | `POST` | `/api/payments` | `order.orders.update` | **FAIL (Repro)** | **`BUG-SEC-07`** (Thiếu `TenantContext` -> BOLA!), **`BUG-FIN-06`** (Split Payment nhân đôi GL & Loyalty!), **`BUG-FIN-04`** (COGS giả `0.72`) |
| 14 | `Payments` | `POST` | `/api/payments/webhook` | `[AllowAnonymous]` + HMAC | **FAIL (Repro)** | **`BUG-SEC-04`** (Bỏ timestamp bypass), **`BUG-SEC-05`** (Timestamp không ký + dev secret fallback), **`BUG-FIN-07`** (`OrgId=Empty`, `COGS=0`, VAT cứng 10%) |
| 15 | `Payments` | `POST` | `/api/payments/{paymentId}/refunds` | `order.orders.cancel` | **FAIL (Repro)** | **`BUG-SEC-07`** (Thiếu `TenantContext` -> hoàn tiền chéo tenant!) |

---

## 6. PurchaseService (`:5104` — 13 Endpoints), CrmService (`:5105` — 14 Endpoints), SettingsService (`:5106` — 13 Endpoints), PlatformService (`:5107` — 15 Endpoints), AccountingService (`:5108` — 7 Endpoints)

| Service | Endpoints | Auth Policies | Audit Status | Key Findings / Bug IDs |
| :--- | :---: | :--- | :-: | :--- |
| **PurchaseService** (`Suppliers`: 8, `PurchaseOrders`: 5) | **13** | `purchase.orders.*`, `purchase.suppliers.manage` | **FAIL (Code)** | **`BUG-MT-02`** (`GET /api/purchaseorders` không lọc org; `POST /purchaseorders`, `PUT /suppliers/{id}`, `POST /debts/{id}/pay`, `POST /record-receipt` thiếu check tenant), **`BUG-DB-05`** (`UPDLOCK` ngoài `BEGIN TRAN` ở `RecordReceipt`), **`BUG-PUR-02`** (`UpdateStatus` không có state machine) |
| **CrmService** (`Customers`: 9, `Loyalty`: 3, `Events`: 2) | **14** | `crm.*`, `[Authorize]`, `internal.system` | **FAIL (Repro)** | **`BUG-SEC-07`** (`POST /{id}/loyalty` dùng `crm.loyalty.view`; `POST /debts/{id}/pay` dùng `crm.debt.view`!), **`BUG-MT-02`** (`GET /customers/debts` lộ AR xuyên tenant; `PUT /{id}`/`PayDebt`/`AdjustLoyalty` thiếu check tenant), **`BUG-SEC-03`** (Loyalty `[Authorize]` bỏ qua `revoked_sid`) |
| **SettingsService** (`Settings`: 11, `Features`: 2) | **13** | `settings.*`, `[Authorize]`, `[AllowAnonymous]` | **FAIL (Code)** | **`BUG-CFG-01`** (Cache invalidation lỗi format `userId=null` và không xóa cache tenant khi đổi System; hardcode fallback org `60000000-...`), **`BUG-SEC-03`** (`/preferences` bỏ qua `revoked_sid`) |
| **PlatformService** (`Notifications`: 4, `Files`: 4, `Subscriptions`: 3, `Workflows`: 4) | **15** | `platform.*`, `internal.system`, `[AllowAnonymous]` | **FAIL (Repro)** | **`BUG-SEC-09`** (Upload lưu & trả nguyên `Content-Type` của client -> Stored XSS, không check magic bytes), **`BUG-SEC-07`** (`POST /workflows/requests` dùng `.view`!), **`BUG-MT-02`** (`MarkRead` & `Workflows.Decide` thiếu check tenant), **`BUG-PLT-01`** (Workflow thiếu SoD/Role), **`BUG-PLT-02`** (Quota không thực thi) |
| **AccountingService** (`Accounting`: 7) | **7** | `accounting.*`, `internal.system` | **FAIL (Repro)** | **`BUG-ACC-01`** (`POST /journals` chấp nhận cùng 1 dòng vừa Nợ > 0 vừa Có > 0!), **`BUG-ACC-02`** (`events/order-returned` thiếu đảo VAT `3331` và thiếu hoàn nhập giá vốn `156`/`632`), **`BUG-FIN-06`** (`events/order-paid` nhân đôi doanh thu khi Split Payment) |

---

## 7. Tổng Hợp API Coverage

- **Tổng endpoints đã khám phá & lập ma trận**: **`168 / 168` (`100%`)** nghiệp vụ + **`21`** operational.
- **Đã kiểm chứng bằng Live Probe / Real Controller-Handler Tests / Contract Audit**: **`64` endpoints** (tái hiện trực tiếp nhiều lỗi `Blocker`/`Critical`).
- **Đang `BLOCKED` cho live DB-backed HTTP execution**: **`104` endpoints** (yêu cầu môi trường QA Isolated Full-Stack độc lập).
