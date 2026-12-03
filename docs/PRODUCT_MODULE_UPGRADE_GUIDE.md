# Tài Liệu Kỹ Thuật Nâng Cấp Mô-đun Hàng Hóa, Hiển Thị Storefront & Vị Trí Kho (`ERP ELITE`)

## 1. Mục tiêu nâng cấp
Nâng cấp toàn diện mô-đun Hàng hóa của `ERP ELITE` theo 3 trụ cột kiến trúc (thí điểm sâu trên **PC lắp sẵn — `IND-PC`** theo phong cách *Tin Học Ngôi Sao* và **Nhẫn/Trang sức — `IND-JEWELRY`** theo phong cách *Huy Thanh Jewelry*, áp dụng mở rộng chuẩn *Shopee Mall* cho toàn bộ 8 ngành hàng):

1. **Hồ sơ hàng hóa chi tiết theo ngành (Rich Product Profile v2 + Multi-Image Gallery):**
   - Khắc phục hoàn toàn lỗi đứt gãy dữ liệu giữa `cat.Products.SpecificationsJson` (Backoffice) và trang chi tiết sản phẩm Storefront (`ProductDetailPage.jsx`).
   - Hỗ trợ tương thích ngược 100% với `SpecificationsJson` phẳng (key-value) đồng thời mở rộng khối `_richProfile` chứa: Điểm nổi bật (`highlights`), Thông số phân nhóm (`specGroups`), Bảng chi tiết lặp (`repeatingTables` — VD: Bảng cấu hình từng linh kiện PC, Bảng danh sách đá tấm Nhẫn), Bài mô tả chi tiết có ảnh xen kẽ (`richBlocks`), Thư viện nhiều hình ảnh (`galleryImages` + đồng bộ bảng `cat.ProductImages`), Bảng hướng dẫn Size/Ni tay (`sizeGuide`), Chính sách bảo hành/thu đổi/bảo quản (`policies`).
2. **Quản lý Vị trí của món hàng trong Kho hàng (Warehouse Bin / Storage Locations):**
   - Tận dụng trực tiếp bảng `inv.StorageLocations` và cột `LocationId` trên `inv.InventoryBalances` (`VERIFIED_RUNTIME` trong `Shop_InventoryDb`).
   - Cung cấp API và giao diện khai báo Sơ đồ vị trí kệ theo kho (`WarehouseMgmt.jsx`), xem/gán vị trí kệ mặc định & tồn kho theo kệ trên sản phẩm (`ProductManagement.jsx`), và chuyển vị trí kệ nguyên tử ACID (`UPDLOCK, HOLDLOCK`) trên `StockList.jsx`.
   - **Bảo mật Fail-Closed:** Mã vị trí kệ/két sắt nội bộ (`LocationCode`, `defaultWarehouseBin`) và giá vốn (`CostPrice`, `AvgCost`) **chỉ hiển thị trong Backoffice nội bộ** (có quyền `inventory.stock.view` và tuân thủ `WAREHOUSE` Data Scope), **tuyệt đối không rò rỉ ra Storefront công khai**.
3. **Trang Quản lý Hiển thị Thông tin trên Storefront (`/admin/master/storefront-display`):**
   - Quản trị tập trung phong cách PDP (`TECH_SHOWCASE`, `MARKETPLACE_FULL`, `LUXURY_ATELIER`, `STANDARD`), bật/tắt & sắp xếp thứ tự khối hiển thị, chọn thuộc tính ngành công khai/nội bộ, biên tập bài viết giàu hình ảnh từng sản phẩm và xem trước trực tiếp (Desktop/Mobile Preview) trước khi xuất bản.

---

## 2. Hợp đồng API Mới & Cập Nhật

### 2.1. ProductService (`/api/products/*` — port `5102`)

| Method | Route | Quyền (`Policy`) | Mô tả |
|---|---|---|---|
| `GET` | `/api/products/{productId}/images` | `AllowAnonymous` | Lấy danh sách nhiều hình ảnh hoạt động (`cat.ProductImages`) theo thứ tự `DisplayOrder`. |
| `POST` | `/api/products/{productId}/images` | `product.products.update` | Thêm ảnh sản phẩm (kiểm tra URL an toàn chống XSS, hỗ trợ `setAsPrimary`). |
| `PUT` | `/api/products/{productId}/images/reorder` | `product.products.update` | Sắp xếp lại thứ tự hiển thị bộ ảnh sản phẩm trong 1 transaction. |
| `DELETE` | `/api/products/{productId}/images/{imageId}` | `product.products.update` | Xóa mềm (`IsActive = 0`) một ảnh khỏi thư viện sản phẩm. |
| `GET` | `/api/products/storefront-config?organizationId=&industryCode=` | `AllowAnonymous` | Đọc cấu hình hiển thị Storefront theo Doanh nghiệp & Ngành (trả `null` an toàn nếu bảng chưa migrate). |
| `PUT` | `/api/products/storefront-config` | `product.products.update` | Validate & lưu cấu hình hiển thị Storefront (`cat.StorefrontDisplayConfigs`), chặn tuyệt đối các khóa nội bộ cấm công khai. |

> **Lưu ý bảo mật:** `GET /api/products/{productId}` đã được bổ sung cơ chế ẩn trường giá vốn (`CostPrice`, `AvgCost`, `UnitCost`) nếu caller không có quyền `product.products.view_cost`.

### 2.2. InventoryService (`/api/InventoryBalance/*` — port `5165`)

| Method | Route | Quyền (`Policy`) | Mô tả |
|---|---|---|---|
| `GET` | `/api/InventoryBalance/locations?warehouseId=&includeInactive=` | `inventory.stock.view` | Lấy sơ đồ vị trí kệ/ngăn theo kho (kèm số SKU & tổng tồn; lọc fail-closed theo `WAREHOUSE` scope). |
| `POST` | `/api/InventoryBalance/locations` | `inventory.stock.adjust` | Tạo/cập nhật vị trí kệ (`ZONE`, `AISLE`, `RACK`, `SHELF`, `BIN`, `VAULT`, `COLD_ROOM`, `SHOWCASE`). |
| `GET` | `/api/InventoryBalance/product/{productRef}/locations` | `inventory.stock.view` | Tra cứu danh sách kho & vị trí kệ hiện đang chứa từng biến thể của sản phẩm (trả kèm `stockUnitRef`, `qtyAllocated`, `qtyBlocked`, `qtyAvailable`). |
| `GET` | `/api/InventoryBalance/variant/{variantRef}/locations` | `inventory.stock.view` | Tra cứu vị trí kệ chi tiết của một SKU/biến thể cụ thể (kèm `stockUnitRef` và tồn khả dụng sau giữ chỗ/phân bổ/khóa tồn). |
| `POST` | `/api/InventoryBalance/locations/assign` | `inventory.stock.adjust` | Gán hoặc chuyển toàn bộ/một phần tồn khả dụng của SKU sang kệ đích trong cùng kho (`UPDLOCK, HOLDLOCK` ACID, hỗ trợ tùy chọn `stockUnitRef` để tách biệt tuyệt đối đơn vị tính, bảo vệ `QtyAllocated`/`QtyBlocked` và tính lại giá vốn bình quân gia quyền `MWAC` khi gộp kệ). |

---

## 3. Data Contract — `SpecificationsJson` (Rich Profile Envelope v2)

```json
{
  "cpu": "Intel Core i3-12100F",
  "ram": "16GB DDR4 3200MHz",
  "_richProfile": {
    "version": 2,
    "highlights": ["Bảo hành chính hãng từng linh kiện 36 tháng"],
    "specGroups": [
      {
        "groupName": "Hiệu năng & Nền tảng",
        "items": [{ "key": "cpu", "label": "CPU", "value": "Intel Core i3-12100F", "isPublic": true }]
      }
    ],
    "repeatingTables": [
      {
        "id": "pc_bom_components",
        "title": "Bảng Cấu Hình Chi Tiết Từng Linh Kiện",
        "columns": ["Hạng mục", "Tên linh kiện", "Tình trạng", "Bảo hành"],
        "rows": [["CPU", "Intel Core i3-12100F", "Mới 100%", "36 tháng"]]
      }
    ],
    "richBlocks": [
      { "id": "b1", "type": "heading", "title": "Đánh giá chi tiết" },
      { "id": "b2", "type": "image_text", "layout": "image-left", "title": "...", "body": "...", "imageUrl": "https://...", "imageCaption": "..." }
    ],
    "galleryImages": [
      { "url": "https://...", "caption": "Góc chính diện", "tag": "PRIMARY", "isPrimary": true }
    ],
    "sizeGuide": { "title": "...", "note": "...", "rows": [] },
    "policies": { "warrantySummary": "...", "exchangePolicy": "...", "shippingNote": "...", "careInstructions": "..." },
    "defaultWarehouseBin": { "warehouseCode": "WH-PC", "locationCode": "KHU-A-KE01-T2", "locationNote": "Nội bộ" },
    "storefrontMeta": { "showOnStorefront": true, "badgeText": "PC Lắp Sẵn" }
  }
}
```

---

## 4. Hướng dẫn Áp dụng Migration CSDL
Chạy tệp SQL idempotent trên SQL Server (tuân thủ 100% kiến trúc Stored Procedure — `CONTRACT02`, không có inline T-SQL trong mã C#):
- [20261202_ProductModuleUpgrade_Idempotent.sql](file:///E:/SRC_TOOL/AI-Agent-Studio-v0.3-src/AI-Agent-Studio-v03/data/runs/8ae240c5540443b5befd922b75b53e6c/workspace/docs/database/migrations/20261202_ProductModuleUpgrade_Idempotent.sql)
- Danh mục đối tượng CSDL được tạo mới / cập nhật (idempotent, tương thích `sqlcmd` mặc định không cần cờ `-I` nhờ tường minh `SET ANSI_NULLS ON` & `SET QUOTED_IDENTIFIER ON` ở đầu mỗi batch):
  - **`Shop_CatalogDb`**: Bảng `cat.StorefrontDisplayConfigs`, index `UX_StorefrontDisplayConfigs_Org_Industry`, index `IX_ProductImages_Product_Active_Order` (tự bỏ qua nếu runtime đã có sẵn `IX_cat_ProductImages_Product_Order`), và 6 SP (`cat.usp_ProductImage_GetByProduct`, `cat.usp_ProductImage_Add`, `cat.usp_ProductImage_Reorder` có kiểm tra `ISJSON`/mảng và khử trùng lặp GUID, `cat.usp_ProductImage_Deactivate`, `cat.usp_StorefrontDisplayConfig_Get`, `cat.usp_StorefrontDisplayConfig_Upsert`).
  - **`Shop_InventoryDb`**: Index `IX_StorageLocations_Warehouse_Active_Code`, `IX_InventoryBalances_Org_ProductRef`, và 5 SP (`inv.usp_StorageLocation_GetAll`, `inv.usp_StorageLocation_Upsert` kiểm tra `ParentLocationId` cùng kho/chống tự tham chiếu và trả số liệu `SkuCount`/`TotalQtyOnHand` thực tế, `inv.usp_ProductLocation_GetByRef`, `inv.usp_Warehouse_GetCodeById`, `inv.usp_InventoryBalance_AssignLocation` tách biệt tuyệt đối theo `StockUnitRef`, kiểm tra `QtyReserved`/`QtyAllocated`/`QtyBlocked` đầy đủ và tính lại `AvgCost` MWAC khi gộp kệ).
- Toàn bộ hoạt động trên các bảng hiện hữu `cat.ProductImages`, `inv.StorageLocations`, `inv.InventoryBalances` (`VERIFIED_RUNTIME`) không phá vỡ cấu trúc bảng cũ và không có lệnh DDL hủy dữ liệu.
