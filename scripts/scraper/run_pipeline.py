from __future__ import annotations

import argparse
import asyncio
import json
import sys
import time
from pathlib import Path

from adapters.bachhoaxanh import BachHoaXanhAdapter
from adapters.base import BaseSiteAdapter
from adapters.dienmaycholon import DienMayChoLonAdapter
from adapters.dienmayxanh import DienMayXanhAdapter
from adapters.tinhocngoisao import TinHocNgoiSaoAdapter
from generators.sql_seed import generate_sql_seed
from generators.web_fallback import generate_web_fallback
from http_client import PoliteHttpClient
from models import ScrapedProduct

SCRAPER_DIR = Path(__file__).resolve().parent
PROJECT_ROOT = SCRAPER_DIR.parent.parent
DATA_DIR = SCRAPER_DIR / "data"
DEFAULT_SQL_OUT = PROJECT_ROOT / "SQL" / "Table" / "Dữ liệu mẫu" / "02_Scraped_Catalog_Seed.sql"
DEFAULT_WEB_OUT = PROJECT_ROOT / "WEB" / "src" / "data" / "scrapedCatalogFallback.json"

ADAPTERS: dict[str, BaseSiteAdapter] = {
    "tinhocngoisao": TinHocNgoiSaoAdapter(),
    "dienmaycholon": DienMayChoLonAdapter(),
    "dienmayxanh": DienMayXanhAdapter(),
    "bachhoaxanh": BachHoaXanhAdapter(),
}


def load_cache(site_key: str) -> dict[str, ScrapedProduct]:
    path = DATA_DIR / f"{site_key}.jsonl"
    cached: dict[str, ScrapedProduct] = {}
    if not path.exists():
        return cached
    for line in path.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if not line:
            continue
        try:
            prod = ScrapedProduct.from_dict(json.loads(line))
            cached[prod.source_url] = prod
        except Exception:
            continue
    return cached


def append_cache(site_key: str, prod: ScrapedProduct) -> None:
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    path = DATA_DIR / f"{site_key}.jsonl"
    with path.open("a", encoding="utf-8") as f:
        f.write(json.dumps(prod.to_dict(), ensure_ascii=False) + "\n")


async def crawl_site(
    adapter: BaseSiteAdapter,
    max_products: int | None,
    concurrency: int,
    resume: bool,
) -> list[ScrapedProduct]:
    t0 = time.perf_counter()
    cached = load_cache(adapter.site_key) if resume else {}
    if not resume:
        cache_path = DATA_DIR / f"{adapter.site_key}.jsonl"
        if cache_path.exists():
            cache_path.unlink()

    print(
        f"[{adapter.site_key}] Bắt đầu khám phá danh mục/sitemap (đã cache: {len(cached)}, mục tiêu: {max_products or 'KHÔNG GIỚI HẠN'})...",
        flush=True,
    )

    async with PoliteHttpClient(concurrency=concurrency) as client:
        # Khám phá dư 35% URL để bù các sản phẩm hết hàng / không có giá
        discover_cap = int(max_products * 1.35) if max_products else None
        targets = await adapter.discover_targets(client, max_products=discover_cap)
        print(f"[{adapter.site_key}] Tìm thấy {len(targets)} URL ứng viên.", flush=True)

        results: dict[str, ScrapedProduct] = dict(cached)
        pending = [t for t in targets if t[0] not in results]

        fetched_new = 0
        failed = 0

        # Xử lý theo lô để ghi checkpoint liên tục và dừng ngay khi đủ mục tiêu
        batch_size = max(12, concurrency * 3)
        for i in range(0, len(pending), batch_size):
            if max_products and len(results) >= max_products:
                break
            chunk = pending[i : i + batch_size]
            tasks = [
                adapter.fetch_product(client, url, ind, cat_code, cat_name)
                for (url, ind, cat_code, cat_name) in chunk
            ]
            done_items = await asyncio.gather(*tasks, return_exceptions=True)
            for item in done_items:
                if isinstance(item, ScrapedProduct):
                    if item.source_url not in results:
                        results[item.source_url] = item
                        append_cache(adapter.site_key, item)
                        fetched_new += 1
                else:
                    failed += 1
            if (i // batch_size) % 3 == 0 or (max_products and len(results) >= max_products):
                print(
                    f"  [{adapter.site_key}] Tiến độ: {len(results)} SP hợp lệ (+{fetched_new} mới, bỏ qua/lỗi: {failed})",
                    flush=True,
                )

    elapsed = time.perf_counter() - t0
    final_list = list(results.values())
    if max_products:
        final_list = final_list[:max_products]
    print(
        f"[{adapter.site_key}] HOÀN TẤT: {len(final_list)} sản phẩm hợp lệ trong {elapsed:.1f}s.",
        flush=True,
    )
    return final_list


async def main_async(args: argparse.Namespace) -> int:
    if args.sites == "all":
        site_keys = list(ADAPTERS.keys())
    else:
        site_keys = [s.strip() for s in args.sites.split(",") if s.strip() in ADAPTERS]

    if not site_keys:
        print("Không có site hợp lệ nào được chọn.", file=sys.stderr)
        return 1

    max_per_site = None if args.unlimited or args.max_per_site <= 0 else args.max_per_site
    all_products: list[ScrapedProduct] = []

    if args.generate_only:
        for sk in site_keys:
            loaded = list(load_cache(sk).values())
            print(f"[{sk}] Đọc từ cache: {len(loaded)} sản phẩm.", flush=True)
            all_products.extend(loaded)
    else:
        # Chạy song song 4 site độc lập để tối ưu tổng thời gian mà vẫn giữ rate-limit lịch sự trên mỗi domain
        coros = [
            crawl_site(ADAPTERS[sk], max_per_site, args.concurrency, not args.no_resume)
            for sk in site_keys
        ]
        per_site_lists = await asyncio.gather(*coros)
        for lst in per_site_lists:
            all_products.extend(lst)

    if not all_products:
        print("Không thu thập được sản phẩm nào.", file=sys.stderr)
        return 2

    sql_out = Path(args.sql_out)
    web_out = Path(args.web_out)

    print(f"\n>>> Đang sinh SQL Seed cho {len(all_products)} sản phẩm nguồn -> {sql_out}", flush=True)
    stats = generate_sql_seed(all_products, sql_out)
    print(f">>> Thống kê SQL Seed: {json.dumps(stats, ensure_ascii=False)}", flush=True)

    fb_count = generate_web_fallback(all_products, web_out)
    print(f">>> Đã sinh WEB fallback ({fb_count} SP tiêu biểu) -> {web_out}", flush=True)
    return 0


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="ERP ELITE Multi-Site Product Scraper & SQL/WEB Seed Generator"
    )
    parser.add_argument(
        "--sites",
        default="all",
        help="Danh sách site: all hoặc tinhocngoisao,dienmaycholon,dienmayxanh,bachhoaxanh",
    )
    parser.add_argument(
        "--max-per-site",
        type=int,
        default=250,
        help="Số sản phẩm tối đa mỗi site (0 = không giới hạn)",
    )
    parser.add_argument(
        "--unlimited",
        action="store_true",
        help="Cào vét toàn bộ sản phẩm không giới hạn số lượng",
    )
    parser.add_argument(
        "--concurrency",
        type=int,
        default=6,
        help="Số request song song mỗi website (mặc định 6)",
    )
    parser.add_argument(
        "--no-resume",
        action="store_true",
        help="Bỏ qua cache JSONL cũ và cào mới từ đầu",
    )
    parser.add_argument(
        "--generate-only",
        action="store_true",
        help="Chỉ sinh lại SQL Seed & WEB fallback từ cache JSONL đã có",
    )
    parser.add_argument("--sql-out", default=str(DEFAULT_SQL_OUT))
    parser.add_argument("--web-out", default=str(DEFAULT_WEB_OUT))
    return parser.parse_args()


if __name__ == "__main__":
    raise SystemExit(asyncio.run(main_async(parse_args())))
