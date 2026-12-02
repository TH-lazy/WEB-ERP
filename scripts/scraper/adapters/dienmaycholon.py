from __future__ import annotations

import math
import re

from adapters.base import (
    BaseSiteAdapter,
    clean_text,
    make_ascii_code,
    parse_schema_org_product,
    parse_vnd_price,
)
from http_client import PoliteHttpClient
from models import ScrapedProduct, ScrapedVariant

_LOC_RE = re.compile(r"<loc>(https?://[^<]+)</loc>", re.IGNORECASE)
_OLD_PRICE_RE = re.compile(
    r'(?:price-old|price_old|old-price|giagoc|price-market)[^>]*>([^<]{4,30})<',
    re.IGNORECASE,
)

DMCL_SITEMAP_MAP: list[tuple[str, str, str, str]] = [
    ("sitemap_tivi", "IND-APPLIANCE", "CAT-SCR-TV", "Tivi & Âm thanh"),
    ("sitemap_tu_lanh", "IND-APPLIANCE", "CAT-SCR-FRIDGE", "Tủ lạnh & Tủ đông"),
    ("sitemap_may_lanh", "IND-APPLIANCE", "CAT-SCR-AC", "Máy lạnh & Điều hòa"),
    ("sitemap_may_giat", "IND-APPLIANCE", "CAT-SCR-WASHER", "Máy giặt & Máy sấy"),
    ("sitemap_dien_thoai", "IND-MOBILE", "CAT-SCR-PHONE", "Điện thoại & Tablet"),
    ("sitemap_may_tinh_bang", "IND-MOBILE", "CAT-SCR-PHONE", "Điện thoại & Tablet"),
    ("sitemap_gia_dung", "IND-APPLIANCE", "CAT-SCR-HOMEAPP", "Điện gia dụng & Nhà bếp"),
    ("sitemap_noi_com", "IND-APPLIANCE", "CAT-SCR-HOMEAPP", "Điện gia dụng & Nhà bếp"),
    ("sitemap_may_loc_nuoc", "IND-APPLIANCE", "CAT-SCR-HOMEAPP", "Điện gia dụng & Nhà bếp"),
]

DMCL_FALLBACK_SITEMAPS = [
    "https://dienmaycholon.com/sitemap/sitemap_tivi.xml",
    "https://dienmaycholon.com/sitemap/sitemap_tu_lanh.xml",
    "https://dienmaycholon.com/sitemap/sitemap_may_lanh.xml",
    "https://dienmaycholon.com/sitemap/sitemap_may_giat.xml",
    "https://dienmaycholon.com/sitemap/sitemap_dien_thoai_di_dong.xml",
    "https://dienmaycholon.com/sitemap/sitemap_gia_dung.xml",
]


def classify_dmcl_sitemap(sitemap_url: str) -> tuple[str, str, str] | None:
    low = sitemap_url.lower()
    for key, ind, cat_code, cat_name in DMCL_SITEMAP_MAP:
        if key in low:
            return (ind, cat_code, cat_name)
    return None


class DienMayChoLonAdapter(BaseSiteAdapter):
    site_key = "dienmaycholon"

    async def discover_targets(
        self,
        client: PoliteHttpClient,
        max_products: int | None = 250,
    ) -> list[tuple[str, str, str, str]]:
        # Đọc danh sách sitemap con từ robots.txt / sitemap.xml
        sitemaps: list[str] = []
        robots = await client.get_text("https://dienmaycholon.com/robots.txt")
        if robots:
            for line in robots.splitlines():
                if line.lower().startswith("sitemap:"):
                    sm = line.split(":", 1)[1].strip()
                    if classify_dmcl_sitemap(sm):
                        sitemaps.append(sm)
        if not sitemaps:
            sitemaps = list(DMCL_FALLBACK_SITEMAPS)

        seen_sm: set[str] = set()
        unique_sms: list[tuple[str, str, str, str]] = []
        for sm in sitemaps:
            if sm in seen_sm:
                continue
            cls = classify_dmcl_sitemap(sm)
            if cls:
                seen_sm.add(sm)
                unique_sms.append((sm, cls[0], cls[1], cls[2]))

        per_sm = (
            max(20, math.ceil(max_products / max(1, len(unique_sms))))
            if max_products
            else None
        )
        seen_urls: set[str] = set()
        targets: list[tuple[str, str, str, str]] = []

        for sm_url, ind, cat_code, cat_name in unique_sms:
            if max_products and len(targets) >= max_products:
                break
            xml = await client.get_text(sm_url)
            if not xml:
                continue
            locs = _LOC_RE.findall(xml)
            added = 0
            for loc in locs:
                if loc.endswith(".xml") or loc in seen_urls:
                    continue
                # Chỉ lấy URL chi tiết sản phẩm (có tối thiểu 2 segment path: /tivi/ten-sp)
                path = loc.replace("https://dienmaycholon.com", "").strip("/")
                if "/" not in path:
                    continue
                seen_urls.add(loc)
                targets.append((loc, ind, cat_code, cat_name))
                added += 1
                if max_products and len(targets) >= max_products:
                    break
                if per_sm and added >= per_sm:
                    break
        return targets

    def parse_detail_html(
        self,
        html: str,
        url: str,
        industry_code: str,
        category_code: str,
        category_name: str,
    ) -> ScrapedProduct | None:
        parsed = parse_schema_org_product(html, url)
        if not parsed:
            return None

        price = float(parsed["price"])
        orig = parsed["original_price"]
        if orig is None:
            m = _OLD_PRICE_RE.search(html)
            if m:
                cand = parse_vnd_price(m.group(1))
                if cand and cand > price:
                    orig = cand

        slug = url.rstrip("/").rsplit("/", 1)[-1]
        vcode = make_ascii_code("DMCL", parsed["sku"] or slug, max_len=50)
        brand = parsed["brand"] or "Khác"
        specs = dict(parsed["specs"])
        specs.setdefault("Thương hiệu", brand)
        specs.setdefault("Nguồn chính hãng", "Điện Máy Chợ Lớn")

        variant = ScrapedVariant(
            variant_code=vcode,
            variant_name=clean_text(parsed["name"], 180),
            sku=vcode,
            price=price,
            original_price=orig,
            image_url=parsed["images"][0],
        )
        return ScrapedProduct(
            source_site=self.site_key,
            source_url=url,
            source_id=parsed["sku"] or slug,
            industry_code=industry_code,
            category_code=category_code,
            category_name=category_name,
            brand_name=brand,
            product_name=parsed["name"],
            short_name=clean_text(parsed["name"], 95),
            base_unit_code="PCS",
            price=price,
            original_price=orig,
            description=parsed["description"] or f"{parsed['name']} chính hãng bảo hành toàn quốc.",
            images=parsed["images"],
            specs=dict(list(specs.items())[:12]),
            variants=[variant],
            rating=parsed["rating"],
            sold_count=parsed["sold_count"],
        )

    async def fetch_product(
        self,
        client: PoliteHttpClient,
        url: str,
        industry_code: str,
        category_code: str,
        category_name: str,
    ) -> ScrapedProduct | None:
        html = await client.get_text(url)
        if not html:
            return None
        return self.parse_detail_html(
            html, url, industry_code, category_code, category_name
        )
