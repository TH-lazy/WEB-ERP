from pathlib import Path

from bulk_import_sql import STORE_BY_INDUSTRY, export_web_fallback_8stores, normalize_search_vi
from crawl_scale_8ind import (
    INDUSTRY_SOURCES,
    parse_haravan_collection_item,
    parse_tiki_listing_item,
    upgrade_tiki_image,
)


def test_all_8_industries_configured_and_mapped_to_unique_stores():
    expected = {
        "IND-MOBILE",
        "IND-PC",
        "IND-APPLIANCE",
        "IND-FASHION",
        "IND-FOOTWEAR",
        "IND-JEWELRY",
        "IND-BEAUTY",
        "IND-FNB",
    }
    assert set(INDUSTRY_SOURCES.keys()) == expected
    assert set(STORE_BY_INDUSTRY.keys()) == expected
    org_ids = {v[0] for v in STORE_BY_INDUSTRY.values()}
    assert len(org_ids) == 8


def test_parse_tiki_listing_item_upgrades_image_and_extracts_fields():
    raw = {
        "id": 278628866,
        "sku": "4565094224899",
        "name": "Apple iPhone 17 Pro Max 256GB",
        "brand_name": "Apple",
        "price": 32500000,
        "original_price": 35990000,
        "discount_rate": 10,
        "rating_average": 4.9,
        "quantity_sold": {"value": 6369},
        "thumbnail_url": "https://salt.tikicdn.com/cache/280x280/ts/product/85/50/d4/test.jpg",
        "url_path": "apple-iphone-17-pro-max-p278628866.html?spid=278630782",
    }
    prod = parse_tiki_listing_item(raw, "IND-MOBILE", "CAT-MOB-PHONE", "Điện thoại Smartphone")
    assert prod is not None
    assert prod.price == 32500000.0
    assert prod.original_price == 35990000.0
    assert prod.brand_name == "Apple"
    assert prod.sold_count == 6369
    assert prod.images[0] == "https://salt.tikicdn.com/cache/750x750/ts/product/85/50/d4/test.jpg"
    assert prod.source_url == "https://tiki.vn/apple-iphone-17-pro-max-p278628866.html"


def test_parse_haravan_collection_item_handles_variants_and_unit_inference():
    raw = {
        "id": 1001,
        "handle": "giay-sneaker-bitis-hunter",
        "title": "Giày Sneaker Biti's Hunter X",
        "vendor": "Biti's",
        "product_type": "Giày thể thao",
        "body_html": "<p>Đế LiteFlex siêu nhẹ</p>",
        "images": [{"src": "//product.hstatic.net/bitis/1.jpg"}],
        "variants": [
            {"id": 1, "title": "Size 41", "sku": "BT-41", "price": "899000", "compare_at_price": "1099000"},
            {"id": 2, "title": "Size 42", "sku": "BT-42", "price": "899000", "compare_at_price": "1099000"},
        ],
    }
    prod = parse_haravan_collection_item(
        raw, "https://bitis.com.vn", "bitis", "IND-FOOTWEAR", "CAT-FOOT-BITIS", "Giày Sneaker"
    )
    assert prod is not None
    assert prod.base_unit_code == "PAIR"
    assert prod.price == 899000.0
    assert prod.original_price == 1099000.0
    assert len(prod.variants) == 2
    assert prod.images[0].startswith("https://")


def test_normalize_search_vi_and_fallback_export(tmp_path: Path):
    assert normalize_search_vi("Điện thoại Đẹp 256GB") == "dien thoai dep 256gb"
    assert upgrade_tiki_image("https://salt.tikicdn.com/cache/280x280/a.jpg") == "https://salt.tikicdn.com/cache/750x750/a.jpg"

    prod = parse_tiki_listing_item(
        {
            "id": 999,
            "name": "Nhẫn Kim Cương Vàng 18K",
            "brand_name": "PNJ",
            "price": 18500000,
            "original_price": 21000000,
            "thumbnail_url": "https://salt.tikicdn.com/cache/280x280/ts/product/ring.jpg",
            "url_path": "nhan-kim-cuong-p999.html",
        },
        "IND-JEWELRY",
        "CAT-JEW-RING",
        "Nhẫn vàng",
    )
    assert prod is not None
    out = tmp_path / "fb.json"
    n = export_web_fallback_8stores({"IND-JEWELRY": [prod]}, out, per_store=5)
    assert n == 1
    assert "70000000-0000-0000-0000-000000000006" in out.read_text(encoding="utf-8")
