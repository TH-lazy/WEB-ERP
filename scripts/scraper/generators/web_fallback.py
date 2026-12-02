from __future__ import annotations

import json
from collections import defaultdict
from pathlib import Path
from typing import Any

from generators.sql_seed import (
    ORG_FRESHMART_ID,
    ORG_MEGAMALL_ID,
    ORG_TECHZONE_ID,
    ScopedProductRecord,
    build_scoped_records,
)
from models import ScrapedProduct


def _pick_diverse(records: list[ScopedProductRecord], limit: int) -> list[ScopedProductRecord]:
    if len(records) <= limit:
        return records
    by_cat: dict[str, list[ScopedProductRecord]] = defaultdict(list)
    for r in records:
        by_cat[r.category_code].append(r)
    # Ưu tiên sản phẩm có nhiều thông số kỹ thuật & có giá giảm để Storefront đẹp nhất
    for bucket in by_cat.values():
        bucket.sort(
            key=lambda r: (
                1 if (r.source.original_price and r.source.original_price > r.source.price) else 0,
                len(r.source.specs),
                len(r.source.images),
            ),
            reverse=True,
        )
    out: list[ScopedProductRecord] = []
    buckets = list(by_cat.values())
    max_len = max(len(b) for b in buckets)
    for idx in range(max_len):
        for b in buckets:
            if idx < len(b):
                out.append(b[idx])
                if len(out) >= limit:
                    return out
    return out


def generate_web_fallback(
    products: list[ScrapedProduct],
    output_path: Path,
    max_megamall: int = 120,
    max_techzone: int = 40,
    max_freshmart: int = 40,
    max_techzone_sql: int = 220,
    max_freshmart_sql: int = 160,
) -> int:
    all_records = build_scoped_records(
        products, max_techzone=max_techzone_sql, max_freshmart=max_freshmart_sql
    )
    mm = _pick_diverse([r for r in all_records if r.org_id == ORG_MEGAMALL_ID], max_megamall)
    tz = _pick_diverse([r for r in all_records if r.org_id == ORG_TECHZONE_ID], max_techzone)
    fm = _pick_diverse([r for r in all_records if r.org_id == ORG_FRESHMART_ID], max_freshmart)

    selected = mm + tz + fm
    payload: list[dict[str, Any]] = []
    for rec in selected:
        p = rec.source
        first_v = rec.variant_records[0]
        min_price = min(v[4] for v in rec.variant_records)
        orig_candidates = [v[5] for v in rec.variant_records if v[5] and v[5] > min_price]
        orig_price = max(orig_candidates) if orig_candidates else (
            p.original_price if (p.original_price and p.original_price > min_price) else min_price
        )
        payload.append(
            {
                "productId": rec.product_id,
                "defaultVariantId": first_v[0],
                "organizationId": rec.org_id,
                "industryCode": p.industry_code,
                "categoryId": rec.category_id,
                "categoryCode": rec.category_code,
                "categoryName": p.category_name,
                "brandId": rec.brand_id,
                "brandName": p.brand_name,
                "productCode": rec.product_code,
                "productName": p.product_name,
                "sku": rec.sku,
                "baseUnitCode": rec.unit_code,
                "minPrice": min_price,
                "originalPrice": orig_price,
                "flashSale": orig_price > min_price,
                "rating": p.rating,
                "soldCount": p.sold_count,
                "warehouseRef": rec.warehouse_code,
                "taxRate": 8 if p.industry_code in ("IND-FNB", "IND-BEAUTY") else 10,
                "description": p.description[:500],
                "specs": p.specs,
                "images": p.images[:5],
                "primaryImageUrl": p.images[0],
                "sourceSite": p.source_site,
                "variants": [
                    {
                        "variantId": v[0],
                        "sku": v[3],
                        "name": v[2],
                        "price": v[4],
                        "originalPrice": v[5],
                        "stock": 35,
                    }
                    for v in rec.variant_records
                ],
            }
        )

    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text(
        json.dumps(payload, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    return len(payload)
