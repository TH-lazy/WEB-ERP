from __future__ import annotations

from dataclasses import asdict, dataclass, field
from typing import Any


@dataclass
class ScrapedVariant:
    variant_code: str
    variant_name: str
    sku: str
    price: float
    original_price: float | None = None
    barcode: str | None = None
    image_url: str | None = None

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)

    @classmethod
    def from_dict(cls, data: dict[str, Any]) -> ScrapedVariant:
        return cls(
            variant_code=str(data["variant_code"]),
            variant_name=str(data["variant_name"]),
            sku=str(data["sku"]),
            price=float(data["price"]),
            original_price=(
                float(data["original_price"])
                if data.get("original_price") is not None
                else None
            ),
            barcode=data.get("barcode"),
            image_url=data.get("image_url"),
        )


@dataclass
class ScrapedProduct:
    source_site: str
    source_url: str
    source_id: str
    industry_code: str
    category_code: str
    category_name: str
    brand_name: str
    product_name: str
    short_name: str
    base_unit_code: str
    price: float
    original_price: float | None
    description: str
    images: list[str] = field(default_factory=list)
    specs: dict[str, str] = field(default_factory=dict)
    variants: list[ScrapedVariant] = field(default_factory=list)
    rating: float = 4.8
    sold_count: int = 50

    def to_dict(self) -> dict[str, Any]:
        d = asdict(self)
        return d

    @classmethod
    def from_dict(cls, data: dict[str, Any]) -> ScrapedProduct:
        return cls(
            source_site=str(data["source_site"]),
            source_url=str(data["source_url"]),
            source_id=str(data["source_id"]),
            industry_code=str(data["industry_code"]),
            category_code=str(data["category_code"]),
            category_name=str(data["category_name"]),
            brand_name=str(data.get("brand_name") or "Khác"),
            product_name=str(data["product_name"]),
            short_name=str(data["short_name"]),
            base_unit_code=str(data.get("base_unit_code") or "PCS"),
            price=float(data["price"]),
            original_price=(
                float(data["original_price"])
                if data.get("original_price") is not None
                else None
            ),
            description=str(data.get("description") or ""),
            images=[str(u) for u in data.get("images") or []],
            specs={str(k): str(v) for k, v in (data.get("specs") or {}).items()},
            variants=[
                ScrapedVariant.from_dict(v) for v in (data.get("variants") or [])
            ],
            rating=float(data.get("rating") or 4.8),
            sold_count=int(data.get("sold_count") or 50),
        )
