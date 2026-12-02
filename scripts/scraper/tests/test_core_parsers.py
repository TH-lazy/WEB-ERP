from adapters.base import (
    clean_text,
    make_ascii_code,
    parse_schema_org_product,
    parse_vnd_price,
)


def test_parse_jsonld_dmcl_brand_as_list_and_additional_property():
    html = """
    <html><head>
    <script type="application/ld+json">
    {
      "@context": "https://schema.org",
      "@type": "Product",
      "name": "Smart Tivi LG OLED 65 inch",
      "sku": "OLED65C6",
      "image": ["//cdn.dienmaycholon.com/img1.jpg", "https://cdn.dienmaycholon.com/img2.jpg"],
      "brand": {"@type": "Brand", "name": ["LG"]},
      "description": "<p>Tivi OLED <b>4K</b> siêu nét</p>",
      "aggregateRating": {"@type": "AggregateRating", "ratingValue": "4.9", "reviewCount": "120"},
      "additionalProperty": [
        {"@type": "PropertyValue", "name": "Kích thước màn hình", "value": "65 inch"},
        {"@type": "PropertyValue", "name": "Độ phân giải", "value": "4K Ultra HD"}
      ],
      "offers": {"@type": "Offer", "price": "32990000", "priceCurrency": "VND"}
    }
    </script>
    </head><body></body></html>
    """
    parsed = parse_schema_org_product(html, "https://dienmaycholon.com/tivi/lg-oled")
    assert parsed is not None
    assert parsed["name"] == "Smart Tivi LG OLED 65 inch"
    assert parsed["brand"] == "LG"
    assert parsed["price"] == 32990000.0
    assert parsed["images"] == [
        "https://cdn.dienmaycholon.com/img1.jpg",
        "https://cdn.dienmaycholon.com/img2.jpg",
    ]
    assert parsed["specs"]["Kích thước màn hình"] == "65 inch"
    assert parsed["specs"]["Độ phân giải"] == "4K Ultra HD"
    assert parsed["description"] == "Tivi OLED 4K siêu nét"
    assert parsed["rating"] == 4.9


def test_parse_jsonld_offers_list_and_aggregate_offer():
    html_list = """
    <script type="application/ld+json">
    {"@type":"Product","name":"Nước ngọt Coca","image":"https://cdn.bhx.vn/coca.jpg",
     "offers":[{"@type":"Offer","price":"12.500"},{"@type":"Offer","price":"10.500"}]}
    </script>
    """
    p1 = parse_schema_org_product(html_list, "https://www.bachhoaxanh.com/nuoc-ngot/coca")
    assert p1 is not None
    assert p1["price"] == 10500.0
    assert p1["original_price"] == 12500.0

    html_agg = """
    <script type="application/ld+json">
    {"@graph":[{"@type":"WebSite","name":"Shop"},{"@type":"Product","name":"Tủ lạnh Samsung",
     "image":{"@type":"ImageObject","url":"https://cdn.dmx.vn/tl.jpg"},
     "offers":{"@type":"AggregateOffer","lowPrice":14990000,"highPrice":18990000}}]}
    </script>
    """
    p2 = parse_schema_org_product(html_agg, "https://www.dienmayxanh.com/tu-lanh/ss")
    assert p2 is not None
    assert p2["price"] == 14990000.0
    assert p2["original_price"] == 18990000.0
    assert p2["images"] == ["https://cdn.dmx.vn/tl.jpg"]


def test_parse_jsonld_images_filters_over_500_chars_and_normalizes_protocol():
    too_long = "https://cdn.example.com/" + ("a" * 500) + ".jpg"
    html = f"""
    <script type="application/ld+json">
    {{"@type":"Product","name":"Test Img","image":["{too_long}","//cdn.example.com/ok.jpg","not-a-url"],
      "offers":{{"@type":"Offer","price":50000}}}}
    </script>
    """
    parsed = parse_schema_org_product(html, "https://example.com/p")
    assert parsed is not None
    assert parsed["images"] == ["https://cdn.example.com/ok.jpg"]


def test_clean_text_strips_html_nul_bytes_and_truncates():
    raw = "<div>Máy lạnh\x00  <b>Daikin</b>\r\n  1.5HP   Inverter &amp; tiết kiệm điện</div>"
    cleaned = clean_text(raw, max_len=32)
    assert "\x00" not in cleaned
    assert "<" not in cleaned
    assert len(cleaned) <= 32
    assert cleaned.startswith("Máy lạnh Daikin 1.5HP")


def test_make_ascii_code_strips_vietnamese_diacritics_and_caps_length():
    code = make_ascii_code("THNS", "Điện thoại Đồng hồ Đẹp nhất thế giới " * 5, max_len=50)
    assert code.startswith("THNS-")
    assert len(code) <= 50
    assert code.isascii()
    assert "D" in code


def test_parse_vnd_price():
    assert parse_vnd_price("15.990.000 đ") == 15990000.0
    assert parse_vnd_price("299,000") == 299000.0
    assert parse_vnd_price(149000) == 149000.0
    assert parse_vnd_price(0) is None
    assert parse_vnd_price("Liên hệ") is None
