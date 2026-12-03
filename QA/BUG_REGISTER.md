# BUG REGISTER — ERP ELITE V6.2 (INDEPENDENT QA AUDIT)

> **Audit Date**: `2026-11-27`  
> **Build Version**: `ERP ELITE V6.2 / V6.3` (Workspace `<repo-root>`, Release Build `0 Warning(s), 0 Error(s)`)  
> **Phân loại bằng chứng**:
> - **[REPRODUCED]**: Đã tái hiện bằng thực thi thực tế (xUnit trên assemblies thật, Live HTTP Probe trên Gateway/16-port server, hoặc Live Read-Only SQL).
> - **[CODE-ANALYSIS]**: Xác nhận trực tiếp từ mã nguồn C#/SQL/JSX (chưa chạy live full-stack do thiếu môi trường DB cô lập).
> - **[MISSING-FEATURE]**: Tính năng được quảng bá trong tài liệu nhưng chưa triển khai thực chất.

---

## Tóm Tắt Tổng Quan Lỗi Theo Mức Độ (Severity)

| Severity | Số lượng | Danh sách Bug ID |
| :--- | :-: | :--- |
| **Blocker** | **6** | `BUG-FIN-00`, `BUG-FIN-03`, `BUG-FE-01`, `BUG-FIN-06`, `BUG-WEB-01`, `BUG-PWA-01` |
| **Critical** | **13** | `BUG-SEC-01`, `BUG-SEC-02`, `BUG-SEC-03`, `BUG-SEC-04`, `BUG-SEC-05`, `BUG-SEC-06`, `BUG-SEC-07`, `BUG-SEC-08`, `BUG-SEC-09`, `BUG-SEC-10`, `BUG-MT-01`, `BUG-MT-02`, `BUG-ACC-02` |
| **Major** | **12** | `BUG-FIN-01`, `BUG-FIN-02`, `BUG-FIN-04`, `BUG-FIN-05`, `BUG-FIN-07`, `BUG-ACC-01`, `BUG-GW-01`, `BUG-DB-01`, `BUG-DB-02`, `BUG-DB-03`, `BUG-DB-05`, `BUG-DIST-01` |
| **Minor** | **7** | `BUG-ORD-01`, `BUG-PLT-01`, `BUG-PLT-02`, `BUG-SEC-11`, `BUG-SEC-12`, `BUG-WEB-02`, `BUG-QA-01` |
| **Trivial** | **1** | `BUG-DB-06` (`LineNumte` column typo) |
| **TỔNG** | **39** | **19 Blocker/Critical — KHÔNG ĐẠT PRODUCTION READY** |

---

## Chi Tiết Các Lỗi Blocker & Critical (Đủ 24 Trường Chuẩn Enterprise)

### BUG-FIN-00 — [CODE-ANALYSIS] Gian lận tài chính: `POST /api/orders` tin hoàn toàn `UnitPrice`, `LineDiscount` và `OrderDiscountAmount` từ Client
- **Module**: `OrderService` | **Requirement ID**: `REQ-O2C-01` | **Test Case ID**: `FIN-05`, `SEC-19`
- **Environment**: Local Source Audit (.NET 8) | **Build Version**: `V6.2/V6.3`
- **Severity**: **Blocker** | **Priority**: **P0**
- **Preconditions**: Tài khoản `CUSTOMER` đăng nhập hợp lệ có JWT.
- **Test Data**: SKU giá niêm yết `34,990,000 VND`, payload gửi `unitPrice: 0` (hoặc `1`), `lineDiscount: 34989999`, `orderDiscountAmount: 34989999`.
- **Steps to Reproduce**:
  1. Đăng nhập tài khoản `CUSTOMER` lấy JWT.
  2. Gửi `POST /api/orders` với `unitPrice = 0` hoặc `orderDiscountAmount = 34989999`.
- **Expected Result**: Server bỏ qua đơn giá client, tự truy vấn giá bán hiệu lực từ `ProductService`/`PriceSchedules` và xác thực mã voucher hợp lệ trước khi tính `GrandTotal`.
- **Actual Result**: `OrdersController.Create` chỉ kiểm tra `OrderDiscountAmount < 0`, còn `OrderAppService.CreateAsync` L82 chỉ kiểm tra `l.UnitPrice < 0` (`0` vẫn lọt!) và tính toàn bộ `GrandTotal` từ số liệu client gửi lên.
- **Reproducibility**: 100% (Deterministic)
- **Business Impact**: Khách hàng có thể mua mọi sản phẩm (iPhone, Vàng, Laptop) với giá `0 VND` hoặc `1 VND` -> thiệt hại tài chính trực tiếp không giới hạn.
- **Technical Evidence**: [OrdersController.cs](./API/ORDER_SERVICE/OrderService/Controllers/OrdersController.cs#L86-L111), [OrderAppService.cs](./API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs#L79-L126).
- **Screenshot/Trace**: Code inspection; API live blocked pending isolated QA DB.
- **Sanitized API Request/Response**: `POST /api/orders { "lines": [{"skuCode":"IP16","qty":1,"unitPrice":0,"lineDiscount":0,"taxRate":10}] }` -> Dự kiến `200 OK { "grandTotal": 0 }`.
- **SQL Evidence**: `ord.usp_Order_Create` lưu thẳng `@GrandTotal` truyền từ C# không kiểm tra giá gốc.
- **Suspected Root Cause**: Thiếu bước server-side price & promotion lookup từ Catalog/Pricing trong `OrderAppService.CreateAsync`.
- **Affected Source Files**: `API/ORDER_SERVICE/OrderService/Controllers/OrdersController.cs`, `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs`.
- **Recommended Fix**: Tra cứu giá biến thể/bảng giá hiện hành và xác thực voucher ở tầng server; với `CUSTOMER` cấm ghi đè `UnitPrice`/`LineDiscount`/`OrderDiscountAmount`.
- **Regression Test Recommendation**: Thêm integration test xác minh client gửi `UnitPrice = 0` bị bỏ qua hoặc từ chối `HTTP 400`.

---

### BUG-FIN-03 & BUG-FE-01 — [REPRODUCED] `FormulaPosPage.jsx` gửi chuỗi non-GUID vào `ProductRef`/`VariantRef` (vỡ 100% checkout) & lệch đơn vị VAT `100×` giữa `FormulaPricingEngine` và `OrderService`
- **Module**: `WEB` (`FormulaPosPage`) + `ProductService` (`FormulaPricingEngine`) + `OrderService` (`OrderDomainRules`)
- **Requirement ID**: `REQ-O2C-04` | **Test Case ID**: `FIN-04`, `BUS-POS-01`
- **Environment**: .NET 8 xUnit (`ERP.QaAuditTests`) | **Build Version**: `V6.3`
- **Severity**: **Blocker** | **Priority**: **P0**
- **Preconditions**: Nhân viên mở `/admin/orders/formula-pos` (Vàng bạc / Cân ký).
- **Test Data**: `Weight = 1.0`, `UnitPrice = 10,000,000`, `TaxRate = 0.10` (10%), `itemCode = "GOLD-9999-PM"`.
- **Steps to Reproduce**:
  1. Tính giá qua `FormulaPricingEngine.Calculate` với `TaxRate = 0.10m` -> trả `TaxAmount = 1,000,000`, `GrandTotal = 11,000,000`.
  2. Chuyển sang `OrderService` theo đúng payload `FormulaPosPage.jsx` L370–382 (`productRef: item.itemCode`, `variantRef: "${item.itemCode}-${item.unitCode}"`, `taxRate: 0.10`).
- **Expected Result**: Payload dùng `Guid` hợp lệ và `taxRate = 10` (10%) -> `OrderService` tính VAT `1,000,000 VND`, `GrandTotal = 11,000,000 VND`.
- **Actual Result**:
  1. `FormulaPosPage.jsx` gửi chuỗi `"GOLD-9999-PM"` vào trường `Guid` (`CreateOrderLineRequest.ProductRef`/`VariantRef`) -> ASP.NET Core trả lỗi model binding `HTTP 400` 100% mọi đơn hàng!
  2. Nếu truyền `Guid` hợp lệ, `OrderDomainRules` chia `0.10 / 100m` -> tính VAT chỉ **`10,000 VND`** thay vì **`1,000,000 VND`** (thất thu 99% thuế VAT = `990,000 VND` trên đơn 10tr!).
- **Reproducibility**: 100% — **REPRODUCED** bởi `FIN04` & `CONTRACT04` trong [qa_audit_dotnet_results.trx](./QA/reports/qa_audit_dotnet_results.trx).
- **Business Impact**: Toàn bộ màn hình POS Vàng bạc / Cân ký V6.3 không thể chốt đơn; nếu sửa GUID mà không sửa VAT sẽ kê khai thiếu 99% thuế GTGT.
- **Technical Evidence**: [FormulaPosPage.jsx](./WEB/src/modules/sales/pages/FormulaPosPage.jsx#L370-L383), [OrderModels.cs](./API/ORDER_SERVICE/OrderService/Models/OrderModels.cs#L6-L15), [OrderDomainRules.cs](./API/ORDER_SERVICE/OrderService/Services/OrderDomainRules.cs#L75).
- **Sanitized API Request/Response**: `POST /api/orders` với `productRef: "GOLD-9999-PM"` -> `400 Bad Request (JSON conversion to System.Guid failed)`.
- **SQL Evidence**: N/A (lỗi trước khi tới SQL).
- **Suspected Root Cause**: Không chuẩn hóa hợp đồng kiểu dữ liệu (`Guid` vs `string`) và đơn vị thuế suất (`0.10` decimal fraction ở `FormulaPricingEngine` vs `10` percentage ở `OrderService`).
- **Affected Source Files**: `WEB/src/modules/sales/pages/FormulaPosPage.jsx`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/FormulaPricingEngine.cs`.
- **Recommended Fix**: Dùng `productId`/`variantId` dạng `Guid` thật cho mặt hàng công thức (hoặc hỗ trợ custom SKU trên Order), đồng thời quy đổi `taxRate: Number(item.taxRate) * 100` (hoặc chuẩn hóa cả 2 service cùng 1 đơn vị).
- **Regression Test Recommendation**: Giữ `FIN04` & thêm E2E checkout test trên `/admin/orders/formula-pos`.

---

### BUG-FIN-06 — [CODE-ANALYSIS] Split Payment bắn nhiều sự kiện `OrderPaid` gây NHÂN ĐÔI Doanh thu/VAT/COGS trên Sổ cái GL và thổi phồng Điểm Loyalty
- **Module**: `OrderService` + `AccountingService` + `CrmService`
- **Requirement ID**: `REQ-O2C-03`, `REQ-ACC-01`, `REQ-CRM-01` | **Test Case ID**: `FIN-08`, `BUS-O2C-03`
- **Environment**: Source & SQL SP Audit | **Build Version**: `V6.2`
- **Severity**: **Blocker** | **Priority**: **P0**
- **Preconditions**: Đơn hàng `10,000,000 VND` thanh toán làm 2 đợt: `4,000,000` tiền mặt + `6,000,000` chuyển khoản.
- **Test Data**: Payment 1 (`ActualReceived=4M`), Payment 2 (`ActualReceived=6M`, lũy kế `PaidAmount=10M`).
- **Steps to Reproduce**:
  1. Gọi `POST /api/payments` thanh toán đợt 1 `4,000,000`.
  2. Gọi `POST /api/payments` thanh toán đợt 2 `6,000,000`.
  3. Quan sát `msg.OutboxMessages` -> `acc.usp_Event_PostOrderPaid` và `crm.usp_Event_HandleOrderPaid`.
- **Expected Result**: Doanh thu (`511`), VAT (`3331`), COGS (`632`), Kho (`156`) chỉ hạch toán **1 lần duy nhất**; Tiền mặt `111 = 4M`, Ngân hàng `112 = 6M`; Loyalty cộng đúng `1,000` điểm.
- **Actual Result**: Mỗi lần gọi `RecordPaymentAsync` đều tạo `evtId = Guid.NewGuid()` mới và đẩy sự kiện `OrderPaid` mang **toàn bộ `grandTotal = 10M`** + lũy kế `paidAmount` (`4M` rồi `10M`). Inbox chỉ chống trùng theo `MessageId` -> Accounting hạch toán **2 lần toàn bộ Doanh thu/VAT/COGS** (`511 = 2×`, `632 = 2×`, `111+112+131 = 20M`!) và CRM cộng `400 + 1,000 = 1,400` điểm!
- **Reproducibility**: 100% trên mọi giao dịch Split Payment.
- **Business Impact**: Báo cáo tài chính (Trial Balance, P&L, Tờ khai thuế VAT) bị sai lệch gấp 2–3 lần; thất thoát ngân sách điểm thưởng Loyalty.
- **Technical Evidence**: [PaymentAppService.cs](./API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs#L70-L157), [07_V6_AccountingDb_Level4.sql](./SQL/Table/07_V6_AccountingDb_Level4.sql#L255-L332), [05_V5_Events_Cogs_SupplierAp_Rls.sql](./SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql#L35-L108).
- **SQL Evidence**: `acc.usp_Event_PostOrderPaid` chỉ check `MessageId`, không check `OrderNo`/`SourceType='ORDER_PAID'`.
- **Suspected Root Cause**: Trộn lẫn 2 sự kiện nghiệp vụ khác bản chất (`PaymentReceived` theo từng lần thu tiền delta vs `OrderRevenueRecognized` chỉ xảy ra 1 lần trên đơn hàng).
- **Affected Source Files**: `PaymentAppService.cs`, `07_V6_AccountingDb_Level4.sql`, `05_V5_Events_Cogs_SupplierAp_Rls.sql`.
- **Recommended Fix**: Tách sự kiện `PaymentCaptured` (mang số tiền delta từng lần thu -> `Nợ 111/112 / Có 131` & cộng điểm theo delta) và `OrderInvoiced/Shipped` (hạch toán 1 lần duy nhất theo `OrderId`: `Nợ 131 / Có 511, 3331` và `Nợ 632 / Có 156`).
- **Regression Test Recommendation**: Integration test Split Payment 2–3 đợt kiểm tra tổng `Cr 511 == NetRevenue`, tổng `Dr 111+112 == GrandTotal`, tổng Loyalty `== FLOOR(GrandTotal/10000)`.

---

### BUG-WEB-01 — [REPRODUCED LIVE] 1-Request Remote DoS: `GET /%E0%A4%A` đánh sập toàn bộ 16 cổng Web (`:5001–:5008`, `:6001–:6008`)
- **Module**: `WEB` Static Server (`scripts/multi-port-web-server.mjs`)
- **Requirement ID**: `REQ-WEB-01` | **Test Case ID**: `SEC-18` (`SEC-DOS-URI`)
- **Environment**: Node.js v26.13.1, live 16-port server | **Build Version**: `V6.2`
- **Severity**: **Blocker** | **Priority**: **P0**
- **Preconditions**: `node scripts/multi-port-web-server.mjs` đang chạy phục vụ 16 cổng.
- **Test Data**: URL `http://127.0.0.1:5001/%E0%A4%A` (chuỗi percent-encoding UTF-8 không hợp lệ).
- **Steps to Reproduce**:
  1. Khởi chạy `node scripts/multi-port-web-server.mjs`.
  2. Gửi 1 HTTP request ẩn danh `GET http://127.0.0.1:5001/%E0%A4%A`.
- **Expected Result**: Server trả `HTTP 400 Bad Request` và tiếp tục phục vụ bình thường cả 16 cổng.
- **Actual Result**: **REPRODUCED LIVE** — `decodeURIComponent(reqUrl.pathname)` tại L65 ném `URIError` không được bắt -> **chấm dứt tiến trình Node ngay lập tức, đánh sập cả 8 Storefront và 8 Admin Portal chỉ bằng 1 gói tin ẩn danh!**
- **Reproducibility**: 100% — Bằng chứng lưu tại [web_16ports_audit_report.json](./QA/reports/web_16ports_audit_report.json).
- **Business Impact**: Bất kỳ người dùng Internet nào cũng có thể hạ sập toàn bộ hệ thống bán hàng của 8 chuỗi cửa hàng bằng 1 lệnh `curl`.
- **Affected Source Files**: [multi-port-web-server.mjs](./scripts/multi-port-web-server.mjs#L64-L66).
- **Recommended Fix**: Bọc `decodeURIComponent` trong `try { ... } catch { res.writeHead(400); res.end('Bad Request'); return; }`, đồng thời kiểm tra `candidate.startsWith(DIST_DIR + path.sep)`.
- **Regression Test Recommendation**: Giữ `SEC-DOS-URI` trong `playwright-16ports-audit.mjs` xác nhận trả `400` và 16 cổng vẫn sống.

---

### BUG-PWA-01 — [REPRODUCED / MISSING-FEATURE] Handheld PWA Offline Sync là giả lập (`GET getBalances`) — Mất 100% dữ liệu kiểm kho ngoại tuyến
- **Module**: `WEB` (`HandheldScannerPage.jsx`)
- **Requirement ID**: `REQ-WEB-01`, `BUS-PWA-01` | **Test Case ID**: `CONTRACT05`, `BUS-PWA-01`
- **Environment**: Source & Contract Audit | **Build Version**: `V6.2`
- **Severity**: **Blocker** | **Priority**: **P0**
- **Preconditions**: Thủ kho mở `/admin/handheld`, quét mã SKU khi offline lưu vào hàng đợi cục bộ.
- **Test Data**: 1 phiếu kiểm kê `{ sku: "IP15", countedQty: 12, clientMutationId: "HH-..." }`.
- **Steps to Reproduce**:
  1. Nhấn "Lưu vào hàng đợi Handheld" khi Offline.
  2. Chuyển sang Online và nhấn "Đồng bộ ngay" (`handleSyncAll`).
- **Expected Result**: Gửi `POST /api/InventoryBalance/adjustments` (hoặc batch sync endpoint có `clientMutationId` idempotent) lưu kết quả kiểm đếm vào `Shop_InventoryDb`.
- **Actual Result**: **REPRODUCED (`CONTRACT05`)** — L115 chỉ gọi `await inventoryService.getBalances({ page: 1, pageSize: 1 })` (chỉ ĐỌC 1 dòng tồn kho!), rồi gán `synced: true` và thông báo *"Đã đồng bộ thành công X phiếu lên hệ thống"*! **100% dữ liệu kiểm kho bị mất trắng!**
- **Reproducibility**: 100%.
- **Business Impact**: Mất dữ liệu vận hành kho nghiêm trọng trong khi nhân viên tin tưởng hệ thống đã lưu thành công.
- **Affected Source Files**: [HandheldScannerPage.jsx](./WEB/src/modules/handheld/pages/HandheldScannerPage.jsx#L105-L129).
- **Recommended Fix**: Gọi API ghi thật (`createAdjustment` kèm `IdempotencyKey = clientMutationId`) với xử lý lỗi từng dòng (retry/dead-letter).
- **Regression Test Recommendation**: E2E Playwright offline->online kiểm tra DB nhận đủ bản ghi điều chỉnh và chống gửi lặp khi bấm Sync 2 lần.

---

### BUG-SEC-01 — [REPRODUCED] Khách hàng cửa hàng `ISOLATED` vượt cô lập Multi-Tenant bằng header `X-Organization-Id`
- **Module**: `ERP.BuildingBlocks` (`TenantContextMiddleware`)
- **Requirement ID**: `REQ-TEN-01` | **Test Case ID**: `SEC01`
- **Severity**: **Critical** | **Priority**: **P0**
- **Steps to Reproduce**: Khách hàng đăng nhập `STORE-FASHION` (`auth_mode = ISOLATED`, `org_id = ...004`), gửi request kèm header `X-Organization-Id: 70000000-0000-0000-0000-000000000006` (`STORE-JEWELRY`).
- **Expected Result**: Với `auth_mode = ISOLATED`, `TenantContextMiddleware` phải khóa cứng `OrganizationId = jwtOrgId` (hoặc từ chối `403`).
- **Actual Result**: **REPRODUCED (`SEC01`)** — `TenantContextMiddleware` L38–49 cho phép `hasHeaderOrg` ghi đè `jwtOrgId` với MỌI `CUSTOMER` bất kể `ISOLATED` hay `ECOSYSTEM_SSO`!
- **Affected Source Files**: [TenantContext.cs](./API/INFRASTRUCTURE/ERP.BuildingBlocks/Tenancy/TenantContext.cs#L36-L54).
- **Recommended Fix**: Chỉ cho phép `X-Organization-Id` khác `jwtOrgId` khi `auth_mode == ECOSYSTEM_SSO` VÀ cửa hàng đích thuộc cùng `eco_id`.

---

### BUG-SEC-02 — [REPRODUCED] Cache-Invalidation Inversion: Thu hồi quyền nhân viên không có tác dụng (JWT cũ vẫn vượt quyền)
- **Module**: `IdentityService` + `ERP.BuildingBlocks` (`PermissionAuthorizationHandler`)
- **Requirement ID**: `REQ-IAM-04` | **Test Case ID**: `SEC02`
- **Severity**: **Critical** | **Priority**: **P0**
- **Steps to Reproduce**: Admin thu hồi quyền `order.orders.cancel` của User -> `IamAdminService` gọi `_cache.RemoveAsync("iam:perm:{userId:N}")` -> User gửi JWT cũ vẫn chứa claim `perm: order.orders.cancel`.
- **Expected Result**: Request bị từ chối `403 Forbidden`.
- **Actual Result**: **REPRODUCED (`SEC02`)** — Khi cache bị xóa (`snapshot == null`), `PermissionAuthorizationHandler` L265 rơi về tin claim `perm` cũ trong JWT và gọi `context.Succeed(requirement)`!
- **Affected Source Files**: [IamAdminService.cs](./API/IDENTITY_SERVICE/IdentityService/IdentityService/Services/IamAdminService.cs#L250-L251), [PermissionAuthorization.cs](./API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/Authorization/PermissionAuthorization.cs#L242-L271).
- **Recommended Fix**: Thay vì `RemoveAsync`, `IamAdminService` phải **ghi đè (write-through)** `EffectivePermissionSnapshot` mới nhất với `PermissionVersion` tăng kèm TTL >= AccessToken TTL (15–20 phút) vào Redis dùng chung; nếu cache miss thì gọi introspection/DB.

---

### BUG-SEC-03 — [REPRODUCED] Các endpoint gắn `[Authorize]` trơn bỏ qua hoàn toàn kiểm tra thu hồi phiên (`iam:revoked_sid:{sid}`)
- **Module**: `ERP.BuildingBlocks` (`DynamicPermissionPolicyProvider` + `PermissionAuthorizationHandler`)
- **Requirement ID**: `REQ-IAM-03` | **Test Case ID**: `SEC03`
- **Severity**: **Critical** | **Priority**: **P0**
- **Steps to Reproduce**: Force-logout user (ghi `iam:revoked_sid:{sid} = true`) -> User dùng JWT đã bị thu hồi gọi `POST /api/orders`, `POST /api/me/mfa/disable`, `POST /api/auth/change-password`, `POST /api/loyalty/ecosystem/transact`, `POST /api/InventoryBalance/reserve`.
- **Expected Result**: Toàn bộ trả `401 Unauthorized`.
- **Actual Result**: **REPRODUCED (`SEC03`)** — `DefaultPolicy` không chứa `PermissionRequirement`, nên `PermissionAuthorizationHandler` KHÔNG BAO GIỜ chạy -> phiên đã thu hồi vẫn đặt đơn, tắt MFA, đổi mật khẩu, khóa tồn kho!
- **Affected Source Files**: [PermissionAuthorization.cs](./API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/Authorization/PermissionAuthorization.cs#L166-L216).
- **Recommended Fix**: Chuyển kiểm tra `iam:revoked_sid:{sid}` vào `JwtBearerEvents.OnTokenValidated` (hoặc middleware sau `UseAuthentication()`) để bảo vệ 100% mọi endpoint có JWT.

---

### BUG-SEC-04 & BUG-SEC-05 — [REPRODUCED] Bỏ qua Replay Protection của Payment Webhook & Timestamp không nằm trong chữ ký HMAC + Secret mặc định công khai
- **Module**: `OrderService` (`PaymentAppService`)
- **Requirement ID**: `REQ-O2C-03` | **Test Case ID**: `SEC04`, `SEC05`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**: **REPRODUCED (`SEC04`, `SEC05`)**:
  1. Bỏ trống header `X-Webhook-Timestamp` -> `IsWebhookTimestampWithinWindow(null)` trả `true`!
  2. `X-Webhook-Timestamp` không được ghép vào chuỗi tính HMAC -> kẻ tấn công giữ chữ ký cũ và gắn timestamp hiện tại vẫn qua!
  3. Hardcode fallback `"ERP_ELITE_WEBHOOK_HMAC_SECRET_DEV"` (L180) cho phép giả mạo chữ ký Webhook thanh toán nếu Production quên cấu hình biến môi trường.
- **Affected Source Files**: [PaymentAppService.cs](./API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs#L35-L45), [PaymentAppService.cs](./API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs#L173-L191).
- **Recommended Fix**: Bắt buộc có `X-Webhook-Timestamp` (trả `false` nếu rỗng), đưa `timestamp` vào chuỗi ký HMAC (`"{timestamp}.{rawPayload}"`), và Fail-Closed (throw khi khởi động) nếu thiếu `Webhook:SecretKey` ở Production.

---

### BUG-SEC-06 — [REPRODUCED] `CUSTOMER` khóa sạch tồn kho toàn chuỗi qua `/reserve` & `/release`; endpoint ẩn danh lộ giá vốn MWAC (`AvgCost`)
- **Module**: `InventoryService` (`InventoryBalanceController`)
- **Requirement ID**: `REQ-INV-01`, `REQ-INV-03` | **Test Case ID**: `SEC06`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**: **REPRODUCED (`SEC06`)**:
  1. `POST /api/InventoryBalance/reserve` & `/release` chỉ có `[Authorize]` trơn và được `ApiGateway` chuyển tiếp công khai -> bất kỳ `CUSTOMER` nào đăng nhập cũng gọi trực tiếp khóa 100% hàng tồn mọi kho/tenant (Inventory DoS) hoặc nhả hàng của khách khác!
  2. `[AllowAnonymous] GET /api/InventoryBalance/warehouse/{warehouseRef}/variant/{variantRef}` trả nguyên đối tượng `InventoryBalance` chứa trường `AvgCost` (giá vốn nhập sỉ MWAC) ra công khai!
- **Affected Source Files**: [InventoryBalanceController.cs](./API/INVENTORY_SERVICE/InventoryService/Controllers/InventoryBalanceController.cs#L108-L130), [InventoryModels.cs](./API/INVENTORY_SERVICE/InventoryService/Models/InventoryModels.cs#L18).
- **Recommended Fix**: Nâng `/reserve` và `/release` lên `[Authorize(Policy = "internal.system")]` và chặn ở `ApiGateway`; tạo DTO công khai cho `GetByWarehouseAndVariant` chỉ trả `QtyAvailable` / `InStock`, tuyệt đối bỏ `AvgCost`.

---

### BUG-SEC-07 — [REPRODUCED] Thiếu `TenantContext` ở `PaymentsController` (BOLA thanh toán/hoàn tiền chéo tenant) & Quyền `.view` cho phép ghi tài chính
- **Module**: `OrderService` (`PaymentsController`), `CrmService` (`CustomersController`), `PlatformService` (`WorkflowsController`)
- **Requirement ID**: `REQ-TEN-01`, `REQ-O2C-03`, `REQ-CRM-01` | **Test Case ID**: `SEC07`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**: **REPRODUCED (`SEC07`)**:
  1. `PaymentsController` không inject `TenantContext` -> Nhân viên Tenant A ghi nhận thanh toán giả hoặc hoàn tiền trên đơn/payment của Tenant B!
  2. `CustomersController.AdjustLoyalty` (`crm.loyalty.view`), `CustomersController.PayDebt` (`crm.debt.view`), và `WorkflowsController.Submit` (`platform.workflows.view`) dùng quyền **CHỈ XEM** để bảo vệ thao tác **GHI TÀI CHÍNH**!
- **Affected Source Files**: [PaymentsController.cs](./API/ORDER_SERVICE/OrderService/Controllers/PaymentsController.cs), [CustomersController.cs](./API/CRM_SERVICE/CrmService/Controllers/CustomersController.cs#L77-L99), [PlatformControllers.cs](./API/PLATFORM_SERVICE/PlatformService/Controllers/PlatformControllers.cs#L203-L213).
- **Recommended Fix**: Inject `TenantContext` và kiểm tra quyền sở hữu `OrganizationId` của `OrderId`/`PaymentId` trong `PaymentsController`; tách quyền ghi (`crm.loyalty.manage`, `crm.debt.manage`, `platform.workflows.submit`).

---

### BUG-SEC-08 — [REPRODUCED] Leo thang đặc quyền lên `SYS_ADMIN` khi gán vai trò (`PUT /api/users/{id}/roles`)
- **Module**: `IdentityService` (`IamAdminService`)
- **Requirement ID**: `REQ-IAM-06` | **Test Case ID**: `SEC08`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**: **REPRODUCED (`SEC08`)** — `IamAdminService.UpdateUserRolesAsync` L79–80 gọi `PermissionEvaluator.EvaluatePrivilegeCeiling(..., Array.Empty<string>())` với mảng quyền rỗng! Do đó quản lý cửa hàng (không phải `SYS_ADMIN`) có `identity.users.manage` có thể gán vai trò `SYS_ADMIN` cho tài khoản đồng lõa để chiếm toàn quyền hệ thống!
- **Affected Source Files**: [IamAdminService.cs](./API/IDENTITY_SERVICE/IdentityService/IdentityService/Services/IamAdminService.cs#L77-L83).
- **Recommended Fix**: Nạp tập toàn bộ quyền của các `req.RoleIds` (và chặn gán role `IsSystemRole` như `SYS_ADMIN`/`ADMIN`) trước khi truyền vào `EvaluatePrivilegeCeiling`.

---

### BUG-SEC-09 — [REPRODUCED] Stored XSS & Content-Type Spoofing trong `FilesController` (Upload/Download)
- **Module**: `PlatformService` (`PlatformAppService` + `FilesController`)
- **Requirement ID**: `REQ-PLT-01` | **Test Case ID**: `SEC09`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**: **REPRODUCED (`SEC09` + Code)** — `ValidateFileUpload` chỉ kiểm tra đuôi tệp, không kiểm tra magic bytes; `UploadFileAsync` L88 lưu thẳng `file.ContentType` do client gửi (VD: `text/html` cho tệp `.txt`), và `FilesController.Download` L113 trả nguyên `PhysicalFile(fullPath, meta.ContentType, ...)` -> thực thi JavaScript Stored XSS trên domain ứng dụng!
- **Affected Source Files**: [PlatformAppService.cs](./API/PLATFORM_SERVICE/PlatformService/Services/PlatformAppService.cs#L46-L113), [PlatformControllers.cs](./API/PLATFORM_SERVICE/PlatformService/Controllers/PlatformControllers.cs#L106-L114).
- **Recommended Fix**: Kiểm tra magic bytes, ánh xạ MIME cứng theo whitelist extension (không bao giờ dùng `file.ContentType` của client), trả `Content-Disposition: attachment` + `X-Content-Type-Options: nosniff`, và kiểm tra `Path.GetFullPath(fullPath).StartsWith(root + Path.DirectorySeparatorChar)`.

---

### BUG-SEC-10 — [CODE-ANALYSIS] Hardcoded JWT Secret Fallback còn hoạt động ở môi trường Production
- **Module**: `ERP.BuildingBlocks` (`ErpSecurityExtensions`) & `IdentityService` (`JwtTokenService`)
- **Requirement ID**: `REQ-IAM-02` | **Test Case ID**: `SEC-10`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**: Nếu thiếu `Jwt:SecretKey`/`ERP_JWT_SECRET` ở Production, ứng dụng chỉ in cảnh báo `Console.Error.WriteLine` rồi tiếp tục dùng khóa cứng công khai trong mã nguồn `"ERP_ELITE_DEV_SECRET_KEY_CHANGE_IN_PRODUCTION_32CHARS_MIN!"` -> kẻ tấn công có thể tự ký JWT `SYS_ADMIN` và `erp.internal`!
- **Affected Source Files**: [PermissionAuthorization.cs](./API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/Authorization/PermissionAuthorization.cs#L345-L357), [JwtTokenService.cs](./API/IDENTITY_SERVICE/IdentityService/IdentityService/Infrastructure/Security/JwtTokenService.cs#L110-L116).
- **Recommended Fix**: Throw `InvalidOperationException` (Fail-Closed) khi `ASPNETCORE_ENVIRONMENT != Development` và không có secret/RSA key từ vault/env.

---

### BUG-MT-01 & BUG-MT-02 — [CODE-ANALYSIS] Lỗ hổng BOLA & Rò rỉ Dữ liệu Xuyên Tenant diện rộng trên IAM, Purchase, CRM, Inventory, Product, Platform
- **Module**: `IdentityService`, `PurchaseService`, `CrmService`, `InventoryService`, `ProductService`, `PlatformService`
- **Requirement ID**: `REQ-TEN-01` | **Test Case ID**: `SEC-15`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**:
  - `UsersController.Create` (L40): `req.OrganizationId ??= _tenant.OrganizationId` (Admin Tenant A tạo tài khoản vào Tenant B!); `SetStatus`, `ForceLogoutUser`, `UpdateRoles`, `SetPermissionOverride`, `UpdateScopeTargets`, `GetEffective`, `RolesController.*` không kiểm tra target thuộc tenant của actor (`BUG-MT-01`).
  - `PurchaseOrdersController.GetPaged` (L110) & `pur.usp_PurchaseOrder_GetPaged`: không có `@OrganizationId` -> trả PO của cả 8 cửa hàng! `SuppliersController.Update`/`PayDebt` & `PurchaseOrdersController.Create`/`RecordReceipt` thiếu check tenant (`BUG-MT-02`).
  - `CustomersController.GetDebts` (L89): trả công nợ AR của cả 8 cửa hàng! `Update`/`AdjustLoyalty`/`PayDebt` & `crm.usp_Event_HandleOrderPaid` (L95) thiếu lọc `OrganizationId` (`BUG-MT-02`).
  - `InventoryBalanceController.GetDocuments` (L78) lộ chứng từ kho xuyên tenant; `GetByWarehouse`, `Issue`, `Restock`, `CompleteTransferIn`, `AssignSerial`, `AllocateFefo`, `GetAvgCost` thiếu check kho thuộc tenant (`BUG-MT-03`).
  - `ProductsController`: `Update`, `Deactivate`, `CreateVariant`, `SetVariantPrice`, `UpsertUnitConversion` thiếu check product thuộc tenant (`BUG-MT-04`).
  - `PlatformControllers`: `NotificationsController.MarkRead` (truyền `orgId=null`) và `WorkflowsController.Decide` thiếu check tenant (`BUG-MT-02`).
- **Recommended Fix**: Chuẩn hóa tham số bắt buộc `@OrganizationId` từ `_tenant.OrganizationId` (JWT) vào toàn bộ Stored Procedures đọc/ghi object theo ID và áp dụng quy tắc `_tenant.OrganizationId ?? ...` thống nhất (trừ `SYS_ADMIN` toàn hệ thống).

---

### BUG-ACC-02 — [CODE-ANALYSIS] Bút toán trả hàng (`acc.usp_Event_PostOrderReturned`) vi phạm Thông tư 200 (Thiếu đảo VAT `3331`, thiếu hoàn nhập Giá vốn `156/632`)
- **Module**: `AccountingService` (`07_V6_AccountingDb_Level4.sql`)
- **Requirement ID**: `REQ-ACC-01` | **Test Case ID**: `FIN-10`
- **Severity**: **Critical** | **Priority**: **P0**
- **Actual Result**: Dù tài liệu `ERP_ELITE_SYSTEM_DOSSIER.md` L154 khẳng định *"tự sinh bút toán đảo doanh thu/thuế và hoàn nhập giá vốn"*, SP `acc.usp_Event_PostOrderReturned` (L368–371) chỉ ghi `Nợ 521 @RefundAmount / Có 112 @RefundAmount`! Sai: (1) Không tách đảo thuế GTGT đầu ra `Nợ 3331`, (2) Không hoàn nhập tồn kho & giảm giá vốn `Nợ 156 / Có 632`, (3) Hardcode hoàn qua `112` ngay cả khi khách trả tiền mặt (`111`) hoặc ghi giảm nợ (`131`).
- **Affected Source Files**: [07_V6_AccountingDb_Level4.sql](./SQL/Table/07_V6_AccountingDb_Level4.sql#L337-L375).
- **Recommended Fix**: Truyền đủ `NetReturnAmount`, `VatReturnAmount`, `CogsReturnAmount`, `OriginalPaymentMethod` trong `OrderReturned` để ghi đúng bút toán kép TT200.

---

## Bảng Tổng Hợp Các Lỗi Major, Minor & Trivial Còn Lại

| Bug ID | Sev | Prio | Loại | Module | Tóm tắt lỗi & Bằng chứng | Tệp ảnh hưởng |
| :--- | :-: | :-: | :--- | :--- | :--- | :--- |
| **`BUG-FIN-01`** | **Major** | P0 | `[REPRODUCED]` | `OrderService` | `TaxRate < 0` (VD `-50%`) không bị chặn -> sinh VAT âm giảm 50% `GrandTotal` (`FIN02` TRX) | `OrderDomainRules.cs`, `OrderAppService.cs` |
| **`BUG-FIN-02`** | **Major** | P1 | `[REPRODUCED]` | `OrderService` | `LineDiscount > Qty*UnitPrice` làm `SubTotal - LineDiscountTotal + Tax != GrandTotal` (`FIN03` TRX) | `OrderAppService.cs` L117–121 |
| **`BUG-FIN-04`** | **Major** | P0 | `[REPRODUCED]` | `OrderService` | Thanh toán trước giao hàng khiến `PaymentAppService` ghi COGS giả `0.72` vào GL; trên DB thật `12/12` dòng đơn hàng có `UnitCostSnapshot IS NULL` (`SQL-RO-06`) | `PaymentAppService.cs` L132–135 |
| **`BUG-FIN-05`** | **Major** | P1 | `[REPRODUCED]` | `InventoryService` | Nhập hàng tặng `UnitCost = 0` không tính lại MWAC (`AND @UnitCost > 0`) (`FIN07`); trên DB thật `11` dòng tồn kho có `AvgCost = 0` (`SQL-RO-05`) | `06_InventoryReceipt_Procedures.sql` L240 |
| **`BUG-FIN-07`** | **Major** | P0 | `[CODE-ANALYSIS]` | `OrderService` | `HandleWebhookAsync` phát `OrderPaid` với `OrganizationId = Guid.Empty`, `CogsAmount = 0`, VAT cứng `/ 11m` và thiếu `CustomerIdentityRef` | `PaymentAppService.cs` L204–218 |
| **`BUG-ACC-01`** | **Major** | P1 | `[REPRODUCED]` | `AccountingService` | `ValidateDoubleEntryBalance` & `CK_JournalLines_NonNeg` chấp nhận cùng 1 dòng có cả `DebitAmount > 0` lẫn `CreditAmount > 0` (`FIN05` TRX) | `AccountingAppService.cs` L28, `07_V6_AccountingDb_Level4.sql` L77 |
| **`BUG-GW-01`** | **Major** | P0 | `[REPRODUCED LIVE]` | `ApiGateway` | `Transfer-Encoding: chunked` (16MB) vượt qua rào `ContentLength > 15MB`, buffer toàn bộ vào `MemoryStream` -> OOM DoS (`GW-BODY-CHUNKED` JSON) | `ApiGateway/Program.cs` L123–150 |
| **`BUG-DB-01`** | **Major** | P0 | `[REPRODUCED LIVE]` | `ProductService` | SQL Server RLS (`sec.TenantSecurityPolicy`) chưa bao giờ được nối `sp_set_session_context` trong C# (`0` lời gọi); đọc trực tiếp thấy toàn bộ `43.235` SP (`CONTRACT03`, `SQL-RO-08`) | `CatalogDbContext.cs`, `05_V5_Events_Cogs_SupplierAp_Rls.sql` |
| **`BUG-DB-02`** | **Major** | P0 | `[CODE-ANALYSIS]` | `InventoryService` | `inv.usp_Reserve`/`Release`/`Issue` dùng `UPDATE TOP(1)` không `ORDER BY` (gãy đa vị trí kệ); `inv.usp_Issue` không ghi `InventoryTxns`/`InventoryTxnLines` (sổ thẻ kho sai lệch hoàn toàn) | `InventoryDb_01_Tables.sql` L615–736 |
| **`BUG-DB-03`** | **Major** | P1 | `[CODE-ANALYSIS]` | `InventoryService` | `inv.usp_ReceiptPO_Create` cập nhật MWAC bằng `CURSOR` không `UPDLOCK`/không `ORDER BY` (deadlock/lost update), không IdempotencyKey, `@DocumentNo` dùng `% 999` dễ đụng UNIQUE | `06_InventoryReceipt_Procedures.sql` L106–250 |
| **`BUG-DB-05`** | **Major** | P0 | `[CODE-ANALYSIS]` | `PurchaseService` | `pur.usp_PurchaseOrder_RecordReceipt` đặt `SELECT ... WITH (UPDLOCK, HOLDLOCK)` **NGOÀI** `BEGIN TRAN` -> 2 GRN đồng thời vượt Over-Receiving! | `05_V5_Events_Cogs_SupplierAp_Rls.sql` L234–258 |
| **`BUG-DIST-01`** | **Major** | P0 | `[CODE-ANALYSIS]` | `OrderService` + `InventoryService` | `OutboxRelayWorker` nuốt lỗi HTTP từ `Crm`/`Accounting`/`Platform` và vẫn đánh dấu `Processed = true` (mất sự kiện vĩnh viễn!); `InventoryService` không có Outbox worker (`18` message Pending kẹt trên DB thật!) | `OrderBackgroundWorkers.cs` L108–161, `SQL-RO-05` |
| **`BUG-ORD-01`** | **Minor** | P1 | `[CODE-ANALYSIS]` | `OrderService` | Trả hàng 1 phần đổi cứng `OrderStatus = 'RETURNED'` (không giao nốt được); nuốt lỗi `/restock` (`BUG-ORD-02`); hardcode Tech `ecosystemId` cho cả 5 cửa hàng `ISOLATED` (`BUG-ORD-03`) | `07_Sales.sql` L506, `OrderAppService.cs` L360–386 |
| **`BUG-PLT-01`** | **Minor** | P1 | `[CODE-ANALYSIS]` | `PlatformService` | Workflow duyệt không chặn tự duyệt (SoD), 1 người duyệt cả 2 cấp, không kiểm tra `Level1Role`/`Level2Role`, và tách rời khỏi PO/Return | `06_V6_PlatformDb_Level4.sql` L593–664 |
| **`BUG-PLT-02`** | **Minor** | P2 | `[MISSING-FEATURE]` | `PlatformService` | SaaS Quota (`MaxUsers`, `MaxWarehouses`, `MaxProducts`, `MaxStorageMb`) không được thực thi ở bất kỳ service nào; xóa file không giảm `UsedStorageMb` | `06_V6_PlatformDb_Level4.sql` L369–436 |
| **`BUG-SEC-11`** | **Minor** | P1 | `[CODE-ANALYSIS]` | `ProductService` | `GetById` và `LookupByCode` thiếu `RedactCostFieldsIfUnauthorized` | `ProductsController.cs` L87–113 |
| **`BUG-SEC-12`** | **Minor** | P1 | `[REPRODUCED]` | `IdentityService` | `POST /api/me/mfa/disable` tắt MFA không cần mật khẩu hay TOTP (`SEC07`); `ChangePasswordAsync` không ghi `revoked_sid` vào cache (`BUG-SEC-13`); Legacy SHA-256 còn bật ở Dev (`BUG-SEC-14`) | `AuthController.cs` L182, `AuthService.cs` L64, L355 |
| **`BUG-WEB-02`** | **Minor** | P1 | `[REPRODUCED LIVE]` | `WEB` Server | `multi-port-web-server.mjs` thiếu OWASP headers (`X-Frame-Options`, `X-Content-Type-Options`, `CSP`) trên cả 16 cổng; `apiClient.js` dùng chung 1 `inFlightRefresh` cho Admin & Customer; `TenantAuthContext.jsx` gán đủ 4 group cho mọi user không có trong demo list | `multi-port-web-server.mjs`, `apiClient.js`, `TenantAuthContext.jsx` |
| **`BUG-QA-01`** | **Minor** | P1 | `[REPRODUCED]` | `ERP.UnitTests` | `16/74` test hiện có (`21.6%`: `S03–S10` + 8 test ở `CoreDomainAndAlgorithmsTests`) là fake/mirror test không gọi production code; `k6-oversell-test.js` chỉ chạy `GET` | `SystemHardeningTests.cs`, `CoreDomainAndAlgorithmsTests.cs`, `k6-oversell-test.js` |
| **`BUG-DB-06`** | **Trivial** | P3 | `[CODE-ANALYSIS]` | `AccountingService` | Tên cột `LineNumte` (lỗi chính tả của `LineNote`) trong `acc.JournalLines` & `acc.JournalLineTvp` | `07_V6_AccountingDb_Level4.sql` L76, L91 |

---

## Phụ Lục Cập Nhật Kiểm Toán Độc Lập QA-02 (`2026-12-02`)

Các lỗi dưới đây được ghi nhận bổ sung trực tiếp trên nhánh `agentstudio/8ae240c5540443b5befd922b75b53e6c` trong đợt phân tích dự án độc lập QA-02 (`ProjectAnalysisAuditTests.cs`, `dotnet list package --vulnerable`, `scripts/verify-project.ps1 -Quick`, `ERP.QA.PlatformTests`).

> **Phân loại mức bằng chứng & Vai trò bộ `CONTRACT07`–`CONTRACT11`**:
> - `CONTRACT07`–`CONTRACT11` là bộ **AuditSnapshot / DefectDetector** (`[Trait("Category", "AuditSnapshot")]`, `[Trait("RegressionGate", "Excluded")]`) được thiết kế để ghi nhận dấu hiệu lỗi ở thời điểm kiểm toán và tách khỏi gate hồi quy thường trực (`ERP_ELITE.sln` -> `ERP.UnitTests`).
> - Các phát hiện chỉ kiểm tra mã nguồn tĩnh hoặc thực thi in-process (không chạy HTTP live qua stack đang chạy) được gắn nhãn rõ (`[CODE-ANALYSIS]`, `[CODE-ANALYSIS + HANDLER-UNIT]`, `[CODE-ANALYSIS + UNIT]`) thay vì gộp chung là tái hiện HTTP live.

| Bug ID | Sev | Prio | Loại | Module | Tóm tắt lỗi & Mức bằng chứng thực tế | Tệp ảnh hưởng |
| :--- | :-: | :-: | :--- | :--- | :--- | :--- |
| **`BUG-O2C-01`** | **Blocker** | P0 | `[CODE-ANALYSIS + HANDLER-UNIT]` | `WEB` + `OrderService` | Kiểm tra mã JSX (`CheckoutPage.jsx` L108–117 gọi `orderService.recordPayment` cho mọi đơn phi-COD sau `createOrder`), metadata `[Authorize(Policy = "order.orders.update")]` trên `PaymentsController.RecordPayment` (L23–25), và quyết định in-process của `PermissionAuthorizationHandler` cho principal `CUSTOMER` trả `HasSucceeded = false` (`CONTRACT07`, AuditSnapshot). **Chưa xác minh HTTP `403` thực tế hay trạng thái đơn hàng/giữ kho sau yêu cầu trên ứng dụng đang chạy** (cần live E2E khi có môi trường QA) | `CheckoutPage.jsx`, `PaymentsController.cs` |
| **`BUG-OPS-01`** | **Critical** | P0 | `[REPRODUCED-CLI + CODE-ANALYSIS]` | `DevOps / Repo` | Thực thi `scripts/verify-project.ps1 -Quick` lỗi **33 mục** (`exit 1`: 32 tệp `SQL/` + `WEB/.env` bị `.gitignore`) và `ERP.QA.PlatformTests` fail `2/16` vì thiếu `SQL/` (và fail `ACC02` trước khi build `Release`); kiểm tra tĩnh `deploy.manifest.json` lặp `03_MultiStore_SingleIndustry_Ecosystem.sql` (L28 & L30), `docker-compose.yml` thiếu `ERP_JWT_SECRET`, `ERP_WEBHOOK_HMAC_SECRET`, `Services__Crm/Accounting/Platform/PurchaseBaseUrl`, `RabbitMq__Enabled`, `Meilisearch__Enabled` và SQL init, `0` lệnh `AddStackExchangeRedisCache` trên toàn `API/` (`CONTRACT08`, AuditSnapshot) | `deploy.manifest.json`, `docker-compose.yml`, `.gitignore`, `API/Dockerfile.service` |
| **`BUG-SCA-01`** | **Critical** | P0 | `[REPRODUCED-SCA]` | `API` NuGet SCA | Thực thi `dotnet list API/ERP_ELITE.sln package --vulnerable --include-transitive` phát hiện `System.Security.Cryptography.Pkcs 8.0.1` (**High** `GHSA-846f-f764-76mx`, **Moderate** `GHSA-2fmv-rv2c-59x7`) trên 10 projects và `Microsoft.IdentityModel.JsonWebTokens` / `System.IdentityModel.Tokens.Jwt 7.0.3` (**Moderate** `GHSA-59j7-ghrg-fj52`) trên `ERP.BuildingBlocks` & `ApiGateway` | `API/**/*.csproj` |
| **`BUG-SEC-15`** | **Major** | P1 | `[CODE-ANALYSIS + UNIT]` | `ERP.BuildingBlocks` | Kiểm tra mã `CorrelationIdDelegatingHandler` (`CorrelationIdMiddleware.cs` L82 gọi `GenerateSystemToken(_configuration)` không truyền `serviceName`) + thực thi in-process `InternalServiceTokenHelper.GenerateSystemToken` trả token đủ **12 quyền** thay vì tập quyền tối thiểu từ `GetLeastPrivilegeScopes` (`CONTRACT09`, AuditSnapshot) | `CorrelationIdMiddleware.cs`, `InternalServiceTokenHelper.cs` |
| **`BUG-GW-02`** | **Minor** | P2 | `[CODE-ANALYSIS]` | `ApiGateway` | Kiểm tra tĩnh chuỗi/cấu hình trong `ApiGateway/Program.cs`: gắn `X-Upstream-Node` (L217), trả `destinations` nội bộ ở `/health` không xác thực (L83–96), trả `lastEx?.Message` ở 503 (L203), và giới hạn CORS `localhost`/`127.0.0.1` (L14–21) (`CONTRACT11`, AuditSnapshot; **chưa chạy live HTTP probe qua Gateway đang chạy**) | `API/API_GATEWAY/ApiGateway/Program.cs` |
| **`BUG-DOC-01`** | **Minor** | P2 | `[CODE-ANALYSIS]` | `Documentation` | Đối chiếu tĩnh `README.md` L10 & L21 (ghi `ApiGateway` dùng YARP & xác thực JWT/RBAC tại Gateway) với `ApiGateway.csproj` (không có `Yarp.ReverseProxy`), và đối chiếu `docs/README.md` L25–28 với `.gitignore` (các tệp đích `Rules.md`, `task_plan.md`, `findings.md`, `progress.md` bị loại trừ khỏi Git; kiểm tra xác định theo `.gitignore`, không phụ thuộc tệp cục bộ trong checkout) (`CONTRACT10`, AuditSnapshot) | `README.md`, `docs/README.md`, `.gitignore` |

> **Tổng hợp lũy kế cập nhật (`2026-12-02`)**: Đợt phân tích bổ sung **`+6` lỗi** (`1` Blocker, `2` Critical, `1` Major, `2` Minor) vào `39` lỗi nền (`2026-11-27`) -> **Tổng lũy kế toàn bộ sổ lỗi: `45` lỗi (`7` Blocker, `15` Critical, `13` Major, `9` Minor, `1` Trivial — `22` Blocker/Critical, KHÔNG ĐẠT PRODUCTION READY).**

