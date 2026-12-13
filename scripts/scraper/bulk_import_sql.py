from __future__ import annotations

import argparse
import hashlib
import json
import os
import time
from collections import defaultdict
from pathlib import Path
from typing import Any

import pyodbc

from adapters.base import clean_text, make_ascii_code, strip_vietnamese
from generators.sql_seed import UNIT_GUIDS, det_uuid
from models import ScrapedProduct

SCRAPER_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = SCRAPER_DIR.parent.parent
SCALE_DATA_DIR = SCRAPER_DIR / "data" / "scale_8ind"
DEFAULT_WEB_FALLBACK = PROJECT_ROOT / "WEB" / "src" / "data" / "scrapedCatalogFallback.json"

# Ánh xạ 8 ngành -> 8 Cửa hàng chuyên ngành (03_MultiStore_SingleIndustry_Ecosystem.sql)
STORE_BY_INDUSTRY: dict[str, tuple[str, str, str, str]] = {
    "IND-MOBILE":    ("70000000-0000-0000-0000-000000000001", "STORE-MOBILE",    "71000000-0000-0000-0000-000000000001", "WH-MOBILE"),
    "IND-PC":        ("70000000-0000-0000-0000-000000000002", "STORE-PC",        "71000000-0000-0000-0000-000000000002", "WH-PC"),
    "IND-APPLIANCE": ("70000000-0000-0000-0000-000000000003", "STORE-APPLIANCE", "71000000-0000-0000-0000-000000000003", "WH-APPL"),
    "IND-FASHION":   ("70000000-0000-0000-0000-000000000004", "STORE-FASHION",   "71000000-0000-0000-0000-000000000004", "WH-FASH"),
    "IND-FOOTWEAR":  ("70000000-0000-0000-0000-000000000005", "STORE-FOOTWEAR",  "71000000-0000-0000-0000-000000000005", "WH-FOOT"),
    "IND-JEWELRY":   ("70000000-0000-0000-0000-000000000006", "STORE-JEWELRY",   "71000000-0000-0000-0000-000000000006", "WH-JEW"),
    "IND-BEAUTY":    ("70000000-0000-0000-0000-000000000007", "STORE-BEAUTY",    "71000000-0000-0000-0000-000000000007", "WH-BEAU"),
    "IND-FNB":       ("70000000-0000-0000-0000-000000000008", "STORE-FNB",       "71000000-0000-0000-0000-000000000008", "WH-FNB"),
}


def pick_odbc_driver() -> str:
    drivers = pyodbc.drivers()
    for pref in ("ODBC Driver 18 for SQL Server", "ODBC Driver 17 for SQL Server", "SQL Server Native Client 11.0", "SQL Server"):
        if pref in drivers:
            return pref
    raise RuntimeError(f"Không tìm thấy SQL Server ODBC Driver. Drivers hiện có: {drivers}")


def connect_sql(server: str, database: str) -> pyodbc.Connection:
    driver = pick_odbc_driver()
    extra = "TrustServerCertificate=yes;" if "18" in driver or "17" in driver else ""
    conn_str = (
        f"DRIVER={{{driver}}};SERVER={server};DATABASE={database};"
        f"Trusted_Connection=yes;{extra}"
    )
    return pyodbc.connect(conn_str, autocommit=False)


def normalize_search_vi(text: str) -> str:
    return strip_vietnamese(text).lower().strip()[:400]


def load_all_scale_products(limit_per_industry: int | None = None) -> dict[str, list[ScrapedProduct]]:
    by_ind: dict[str, list[ScrapedProduct]] = {}
    for ind in STORE_BY_INDUSTRY:
        path = SCALE_DATA_DIR / f"{ind}.jsonl"
        items: list[ScrapedProduct] = []
        seen: set[str] = set()
        if path.exists():
            for line in path.read_text(encoding="utf-8").splitlines():
                line = line.strip()
                if not line:
                    continue
                try:
                    p = ScrapedProduct.from_dict(json.loads(line))
                    if p.source_url in seen or p.price <= 0 or not p.images:
                        continue
                    seen.add(p.source_url)
                    items.append(p)
                    if limit_per_industry and len(items) >= limit_per_industry:
                        break
                except Exception:
                    continue
        by_ind[ind] = items
    return by_ind


def bulk_load_catalog_and_inventory(server: str, by_ind: dict[str, list[ScrapedProduct]]) -> dict[str, int]:
    t0 = time.perf_counter()

    # Chuẩn bị tập dữ liệu phẳng & khử trùng tuyệt đối bằng UUIDv5
    brands: dict[str, tuple[str, str, str, str]] = {}          # id -> (id, code, name, org_id)
    categories: dict[str, tuple[str, str, str, str, str, int]] = {}  # id -> (id, code, name, org_id, ind, ord)
    products_rows: list[tuple[Any, ...]] = []
    variants_rows: list[tuple[Any, ...]] = []
    pricing_rows: list[tuple[Any, ...]] = []
    images_rows: list[tuple[Any, ...]] = []
    attributes: dict[str, tuple[str, str, str]] = {}           # aid -> (aid, code, name)
    attr_values: dict[str, tuple[str, str, str]] = {}          # avid -> (avid, aid, val)
    attr_maps: list[tuple[str, str, str, str]] = []

    cat_ord = 100
    for ind, items in by_ind.items():
        org_id, store_code, _wh_id, _wh_code = STORE_BY_INDUSTRY[ind]
        for p in items:
            url_hash = hashlib.md5(p.source_url.encode("utf-8")).hexdigest()[:8].upper()
            prefix = f"S{ind.split('-')[1][:3]}"
            prod_id = det_uuid(f"scale-prod:{org_id}:{p.source_site}:{p.source_url}")
            prod_code = make_ascii_code(prefix, f"{p.source_id}-{url_hash}", max_len=50)

            bname = clean_text(p.brand_name, 100) or "Chính hãng"
            bcode = make_ascii_code(f"B{ind.split('-')[1][:3]}", bname, max_len=50)
            brand_id = det_uuid(f"scale-brand:{org_id}:{bcode}")
            if brand_id not in brands:
                brands[brand_id] = (brand_id, bcode, bname, org_id)

            cname = clean_text(p.category_name, 100) or ind
            ccode = make_ascii_code(f"C{ind.split('-')[1][:3]}", p.category_code or cname, max_len=50)
            cat_id = det_uuid(f"scale-cat:{org_id}:{ccode}")
            if cat_id not in categories:
                categories[cat_id] = (cat_id, ccode, cname, org_id, ind, cat_ord)
                cat_ord += 1

            unit_code = p.base_unit_code if p.base_unit_code in UNIT_GUIDS else "PCS"
            unit_id = UNIT_GUIDS[unit_code]

            src_vars = p.variants[:3] if p.variants else []
            has_var = 1 if len(src_vars) > 1 else 0
            ptype = "Variant" if has_var else "Simple"

            first_sku = make_ascii_code(prefix, f"{p.source_id}-{url_hash}", max_len=50)
            pname = clean_text(p.product_name, 200)
            sname = clean_text(p.short_name or pname, 100)
            desc = clean_text(p.description, 1000)
            search_norm = normalize_search_vi(f"{prod_code} {pname} {first_sku} {bname}")

            products_rows.append(
                (
                    prod_id,
                    prod_code,
                    pname,
                    sname,
                    cat_id,
                    brand_id,
                    unit_id,
                    ptype,
                    None,
                    first_sku,
                    desc,
                    has_var,
                    org_id,
                    ind,
                    search_norm,
                )
            )

            if not src_vars:
                vid = det_uuid(f"scale-var:{prod_id}:0")
                variants_rows.append((vid, prod_id, first_sku, pname, None, first_sku))
                pr_id = det_uuid(f"scale-pr:{vid}")
                orig = p.original_price if (p.original_price and p.original_price > p.price) else None
                pricing_rows.append((pr_id, vid, round(p.price, 2), round(orig, 2) if orig else None))
            else:
                for vidx, v in enumerate(src_vars):
                    vid = det_uuid(f"scale-var:{prod_id}:{vidx}:{v.variant_code}")
                    vcode = make_ascii_code(
                        prefix,
                        f"{v.variant_code}-{url_hash}-{vidx + 1}" if len(src_vars) > 1 else f"{p.source_id}-{url_hash}",
                        max_len=50,
                    )
                    vname = clean_text(v.variant_name, 200)
                    vbar = clean_text(v.barcode, 50) if v.barcode else None
                    variants_rows.append((vid, prod_id, vcode, vname, vbar, vcode))
                    pr_id = det_uuid(f"scale-pr:{vid}")
                    orig = v.original_price if (v.original_price and v.original_price > v.price) else None
                    pricing_rows.append((pr_id, vid, round(v.price, 2), round(orig, 2) if orig else None))

            for iidx, img_url in enumerate(p.images[:3]):
                if len(img_url) <= 500:
                    img_id = det_uuid(f"scale-img:{prod_id}:{iidx}")
                    images_rows.append((img_id, prod_id, img_url, iidx + 1))

            # Tối đa 4 thông số cốt lõi/SP (giữ bảng mapping gọn, query nhanh)
            seen_a: set[str] = set()
            for k, v in list(p.specs.items())[:4]:
                ck = clean_text(k, 100)
                cv = clean_text(v, 100)
                if not ck or not cv:
                    continue
                acode = make_ascii_code("SPEC", ck, max_len=50)
                aid = det_uuid(f"attr:{acode}")
                if aid in seen_a:
                    continue
                seen_a.add(aid)
                if aid not in attributes:
                    attributes[aid] = (aid, acode, ck)
                avid = det_uuid(f"attrval:{aid}:{cv.lower()}")
                if avid not in attr_values:
                    attr_values[avid] = (avid, aid, cv)
                mid = det_uuid(f"scale-amap:{prod_id}:{aid}")
                attr_maps.append((mid, prod_id, aid, avid))

    print(
        f">>> Chuẩn bị xong: {len(products_rows):,} SP · {len(variants_rows):,} Variants · "
        f"{len(images_rows):,} Ảnh · {len(brands):,} Thương hiệu · {len(categories):,} Danh mục · "
        f"{len(attr_maps):,} Thông số.",
        flush=True,
    )

    # 1) Nạp vào Shop_CatalogDb qua Temp Staging + fast_executemany
    conn = connect_sql(server, "Shop_CatalogDb")
    try:
        cur = conn.cursor()
        cur.fast_executemany = True

        # Đảm bảo cột OriginalPrice tồn tại
        cur.execute(
            "IF COL_LENGTH('cat.ProductVariantPricing', 'OriginalPrice') IS NULL "
            "ALTER TABLE cat.ProductVariantPricing ADD OriginalPrice DECIMAL(18,2) NULL;"
        )

        # Staging & Insert Brands
        cur.execute(
            "CREATE TABLE #StgBrands (BrandId UNIQUEIDENTIFIER, BrandCode VARCHAR(50), BrandName NVARCHAR(100), OrganizationId UNIQUEIDENTIFIER);"
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_WVARCHAR, 100, 0),
            (pyodbc.SQL_CHAR, 36, 0),
        ])
        cur.executemany("INSERT INTO #StgBrands VALUES (?, ?, ?, ?)", list(brands.values()))
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.Brands (BrandId, BrandCode, BrandName, IsActive, OrganizationId)
            SELECT s.BrandId, s.BrandCode, s.BrandName, 1, s.OrganizationId
            FROM #StgBrands s
            WHERE NOT EXISTS (SELECT 1 FROM cat.Brands t WHERE t.BrandId = s.BrandId);
            """
        )

        # Staging & Insert Categories
        cur.execute(
            "CREATE TABLE #StgCats (CategoryId UNIQUEIDENTIFIER, CategoryCode VARCHAR(50), CategoryName NVARCHAR(100), OrganizationId UNIQUEIDENTIFIER, IndustryCode VARCHAR(30), DisplayOrder INT);"
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_WVARCHAR, 100, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 30, 0),
            (pyodbc.SQL_INTEGER, 0, 0),
        ])
        cur.executemany("INSERT INTO #StgCats VALUES (?, ?, ?, ?, ?, ?)", list(categories.values()))
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.Categories (CategoryId, CategoryCode, CategoryName, ParentCategoryId, DisplayOrder, IsActive, OrganizationId, IndustryCode)
            SELECT s.CategoryId, s.CategoryCode, s.CategoryName, NULL, s.DisplayOrder, 1, s.OrganizationId, s.IndustryCode
            FROM #StgCats s
            WHERE NOT EXISTS (SELECT 1 FROM cat.Categories t WHERE t.CategoryId = s.CategoryId);
            """
        )

        # Staging & Insert Products (theo lô 5.000 dòng với setinputsizes chuẩn tránh truncation)
        cur.execute(
            """
            CREATE TABLE #StgProds (
                ProductId UNIQUEIDENTIFIER, ProductCode VARCHAR(50), ProductName NVARCHAR(200),
                ShortName NVARCHAR(100), CategoryId UNIQUEIDENTIFIER, BrandId UNIQUEIDENTIFIER,
                BaseUnitId UNIQUEIDENTIFIER, ProductType VARCHAR(20), Barcode VARCHAR(50),
                SKU VARCHAR(50), Description NVARCHAR(MAX), HasVariant BIT,
                OrganizationId UNIQUEIDENTIFIER, IndustryCode VARCHAR(30), SearchNormalized NVARCHAR(500)
            );
            """
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_WVARCHAR, 200, 0),
            (pyodbc.SQL_WVARCHAR, 100, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 20, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_WVARCHAR, 0, 0),
            (pyodbc.SQL_BIT, 0, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 30, 0),
            (pyodbc.SQL_WVARCHAR, 500, 0),
        ])
        for i in range(0, len(products_rows), 5000):
            cur.executemany(
                "INSERT INTO #StgProds VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)",
                products_rows[i : i + 5000],
            )
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.Products (
                ProductId, ProductCode, ProductName, ShortName, CategoryId, BrandId, BaseUnitId,
                ProductType, Barcode, SKU, Description, IsActive, IsSellable, IsPurchasable,
                HasVariant, OrganizationId, IndustryCode, SearchNormalized
            )
            SELECT
                s.ProductId, s.ProductCode, s.ProductName, s.ShortName, s.CategoryId, s.BrandId, s.BaseUnitId,
                s.ProductType, s.Barcode, s.SKU, s.Description, 1, 1, 1,
                s.HasVariant, s.OrganizationId, s.IndustryCode, s.SearchNormalized
            FROM #StgProds s
            WHERE NOT EXISTS (SELECT 1 FROM cat.Products t WHERE t.ProductId = s.ProductId);
            """
        )

        # Staging & Insert Variants
        cur.execute(
            """
            CREATE TABLE #StgVars (
                ProductVariantId UNIQUEIDENTIFIER, ProductId UNIQUEIDENTIFIER,
                VariantCode VARCHAR(50), VariantName NVARCHAR(200),
                Barcode VARCHAR(50), SKU VARCHAR(50)
            );
            """
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_WVARCHAR, 200, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
        ])
        for i in range(0, len(variants_rows), 5000):
            cur.executemany(
                "INSERT INTO #StgVars VALUES (?, ?, ?, ?, ?, ?)",
                variants_rows[i : i + 5000],
            )
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.ProductVariants (
                ProductVariantId, ProductId, VariantCode, VariantName, Barcode, SKU,
                IsActive, IsSellable, IsPurchasable
            )
            SELECT s.ProductVariantId, s.ProductId, s.VariantCode, s.VariantName, s.Barcode, s.SKU, 1, 1, 1
            FROM #StgVars s
            WHERE NOT EXISTS (SELECT 1 FROM cat.ProductVariants t WHERE t.ProductVariantId = s.ProductVariantId);
            """
        )

        # Staging & Insert Pricing
        cur.execute(
            """
            CREATE TABLE #StgPrices (
                ProductVariantPricingId UNIQUEIDENTIFIER, ProductVariantId UNIQUEIDENTIFIER,
                Price DECIMAL(18,2), OriginalPrice DECIMAL(18,2)
            );
            """
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_DECIMAL, 18, 2),
            (pyodbc.SQL_DECIMAL, 18, 2),
        ])
        for i in range(0, len(pricing_rows), 5000):
            cur.executemany(
                "INSERT INTO #StgPrices VALUES (?, ?, ?, ?)",
                pricing_rows[i : i + 5000],
            )
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.ProductVariantPricing (ProductVariantPricingId, ProductVariantId, Price, OriginalPrice)
            SELECT s.ProductVariantPricingId, s.ProductVariantId, s.Price, s.OriginalPrice
            FROM #StgPrices s
            WHERE NOT EXISTS (SELECT 1 FROM cat.ProductVariantPricing t WHERE t.ProductVariantPricingId = s.ProductVariantPricingId);
            """
        )

        # Staging & Insert Images
        cur.execute(
            """
            CREATE TABLE #StgImgs (
                ProductImageId UNIQUEIDENTIFIER, ProductId UNIQUEIDENTIFIER,
                ImageUrl VARCHAR(500), DisplayOrder INT
            );
            """
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 500, 0),
            (pyodbc.SQL_INTEGER, 0, 0),
        ])
        for i in range(0, len(images_rows), 5000):
            cur.executemany(
                "INSERT INTO #StgImgs VALUES (?, ?, ?, ?)",
                images_rows[i : i + 5000],
            )
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.ProductImages (ProductImageId, ProductId, ImageUrl, DisplayOrder, IsActive)
            SELECT s.ProductImageId, s.ProductId, s.ImageUrl, s.DisplayOrder, 1
            FROM #StgImgs s
            WHERE NOT EXISTS (SELECT 1 FROM cat.ProductImages t WHERE t.ProductImageId = s.ProductImageId);
            """
        )

        # Staging & Insert Attributes + AttributeValues + ProductAttributeMappings
        cur.execute(
            "CREATE TABLE #StgAttrs (AttributeId UNIQUEIDENTIFIER, AttributeCode VARCHAR(50), AttributeName NVARCHAR(100));"
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_VARCHAR, 50, 0),
            (pyodbc.SQL_WVARCHAR, 100, 0),
        ])
        cur.executemany("INSERT INTO #StgAttrs VALUES (?, ?, ?)", list(attributes.values()))
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.Attributes (AttributeId, AttributeCode, AttributeName, AttributeType, IsActive)
            SELECT s.AttributeId, s.AttributeCode, s.AttributeName, 'Text', 1
            FROM #StgAttrs s
            WHERE NOT EXISTS (SELECT 1 FROM cat.Attributes t WHERE t.AttributeId = s.AttributeId);
            """
        )

        cur.execute(
            "CREATE TABLE #StgAttrVals (AttributeValueId UNIQUEIDENTIFIER, AttributeId UNIQUEIDENTIFIER, AttributeValue NVARCHAR(100));"
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_WVARCHAR, 100, 0),
        ])
        av_list = list(attr_values.values())
        for i in range(0, len(av_list), 5000):
            cur.executemany("INSERT INTO #StgAttrVals VALUES (?, ?, ?)", av_list[i : i + 5000])
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.AttributeValues (AttributeValueId, AttributeId, AttributeValue, ValueText, IsActive)
            SELECT s.AttributeValueId, s.AttributeId, s.AttributeValue, s.AttributeValue, 1
            FROM #StgAttrVals s
            WHERE NOT EXISTS (SELECT 1 FROM cat.AttributeValues t WHERE t.AttributeValueId = s.AttributeValueId);
            """
        )

        cur.execute(
            "CREATE TABLE #StgAttrMaps (AttributeMappingId UNIQUEIDENTIFIER, ProductId UNIQUEIDENTIFIER, AttributeId UNIQUEIDENTIFIER, AttributeValueId UNIQUEIDENTIFIER);"
        )
        cur.setinputsizes([
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
            (pyodbc.SQL_CHAR, 36, 0),
        ])
        for i in range(0, len(attr_maps), 10000):
            cur.executemany("INSERT INTO #StgAttrMaps VALUES (?, ?, ?, ?)", attr_maps[i : i + 10000])
        cur.setinputsizes([])
        cur.execute(
            """
            INSERT INTO cat.ProductAttributeMappings (AttributeMappingId, ProductId, AttributeId, AttributeValueId)
            SELECT s.AttributeMappingId, s.ProductId, s.AttributeId, s.AttributeValueId
            FROM #StgAttrMaps s
            WHERE NOT EXISTS (SELECT 1 FROM cat.ProductAttributeMappings t WHERE t.AttributeMappingId = s.AttributeMappingId);
            """
        )

        # Bảo đảm các covering index tốc độ cao cho 40.000+ sản phẩm
        cur.execute(
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_cat_ProductVariants_Product_Active' AND object_id = OBJECT_ID('cat.ProductVariants'))
                CREATE INDEX IX_cat_ProductVariants_Product_Active ON cat.ProductVariants(ProductId, IsActive, VariantCode);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_cat_ProductVariantPricing_Var_Created' AND object_id = OBJECT_ID('cat.ProductVariantPricing'))
                CREATE INDEX IX_cat_ProductVariantPricing_Var_Created ON cat.ProductVariantPricing(ProductVariantId, CreatedAt DESC) INCLUDE (Price, OriginalPrice);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_cat_ProductImages_Product_Order' AND object_id = OBJECT_ID('cat.ProductImages'))
                CREATE INDEX IX_cat_ProductImages_Product_Order ON cat.ProductImages(ProductId, IsActive, DisplayOrder) INCLUDE (ImageUrl);
            """
        )
        conn.commit()
        print(f">>> Đã nạp xong Shop_CatalogDb trong {time.perf_counter() - t0:.1f}s!", flush=True)
    finally:
        conn.close()

    # 2) Đồng bộ sang Shop_InventoryDb (CatalogVariantSnapshots + InventoryBalances cho 8 kho chuyên ngành)
    t1 = time.perf_counter()
    conn_inv = connect_sql(server, "Shop_InventoryDb")
    try:
        cur_inv = conn_inv.cursor()
        cur_inv.execute(
            """
            INSERT INTO inv.CatalogVariantSnapshots
            (
                VariantSnapshotId, ProductId, ProductVariantId, ProductCode, VariantCode, SKU, Barcode,
                ProductNameSnapshot, VariantNameSnapshot, BaseUnitIdRef, BaseUnitCode, HasConversion, IsActive
            )
            SELECT
                v.ProductVariantId,
                p.ProductId,
                v.ProductVariantId,
                p.ProductCode,
                v.VariantCode,
                v.SKU,
                v.Barcode,
                p.ProductName,
                v.VariantName,
                p.BaseUnitId,
                ISNULL(u.UnitCode, 'PCS'),
                0,
                1
            FROM Shop_CatalogDb.cat.Products p
            INNER JOIN Shop_CatalogDb.cat.ProductVariants v ON v.ProductId = p.ProductId AND v.IsActive = 1
            LEFT  JOIN Shop_CatalogDb.cat.Units u ON u.UnitId = p.BaseUnitId
            WHERE NOT EXISTS (
                SELECT 1 FROM inv.CatalogVariantSnapshots snap WHERE snap.ProductVariantId = v.ProductVariantId
            );
            """
        )
        cur_inv.execute(
            """
            INSERT INTO inv.InventoryBalances
            (
                InventoryBalanceId, OrganizationId, WarehouseId, ProductRef, VariantRef, VariantSnapshotId, StockUnitRef,
                ProductCodeSnapshot, VariantCodeSnapshot, SKUCodeSnapshot, ProductNameSnapshot,
                VariantNameSnapshot, StockUnitCodeSnapshot, QtyOnHand, QtyReserved, AvgCost, CreatedBy
            )
            SELECT
                NEWID(),
                w.OrganizationId,
                w.WarehouseId,
                p.ProductId,
                v.ProductVariantId,
                snap.VariantSnapshotId,
                p.BaseUnitId,
                p.ProductCode,
                v.VariantCode,
                v.SKU,
                p.ProductName,
                v.VariantName,
                ISNULL(u.UnitCode, 'PCS'),
                30.000,
                0.000,
                ISNULL(lp.Price * 0.72, 100000),
                'bulk_scraper'
            FROM Shop_CatalogDb.cat.Products p
            INNER JOIN Shop_CatalogDb.cat.ProductVariants v ON v.ProductId = p.ProductId AND v.IsActive = 1
            INNER JOIN inv.CatalogVariantSnapshots snap ON snap.ProductVariantId = v.ProductVariantId
            LEFT  JOIN Shop_CatalogDb.cat.Units u ON u.UnitId = p.BaseUnitId
            INNER JOIN inv.Warehouses w ON w.OrganizationId = p.OrganizationId
            OUTER APPLY (
                SELECT TOP 1 pr.Price
                FROM Shop_CatalogDb.cat.ProductVariantPricing pr
                WHERE pr.ProductVariantId = v.ProductVariantId
                ORDER BY pr.CreatedAt DESC
            ) lp
            WHERE p.OrganizationId IN (
                '70000000-0000-0000-0000-000000000001','70000000-0000-0000-0000-000000000002',
                '70000000-0000-0000-0000-000000000003','70000000-0000-0000-0000-000000000004',
                '70000000-0000-0000-0000-000000000005','70000000-0000-0000-0000-000000000006',
                '70000000-0000-0000-0000-000000000007','70000000-0000-0000-0000-000000000008'
            )
            AND NOT EXISTS (
                SELECT 1 FROM inv.InventoryBalances ib
                WHERE ib.WarehouseId = w.WarehouseId AND ib.VariantRef = v.ProductVariantId
            );
            """
        )
        conn_inv.commit()
        print(f">>> Đã đồng bộ xong Shop_InventoryDb trong {time.perf_counter() - t1:.1f}s!", flush=True)
    finally:
        conn_inv.close()

    return {
        "products": len(products_rows),
        "variants": len(variants_rows),
        "images": len(images_rows),
        "brands": len(brands),
        "categories": len(categories),
        "attr_maps": len(attr_maps),
    }


def export_web_fallback_8stores(
    by_ind: dict[str, list[ScrapedProduct]],
    output_path: Path,
    per_store: int = 30,
) -> int:
    """Xuất bộ fallback gọn nhẹ (30 SP đẹp nhất/cửa hàng × 8 cửa hàng = 240 SP) khớp 100% GUID với SQL Server."""
    payload: list[dict[str, Any]] = []
    for ind, items in by_ind.items():
        org_id, _store_code, _wh_id, wh_code = STORE_BY_INDUSTRY[ind]
        # Ưu tiên sản phẩm bán chạy & có giảm giá, trải đều các danh mục con
        by_cat: dict[str, list[ScrapedProduct]] = defaultdict(list)
        for p in items:
            by_cat[p.category_code].append(p)
        for b in by_cat.values():
            b.sort(
                key=lambda x: (
                    1 if (x.original_price and x.original_price > x.price) else 0,
                    x.sold_count,
                ),
                reverse=True,
            )
        picked: list[ScrapedProduct] = []
        buckets = list(by_cat.values())
        if buckets:
            for idx in range(max(len(b) for b in buckets)):
                for b in buckets:
                    if idx < len(b):
                        picked.append(b[idx])
                        if len(picked) >= per_store:
                            break
                if len(picked) >= per_store:
                    break

        for p in picked:
            url_hash = hashlib.md5(p.source_url.encode("utf-8")).hexdigest()[:8].upper()
            prefix = f"S{ind.split('-')[1][:3]}"
            prod_id = det_uuid(f"scale-prod:{org_id}:{p.source_site}:{p.source_url}")
            prod_code = make_ascii_code(prefix, f"{p.source_id}-{url_hash}", max_len=50)
            bname = clean_text(p.brand_name, 100) or "Chính hãng"
            bcode = make_ascii_code(f"B{ind.split('-')[1][:3]}", bname, max_len=50)
            brand_id = det_uuid(f"scale-brand:{org_id}:{bcode}")
            cname = clean_text(p.category_name, 100) or ind
            ccode = make_ascii_code(f"C{ind.split('-')[1][:3]}", p.category_code or cname, max_len=50)
            cat_id = det_uuid(f"scale-cat:{org_id}:{ccode}")
            unit_code = p.base_unit_code if p.base_unit_code in UNIT_GUIDS else "PCS"
            src_vars = p.variants[:3] if p.variants else []
            v_list = []
            if not src_vars:
                vid = det_uuid(f"scale-var:{prod_id}:0")
                v_list.append(
                    {
                        "variantId": vid,
                        "sku": prod_code,
                        "name": clean_text(p.product_name, 200),
                        "price": p.price,
                        "originalPrice": p.original_price,
                        "stock": 30,
                    }
                )
            else:
                for vidx, v in enumerate(src_vars):
                    vid = det_uuid(f"scale-var:{prod_id}:{vidx}:{v.variant_code}")
                    vcode = make_ascii_code(
                        prefix,
                        f"{v.variant_code}-{url_hash}-{vidx + 1}" if len(src_vars) > 1 else f"{p.source_id}-{url_hash}",
                        max_len=50,
                    )
                    v_list.append(
                        {
                            "variantId": vid,
                            "sku": vcode,
                            "name": clean_text(v.variant_name, 200),
                            "price": v.price,
                            "originalPrice": v.original_price,
                            "stock": 30,
                        }
                    )
            orig = p.original_price if (p.original_price and p.original_price > p.price) else p.price
            payload.append(
                {
                    "productId": prod_id,
                    "defaultVariantId": v_list[0]["variantId"],
                    "organizationId": org_id,
                    "industryCode": ind,
                    "categoryId": cat_id,
                    "categoryCode": ccode,
                    "categoryName": cname,
                    "brandId": brand_id,
                    "brandName": bname,
                    "productCode": prod_code,
                    "productName": clean_text(p.product_name, 200),
                    "sku": v_list[0]["sku"],
                    "baseUnitCode": unit_code,
                    "minPrice": p.price,
                    "originalPrice": orig,
                    "flashSale": orig > p.price,
                    "rating": p.rating,
                    "soldCount": p.sold_count,
                    "warehouseRef": wh_code,
                    "taxRate": 8 if ind in ("IND-FNB", "IND-BEAUTY") else 10,
                    "description": clean_text(p.description, 400),
                    "specs": p.specs,
                    "images": p.images[:3],
                    "primaryImageUrl": p.images[0],
                    "sourceSite": p.source_site,
                    "variants": v_list,
                }
            )

    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(json.dumps(payload, ensure_ascii=False, indent=2), encoding="utf-8")
    return len(payload)


def main() -> int:
    parser = argparse.ArgumentParser(description="Bulk load 8-industry scraped data into SQL Server & WEB fallback")
    parser.add_argument("--server", default=os.environ.get("ERP_SQL_SERVER", "localhost"))
    parser.add_argument("--limit-per-industry", type=int, default=0, help="0 = nạp toàn bộ")
    parser.add_argument("--web-out", default=str(DEFAULT_WEB_FALLBACK))
    parser.add_argument("--per-store-fallback", type=int, default=30)
    args = parser.parse_args()

    by_ind = load_all_scale_products(args.limit_per_industry or None)
    print("=== DỮ LIỆU ĐỌC TỪ CACHE 8 NGÀNH ===", flush=True)
    for ind, items in by_ind.items():
        print(f"  {ind:15s}: {len(items):6,d} sản phẩm", flush=True)

    stats = bulk_load_catalog_and_inventory(args.server, by_ind)
    print(f">>> Hoàn tất nạp Bulk SQL Server: {json.dumps(stats, ensure_ascii=False)}", flush=True)

    fb_count = export_web_fallback_8stores(by_ind, Path(args.web_out), per_store=args.per_store_fallback)
    print(f">>> Đã xuất WEB fallback ({fb_count} SP cho 8 cửa hàng) -> {args.web_out}", flush=True)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
