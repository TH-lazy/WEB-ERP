import { Link } from 'react-router-dom';
import { Award, Minus, Plus, ShieldCheck, ShoppingCart, Sparkles, Star, Wrench } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { INDUSTRY_CATALOG } from '../../../data/organizationsConfig';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { UNIT_LABELS_VI } from '../industryStorefrontConfig';

const FALLBACK_IMG =
  'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=480&auto=format&fit=crop&q=70';

function isTechnicalCategoryCode(raw) {
  const s = String(raw || '').trim();
  if (!s) return true;
  // Nhận diện mã danh mục nội bộ dạng M04CMR.TN.WC(S), M03.Case.Nguon.Tan, 02a1.XYZ...
  return /^M\d{2}/i.test(s) || /^\d{2}[a-z]\d\./i.test(s) || (s.includes('.') && !s.includes(' '));
}

function formatFriendlyCategoryLabel(rawCat, brandName, industryCode) {
  if (rawCat && !isTechnicalCategoryCode(rawCat)) return rawCat;
  if (brandName && !isTechnicalCategoryCode(brandName)) return brandName;
  return INDUSTRY_CATALOG[industryCode]?.shortName || 'Sản phẩm chính hãng';
}

function extractSpecHighlights(product, industryCode) {
  const specs = product.specs || {};
  const attrs = product.attrs || {};

  if (industryCode === 'IND-JEWELRY') {
    const out = [];
    if (attrs.purity) out.push(attrs.purity);
    else if (specs['Chất liệu']) out.push(String(specs['Chất liệu']).slice(0, 24));
    if (attrs.stone && attrs.stone !== 'Không đính đá') out.push(attrs.stone);
    else if (specs['Viên chủ']) out.push('Kiểm định GIA');
    return out.slice(0, 2);
  }

  if (industryCode === 'IND-PC') {
    const out = [];
    const cpu = attrs.cpu || specs['Dòng CPU'] || specs.CPU;
    const ram = attrs.ram || specs.RAM;
    const gpu = attrs.gpu || specs.VGA;
    if (cpu) out.push(String(cpu).slice(0, 18));
    if (ram) out.push(`RAM ${ram}`);
    if (gpu && gpu !== 'Tích hợp') out.push(String(gpu).slice(0, 16));
    return out.slice(0, 3);
  }

  if (industryCode === 'IND-MOBILE') {
    const out = [];
    const ram = attrs.ram || specs.RAM;
    const storage = attrs.storage || specs['Dung lượng lưu trữ'];
    const chip = specs.Chip || specs['Chip xử lý (CPU)'];
    if (ram) out.push(`RAM ${ram}`);
    if (storage) out.push(String(storage));
    if (chip && out.length < 3) out.push(String(chip).split(' ').slice(0, 3).join(' '));
    return out.slice(0, 3);
  }

  if (industryCode === 'IND-APPLIANCE') {
    const out = [];
    const power = attrs.power || specs['Công suất'] || specs['Dung tích'] || specs['Kích thước TV'];
    const tech = attrs.tech || specs['Loại TV'];
    if (power) out.push(String(power).slice(0, 18));
    if (tech) out.push(String(tech).slice(0, 18));
    return out.slice(0, 2);
  }

  if (industryCode === 'IND-FOOTWEAR') {
    const out = [];
    if (attrs.material) out.push(attrs.material);
    if (product.variants?.length > 1) out.push(`${product.variants.length} cỡ sẵn`);
    else if (attrs.size) out.push(`Cỡ ${attrs.size}`);
    return out.slice(0, 2);
  }

  if (industryCode === 'IND-BEAUTY') {
    const out = [];
    if (attrs.skinType) out.push(attrs.skinType);
    if (attrs.origin) out.push(`Xuất xứ ${attrs.origin}`);
    if (out.length === 0) out.push('Chuẩn FEFO');
    return out.slice(0, 2);
  }

  if (industryCode === 'IND-FASHION') {
    const out = [];
    if (product.categoryName) out.push(product.categoryName);
    out.push('Đổi size 30 ngày');
    return out.slice(0, 2);
  }

  return [];
}

function IndustryProductCard({ product, industryCode, onQuickAdd }) {
  const { cart, updateCartQty } = useTenantAuth();
  const code = industryCode || product.industryCode || 'IND-MOBILE';

  const variantId = product.defaultVariantId || product.variants?.[0]?.variantId || product.productId;
  const cartItem = cart.find((x) => x.variantRef === variantId);
  const inCartQty = cartItem?.qty || 0;

  const discountPct =
    product.originalPrice > product.minPrice
      ? Math.round(((product.originalPrice - product.minPrice) / product.originalPrice) * 100)
      : 0;

  const isJewelry = code === 'IND-JEWELRY';
  const isFnb = code === 'IND-FNB';
  const isMobile = code === 'IND-MOBILE';
  const isAppliance = code === 'IND-APPLIANCE';
  const isFashion = code === 'IND-FASHION';
  const isBeauty = code === 'IND-BEAUTY';
  const isComingSoon =
    String(product.storefrontVisibility || '').toUpperCase() === 'COMING_SOON' ||
    String(product.lifecycleStatus || '').toUpperCase() === 'INCOMING_HOLD';

  const specHighlights = extractSpecHighlights(product, code);
  const unitLabel = UNIT_LABELS_VI[product.baseUnitCode] || product.baseUnitCode || 'SP';
  const monthlyInstallment = isMobile && product.minPrice >= 3000000 ? Math.round(product.minPrice / 12) : 0;
  const swatches = Array.isArray(product.colors) && product.colors.length > 0
    ? product.colors
    : isFashion
      ? ['#18181b', '#f8fafc', '#1e3a5f']
      : [];

  return (
    <article className={`sf-product-card sf-card--${code.toLowerCase()}`}>
      <Link to={`/products/${product.productId}`} className="sf-product-stage">
        <img
          src={product.primaryImageUrl || FALLBACK_IMG}
          alt={product.productName}
          width="320"
          height="260"
          loading="lazy"
          onError={(e) => {
            if (e.currentTarget.src !== FALLBACK_IMG) e.currentTarget.src = FALLBACK_IMG;
          }}
        />
        {!isJewelry && discountPct > 0 && <span className="sf-discount-pill">-{discountPct}%</span>}
        {isJewelry && (
          <span
            className="sf-discount-pill"
            style={{
              background: 'rgba(17, 14, 10, 0.82)',
              color: '#e5c358',
              border: '1px solid rgba(212, 175, 55, 0.48)',
              letterSpacing: '0.06em',
              textTransform: 'uppercase',
              fontSize: '0.66rem',
            }}
          >
            {product.attrs?.purity || 'AU 750 · GIA'}
          </span>
        )}
        {isFnb && <span className="sf-unit-tag">{unitLabel}</span>}
        {isBeauty && (
          <span
            className="sf-unit-tag"
            style={{ background: 'rgba(15, 118, 110, 0.88)', fontSize: '0.65rem' }}
          >
            FEFO · HSD mới
          </span>
        )}
      </Link>

      <div className="sf-product-body">
        <div className="sf-product-meta">
          {formatFriendlyCategoryLabel(product.categoryName, product.brandName, code)}
        </div>

        <Link to={`/products/${product.productId}`}>
          <h3 className="sf-product-title">{product.productName}</h3>
        </Link>

        {/* Spec Pills chuyên biệt từng ngành */}
        {specHighlights.length > 0 && (
          <div className="sf-spec-pills">
            {specHighlights.map((sp) => (
              <span key={sp} className="sf-spec-pill">
                {sp}
              </span>
            ))}
          </div>
        )}

        {/* Color Swatches cho Thời trang */}
        {isFashion && swatches.length > 0 && (
          <div className="sf-swatch-row" aria-label="Màu sắc có sẵn">
            {swatches.map((hex) => (
              <span key={hex} className="sf-swatch-dot" style={{ background: hex }} />
            ))}
            <span className="text-muted" style={{ fontSize: '0.7rem', marginLeft: 2 }}>
              S · M · L · XL
            </span>
          </div>
        )}

        {/* Trả góp 0% cho Điện thoại */}
        {monthlyInstallment > 0 && (
          <div className="sf-installment-note">
            Trả góp 0%: ~{formatVnd(monthlyInstallment)}/tháng
          </div>
        )}

        {/* Ghi chú lắp đặt miễn phí cho Điện máy */}
        {isAppliance && (
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 4, fontSize: '0.72rem', color: 'var(--success)', fontWeight: 600 }}>
            <Wrench size={12} /> Miễn phí giao & lắp đặt 4h
          </div>
        )}

        {/* Chứng thực cho Vàng bạc */}
        {isJewelry && (
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 4, fontSize: '0.73rem', color: 'var(--text-muted)' }}>
            <Award size={13} style={{ color: 'var(--primary)' }} /> Chứng thư kiểm định & Thu đổi minh bạch
          </div>
        )}

        {/* Đánh giá & Lượt mua (ẩn kiểu đại trà ở Vàng bạc) */}
        {!isJewelry && !isFnb && (
          <div className="sf-product-rating">
            <Star size={12} fill="#f59e0b" color="#f59e0b" />
            <span>
              {product.rating || 4.8} · Đã bán {product.soldCount || 50}
            </span>
          </div>
        )}

        {/* Dòng thông tin FEFO gọn cho Tạp hóa */}
        {isFnb && (
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 4, fontSize: '0.7rem', color: 'var(--text-muted)' }}>
            <ShieldCheck size={12} className="text-success" />
            <span>{product.specs?.['Quy đổi UoM'] ? 'Có bán Lốc / Thùng' : `ĐVT: ${unitLabel} · HSD mới`}</span>
          </div>
        )}

        {/* Footer: Giá & Hành động chuyên ngành */}
        <div className="sf-product-foot">
          <div>
            <span className="sf-price-current">{formatVnd(product.minPrice)}</span>
            {product.originalPrice > product.minPrice && (
              <span className="sf-price-old">{formatVnd(product.originalPrice)}</span>
            )}
          </div>

          {isComingSoon ? (
            <span
              className="badge badge-warning"
              style={{ fontSize: '0.72rem', fontWeight: 700, padding: '0.32rem 0.6rem' }}
            >
              Sắp ra mắt
            </span>
          ) : isFnb ? (
            inCartQty > 0 ? (
              <div className="sf-inline-stepper" onClick={(e) => e.preventDefault()}>
                <button
                  type="button"
                  aria-label="Giảm số lượng"
                  onClick={() => updateCartQty(variantId, -1)}
                >
                  <Minus size={13} />
                </button>
                <span>{inCartQty}</span>
                <button
                  type="button"
                  aria-label="Tăng số lượng"
                  onClick={() => updateCartQty(variantId, 1)}
                >
                  <Plus size={13} />
                </button>
              </div>
            ) : (
              <button
                type="button"
                className="sf-fnb-add-btn"
                onClick={(e) => onQuickAdd(e, product)}
              >
                <Plus size={13} /> Chọn mua
              </button>
            )
          ) : isJewelry ? (
            <Link
              to={`/products/${product.productId}`}
              className="btn-outline btn-sm"
              style={{
                borderColor: 'var(--primary-border)',
                color: 'var(--primary)',
                fontSize: '0.76rem',
                padding: '0.32rem 0.65rem',
              }}
            >
              <Sparkles size={12} /> Chi tiết
            </Link>
          ) : (
            <button
              type="button"
              className="sf-quick-cart-btn"
              title="Thêm nhanh vào giỏ"
              onClick={(e) => onQuickAdd(e, product)}
            >
              <ShoppingCart size={16} />
            </button>
          )}
        </div>
      </div>
    </article>
  );
}

export default IndustryProductCard;
