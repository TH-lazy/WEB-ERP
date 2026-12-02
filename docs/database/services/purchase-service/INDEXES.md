# PurchaseService — 15. Index Specification (`Shop_PurchaseDb`)

> Tổng số Index đã xác minh: **10** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_pur_PoLines | pur.PurchaseOrderLines | PoLineId | - | PoLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_pur_PurchaseOrders | pur.PurchaseOrders | PurchaseOrderId | - | PurchaseOrderId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_pur_PO_No | pur.PurchaseOrders | PoNo | - | PoNo ASC | YES | - | Unique Constraint Enforcement | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_pur_PO_Status_Created | pur.PurchaseOrders | PoStatus, CreatedAtUtc | - | PoStatus ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_pur_SupplierCategories | pur.SupplierCategories | CategoryId | - | CategoryId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_pur_SupCat_Code | pur.SupplierCategories | CategoryCode | - | CategoryCode ASC | YES | - | Unique Constraint Enforcement | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_pur_SupplierDebtPayments | pur.SupplierDebtPayments | PaymentId | - | PaymentId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_pur_SupplierDebts | pur.SupplierDebts | SupplierDebtId | - | SupplierDebtId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_pur_Suppliers | pur.Suppliers | SupplierId | - | SupplierId ASC | YES | - | Primary Key Clustered/Lookup | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_pur_Suppliers_Code | pur.Suppliers | SupplierCode | - | SupplierCode ASC | YES | - | Unique Constraint Enforcement | Shop_PurchaseDb.sys.indexes (VERIFIED_RUNTIME) |
