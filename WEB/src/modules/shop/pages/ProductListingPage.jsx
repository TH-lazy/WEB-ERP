import { useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { CheckCircle, ChevronLeft, ChevronRight, RotateCcw, SlidersHorizontal } from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { INDUSTRY_CATALOG, ORG_CATALOG_SEED, normalizeVi } from '../../../data/organizationsConfig';
import { getIndustryStorefrontConfig } from '../industryStorefrontConfig';
import IndustryProductCard from '../components/IndustryProductCard';
import './ProductListingPage.css';

const FALLBACK_IMG =
  'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=480&auto=format&fit=crop&q=70';

function buildPageNumbers(current, total) {
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);
  const pages = new Set([1, total, current, current - 1, current + 1]);
  const sorted = [...pages].filter((p) => p >= 1 && p <= total).sort((a, b) => a - b);
  const out = [];
  for (let i = 0; i < sorted.length; i += 1) {
    if (i > 0 && sorted[i] - sorted[i - 1] > 1) out.push('...');
    out.push(sorted[i]);
  }
  return out;
}

function matchesCuratedCategory(product, selectedCategoryKey) {
  if (!selectedCategoryKey) return true;
  const target = normalizeVi(selectedCategoryKey);
  const pCat = normalizeVi(product.categoryName || '');
  const pHay = normalizeVi(`${product.categoryName || ''} ${product.productName || ''}`);
  if (pCat === target || pCat.includes(target) || target.includes(pCat && pCat.length >= 4 ? pCat : '___')) {
    return true;
  }
  const stopWords = new Set(['va', 'cac', 'cho', 'tu', 'do', 'bo', 'hang', 'thoi', 'trang', 'cao', 'cap', 'khac']);
  const tokens = target
    .split(/[^a-z0-9]+/)
    .filter((t) => t.length >= 2 && !stopWords.has(t));
  return tokens.some((tok) => pHay.includes(tok));
}

function matchesIndustryAttribute(product, key, value) {
  if (!value) return true;
  const target = normalizeVi(value);
  if (product.attrs?.[key] && normalizeVi(product.attrs[key]) === target) return true;
  const hay = normalizeVi(
    `${product.productName || ''} ${product.categoryName || ''} ${Object.values(product.specs || {}).join(' ')} ${(product.variants || []).map((v) => v.name).join(' ')}`
  );
  return hay.includes(target);
}

function ProductListingPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const { activeOrg, addToCart } = useTenantAuth();

  const industryCode = activeOrg.primaryIndustryCode || 'IND-MOBILE';
  const industryCatalogInfo = INDUSTRY_CATALOG[industryCode];
  const industryCfg = getIndustryStorefrontConfig(industryCode);
  const priceOptions = industryCfg.priceRanges || [{ id: 'ALL', label: 'Tất cả mức giá' }];

  const searchQuery = searchParams.get('search') || '';
  const urlCategory = searchParams.get('category') || '';
  const urlAttrKey = searchParams.get('attrKey') || '';
  const urlAttrVal = searchParams.get('attrVal') || '';

  const [scopedFilters, setScopedFilters] = useState({
    orgId: activeOrg.organizationId,
    categoryKey: '',
    brandId: '',
    priceRange: 'ALL',
    attrFilters: {},
    page: 1,
  });
  const [sortBy, setSortBy] = useState('newest');
  const [toast, setToast] = useState('');

  const pageSize = industryCode === 'IND-FNB' ? 16 : industryCode === 'IND-JEWELRY' ? 9 : 12;

  const isSameOrg = scopedFilters.orgId === activeOrg.organizationId;
  const selectedCategoryKey = isSameOrg ? scopedFilters.categoryKey || urlCategory : urlCategory;
  const selectedBrandId = isSameOrg ? scopedFilters.brandId : '';
  const priceRange = isSameOrg ? scopedFilters.priceRange : 'ALL';
  const attrFilters = useMemo(() => {
    const base = isSameOrg ? { ...scopedFilters.attrFilters } : {};
    if (urlAttrKey && urlAttrVal && !(urlAttrKey in base)) {
      base[urlAttrKey] = urlAttrVal;
    }
    return base;
  }, [isSameOrg, scopedFilters.attrFilters, urlAttrKey, urlAttrVal]);
  const page = isSameOrg ? scopedFilters.page : 1;

  const activePriceObj = priceOptions.find((p) => p.id === priceRange) || priceOptions[0];

  const updateScoped = (patch) => {
    setScopedFilters((prev) => {
      const base =
        prev.orgId === activeOrg.organizationId
          ? prev
          : {
              orgId: activeOrg.organizationId,
              categoryKey: urlCategory,
              brandId: '',
              priceRange: 'ALL',
              attrFilters: {},
              page: 1,
            };
      return { ...base, ...patch, orgId: activeOrg.organizationId };
    });
  };

  const handleSelectCategory = (catVal) => {
    updateScoped({ categoryKey: catVal, page: 1 });
    const next = new URLSearchParams(searchParams);
    if (catVal) next.set('category', catVal);
    else next.delete('category');
    setSearchParams(next);
  };

  const handleToggleAttr = (key, val) => {
    const current = attrFilters[key];
    const nextAttrs = { ...attrFilters };
    if (current === val) delete nextAttrs[key];
    else nextAttrs[key] = val;
    updateScoped({ attrFilters: nextAttrs, page: 1 });
    if (urlAttrKey === key) {
      const next = new URLSearchParams(searchParams);
      next.delete('attrKey');
      next.delete('attrVal');
      setSearchParams(next);
    }
  };

  const [apiState, setApiState] = useState({
    live: false,
    items: [],
    totalCount: 0,
    totalPages: 1,
    error: '',
  });
  const [reloadTick, setReloadTick] = useState(0);
  const [apiCategories, setApiCategories] = useState([]);
  const [apiBrands, setApiBrands] = useState([]);
  const allowOfflineFallback = import.meta.env.VITE_ENABLE_OFFLINE_DEMO === 'true';

  const matchedApiCategoryId = selectedCategoryKey
    ? apiCategories.find(
        (c) => c.categoryId === selectedCategoryKey || c.categoryName === selectedCategoryKey
      )?.categoryId
    : undefined;

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const [cats, brands] = await Promise.all([
          catalogService.getCategories(),
          catalogService.getBrands(),
        ]);
        if (!active) return;
        setApiCategories(Array.isArray(cats) ? cats : []);
        setApiBrands(Array.isArray(brands) ? brands : []);
      } catch {
        if (!active) return;
        setApiCategories([]);
        setApiBrands([]);
      }
    })();
    return () => {
      active = false;
    };
  }, [activeOrg.organizationId]);

  const hasLocalAttrFilter = Object.values(attrFilters).some(Boolean);

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const paged = await catalogService.getProductsPaged({
          organizationId: activeOrg.organizationId,
          industryCode,
          forStorefront: true,
          categoryId: matchedApiCategoryId,
          brandId: selectedBrandId || undefined,
          minPrice: activePriceObj?.minPrice,
          maxPrice: activePriceObj?.maxPrice,
          search: searchQuery || undefined,
          sortBy,
          page: hasLocalAttrFilter ? 1 : page,
          pageSize: hasLocalAttrFilter ? 60 : pageSize,
        });
        if (!active) return;
        const rawItems = Array.isArray(paged?.items) ? paged.items : [];
        const totalCount = Number(paged?.totalCount ?? rawItems.length);
        const totalPages = Math.max(1, Number(paged?.totalPages ?? Math.ceil(totalCount / pageSize)));
        setApiState({
          live: true,
          items: rawItems,
          totalCount,
          totalPages,
          error: '',
        });
      } catch (err) {
        if (!active) return;
        setApiState({
          live: false,
          items: [],
          totalCount: 0,
          totalPages: 1,
          error: err?.message || 'Không thể tải danh sách sản phẩm từ máy chủ Catalog.',
        });
      }
    })();
    return () => {
      active = false;
    };
  }, [
    activeOrg.organizationId,
    industryCode,
    matchedApiCategoryId,
    selectedBrandId,
    activePriceObj?.minPrice,
    activePriceObj?.maxPrice,
    searchQuery,
    sortBy,
    page,
    pageSize,
    hasLocalAttrFilter,
    reloadTick,
  ]);

  const orgSeed = useMemo(
    () => ORG_CATALOG_SEED.filter((p) => p.organizationId === activeOrg.organizationId),
    [activeOrg.organizationId]
  );

  const categoryOptions = (() => {
    if (apiCategories.length > 0) {
      const filtered = apiCategories.filter(
        (c) => (c.parentCategoryId || !apiCategories.some((x) => x.parentCategoryId === c.categoryId)) &&
          (!c.industryCode || c.industryCode === industryCode)
      );
      if (filtered.length > 0) {
        return filtered.slice(0, 12).map((c) => ({
          key: c.categoryName,
          label: c.categoryName,
          count: orgSeed.filter((p) => matchesCuratedCategory(p, c.categoryName)).length || null,
        }));
      }
    }
    const curated = industryCfg.quickNavCategories || [];
    if (curated.length > 0) {
      return curated.map((name) => ({
        key: name,
        label: name,
        count: orgSeed.filter((p) => matchesCuratedCategory(p, name)).length,
      }));
    }
    const counts = new Map();
    orgSeed.forEach((p) => {
      if (p.categoryName) counts.set(p.categoryName, (counts.get(p.categoryName) || 0) + 1);
    });
    return [...counts.entries()]
      .sort((a, b) => b[1] - a[1])
      .slice(0, 10)
      .map(([name, cnt]) => ({ key: name, label: name, count: cnt }));
  })();

  const brandOptions = (() => {
    const rawList =
      apiBrands.length > 0
        ? apiBrands.map((b) => ({ id: b.brandId || b.BrandId, name: String(b.brandName || b.BrandName || '').trim() }))
        : (() => {
            const m = new Map();
            orgSeed.forEach((p) => {
              if (p.brandName) m.set(p.brandId || p.brandName, String(p.brandName).trim());
            });
            return [...m.entries()].map(([id, name]) => ({ id, name }));
          })();

    // H7 (BUG-LIVE-007): Khử trùng lặp thương hiệu (case-insensitive) và lọc mã nội bộ (vd 02a1.Kingmax)
    const deduped = new Map();
    rawList.forEach((b) => {
      if (!b.name) return;
      if (/^\d{2}[a-z]\d\./i.test(b.name) || /^M\d{2}/i.test(b.name)) return;
      const key = b.name.toLowerCase();
      if (!deduped.has(key)) {
        deduped.set(key, b);
      }
    });
    return [...deduped.values()].sort((a, b) => a.name.localeCompare(b.name, 'vi'));
  })();

  const { displayedProducts, totalCount, totalPages } = (() => {
    const seedById = new Map(orgSeed.map((s) => [s.productId, s]));
    const activeAttrEntries = Object.entries(attrFilters).filter(([, v]) => Boolean(v));

    if (apiState.live) {
      let normalized = apiState.items.map((p) => {
        const id = p.productId || p.ProductId;
        const s = seedById.get(id);
        const minPrice = Number(p.minPrice ?? p.MinPrice ?? s?.minPrice ?? 0);
        const origPrice = Number(p.originalPrice ?? p.OriginalPrice ?? s?.originalPrice ?? p.maxPrice ?? p.MaxPrice ?? 0);
        const defVarId = p.defaultVariantId || p.DefaultVariantId || s?.defaultVariantId || s?.variants?.[0]?.variantId || id;
        return {
          productId: id,
          defaultVariantId: defVarId,
          organizationId: p.organizationId || activeOrg.organizationId,
          industryCode: p.industryCode || p.IndustryCode || s?.industryCode || industryCode,
          categoryName: p.categoryName || p.CategoryName || s?.categoryName || '',
          productCode: p.productCode || p.ProductCode,
          productName: p.productName || p.ProductName,
          sku: p.sku || p.SKU || s?.sku || p.productCode,
          brandName: p.brandName || p.BrandName || s?.brandName || '',
          baseUnitCode: p.baseUnitCode || p.BaseUnitCode || s?.baseUnitCode || 'PCS',
          lifecycleStatus: p.lifecycleStatus || p.LifecycleStatus || 'ACTIVE',
          storefrontVisibility: p.storefrontVisibility || p.StorefrontVisibility || 'PUBLISHED',
          minPrice,
          originalPrice: origPrice > minPrice ? origPrice : 0,
          rating: s?.rating ?? 4.8,
          soldCount: s?.soldCount ?? 50,
          warehouseRef: s?.warehouseRef || activeOrg.showrooms?.[0]?.code || 'HCM-MAIN',
          taxRate: s?.taxRate ?? (industryCode === 'IND-FNB' ? 8 : 10),
          attrs: s?.attrs || {},
          specs: s?.specs || {},
          colors: s?.colors,
          variants: s?.variants,
          primaryImageUrl: p.primaryImageUrl || p.PrimaryImageUrl || s?.primaryImageUrl || FALLBACK_IMG,
        };
      });

      if (activeAttrEntries.length > 0) {
        normalized = normalized.filter((item) =>
          activeAttrEntries.every(([k, v]) => matchesIndustryAttribute(item, k, v))
        );
        const tp = Math.max(1, Math.ceil(normalized.length / pageSize));
        const safePage = Math.min(page, tp);
        return {
          displayedProducts: normalized.slice((safePage - 1) * pageSize, safePage * pageSize),
          totalCount: normalized.length,
          totalPages: tp,
        };
      }

      return {
        displayedProducts: normalized,
        totalCount: apiState.totalCount,
        totalPages: apiState.totalPages,
      };
    }

    if (!allowOfflineFallback) {
      return {
        displayedProducts: [],
        totalCount: 0,
        totalPages: 1,
      };
    }

    const kwTokens = normalizeVi(searchQuery).split(/\s+/).filter(Boolean);
    const filtered = orgSeed.filter((p) => {
      if (selectedCategoryKey && !matchesCuratedCategory(p, selectedCategoryKey)) return false;
      if (selectedBrandId && (p.brandId || p.brandName) !== selectedBrandId) return false;
      if (activePriceObj?.minPrice !== undefined && p.minPrice < activePriceObj.minPrice) return false;
      if (activePriceObj?.maxPrice !== undefined && p.minPrice > activePriceObj.maxPrice) return false;
      if (activeAttrEntries.length > 0) {
        const attrOk = activeAttrEntries.every(([k, v]) => matchesIndustryAttribute(p, k, v));
        if (!attrOk) return false;
      }
      if (kwTokens.length > 0) {
        const hay = normalizeVi(`${p.productName} ${p.sku} ${p.brandName} ${p.productCode} ${p.categoryName || ''}`);
        if (!kwTokens.every((t) => hay.includes(t))) return false;
      }
      return true;
    });

    const sorted = [...filtered];
    if (sortBy === 'price_asc') sorted.sort((a, b) => a.minPrice - b.minPrice);
    else if (sortBy === 'price_desc') sorted.sort((a, b) => b.minPrice - a.minPrice);
    else if (sortBy === 'name_asc') sorted.sort((a, b) => a.productName.localeCompare(b.productName, 'vi'));
    else sorted.sort((a, b) => (b.soldCount || 0) - (a.soldCount || 0));

    const tp = Math.max(1, Math.ceil(sorted.length / pageSize));
    const safePage = Math.min(page, tp);
    return {
      displayedProducts: sorted.slice((safePage - 1) * pageSize, safePage * pageSize),
      totalCount: sorted.length,
      totalPages: tp,
    };
  })();

  const pageButtons = buildPageNumbers(page, totalPages);

  const handleResetFilters = () => {
    setScopedFilters({
      orgId: activeOrg.organizationId,
      categoryKey: '',
      brandId: '',
      priceRange: 'ALL',
      attrFilters: {},
      page: 1,
    });
    setSearchParams({});
  };

  const handleQuickAdd = (e, p) => {
    e.preventDefault();
    const firstVar = p.variants?.[0];
    const variantId = p.defaultVariantId || firstVar?.variantId || p.productId;
    addToCart({
      productRef: p.productId,
      variantRef: variantId,
      skuCode: firstVar?.sku || p.sku,
      name: p.productName,
      unitCode: p.baseUnitCode,
      warehouseRef: p.warehouseRef || activeOrg.showrooms?.[0]?.code || 'HCM-MAIN',
      taxRate: p.taxRate ?? (industryCode === 'IND-FNB' ? 8 : 10),
      price: firstVar?.price || p.minPrice,
      image: p.primaryImageUrl,
      qty: 1,
    });
    setToast(`Đã thêm "${p.productName}" vào giỏ hàng`);
    setTimeout(() => setToast(''), 2000);
  };

  const hasActiveFilters =
    Boolean(selectedCategoryKey) ||
    Boolean(selectedBrandId) ||
    priceRange !== 'ALL' ||
    Boolean(searchQuery) ||
    Object.values(attrFilters).some(Boolean);

  return (
    <div className="sf-page" style={{ gap: '1.25rem' }}>
      {apiState.error && (
        <div className="alert alert-danger" role="alert" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem' }}>
          <span>Không thể tải danh mục sản phẩm trực tuyến: {apiState.error}</span>
          <button type="button" className="btn-secondary btn-sm" onClick={() => setReloadTick((v) => v + 1)}>
            Thử lại
          </button>
        </div>
      )}
      <div className="page-header-actions">
        <div className="header-title">
          <h1 className="sf-display-title">
            {selectedCategoryKey
              ? selectedCategoryKey
              : `${industryCatalogInfo?.name || activeOrg.organizationName.split('—')[0].trim()}`}
          </h1>
          <p>
            {industryCatalogInfo?.workflowTag} · Tìm thấy{' '}
            <strong>{totalCount.toLocaleString('vi-VN')}</strong> sản phẩm chính hãng
            {searchQuery ? ` cho "${searchQuery}"` : ''}.
          </p>
        </div>
        <span className={`badge ${apiState.live ? 'badge-success' : 'badge-neutral'}`}>
          {apiState.live ? 'Dữ liệu trực tiếp SQL Server' : 'Danh mục cục bộ'}
        </span>
      </div>

      {toast && (
        <div className="alert-banner success">
          <CheckCircle size={16} /> <span>{toast}</span>
        </div>
      )}

      <div className="sf-catalog-layout">
        {/* Left Industry-Tailored Filter Sidebar */}
        <aside className="sf-filter-panel" aria-label="Bộ lọc sản phẩm chuyên ngành">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <strong style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', fontSize: '0.9rem' }}>
              <SlidersHorizontal size={16} className="text-primary" /> Bộ lọc {industryCatalogInfo?.shortName}
            </strong>
            {hasActiveFilters && (
              <button type="button" className="btn-text" style={{ fontSize: '0.78rem', padding: 0 }} onClick={handleResetFilters}>
                <RotateCcw size={13} /> Đặt lại
              </button>
            )}
          </div>

          {/* 1. Danh mục con trực quan (đặc biệt tiện cho Tạp hóa, PC, Điện máy, Vàng bạc) */}
          <div className="sf-filter-block">
            <div className="sf-filter-title">
              {industryCode === 'IND-FNB' ? 'Quầy hàng / Danh mục' : 'Danh mục sản phẩm'}
            </div>
            <button
              type="button"
              className={`sf-filter-option ${!selectedCategoryKey ? 'active' : ''}`}
              onClick={() => handleSelectCategory('')}
            >
              <span>Tất cả danh mục</span>
              <small>{orgSeed.length}</small>
            </button>
            {categoryOptions.map((c) => (
              <button
                key={c.key}
                type="button"
                className={`sf-filter-option ${selectedCategoryKey === c.key ? 'active' : ''}`}
                onClick={() => handleSelectCategory(c.key)}
              >
                <span>{c.label}</span>
                {c.count !== null && c.count > 0 && <small>{c.count}</small>}
              </button>
            ))}
          </div>

          {/* 2. Bộ lọc Thuộc tính Chuyên ngành thực tế từ INDUSTRY_CATALOG */}
          {(industryCatalogInfo?.filters || []).map((facet) => {
            const isSizeMatrix =
              (industryCode === 'IND-FOOTWEAR' || industryCode === 'IND-FASHION') && facet.key === 'size';
            return (
              <div key={facet.key} className="sf-filter-block">
                <div className="sf-filter-title">{facet.label}</div>
                {isSizeMatrix ? (
                  <div className="sf-size-matrix">
                    {facet.options.map((opt) => (
                      <button
                        key={opt}
                        type="button"
                        className={`sf-size-cell ${attrFilters[facet.key] === opt ? 'active' : ''}`}
                        onClick={() => handleToggleAttr(facet.key, opt)}
                      >
                        {opt}
                      </button>
                    ))}
                  </div>
                ) : (
                  facet.options.map((opt) => (
                    <button
                      key={opt}
                      type="button"
                      className={`sf-filter-option ${attrFilters[facet.key] === opt ? 'active' : ''}`}
                      onClick={() => handleToggleAttr(facet.key, opt)}
                    >
                      <span>{opt}</span>
                    </button>
                  ))
                )}
              </div>
            );
          })}

          {/* 3. Khoảng giá thực tế theo từng ngành */}
          <div className="sf-filter-block">
            <div className="sf-filter-title">Mức giá phù hợp</div>
            {priceOptions.map((pr) => (
              <button
                key={pr.id}
                type="button"
                className={`sf-filter-option ${priceRange === pr.id ? 'active' : ''}`}
                onClick={() => updateScoped({ priceRange: pr.id, page: 1 })}
              >
                <span>{pr.label}</span>
              </button>
            ))}
          </div>

          {/* 4. Thương hiệu */}
          {brandOptions.length > 1 && (
            <div className="sf-filter-block">
              <div className="sf-filter-title">Thương hiệu ({brandOptions.length})</div>
              <select
                className="filter-select"
                style={{ width: '100%' }}
                value={selectedBrandId}
                onChange={(e) => updateScoped({ brandId: e.target.value, page: 1 })}
              >
                <option value="">Tất cả thương hiệu</option>
                {brandOptions.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name}
                  </option>
                ))}
              </select>
            </div>
          )}
        </aside>

        {/* Right Catalog Grid */}
        <div>
          <div className="sf-catalog-toolbar">
            <span className="text-secondary" style={{ fontSize: '0.86rem' }}>
              Hiển thị <strong>{displayedProducts.length}</strong> /{' '}
              <strong>{totalCount.toLocaleString('vi-VN')}</strong> sản phẩm (Trang {page}/{totalPages})
            </span>

            <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
              <span className="text-muted" style={{ fontSize: '0.82rem' }}>
                Sắp xếp:
              </span>
              <select
                className="filter-select"
                value={sortBy}
                onChange={(e) => {
                  setSortBy(e.target.value);
                  updateScoped({ page: 1 });
                }}
              >
                <option value="newest">Nổi bật & Mới nhất</option>
                <option value="price_asc">Giá: Thấp đến Cao</option>
                <option value="price_desc">Giá: Cao đến Thấp</option>
                <option value="name_asc">Tên A → Z</option>
              </select>
            </div>
          </div>

          {displayedProducts.length === 0 ? (
            <div className="card empty-state">
              <h3>Chưa có sản phẩm phù hợp bộ lọc</h3>
              <p>Hãy thử nới lỏng khoảng giá, thuộc tính hoặc chọn lại danh mục khác.</p>
              <button type="button" className="btn-primary" onClick={handleResetFilters}>
                <RotateCcw size={15} /> Đặt lại tất cả bộ lọc
              </button>
            </div>
          ) : (
            <div className="sf-product-grid cols-3">
              {displayedProducts.map((product) => (
                <IndustryProductCard
                  key={product.productId}
                  product={product}
                  industryCode={industryCode}
                  onQuickAdd={handleQuickAdd}
                />
              ))}
            </div>
          )}

          {totalPages > 1 && (
            <nav className="sf-pagination" aria-label="Phân trang danh mục">
              <button
                type="button"
                className="sf-page-btn"
                disabled={page <= 1}
                onClick={() => updateScoped({ page: Math.max(1, page - 1) })}
              >
                <ChevronLeft size={16} />
              </button>
              {pageButtons.map((btn, idx) =>
                btn === '...' ? (
                  <span key={`ellipsis-${idx}`} className="text-muted" style={{ padding: '0 0.35rem' }}>
                    …
                  </span>
                ) : (
                  <button
                    key={btn}
                    type="button"
                    className={`sf-page-btn ${btn === page ? 'active' : ''}`}
                    onClick={() => updateScoped({ page: btn })}
                  >
                    {btn}
                  </button>
                )
              )}
              <button
                type="button"
                className="sf-page-btn"
                disabled={page >= totalPages}
                onClick={() => updateScoped({ page: Math.min(totalPages, page + 1) })}
              >
                <ChevronRight size={16} />
              </button>
            </nav>
          )}
        </div>
      </div>
    </div>
  );
}

export default ProductListingPage;
