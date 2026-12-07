import { useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import {
  Award,
  Calendar,
  CheckCircle,
  ChevronLeft,
  ChevronRight,
  Cpu,
  CreditCard,
  MapPin,
  Maximize2,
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
  X,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { catalogService } from '../../../services/catalogService';
import { INDUSTRY_CATALOG, ORG_CATALOG_SEED } from '../../../data/organizationsConfig';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { getIndustryMasterConfig } from '../../../utils/masterDataIndustryConfig';
import {
  IMAGE_TAG_OPTIONS,
  extractPublicDisplaySpecs,
  getRichProfileTemplate,
  hasRichProfileContent,
} from '../../../utils/productRichProfile';
import {
  getDefaultStorefrontDisplayConfig,
  loadStorefrontDisplayConfig,
} from '../../../utils/storefrontDisplayConfig';
import {
  PoliciesSection,
  RepeatingTablesSection,
  RichStoryRenderer,
  SizeGuideSection,
  SpecsGroupsSection,
} from '../components/RichProductSections';
import { UNIT_LABELS_VI, getIndustryStorefrontConfig } from '../industryStorefrontConfig';
import '../StorefrontShop.css';

const FALLBACK_IMG =
  'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=560&auto=format&fit=crop&q=75';

function readStudioProductOverride(productId) {
  if (!productId || typeof localStorage === 'undefined') return null;
  try {
    const raw = localStorage.getItem(`erp_elite_product_rich_override_v1:${productId}`);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

function mapApiDetailToProduct(detail, activeOrg, seedMatch) {
  const p = detail?.product;
  if (!p) return null;
  const rawVariants = Array.isArray(detail.variants) ? detail.variants : [];
  const rawImages = Array.isArray(detail.images) ? detail.images : [];
  const rawAttrs = Array.isArray(detail.attributes) ? detail.attributes : [];

  const images = rawImages.map((img) => img.imageUrl || img.ImageUrl).filter(Boolean);
  if (images.length === 0 && seedMatch?.primaryImageUrl) images.push(seedMatch.primaryImageUrl);
  if (images.length === 0) images.push(FALLBACK_IMG);

  const variants =
    rawVariants.length > 0
      ? rawVariants
          .map((v) => ({
            variantId: v.productVariantId || v.ProductVariantId,
            sku: v.sku || v.SKU || v.variantCode || v.VariantCode || '',
            name: v.variantName || v.VariantName || '',
            price: Number(v.currentPrice ?? v.CurrentPrice ?? 0),
            originalPrice: Number(v.originalPrice ?? v.OriginalPrice ?? 0),
            isDefault: Boolean(v.isDefault ?? v.IsDefault ?? false),
            stock: 32,
          }))
          // H5 (BUG-LIVE-005): Sắp xếp ổn định theo giá bán tăng dần (giá > 0 trước), sau đó isDefault & sku
          // để biến thể mặc định (variants[0]) luôn khớp chính xác với minPrice hiển thị ở đầu trang!
          .sort((a, b) => {
            const pa = a.price > 0 ? a.price : Number.MAX_SAFE_INTEGER;
            const pb = b.price > 0 ? b.price : Number.MAX_SAFE_INTEGER;
            if (pa !== pb) return pa - pb;
            if (a.isDefault !== b.isDefault) return a.isDefault ? -1 : 1;
            return String(a.sku).localeCompare(String(b.sku));
          })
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
    manufacturerPartNo: p.manufacturerPartNo || p.ManufacturerPartNo || seedMatch?.manufacturerPartNo || '',
    brandName: p.brandName || p.BrandName || seedMatch?.brandName || '',
    baseUnitCode: p.baseUnitCode || p.BaseUnitCode || seedMatch?.baseUnitCode || 'PCS',
    lifecycleStatus: p.lifecycleStatus || p.LifecycleStatus || 'ACTIVE',
    storefrontVisibility: p.storefrontVisibility || p.StorefrontVisibility || 'PUBLISHED',
    minPrice,
    originalPrice: origPrice > minPrice ? origPrice : seedMatch?.originalPrice || 0,
    rating: seedMatch?.rating ?? 4.8,
    soldCount: seedMatch?.soldCount ?? 68,
    warehouseRef: seedMatch?.warehouseRef || activeOrg.showrooms?.[0]?.code || 'HCM-MAIN',
    taxRate: seedMatch?.taxRate ?? ((p.industryCode || '') === 'IND-FNB' ? 8 : 10),
    description: p.description || p.Description || seedMatch?.description || '',
    specificationsJson: p.specificationsJson || p.SpecificationsJson || null,
    rawAttributes: rawAttrs,
    attrs: seedMatch?.attrs || {},
    specs: seedMatch?.specs || {},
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
  const [lightboxOpen, setLightboxOpen] = useState(false);
  const [displayConfig, setDisplayConfig] = useState(() =>
    getDefaultStorefrontDisplayConfig(activeOrg.primaryIndustryCode || 'IND-PC')
  );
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
      } catch (err) {
        console.warn('[ProductDetailPage] Live catalog fetch failed, falling back to local seed:', err?.message || err);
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
  const indMasterCfg = useMemo(() => getIndustryMasterConfig(industryCode), [industryCode]);
  const unitLabel = UNIT_LABELS_VI[product.baseUnitCode] || product.baseUnitCode || 'SP';

  // Tải cấu hình hiển thị Storefront từ Trang Quản lý Hiển thị (API + localStorage + live event)
  useEffect(() => {
    let active = true;
    (async () => {
      const loaded = await loadStorefrontDisplayConfig(
        activeOrg.organizationId,
        industryCode,
        (orgId, ind) => catalogService.getStorefrontDisplayConfig(orgId, ind)
      );
      if (active) setDisplayConfig(loaded.config);
    })();
    const onConfigChanged = (ev) => {
      if (ev?.detail?.industryCode === industryCode && ev?.detail?.config) {
        setDisplayConfig(ev.detail.config);
      }
    };
    window.addEventListener('erp:storefront-config-changed', onConfigChanged);
    return () => {
      active = false;
      window.removeEventListener('erp:storefront-config-changed', onConfigChanged);
    };
  }, [activeOrg.organizationId, industryCode]);

  // Hợp nhất thông số từ SpecificationsJson + ProductAttributeMappings + seed & lọc các khóa nội bộ
  const { publicSpecs, richProfile, effectiveDescription } = useMemo(() => {
    const studioOverride = readStudioProductOverride(product.productId);
    const specsSource = studioOverride?.specificationsJson || product.specificationsJson || null;
    const extracted = extractPublicDisplaySpecs({
      specificationsJson: specsSource,
      rawAttributes: product.rawAttributes || [],
      seedSpecs: product.specs || {},
      schemaFields: indMasterCfg.product.defaultAttributes,
      hiddenSpecKeys: displayConfig.hiddenSpecKeys,
      publicSpecKeys: displayConfig.publicSpecKeys,
    });

    const hasCustomRich = hasRichProfileContent(extracted.richProfile);
    const fallbackTemplate = getRichProfileTemplate(industryCode, product.productName);
    // H5 (BUG-LIVE-005): Tuyệt đối KHÔNG tự sinh bảng cấu hình phần cứng giả (Intel i3 / RTX 3050 / ảnh PC case)
    // cho sản phẩm chưa có richProfile trong DB; chỉ dùng chính sách chung theo ngành & ảnh/thông số thật của sản phẩm!
    const finalRich = hasCustomRich
      ? {
          ...extracted.richProfile,
          policies: {
            warrantySummary: extracted.richProfile.policies?.warrantySummary || fallbackTemplate.policies.warrantySummary,
            exchangePolicy: extracted.richProfile.policies?.exchangePolicy || fallbackTemplate.policies.exchangePolicy,
            shippingNote: extracted.richProfile.policies?.shippingNote || fallbackTemplate.policies.shippingNote,
            careInstructions: extracted.richProfile.policies?.careInstructions || fallbackTemplate.policies.careInstructions,
          },
        }
      : {
          headline: '',
          shortPitch: '',
          highlights: [],
          galleryImages:
            Array.isArray(product.images) && product.images.length > 0
              ? product.images.map((url, idx) => ({ url, caption: idx === 0 ? 'Ảnh chính sản phẩm' : '', tag: idx === 0 ? 'PRIMARY' : 'ANGLE' }))
              : product.primaryImageUrl
                ? [{ url: product.primaryImageUrl, caption: 'Ảnh chính sản phẩm', tag: 'PRIMARY' }]
                : [],
          storyBlocks: [],
          specGroups: [],
          repeatingTables: [],
          policies: fallbackTemplate.policies,
          sizeGuide: null,
          faqs: [],
        };

    return {
      publicSpecs: extracted.specs,
      richProfile: finalRich,
      effectiveDescription: studioOverride?.description ?? product.description ?? '',
    };
  }, [product, indMasterCfg.product.defaultAttributes, displayConfig.hiddenSpecKeys, displayConfig.publicSpecKeys, industryCode]);

  const galleryMediaItems = useMemo(() => {
    const list = [];
    const seen = new Set();
    const pushItem = (url, caption = '', tag = 'ANGLE') => {
      if (!url || seen.has(url)) return;
      seen.add(url);
      list.push({ url, caption, tag });
    };

    if (Array.isArray(richProfile.galleryImages) && richProfile.galleryImages.length > 0) {
      richProfile.galleryImages.forEach((im) => pushItem(im.url, im.caption, im.tag));
    }
    if (Array.isArray(product.images)) {
      product.images.forEach((url, idx) => pushItem(url, idx === 0 ? 'Ảnh chính sản phẩm' : `Góc chụp ${idx + 1}`, idx === 0 ? 'PRIMARY' : 'ANGLE'));
    }
    if (list.length === 0) {
      pushItem(product.primaryImageUrl || FALLBACK_IMG, 'Ảnh sản phẩm', 'PRIMARY');
    }
    return list;
  }, [richProfile.galleryImages, product.images, product.primaryImageUrl]);

  const activeMediaItem = galleryMediaItems[selectedImageIdx] || galleryMediaItems[0] || { url: FALLBACK_IMG, caption: '', tag: 'PRIMARY' };
  const activeImage = activeMediaItem.url || FALLBACK_IMG;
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

  const specEntries = Object.entries(publicSpecs || {});
  const sections = displayConfig.sections || {};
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
      {sections.showBreadcrumb !== false && (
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
      )}

      <div className="sf-detail-grid">
        {/* Left Multi-Image Gallery + Zoom Lightbox */}
        <div className="sf-gallery-card">
          <div className="sf-gallery-stage-wrap">
            <div
              className="sf-gallery-main"
              style={{
                ...(isJewelry ? { background: 'var(--product-stage-bg)', padding: '0.5rem' } : {}),
                cursor: sections.showGalleryLightbox !== false ? 'zoom-in' : 'default',
              }}
              onClick={() => {
                if (sections.showGalleryLightbox !== false) setLightboxOpen(true);
              }}
            >
              <img
                src={activeImage}
                alt={activeMediaItem.caption || product.productName}
                style={isJewelry || isFashion ? { objectFit: 'cover', borderRadius: 'var(--radius-sm)' } : undefined}
                onError={(e) => {
                  if (e.currentTarget.src !== FALLBACK_IMG) e.currentTarget.src = FALLBACK_IMG;
                }}
              />
            </div>
            <span className="sf-gallery-counter">
              {selectedImageIdx + 1} / {galleryMediaItems.length}
              {sections.showGalleryLightbox !== false && <Maximize2 size={12} />}
            </span>
          </div>

          {sections.showGalleryCaptions !== false && (activeMediaItem.caption || activeMediaItem.tag) && (
            <div className="sf-gallery-caption-bar">
              <span>{activeMediaItem.caption || product.productName}</span>
              <span className="badge badge-neutral" style={{ fontSize: '0.7rem' }}>
                {IMAGE_TAG_OPTIONS.find((x) => x.value === activeMediaItem.tag)?.label || activeMediaItem.tag}
              </span>
            </div>
          )}

          {sections.showGalleryThumbnails !== false && galleryMediaItems.length > 1 && (
            <div className="sf-thumbs">
              {galleryMediaItems.map((media, idx) => (
                <button
                  key={`${media.url}-${idx}`}
                  type="button"
                  className={`sf-thumb-btn ${idx === selectedImageIdx ? 'active' : ''}`}
                  onClick={() => setSelectedImageIdx(idx)}
                  title={media.caption || `Ảnh ${idx + 1}`}
                >
                  <img
                    src={media.url}
                    alt={media.caption || `${product.productName} ${idx + 1}`}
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
            {richProfile.storefrontMeta?.badgeText && (
              <span className="badge badge-info">{richProfile.storefrontMeta.badgeText}</span>
            )}
            {isJewelry && <span className="badge badge-warning">Kiểm định GIA & Tuổi vàng chuẩn</span>}
            {(isFnb || isBeauty) && <span className="badge badge-success">Quản lý Lô & HSD chuẩn FEFO</span>}
          </div>
        </div>

        {/* Right Industry-Specialized Buy Box */}
        <div className="sf-buybox">
          <div>
            {sections.showSkuAndMpn !== false && (
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap', marginBottom: '0.35rem' }}>
                {product.brandName && <span className="badge badge-info">{product.brandName}</span>}
                <span className="text-muted" style={{ fontSize: '0.8rem' }}>
                  SKU: <code>{selectedVariant.sku}</code>
                  {product.manufacturerPartNo ? ` · MPN: ${product.manufacturerPartNo}` : ''}
                </span>
              </div>
            )}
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

          {/* Điểm nổi bật sản phẩm (Highlights — phong cách Tin Học Ngôi Sao / Shopee / Huy Thanh) */}
          {sections.showHighlights !== false && richProfile.highlights?.length > 0 && (
            <div className="sf-highlights-box">
              <strong>{displayConfig.labels?.highlightsTitle || 'Điểm nổi bật sản phẩm'}</strong>
              <ul>
                {richProfile.highlights.map((item, idx) => (
                  <li key={idx}>{item}</li>
                ))}
              </ul>
            </div>
          )}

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
          {isPc && sections.showQuickSpecs !== false && specEntries.length > 0 && (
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

          {/* Branch Stock (Chỉ hiển thị Showroom công khai — không bao giờ lộ vị trí kệ nội bộ kho) */}
          {sections.showBranchAvailability !== false && (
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
          )}

          {/* Quantity & Actions (DEF-V9-001 Fail-Closed: chỉ cho đặt hàng khi ACTIVE + PUBLISHED) */}
          {(() => {
            const life = String(product.lifecycleStatus || 'ACTIVE').toUpperCase();
            const vis = String(product.storefrontVisibility || 'PUBLISHED').toUpperCase();
            const canBuyOnline = life === 'ACTIVE' && vis === 'PUBLISHED';
            if (!canBuyOnline) {
              const statusTitle =
                vis === 'COMING_SOON' || life === 'INCOMING_HOLD'
                  ? 'Sắp ra mắt — Chưa mở bán.'
                  : vis === 'POS_ONLY'
                    ? 'Sản phẩm chỉ mở bán trực tiếp tại quầy POS.'
                    : life === 'SUSPENDED'
                      ? 'Sản phẩm đang tạm ngưng bán.'
                      : life === 'DISCONTINUED'
                        ? 'Sản phẩm đã ngừng kinh doanh.'
                        : 'Sản phẩm hiện chưa mở bán trực tuyến.';
              const statusDetail =
                vis === 'COMING_SOON' || life === 'INCOMING_HOLD'
                  ? 'Sản phẩm đang chờ nhập kho hoàn tất trước khi mở đặt hàng.'
                  : 'Vui lòng liên hệ nhân viên cửa hàng để được tư vấn thêm.';
              return (
                <div className="alert-banner warning" style={{ marginTop: 4 }}>
                  <Sparkles size={16} />
                  <span>
                    <strong>{statusTitle}</strong> {statusDetail}
                  </span>
                </div>
              );
            }
            return (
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
            );
          })()}

          {addedMsg && (
            <div className="alert-banner success">
              <CheckCircle size={16} /> <span>{addedMsg}</span>
            </div>
          )}

          <div className="text-muted" style={{ fontSize: '0.8rem', display: 'flex', alignItems: 'center', gap: 6 }}>
            <Shield size={15} className="text-success" />{' '}
            {displayConfig.labels?.trustRibbonText ||
              `Xuất hóa đơn GTGT (${product.taxRate}% VAT) · Cam kết chính hãng tại ${activeOrg.organizationCode}.`}
          </div>
        </div>
      </div>

      {/* ====================================================================
          CÁC KHỐI NỘI DUNG CHI TIẾT ĐIỀU KHIỂN ĐỘNG TỪ TRANG QUẢN LÝ STOREFRONT
         ==================================================================== */}
      <div style={{ display: 'grid', gap: '1.25rem' }}>
        {(displayConfig.sectionOrder || [
          'repeatingTables',
          'specGroups',
          'richDescription',
          'sizeGuide',
          'warrantyPolicy',
          'reviewsQa',
        ]).map((secKey) => {
          if (secKey === 'repeatingTables' && sections.showRepeatingTables !== false) {
            return <RepeatingTablesSection key={secKey} tables={richProfile.repeatingTables} />;
          }

          if (secKey === 'specGroups' && sections.showSpecGroups !== false) {
            return (
              <div key={secKey} className="sf-detail-panel">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
                  <h2 style={{ margin: 0, fontSize: '1.12rem' }}>
                    {richProfile.storefrontMeta?.customSpecsTitle ||
                      displayConfig.labels?.specsSectionTitle ||
                      'Thông số kỹ thuật chi tiết'}
                  </h2>
                  <span className="badge badge-neutral">
                    {specEntries.length + (richProfile.specGroups || []).reduce((s, g) => s + (g.items?.length || 0), 0)} thông số
                  </span>
                </div>
                <SpecsGroupsSection
                  specGroups={richProfile.specGroups}
                  flatSpecs={publicSpecs}
                  title={displayConfig.labels?.specsSectionTitle}
                />
              </div>
            );
          }

          if (secKey === 'richDescription' && sections.showRichDescription !== false) {
            return (
              <div key={secKey} className="sf-detail-panel">
                <h2 style={{ margin: 0, fontSize: '1.12rem' }}>
                  {richProfile.storefrontMeta?.customDescriptionTitle ||
                    displayConfig.labels?.descriptionSectionTitle ||
                    'Mô tả chi tiết sản phẩm'}
                </h2>
                <RichStoryRenderer
                  blocks={richProfile.richBlocks}
                  fallbackDescription={effectiveDescription}
                  productName={product.productName}
                  organizationName={activeOrg.organizationName}
                  collapsible
                  maxCollapsedHeight={displayConfig.maxCollapsedDescriptionHeight || 520}
                />
              </div>
            );
          }

          if (secKey === 'sizeGuide' && sections.showSizeGuide !== false) {
            return <SizeGuideSection key={secKey} sizeGuide={richProfile.sizeGuide} />;
          }

          if (secKey === 'warrantyPolicy' && sections.showWarrantyPolicy !== false) {
            return (
              <PoliciesSection
                key={secKey}
                policies={richProfile.policies}
                title={displayConfig.labels?.policySectionTitle || 'Chính sách Bảo hành, Đổi trả & Bảo quản'}
              />
            );
          }

          if (secKey === 'reviewsQa' && sections.showReviewsQa !== false) {
            return (
              <div key={secKey} className="sf-detail-panel">
                <h2 style={{ margin: 0, fontSize: '1.12rem', display: 'inline-flex', alignItems: 'center', gap: 8 }}>
                  <MessageSquare size={18} className="text-primary" /> Tư vấn & Hỏi đáp ({qaList.length})
                </h2>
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
                    <div key={i} className="surface-muted" style={{ padding: '0.75rem 0.9rem', borderRadius: 8 }}>
                      <div style={{ fontSize: '0.88rem' }}>
                        <strong>{item.user}</strong>: {item.q}
                      </div>
                      <div className="text-secondary" style={{ marginTop: 4, fontSize: '0.85rem' }}>
                        ↳ <strong className="text-primary">Tư vấn viên {activeOrg.organizationCode}</strong>: {item.a}
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            );
          }

          return null;
        })}
      </div>

      {/* Lightbox phóng to bộ ảnh sản phẩm */}
      {lightboxOpen && (
        <div
          className="sf-lightbox-overlay"
          role="dialog"
          aria-modal="true"
          aria-label="Xem ảnh sản phẩm cỡ lớn"
          onClick={() => setLightboxOpen(false)}
        >
          <div
            style={{ width: '100%', maxWidth: 960, display: 'flex', justifyContent: 'space-between', alignItems: 'center', color: '#fff' }}
            onClick={(e) => e.stopPropagation()}
          >
            <div style={{ fontSize: '0.9rem' }}>
              <strong>{product.productName}</strong> · Ảnh {selectedImageIdx + 1}/{galleryMediaItems.length}
              {activeMediaItem.caption ? ` — ${activeMediaItem.caption}` : ''}
            </div>
            <button type="button" className="btn-outline btn-sm" style={{ color: '#fff', borderColor: 'rgba(255,255,255,0.4)' }} onClick={() => setLightboxOpen(false)}>
              <X size={16} /> Đóng
            </button>
          </div>
          <div className="sf-lightbox-stage" onClick={(e) => e.stopPropagation()}>
            {galleryMediaItems.length > 1 && (
              <button
                type="button"
                className="sf-lightbox-nav prev"
                aria-label="Ảnh trước"
                onClick={() => setSelectedImageIdx((selectedImageIdx - 1 + galleryMediaItems.length) % galleryMediaItems.length)}
              >
                <ChevronLeft size={20} />
              </button>
            )}
            <img src={activeImage} alt={activeMediaItem.caption || product.productName} />
            {galleryMediaItems.length > 1 && (
              <button
                type="button"
                className="sf-lightbox-nav next"
                aria-label="Ảnh kế tiếp"
                onClick={() => setSelectedImageIdx((selectedImageIdx + 1) % galleryMediaItems.length)}
              >
                <ChevronRight size={20} />
              </button>
            )}
          </div>
        </div>
      )}
    </div>
  );
}

export default ProductDetailPage;
