from __future__ import annotations

import re

from adapters.base import (
    BaseSiteAdapter,
    clean_text,
    make_ascii_code,
    parse_schema_org_product,
    strip_vietnamese,
)
from http_client import PoliteHttpClient
from models import ScrapedProduct, ScrapedVariant

_LOC_RE = re.compile(r"<loc>(https?://[^<]+)</loc>", re.IGNORECASE)

# Ánh xạ nhóm URL Bách Hóa Xanh -> Ngành hàng & Danh mục ERP ELITE
BHX_BEAUTY_KEYWORDS = (
    "/dau-goi",
    "/dau-xa",
    "/sua-tam",
    "/sua-rua-mat",
    "/kem-chong-nang",
    "/kem-duong",
    "/nuoc-tay-trang",
    "/mat-na",
    "/kem-danh-rang",
    "/lan-khu-mui",
    "/son-moi",
    "/nuoc-hoa",
    "/cham-soc-da",
    "/duong-the",
)

BHX_CATEGORY_RULES: list[tuple[tuple[str, ...], str, str, str]] = [
    (BHX_BEAUTY_KEYWORDS, "IND-BEAUTY", "CAT-SCR-SKINCARE", "Chăm sóc cá nhân & Mỹ phẩm"),
    (("/bia", "/nuoc-ngot", "/nuoc-tang-luc", "/nuoc-suoi", "/tra-dong-chai", "/nuoc-ep", "/ca-phe"), "IND-FNB", "CAT-SCR-DRINK", "Bia & Nước giải khát"),
    (("/sua-tuoi", "/sua-chua", "/sua-hat", "/sua-dac", "/sua-bot", "/sua-trai-cay"), "IND-FNB", "CAT-SCR-DAIRY", "Sữa & Chế phẩm sữa"),
    (("/mi-", "/pho-", "/chao-", "/bun-", "/hu-tieu", "/gao", "/ngu-coc"), "IND-FNB", "CAT-SCR-FOOD", "Mì, Gạo & Thực phẩm khô"),
    (("/nuoc-mam", "/nuoc-tuong", "/dau-an", "/hat-nem", "/tuong-ot", "/gia-vi"), "IND-FNB", "CAT-SCR-SPICE", "Gia vị & Dầu ăn"),
    (("/banh-", "/keo-", "/snack", "/socola"), "IND-FNB", "CAT-SCR-SNACK", "Bánh kẹo & Ăn vặt"),
    (("/thit-", "/ca-", "/hai-san", "/rau-", "/trai-cay", "/trung-"), "IND-FNB", "CAT-SCR-FRESH", "Thực phẩm tươi sống"),
]


def classify_bhx_url(url: str) -> tuple[str, str, str]:
    low = url.lower()
    for keys, ind, cat_code, cat_name in BHX_CATEGORY_RULES:
        if any(k in low for k in keys):
            return (ind, cat_code, cat_name)
    return ("IND-FNB", "CAT-SCR-GROCERY", "Tạp hóa & Tiêu dùng nhanh")


def infer_fnb_unit(product_name: str) -> str:
    low = strip_vietnamese(product_name).lower()
    if "thung" in low:
        return "CARTON"
    if "tuyp" in low:
        return "TUBE"
    if "lon " in low or low.endswith(" lon"):
        return "CAN"
    if "hop " in low or " hop" in low:
        return "BOX"
    if "tui " in low or " tui" in low or "bich" in low:
        return "BAG"
    if "goi " in low or "loc " in low or "combo" in low:
        return "PACK"
    return "PCS"


class BachHoaXanhAdapter(BaseSiteAdapter):
    site_key = "bachhoaxanh"

    async def discover_targets(
        self,
        client: PoliteHttpClient,
        max_products: int | None = 250,
    ) -> list[tuple[str, str, str, str]]:
        root_xml = await client.get_text("https://www.bachhoaxanh.com/sitemapnew/sitemap-product")
        if not root_xml:
            return []
        sub_sitemaps = _LOC_RE.findall(root_xml)
        if not sub_sitemaps:
            return []

        # Lấy rải đều trên toàn bộ 215 sitemap con (bước nhảy đều) để phủ đủ mọi nhóm hàng F&B + Mỹ phẩm!
        if max_products:
            step = max(1, len(sub_sitemaps) // 45)
            chosen_sms = sub_sitemaps[::step][:45]
        else:
            chosen_sms = sub_sitemaps

        buckets: dict[str, list[tuple[str, str, str, str]]] = {}
        seen_urls: set[str] = set()
        for sm in chosen_sms:
            sub_xml = await client.get_text(sm)
            if not sub_xml:
                continue
            locs = _LOC_RE.findall(sub_xml)
            # Lấy tối đa 15 sản phẩm/sitemap con khi có giới hạn để đa dạng tối đa danh mục
            cap = 15 if max_products else len(locs)
            for u in locs[:cap]:
                if u in seen_urls or u.endswith(".xml"):
                    continue
                seen_urls.add(u)
                ind, cat_code, cat_name = classify_bhx_url(u)
                buckets.setdefault(cat_code, []).append((u, ind, cat_code, cat_name))

        if not max_products:
            out: list[tuple[str, str, str, str]] = []
            for items in buckets.values():
                out.extend(items)
            return out

        results: list[tuple[str, str, str, str]] = []
        bucket_lists = list(buckets.values())
        if not bucket_lists:
            return results
        for idx in range(max(len(b) for b in bucket_lists)):
            for b in bucket_lists:
                if idx < len(b):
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

        slug = url.rstrip("/").rsplit("/", 1)[-1]
        vcode = make_ascii_code("BHX", parsed["sku"] or slug, max_len=50)
        brand = parsed["brand"] or "Bách Hóa Xanh"
        unit_code = infer_fnb_unit(parsed["name"])
        specs = dict(parsed["specs"])
        specs.setdefault("Thương hiệu", brand)
        specs.setdefault("Quy cách / ĐVT", unit_code)
        specs.setdefault("Quản lý hạn sử dụng", "FEFO (Hết hạn trước xuất trước)")

        variant = ScrapedVariant(
            variant_code=vcode,
            variant_name=clean_text(parsed["name"], 180),
            sku=vcode,
            price=float(parsed["price"]),
            original_price=parsed["original_price"],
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
            base_unit_code=unit_code,
            price=float(parsed["price"]),
            original_price=parsed["original_price"],
            description=parsed["description"] or f"{parsed['name']} tươi ngon, chính hãng tại Bách Hóa Xanh.",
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
