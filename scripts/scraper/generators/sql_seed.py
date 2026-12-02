from __future__ import annotations

import hashlib
import uuid
from dataclasses import dataclass
from pathlib import Path

from adapters.base import clean_text, make_ascii_code, strip_vietnamese
from models import ScrapedProduct

# Namespace UUIDv5 cố định cho bộ dữ liệu cào ERP ELITE (đảm bảo rerunnable 100%)
NAMESPACE_ERP_SCRAPER = uuid.UUID("a4f38c21-6c9d-4e52-9b1f-8c0e7d6a5b4c")

ORG_MEGAMALL_ID = "60000000-0000-0000-0000-000000000001"
ORG_TECHZONE_ID = "60000000-0000-0000-0000-000000000002"
ORG_FRESHMART_ID = "60000000-0000-0000-0000-000000000003"

UNIT_GUIDS: dict[str, str] = {
    "PCS": "10000000-0000-0000-0000-000000000001",
    "CAN": "10000000-0000-0000-0000-000000000002",
    "PACK": "10000000-0000-0000-0000-000000000003",
    "CARTON": "10000000-0000-0000-0000-000000000004",
    "BOX": "10000000-0000-0000-0000-000000000005",
    "BLISTER": "10000000-0000-0000-0000-000000000006",
    "TAB": "10000000-0000-0000-0000-000000000007",
    "BAG": "10000000-0000-0000-0000-000000000008",
    "PAIR": "10000000-0000-0000-0000-000000000009",
    "TUBE": "10000000-0000-0000-0000-000000000010",
}

# Tái sử dụng đúng GUID thương hiệu gốc trong 00_MultiIndustry_Seed_AllDb.sql & 01_MultiOrg_Tenant_Upgrade.sql
EXISTING_BRAND_ALIASES: dict[str, dict[str, tuple[str, str]]] = {
    ORG_MEGAMALL_ID: {
        "apple": ("20000000-0000-0000-0000-000000000001", "APPLE"),
        "dell": ("20000000-0000-0000-0000-000000000002", "DELL"),
        "anker": ("20000000-0000-0000-0000-000000000003", "ANKER"),
        "samsung": ("20000000-0000-0000-0000-000000000004", "SAMSUNG"),
        "coolmate": ("20000000-0000-0000-0000-000000000005", "COOLMATE"),
        "bitis": ("20000000-0000-0000-0000-000000000006", "BITIS"),
        "tomtoc": ("20000000-0000-0000-0000-000000000007", "TOMTOC"),
        "tiger": ("20000000-0000-0000-0000-000000000008", "HEINEKEN"),
        "heineken": ("20000000-0000-0000-0000-000000000008", "HEINEKEN"),
        "vinamilk": ("20000000-0000-0000-0000-000000000009", "VINAMILK"),
        "acecook": ("20000000-0000-0000-0000-000000000010", "ACECOOK"),
        "daikin": ("20000000-0000-0000-0000-000000000014", "DAIKIN"),
        "pnj": ("20000000-0000-0000-0000-000000000015", "PNJ"),
        "la roche-posay": ("20000000-0000-0000-0000-000000000016", "LRP"),
        "la roche posay": ("20000000-0000-0000-0000-000000000016", "LRP"),
    },
    ORG_TECHZONE_ID: {
        "asus": ("20000000-0000-0000-0000-000000000021", "ASUS-TZ"),
        "samsung": ("20000000-0000-0000-0000-000000000022", "SS-TZ"),
    },
    ORG_FRESHMART_ID: {
        "lavie": ("20000000-0000-0000-0000-000000000031", "LAVIE-FM"),
        "la vie": ("20000000-0000-0000-0000-000000000031", "LAVIE-FM"),
        "loreal": ("20000000-0000-0000-0000-000000000032", "LOREAL-FM"),
        "l'oreal": ("20000000-0000-0000-0000-000000000032", "LOREAL-FM"),
        "l'oreal paris": ("20000000-0000-0000-0000-000000000032", "LOREAL-FM"),
        "loreal paris": ("20000000-0000-0000-0000-000000000032", "LOREAL-FM"),
    },
}

# Gắn ParentCategoryId trên ORG-MEGAMALL để cây /api/categories/tree mạch lạc
MEGAMALL_PARENT_BY_INDUSTRY: dict[str, str] = {
    "IND-PC": "30000000-0000-0000-0000-000000000001",
    "IND-MOBILE": "30000000-0000-0000-0000-000000000001",
    "IND-APPLIANCE": "30000000-0000-0000-0000-000000000001",
    "IND-FNB": "30000000-0000-0000-0000-000000000003",
    "IND-BEAUTY": "30000000-0000-0000-0000-000000000004",
}

ORG_PREFIX: dict[str, str] = {
    ORG_MEGAMALL_ID: "MM",
    ORG_TECHZONE_ID: "TZ",
    ORG_FRESHMART_ID: "FM",
}


def det_uuid(key: str) -> str:
    return str(uuid.uuid5(NAMESPACE_ERP_SCRAPER, key))


def sql_nvarchar(value: str | None, max_len: int | None = None) -> str:
    if value is None:
        return "NULL"
    cleaned = clean_text(value, max_len or 4000)
    escaped = cleaned.replace("'", "''")
    return f"N'{escaped}'"


def sql_varchar(value: str | None, max_len: int = 50) -> str:
    if value is None:
        return "NULL"
    cleaned = clean_text(value, max_len)
    escaped = cleaned.replace("'", "''")
    return f"'{escaped}'"


def sql_decimal(value: float | None) -> str:
    if value is None:
        return "NULL"
    return f"{float(value):.2f}"


def resolve_brand_guid(org_id: str, brand_name: str) -> tuple[str, str]:
    clean_name = clean_text(brand_name, 100) or "Khác"
    norm = strip_vietnamese(clean_name).lower().strip()
    org_aliases = EXISTING_BRAND_ALIASES.get(org_id, {})
    for alias, (guid, code) in org_aliases.items():
        if norm == alias or norm.startswith(alias + " "):
            return guid, code
    org_tag = ORG_PREFIX.get(org_id, "ORG")
    code = make_ascii_code(f"BR-{org_tag}", clean_name, max_len=50)
    return det_uuid(f"brand:{org_id}:{code}"), code


def resolve_category_guid(org_id: str, category_code: str) -> tuple[str, str]:
    org_tag = ORG_PREFIX.get(org_id, "ORG")
    code = make_ascii_code(org_tag, category_code, max_len=50)
    if org_id == ORG_MEGAMALL_ID:
        code = make_ascii_code("", category_code, max_len=50)
    return det_uuid(f"category:{org_id}:{code}"), code


def resolve_warehouse_location(org_id: str, industry_code: str) -> tuple[str, str, str]:
    """Trả về (warehouse_id, location_id, warehouse_code)."""
    if org_id == ORG_TECHZONE_ID:
        return (
            "70000000-0000-0000-0000-000000000004",
            "71000000-0000-0000-0000-000000000004",
            "TZ-HCM01",
        )
    if org_id == ORG_FRESHMART_ID:
        return (
            "70000000-0000-0000-0000-000000000005",
            "71000000-0000-0000-0000-000000000005",
            "FM-MART01",
        )
    if industry_code in ("IND-FNB", "IND-BEAUTY"):
        return (
            "70000000-0000-0000-0000-000000000003",
            "71000000-0000-0000-0000-000000000003",
            "POS-MART01",
        )
    return (
        "70000000-0000-0000-0000-000000000001",
        "71000000-0000-0000-0000-000000000001",
        "HCM-MAIN",
    )


@dataclass
class ScopedProductRecord:
    org_id: str
    product_id: str
    product_code: str
    sku: str
    brand_id: str
    brand_code: str
    category_id: str
    category_code: str
    unit_id: str
    unit_code: str
    warehouse_id: str
    location_id: str
    warehouse_code: str
    source: ScrapedProduct
    variant_records: list[tuple[str, str, str, str, float, float | None, str | None, str | None]]


def build_scoped_records(
    products: list[ScrapedProduct],
    max_techzone: int = 220,
    max_freshmart: int = 160,
) -> list[ScopedProductRecord]:
    """Phân bổ sản phẩm vào 3 Tổ chức với GUID xác định (đảm bảo đồng bộ Catalog ↔ Inventory ↔ WEB)."""
    # Lọc trùng sản phẩm nguồn theo source_url
    unique_products: list[ScrapedProduct] = []
    seen_urls: set[str] = set()
    for p in products:
        if p.source_url in seen_urls or p.price <= 0 or not p.images:
            continue
        seen_urls.add(p.source_url)
        unique_products.append(p)

    # Chuẩn bị danh sách (org_id, product) cho 3 tổ chức
    assignments: list[tuple[str, ScrapedProduct]] = []
    # 1) ORG-MEGAMALL nhận 100% sản phẩm
    for p in unique_products:
        assignments.append((ORG_MEGAMALL_ID, p))

    # 2) ORG-TECHZONE nhận tập con Công nghệ & Điện máy (rải đều round-robin qua PC, Điện máy, Mobile)
    tz_by_ind: dict[str, list[ScrapedProduct]] = {"IND-PC": [], "IND-APPLIANCE": [], "IND-MOBILE": []}
    for p in unique_products:
        if p.industry_code in tz_by_ind:
            tz_by_ind[p.industry_code].append(p)
    tz_picked: list[ScrapedProduct] = []
    tz_buckets = [b for b in tz_by_ind.values() if b]
    if tz_buckets:
        for idx in range(max(len(b) for b in tz_buckets)):
            for b in tz_buckets:
                if idx < len(b):
                    tz_picked.append(b[idx])
                    if len(tz_picked) >= max_techzone:
                        break
            if len(tz_picked) >= max_techzone:
                break
    for p in tz_picked:
        assignments.append((ORG_TECHZONE_ID, p))

    # 3) ORG-FRESHMART nhận tập con F&B & Chăm sóc sắc đẹp
    fm_candidates = [
        p for p in unique_products if p.industry_code in ("IND-FNB", "IND-BEAUTY")
    ]
    for p in fm_candidates[:max_freshmart]:
        assignments.append((ORG_FRESHMART_ID, p))

    records: list[ScopedProductRecord] = []
    site_prefix_map = {
        "tinhocngoisao": "THNS",
        "dienmaycholon": "DMCL",
        "dienmayxanh": "DMX",
        "bachhoaxanh": "BHX",
    }

    for org_id, prod in assignments:
        org_tag = ORG_PREFIX[org_id]
        site_tag = site_prefix_map.get(prod.source_site, "SCR")
        url_hash = hashlib.md5(prod.source_url.encode("utf-8")).hexdigest()[:8].upper()
        prefix = site_tag if org_id == ORG_MEGAMALL_ID else f"{org_tag}-{site_tag}"
        prod_code = make_ascii_code(prefix, f"{prod.source_id}-{url_hash}", max_len=50)
        product_id = det_uuid(f"product:{org_id}:{prod.source_site}:{prod.source_url}")
        brand_id, brand_code = resolve_brand_guid(org_id, prod.brand_name)
        cat_id, cat_code = resolve_category_guid(org_id, prod.category_code)
        unit_code = prod.base_unit_code if prod.base_unit_code in UNIT_GUIDS else "PCS"
        unit_id = UNIT_GUIDS[unit_code]
        wh_id, loc_id, wh_code = resolve_warehouse_location(org_id, prod.industry_code)

        src_variants = prod.variants or []
        v_recs: list[tuple[str, str, str, str, float, float | None, str | None, str | None]] = []
        if not src_variants:
            vid = det_uuid(f"variant:{product_id}:0")
            v_recs.append(
                (
                    vid,
                    prod_code,
                    clean_text(prod.product_name, 200),
                    prod_code,
                    prod.price,
                    prod.original_price,
                    None,
                    prod.images[0] if prod.images else None,
                )
            )
        else:
            for idx, v in enumerate(src_variants[:5]):
                vid = det_uuid(f"variant:{product_id}:{idx}:{v.variant_code}")
                vcode = make_ascii_code(
                    prefix,
                    f"{v.variant_code}-{url_hash}-{idx + 1}" if len(src_variants) > 1 else f"{v.variant_code}-{url_hash}",
                    max_len=50,
                )
                v_recs.append(
                    (
                        vid,
                        vcode,
                        clean_text(v.variant_name, 200),
                        vcode,
                        v.price,
                        v.original_price if v.original_price and v.original_price > v.price else None,
                        clean_text(v.barcode, 50) if v.barcode else None,
                        v.image_url or (prod.images[0] if prod.images else None),
                    )
                )

        records.append(
            ScopedProductRecord(
                org_id=org_id,
                product_id=product_id,
                product_code=prod_code,
                sku=v_recs[0][3],
                brand_id=brand_id,
                brand_code=brand_code,
                category_id=cat_id,
                category_code=cat_code,
                unit_id=unit_id,
                unit_code=unit_code,
                warehouse_id=wh_id,
                location_id=loc_id,
                warehouse_code=wh_code,
                source=prod,
                variant_records=v_recs,
            )
        )

    return records


def _emit_merge_batches(
    lines: list[str],
    header_sql: str,
    rows: list[str],
    footer_sql: str,
    batch_size: int = 80,
) -> None:
    for i in range(0, len(rows), batch_size):
        chunk = rows[i : i + batch_size]
        lines.append(header_sql)
        lines.append(",\n".join(f"    {r}" for r in chunk))
        lines.append(footer_sql)
        lines.append("GO\n")


def generate_sql_seed(
    products: list[ScrapedProduct],
    output_path: Path,
    max_techzone: int = 220,
    max_freshmart: int = 160,
) -> dict[str, int]:
    records = build_scoped_records(
        products, max_techzone=max_techzone, max_freshmart=max_freshmart
    )

    # Thu thập Brands, Categories, Attributes, AttributeValues duy nhất
    brands: dict[str, tuple[str, str, str]] = {}  # brand_id -> (code, name, org_id)
    categories: dict[str, tuple[str, str, str | None, str, str, int]] = {}  # cat_id -> (code, name, parent, org_id, ind, ord)
    attributes: dict[str, tuple[str, str]] = {}  # attr_id -> (code, name)
    attr_values: dict[str, tuple[str, str]] = {}  # av_id -> (attr_id, value)

    prod_rows: list[str] = []
    var_rows: list[str] = []
    price_rows: list[str] = []
    img_rows: list[str] = []
    map_rows: list[str] = []
    snap_rows: list[str] = []
    bal_rows: list[str] = []

    cat_order = 20
    for rec in records:
        p = rec.source
        if rec.brand_id not in brands:
            brands[rec.brand_id] = (
                rec.brand_code,
                clean_text(p.brand_name, 100) or "Khác",
                rec.org_id,
            )
        if rec.category_id not in categories:
            parent_id = (
                MEGAMALL_PARENT_BY_INDUSTRY.get(p.industry_code)
                if rec.org_id == ORG_MEGAMALL_ID
                else None
            )
            categories[rec.category_id] = (
                rec.category_code,
                clean_text(p.category_name, 100),
                parent_id,
                rec.org_id,
                p.industry_code,
                cat_order,
            )
            cat_order += 1

        has_var = 1 if len(rec.variant_records) > 1 else 0
        ptype = "Variant" if has_var else "Simple"
        prod_rows.append(
            f"('{rec.product_id}', {sql_varchar(rec.product_code, 50)}, {sql_nvarchar(p.product_name, 200)}, "
            f"{sql_nvarchar(p.short_name, 100)}, '{rec.category_id}', '{rec.brand_id}', '{rec.unit_id}', "
            f"'{ptype}', NULL, {sql_varchar(rec.sku, 50)}, {sql_nvarchar(p.description, 1500)}, "
            f"{has_var}, '{rec.org_id}', {sql_varchar(p.industry_code, 30)})"
        )

        # Variants + Pricing + Inventory Snapshots + Balances
        for idx, (vid, vcode, vname, vsku, vprice, vorig, vbarcode, _vimg) in enumerate(rec.variant_records):
            var_rows.append(
                f"('{vid}', '{rec.product_id}', {sql_varchar(vcode, 50)}, {sql_nvarchar(vname, 200)}, "
                f"{sql_varchar(vbarcode, 50) if vbarcode else 'NULL'}, {sql_varchar(vsku, 50)})"
            )
            pr_id = det_uuid(f"price:{vid}")
            price_rows.append(
                f"('{pr_id}', '{vid}', {sql_decimal(vprice)}, {sql_decimal(vorig)})"
            )

            snap_id = det_uuid(f"snap:{vid}")
            bal_id = det_uuid(f"bal:{rec.warehouse_id}:{vid}")
            snap_rows.append(
                f"('{snap_id}', '{rec.product_id}', '{vid}', {sql_varchar(rec.product_code, 50)}, "
                f"{sql_varchar(vcode, 50)}, {sql_varchar(vsku, 50)}, "
                f"{sql_varchar(vbarcode, 50) if vbarcode else 'NULL'}, "
                f"{sql_nvarchar(p.product_name, 200)}, {sql_nvarchar(vname, 200)}, "
                f"{sql_varchar(rec.brand_code, 50)}, {sql_varchar(rec.category_code, 50)}, "
                f"'{rec.unit_id}', {sql_varchar(rec.unit_code, 20)}, 0)"
            )
            # Tồn kho & Giá vốn MWAC xác định (~75% giá bán)
            qty_seed = 45 if p.industry_code in ("IND-FNB", "IND-BEAUTY") else 18
            qty_on_hand = qty_seed + (int(hashlib.md5(vid.encode()).hexdigest()[:2], 16) % 35)
            avg_cost = round(vprice * 0.75, 2)
            bal_rows.append(
                f"('{bal_id}', '{rec.org_id}', '{rec.warehouse_id}', '{rec.location_id}', '{snap_id}', "
                f"'{rec.product_id}', '{vid}', '{rec.unit_id}', {sql_varchar(rec.product_code, 50)}, "
                f"{sql_nvarchar(p.product_name, 200)}, {sql_varchar(vcode, 50)}, {sql_nvarchar(vname, 200)}, "
                f"{sql_varchar(vsku, 50)}, {sql_varchar(rec.unit_code, 20)}, {sql_varchar(rec.unit_code, 20)}, "
                f"{qty_on_hand}.000, 0.000, {avg_cost:.4f})"
            )

        # ProductImages (gallery tối đa 5 ảnh)
        for img_idx, img_url in enumerate(p.images[:5]):
            if len(img_url) > 500:
                continue
            img_id = det_uuid(f"img:{rec.product_id}:{img_idx}:{img_url}")
            img_rows.append(
                f"('{img_id}', '{rec.product_id}', {sql_varchar(img_url, 500)}, {img_idx + 1})"
            )

        # Attributes / Specs (tối đa 12 thông số kỹ thuật/SP)
        seen_attr_for_prod: set[str] = set()
        for k, v in list(p.specs.items())[:12]:
            ck = clean_text(k, 100)
            cv = clean_text(v, 100)
            if not ck or not cv:
                continue
            acode = make_ascii_code("SPEC", ck, max_len=50)
            aid = det_uuid(f"attr:{acode}")
            if aid in seen_attr_for_prod:
                continue
            seen_attr_for_prod.add(aid)
            if aid not in attributes:
                attributes[aid] = (acode, ck)
            avid = det_uuid(f"attrval:{aid}:{cv.lower()}")
            if avid not in attr_values:
                attr_values[avid] = (aid, cv)
            mid = det_uuid(f"attrmap:{rec.product_id}:{aid}")
            map_rows.append(f"('{mid}', '{rec.product_id}', '{aid}', '{avid}')")

    lines: list[str] = [
        "/* =========================================================================================================",
        "   ERP ELITE — BỘ DỮ LIỆU THỰC TẾ CÀO TỪ 4 WEBSITE BÁN LẺ (RERUNNABLE / IDEMPOTENT / UUIDv5)",
        "   Nguồn: tinhocngoisao.com · dienmaycholon.com · dienmayxanh.com · bachhoaxanh.com",
        "   (nhathuoclongchau.com.vn trả về HTTP 403 Forbidden — giữ nguyên dữ liệu mẫu Nhà thuốc gốc)",
        "   ========================================================================================================= */",
        "",
        "SET NOCOUNT ON;",
        "SET XACT_ABORT ON;",
        "SET ANSI_NULLS ON;",
        "SET QUOTED_IDENTIFIER ON;",
        "GO",
        "",
        "USE Shop_CatalogDb;",
        "GO",
        "",
        "IF COL_LENGTH('cat.ProductVariantPricing', 'OriginalPrice') IS NULL",
        "    ALTER TABLE cat.ProductVariantPricing ADD OriginalPrice DECIMAL(18,2) NULL;",
        "GO",
        "",
    ]

    # 1. Brands
    brand_rows = [
        f"('{bid}', {sql_varchar(code, 50)}, {sql_nvarchar(name, 100)}, '{org_id}')"
        for bid, (code, name, org_id) in brands.items()
    ]
    _emit_merge_batches(
        lines,
        "MERGE cat.Brands AS t\nUSING (VALUES",
        brand_rows,
        ") AS s(BrandId, BrandCode, BrandName, OrganizationId)\n"
        "ON t.BrandId = CAST(s.BrandId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (BrandId, BrandCode, BrandName, IsActive, OrganizationId)\n"
        "    VALUES (CAST(s.BrandId AS UNIQUEIDENTIFIER), s.BrandCode, s.BrandName, 1, CAST(s.OrganizationId AS UNIQUEIDENTIFIER));",
    )

    # 2. Categories
    cat_rows = [
        f"('{cid}', {sql_varchar(code, 50)}, {sql_nvarchar(name, 100)}, "
        f"{repr(parent) if parent else 'NULL'}, '{org_id}', {sql_varchar(ind, 30)}, {order_no})"
        for cid, (code, name, parent, org_id, ind, order_no) in categories.items()
    ]
    _emit_merge_batches(
        lines,
        "MERGE cat.Categories AS t\nUSING (VALUES",
        cat_rows,
        ") AS s(CategoryId, CategoryCode, CategoryName, ParentCategoryId, OrganizationId, IndustryCode, DisplayOrder)\n"
        "ON t.CategoryId = CAST(s.CategoryId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (CategoryId, CategoryCode, CategoryName, ParentCategoryId, DisplayOrder, IsActive, OrganizationId, IndustryCode)\n"
        "    VALUES (CAST(s.CategoryId AS UNIQUEIDENTIFIER), s.CategoryCode, s.CategoryName, CAST(s.ParentCategoryId AS UNIQUEIDENTIFIER), s.DisplayOrder, 1, CAST(s.OrganizationId AS UNIQUEIDENTIFIER), s.IndustryCode);",
    )

    # 3. Products
    _emit_merge_batches(
        lines,
        "MERGE cat.Products AS t\nUSING (VALUES",
        prod_rows,
        ") AS s(ProductId, ProductCode, ProductName, ShortName, CategoryId, BrandId, BaseUnitId, ProductType, Barcode, SKU, Description, HasVariant, OrganizationId, IndustryCode)\n"
        "ON t.ProductId = CAST(s.ProductId AS UNIQUEIDENTIFIER)\n"
        "WHEN MATCHED THEN\n"
        "    UPDATE SET ProductName = s.ProductName, ShortName = s.ShortName, Description = s.Description, BrandId = CAST(s.BrandId AS UNIQUEIDENTIFIER), CategoryId = CAST(s.CategoryId AS UNIQUEIDENTIFIER), IndustryCode = s.IndustryCode, UpdatedAt = GETDATE()\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (ProductId, ProductCode, ProductName, ShortName, CategoryId, BrandId, BaseUnitId, ProductType, Barcode, SKU, Description, IsActive, IsSellable, IsPurchasable, HasVariant, OrganizationId, IndustryCode)\n"
        "    VALUES (CAST(s.ProductId AS UNIQUEIDENTIFIER), s.ProductCode, s.ProductName, s.ShortName, CAST(s.CategoryId AS UNIQUEIDENTIFIER), CAST(s.BrandId AS UNIQUEIDENTIFIER), CAST(s.BaseUnitId AS UNIQUEIDENTIFIER), s.ProductType, s.Barcode, s.SKU, s.Description, 1, 1, 1, s.HasVariant, CAST(s.OrganizationId AS UNIQUEIDENTIFIER), s.IndustryCode);",
        batch_size=50,
    )

    # 4. ProductVariants
    _emit_merge_batches(
        lines,
        "MERGE cat.ProductVariants AS t\nUSING (VALUES",
        var_rows,
        ") AS s(ProductVariantId, ProductId, VariantCode, VariantName, Barcode, SKU)\n"
        "ON t.ProductVariantId = CAST(s.ProductVariantId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (ProductVariantId, ProductId, VariantCode, VariantName, Barcode, SKU, IsActive, IsSellable, IsPurchasable)\n"
        "    VALUES (CAST(s.ProductVariantId AS UNIQUEIDENTIFIER), CAST(s.ProductId AS UNIQUEIDENTIFIER), s.VariantCode, s.VariantName, s.Barcode, s.SKU, 1, 1, 1);",
    )

    # 5. ProductVariantPricing
    _emit_merge_batches(
        lines,
        "MERGE cat.ProductVariantPricing AS t\nUSING (VALUES",
        price_rows,
        ") AS s(ProductVariantPricingId, ProductVariantId, Price, OriginalPrice)\n"
        "ON t.ProductVariantPricingId = CAST(s.ProductVariantPricingId AS UNIQUEIDENTIFIER)\n"
        "WHEN MATCHED THEN\n"
        "    UPDATE SET Price = s.Price, OriginalPrice = s.OriginalPrice, UpdatedAt = GETDATE()\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (ProductVariantPricingId, ProductVariantId, Price, OriginalPrice)\n"
        "    VALUES (CAST(s.ProductVariantPricingId AS UNIQUEIDENTIFIER), CAST(s.ProductVariantId AS UNIQUEIDENTIFIER), s.Price, s.OriginalPrice);",
    )

    # 6. ProductImages
    _emit_merge_batches(
        lines,
        "MERGE cat.ProductImages AS t\nUSING (VALUES",
        img_rows,
        ") AS s(ProductImageId, ProductId, ImageUrl, DisplayOrder)\n"
        "ON t.ProductImageId = CAST(s.ProductImageId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (ProductImageId, ProductId, ImageUrl, DisplayOrder, IsActive)\n"
        "    VALUES (CAST(s.ProductImageId AS UNIQUEIDENTIFIER), CAST(s.ProductId AS UNIQUEIDENTIFIER), s.ImageUrl, s.DisplayOrder, 1);",
    )

    # 7. Attributes, AttributeValues, ProductAttributeMappings
    attr_rows = [
        f"('{aid}', {sql_varchar(code, 50)}, {sql_nvarchar(name, 100)}, 'Text')"
        for aid, (code, name) in attributes.items()
    ]
    _emit_merge_batches(
        lines,
        "MERGE cat.Attributes AS t\nUSING (VALUES",
        attr_rows,
        ") AS s(AttributeId, AttributeCode, AttributeName, AttributeType)\n"
        "ON t.AttributeId = CAST(s.AttributeId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (AttributeId, AttributeCode, AttributeName, AttributeType, IsActive)\n"
        "    VALUES (CAST(s.AttributeId AS UNIQUEIDENTIFIER), s.AttributeCode, s.AttributeName, s.AttributeType, 1);",
    )

    av_rows = [
        f"('{avid}', '{aid}', {sql_nvarchar(val, 100)})"
        for avid, (aid, val) in attr_values.items()
    ]
    _emit_merge_batches(
        lines,
        "MERGE cat.AttributeValues AS t\nUSING (VALUES",
        av_rows,
        ") AS s(AttributeValueId, AttributeId, AttributeValue)\n"
        "ON t.AttributeValueId = CAST(s.AttributeValueId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (AttributeValueId, AttributeId, AttributeValue, ValueText, IsActive)\n"
        "    VALUES (CAST(s.AttributeValueId AS UNIQUEIDENTIFIER), CAST(s.AttributeId AS UNIQUEIDENTIFIER), s.AttributeValue, s.AttributeValue, 1);",
    )

    _emit_merge_batches(
        lines,
        "MERGE cat.ProductAttributeMappings AS t\nUSING (VALUES",
        map_rows,
        ") AS s(AttributeMappingId, ProductId, AttributeId, AttributeValueId)\n"
        "ON t.AttributeMappingId = CAST(s.AttributeMappingId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (AttributeMappingId, ProductId, AttributeId, AttributeValueId)\n"
        "    VALUES (CAST(s.AttributeMappingId AS UNIQUEIDENTIFIER), CAST(s.ProductId AS UNIQUEIDENTIFIER), CAST(s.AttributeId AS UNIQUEIDENTIFIER), CAST(s.AttributeValueId AS UNIQUEIDENTIFIER));",
    )

    # Cập nhật SearchNormalized không dấu cho toàn bộ sản phẩm mới
    lines.extend(
        [
            "IF OBJECT_ID('cat.fn_NormalizeVietnamese', 'FN') IS NOT NULL",
            "BEGIN",
            "    UPDATE cat.Products",
            "    SET SearchNormalized = cat.fn_NormalizeVietnamese(CONCAT(ProductCode, N' ', ProductName, N' ', ISNULL(SKU, ''), N' ', ISNULL(Barcode, '')))",
            "    WHERE SearchNormalized IS NULL OR SearchNormalized = N'';",
            "END",
            "GO",
            "",
            "/* =========================================================================================================",
            "   PHẦN 2: SHOP_INVENTORYDB — ĐẢM BẢO VỊ TRÍ KHO + SNAPSHOT + TỒN KHO ĐỒNG BỘ",
            "   ========================================================================================================= */",
            "USE Shop_InventoryDb;",
            "GO",
            "",
            "MERGE inv.StorageLocations AS t",
            "USING (VALUES",
            "    ('71000000-0000-0000-0000-000000000004', '70000000-0000-0000-0000-000000000004', 'TZ-A01', N'Kệ trưng bày TechZone Q.10', 'SHOP'),",
            "    ('71000000-0000-0000-0000-000000000005', '70000000-0000-0000-0000-000000000005', 'FM-A01', N'Quầy trưng bày FreshMart Q.7', 'SHOP')",
            ") AS s(LocationId, WarehouseId, LocationCode, LocationName, LocationType)",
            "ON t.LocationId = CAST(s.LocationId AS UNIQUEIDENTIFIER)",
            "WHEN NOT MATCHED THEN",
            "    INSERT (LocationId, WarehouseId, LocationCode, LocationName, LocationType, SequenceNo, IsPickable, IsSellable, IsActive, CreatedBy)",
            "    VALUES (CAST(s.LocationId AS UNIQUEIDENTIFIER), CAST(s.WarehouseId AS UNIQUEIDENTIFIER), s.LocationCode, s.LocationName, s.LocationType, 1, 1, 1, 1, 'scraper');",
            "GO",
            "",
        ]
    )

    # 8. CatalogVariantSnapshots
    _emit_merge_batches(
        lines,
        "MERGE inv.CatalogVariantSnapshots AS t\nUSING (VALUES",
        snap_rows,
        ") AS s(VariantSnapshotId, ProductId, ProductVariantId, ProductCode, VariantCode, SKU, Barcode, ProductNameSnapshot, VariantNameSnapshot, BrandCodeSnapshot, CategoryCodeSnapshot, BaseUnitIdRef, BaseUnitCode, HasConversion)\n"
        "ON t.VariantSnapshotId = CAST(s.VariantSnapshotId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (VariantSnapshotId, ProductId, ProductVariantId, ProductCode, VariantCode, SKU, Barcode, ProductNameSnapshot, VariantNameSnapshot, BrandCodeSnapshot, CategoryCodeSnapshot, BaseUnitIdRef, BaseUnitCode, HasConversion, IsActive)\n"
        "    VALUES (CAST(s.VariantSnapshotId AS UNIQUEIDENTIFIER), CAST(s.ProductId AS UNIQUEIDENTIFIER), CAST(s.ProductVariantId AS UNIQUEIDENTIFIER), s.ProductCode, s.VariantCode, s.SKU, s.Barcode, s.ProductNameSnapshot, s.VariantNameSnapshot, s.BrandCodeSnapshot, s.CategoryCodeSnapshot, CAST(s.BaseUnitIdRef AS UNIQUEIDENTIFIER), s.BaseUnitCode, s.HasConversion, 1);",
    )

    # 9. InventoryBalances
    _emit_merge_batches(
        lines,
        "MERGE inv.InventoryBalances AS t\nUSING (VALUES",
        bal_rows,
        ") AS s(InventoryBalanceId, OrganizationId, WarehouseId, LocationId, VariantSnapshotId, ProductRef, VariantRef, StockUnitRef, ProductCodeSnapshot, ProductNameSnapshot, VariantCodeSnapshot, VariantNameSnapshot, SKUCodeSnapshot, BaseUnitCodeSnapshot, StockUnitCodeSnapshot, QtyOnHand, QtyReserved, AvgCost)\n"
        "ON t.InventoryBalanceId = CAST(s.InventoryBalanceId AS UNIQUEIDENTIFIER)\n"
        "WHEN NOT MATCHED THEN\n"
        "    INSERT (InventoryBalanceId, OrganizationId, WarehouseId, LocationId, VariantSnapshotId, ProductRef, VariantRef, StockUnitRef, ProductCodeSnapshot, ProductNameSnapshot, VariantCodeSnapshot, VariantNameSnapshot, SKUCodeSnapshot, BaseUnitCodeSnapshot, StockUnitCodeSnapshot, QtyOnHand, QtyReserved, AvgCost, CreatedBy)\n"
        "    VALUES (CAST(s.InventoryBalanceId AS UNIQUEIDENTIFIER), CAST(s.OrganizationId AS UNIQUEIDENTIFIER), CAST(s.WarehouseId AS UNIQUEIDENTIFIER), CAST(s.LocationId AS UNIQUEIDENTIFIER), CAST(s.VariantSnapshotId AS UNIQUEIDENTIFIER), CAST(s.ProductRef AS UNIQUEIDENTIFIER), CAST(s.VariantRef AS UNIQUEIDENTIFIER), CAST(s.StockUnitRef AS UNIQUEIDENTIFIER), s.ProductCodeSnapshot, s.ProductNameSnapshot, s.VariantCodeSnapshot, s.VariantNameSnapshot, s.SKUCodeSnapshot, s.BaseUnitCodeSnapshot, s.StockUnitCodeSnapshot, s.QtyOnHand, s.QtyReserved, s.AvgCost, 'scraper');",
    )

    lines.append(
        "PRINT N'=== HOÀN TẤT NẠP DỮ LIỆU SẢN PHẨM THỰC TẾ ĐA SÀN (4 WEBSITES · 3 ORGANIZATIONS) ===';\nGO\n"
    )

    output_path.parent.mkdir(parents=True, exist_ok=True)
    # Ghi UTF-8 with BOM để sqlcmd -f 65001 đọc tiếng Việt tuyệt đối chính xác
    output_path.write_text("\n".join(lines), encoding="utf-8-sig")

    return {
        "brands": len(brands),
        "categories": len(categories),
        "products": len(records),
        "variants": len(var_rows),
        "images": len(img_rows),
        "attributes": len(attributes),
        "attribute_mappings": len(map_rows),
        "balances": len(bal_rows),
    }
