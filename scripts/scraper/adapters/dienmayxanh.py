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
_DMX_OLD_PRICE_RE = re.compile(
    r'box-price-old[^>]*>([^<]{4,30})<',
    re.IGNORECASE,
)

DMX_URL_PREFIX_MAP: list[tuple[str, str, str, str]] = [
    ("/tivi/", "IND-APPLIANCE", "CAT-SCR-TV", "Tivi & Âm thanh"),
    ("/tu-lanh/", "IND-APPLIANCE", "CAT-SCR-FRIDGE", "Tủ lạnh & Tủ đông"),
    ("/may-lanh/", "IND-APPLIANCE", "CAT-SCR-AC", "Máy lạnh & Điều hòa"),
    ("/may-giat/", "IND-APPLIANCE", "CAT-SCR-WASHER", "Máy giặt & Máy sấy"),
    ("/may-say-quan-ao/", "IND-APPLIANCE", "CAT-SCR-WASHER", "Máy giặt & Máy sấy"),
    ("/dien-thoai/", "IND-MOBILE", "CAT-SCR-PHONE", "Điện thoại & Tablet"),
    ("/may-tinh-bang/", "IND-MOBILE", "CAT-SCR-PHONE", "Điện thoại & Tablet"),
    ("/laptop/", "IND-PC", "CAT-SCR-LAPTOP", "Laptop & Máy tính xách tay"),
    ("/may-loc-nuoc/", "IND-APPLIANCE", "CAT-SCR-HOMEAPP", "Điện gia dụng & Nhà bếp"),
    ("/noi-com-dien/", "IND-APPLIANCE", "CAT-SCR-HOMEAPP", "Điện gia dụng & Nhà bếp"),
    ("/noi-chien-khong-dau/", "IND-APPLIANCE", "CAT-SCR-HOMEAPP", "Điện gia dụng & Nhà bếp"),
    ("/bep-tu/", "IND-APPLIANCE", "CAT-SCR-HOMEAPP", "Điện gia dụng & Nhà bếp"),
]


def classify_dmx_url(url: str) -> tuple[str, str, str] | None:
    low = url.lower()
    for prefix, ind, cat_code, cat_name in DMX_URL_PREFIX_MAP:
        if prefix in low:
            return (ind, cat_code, cat_name)
    return None


class DienMayXanhAdapter(BaseSiteAdapter):
    site_key = "dienmayxanh"

    async def discover_targets(
        self,
        client: PoliteHttpClient,
        max_products: int | None = 250,
    ) -> list[tuple[str, str, str, str]]:
        # Đọc sitemap sản phẩm chính thức của Điện Máy Xanh
        buckets: dict[str, list[tuple[str, str, str, str]]] = {}
        seen_urls: set[str] = set()

        # 1) Ưu tiên lấy sản phẩm đang bán mới nhất từ 12 trang danh mục chính
        for prefix, ind, cat_code, cat_name in DMX_URL_PREFIX_MAP:
            cat_url = f"https://www.dienmayxanh.com{prefix.rstrip('/')}"
            html = await client.get_text(cat_url)
            if not html:
                continue
            for rel in re.findall(rf'href="({re.escape(prefix)}[^"#?]+)"', html):
                full = f"https://www.dienmayxanh.com{rel}"
                if full not in seen_urls:
                    seen_urls.add(full)
                    buckets.setdefault(cat_code, []).append((full, ind, cat_code, cat_name))

        # 2) Bổ sung từ sitemap sản phẩm MỚI NHẤT (đảo ngược từ 2026 -> 2024 vì sitemap xếp từ 2014)
        root_xml = await client.get_text("https://www.dienmayxanh.com/newsitemap/sitemap-product")
        if root_xml:
            locs = _LOC_RE.findall(root_xml)
            sub_sitemaps = [u for u in locs if "sitemap" in u.lower()][::-1]
            for sm in sub_sitemaps[:30]:
                if max_products and sum(len(v) for v in buckets.values()) >= max_products * 2:
                    break
                sub_xml = await client.get_text(sm)
                if not sub_xml:
                    continue
                for u in _LOC_RE.findall(sub_xml):
                    cls = classify_dmx_url(u)
                    if cls and u not in seen_urls:
                        seen_urls.add(u)
                        buckets.setdefault(cls[1], []).append((u, cls[0], cls[1], cls[2]))

        # Round-robin phân bổ đều mọi nhóm ngành (TV, Tủ lạnh, Máy lạnh, Máy giặt, ĐT, Laptop, Gia dụng)
        if not max_products:
            out: list[tuple[str, str, str, str]] = []
            for items in buckets.values():
                out.extend(items)
            return out

        results: list[tuple[str, str, str, str]] = []
        bucket_lists = list(buckets.values())
        if not bucket_lists:
            return results
        per_bucket = max(15, math.ceil(max_products / len(bucket_lists)))
        for idx in range(max(len(b) for b in bucket_lists)):
            for b in bucket_lists:
                if idx < len(b) and idx < per_bucket + 20:
                    results.append(b[idx])
                    if len(results) >= max_products:
                        return results
        return results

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
            m = _DMX_OLD_PRICE_RE.search(html)
            if m:
                cand = parse_vnd_price(m.group(1))
                if cand and cand > price:
                    orig = cand

        slug = url.rstrip("/").rsplit("/", 1)[-1]
        vcode = make_ascii_code("DMX", parsed["sku"] or slug, max_len=50)
        brand = parsed["brand"] or "Khác"
        specs = dict(parsed["specs"])
        specs.setdefault("Thương hiệu", brand)
        specs.setdefault("Bảo hành", "Chính hãng tận nhà")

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
            description=parsed["description"] or f"{parsed['name']} chính hãng tại Điện Máy Xanh.",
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
