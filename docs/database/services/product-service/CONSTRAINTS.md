# ProductService — 14. Constraint Specification (`Shop_CatalogDb`)

> Tổng số ràng buộc đã xác minh: **96** (PK: 17, FK: 21, UNIQUE: 1, CHECK: 2, DEFAULT: 55).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_Attribute | PK | cat.Attributes | AttributeId | - | - | - | - | PK (AttributeId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductAttributeValue | PK | cat.AttributeValues | AttributeValueId | - | - | - | - | PK (AttributeValueId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_Brand | PK | cat.Brands | BrandId | - | - | - | - | PK (BrandId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_Category | PK | cat.Categories | CategoryId | - | - | - | - | PK (CategoryId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__PriceSch__527D66125C976527 | PK | cat.PriceSchedules | PriceScheduleId | - | - | - | - | PK (PriceScheduleId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__PricingF__227429A5D4A6C010 | PK | cat.PricingFormulas | FormulaId | - | - | - | - | PK (FormulaId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_AttributeMapping | PK | cat.ProductAttributeMappings | AttributeMappingId | - | - | - | - | PK (AttributeMappingId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductImage | PK | cat.ProductImages | ProductImageId | - | - | - | - | PK (ProductImageId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_Product | PK | cat.Products | ProductId | - | - | - | - | PK (ProductId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductUnitConversions | PK | cat.ProductUnitConversions | ConversionId | - | - | - | - | PK (ConversionId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductVariantAttributeMapping | PK | cat.ProductVariantAttributeMappings | ProductVariantAttributeMappingId | - | - | - | - | PK (ProductVariantAttributeMappingId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductVariantAttributeValue | PK | cat.ProductVariantAttributeValues | ProductVariantAttributeValueId | - | - | - | - | PK (ProductVariantAttributeValueId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductVariantImage | PK | cat.ProductVariantImages | ProductVariantImageId | - | - | - | - | PK (ProductVariantImageId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductVariantPricing | PK | cat.ProductVariantPricing | ProductVariantPricingId | - | - | - | - | PK (ProductVariantPricingId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ProductVariant | PK | cat.ProductVariants | ProductVariantId | - | - | - | - | PK (ProductVariantId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_Unit | PK | cat.Units | UnitId | - | - | - | - | PK (UnitId) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK__sysdiagr__C2B05B61805A033C | PK | dbo.sysdiagrams | diagram_id | - | - | - | - | PK (diagram_id) [CLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UK_principal_name | UNIQUE | dbo.sysdiagrams | principal_id, name | - | - | - | - | UNIQUE (principal_id, name) [NONCLUSTERED] | Shop_CatalogDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK_ProductAttributeValue_Attribute | FK | cat.AttributeValues | AttributeId | cat.Attributes | AttributeId | NO_ACTION | NO_ACTION | FOREIGN KEY (AttributeId) REFERENCES cat.Attributes(AttributeId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_Category_Parent | FK | cat.Categories | ParentCategoryId | cat.Categories | CategoryId | NO_ACTION | NO_ACTION | FOREIGN KEY (ParentCategoryId) REFERENCES cat.Categories(CategoryId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductAttributeMapping_Attribute | FK | cat.ProductAttributeMappings | AttributeId | cat.Attributes | AttributeId | NO_ACTION | NO_ACTION | FOREIGN KEY (AttributeId) REFERENCES cat.Attributes(AttributeId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductAttributeMapping_AttributeValue | FK | cat.ProductAttributeMappings | AttributeValueId | cat.AttributeValues | AttributeValueId | NO_ACTION | NO_ACTION | FOREIGN KEY (AttributeValueId) REFERENCES cat.AttributeValues(AttributeValueId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductAttributeMapping_Product | FK | cat.ProductAttributeMappings | ProductId | cat.Products | ProductId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductId) REFERENCES cat.Products(ProductId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductImage_Product | FK | cat.ProductImages | ProductId | cat.Products | ProductId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductId) REFERENCES cat.Products(ProductId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_Product_BaseUnit | FK | cat.Products | BaseUnitId | cat.Units | UnitId | NO_ACTION | NO_ACTION | FOREIGN KEY (BaseUnitId) REFERENCES cat.Units(UnitId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_Product_Brand | FK | cat.Products | BrandId | cat.Brands | BrandId | NO_ACTION | NO_ACTION | FOREIGN KEY (BrandId) REFERENCES cat.Brands(BrandId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_Product_Category | FK | cat.Products | CategoryId | cat.Categories | CategoryId | NO_ACTION | NO_ACTION | FOREIGN KEY (CategoryId) REFERENCES cat.Categories(CategoryId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductUnitConversions_FromUnit | FK | cat.ProductUnitConversions | FromUnitId | cat.Units | UnitId | NO_ACTION | NO_ACTION | FOREIGN KEY (FromUnitId) REFERENCES cat.Units(UnitId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductUnitConversions_Product | FK | cat.ProductUnitConversions | ProductId | cat.Products | ProductId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductId) REFERENCES cat.Products(ProductId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductUnitConversions_ToUnit | FK | cat.ProductUnitConversions | ToUnitId | cat.Units | UnitId | NO_ACTION | NO_ACTION | FOREIGN KEY (ToUnitId) REFERENCES cat.Units(UnitId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantAttributeMapping_Attribute | FK | cat.ProductVariantAttributeMappings | AttributeId | cat.Attributes | AttributeId | NO_ACTION | NO_ACTION | FOREIGN KEY (AttributeId) REFERENCES cat.Attributes(AttributeId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantAttributeMapping_AttributeValue | FK | cat.ProductVariantAttributeMappings | AttributeValueId | cat.AttributeValues | AttributeValueId | NO_ACTION | NO_ACTION | FOREIGN KEY (AttributeValueId) REFERENCES cat.AttributeValues(AttributeValueId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantAttributeMapping_ProductVariant | FK | cat.ProductVariantAttributeMappings | ProductVariantId | cat.ProductVariants | ProductVariantId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductVariantId) REFERENCES cat.ProductVariants(ProductVariantId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantAttributeValue_Attribute | FK | cat.ProductVariantAttributeValues | AttributeId | cat.Attributes | AttributeId | NO_ACTION | NO_ACTION | FOREIGN KEY (AttributeId) REFERENCES cat.Attributes(AttributeId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantAttributeValue_AttributeValue | FK | cat.ProductVariantAttributeValues | AttributeValueId | cat.AttributeValues | AttributeValueId | NO_ACTION | NO_ACTION | FOREIGN KEY (AttributeValueId) REFERENCES cat.AttributeValues(AttributeValueId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantAttributeValue_ProductVariant | FK | cat.ProductVariantAttributeValues | ProductVariantId | cat.ProductVariants | ProductVariantId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductVariantId) REFERENCES cat.ProductVariants(ProductVariantId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantImage_ProductVariant | FK | cat.ProductVariantImages | ProductVariantId | cat.ProductVariants | ProductVariantId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductVariantId) REFERENCES cat.ProductVariants(ProductVariantId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariantPricing_ProductVariant | FK | cat.ProductVariantPricing | ProductVariantId | cat.ProductVariants | ProductVariantId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductVariantId) REFERENCES cat.ProductVariants(ProductVariantId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ProductVariant_Product | FK | cat.ProductVariants | ProductId | cat.Products | ProductId | NO_ACTION | NO_ACTION | FOREIGN KEY (ProductId) REFERENCES cat.Products(ProductId) ON DELETE NO_ACTION | Shop_CatalogDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| CK_ProductUnitConversions_FromTo_Different | CHECK | cat.ProductUnitConversions | (table-level) | - | - | - | - | ([FromUnitId]<>[ToUnitId]) | Shop_CatalogDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ProductUnitConversions_MultiplyValue | CHECK | cat.ProductUnitConversions | MultiplyValue | - | - | - | - | ([MultiplyValue]>(0)) | Shop_CatalogDb.sys.check_constraints (VERIFIED_RUNTIME) |
| DF__Attribute__IsAct__52593CB8 | DEFAULT | cat.Attributes | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Attribute__Creat__534D60F1 | DEFAULT | cat.Attributes | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Attribute__IsAct__5629CD9C | DEFAULT | cat.AttributeValues | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Attribute__Creat__571DF1D5 | DEFAULT | cat.AttributeValues | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Brands__IsActive__2E1BDC42 | DEFAULT | cat.Brands | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Brands__CreatedA__2F10007B | DEFAULT | cat.Brands | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Categorie__Displ__24927208 | DEFAULT | cat.Categories | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Categorie__IsAct__25869641 | DEFAULT | cat.Categories | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Categorie__Creat__267ABA7A | DEFAULT | cat.Categories | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_cat_Cat_VatRate | DEFAULT | cat.Categories | DefaultVatRate | - | - | - | - | DEFAULT ((10.00)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_cat_Cat_ShowBO | DEFAULT | cat.Categories | ShowOnBackoffice | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_cat_Cat_ShowSF | DEFAULT | cat.Categories | ShowOnStorefront | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PriceSche__UnitC__4CC05EF3 | DEFAULT | cat.PriceSchedules | UnitCode | - | - | - | - | DEFAULT ('KG') | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PriceSche__BuyPr__4DB4832C | DEFAULT | cat.PriceSchedules | BuyPrice | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PriceSche__Prici__4EA8A765 | DEFAULT | cat.PriceSchedules | PricingMode | - | - | - | - | DEFAULT ('DAILY_MARKET') | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PriceSche__Effec__4F9CCB9E | DEFAULT | cat.PriceSchedules | EffectiveFromUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PriceSche__IsAct__5090EFD7 | DEFAULT | cat.PriceSchedules | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PriceSche__Creat__51851410 | DEFAULT | cat.PriceSchedules | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Formu__546180BB | DEFAULT | cat.PricingFormulas | FormulaType | - | - | - | - | DEFAULT ('JEWELRY_GOLD_CRAFT') | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Defau__5555A4F4 | DEFAULT | cat.PricingFormulas | DefaultUnitCode | - | - | - | - | DEFAULT ('CHI') | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Defau__5649C92D | DEFAULT | cat.PricingFormulas | DefaultLaborFee | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Defau__573DED66 | DEFAULT | cat.PricingFormulas | DefaultStoneFee | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Defau__5832119F | DEFAULT | cat.PricingFormulas | DefaultCraftFee | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Defau__592635D8 | DEFAULT | cat.PricingFormulas | DefaultPrepFee | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Defau__5A1A5A11 | DEFAULT | cat.PricingFormulas | DefaultWastagePct | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Defau__5B0E7E4A | DEFAULT | cat.PricingFormulas | DefaultTaxRate | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__IsAct__5C02A283 | DEFAULT | cat.PricingFormulas | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PricingFo__Creat__5CF6C6BC | DEFAULT | cat.PricingFormulas | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductAt__Creat__5AEE82B9 | DEFAULT | cat.ProductAttributeMappings | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductIm__Displ__46E78A0C | DEFAULT | cat.ProductImages | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductIm__IsAct__47DBAE45 | DEFAULT | cat.ProductImages | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductIm__Creat__48CFD27E | DEFAULT | cat.ProductImages | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Products__IsActi__31EC6D26 | DEFAULT | cat.Products | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Products__IsSell__32E0915F | DEFAULT | cat.Products | IsSellable | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Products__IsPurc__33D4B598 | DEFAULT | cat.Products | IsPurchasable | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Products__HasVar__34C8D9D1 | DEFAULT | cat.Products | HasVariant | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Products__Create__35BCFE0A | DEFAULT | cat.Products | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_cat_Prod_TrackType | DEFAULT | cat.Products | InventoryTrackingType | - | - | - | - | DEFAULT ('STANDARD') | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_cat_Prod_WarrantyMonths | DEFAULT | cat.Products | WarrantyMonths | - | - | - | - | DEFAULT ((12)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_cat_Prod_WarrantyType | DEFAULT | cat.Products | WarrantyType | - | - | - | - | DEFAULT ('MANUFACTURER') | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_cat_Prod_ReorderPoint | DEFAULT | cat.Products | ReorderPoint | - | - | - | - | DEFAULT ((5)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_ProductUnitConversions_IsActive | DEFAULT | cat.ProductUnitConversions | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_ProductUnitConversions_CreatedAt | DEFAULT | cat.ProductUnitConversions | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__Creat__60A75C0F | DEFAULT | cat.ProductVariantAttributeMappings | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__Creat__6A30C649 | DEFAULT | cat.ProductVariantAttributeValues | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__Displ__4CA06362 | DEFAULT | cat.ProductVariantImages | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__IsAct__4D94879B | DEFAULT | cat.ProductVariantImages | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__Creat__4E88ABD4 | DEFAULT | cat.ProductVariantImages | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__Creat__66603565 | DEFAULT | cat.ProductVariantPricing | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__IsAct__3B75D760 | DEFAULT | cat.ProductVariants | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__IsSel__3C69FB99 | DEFAULT | cat.ProductVariants | IsSellable | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__IsPur__3D5E1FD2 | DEFAULT | cat.ProductVariants | IsPurchasable | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__ProductVa__Creat__3E52440B | DEFAULT | cat.ProductVariants | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Units__IsActive__2A4B4B5E | DEFAULT | cat.Units | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Units__CreatedAt__2B3F6F97 | DEFAULT | cat.Units | CreatedAt | - | - | - | - | DEFAULT (getdate()) | Shop_CatalogDb.sys.default_constraints (VERIFIED_RUNTIME) |
