from __future__ import annotations

import math
import re
from typing import Any

from bs4 import BeautifulSoup

from adapters.base import (
    BaseSiteAdapter,
    clean_text,
    make_ascii_code,
    normalize_image_url,
)
from http_client import PoliteHttpClient
from models import ScrapedProduct, ScrapedVariant

_PROD_LINK_RE = re.compile(r'href="(/products/[a-z0-9\-]+)"', re.IGNORECASE)

# Danh mục trọng điểm trên tinhocngoisao.com (Haravan)
THNS_COLLECTIONS: list[tuple[str, str, str, str]] = [
    ("laptop", "IND-PC", "CAT-SCR-LAPTOP", "Laptop & Máy tính xách tay"),
    ("man-hinh-may-tinh", "IND-PC", "CAT-SCR-MONITOR", "Màn hình Máy tính"),
    ("vga-card-man-hinh", "IND-PC", "CAT-SCR-VGA", "Card màn hình (VGA)"),
    ("cpu-bo-vi-xu-ly", "IND-PC", "CAT-SCR-COMPONENT", "Linh kiện PC (CPU/RAM/SSD)"),
    ("ram-bo-nho-trong", "IND-PC", "CAT-SCR-COMPONENT", "Linh kiện PC (CPU/RAM/SSD)"),
    ("o-cung-ssd", "IND-PC", "CAT-SCR-COMPONENT", "Linh kiện PC (CPU/RAM/SSD)"),
    ("ban-phim-gaming", "IND-PC", "CAT-SCR-GEAR", "Gaming Gear & Phụ kiện PC"),
    ("chuot-gaming", "IND-PC", "CAT-SCR-GEAR", "Gaming Gear & Phụ kiện PC"),
    ("tai-nghe-gaming", "IND-PC", "CAT-SCR-GEAR", "Gaming Gear & Phụ kiện PC"),
    ("all", "IND-PC", "CAT-SCR-PC", "Máy tính & Linh kiện PC"),
]


def _haravan_price_to_vnd(raw: Any) -> float | None:
    if raw is None:
        return None
    try:
        val = float(raw)
    except (TypeError, ValueError):
        return None
    if val <= 0:
        return None
    # Haravan API (.js) trả giá theo đơn vị 1/100 VND (VD: 21900000 => 219,000 VND)
    if val >= 100000 and val % 100 == 0:
        val = val / 100.0
    return round(val, 2) if val >= 1000 else None


def _extract_specs_from_html_desc(html_desc: str) -> dict[str, str]:
    specs: dict[str, str] = {}
    if not html_desc:
        return specs
    soup = BeautifulSoup(html_desc, "lxml")
    for tr in soup.select("tr"):
        cells = [clean_text(td.get_text(" ", strip=True), 100) for td in tr.select("th, td")]
        if len(cells) >= 2 and cells[0] and cells[1] and len(cells[0]) <= 60:
            specs.setdefault(cells[0].rstrip(":"), cells[1])
    if len(specs) < 4:
        for el in soup.select("p, li"):
            txt = clean_text(el.get_text(" ", strip=True), 160)
            if ":" in txt:
                k, v = txt.split(":", 1)
                k = k.strip(" -•*:")
                v = v.strip()
                if 2 <= len(k) <= 45 and 1 <= len(v) <= 100:
                    specs.setdefault(k, v)
            if len(specs) >= 10:
                break
    return dict(list(specs.items())[:10])


class TinHocNgoiSaoAdapter(BaseSiteAdapter):
    site_key = "tinhocngoisao"
    base_url = "https://tinhocngoisao.com"

    async def discover_targets(
        self,
        client: PoliteHttpClient,
        max_products: int | None = 250,
    ) -> list[tuple[str, str, str, str]]:
        seen_urls: set[str] = set()
        results: list[tuple[str, str, str, str]] = []
        per_col = (
            max(15, math.ceil(max_products / max(1, len(THNS_COLLECTIONS) - 1)))
            if max_products
            else None
        )

        for slug, ind_code, cat_code, cat_name in THNS_COLLECTIONS:
            if max_products and len(results) >= max_products:
                break
            col_added = 0
            max_pages = 3 if max_products else 30
            if slug == "all" and max_products:
                max_pages = 8
            for page in range(1, max_pages + 1):
                if max_products and len(results) >= max_products:
                    break
                if slug != "all" and per_col and col_added >= per_col:
                    break
                col_url = f"{self.base_url}/collections/{slug}?page={page}"
                html = await client.get_text(col_url)
                if not html:
                    break
                paths = list(dict.fromkeys(_PROD_LINK_RE.findall(html)))
                if not paths:
                    break
                added_this_page = 0
                for path in paths:
                    full_url = f"{self.base_url}{path}"
                    if full_url in seen_urls:
                        continue
                    seen_urls.add(full_url)
                    results.append((full_url, ind_code, cat_code, cat_name))
                    col_added += 1
                    added_this_page += 1
                    if max_products and len(results) >= max_products:
                        break
                    if slug != "all" and per_col and col_added >= per_col:
                        break
                if added_this_page == 0:
                    break
        return results

    def parse_haravan_payload(
        self,
        payload: dict[str, Any],
        url: str,
        industry_code: str,
        category_code: str,
        category_name: str,
    ) -> ScrapedProduct | None:
        title = clean_text(payload.get("title"), 200)
        if not title:
            return None

        price = _haravan_price_to_vnd(payload.get("price"))
        orig = _haravan_price_to_vnd(payload.get("compare_at_price"))
        if orig is not None and price is not None and orig <= price:
            orig = None

        raw_imgs = payload.get("images") or []
        if not raw_imgs and payload.get("featured_image"):
            raw_imgs = [payload["featured_image"]]
        images: list[str] = []
        for img in raw_imgs:
            u = normalize_image_url(img)
            if u and u not in images:
                images.append(u)
            if len(images) >= 5:
                break

        variants: list[ScrapedVariant] = []
        for idx, v in enumerate(payload.get("variants") or []):
            if not isinstance(v, dict):
                continue
            vp = _haravan_price_to_vnd(v.get("price")) or price
            if vp is None:
                continue
            vorig = _haravan_price_to_vnd(v.get("compare_at_price"))
            if vorig is not None and vorig <= vp:
                vorig = None
            vtitle = clean_text(v.get("title"), 180)
            if not vtitle or vtitle.lower() == "default title":
                vtitle = clean_text(title, 180)
            raw_sku = clean_text(v.get("sku"), 50)
            vcode = make_ascii_code(
                "THNS",
                raw_sku or f"{payload.get('handle') or title}-V{idx + 1}",
                max_len=50,
            )
            barcode = clean_text(v.get("barcode"), 50) or None
            variants.append(
                ScrapedVariant(
                    variant_code=vcode,
                    variant_name=vtitle,
                    sku=vcode,
                    price=vp,
                    original_price=vorig,
                    barcode=barcode,
                    image_url=images[0] if images else None,
                )
            )

        if price is None and variants:
            price = min(v.price for v in variants)
        if price is None or not images:
            return None
        if not variants:
            vcode = make_ascii_code("THNS", str(payload.get("handle") or title), 50)
            variants.append(
                ScrapedVariant(
                    variant_code=vcode,
                    variant_name=clean_text(title, 180),
                    sku=vcode,
                    price=price,
                    original_price=orig,
                    image_url=images[0],
                )
            )

        raw_desc = str(payload.get("description") or payload.get("content") or "")
        specs = _extract_specs_from_html_desc(raw_desc)
        vendor = clean_text(payload.get("vendor"), 100) or "Khác"
        if vendor.lower() in ("khác", "other", "tinhocngoisao", "tin học ngôi sao"):
            vendor = "Khác"
        if payload.get("type"):
            specs.setdefault("Loại sản phẩm", clean_text(payload["type"], 100))
        specs.setdefault("Thương hiệu", vendor)
        specs.setdefault("Bảo hành", "Chính hãng 12–36 tháng")

        return ScrapedProduct(
            source_site=self.site_key,
            source_url=url,
            source_id=str(payload.get("id") or payload.get("handle") or url),
            industry_code=industry_code,
            category_code=category_code,
            category_name=category_name,
            brand_name=vendor,
            product_name=title,
            short_name=clean_text(title, 95),
            base_unit_code="PCS",
            price=price,
            original_price=orig,
            description=clean_text(raw_desc, 1400) or f"{title} chính hãng từ Tin Học Ngôi Sao.",
            images=images,
            specs=dict(list(specs.items())[:12]),
            variants=variants[:5],
            rating=4.8,
            sold_count=65,
        )

    async def fetch_product(
        self,
        client: PoliteHttpClient,
        url: str,
        industry_code: str,
        category_code: str,
        category_name: str,
    ) -> ScrapedProduct | None:
        js_url = url.rstrip("/") + ".js"
        payload = await client.get_json(js_url)
        if not isinstance(payload, dict):
            return None
        return self.parse_haravan_payload(
            payload, url, industry_code, category_code, category_name
        )
