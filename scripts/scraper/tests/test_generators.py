import json
import re
from pathlib import Path

from generators.sql_seed import (
    ORG_FRESHMART_ID,
    ORG_MEGAMALL_ID,
    ORG_TECHZONE_ID,
    generate_sql_seed,
    resolve_brand_guid,
    sql_nvarchar,
)
from generators.web_fallback import generate_web_fallback
from models import ScrapedProduct, ScrapedVariant


def _sample_products() -> list[ScrapedProduct]:
    return [
        ScrapedProduct(
            source_site="tinhocngoisao",
            source_url="https://tinhocngoisao.com/products/laptop-asus-rog-15",
            source_id="1001",
            industry_code="IND-PC",
            category_code="CAT-SCR-LAPTOP",
            category_name="Laptop & Máy tính xách tay",
            brand_name="Apple",
            product_name="MacBook Air M3 15.6' \"Chính hãng\"\r\nSiêu mỏng",
            short_name="MacBook Air M3",
            base_unit_code="PCS",
            price=27990000.0,
            original_price=31990000.0,
            description="Máy tính 'Apple' siêu nhẹ\nPin 18h\x00",
            images=[
                "https://cdn.example.com/mac1.jpg",
                "https://cdn.example.com/mac2.jpg",
            ],
            specs={"CPU": "Apple M3", "RAM": "16GB", "Màn hình": "15.6 inch Liquid Retina"},
            variants=[
                ScrapedVariant(
                    variant_code="THNS-MBA-M3-16G",
                    variant_name="16GB / 512GB Midnight",
                    sku="THNS-MBA-M3-16G",
                    price=27990000.0,
                    original_price=31990000.0,
                )
            ],
            rating=4.9,
            sold_count=120,
        ),
        ScrapedProduct(
            source_site="bachhoaxanh",
            source_url="https://www.bachhoaxanh.com/sua-rua-mat/loreal-100ml",
            source_id="2001",
            industry_code="IND-BEAUTY",
            category_code="CAT-SCR-SKINCARE",
            category_name="Chăm sóc cá nhân & Mỹ phẩm",
            brand_name="L'Oréal Paris",
            product_name="Sữa rửa mặt L'Oréal Paris 100ml",
            short_name="L'Oréal 100ml",
            base_unit_code="TUBE",
            price=125000.0,
            original_price=159000.0,
            description="Làm sạch sâu cho da dầu",
            images=["https://cdnv2.tgdd.vn/bhx/loreal.jpg"],
            specs={"Thương hiệu": "L'Oréal Paris", "Dung tích": "100ml"},
            variants=[
                ScrapedVariant(
                    variant_code="BHX-LOREAL-100",
                    variant_name="Tuýp 100ml",
                    sku="BHX-LOREAL-100",
                    price=125000.0,
                    original_price=159000.0,
                )
            ],
        ),
    ]


def test_sql_escaping_handles_single_quotes_newlines_and_vietnamese_unicode():
    escaped = sql_nvarchar("L'Oréal\r\nTiếng Việt\x00 'Pro'")
    assert escaped == "N'L''Oréal Tiếng Việt ''Pro'''"


def test_brand_alias_reuses_existing_megamall_guids_no_duplicates():
    # Apple trên ORG-MEGAMALL phải dùng lại đúng GUID gốc
    apple_id, apple_code = resolve_brand_guid(ORG_MEGAMALL_ID, "Apple")
    assert apple_id == "20000000-0000-0000-0000-000000000001"
    assert apple_code == "APPLE"

    # L'Oréal trên ORG-FRESHMART phải dùng lại đúng GUID gốc LOREAL-FM
    loreal_fm_id, loreal_fm_code = resolve_brand_guid(ORG_FRESHMART_ID, "L'Oréal Paris")
    assert loreal_fm_id == "20000000-0000-0000-0000-000000000032"
    assert loreal_fm_code == "LOREAL-FM"

    # Apple trên ORG-TECHZONE có GUID cô lập riêng khác ORG-MEGAMALL
    apple_tz_id, _ = resolve_brand_guid(ORG_TECHZONE_ID, "Apple")
    assert apple_tz_id != apple_id


def test_deterministic_uuids_match_between_catalog_inventory_and_web_fallback(tmp_path: Path):
    products = _sample_products()
    sql_path = tmp_path / "seed.sql"
    json_path = tmp_path / "fallback.json"

    stats = generate_sql_seed(products, sql_path)
    count = generate_web_fallback(products, json_path)

    sql_text = sql_path.read_text(encoding="utf-8")
    fallback_items = json.loads(json_path.read_text(encoding="utf-8"))

    assert stats["products"] == 4  # 2 trên MegaMall + 1 trên TechZone + 1 trên FreshMart
    assert count == 4
    assert len(fallback_items) == 4

    # Mọi productId và defaultVariantId trong fallback JSON đều phải có mặt trong SQL Seed
    for item in fallback_items:
        assert item["productId"] in sql_text
        assert item["defaultVariantId"] in sql_text
        assert item["variants"][0]["variantId"] == item["defaultVariantId"]


def test_sql_seed_creates_warehouse_locations_for_techzone_and_freshmart(tmp_path: Path):
    sql_path = tmp_path / "seed.sql"
    generate_sql_seed(_sample_products(), sql_path)
    sql_text = sql_path.read_text(encoding="utf-8")

    assert "MERGE inv.StorageLocations" in sql_text
    assert "71000000-0000-0000-0000-000000000004" in sql_text
    assert "71000000-0000-0000-0000-000000000005" in sql_text
    assert "MERGE inv.CatalogVariantSnapshots" in sql_text
    assert "MERGE inv.InventoryBalances" in sql_text
    assert "cat.fn_NormalizeVietnamese" in sql_text


def test_column_length_constraints_never_exceeded(tmp_path: Path):
    long_prod = ScrapedProduct(
        source_site="tinhocngoisao",
        source_url="https://tinhocngoisao.com/products/" + ("x" * 120),
        source_id="9999",
        industry_code="IND-PC",
        category_code="CAT-SCR-LAPTOP",
        category_name="Laptop " * 30,
        brand_name="SuperLongBrandName " * 10,
        product_name="Laptop Gaming Siêu Dài " * 20,
        short_name="Short " * 30,
        base_unit_code="PCS",
        price=15000000.0,
        original_price=None,
        description="Mô tả " * 500,
        images=["https://cdn.example.com/ok.jpg"],
        specs={"Thông số dài " * 15: "Giá trị dài " * 20},
        variants=[
            ScrapedVariant(
                variant_code="V" * 80,
                variant_name="Tên biến thể " * 30,
                sku="S" * 80,
                price=15000000.0,
            )
        ],
    )
    sql_path = tmp_path / "long.sql"
    generate_sql_seed([long_prod], sql_path)
    sql_text = sql_path.read_text(encoding="utf-8")
    # Không có NUL byte và mã ProductCode/SKU đều <= 50 ký tự
    assert "\x00" not in sql_text
    assert "L''Oréal" not in sql_text
    # Kiểm tra các chuỗi trong VALUES của ProductCode (đầu là THNS-)
    for m in re.findall(r"'(THNS-[A-Z0-9\-]+)'", sql_text):
        assert len(m) <= 50
