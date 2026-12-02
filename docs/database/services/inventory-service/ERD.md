# InventoryService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_InventoryDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    inv_CatalogVariantSnapshots {
        uniqueidentifier VariantSnapshotId PK
        uniqueidentifier ProductId
        uniqueidentifier ProductVariantId
        varchar ProductCode
        varchar VariantCode
        bit IsActive
    }
    inv_DocumentStatusLkp {
        varchar StatusCode PK
        nvarchar StatusName
        bit IsFinal
        bit IsEditable
    }
    inv_DocumentTypeLkp {
        varchar DocumentType PK
        nvarchar DocumentTypeName
        varchar Direction
        bit IsActive
    }
    inv_InventoryBalances {
        uniqueidentifier InventoryBalanceId PK
        uniqueidentifier OrganizationId FK
        uniqueidentifier WarehouseId FK
        uniqueidentifier LocationId FK
        uniqueidentifier VariantSnapshotId FK
        timestamp RowVer
    }
    inv_InventoryDocumentLines {
        uniqueidentifier DocumentLineId PK
        uniqueidentifier DocumentId FK
        int LineNumber
        uniqueidentifier VariantSnapshotId FK
        uniqueidentifier ConversionSnapshotId FK
    }
    inv_InventoryDocuments {
        uniqueidentifier DocumentId PK
        varchar DocumentNo
        varchar DocumentType FK
        varchar DocumentStatus
        uniqueidentifier OrganizationId FK
        uniqueidentifier WarehouseId FK
        uniqueidentifier FromWarehouseId FK
        uniqueidentifier ToWarehouseId FK
    }
    inv_InventoryLots {
        uniqueidentifier LotId PK
        uniqueidentifier OrganizationId
        uniqueidentifier WarehouseId
        uniqueidentifier VariantRef
        varchar SkuCode
    }
    inv_InventoryReasonCodes {
        varchar ReasonCode PK
        nvarchar ReasonName
        varchar ReasonGroup
        bit AllowPositiveQty
        bit AllowNegativeQty
        bit IsActive
    }
    inv_InventoryReservationHeaders {
        uniqueidentifier ReservationHeaderId PK
        varchar ReservationCode
        uniqueidentifier OrganizationId FK
        uniqueidentifier WarehouseId FK
        varchar RefType
        varchar Status FK
    }
    inv_InventoryReservationLines {
        uniqueidentifier ReservationLineId PK
        uniqueidentifier ReservationHeaderId FK
        int LineNumber
        uniqueidentifier LocationId FK
        uniqueidentifier VariantSnapshotId FK
        uniqueidentifier ConversionSnapshotId FK
        varchar Status FK
    }
    inv_InventoryTxnLines {
        uniqueidentifier InventoryTxnLineId PK
        uniqueidentifier InventoryTxnId FK
        uniqueidentifier DocumentLineId FK
        int LineNumber
        uniqueidentifier OrganizationId FK
        uniqueidentifier WarehouseId FK
        uniqueidentifier LocationId FK
        uniqueidentifier VariantSnapshotId FK
        uniqueidentifier ConversionSnapshotId FK
    }
    inv_InventoryTxns {
        uniqueidentifier InventoryTxnId PK
        varchar TxnCode
        varchar TxnType
        varchar TxnSubType
        varchar TxnStatus
        varchar ReasonCode FK
        uniqueidentifier OrganizationId FK
        uniqueidentifier SourceWarehouseId FK
        uniqueidentifier TargetWarehouseId FK
        uniqueidentifier DocumentId FK
    }
    inv_Organizations {
        uniqueidentifier OrganizationId PK
        varchar OrganizationCode
        nvarchar OrganizationName
        varchar TaxCode
        nvarchar AddressLine
        bit IsActive
        timestamp RowVer
    }
    inv_ProductUnitConversionSnapshots {
        uniqueidentifier ConversionSnapshotId PK
        uniqueidentifier ProductId
        uniqueidentifier VariantSnapshotId FK
        uniqueidentifier FromUnitRef
        uniqueidentifier ToUnitRef
        bit IsActive
    }
    inv_ReservationStatusLkp {
        varchar StatusCode PK
        nvarchar StatusName
        bit IsFinal
    }
    inv_SerialItems {
        uniqueidentifier SerialItemId PK
        uniqueidentifier OrganizationId
        uniqueidentifier WarehouseId
        uniqueidentifier VariantRef
        varchar SkuCode
    }
    inv_StockAdjustments {
        uniqueidentifier AdjustmentId PK
        varchar AdjustmentNo
        uniqueidentifier OrganizationId
        uniqueidentifier WarehouseId
        uniqueidentifier VariantRef
        varchar Status
    }
    inv_StocktakeHeaders {
        uniqueidentifier StocktakeHeaderId PK
        varchar StocktakeCode
        uniqueidentifier OrganizationId FK
        uniqueidentifier WarehouseId FK
        datetime2 StocktakeDateUtc
        varchar Status
    }
    inv_StocktakeLines {
        uniqueidentifier StocktakeLineId PK
        uniqueidentifier StocktakeHeaderId FK
        int LineNumber
        uniqueidentifier OrganizationId FK
        uniqueidentifier WarehouseId FK
        uniqueidentifier LocationId FK
        uniqueidentifier VariantSnapshotId FK
    }
    inv_StockTransfers {
        uniqueidentifier TransferId PK
        varchar TransferNo
        uniqueidentifier OrganizationId
        uniqueidentifier FromWarehouseId
        uniqueidentifier ToWarehouseId
    }
    inv_StorageLocations {
        uniqueidentifier LocationId PK
        uniqueidentifier WarehouseId FK
        varchar LocationCode
        nvarchar LocationName
        varchar LocationType
        uniqueidentifier ParentLocationId FK
        bit IsActive
    }
    inv_Warehouses {
        uniqueidentifier WarehouseId PK
        uniqueidentifier OrganizationId FK
        varchar WarehouseCode
        nvarchar WarehouseName
        varchar WarehouseType
        bit IsActive
        timestamp RowVer
    }
    msg_InboxMessages {
        bigint InboxMessageId PK
        uniqueidentifier MessageId
        varchar EventName
        varchar ConsumerName
        uniqueidentifier CorrelationId
        varchar Status
    }
    msg_OutboxMessages {
        bigint OutboxMessageId PK
        uniqueidentifier MessageId
        varchar EventName
        varchar AggregateType
        varchar AggregateId
        varchar Status
    }
    inv_StorageLocations ||--o{ inv_InventoryBalances : "LocationId"
    inv_Organizations ||--}| inv_InventoryBalances : "OrganizationId"
    inv_CatalogVariantSnapshots ||--}| inv_InventoryBalances : "VariantSnapshotId"
    inv_Warehouses ||--}| inv_InventoryBalances : "WarehouseId"
    inv_ProductUnitConversionSnapshots ||--o{ inv_InventoryDocumentLines : "ConversionSnapshotId"
    inv_InventoryDocuments ||--}| inv_InventoryDocumentLines : "DocumentId"
    inv_CatalogVariantSnapshots ||--}| inv_InventoryDocumentLines : "VariantSnapshotId"
    inv_DocumentTypeLkp ||--}| inv_InventoryDocuments : "DocumentType"
    inv_Warehouses ||--o{ inv_InventoryDocuments : "FromWarehouseId"
    inv_Organizations ||--}| inv_InventoryDocuments : "OrganizationId"
    inv_Warehouses ||--o{ inv_InventoryDocuments : "ToWarehouseId"
    inv_Warehouses ||--o{ inv_InventoryDocuments : "WarehouseId"
    inv_Organizations ||--}| inv_InventoryReservationHeaders : "OrganizationId"
    inv_ReservationStatusLkp ||--}| inv_InventoryReservationHeaders : "Status"
    inv_Warehouses ||--}| inv_InventoryReservationHeaders : "WarehouseId"
    inv_ProductUnitConversionSnapshots ||--o{ inv_InventoryReservationLines : "ConversionSnapshotId"
    inv_InventoryReservationHeaders ||--}| inv_InventoryReservationLines : "ReservationHeaderId"
    inv_StorageLocations ||--o{ inv_InventoryReservationLines : "LocationId"
    inv_ReservationStatusLkp ||--}| inv_InventoryReservationLines : "Status"
    inv_CatalogVariantSnapshots ||--}| inv_InventoryReservationLines : "VariantSnapshotId"
    inv_ProductUnitConversionSnapshots ||--o{ inv_InventoryTxnLines : "ConversionSnapshotId"
    inv_InventoryDocumentLines ||--o{ inv_InventoryTxnLines : "DocumentLineId"
    inv_InventoryTxns ||--}| inv_InventoryTxnLines : "InventoryTxnId"
    inv_StorageLocations ||--o{ inv_InventoryTxnLines : "LocationId"
    inv_Organizations ||--}| inv_InventoryTxnLines : "OrganizationId"
    inv_CatalogVariantSnapshots ||--}| inv_InventoryTxnLines : "VariantSnapshotId"
    inv_Warehouses ||--}| inv_InventoryTxnLines : "WarehouseId"
    inv_InventoryDocuments ||--o{ inv_InventoryTxns : "DocumentId"
    inv_Organizations ||--}| inv_InventoryTxns : "OrganizationId"
    inv_InventoryReasonCodes ||--}| inv_InventoryTxns : "ReasonCode"
    inv_Warehouses ||--o{ inv_InventoryTxns : "SourceWarehouseId"
    inv_Warehouses ||--o{ inv_InventoryTxns : "TargetWarehouseId"
    inv_CatalogVariantSnapshots ||--o{ inv_ProductUnitConversionSnapshots : "VariantSnapshotId"
    inv_Organizations ||--}| inv_StocktakeHeaders : "OrganizationId"
    inv_Warehouses ||--}| inv_StocktakeHeaders : "WarehouseId"
    inv_StocktakeHeaders ||--}| inv_StocktakeLines : "StocktakeHeaderId"
    inv_StorageLocations ||--o{ inv_StocktakeLines : "LocationId"
    inv_Organizations ||--}| inv_StocktakeLines : "OrganizationId"
    inv_CatalogVariantSnapshots ||--}| inv_StocktakeLines : "VariantSnapshotId"
    inv_Warehouses ||--}| inv_StocktakeLines : "WarehouseId"
    inv_StorageLocations ||--o{ inv_StorageLocations : "ParentLocationId"
    inv_Warehouses ||--}| inv_StorageLocations : "WarehouseId"
    inv_Organizations ||--}| inv_Warehouses : "OrganizationId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (43 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| inv.InventoryBalances | LocationId | inv.StorageLocations | LocationId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryBalances | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryBalances | VariantSnapshotId | inv.CatalogVariantSnapshots | VariantSnapshotId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryBalances | WarehouseId | inv.Warehouses | WarehouseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryDocumentLines | ConversionSnapshotId | inv.ProductUnitConversionSnapshots | ConversionSnapshotId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryDocumentLines | DocumentId | inv.InventoryDocuments | DocumentId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryDocumentLines | VariantSnapshotId | inv.CatalogVariantSnapshots | VariantSnapshotId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryDocuments | DocumentType | inv.DocumentTypeLkp | DocumentType | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryDocuments | FromWarehouseId | inv.Warehouses | WarehouseId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryDocuments | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryDocuments | ToWarehouseId | inv.Warehouses | WarehouseId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryDocuments | WarehouseId | inv.Warehouses | WarehouseId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryReservationHeaders | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryReservationHeaders | Status | inv.ReservationStatusLkp | StatusCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryReservationHeaders | WarehouseId | inv.Warehouses | WarehouseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryReservationLines | ConversionSnapshotId | inv.ProductUnitConversionSnapshots | ConversionSnapshotId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryReservationLines | ReservationHeaderId | inv.InventoryReservationHeaders | ReservationHeaderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryReservationLines | LocationId | inv.StorageLocations | LocationId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryReservationLines | Status | inv.ReservationStatusLkp | StatusCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryReservationLines | VariantSnapshotId | inv.CatalogVariantSnapshots | VariantSnapshotId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryTxnLines | ConversionSnapshotId | inv.ProductUnitConversionSnapshots | ConversionSnapshotId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryTxnLines | DocumentLineId | inv.InventoryDocumentLines | DocumentLineId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryTxnLines | InventoryTxnId | inv.InventoryTxns | InventoryTxnId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryTxnLines | LocationId | inv.StorageLocations | LocationId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryTxnLines | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryTxnLines | VariantSnapshotId | inv.CatalogVariantSnapshots | VariantSnapshotId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryTxnLines | WarehouseId | inv.Warehouses | WarehouseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryTxns | DocumentId | inv.InventoryDocuments | DocumentId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryTxns | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryTxns | ReasonCode | inv.InventoryReasonCodes | ReasonCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.InventoryTxns | SourceWarehouseId | inv.Warehouses | WarehouseId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.InventoryTxns | TargetWarehouseId | inv.Warehouses | WarehouseId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.ProductUnitConversionSnapshots | VariantSnapshotId | inv.CatalogVariantSnapshots | VariantSnapshotId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.StocktakeHeaders | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.StocktakeHeaders | WarehouseId | inv.Warehouses | WarehouseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.StocktakeLines | StocktakeHeaderId | inv.StocktakeHeaders | StocktakeHeaderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.StocktakeLines | LocationId | inv.StorageLocations | LocationId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.StocktakeLines | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.StocktakeLines | VariantSnapshotId | inv.CatalogVariantSnapshots | VariantSnapshotId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.StocktakeLines | WarehouseId | inv.Warehouses | WarehouseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.StorageLocations | ParentLocationId | inv.StorageLocations | LocationId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| inv.StorageLocations | WarehouseId | inv.Warehouses | WarehouseId | 1..N : 1 | No | Physical FK | NO_ACTION |
| inv.Warehouses | OrganizationId | inv.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
