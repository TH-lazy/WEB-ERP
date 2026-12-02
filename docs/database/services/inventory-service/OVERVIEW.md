# InventoryService — Service & Database Overview (`SVC-INVENTORY`)

## 1. Service Overview
- **Service ID:** `SVC-INVENTORY` | **Tên Service:** `InventoryService` | **Port:** `:5165`
- **Project Path:** `API/INVENTORY_SERVICE/InventoryService/InventoryService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** None
- **Source Metrics:** 6 file C# · 17 Models/DTOs · 26 HTTP Endpoints · 26 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý kho hàng, vị trí lưu trữ, số dư tồn kho (OnHand/Reserved/Available/AvgCost MWAC), chứng từ nhập/xuất/điều chuyển/kiểm kê/điều chỉnh, giữ chỗ tồn kho (Reserve/Release/Issue), theo dõi Serial/IMEI và Lô/Hạn sử dụng (FEFO).

## 3. Bounded Context
**Warehouse Inventory, Stock Ledger, Reservation, MWAC Valuation, Serial/IMEI & FEFO Lots** — Quyền sở hữu: **Owner (Source of Truth for Stock); Replica Consumer for CatalogVariantSnapshots & inv.Organizations**.

## 4. Database Overview
- **Database ID:** `DB-INVENTORY` | **Database Name:** `Shop_InventoryDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `200.00 MB` · Log `456.00 MB`
- **Tổng số đối tượng:** 3 Schemas · **25 Tables** · **427 Columns** · 25 PKs · 43 FKs · 5 UQs · 18 CHECKs · 76 DEFAULTs · **64 Indexes** · **38 SPs** · 2 Views · 1 Functions · 0 Triggers · 2 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `InventoryDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/INVENTORY_SERVICE/InventoryService/Data/InventoryDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| dbo | Schema thuộc Shop_InventoryDb | 1 |
| inv | Schema thuộc Shop_InventoryDb | 22 |
| msg | Schema thuộc Shop_InventoryDb | 2 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-INVENTORY-SYSDIAGRAMS | dbo.sysdiagrams | System Metadata (SSMS Pollution) | No | diagram_id | 5 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-CATALOGVARIANTSNAPSHOTS | inv.CatalogVariantSnapshots | Read Model / Replica Data | No | VariantSnapshotId | 18 | 0 | 5 | 74294 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-DOCUMENTSTATUSLKP | inv.DocumentStatusLkp | Reference Data (Lookup) | No | StatusCode | 4 | 0 | 1 | 4 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-DOCUMENTTYPELKP | inv.DocumentTypeLkp | Reference Data (Lookup) | No | DocumentType | 4 | 0 | 1 | 5 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYBALANCES | inv.InventoryBalances | Transaction Data | Yes | InventoryBalanceId | 38 | 4 | 6 | 55675 | OrganizationId Column (App/SP Filter) | Optimistic Lock (ROWVERSION) | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYDOCUMENTLINES | inv.InventoryDocumentLines | Transaction Data | No | DocumentLineId | 29 | 3 | 3 | 9 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYDOCUMENTS | inv.InventoryDocuments | Transaction Data | Yes | DocumentId | 26 | 5 | 3 | 7 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYLOTS | inv.InventoryLots | Transaction Data | No | LotId | 11 | 0 | 2 | 4 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYREASONCODES | inv.InventoryReasonCodes | Reference Data | No | ReasonCode | 9 | 0 | 1 | 12 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYRESERVATIONHEADERS | inv.InventoryReservationHeaders | Transaction Data | No | ReservationHeaderId | 16 | 3 | 2 | 6 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYRESERVATIONLINES | inv.InventoryReservationLines | Transaction Data | No | ReservationLineId | 28 | 5 | 3 | 7 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYTXNLINES | inv.InventoryTxnLines | Transaction Data | No | InventoryTxnLineId | 43 | 7 | 3 | 8 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-INVENTORYTXNS | inv.InventoryTxns | Transaction Data | No | InventoryTxnId | 27 | 5 | 3 | 9 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-ORGANIZATIONS | inv.Organizations | Master Data (Tenant Root) | Yes | OrganizationId | 13 | 0 | 2 | 11 | OrganizationId Column (App/SP Filter) | Optimistic Lock (ROWVERSION) | VERIFIED_RUNTIME |
| TBL-INVENTORY-PRODUCTUNITCONVERSIONSNAPSHOTS | inv.ProductUnitConversionSnapshots | Read Model / Replica Data | No | ConversionSnapshotId | 16 | 1 | 4 | 10 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-RESERVATIONSTATUSLKP | inv.ReservationStatusLkp | Reference Data (Lookup) | No | StatusCode | 3 | 0 | 1 | 6 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-SERIALITEMS | inv.SerialItems | Transaction Data | No | SerialItemId | 16 | 0 | 2 | 3 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-STOCKADJUSTMENTS | inv.StockAdjustments | Transaction Data | No | AdjustmentId | 14 | 0 | 2 | 0 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-STOCKTAKEHEADERS | inv.StocktakeHeaders | Transaction Data | No | StocktakeHeaderId | 14 | 2 | 2 | 3 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-STOCKTAKELINES | inv.StocktakeLines | Transaction Data | No | StocktakeLineId | 23 | 5 | 2 | 3 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-STOCKTRANSFERS | inv.StockTransfers | Transaction Data | No | TransferId | 14 | 0 | 2 | 0 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-STORAGELOCATIONS | inv.StorageLocations | Master Data | No | LocationId | 15 | 2 | 3 | 16 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-WAREHOUSES | inv.Warehouses | Master Data | Yes | WarehouseId | 16 | 1 | 3 | 13 | OrganizationId Column (App/SP Filter) | Optimistic Lock (ROWVERSION) | VERIFIED_RUNTIME |
| TBL-INVENTORY-INBOXMESSAGES | msg.InboxMessages | Integration Data (Inbox) | No | InboxMessageId | 11 | 0 | 3 | 15 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-INVENTORY-OUTBOXMESSAGES | msg.OutboxMessages | Integration Data (Outbox) | No | OutboxMessageId | 14 | 0 | 3 | 19 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
