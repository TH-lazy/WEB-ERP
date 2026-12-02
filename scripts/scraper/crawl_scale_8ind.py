from __future__ import annotations

import argparse
import asyncio
import json
import sys
import time
from pathlib import Path
from typing import Any

from adapters.bachhoaxanh import infer_fnb_unit
from adapters.base import clean_text, make_ascii_code, normalize_image_url, parse_vnd_price
from adapters.dienmaycholon import DienMayChoLonAdapter
from adapters.dienmayxanh import DienMayXanhAdapter
from http_client import PoliteHttpClient
from models import ScrapedProduct, ScrapedVariant

SCRAPER_DIR = Path(__file__).resolve().parent
SCALE_DATA_DIR = SCRAPER_DIR / "data" / "scale_8ind"

# Cấu hình nguồn công khai (đã kiểm chứng HTTP 200) cho đủ 8 ngành nghề ERP ELITE (mục tiêu >= 5.000 SP thật/ngành)
# Tuple Haravan/Shopify: (base_url, site_key, cat_code, cat_name, endpoint_path)
INDUSTRY_SOURCES: dict[str, dict[str, Any]] = {
    "IND-MOBILE": {
        "org_id": "70000000-0000-0000-0000-000000000001",
        "haravan_stores": [
            ("https://anker.vn", "anker", "CAT-MOB-ANKER", "Sạc, Cáp & Phụ kiện Anker", "/collections/all/products.json"),
            ("https://baseus.vn", "baseus", "CAT-MOB-BASEUS", "Phụ kiện Điện thoại Baseus", "/collections/all/products.json"),
            ("https://broshop.vn", "broshop", "CAT-MOB-BROSHOP", "Điện thoại, Tablet & Phụ kiện", "/collections/all/products.json"),
            ("https://mistore.com.vn", "mistore", "CAT-MOB-XIAOMI", "Điện thoại & Thiết bị Xiaomi", "/collections/all/products.json"),
        ],
    },
    "IND-PC": {
        "org_id": "70000000-0000-0000-0000-000000000002",
        "haravan_stores": [
            ("https://tinhocngoisao.com", "tinhocngoisao", "CAT-PC-THNS", "PC, Laptop & Linh kiện", "/collections/all/products.json"),
            ("https://memoryzone.com.vn", "memoryzone", "CAT-PC-MEMZONE", "SSD, RAM, Laptop & Linh kiện", "/collections/all/products.json"),
            ("https://xgear.net", "xgear", "CAT-PC-XGEAR", "Laptop Gaming & Màn hình", "/collections/all/products.json"),
            ("https://playzone.vn", "playzone", "CAT-PC-PLAYZONE", "Gaming Gear & Phụ kiện PC", "/collections/all/products.json"),
        ],
    },
    "IND-APPLIANCE": {
        "org_id": "70000000-0000-0000-0000-000000000003",
        "haravan_stores": [
            ("https://mistore.com.vn", "mistore_app", "CAT-APP-SMART", "Gia dụng Thông minh Xiaomi", "/collections/all/products.json"),
        ],
        "extra_sitemap_adapters": ["dienmaycholon", "dienmayxanh"],
    },
    "IND-FASHION": {
        "org_id": "70000000-0000-0000-0000-000000000004",
        "haravan_stores": [
            ("https://nemshop.vn", "nemshop", "CAT-FASH-WOMEN", "Thời trang Công sở Nữ NEM", "/collections/all/products.json"),
            ("https://thoitrangkhatoco.vn", "khatoco", "CAT-FASH-MEN", "Thời trang Nam Khatoco", "/collections/all/products.json"),
            ("https://biluxury.vn", "biluxury", "CAT-FASH-MEN", "Thời trang Nam Biluxury", "/collections/all/products.json"),
            ("https://icondenim.com", "icondenim", "CAT-FASH-MEN", "Thời trang Nam ICONDENIM", "/collections/all/products.json"),
            ("https://coupletx.com", "coupletx", "CAT-FASH-UNISEX", "Thời trang Unisex CoupleTX", "/collections/all/products.json"),
            ("https://dirtycoins.vn", "dirtycoins", "CAT-FASH-STREET", "Streetwear DirtyCoins", "/collections/all/products.json"),
            ("https://hades.vn", "hades", "CAT-FASH-STREET", "Streetwear Hades", "/collections/all/products.json"),
            ("https://swe.vn", "swe", "CAT-FASH-STREET", "Streetwear SWE", "/collections/all/products.json"),
            ("https://degrey.vn", "degrey", "CAT-FASH-STREET", "Thời trang Degrey", "/collections/all/products.json"),
            ("https://aristino.com", "aristino", "CAT-FASH-MEN", "Thời trang Nam Aristino", "/collections/all/products.json"),
            ("https://www.160store.com", "160store", "CAT-FASH-MEN", "Thời trang Nam 160STORE", "/collections/all/products.json"),
            ("https://torano.vn", "torano", "CAT-FASH-MEN", "Thời trang Nam Torano", "/collections/all/products.json"),
            ("https://marc.com.vn", "marc", "CAT-FASH-WOMEN", "Thời trang Nữ MARC", "/collections/all/products.json"),
        ],
    },
    "IND-FOOTWEAR": {
        "org_id": "70000000-0000-0000-0000-000000000005",
        "haravan_stores": [
            ("https://www.supersports.com.vn", "supersports", "CAT-FOOT-SPORT", "Giày Thể thao Supersports", "/products.json"),
            ("https://www.skechersvn.vn", "skechers", "CAT-FOOT-SKECHERS", "Giày Sneaker Skechers", "/products.json"),
            ("https://www.crocs.com.vn", "crocs", "CAT-FOOT-CROCS", "Giày Dép Crocs Chính hãng", "/products.json"),
            ("https://lining.com.vn", "lining", "CAT-FOOT-LINING", "Giày Thể thao Li-Ning", "/collections/all/products.json"),
            ("https://anta.com.vn", "anta", "CAT-FOOT-ANTA", "Giày Thể thao Anta", "/collections/all/products.json"),
            ("https://maxxsport.com.vn", "maxxsport", "CAT-FOOT-MAXX", "Giày Thể thao MaxxSport", "/collections/all/products.json"),
            ("https://samsonite-vietnam.com", "samsonite", "CAT-BAG-VALI", "Vali & Balo Samsonite", "/collections/all/products.json"),
            ("https://hol.com.vn", "hol", "CAT-BAG-VALI", "Vali & Balo House of Luggage", "/collections/all/products.json"),
            ("https://lug.vn", "lug", "CAT-BAG-VALI", "Vali, Balo & Túi Du lịch LUG", "/collections/all/products.json"),
            ("https://vansvietnam.com.vn", "vans", "CAT-FOOT-VANS", "Giày Sneaker Vans", "/collections/all/products.json"),
            ("https://www.wear.com.vn", "wear", "CAT-FOOT-WEAR", "Giày Sneaker Wear VN", "/collections/all/products.json"),
            ("https://merlyshoes.com", "merly", "CAT-FOOT-MERLY", "Giày Nữ Merly", "/collections/all/products.json"),
            ("https://hapas.vn", "hapas", "CAT-BAG-HAPAS", "Túi xách Nữ Hapas", "/collections/all/products.json"),
            ("https://idigo.vn", "idigo", "CAT-BAG-IDIGO", "Túi xách & Balo IDIGO", "/collections/all/products.json"),
            ("https://bitis.com.vn", "bitis", "CAT-FOOT-BITIS", "Giày Sneaker & Sandal Biti's", "/collections/all/products.json"),
        ],
    },
    "IND-JEWELRY": {
        "org_id": "70000000-0000-0000-0000-000000000006",
        "haravan_stores": [
            ("https://jemmia.vn", "jemmia", "CAT-JEW-DIAMOND", "Kim cương GIA & Trang sức Vàng Jemmia", "/collections/all/products.json"),
            ("https://katjewelry.vn", "katjewelry", "CAT-JEW-SILVER", "Trang sức Bạc 925 Kat Jewelry", "/collections/all/products.json"),
            ("https://helios.vn", "helios", "CAT-JEW-HELIOS", "Trang sức Bạc Thủ công Helios", "/products.json"),
            ("https://www.maisononline.vn", "maison", "CAT-JEW-LUXURY", "Trang sức, Đồng hồ & Phụ kiện Cao cấp", "/collections/all/products.json"),
        ],
    },
    "IND-BEAUTY": {
        "org_id": "70000000-0000-0000-0000-000000000007",
        "haravan_stores": [
            ("https://thegioiskinfood.com", "thegioiskinfood", "CAT-BEAU-SKIN", "Mỹ phẩm & Chăm sóc da Skinfood", "/collections/all/products.json"),
            ("https://lamthaocosmetics.vn", "lamthao", "CAT-BEAU-LAMTHAO", "Mỹ phẩm Chính hãng Lam Thảo", "/collections/all/products.json"),
            ("https://abbeautyworld.com", "abbeauty", "CAT-BEAU-AB", "Siêu thị Mỹ phẩm AB Beauty", "/collections/all/products.json"),
        ],
    },
    "IND-FNB": {
        "org_id": "70000000-0000-0000-0000-000000000008",
        "haravan_stores": [
            ("https://sakukostore.com.vn", "sakuko", "CAT-FNB-SAKUKO", "Thực phẩm & Hàng tiêu dùng Nhật Bản", "/collections/all/products.json"),
            ("https://farmersmarket.vn", "farmersmarket", "CAT-FNB-FRESH", "Thực phẩm Sạch & Trái cây Farmers", "/collections/all/products.json"),
            ("https://namanmarket.com", "namanmarket", "CAT-FNB-NAMAN", "Thực phẩm Nhập khẩu Nam An", "/collections/all/products.json"),
            ("https://www.organica.vn", "organica", "CAT-FNB-ORGANIC", "Thực phẩm Hữu cơ Organica", "/collections/all/products.json"),
            ("https://homefarm.vn", "homefarm", "CAT-FNB-MEAT", "Thịt bò & Hải sản Nhập khẩu Homefarm", "/collections/all/products.json"),
            ("https://haisanhoanggia.com", "haisanhoanggia", "CAT-FNB-SEAFOOD", "Hải sản Tươi sống Hoàng Gia", "/collections/all/products.json"),
            ("https://www.thtruemart.vn", "thtruemart", "CAT-FNB-DAIRY", "Sữa tươi & Đồ uống TH true MILK", "/collections/all/products.json"),
        ],
    },
}


def upgrade_tiki_image(url: Any) -> str | None:
    u = normalize_image_url(url)
    if not u:
        return None
    u = u.replace("/cache/280x280/", "/cache/750x750/")
    return u if len(u) <= 500 else normalize_image_url(url)


def parse_tiki_listing_item(
    item: dict[str, Any],
    industry_code: str,
    category_code: str,
    category_name: str,
) -> ScrapedProduct | None:
    pid = item.get("id")
    name = clean_text(item.get("name"), 200)
    price = item.get("price")
    img = upgrade_tiki_image(item.get("thumbnail_url"))
    if not pid or not name or not price or not img:
        return None
    try:
        price_f = round(float(price), 2)
    except (TypeError, ValueError):
        return None
    if price_f <= 0:
        return None

    orig_raw = item.get("original_price") or item.get("list_price")
    orig_f: float | None = None
    try:
        if orig_raw and float(orig_raw) > price_f:
            orig_f = round(float(orig_raw), 2)
    except (TypeError, ValueError):
        pass

    brand = clean_text(item.get("brand_name"), 100) or "Chính hãng"
    url_path = str(item.get("url_path") or f"p{pid}.html").lstrip("/")
    source_url = f"https://tiki.vn/{url_path.split('?')[0]}"
    raw_sku = clean_text(item.get("sku"), 50)
    vcode = make_ascii_code("TIKI", raw_sku or str(pid), max_len=50)

    rating = 4.8
    try:
        rv = float(item.get("rating_average") or 0)
        if 1.0 <= rv <= 5.0:
            rating = round(rv, 1)
    except (TypeError, ValueError):
        pass

    sold = 35
    qs = item.get("quantity_sold")
    if isinstance(qs, dict) and qs.get("value"):
        try:
            sold = max(1, int(qs["value"]))
        except (TypeError, ValueError):
            pass

    unit_code = "PCS"
    if industry_code in ("IND-FNB", "IND-BEAUTY"):
        unit_code = infer_fnb_unit(name)
    elif industry_code == "IND-FOOTWEAR" and any(w in name.lower() for w in ("giày", "dép", "sandal", "boot")):
        unit_code = "PAIR"

    specs: dict[str, str] = {
        "Thương hiệu": brand,
        "Danh mục": clean_text(category_name, 100),
    }
    if item.get("discount_rate"):
        specs["Ưu đãi"] = f"Giảm {item['discount_rate']}%"
    if sold > 0:
        specs["Đã bán"] = f"{sold:,} sản phẩm"

    desc = clean_text(item.get("short_description"), 1200) or (
        f"{name} — Thương hiệu {brand}, thuộc nhóm {category_name}, phân phối chính hãng."
    )

    variant = ScrapedVariant(
        variant_code=vcode,
        variant_name=clean_text(name, 180),
        sku=vcode,
        price=price_f,
        original_price=orig_f,
        barcode=raw_sku if raw_sku and raw_sku.isdigit() and len(raw_sku) <= 20 else None,
        image_url=img,
    )

    return ScrapedProduct(
        source_site="tiki",
        source_url=source_url,
        source_id=str(pid),
        industry_code=industry_code,
        category_code=category_code,
        category_name=clean_text(category_name, 100),
        brand_name=brand,
        product_name=name,
        short_name=clean_text(name, 95),
        base_unit_code=unit_code,
        price=price_f,
        original_price=orig_f,
        description=desc,
        images=[img],
        specs=specs,
        variants=[variant],
        rating=rating,
        sold_count=sold,
    )


def parse_haravan_collection_item(
    item: dict[str, Any],
    base_url: str,
    site_key: str,
    industry_code: str,
    category_code: str,
    category_name: str,
) -> ScrapedProduct | None:
    title = clean_text(item.get("title") or item.get("name"), 200)
    handle = str(item.get("handle") or item.get("alias") or "").strip().lstrip("/")
    if not title or not handle:
        return None
    raw_imgs = item.get("images") or []
    if not raw_imgs and isinstance(item.get("featured_image"), dict):
        raw_imgs = [item["featured_image"]]
    images: list[str] = []
    for im in raw_imgs:
        src = im.get("src") if isinstance(im, dict) else im
        u = normalize_image_url(src)
        if u and u not in images:
            images.append(u)
        if len(images) >= 4:
            break
    if not images:
        for v in item.get("variants") or []:
            if isinstance(v, dict) and isinstance(v.get("featured_image"), dict):
                u = normalize_image_url(v["featured_image"].get("src"))
                if u:
                    images.append(u)
                    break
    if not images:
        return None

    variants_raw = item.get("variants") or []
    variants: list[ScrapedVariant] = []
    min_price: float | None = None
    max_orig: float | None = None
    for idx, v in enumerate(variants_raw[:4]):
        if not isinstance(v, dict):
            continue
        vp = parse_vnd_price(v.get("price"))
        if vp is None or vp < 1000:
            continue
        vorig = parse_vnd_price(v.get("compare_at_price"))
        if vorig is not None and vorig <= vp:
            vorig = None
        if min_price is None or vp < min_price:
            min_price = vp
        if vorig and (max_orig is None or vorig > max_orig):
            max_orig = vorig

        vtitle = clean_text(v.get("title"), 180)
        if not vtitle or vtitle.lower() == "default title":
            vtitle = clean_text(title, 180)
        vcode = make_ascii_code(
            site_key[:6],
            clean_text(v.get("sku"), 40) or f"{handle}-{idx + 1}",
            max_len=50,
        )
        variants.append(
            ScrapedVariant(
                variant_code=vcode,
                variant_name=vtitle,
                sku=vcode,
                price=vp,
                original_price=vorig,
                barcode=clean_text(v.get("barcode"), 50) or None,
                image_url=images[0],
            )
        )

    if min_price is None or not variants:
        return None

    vendor = clean_text(item.get("vendor"), 100) or site_key.upper()
    ptype = clean_text(item.get("product_type"), 100) or category_name
    cat_display = ptype if (2 <= len(ptype) <= 80 and ptype.lower() != "khác") else category_name
    cat_code_final = make_ascii_code(category_code[:12], cat_display, max_len=50) if cat_display != category_name else category_code

    unit_code = "PAIR" if industry_code == "IND-FOOTWEAR" and any(w in title.lower() for w in ("giày", "dép", "sandal", "boot")) else (
        infer_fnb_unit(title) if industry_code in ("IND-FNB", "IND-BEAUTY") else "PCS"
    )
    return ScrapedProduct(
        source_site=site_key,
        source_url=f"{base_url.rstrip('/')}/products/{handle}",
        source_id=str(item.get("id") or handle),
        industry_code=industry_code,
        category_code=cat_code_final,
        category_name=clean_text(cat_display, 100),
        brand_name=vendor,
        product_name=title,
        short_name=clean_text(title, 95),
        base_unit_code=unit_code,
        price=min_price,
        original_price=max_orig,
        description=clean_text(item.get("body_html") or item.get("content") or item.get("summary"), 1000) or f"{title} chính hãng từ {vendor}.",
        images=images,
        specs={"Thương hiệu": vendor, "Loại sản phẩm": ptype},
        variants=variants,
        rating=4.8,
        sold_count=60,
    )


def load_industry_cache(industry_code: str) -> dict[str, ScrapedProduct]:
    path = SCALE_DATA_DIR / f"{industry_code}.jsonl"
    cached: dict[str, ScrapedProduct] = {}
    if not path.exists():
        return cached
    for line in path.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if not line:
            continue
        try:
            p = ScrapedProduct.from_dict(json.loads(line))
            cached[p.source_url] = p
        except Exception:
            continue
    return cached


def append_industry_batch(industry_code: str, items: list[ScrapedProduct]) -> None:
    if not items:
        return
    SCALE_DATA_DIR.mkdir(parents=True, exist_ok=True)
    path = SCALE_DATA_DIR / f"{industry_code}.jsonl"
    with path.open("a", encoding="utf-8") as f:
        for prod in items:
            f.write(json.dumps(prod.to_dict(), ensure_ascii=False) + "\n")


async def crawl_haravan_store(
    client: PoliteHttpClient,
    base_url: str,
    site_key: str,
    industry_code: str,
    cat_code: str,
    cat_name: str,
    endpoint_path: str,
    results: dict[str, ScrapedProduct],
    target_count: int,
    max_pages: int = 160,
) -> int:
    added_total = 0
    # Quét theo từng lô 5 trang song song để siêu tốc (~250 SP/lô!)
    page = 1
    while page <= max_pages and len(results) < target_count:
        batch_pages = list(range(page, min(max_pages + 1, page + 5)))
        urls = [f"{base_url.rstrip('/')}{endpoint_path}?limit=50&page={p}" for p in batch_pages]
        resps = await asyncio.gather(*(client.get_json(u) for u in urls), return_exceptions=True)

        batch_new: list[ScrapedProduct] = []
        stop_store = False
        for r in resps:
            if not isinstance(r, dict):
                stop_store = True
                continue
            items = r.get("products") or []
            if not items:
                stop_store = True
                continue
            for it in items:
                prod = parse_haravan_collection_item(
                    it, base_url, site_key, industry_code, cat_code, cat_name
                )
                if prod and prod.source_url not in results:
                    results[prod.source_url] = prod
                    batch_new.append(prod)
                    added_total += 1
            if len(items) < 50:
                stop_store = True

        append_industry_batch(industry_code, batch_new)
        if stop_store:
            break
        page += 5
    return added_total


async def crawl_sitemap_extra(
    client: PoliteHttpClient,
    adapter_name: str,
    industry_code: str,
    results: dict[str, ScrapedProduct],
    target_count: int,
) -> int:
    adapter = DienMayChoLonAdapter() if adapter_name == "dienmaycholon" else DienMayXanhAdapter()
    need = max(0, target_count - len(results))
    if need <= 0:
        return 0
    targets = await adapter.discover_targets(client, max_products=int(need * 1.4))
    targets = [t for t in targets if t[1] == industry_code and t[0] not in results]
    added = 0
    for i in range(0, len(targets), 16):
        if len(results) >= target_count:
            break
        chunk = targets[i : i + 16]
        done = await asyncio.gather(
            *(adapter.fetch_product(client, u, ind, cc, cn) for (u, ind, cc, cn) in chunk),
            return_exceptions=True,
        )
        batch_new: list[ScrapedProduct] = []
        for item in done:
            if isinstance(item, ScrapedProduct) and item.source_url not in results:
                results[item.source_url] = item
                batch_new.append(item)
                added += 1
        append_industry_batch(industry_code, batch_new)
    return added


async def crawl_industry(
    industry_code: str,
    target_count: int,
    concurrency: int,
    resume: bool,
) -> int:
    cfg = INDUSTRY_SOURCES[industry_code]
    t0 = time.perf_counter()
    results: dict[str, ScrapedProduct] = load_industry_cache(industry_code) if resume else {}
    if not resume:
        p = SCALE_DATA_DIR / f"{industry_code}.jsonl"
        if p.exists():
            p.unlink()

    if len(results) >= target_count:
        print(f"[{industry_code}] Đã đủ {len(results)}/{target_count} SP từ cache.", flush=True)
        return len(results)

    print(
        f"[{industry_code}] Tiếp tục cào (hiện có: {len(results)}, mục tiêu: {target_count})...",
        flush=True,
    )

    async with PoliteHttpClient(
        concurrency=concurrency,
        delay_range=(0.04, 0.12),
        timeout=15.0,
        retries=2,
    ) as client:
        for base_url, site_key, cat_code, cat_name, endpoint_path in cfg["haravan_stores"]:
            if len(results) >= target_count:
                break
            added = await crawl_haravan_store(
                client,
                base_url,
                site_key,
                industry_code,
                cat_code,
                cat_name,
                endpoint_path,
                results,
                target_count,
            )
            print(
                f"  [{industry_code}] {site_key:16s}: +{added:4d} SP (tổng: {len(results)}/{target_count})",
                flush=True,
            )

        for adapter_name in cfg.get("extra_sitemap_adapters") or []:
            if len(results) >= target_count:
                break
            added = await crawl_sitemap_extra(
                client, adapter_name, industry_code, results, target_count
            )
            print(
                f"  [{industry_code}] sitemap {adapter_name}: +{added:4d} SP (tổng: {len(results)}/{target_count})",
                flush=True,
            )

    elapsed = time.perf_counter() - t0
    print(
        f"[{industry_code}] XONG: {len(results)} sản phẩm duy nhất trong {elapsed:.1f}s.",
        flush=True,
    )
    return len(results)


async def main_async(args: argparse.Namespace) -> int:
    if args.industries == "all":
        inds = list(INDUSTRY_SOURCES.keys())
    else:
        inds = [x.strip() for x in args.industries.split(",") if x.strip() in INDUSTRY_SOURCES]

    if not inds:
        print("Không có ngành hợp lệ.", file=sys.stderr)
        return 1

    # Chạy song song cả 8 ngành vì mỗi ngành đánh vào các domain độc lập nhau!
    counts = await asyncio.gather(
        *(
            crawl_industry(ind, args.target_per_industry, args.concurrency, not args.no_resume)
            for ind in inds
        )
    )
    summary = dict(zip(inds, counts))

    print("\n=== TỔNG KẾT CÀO DỮ LIỆU 8 NGÀNH NGHỀ ===", flush=True)
    for ind, cnt in summary.items():
        status = "ĐẠT" if cnt >= args.target_per_industry else f"CÒN THIẾU {args.target_per_industry - cnt}"
        print(f"  {ind:15s}: {cnt:6d} sản phẩm [{status}]", flush=True)
    print(f"  TỔNG CỘNG      : {sum(summary.values()):6d} sản phẩm", flush=True)
    return 0


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="ERP ELITE High-Throughput 8-Industry Real Product Crawler (>= 5,000/industry)"
    )
    parser.add_argument("--industries", default="all")
    parser.add_argument("--target-per-industry", type=int, default=5100)
    parser.add_argument("--concurrency", type=int, default=8)
    parser.add_argument("--no-resume", action="store_true")
    return parser.parse_args()


if __name__ == "__main__":
    raise SystemExit(asyncio.run(main_async(parse_args())))
