import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import {
  Award,
  Calendar,
  CheckCircle,
  ChevronRight,
  Cpu,
  CreditCard,
  MapPin,
  MessageSquare,
  Minus,
  Package,
  Plus,
  Ruler,
  Shield,
  ShoppingCart,
  Sparkles,
  Star,
  Wrench,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { catalogService } from '../../../services/catalogService';
import { INDUSTRY_CATALOG, ORG_CATALOG_SEED } from '../../../data/organizationsConfig';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { UNIT_LABELS_VI, getIndustryStorefrontConfig } from '../industryStorefrontConfig';
import '../StorefrontShop.css';

const FALLBACK_IMG =
  'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=560&auto=format&fit=crop&q=75';

function mapApiDetailToProduct(detail, activeOrg, seedMatch) {
  const p = detail?.product;
  if (!p) return null;
  const rawVariants = Array.isArray(detail.variants) ? detail.variants : [];
  const rawImages = Array.isArray(detail.images) ? detail.images : [];
  const rawAttrs = Array.isArray(detail.attributes) ? detail.attributes : [];

  const images = rawImages.map((img) => img.imageUrl || img.ImageUrl).filter(Boolean);
  if (images.length === 0 && seedMatch?.primaryImageUrl) images.push(seedMatch.primaryImageUrl);
  if (images.length === 0) images.push(FALLBACK_IMG);

  const specs = {};
  rawAttrs.forEach((a) => {
    const k = a.attributeName || a.AttributeName;
    const v = a.attributeValue || a.AttributeValue;
    if (k && v) specs[k] = v;
  });

  const variants =
    rawVariants.length > 0
      ? rawVariants.map((v) => ({
          variantId: v.productVariantId || v.ProductVariantId,
          sku: v.sku || v.SKU || v.variantCode || v.VariantCode,
          name: v.variantName || v.VariantName,
          price: Number(v.currentPrice ?? v.CurrentPrice ?? 0),
          originalPrice: Number(v.originalPrice ?? v.OriginalPrice ?? 0),
          stock: 32,
        }))
      : seedMatch?.variants || [
          {
            variantId: p.productId || p.ProductId,
            sku: p.sku || p.SKU || p.productCode || p.ProductCode,
            name: p.productName || p.ProductName,
            price: seedMatch?.minPrice || 0,
            originalPrice: seedMatch?.originalPrice || 0,
            stock: 25,
          },
        ];

  const minPrice = variants.reduce((m, v) => (v.price > 0 && (m === 0 || v.price < m) ? v.price : m), 0);
  const origPrice = variants.reduce((m, v) => Math.max(m, Number(v.originalPrice || 0)), 0);

  return {
    productId: p.productId || p.ProductId,
    organizationId: p.organizationId || p.OrganizationId || activeOrg.organizationId,
    industryCode:
      p.industryCode || p.IndustryCode || seedMatch?.industryCode || activeOrg.primaryIndustryCode || 'IND-PC',
    categoryName: p.categoryName || p.CategoryName || seedMatch?.categoryName || '',
    productCode: p.productCode || p.ProductCode,
    productName: p.productName || p.ProductName,
    sku: p.sku || p.SKU || variants[0]?.sku,
    brandName: p.brandName || p.BrandName || seedMatch?.brandName || '',
    baseUnitCode: p.baseUnitCode || p.BaseUnitCode || seedMatch?.baseUnitCode || 'PCS',
    minPrice,
    originalPrice: origPrice > minPrice ? origPrice : seedMatch?.originalPrice || 0,
    rating: seedMatch?.rating ?? 4.8,
    soldCount: seedMatch?.soldCount ?? 68,
    warehouseRef: seedMatch?.warehouseRef || activeOrg.showrooms?.[0]?.code || 'HCM-MAIN',
    taxRate: seedMatch?.taxRate ?? ((p.industryCode || '') === 'IND-FNB' ? 8 : 10),
    description: p.description || p.Description || seedMatch?.description || '',
    attrs: seedMatch?.attrs || {},
    specs: Object.keys(specs).length > 0 ? specs : seedMatch?.specs || {},
    images,
    primaryImageUrl: images[0],
    variants,
  };
}

function ProductDetailPage() {
  const { productId } = useParams();
  const navigate = useNavigate();
  const { activeOrg, addToCart } = useTenantAuth();

  const fallbackProduct = useMemo(
    () =>
      ORG_CATALOG_SEED.find((p) => p.productId === productId) ||
      ORG_CATALOG_SEED.find((p) => p.organizationId === activeOrg.organizationId) ||
      ORG_CATALOG_SEED[0],
    [productId, activeOrg.organizationId]
  );

  const [liveState, setLiveState] = useState({ productId: null, data: null });
  const [selection, setSelection] = useState({ productId: null, variantIdx: 0, imageIdx: 0 });
  const [qty, setQty] = useState(1);
  const [activeTab, setActiveTab] = useState('specs');
  const [questionText, setQuestionText] = useState('');
  const [qaList, setQaList] = useState([
    {
      user: 'Anh Khoa (Q.1)',
      q: 'Sản phẩm có hỗ trợ xuất hóa đơn VAT và bảo hành chính hãng không?',
      a: `Có ạ! ${activeOrg.organizationCode} xuất hóa đơn điện tử chuẩn NĐ 123/TT 78 và bảo hành điện tử đầy đủ.`,
    },
    {
      user: 'Chị Linh (Q.7)',
      q: 'Mình muốn đặt online rồi ghé showroom lấy trong ngày được không?',
      a: 'Hoàn toàn được ạ, bạn chỉ cần chọn "Nhận tại Showroom (Click & Collect)" ở bước Thanh toán.',
    },
  ]);
  const [addedMsg, setAddedMsg] = useState('');

  // Trạng thái chuyên biệt theo ngành
  const [fnbPackMode, setFnbPackMode] = useState('SINGLE'); // SINGLE (x1) | PACK6 (x6) | CARTON24 (x24)
  const [ringSize, setRingSize] = useState('12');
  const [vipBookingOpen, setVipBookingOpen] = useState(false);
  const [vipDate, setVipDate] = useState('Ngày mai · 10:00');
  const [vipBookedMsg, setVipBookedMsg] = useState('');
  const [installSlot, setInstallSlot] = useState('Sáng (08:30 – 11:30)');
  const [showSizeGuide, setShowSizeGuide] = useState(false);
  const [installmentTerm, setInstallmentTerm] = useState(12);

  useEffect(() => {
    let active = true;
    if (!productId) return undefined;
    (async () => {
      try {
        const detail = await catalogService.getProductById(productId);
        if (!active) return;
        const seedMatch = ORG_CATALOG_SEED.find((p) => p.productId === productId);
        const mapped = mapApiDetailToProduct(detail, activeOrg, seedMatch);
        if (mapped) setLiveState({ productId, data: mapped });
      } catch {
        // Fallback mượt về dữ liệu local khi API chưa bật
      }
    })();
    return () => {
      active = false;
    };
  }, [productId, activeOrg]);

  const selectedVariantIdx = selection.productId === productId ? selection.variantIdx : 0;
  const selectedImageIdx = selection.productId === productId ? selection.imageIdx : 0;
  const setSelectedVariantIdx = (idx) =>
    setSelection((prev) => ({
      productId,
      variantIdx: idx,
      imageIdx: prev.productId === productId ? prev.imageIdx : 0,
    }));
  const setSelectedImageIdx = (idx) =>
    setSelection((prev) => ({
      productId,
      variantIdx: prev.productId === productId ? prev.variantIdx : 0,
      imageIdx: idx,
    }));

  const product = (liveState.productId === productId ? liveState.data : null) || fallbackProduct;
  const industryCode = product.industryCode || activeOrg.primaryIndustryCode || 'IND-MOBILE';
  const industryInfo = INDUSTRY_CATALOG[industryCode];
  const industryCfg = getIndustryStorefrontConfig(industryCode);
  const unitLabel = UNIT_LABELS_VI[product.baseUnitCode] || product.baseUnitCode || 'SP';

  const galleryImages = useMemo(() => {
    return Array.isArray(product.images) && product.images.length > 0
      ? product.images
      : [product.primaryImageUrl || FALLBACK_IMG];
  }, [product]);

  const activeImage = galleryImages[selectedImageIdx] || galleryImages[0] || FALLBACK_IMG;
  const variants = product.variants || [
    {
      variantId: product.defaultVariantId || product.productId,
      sku: product.sku,
      name: product.productName,
      price: product.minPrice,
      stock: 20,
    },
  ];
  const selectedVariant = variants[selectedVariantIdx] || variants[0];

  // Tính quy đổi gói cho ngành Tạp hóa (IND-FNB)
  const fnbPackMultiplier = industryCode === 'IND-FNB'
    ? fnbPackMode === 'CARTON24'
      ? 24
      : fnbPackMode === 'PACK6'
        ? 6
        : 1
    : 1;
  const fnbDiscountRate = fnbPackMode === 'CARTON24' ? 0.92 : fnbPackMode === 'PACK6' ? 0.97 : 1;
  const effectiveUnitPrice = Math.round(selectedVariant.price * fnbPackMultiplier * fnbDiscountRate);
  const displayOriginalPrice = Math.max(Number(selectedVariant.originalPrice || 0), Number(product.originalPrice || 0));
  const discountPct =
    displayOriginalPrice > selectedVariant.price
      ? Math.round(((displayOriginalPrice - selectedVariant.price) / displayOriginalPrice) * 100)
      : 0;

  const handleAdd = (buyNow = false) => {
    const packSuffix =
      industryCode === 'IND-FNB' && fnbPackMode !== 'SINGLE'
        ? fnbPackMode === 'CARTON24'
          ? ' [Thùng 24]'
          : ' [Lốc 6]'
        : industryCode === 'IND-JEWELRY'
          ? ` [Ni ${ringSize}]`
          : '';
    addToCart({
      productRef: product.productId,
      variantRef:
        fnbPackMode === 'SINGLE'
          ? selectedVariant.variantId
          : `${selectedVariant.variantId}-${fnbPackMode}`,
      skuCode: selectedVariant.sku,
      name:
        (variants.length > 1 ? `${product.productName} (${selectedVariant.name})` : product.productName) +
        packSuffix,
      unitCode:
        fnbPackMode === 'CARTON24' ? 'CARTON' : fnbPackMode === 'PACK6' ? 'PACK' : product.baseUnitCode,
      warehouseRef: product.warehouseRef,
      taxRate: product.taxRate,
      price: effectiveUnitPrice,
      image: activeImage,
      qty,
    });
    if (buyNow) {
      navigate('/cart');
      return;
    }
    setAddedMsg(`Đã thêm "${product.productName}"${packSuffix} vào giỏ hàng!`);
    setTimeout(() => setAddedMsg(''), 2200);
  };

  const handleAsk = (e) => {
    e.preventDefault();
    if (!questionText.trim()) return;
    setQaList((prev) => [
      {
        user: 'Bạn',
        q: questionText.trim(),
        a: 'Cảm ơn câu hỏi của bạn — chuyên viên ngành hàng sẽ phản hồi trong ít phút.',
      },
      ...prev,
    ]);
    setQuestionText('');
  };

  const specEntries = Object.entries(product.specs || {});
  const isJewelry = industryCode === 'IND-JEWELRY';
  const isFnb = industryCode === 'IND-FNB';
  const isMobile = industryCode === 'IND-MOBILE';
  const isPc = industryCode === 'IND-PC';
  const isAppliance = industryCode === 'IND-APPLIANCE';
  const isFashion = industryCode === 'IND-FASHION';
  const isFootwear = industryCode === 'IND-FOOTWEAR';
  const isBeauty = industryCode === 'IND-BEAUTY';

  return (
    <div className="sf-page" style={{ gap: '1.25rem' }}>
      {/* Breadcrumb */}
      <nav style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', fontSize: '0.84rem', flexWrap: 'wrap' }}>
        <Link to="/" className="text-muted">Trang chủ</Link>
        <ChevronRight size={14} className="text-muted" />
        <Link to="/products" className="text-muted">Sản phẩm</Link>
        {product.categoryName && (
          <>
            <ChevronRight size={14} className="text-muted" />
            <Link to={`/products?category=${encodeURIComponent(product.categoryName)}`} className="text-muted">
              {product.categoryName}
            </Link>
          </>
        )}
        <ChevronRight size={14} className="text-muted" />
        <strong className="text-main">{product.productName}</strong>
      </nav>

      <div className="sf-detail-grid">
        {/* Left Gallery */}
        <div className="sf-gallery-card">
          <div className="sf-gallery-main" style={isJewelry ? { background: 'var(--product-stage-bg)', padding: '0.5rem' } : undefined}>
            <img
              src={activeImage}
              alt={product.productName}
              style={isJewelry || isFashion ? { objectFit: 'cover', borderRadius: 'var(--radius-sm)' } : undefined}
              onError={(e) => {
                if (e.currentTarget.src !== FALLBACK_IMG) e.currentTarget.src = FALLBACK_IMG;
              }}
            />
          </div>
          {galleryImages.length > 1 && (
            <div className="sf-thumbs">
              {galleryImages.map((imgUrl, idx) => (
                <button
                  key={`${imgUrl}-${idx}`}
                  type="button"
                  className={`sf-thumb-btn ${idx === selectedImageIdx ? 'active' : ''}`}
                  onClick={() => setSelectedImageIdx(idx)}
                >
                  <img
                    src={imgUrl}
                    alt={`${product.productName} ${idx + 1}`}
                    onError={(e) => {
                      if (e.currentTarget.src !== FALLBACK_IMG) e.currentTarget.src = FALLBACK_IMG;
                    }}
                  />
                </button>
              ))}
            </div>
          )}
          <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.85rem', flexWrap: 'wrap' }}>
            {industryInfo && <span className="badge badge-primary">{industryInfo.shortName}</span>}
            {product.categoryName && <span className="badge badge-neutral">{product.categoryName}</span>}
            {isJewelry && <span className="badge badge-warning">Kiểm định GIA & Tuổi vàng chuẩn</span>}
            {(isFnb || isBeauty) && <span className="badge badge-success">Quản lý Lô & HSD chuẩn FEFO</span>}
          </div>
        </div>

        {/* Right Industry-Specialized Buy Box */}
        <div className="sf-buybox">
          <div>
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap', marginBottom: '0.35rem' }}>
              {product.brandName && <span className="badge badge-info">{product.brandName}</span>}
              <span className="text-muted" style={{ fontSize: '0.8rem' }}>
                SKU: <code>{selectedVariant.sku}</code>
              </span>
            </div>
            <h1 className="sf-display-title" style={{ fontSize: isJewelry || isFashion ? '1.85rem' : '1.5rem', lineHeight: 1.25 }}>
              {product.productName}
            </h1>
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', fontSize: '0.86rem', marginTop: '0.45rem', flexWrap: 'wrap' }}>
              <span style={{ color: '#d97706', display: 'inline-flex', alignItems: 'center', gap: 4, fontWeight: 700 }}>
                <Star size={15} fill="#f59e0b" color="#f59e0b" /> {product.rating}
              </span>
              {!isJewelry && <span className="text-muted">Đã bán {product.soldCount}</span>}
              <span className="badge badge-success">
                Sẵn {selectedVariant.stock} {unitLabel}
              </span>
            </div>
          </div>

          <div className="sf-price-banner">
            <span className="sf-price-big">{formatVnd(effectiveUnitPrice)}</span>
            {fnbPackMode === 'SINGLE' && displayOriginalPrice > selectedVariant.price && (
              <>
                <span className="text-muted" style={{ textDecoration: 'line-through', fontSize: '0.95rem' }}>
                  {formatVnd(displayOriginalPrice)}
                </span>
                <span className="badge badge-error">Tiết kiệm {discountPct}%</span>
              </>
            )}
            {isFnb && fnbPackMode !== 'SINGLE' && (
              <span className="badge badge-success">
                Đơn giá chỉ {formatVnd(Math.round(effectiveUnitPrice / fnbPackMultiplier))}/{unitLabel}
              </span>
            )}
          </div>

          {/* ==============================================================
              MODULE NGHIỆP VỤ CHUYÊN BIỆT TỪNG NGÀNH TRONG BUYBOX
             ============================================================== */}

          {/* 1. VÀNG BẠC ĐÁ QUÝ: Chứng thực GIA + Chọn Ni nhẫn + Đặt lịch VIP */}
          {isJewelry && (
            <div className="sf-industry-module">
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.5rem' }}>
                <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.86rem', color: 'var(--primary)' }}>
                  <Award size={16} /> Chứng thực Chế tác & Ni tay / Kích cỡ
                </strong>
                <span className="text-muted" style={{ fontSize: '0.76rem' }}>
                  {product.attrs?.purity || 'Vàng 18K / 24K'} · {product.attrs?.stone || 'Chuẩn GIA'}
                </span>
              </div>
              <div className="sf-size-matrix">
                {['8', '9', '10', '11', '12', '13', '14', '15', '16'].map((sz) => (
                  <button
                    key={sz}
                    type="button"
                    className={`sf-size-cell ${ringSize === sz ? 'active' : ''}`}
                    onClick={() => setRingSize(sz)}
                  >
                    {sz}
                  </button>
                ))}
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
                <small className="text-secondary">
                  Miễn phí chỉnh size & khắc tên laser · Thu đổi minh bạch theo giá niêm yết.
                </small>
                <button
                  type="button"
                  className="btn-text"
                  style={{ fontSize: '0.78rem', padding: 0 }}
                  onClick={() => setVipBookingOpen((v) => !v)}
                >
                  <Calendar size={13} /> Đặt lịch xem phòng VIP
                </button>
              </div>
              {vipBookingOpen && (
                <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', paddingTop: '0.45rem', borderTop: '1px solid var(--border-subtle)' }}>
                  <select className="filter-select" value={vipDate} onChange={(e) => setVipDate(e.target.value)} style={{ flex: 1 }}>
                    <option>Hôm nay · 15:00 (Flagship Q.1)</option>
                    <option>Ngày mai · 10:00 (Flagship Q.1)</option>
                    <option>Ngày mai · 16:30 (Flagship Q.1)</option>
                  </select>
                  <button
                    type="button"
                    className="btn-primary btn-sm"
                    onClick={() => setVipBookedMsg(`Đã giữ lịch soi mã GIA & trải nghiệm riêng lúc "${vipDate}". Chuyên viên sẽ gọi xác nhận.`)}
                  >
                    Xác nhận lịch hẹn
                  </button>
                </div>
              )}
              {vipBookedMsg && <small className="text-success">{vipBookedMsg}</small>}
            </div>
          )}

          {/* 2. TẠP HÓA / F&B: Quy đổi ĐVT Lẻ / Lốc / Thùng tiết kiệm */}
          {isFnb && (
            <div className="sf-industry-module">
              <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.86rem' }}>
                <Package size={16} className="text-primary" /> Chọn quy cách mua (Tự động quy đổi tồn kho ĐVT)
              </strong>
              <div className="sf-variant-grid">
                {[
                  { id: 'SINGLE', label: `Mua lẻ (1 ${unitLabel})`, price: selectedVariant.price, note: 'Giá niêm yết' },
                  { id: 'PACK6', label: `Lốc 6 ${unitLabel}`, price: Math.round(selectedVariant.price * 6 * 0.97), note: 'Tiết kiệm 3%' },
                  { id: 'CARTON24', label: `Thùng 24 ${unitLabel}`, price: Math.round(selectedVariant.price * 24 * 0.92), note: 'Giá sỉ -8%' },
                ].map((opt) => (
                  <button
                    key={opt.id}
                    type="button"
                    className={`sf-variant-chip ${fnbPackMode === opt.id ? 'active' : ''}`}
                    onClick={() => setFnbPackMode(opt.id)}
                  >
                    <div>{opt.label}</div>
                    <small className="tabular">
                      {formatVnd(opt.price)} · {opt.note}
                    </small>
                  </button>
                ))}
              </div>
            </div>
          )}

          {/* 3. ĐIỆN THOẠI: Bảng tính Trả góp 0% */}
          {isMobile && selectedVariant.price >= 3000000 && (
            <div className="sf-industry-module">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
                <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.85rem' }}>
                  <CreditCard size={15} className="text-primary" /> Ước tính Trả góp 0% lãi suất
                </strong>
                <div style={{ display: 'flex', gap: '0.35rem' }}>
                  {[3, 6, 12].map((m) => (
                    <button
                      key={m}
                      type="button"
                      className={`sf-quick-chip ${installmentTerm === m ? 'active' : ''}`}
                      style={{ padding: '0.2rem 0.55rem', fontSize: '0.74rem' }}
                      onClick={() => setInstallmentTerm(m)}
                    >
                      {m} tháng
                    </button>
                  ))}
                </div>
              </div>
              <div className="tabular" style={{ fontSize: '0.88rem', color: 'var(--text-secondary)' }}>
                Chỉ từ <strong className="text-primary">{formatVnd(Math.round(selectedVariant.price / installmentTerm))}/tháng</strong> · Bảo hành IMEI điện tử 24 tháng · Hỗ trợ thu cũ đổi mới.
              </div>
            </div>
          )}

          {/* 4. PC / WORKSTATION: Khối thông số nhanh Mono */}
          {isPc && specEntries.length > 0 && (
            <div className="sf-industry-module">
              <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.84rem' }}>
                <Cpu size={15} className="text-primary" /> Tóm tắt Phần cứng (Serial chính hãng)
              </strong>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, minmax(0, 1fr))', gap: '0.45rem', fontFamily: 'var(--font-mono)', fontSize: '0.76rem' }}>
                {specEntries.slice(0, 4).map(([k, v]) => (
                  <div key={k} style={{ background: 'var(--bg-surface)', padding: '0.42rem 0.6rem', borderRadius: 'var(--radius-xs)', border: '1px solid var(--border-subtle)' }}>
                    <span className="text-muted" style={{ display: 'block', fontSize: '0.68rem' }}>{k}</span>
                    <strong>{v}</strong>
                  </div>
                ))}
              </div>
            </div>
          )}

          {/* 5. ĐIỆN MÁY: Lịch lắp đặt tận nhà */}
          {isAppliance && (
            <div className="sf-industry-module">
              <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.85rem' }}>
                <Wrench size={15} className="text-primary" /> Giao hàng cồng kềnh & Lắp đặt miễn phí trong 4h
              </strong>
              <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap' }}>
                {['Sáng (08:30 – 11:30)', 'Chiều (14:00 – 17:00)', 'Tối (18:00 – 20:00)'].map((slot) => (
                  <button
                    key={slot}
                    type="button"
                    className={`sf-quick-chip ${installSlot === slot ? 'active' : ''}`}
                    style={{ fontSize: '0.76rem' }}
                    onClick={() => setInstallSlot(slot)}
                  >
                    {slot}
                  </button>
                ))}
              </div>
            </div>
          )}

          {/* 6. THỜI TRANG & GIÀY DÉP: Hướng dẫn chọn Size */}
          {(isFashion || isFootwear) && (
            <div className="sf-industry-module">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.85rem' }}>
                  <Ruler size={15} className="text-primary" />{' '}
                  {isFashion ? 'Đổi Size tận nhà 30 ngày' : 'Bảng quy đổi Size EU & Bảo hành keo trọn đời'}
                </strong>
                <button
                  type="button"
                  className="btn-text"
                  style={{ fontSize: '0.78rem', padding: 0 }}
                  onClick={() => setShowSizeGuide((v) => !v)}
                >
                  {showSizeGuide ? 'Ẩn bảng size' : 'Xem bảng size'}
                </button>
              </div>
              {showSizeGuide && (
                <div style={{ fontSize: '0.78rem', color: 'var(--text-secondary)', lineHeight: 1.6 }}>
                  {isFashion
                    ? 'Size S (1m58–1m65 · 50–58kg) · Size M (1m65–1m72 · 58–66kg) · Size L (1m72–1m78 · 66–75kg) · Size XL (1m78–1m85 · 75–85kg).'
                    : 'Size 39 (24.5cm) · Size 40 (25.0cm) · Size 41 (25.8cm) · Size 42 (26.5cm) · Size 43 (27.2cm). Nên cộng thêm 0.5cm nếu mu bàn chân dày.'}
                </div>
              )}
            </div>
          )}

          {/* 7. MỸ PHẨM: Chu trình dưỡng da & FEFO */}
          {isBeauty && (
            <div className="sf-industry-module">
              <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.85rem' }}>
                <Sparkles size={15} className="text-primary" /> Thông tin Làn da & Bảo quản Kho mát FEFO
              </strong>
              <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap' }}>
                {product.attrs?.skinType && <span className="badge badge-primary">Phù hợp: {product.attrs.skinType}</span>}
                {product.attrs?.origin && <span className="badge badge-neutral">Xuất xứ: {product.attrs.origin}</span>}
                <span className="badge badge-success">Cam kết HSD còn trên 18 tháng</span>
              </div>
            </div>
          )}

          {/* Variant Selector */}
          <div>
            <div style={{ fontSize: '0.84rem', fontWeight: 600, marginBottom: '0.45rem', color: 'var(--text-secondary)' }}>
              {isFashion || isFootwear ? `Chọn Size / Phiên bản (${variants.length}):` : `Phiên bản / Quy cách (${variants.length}):`}
            </div>
            <div className="sf-variant-grid">
              {variants.map((v, idx) => (
                <button
                  key={v.variantId}
                  type="button"
                  className={`sf-variant-chip ${idx === selectedVariantIdx ? 'active' : ''}`}
                  onClick={() => setSelectedVariantIdx(idx)}
                >
                  <div>{v.name}</div>
                  <small className="tabular">{formatVnd(v.price)}</small>
                </button>
              ))}
            </div>
          </div>

          {/* Branch Stock */}
          <div className="surface-muted" style={{ padding: '0.85rem 1rem' }}>
            <div style={{ fontWeight: 600, fontSize: '0.84rem', marginBottom: '0.4rem', display: 'flex', alignItems: 'center', gap: 6 }}>
              <MapPin size={15} className="text-primary" /> Tồn kho sẵn có tại chi nhánh ({activeOrg.organizationCode})
            </div>
            {(activeOrg.showrooms || []).map((br, i) => (
              <div
                key={br.code}
                style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                  fontSize: '0.83rem',
                  padding: '0.28rem 0',
                  borderTop: i > 0 ? '1px dashed var(--border-subtle)' : 'none',
                }}
              >
                <span className="text-secondary">{br.name}</span>
                <span className="badge badge-success">
                  Sẵn {Math.max(2, Math.round((selectedVariant.stock || 20) / (i + 1)))} {unitLabel}
                </span>
              </div>
            ))}
          </div>

          {/* Quantity & Actions */}
          <div style={{ display: 'flex', gap: '0.7rem', alignItems: 'center', flexWrap: 'wrap' }}>
            <div className="sf-qty-stepper">
              <button type="button" onClick={() => setQty((q) => Math.max(1, q - 1))} aria-label="Giảm số lượng">
                <Minus size={15} />
              </button>
              <span>{qty}</span>
              <button type="button" onClick={() => setQty((q) => Math.min(selectedVariant.stock || 99, q + 1))} aria-label="Tăng số lượng">
                <Plus size={15} />
              </button>
            </div>

            <button type="button" className="btn-outline" style={{ flex: 1 }} onClick={() => handleAdd(false)}>
              <ShoppingCart size={17} /> {industryCfg.ctaAddLabel}
            </button>
            <button type="button" className="btn-primary" style={{ flex: 1.2 }} onClick={() => handleAdd(true)}>
              {industryCfg.ctaBuyLabel}
            </button>
          </div>

          {addedMsg && (
            <div className="alert-banner success">
              <CheckCircle size={16} /> <span>{addedMsg}</span>
            </div>
          )}

          <div className="text-muted" style={{ fontSize: '0.8rem', display: 'flex', alignItems: 'center', gap: 6 }}>
            <Shield size={15} className="text-success" /> Xuất hóa đơn GTGT ({product.taxRate}% VAT) · Cam kết chính hãng tại {activeOrg.organizationCode}.
          </div>
        </div>
      </div>

      {/* Product Specs / Description / Q&A Tabs */}
      <div className="card">
        <div className="tabs-bar" style={{ marginBottom: '1.25rem' }}>
          <button
            type="button"
            className={`tab-btn ${activeTab === 'specs' ? 'active' : ''}`}
            onClick={() => setActiveTab('specs')}
          >
            {isJewelry ? `Thông số Chế tác & Kiểm định (${specEntries.length})` : `Thông số chi tiết (${specEntries.length})`}
          </button>
          <button
            type="button"
            className={`tab-btn ${activeTab === 'desc' ? 'active' : ''}`}
            onClick={() => setActiveTab('desc')}
          >
            Mô tả sản phẩm
          </button>
          <button
            type="button"
            className={`tab-btn ${activeTab === 'qa' ? 'active' : ''}`}
            onClick={() => setActiveTab('qa')}
          >
            <MessageSquare size={14} /> Tư vấn & Hỏi đáp ({qaList.length})
          </button>
        </div>

        {activeTab === 'specs' ? (
          specEntries.length > 0 ? (
            <div className="table-container" style={{ border: '1px solid var(--border-subtle)' }}>
              <table className="data-table">
                <tbody>
                  {specEntries.map(([k, v]) => (
                    <tr key={k}>
                      <td style={{ width: 260, fontWeight: 600, background: 'var(--bg-muted)' }}>{k}</td>
                      <td>{v}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p className="text-muted">Thông số chi tiết đang được cập nhật cho sản phẩm này.</p>
          )
        ) : activeTab === 'desc' ? (
          <div className="text-secondary" style={{ lineHeight: 1.75, whiteSpace: 'pre-line', maxWidth: '78ch' }}>
            {product.description || `${product.productName} — phân phối chính hãng bởi ${activeOrg.organizationName}.`}
          </div>
        ) : (
          <div style={{ display: 'grid', gap: '0.85rem' }}>
            <form onSubmit={handleAsk} style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
              <input
                className="table-input"
                style={{ flex: 1, minWidth: 240, height: '2.45rem' }}
                value={questionText}
                onChange={(e) => setQuestionText(e.target.value)}
                placeholder="Đặt câu hỏi về sản phẩm, chứng nhận hoặc giao nhận..."
              />
              <button type="submit" className="btn-primary">Gửi câu hỏi</button>
            </form>
            {qaList.map((item, i) => (
              <div key={i} className="surface-muted">
                <div style={{ fontSize: '0.88rem' }}>
                  <strong>{item.user}</strong>: {item.q}
                </div>
                <div className="text-secondary" style={{ marginTop: 4, fontSize: '0.85rem' }}>
                  ↳ <strong className="text-primary">Tư vấn viên {activeOrg.organizationCode}</strong>: {item.a}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}

export default ProductDetailPage;
