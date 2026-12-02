# InventoryService — 15. Index Specification (`Shop_InventoryDb`)

> Tổng số Index đã xác minh: **64** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK__sysdiagr__C2B05B612928A8E7 | dbo.sysdiagrams | diagram_id | - | diagram_id ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UK_principal_name | dbo.sysdiagrams | principal_id, name | - | principal_id ASC, name ASC | YES | - | Unique Constraint Enforcement | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_CatalogVariantSnapshots | inv.CatalogVariantSnapshots | VariantSnapshotId | - | VariantSnapshotId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_CatalogVariantSnapshots_ProductVariantId | inv.CatalogVariantSnapshots | ProductVariantId | - | ProductVariantId ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_CatalogVariantSnapshots_ProductId | inv.CatalogVariantSnapshots | ProductId | - | ProductId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_CatalogVariantSnapshots_Barcode | inv.CatalogVariantSnapshots | Barcode | - | Barcode ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_CatalogVariantSnapshots_SKU | inv.CatalogVariantSnapshots | SKU | - | SKU ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__Document__6A7B44FD22E6AADA | inv.DocumentStatusLkp | StatusCode | - | StatusCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_DocumentTypeLkp | inv.DocumentTypeLkp | DocumentType | - | DocumentType ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryBalances | inv.InventoryBalances | InventoryBalanceId | - | InventoryBalanceId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_InventoryBalances_Key | inv.InventoryBalances | WarehouseId, LocationKey, VariantRef, StockUnitRef | - | WarehouseId ASC, LocationKey ASC, VariantRef ASC, StockUnitRef ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InventoryBalances_Organization_Variant | inv.InventoryBalances | OrganizationId, VariantRef | QtyOnHand, QtyReserved, QtyInbound, LastTxnDateUtc | OrganizationId ASC, VariantRef ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InventoryBalances_VariantSnapshotId | inv.InventoryBalances | VariantSnapshotId | - | VariantSnapshotId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_inv_Balances_Wh_Sku | inv.InventoryBalances | WarehouseId, SKUCodeSnapshot | VariantRef, QtyOnHand, QtyReserved, QtyAvailable, AvgCost | WarehouseId ASC, SKUCodeSnapshot ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_inv_Balances_LowStock | inv.InventoryBalances | QtyAvailable | WarehouseId, VariantRef, SKUCodeSnapshot, ProductNameSnapshot | QtyAvailable ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryDocumentLines | inv.InventoryDocumentLines | DocumentLineId | - | DocumentLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_InventoryDocumentLines_Document_LineNumber | inv.InventoryDocumentLines | DocumentId, LineNumber | - | DocumentId ASC, LineNumber ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InventoryDocumentLines_VariantRef | inv.InventoryDocumentLines | VariantRef | - | VariantRef ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryDocuments | inv.InventoryDocuments | DocumentId | - | DocumentId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_InventoryDocuments_DocumentNo | inv.InventoryDocuments | DocumentNo | - | DocumentNo ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_inv_Documents_CreatedDesc | inv.InventoryDocuments | CreatedAt, DocumentId | DocumentNo, DocumentType, DocumentStatus, WarehouseId | CreatedAt DESC, DocumentId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_inv_InventoryLots | inv.InventoryLots | LotId | - | LotId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_inv_InventoryLots_Wh_Var_Lot | inv.InventoryLots | WarehouseId, VariantRef, LotNumber | - | WarehouseId ASC, VariantRef ASC, LotNumber ASC | YES | - | Unique Constraint Enforcement | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryReasonCodes | inv.InventoryReasonCodes | ReasonCode | - | ReasonCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryReservationHeaders | inv.InventoryReservationHeaders | ReservationHeaderId | - | ReservationHeaderId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_InventoryReservationHeaders_ReservationCode | inv.InventoryReservationHeaders | ReservationCode | - | ReservationCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryReservationLines | inv.InventoryReservationLines | ReservationLineId | - | ReservationLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_InventoryReservationLines_Header_LineNumber | inv.InventoryReservationLines | ReservationHeaderId, LineNumber | - | ReservationHeaderId ASC, LineNumber ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InventoryReservationLines_VariantRef_Status | inv.InventoryReservationLines | VariantRef, Status | ReservedStockQty, ConsumedQty, ReleasedQty | VariantRef ASC, Status ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryTxnLines | inv.InventoryTxnLines | InventoryTxnLineId | - | InventoryTxnLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InventoryTxnLines_InventoryTxnId | inv.InventoryTxnLines | InventoryTxnId | - | InventoryTxnId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InventoryTxnLines_VariantRef_Warehouse | inv.InventoryTxnLines | VariantRef, WarehouseId | QtyIn, QtyOut, QtyReservedDelta, CreatedAt | VariantRef ASC, WarehouseId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InventoryTxns | inv.InventoryTxns | InventoryTxnId | - | InventoryTxnId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_InventoryTxns_TxnCode | inv.InventoryTxns | TxnCode | - | TxnCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InventoryTxns_TxnDateUtc | inv.InventoryTxns | TxnDateUtc | - | TxnDateUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_Organizations | inv.Organizations | OrganizationId | - | OrganizationId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_Organizations_OrganizationCode | inv.Organizations | OrganizationCode | - | OrganizationCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductUnitConversionSnapshots | inv.ProductUnitConversionSnapshots | ConversionSnapshotId | - | ConversionSnapshotId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_ProductUnitConversionSnapshots_Product_From_To | inv.ProductUnitConversionSnapshots | ProductId, VariantSnapshotId, FromUnitRef, ToUnitRef | - | ProductId ASC, VariantSnapshotId ASC, FromUnitRef ASC, ToUnitRef ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ProductUnitConversionSnapshots_ProductId | inv.ProductUnitConversionSnapshots | ProductId | - | ProductId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ProductUnitConversionSnapshots_VariantSnapshotId | inv.ProductUnitConversionSnapshots | VariantSnapshotId | - | VariantSnapshotId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ReservationStatusLkp | inv.ReservationStatusLkp | StatusCode | - | StatusCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_inv_SerialItems | inv.SerialItems | SerialItemId | - | SerialItemId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_inv_SerialItems_No | inv.SerialItems | SerialNo | - | SerialNo ASC | YES | - | Unique Constraint Enforcement | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_inv_StockAdjustments | inv.StockAdjustments | AdjustmentId | - | AdjustmentId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_inv_StockAdjustments_No | inv.StockAdjustments | AdjustmentNo | - | AdjustmentNo ASC | YES | - | Unique Constraint Enforcement | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_StocktakeHeaders | inv.StocktakeHeaders | StocktakeHeaderId | - | StocktakeHeaderId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_StocktakeHeaders_StocktakeCode | inv.StocktakeHeaders | StocktakeCode | - | StocktakeCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_StocktakeLines | inv.StocktakeLines | StocktakeLineId | - | StocktakeLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_StocktakeLines_Header_LineNumber | inv.StocktakeLines | StocktakeHeaderId, LineNumber | - | StocktakeHeaderId ASC, LineNumber ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_inv_StockTransfers | inv.StockTransfers | TransferId | - | TransferId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_inv_StockTransfers_No | inv.StockTransfers | TransferNo | - | TransferNo ASC | YES | - | Unique Constraint Enforcement | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_StorageLocations | inv.StorageLocations | LocationId | - | LocationId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_StorageLocations_Warehouse_LocationCode | inv.StorageLocations | WarehouseId, LocationCode | - | WarehouseId ASC, LocationCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_StorageLocations_WarehouseId | inv.StorageLocations | WarehouseId | - | WarehouseId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_Warehouses | inv.Warehouses | WarehouseId | - | WarehouseId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_Warehouses_WarehouseCode | inv.Warehouses | WarehouseCode | - | WarehouseCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_Warehouses_OrganizationId | inv.Warehouses | OrganizationId | - | OrganizationId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_InboxMessages | msg.InboxMessages | InboxMessageId | - | InboxMessageId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_InboxMessages_MessageId_ConsumerName | msg.InboxMessages | MessageId, ConsumerName | - | MessageId ASC, ConsumerName ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_InboxMessages_Status_ReceivedOnUtc | msg.InboxMessages | Status, ReceivedOnUtc | - | Status ASC, ReceivedOnUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_OutboxMessages | msg.OutboxMessages | OutboxMessageId | - | OutboxMessageId ASC | YES | - | Primary Key Clustered/Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_OutboxMessages_MessageId | msg.OutboxMessages | MessageId | - | MessageId ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_OutboxMessages_Status_OccurredOnUtc | msg.OutboxMessages | Status, OccurredOnUtc | - | Status ASC, OccurredOnUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_InventoryDb.sys.indexes (VERIFIED_RUNTIME) |
