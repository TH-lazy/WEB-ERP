import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRight,
  Award,
  Calendar,
  Clock,
  Coffee,
  CreditCard,
  Flame,
  Gem,
  MapPin,
  Milk,
  Package,
  RefreshCcw,
  Shield,
  ShoppingBasket,
  Sparkles,
  Utensils,
  Zap,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useAppearance } from '../../../context/AppearanceContext';
import { catalogService } from '../../../services/catalogService';
import { ORG_CATALOG_SEED } from '../../../data/organizationsConfig';
import { getIndustryStorefrontConfig } from '../industryStorefrontConfig';
import IndustryProductCard from '../components/IndustryProductCard';
import './HomePage.css';

const FALLBACK_IMG =
  'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=480&auto=format&fit=crop&q=70';

const TRUST_ICONS = [Zap, Shield, RefreshCcw, CreditCard];

function getAisleIcon(catName) {
  const lower = String(catName || '').toLowerCase();
  if (lower.includes('sữa')) return Milk;
  if (lower.includes('bia') || lower.includes('uống')) return Coffee;
  if (lower.includes('gia vị') || lower.includes('tươi')) return Utensils;
  if (lower.includes('nhẫn') || lower.includes('vàng')) return Gem;
  return ShoppingBasket;
}

function HomePage() {
  const { activeOrg, addToCart } = useTenantAuth();
  const { isFeatureEnabled } = useAppearance();
  const [secondsLeft, setSecondsLeft] = useState(2 * 3600 + 45 * 60 + 18);
  const [liveData, setLiveData] = useState({ items: [], totalCount: 0, live: false, error: '' });
  const [reloadTick, setReloadTick] = useState(0);
  const [quickToast, setQuickToast] = useState('');

  const industryCode = activeOrg.primaryIndustryCode || 'IND-MOBILE';
  const industryCfg = getIndustryStorefrontConfig(industryCode);
  const isJewelry = industryCode === 'IND-JEWELRY';
  const isFnb = industryCode === 'IND-FNB';
  const isGrocery = industryCode === 'IND-GROCERY';
  const allowOfflineFallback = import.meta.env.VITE_ENABLE_OFFLINE_DEMO === 'true';

  useEffect(() => {
    const timer = setInterval(() => setSecondsLeft((s) => (s > 0 ? s - 1 : 3600)), 1000);
    return () => clearInterval(timer);
  }, []);

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const paged = await catalogService.getProductsPaged({
          organizationId: activeOrg.organizationId,
          industryCode: activeOrg.primaryIndustryCode || undefined,
          forStorefront: true,
          page: 1,
          pageSize: 60,
          sortBy: 'newest',
        });
        if (!active) return;
        const raw = Array.isArray(paged?.items) ? paged.items : [];
        if (raw.length > 0) {
          const seedById = new Map(ORG_CATALOG_SEED.map((s) => [s.productId, s]));
          const normalized = raw.map((p) => {
            const pid = p.productId || p.ProductId;
            const s = seedById.get(pid);
            const minPrice = Number(p.minPrice ?? p.MinPrice ?? s?.minPrice ?? 0);
            const origPrice = Number(p.originalPrice ?? p.OriginalPrice ?? s?.originalPrice ?? 0);
            return {
              productId: pid,
              defaultVariantId: p.defaultVariantId || p.DefaultVariantId || s?.defaultVariantId || pid,
              organizationId: p.organizationId || activeOrg.organizationId,
              industryCode: p.industryCode || p.IndustryCode || industryCode,
              categoryName: p.categoryName || p.CategoryName || s?.categoryName || '',
              productName: p.productName || p.ProductName,
              sku: p.sku || p.SKU || p.productCode || p.ProductCode,
              brandName: p.brandName || p.BrandName || s?.brandName || '',
              baseUnitCode: p.baseUnitCode || p.BaseUnitCode || s?.baseUnitCode || 'PCS',
              lifecycleStatus: p.lifecycleStatus || p.LifecycleStatus || 'ACTIVE',
              storefrontVisibility: p.storefrontVisibility || p.StorefrontVisibility || 'PUBLISHED',
              minPrice,
              originalPrice: origPrice > minPrice ? origPrice : 0,
              flashSale: origPrice > minPrice,
              rating: s?.rating ?? 4.8,
              soldCount: s?.soldCount ?? 85,
              attrs: s?.attrs || {},
              specs: s?.specs || {},
              colors: s?.colors,
              variants: s?.variants,
              primaryImageUrl: p.primaryImageUrl || p.PrimaryImageUrl || s?.primaryImageUrl || FALLBACK_IMG,
            };
          });
          setLiveData({
            items: normalized,
            totalCount: Number(paged?.totalCount ?? normalized.length),
            live: true,
            error: '',
          });
          return;
        }
        setLiveData({ items: [], totalCount: 0, live: true, error: '' });
      } catch (err) {
        if (active) {
          setLiveData({
            items: [],
            totalCount: 0,
            live: false,
            error: err?.message || 'Không thể tải danh mục sản phẩm từ máy chủ Catalog.',
          });
        }
      }
    })();
    return () => {
      active = false;
    };
  }, [activeOrg.organizationId, activeOrg.primaryIndustryCode, industryCode, reloadTick]);

  const orgSeedProducts = useMemo(
    () => ORG_CATALOG_SEED.filter((p) => p.organizationId === activeOrg.organizationId),
    [activeOrg.organizationId]
  );

  const orgProducts = useMemo(
    () => (liveData.live ? liveData.items : allowOfflineFallback ? orgSeedProducts : []),
    [liveData.live, liveData.items, allowOfflineFallback, orgSeedProducts]
  );
  const totalCatalogCount = liveData.live ? liveData.totalCount : allowOfflineFallback ? orgSeedProducts.length : 0;

  const flashSaleItems = useMemo(() => {
    const limit = isFnb ? 5 : 4;
    const discounted = orgProducts.filter((p) => p.flashSale || p.originalPrice > p.minPrice);
    return (discounted.length >= limit ? discounted : orgProducts).slice(0, limit);
  }, [orgProducts, isFnb]);

  const bestSellers = useMemo(() => {
    const flashIds = new Set(industryCfg.hideFlashSale ? [] : flashSaleItems.map((x) => x.productId));
    const others = orgProducts.filter((p) => !flashIds.has(p.productId));
    const pool = others.length >= 3 ? others : orgProducts;
    const limit = isJewelry ? 6 : isFnb ? 10 : 8;
    return [...pool].sort((a, b) => (b.soldCount || 0) - (a.soldCount || 0)).slice(0, limit);
  }, [orgProducts, flashSaleItems, industryCfg.hideFlashSale, isJewelry, isFnb]);

  // Nhóm kệ hàng thực tế cho Siêu thị Tạp hóa (IND-FNB)
  const aisleShelves = useMemo(() => {
    if (!isFnb) return [];
    const grouped = new Map();
    orgProducts.forEach((p) => {
      const cat = p.categoryName || 'Tạp hóa & Tiêu dùng nhanh';
      if (!grouped.has(cat)) grouped.set(cat, []);
      grouped.get(cat).push(p);
    });
    return [...grouped.entries()]
      .sort((a, b) => b[1].length - a[1].length)
      .slice(0, 5)
      .map(([categoryName, items]) => ({
        categoryName,
        total: items.length,
        items: items.slice(0, 5),
      }));
  }, [orgProducts, isFnb]);

  // Đếm số lượng sản phẩm theo danh mục nhanh (khớp thông minh từ khóa danh mục)
  const categoryCountMap = useMemo(() => {
    const map = {};
    const stopWords = new Set(['va', 'cac', 'cho', 'tu', 'do', 'bo', 'hang', 'thoi', 'trang', 'cao', 'cap', 'khac']);
    const norm = (s) =>
      String(s || '')
        .toLowerCase()
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .replace(/đ/g, 'd')
        .trim();
    (industryCfg.quickNavCategories || []).forEach((catLabel) => {
      const target = norm(catLabel);
      const tokens = target.split(/[^a-z0-9]+/).filter((t) => t.length >= 2 && !stopWords.has(t));
      map[catLabel] = orgProducts.filter((p) => {
        const hay = norm(`${p.categoryName || ''} ${p.productName || ''}`);
        return hay.includes(target) || tokens.some((tok) => hay.includes(tok));
      }).length;
    });
    return map;
  }, [orgProducts, industryCfg.quickNavCategories]);

  const handleQuickAdd = (e, product) => {
    e.preventDefault();
    addToCart({
      productRef: product.productId,
      variantRef: product.defaultVariantId || product.variants?.[0]?.variantId || product.productId,
      skuCode: product.sku || product.variants?.[0]?.sku || product.productId,
      name: product.productName,
      unitCode: product.baseUnitCode || 'PCS',
      warehouseRef: activeOrg.showrooms?.[0]?.code || 'HCM-MAIN',
      taxRate: product.taxRate ?? (isFnb ? 8 : 10),
      price: product.minPrice,
      image: product.primaryImageUrl,
      qty: 1,
    });
    setQuickToast(`Đã thêm "${product.productName}" vào giỏ hàng`);
    setTimeout(() => setQuickToast(''), 2000);
  };

  const hh = String(Math.floor(secondsLeft / 3600)).padStart(2, '0');
  const mm = String(Math.floor((secondsLeft % 3600) / 60)).padStart(2, '0');
  const ss = String(secondsLeft % 60).padStart(2, '0');

  return (
    <div className="sf-page">
      {quickToast && <div className="alert-banner success">{quickToast}</div>}
      {liveData.error && (
        <div className="alert alert-danger" role="alert" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', marginBottom: '1rem' }}>
          <span>Không thể kết nối dữ liệu sản phẩm trực tuyến: {liveData.error}</span>
          <button type="button" className="btn-secondary btn-sm" onClick={() => setReloadTick((v) => v + 1)}>
            Thử lại
          </button>
        </div>
      )}

      {/* ====================================================================
          HERO SECTION — BIẾN HÓA THEO ĐẶC THÙ NGÀNH
         ==================================================================== */}
      {isJewelry ? (
        <>
          <section className="sf-jewelry-hero">
            <div className="sf-hero-copy">
              <span className="sf-jewelry-eyebrow">{industryCfg.hero.eyebrow}</span>
              <h1>{industryCfg.hero.headline}</h1>
              <p>{industryCfg.hero.subtitle}</p>
              <div className="sf-hero-cta">
                <Link to="/products" className="btn-primary">
                  <Gem size={16} /> {industryCfg.hero.primaryCta} <ArrowRight size={16} />
                </Link>
                <a href="#showroom-vip" className="btn-outline" style={{ borderColor: 'var(--primary-border)', color: 'var(--primary)' }}>
                  <Calendar size={16} /> {industryCfg.hero.secondaryCta}
                </a>
              </div>
            </div>
            <div className="sf-jewelry-frame">
              <img
                src={industryCfg.hero.imageUrl}
                alt={activeOrg.organizationName}
                width="540"
                height="405"
                decoding="async"
              />
            </div>
          </section>

          {/* Bảng Giá Vàng Tham Khảo & Chứng Thư GIA (Độc quyền Ngành Vàng bạc) */}
          <section className="sf-gold-ticker" aria-label="Bảng giá vàng và chứng thực GIA">
            {(industryCfg.goldTicker || []).map((row) => (
              <div key={row.label} className="sf-gold-ticker-item">
                <span className="sf-gold-ticker-label">{row.label}</span>
                <span className="sf-gold-ticker-val">{row.value}</span>
                <span className="sf-gold-ticker-sub">{row.sub}</span>
              </div>
            ))}
          </section>
        </>
      ) : (
        <section className="sf-bento-hero">
          <div className="sf-hero-main">
            <div className="sf-hero-copy">
              <span className="badge badge-primary">
                {industryCfg.hero.eyebrow}
              </span>
              <h1>{industryCfg.hero.headline}</h1>
              <p>{industryCfg.hero.subtitle}</p>
              <div className="sf-hero-cta">
                <Link to="/products" className="btn-primary">
                  {industryCfg.hero.primaryCta} <ArrowRight size={17} />
                </Link>
                {isFeatureEnabled('feature.flash_sale') && !industryCfg.hideFlashSale && (
                  <a href="#flash-sale" className="btn-outline">
                    <Flame size={16} /> {industryCfg.hero.secondaryCta}
                  </a>
                )}
              </div>
            </div>
            <div className="sf-hero-visual">
              <img
                src={industryCfg.hero.imageUrl}
                alt={activeOrg.organizationName}
                width="480"
                height="360"
                decoding="async"
              />
            </div>
          </div>

          <div className="sf-hero-side">
            <div className="sf-promo-tile accent-fill">
              <span className="badge badge-primary">Đặc quyền {activeOrg.organizationCode}</span>
              <h3>{industryCfg.hero.promo1Title}</h3>
              <p>{industryCfg.hero.promo1Desc}</p>
              <Link to="/products" className="btn-text" style={{ alignSelf: 'flex-start', paddingLeft: 0 }}>
                Khám phá ngay <ArrowRight size={14} />
              </Link>
            </div>
            <div className="sf-promo-tile">
              <span className="badge badge-success">
                {totalCatalogCount.toLocaleString('vi-VN')} sản phẩm chính hãng
              </span>
              <h3>{industryCfg.hero.promo2Title}</h3>
              <p>{industryCfg.hero.promo2Desc}</p>
            </div>
          </div>
        </section>
      )}

      {/* ====================================================================
          THANH KỆ HÀNG NHANH CHO TẠP HÓA / BỘ SƯU TẬP CHO VÀNG BẠC / QUICK CHIPS
         ==================================================================== */}
      {(isFnb || isJewelry) && (
        <section className="sf-section">
          <div className="sf-section-head">
            <h2>
              {isGrocery
                ? 'Đi chợ theo từng Quầy hàng (Danh mục chi tiết)'
                : isFnb
                  ? 'Thực đơn theo Nhóm món & Đồ uống'
                  : 'Tuyển chọn theo Dòng Chế tác'}
            </h2>
            <Link to="/products" className="btn-text">
              Xem tất cả <ArrowRight size={15} />
            </Link>
          </div>
          <div className="sf-aisle-grid">
            {(industryCfg.quickNavCategories || []).map((catName) => {
              const IconComp = getAisleIcon(catName);
              const count = categoryCountMap[catName];
              return (
                <Link
                  key={catName}
                  to={`/products?category=${encodeURIComponent(catName)}`}
                  className="sf-aisle-tile"
                >
                  <span className="sf-aisle-icon">
                    <IconComp size={17} />
                  </span>
                  <div>
                    <strong>{catName}</strong>
                    <small>{count ? `${count} sản phẩm sẵn` : 'Xem quầy hàng'}</small>
                  </div>
                </Link>
              );
            })}
          </div>
        </section>
      )}

      {industryCfg.quickFilterBar && (
        <section className="sf-quick-chips-bar" aria-label="Bộ lọc nhanh theo nhu cầu">
          <span style={{ fontSize: '0.84rem', fontWeight: 700, color: 'var(--text-secondary)', marginRight: '0.25rem' }}>
            {industryCfg.quickFilterBar.label}
          </span>
          {industryCfg.quickFilterBar.options.map((opt) => (
            <Link
              key={opt}
              to={`/products?attrKey=${encodeURIComponent(industryCfg.quickFilterBar.filterKey)}&attrVal=${encodeURIComponent(opt)}`}
              className="sf-quick-chip"
            >
              {opt}
            </Link>
          ))}
          <Link to="/products" className="btn-text" style={{ marginLeft: 'auto', fontSize: '0.8rem', padding: 0 }}>
            Bộ lọc nâng cao <ArrowRight size={14} />
          </Link>
        </section>
      )}

      {/* Horizontal Industry Trust Strip */}
      <section className="sf-trust-strip" aria-label="Cam kết dịch vụ chuyên ngành">
        {(industryCfg.trustBadges || []).map((tb, idx) => {
          const IconComp = isJewelry && idx === 0 ? Award : TRUST_ICONS[idx % TRUST_ICONS.length];
          return (
            <div key={tb.title} className="sf-trust-item">
              <span className="sf-trust-icon">
                <IconComp size={18} />
              </span>
              <div>
                <strong>{tb.title}</strong>
                <small>{tb.sub}</small>
              </div>
            </div>
          );
        })}
      </section>

      {/* Flash Sale Showcase (Ẩn với Vàng bạc để giữ sự sang trọng) */}
      {isFeatureEnabled('feature.flash_sale') && !industryCfg.hideFlashSale && flashSaleItems.length > 0 && (
        <section id="flash-sale" className="sf-flash-box">
          <div className="sf-section-head">
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.85rem', flexWrap: 'wrap' }}>
              <h2>
                <Flame size={22} style={{ color: 'var(--deal-accent)' }} />{' '}
                {isGrocery
                  ? 'Giá Sốc Đi Chợ Hôm Nay'
                  : isFnb
                    ? 'Combo & Ưu đãi Món ngon Hôm nay'
                    : 'Ưu đãi Flash Sale hôm nay'}
              </h2>
              <div className="sf-countdown" aria-label="Thời gian còn lại">
                <Clock size={14} className="text-muted" />
                <span>{hh}</span>:<span>{mm}</span>:<span>{ss}</span>
              </div>
            </div>
            <Link to="/products" className="btn-text">
              Xem tất cả sản phẩm <ArrowRight size={15} />
            </Link>
          </div>

          <div className="sf-product-grid">
            {flashSaleItems.map((product) => (
              <IndustryProductCard
                key={product.productId}
                product={product}
                industryCode={industryCode}
                onQuickAdd={handleQuickAdd}
              />
            ))}
          </div>
        </section>
      )}

      {/* ====================================================================
          TẠP HÓA: TRÌNH BÀY THEO TỪNG DÃY KỆ DANH MỤC (AISLE SHELVES)
          CÁC NGÀNH KHÁC: LƯỚI SẢN PHẨM NỔI BẬT CHUYÊN BIỆT
         ==================================================================== */}
      {isFnb && aisleShelves.length > 0 ? (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
          {aisleShelves.map((shelf) => (
            <section key={shelf.categoryName} className="sf-aisle-shelf">
              <div className="sf-aisle-shelf-head">
                <div style={{ display: 'flex', alignItems: 'center', gap: '0.55rem' }}>
                  <Package size={18} className="text-primary" />
                  <h2 style={{ fontSize: '1.12rem', margin: 0 }}>{shelf.categoryName}</h2>
                  <span className="badge badge-neutral">{shelf.total} mặt hàng</span>
                </div>
                <Link
                  to={`/products?category=${encodeURIComponent(shelf.categoryName)}`}
                  className="btn-outline btn-sm"
                >
                  Xem cả quầy <ArrowRight size={14} />
                </Link>
              </div>
              <div className="sf-product-grid">
                {shelf.items.map((product) => (
                  <IndustryProductCard
                    key={product.productId}
                    product={product}
                    industryCode={industryCode}
                    onQuickAdd={handleQuickAdd}
                  />
                ))}
              </div>
            </section>
          ))}
        </div>
      ) : (
        <section className="sf-section">
          <div className="sf-section-head">
            <h2>
              {isJewelry && <Sparkles size={20} style={{ color: 'var(--primary)' }} />}
              {industryCfg.featuredTitle}
            </h2>
            <Link to="/products" className="btn-outline btn-sm">
              Xem trọn bộ {totalCatalogCount.toLocaleString('vi-VN')} sản phẩm <ArrowRight size={14} />
            </Link>
          </div>

          <div className="sf-product-grid">
            {bestSellers.map((product) => (
              <IndustryProductCard
                key={product.productId}
                product={product}
                industryCode={industryCode}
                onQuickAdd={handleQuickAdd}
              />
            ))}
          </div>
        </section>
      )}

      {/* Showroom & Branch Network */}
      <section id="showroom-vip" className="sf-section">
        <div className="sf-section-head">
          <h2>
            {isJewelry
              ? 'Phòng Trưng Bày VIP & Kiểm Định Trực Tiếp'
              : `Hệ thống Showroom & Điểm nhận hàng (${activeOrg.showrooms?.length || 0})`}
          </h2>
        </div>
        <div className="sf-showroom-grid">
          {(activeOrg.showrooms || []).map((s) => (
            <div key={s.code} className="sf-showroom-card">
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                <MapPin size={17} className="text-primary" />
                <strong style={{ fontSize: '0.95rem' }}>{s.name}</strong>
              </div>
              <p className="text-muted" style={{ fontSize: '0.84rem', margin: 0 }}>
                {s.address}
              </p>
              <div
                style={{
                  marginTop: 'auto',
                  paddingTop: '0.45rem',
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                }}
              >
                <code>{s.code}</code>
                <span className="badge badge-success">Mở cửa: {s.hours}</span>
              </div>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}

export default HomePage;
