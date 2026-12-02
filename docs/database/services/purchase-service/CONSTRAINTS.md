# PurchaseService — 14. Constraint Specification (`Shop_PurchaseDb`)

> Tổng số ràng buộc đã xác minh: **39** (PK: 6, FK: 5, UNIQUE: 3, CHECK: 1, DEFAULT: 24).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_pur_PoLines | PK | pur.PurchaseOrderLines | PoLineId | - | - | - | - | PK (PoLineId) [CLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_pur_PurchaseOrders | PK | pur.PurchaseOrders | PurchaseOrderId | - | - | - | - | PK (PurchaseOrderId) [CLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_pur_PO_No | UNIQUE | pur.PurchaseOrders | PoNo | - | - | - | - | UNIQUE (PoNo) [NONCLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_pur_SupplierCategories | PK | pur.SupplierCategories | CategoryId | - | - | - | - | PK (CategoryId) [CLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_pur_SupCat_Code | UNIQUE | pur.SupplierCategories | CategoryCode | - | - | - | - | UNIQUE (CategoryCode) [NONCLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_pur_SupplierDebtPayments | PK | pur.SupplierDebtPayments | PaymentId | - | - | - | - | PK (PaymentId) [CLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_pur_SupplierDebts | PK | pur.SupplierDebts | SupplierDebtId | - | - | - | - | PK (SupplierDebtId) [CLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_pur_Suppliers | PK | pur.Suppliers | SupplierId | - | - | - | - | PK (SupplierId) [CLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_pur_Suppliers_Code | UNIQUE | pur.Suppliers | SupplierCode | - | - | - | - | UNIQUE (SupplierCode) [NONCLUSTERED] | Shop_PurchaseDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK_pur_PoLines_PO | FK | pur.PurchaseOrderLines | PurchaseOrderId | pur.PurchaseOrders | PurchaseOrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (PurchaseOrderId) REFERENCES pur.PurchaseOrders(PurchaseOrderId) ON DELETE NO_ACTION | Shop_PurchaseDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_pur_PO_Supplier | FK | pur.PurchaseOrders | SupplierId | pur.Suppliers | SupplierId | NO_ACTION | NO_ACTION | FOREIGN KEY (SupplierId) REFERENCES pur.Suppliers(SupplierId) ON DELETE NO_ACTION | Shop_PurchaseDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_pur_SupplierDebtPay_Debt | FK | pur.SupplierDebtPayments | SupplierDebtId | pur.SupplierDebts | SupplierDebtId | NO_ACTION | NO_ACTION | FOREIGN KEY (SupplierDebtId) REFERENCES pur.SupplierDebts(SupplierDebtId) ON DELETE NO_ACTION | Shop_PurchaseDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_pur_SupplierDebts_Supplier | FK | pur.SupplierDebts | SupplierId | pur.Suppliers | SupplierId | NO_ACTION | NO_ACTION | FOREIGN KEY (SupplierId) REFERENCES pur.Suppliers(SupplierId) ON DELETE NO_ACTION | Shop_PurchaseDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_pur_Suppliers_Category | FK | pur.Suppliers | CategoryId | pur.SupplierCategories | CategoryId | NO_ACTION | NO_ACTION | FOREIGN KEY (CategoryId) REFERENCES pur.SupplierCategories(CategoryId) ON DELETE NO_ACTION | Shop_PurchaseDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| CK_pur_PoLines_Qty | CHECK | pur.PurchaseOrderLines | OrderedQty | - | - | - | - | ([OrderedQty]>(0)) | Shop_PurchaseDb.sys.check_constraints (VERIFIED_RUNTIME) |
| DF__PurchaseO__UnitC__32E0915F | DEFAULT | pur.PurchaseOrderLines | UnitCodeSnapshot | - | - | - | - | DEFAULT ('PCS') | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PurchaseO__Recei__34C8D9D1 | DEFAULT | pur.PurchaseOrderLines | ReceivedQty | - | - | - | - | DEFAULT ((0)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PurchaseO__PoSta__2D27B809 | DEFAULT | pur.PurchaseOrders | PoStatus | - | - | - | - | DEFAULT ('DRAFT') | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PurchaseO__Total__2E1BDC42 | DEFAULT | pur.PurchaseOrders | TotalAmount | - | - | - | - | DEFAULT ((0)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PurchaseO__Creat__2F10007B | DEFAULT | pur.PurchaseOrders | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierC__IsAct__503BEA1C | DEFAULT | pur.SupplierCategories | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierC__Creat__51300E55 | DEFAULT | pur.SupplierCategories | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_pur_SupCat_DisplayOrder | DEFAULT | pur.SupplierCategories | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierD__Payme__22401542 | DEFAULT | pur.SupplierDebtPayments | PaymentId | - | - | - | - | DEFAULT (newid()) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierD__Payme__24285DB4 | DEFAULT | pur.SupplierDebtPayments | PaymentMethod | - | - | - | - | DEFAULT ('BANK_TRANSFER') | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierD__PaidA__251C81ED | DEFAULT | pur.SupplierDebtPayments | PaidAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierD__Suppl__1B9317B3 | DEFAULT | pur.SupplierDebts | SupplierDebtId | - | - | - | - | DEFAULT (newid()) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierD__PaidA__1D7B6025 | DEFAULT | pur.SupplierDebts | PaidAmount | - | - | - | - | DEFAULT ((0)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierD__Statu__1E6F845E | DEFAULT | pur.SupplierDebts | Status | - | - | - | - | DEFAULT ('OPEN') | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SupplierD__Creat__1F63A897 | DEFAULT | pur.SupplierDebts | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Suppliers__Payme__25869641 | DEFAULT | pur.Suppliers | PaymentTermDays | - | - | - | - | DEFAULT ((30)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Suppliers__Credi__267ABA7A | DEFAULT | pur.Suppliers | CreditLimit | - | - | - | - | DEFAULT ((0)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Suppliers__IsAct__276EDEB3 | DEFAULT | pur.Suppliers | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Suppliers__Creat__286302EC | DEFAULT | pur.Suppliers | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_pur_Suppliers_Rating | DEFAULT | pur.Suppliers | Rating | - | - | - | - | DEFAULT ((4.8)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_pur_Sup_LeadTime | DEFAULT | pur.Suppliers | LeadTimeDays | - | - | - | - | DEFAULT ((3)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_pur_Sup_MinOrder | DEFAULT | pur.Suppliers | MinOrderValue | - | - | - | - | DEFAULT ((0)) | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_pur_Sup_PayMethod | DEFAULT | pur.Suppliers | DefaultPaymentMethod | - | - | - | - | DEFAULT ('BANK_TRANSFER') | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_pur_Sup_CoopStatus | DEFAULT | pur.Suppliers | CooperationStatus | - | - | - | - | DEFAULT ('ACTIVE') | Shop_PurchaseDb.sys.default_constraints (VERIFIED_RUNTIME) |
