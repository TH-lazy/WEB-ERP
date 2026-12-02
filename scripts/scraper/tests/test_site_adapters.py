from adapters.bachhoaxanh import BachHoaXanhAdapter, classify_bhx_url, infer_fnb_unit
from adapters.dienmaycholon import DienMayChoLonAdapter, classify_dmcl_sitemap
from adapters.dienmayxanh import DienMayXanhAdapter, classify_dmx_url
from adapters.tinhocngoisao import TinHocNgoiSaoAdapter


def test_tinhocngoisao_parse_haravan_js_divides_price_by_100_and_extracts_variants():
    adapter = TinHocNgoiSaoAdapter()
    payload = {
        "id": 1055001,
        "handle": "chuot-gaming-dareu-lm165d",
        "title": "Chuột Gaming Không Dây DAREU LM165D | 2400 DPI, Đen",
        "vendor": "DAREU",
        "type": "Chuột Gaming",
        "price": 21900000,
        "compare_at_price": 29900000,
        "description": "<p>DPI: 2400 DPI</p><p>Kết nối: 2.4G + Bluetooth</p>",
        "images": [
            "//product.hstatic.net/1000026716/product/dareu-1.jpg",
            "https://product.hstatic.net/1000026716/product/dareu-2.jpg",
        ],
        "variants": [
            {
                "id": 2001,
                "title": "Màu Đen",
                "sku": "DAREU-LM165D-BLK",
                "barcode": "8930001112223",
                "price": 21900000,
                "compare_at_price": 29900000,
            },
            {
                "id": 2002,
                "title": "Màu Trắng",
                "sku": "DAREU-LM165D-WHT",
                "price": 22900000,
                "compare_at_price": 29900000,
            },
        ],
    }
    product = adapter.parse_haravan_payload(
        payload,
        url="https://tinhocngoisao.com/products/chuot-gaming-dareu-lm165d",
        industry_code="IND-PC",
        category_code="CAT-SCR-GEAR",
        category_name="Gaming Gear & Phụ kiện PC",
    )
    assert product is not None
    assert product.price == 219000.0
    assert product.original_price == 299000.0
    assert product.brand_name == "DAREU"
    assert len(product.variants) == 2
    assert product.variants[0].price == 219000.0
    assert product.variants[1].price == 229000.0
    assert len(product.images) == 2
    assert product.images[0].startswith("https://")


def test_dienmaycholon_maps_sitemap_to_industry_and_parses_jsonld():
    assert classify_dmcl_sitemap("https://dienmaycholon.com/sitemap/sitemap_tivi.xml") == (
        "IND-APPLIANCE",
        "CAT-SCR-TV",
        "Tivi & Âm thanh",
    )
    assert classify_dmcl_sitemap("https://dienmaycholon.com/sitemap/sitemap_dien_thoai_di_dong.xml") == (
        "IND-MOBILE",
        "CAT-SCR-PHONE",
        "Điện thoại & Tablet",
    )
    adapter = DienMayChoLonAdapter()
    html = """
    <script type="application/ld+json">
    {"@type":"Product","name":"Tủ lạnh Samsung Inverter 382L","sku":"RT38CG6584",
     "brand":{"@type":"Brand","name":["Samsung"]},
     "image":["https://cdn.dienmaycholon.com/tl.jpg"],
     "additionalProperty":[{"name":"Dung tích","value":"382 lít"},{"name":"Công nghệ","value":"Digital Inverter"}],
     "offers":{"@type":"Offer","price":11490000}}
    </script>
    """
    prod = adapter.parse_detail_html(
        html,
        url="https://dienmaycholon.com/tu-lanh/samsung-382l",
        industry_code="IND-APPLIANCE",
        category_code="CAT-SCR-FRIDGE",
        category_name="Tủ lạnh & Tủ đông",
    )
    assert prod is not None
    assert prod.brand_name == "Samsung"
    assert prod.price == 11490000.0
    assert prod.specs["Dung tích"] == "382 lít"


def test_dienmayxanh_parses_specs_and_original_price():
    assert classify_dmx_url("https://www.dienmayxanh.com/may-lanh/daikin-15hp") == (
        "IND-APPLIANCE",
        "CAT-SCR-AC",
        "Máy lạnh & Điều hòa",
    )
    assert classify_dmx_url("https://www.dienmayxanh.com/laptop/asus-vivobook") == (
        "IND-PC",
        "CAT-SCR-LAPTOP",
        "Laptop & Máy tính xách tay",
    )
    adapter = DienMayXanhAdapter()
    html = """
    <html><body>
    <p class="box-price-old">14.590.000₫</p>
    <script type="application/ld+json">
    {"@type":"Product","name":"Máy lạnh Daikin Inverter 1.5 HP","sku":"FTKB35",
     "brand":{"@type":"Brand","name":"Daikin"},
     "image":["https://cdn.tgdd.vn/dmx-daikin.jpg"],
     "additionalProperty":[{"name":"Công suất làm lạnh","value":"1.5 HP"}],
     "offers":{"@type":"Offer","price":11990000}}
    </script>
    </body></html>
    """
    prod = adapter.parse_detail_html(
        html,
        url="https://www.dienmayxanh.com/may-lanh/daikin-15hp",
        industry_code="IND-APPLIANCE",
        category_code="CAT-SCR-AC",
        category_name="Máy lạnh & Điều hòa",
    )
    assert prod is not None
    assert prod.price == 11990000.0
    assert prod.original_price == 14590000.0
    assert prod.specs["Công suất làm lạnh"] == "1.5 HP"


def test_bachhoaxanh_classifies_beauty_vs_fnb_and_infers_unit_code():
    assert classify_bhx_url("https://www.bachhoaxanh.com/sua-rua-mat/cerave-236ml")[0] == "IND-BEAUTY"
    assert classify_bhx_url("https://www.bachhoaxanh.com/nuoc-ngot/coca-cola-lon-320ml")[0] == "IND-FNB"
    assert infer_fnb_unit("Nước ngọt Coca Cola lon 320ml") == "CAN"
    assert infer_fnb_unit("Sữa tươi Vinamilk hộp 180ml") == "BOX"
    assert infer_fnb_unit("Gạo ST25 túi 5kg") == "BAG"
    assert infer_fnb_unit("Kem chống nắng Sunplay tuýp 30g") == "TUBE"
    assert infer_fnb_unit("Thùng 24 lon bia Tiger") == "CARTON"

    adapter = BachHoaXanhAdapter()
    html = """
    <script type="application/ld+json">
    {"@type":"Product","name":"Thùng 24 lon nước ngọt Coca Cola 320ml",
     "brand":{"@type":"Brand","name":"Coca-Cola"},
     "image":["https://cdnv2.tgdd.vn/bhx-static/coca.jpg"],
     "description":"Nước ngọt có gas giải khát",
     "offers":{"@type":"Offer","price":215000}}
    </script>
    """
    prod = adapter.parse_detail_html(
        html,
        url="https://www.bachhoaxanh.com/nuoc-ngot/thung-24-lon-coca",
        industry_code="IND-FNB",
        category_code="CAT-SCR-DRINK",
        category_name="Bia & Nước giải khát",
    )
    assert prod is not None
    assert prod.base_unit_code == "CARTON"
    assert prod.price == 215000.0
    assert prod.brand_name == "Coca-Cola"
