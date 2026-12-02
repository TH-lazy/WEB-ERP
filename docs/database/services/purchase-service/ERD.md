# PurchaseService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_PurchaseDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    pur_PurchaseOrderLines {
        uniqueidentifier PoLineId PK
        uniqueidentifier PurchaseOrderId FK
        int LineNumber
        uniqueidentifier ProductRef
        uniqueidentifier VariantRef
    }
    pur_PurchaseOrders {
        uniqueidentifier PurchaseOrderId PK
        varchar PoNo
        uniqueidentifier OrganizationId
        varchar WarehouseRef
        uniqueidentifier SupplierId FK
        varchar PoStatus
    }
    pur_SupplierCategories {
        uniqueidentifier CategoryId PK
        varchar CategoryCode
        nvarchar CategoryName
        nvarchar Description
        bit IsActive
    }
    pur_SupplierDebtPayments {
        uniqueidentifier PaymentId PK
        uniqueidentifier SupplierDebtId FK
        decimal PayAmount
        varchar PaymentMethod
        varchar ReferenceNo
    }
    pur_SupplierDebts {
        uniqueidentifier SupplierDebtId PK
        uniqueidentifier OrganizationId
        uniqueidentifier SupplierId FK
        varchar PoNo
        decimal OriginalAmount
        varchar Status
    }
    pur_Suppliers {
        uniqueidentifier SupplierId PK
        varchar SupplierCode
        nvarchar SupplierName
        varchar TaxCode
        nvarchar ContactName
        bit IsActive
        uniqueidentifier CategoryId FK
        uniqueidentifier OrganizationId
    }
    pur_PurchaseOrders ||--}| pur_PurchaseOrderLines : "PurchaseOrderId"
    pur_Suppliers ||--}| pur_PurchaseOrders : "SupplierId"
    pur_SupplierDebts ||--}| pur_SupplierDebtPayments : "SupplierDebtId"
    pur_Suppliers ||--}| pur_SupplierDebts : "SupplierId"
    pur_SupplierCategories ||--o{ pur_Suppliers : "CategoryId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (5 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| pur.PurchaseOrderLines | PurchaseOrderId | pur.PurchaseOrders | PurchaseOrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| pur.PurchaseOrders | SupplierId | pur.Suppliers | SupplierId | 1..N : 1 | No | Physical FK | NO_ACTION |
| pur.SupplierDebtPayments | SupplierDebtId | pur.SupplierDebts | SupplierDebtId | 1..N : 1 | No | Physical FK | NO_ACTION |
| pur.SupplierDebts | SupplierId | pur.Suppliers | SupplierId | 1..N : 1 | No | Physical FK | NO_ACTION |
| pur.Suppliers | CategoryId | pur.SupplierCategories | CategoryId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
