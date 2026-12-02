from __future__ import annotations

import hashlib
import html as html_lib
import json
import re
import unicodedata
from abc import ABC, abstractmethod
from typing import Any

from bs4 import BeautifulSoup

from http_client import PoliteHttpClient
from models import ScrapedProduct

_WS_RE = re.compile(r"\s+")
_NON_ALNUM_RE = re.compile(r"[^A-Z0-9]+")
_LD_JSON_RE = re.compile(
    r'<script[^>]+type=["\']application/ld\+json["\'][^>]*>(.*?)</script>',
    re.IGNORECASE | re.DOTALL,
)


def strip_vietnamese(text: str) -> str:
    text = text.replace("đ", "d").replace("Đ", "D")
    nfd = unicodedata.normalize("NFD", text)
    return "".join(ch for ch in nfd if unicodedata.category(ch) != "Mn")


def clean_text(raw: Any, max_len: int = 1500) -> str:
    if raw is None:
        return ""
    s = str(raw).replace("\x00", "")
    if "<" in s and ">" in s:
        s = BeautifulSoup(s, "lxml").get_text(" ", strip=True)
    s = html_lib.unescape(s)
    s = _WS_RE.sub(" ", s).strip()
    if max_len > 0 and len(s) > max_len:
        s = s[:max_len].rstrip()
    return s


def make_ascii_code(prefix: str, text: str, max_len: int = 50) -> str:
    clean_prefix = _NON_ALNUM_RE.sub("", strip_vietnamese(prefix).upper())[:10]
    norm = strip_vietnamese(text).upper()
    slug = _NON_ALNUM_RE.sub("-", norm).strip("-")
    if not slug:
        slug = hashlib.md5(text.encode("utf-8")).hexdigest()[:10].upper()
    base = f"{clean_prefix}-{slug}" if clean_prefix else slug
    if len(base) <= max_len:
        return base
    suffix = hashlib.md5(text.encode("utf-8")).hexdigest()[:6].upper()
    cut = max(1, max_len - len(suffix) - 1)
    return f"{base[:cut].rstrip('-')}-{suffix}"[:max_len]


def normalize_image_url(url: Any) -> str | None:
    if not isinstance(url, str):
        return None
    u = url.strip().replace("\x00", "")
    if not u:
        return None
    if u.startswith("//"):
        u = "https:" + u
    if not (u.startswith("https://") or u.startswith("http://")):
        return None
    if len(u) > 500:
        return None
    return u


def parse_vnd_price(value: Any) -> float | None:
    if value is None or isinstance(value, bool):
        return None
    if isinstance(value, (int, float)):
        val = float(value)
        return round(val, 2) if val > 0 else None
    s = str(value).strip()
    if not s:
        return None
    # Loại bỏ ký hiệu tiền tệ và khoảng trắng
    s = re.sub(r"[^\d.,]", "", s)
    if not s:
        return None
    # Xử lý dạng "15.990.000" hoặc "299,000" (nhiều dấu ngăn cách nghìn hoặc 3 chữ số sau dấu)
    if re.fullmatch(r"\d{1,3}(\.\d{3})+", s):
        s = s.replace(".", "")
    elif re.fullmatch(r"\d{1,3}(,\d{3})+", s):
        s = s.replace(",", "")
    else:
        s = s.replace(",", "")
    try:
        val = float(s)
        return round(val, 2) if val > 0 else None
    except ValueError:
        return None


def _extract_images(raw_img: Any) -> list[str]:
    candidates: list[str] = []
    if isinstance(raw_img, str):
        candidates.append(raw_img)
    elif isinstance(raw_img, dict):
        for key in ("url", "contentUrl", "@id"):
            if isinstance(raw_img.get(key), str):
                candidates.append(raw_img[key])
                break
    elif isinstance(raw_img, list):
        for item in raw_img:
            candidates.extend(_extract_images(item))

    out: list[str] = []
    seen: set[str] = set()
    for c in candidates:
        u = normalize_image_url(c)
        if u and u not in seen:
            seen.add(u)
            out.append(u)
    return out


def _extract_brand(raw_brand: Any) -> str:
    if isinstance(raw_brand, str):
        return clean_text(raw_brand, 100)
    if isinstance(raw_brand, list):
        for item in raw_brand:
            b = _extract_brand(item)
            if b:
                return b
        return ""
    if isinstance(raw_brand, dict):
        return _extract_brand(raw_brand.get("name"))
    return ""


def _extract_prices(raw_offers: Any) -> tuple[float | None, float | None]:
    prices: list[float] = []
    high_prices: list[float] = []

    def walk(obj: Any) -> None:
        if isinstance(obj, list):
            for it in obj:
                walk(it)
            return
        if not isinstance(obj, dict):
            return
        for k in ("price", "lowPrice"):
            p = parse_vnd_price(obj.get(k))
            if p is not None:
                prices.append(p)
        hp = parse_vnd_price(obj.get("highPrice"))
        if hp is not None:
            high_prices.append(hp)
        if "offers" in obj:
            walk(obj["offers"])

    walk(raw_offers)
    if not prices and high_prices:
        return min(high_prices), None
    if not prices:
        return None, None
    sale_price = min(prices)
    all_highs = [p for p in (prices + high_prices) if p > sale_price]
    original_price = max(all_highs) if all_highs else None
    return sale_price, original_price


def _extract_specs(raw_props: Any) -> dict[str, str]:
    specs: dict[str, str] = {}
    if not isinstance(raw_props, list):
        return specs
    for item in raw_props:
        if not isinstance(item, dict):
            continue
        name = clean_text(item.get("name"), 100)
        val = item.get("value")
        if isinstance(val, list):
            val = ", ".join(clean_text(v, 100) for v in val if v is not None)
        value = clean_text(val, 100)
        if name and value and name not in specs:
            specs[name] = value
    return specs


def _find_product_node(obj: Any) -> dict[str, Any] | None:
    if isinstance(obj, list):
        for item in obj:
            found = _find_product_node(item)
            if found:
                return found
        return None
    if not isinstance(obj, dict):
        return None
    node_type = obj.get("@type")
    if isinstance(node_type, str) and node_type.lower() == "product":
        return obj
    if isinstance(node_type, list) and any(
        isinstance(t, str) and t.lower() == "product" for t in node_type
    ):
        return obj
    if "@graph" in obj:
        return _find_product_node(obj["@graph"])
    return None


def parse_schema_org_product(html: str, source_url: str) -> dict[str, Any] | None:
    product_node: dict[str, Any] | None = None
    for raw_block in _LD_JSON_RE.findall(html):
        block = raw_block.strip()
        if not block:
            continue
        try:
            data = json.loads(block)
        except json.JSONDecodeError:
            # Một số trang có ký tự điều khiển chưa escape trong JSON-LD
            try:
                cleaned_block = re.sub(r"[\x00-\x1f]", " ", block)
                data = json.loads(cleaned_block)
            except json.JSONDecodeError:
                continue
        found = _find_product_node(data)
        if found:
            product_node = found
            break

    if not product_node:
        return None

    name = clean_text(product_node.get("name"), 200)
    price, original_price = _extract_prices(product_node.get("offers"))
    images = _extract_images(product_node.get("image"))
    if not name or price is None or not images:
        return None

    brand = _extract_brand(product_node.get("brand"))
    sku = clean_text(product_node.get("sku") or product_node.get("mpn"), 50)
    description = clean_text(product_node.get("description"), 1500)
    specs = _extract_specs(product_node.get("additionalProperty"))
    category = clean_text(product_node.get("category"), 100)

    rating = 4.8
    sold_count = 50
    agg = product_node.get("aggregateRating")
    if isinstance(agg, dict):
        try:
            rv = float(agg.get("ratingValue") or 0)
            if 1.0 <= rv <= 5.0:
                rating = round(rv, 1)
        except (TypeError, ValueError):
            pass
        try:
            rc = int(agg.get("reviewCount") or agg.get("ratingCount") or 0)
            if rc > 0:
                sold_count = max(25, rc * 3)
        except (TypeError, ValueError):
            pass

    return {
        "url": source_url,
        "name": name,
        "price": price,
        "original_price": original_price,
        "brand": brand,
        "sku": sku,
        "description": description,
        "images": images[:5],
        "specs": dict(list(specs.items())[:12]),
        "category": category,
        "rating": rating,
        "sold_count": sold_count,
    }


class BaseSiteAdapter(ABC):
    site_key: str

    @abstractmethod
    async def discover_targets(
        self,
        client: PoliteHttpClient,
        max_products: int | None = 250,
    ) -> list[tuple[str, str, str, str]]:
        """Return list of (url, industry_code, category_code, category_name)."""

    @abstractmethod
    async def fetch_product(
        self,
        client: PoliteHttpClient,
        url: str,
        industry_code: str,
        category_code: str,
        category_name: str,
    ) -> ScrapedProduct | None:
        """Fetch and normalize a single product."""
