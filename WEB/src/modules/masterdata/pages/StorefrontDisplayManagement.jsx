import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  ArrowDown,
  ArrowUp,
  CheckCircle,
  ExternalLink,
  Eye,
  LayoutTemplate,
  Lock,
  Monitor,
  Package,
  RefreshCw,
  Save,
  Smartphone,
  Sparkles,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { catalogService } from '../../../services/catalogService';
import { v17Service } from '../../../services/v17Service';
import { ORG_CATALOG_SEED } from '../../../data/organizationsConfig';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { getIndustryMasterConfig } from '../../../utils/masterDataIndustryConfig';
import {
  extractPublicDisplaySpecs,
  getRichProfileTemplate,
  parseProductSpecificationsEnvelope,
  serializeProductSpecificationsEnvelope,
} from '../../../utils/productRichProfile';
import {
  STOREFRONT_LAYOUT_PRESETS,
  STOREFRONT_SECTION_META,
  getDefaultStorefrontDisplayConfig,
  loadStorefrontDisplayConfig,
  writeLocalStorefrontConfig,
} from '../../../utils/storefrontDisplayConfig';
import RichProductContentEditor from '../components/RichProductContentEditor';
import {
  PoliciesSection,
  RepeatingTablesSection,
  RichStoryRenderer,
  SizeGuideSection,
  SpecsGroupsSection,
} from '../../shop/components/RichProductSections';
import '../../shop/StorefrontShop.css';

const PRODUCT_OVERRIDE_PREFIX = 'erp_elite_product_rich_override_v1';

function readLocalProductOverride(productId) {
  if (!productId || typeof localStorage === 'undefined') return null;
  try {
    const raw = localStorage.getItem(`${PRODUCT_OVERRIDE_PREFIX}:${productId}`);
    return raw ? JSON.parse(raw) : null;
  } catch {
    return null;
  }
}

function writeLocalProductOverride(productId, payload) {
  if (!productId || typeof localStorage === 'undefined') return;
  try {
    localStorage.setItem(`${PRODUCT_OVERRIDE_PREFIX}:${productId}`, JSON.stringify(payload));
  } catch {
    // ignore
  }
}

function StorefrontDisplayManagement() {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const industryCode = activeOrg?.primaryIndustryCode || 'IND-PC';
  const indMasterCfg = useMemo(() => getIndustryMasterConfig(industryCode), [industryCode]);

  const [activeTab, setActiveTab] = useState('layout'); // layout | content | preview
  const [displayConfig, setDisplayConfig] = useState(() => getDefaultStorefrontDisplayConfig(industryCode));
  const [configSource, setConfigSource] = useState('default');
  const [savingConfig, setSavingConfig] = useState(false);
  const [feedback, setFeedback] = useState(null);

  // Danh sách sản phẩm để biên tập nội dung Storefront
  const [products, setProducts] = useState([]);
  const [selectedProductId, setSelectedProductId] = useState('');
  const [selectedProduct, setSelectedProduct] = useState(null);
  const [productFlatSpecs, setProductFlatSpecs] = useState({});
  const [productDescription, setProductDescription] = useState('');
  const [productRichProfile, setProductRichProfile] = useState(() => getRichProfileTemplate(industryCode));
  const [savingProduct, setSavingProduct] = useState(false);
  const [previewViewport, setPreviewViewport] = useState('desktop'); // desktop | mobile
  // V17.0 Multi-Theme Marketplace & Headless Storefront State
  const [themeCatalog, setThemeCatalog] = useState([]);
  const [storefrontMeta, setStorefrontMeta] = useState(null);
  const [generatedApiKey, setGeneratedApiKey] = useState('');

  const loadThemeStudio = useCallback(async () => {
    try {
      const [catRes, sfRes] = await Promise.all([
        v17Service.getTenantThemeCatalog(),
        v17Service.getMyStorefront(),
      ]);
      setThemeCatalog(Array.isArray(catRes?.data) ? catRes.data : []);
      setStorefrontMeta(sfRes?.data?.storefront || null);
    } catch {
      /* fallback */
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadThemeStudio(); }, 0);
    return () => clearTimeout(t);
  }, [loadThemeStudio]);

  const handleApplyTheme = async (themeCode, modeOverride = null, rotateKey = false) => {
    try {
      const res = await v17Service.updateMyStorefront({
        activeThemeCode: themeCode || undefined,
        storefrontMode: modeOverride || undefined,
        rotateHeadlessApiKey: rotateKey,
      });
      if (res?.data?.generatedHeadlessApiKey) setGeneratedApiKey(res.data.generatedHeadlessApiKey);
      setFeedback({ type: 'success', text: rotateKey ? 'Đã cấp Headless Storefront API Key mới (chỉ hiện 1 lần).' : `Đã kích hoạt giao diện Storefront "${themeCode || modeOverride}" độc lập cho doanh nghiệp.` });
      await loadThemeStudio();
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Cập nhật Theme Storefront thất bại.' });
    }
  };

  const loadConfigAndProducts = useCallback(async () => {
    const loaded = await loadStorefrontDisplayConfig(
      activeOrgId,
      industryCode,
      (orgId, ind) => catalogService.getStorefrontDisplayConfig(orgId, ind)
    );
    setDisplayConfig(loaded.config);
    setConfigSource(loaded.source);

    try {
      const paged = await catalogService.getProductsPaged({
        industryCode,
        page: 1,
        pageSize: 40,
      });
      const liveItems = Array.isArray(paged?.items) ? paged.items : [];
      if (liveItems.length > 0) {
        setProducts(liveItems);
        setSelectedProductId((prev) => prev || liveItems[0].productId || liveItems[0].ProductId);
        return;
      }
    } catch {
      // Fallback sang dữ liệu seed cục bộ theo ngành
    }

    const seedItems = ORG_CATALOG_SEED.filter((p) => p.organizationId === activeOrgId);
    const list = seedItems.length > 0 ? seedItems : ORG_CATALOG_SEED.slice(0, 12);
    setProducts(list);
    setSelectedProductId((prev) => prev || list[0]?.productId || '');
  }, [activeOrgId, industryCode]);

  useEffect(() => {
    loadConfigAndProducts();
  }, [loadConfigAndProducts]);

  // Nạp dữ liệu sản phẩm đang chọn vào Studio biên tập
  useEffect(() => {
    if (!selectedProductId || products.length === 0) return;
    const found = products.find((p) => (p.productId || p.ProductId) === selectedProductId) || products[0];
    if (!found) return;

    const pid = found.productId || found.ProductId;
    const pname = found.productName || found.ProductName || '';
    setSelectedProduct(found);

    const localOverride = readLocalProductOverride(pid);
    const { flatSpecs, richProfile } = parseProductSpecificationsEnvelope(
      localOverride?.specificationsJson || found.specificationsJson || found.SpecificationsJson
    );
    const fallbackSpecs = Object.keys(flatSpecs).length > 0 ? flatSpecs : (found.specs || {});
    setProductFlatSpecs(fallbackSpecs);
    setProductDescription(localOverride?.description ?? found.description ?? found.Description ?? '');

    const hasCustom =
      richProfile.richBlocks.length > 0 ||
      richProfile.repeatingTables.length > 0 ||
      richProfile.highlights.length > 0 ||
      richProfile.galleryImages.length > 0;
    setProductRichProfile(hasCustom ? richProfile : getRichProfileTemplate(industryCode, pname));
  }, [selectedProductId, products, industryCode]);

  const handleSaveDisplayConfig = async () => {
    setSavingConfig(true);
    setFeedback(null);
    const normalized = writeLocalStorefrontConfig(activeOrgId, industryCode, displayConfig);
    setDisplayConfig(normalized);

    try {
      await catalogService.saveStorefrontDisplayConfig({
        organizationId: activeOrgId,
        industryCode,
        configJson: JSON.stringify(normalized),
      });
      setConfigSource('api');
      setFeedback({
        type: 'success',
        text: `Đã lưu & xuất bản cấu hình hiển thị Storefront ngành ${indMasterCfg.industryName} lên ProductService.`,
      });
    } catch (err) {
      setConfigSource('local');
      setFeedback({
        type: 'success',
        text: `Đã áp dụng cấu hình hiển thị Storefront tức thì trên trình duyệt (chưa đồng bộ DB: ${err.message || 'API/Migration chưa sẵn sàng'}).`,
      });
    } finally {
      setSavingConfig(false);
    }
  };

  const handleSaveProductStorefrontContent = async () => {
    if (!selectedProduct) return;
    const pid = selectedProduct.productId || selectedProduct.ProductId;
    const specsJson = serializeProductSpecificationsEnvelope(productFlatSpecs, productRichProfile);
    setSavingProduct(true);
    setFeedback(null);

    writeLocalProductOverride(pid, {
      specificationsJson: specsJson,
      description: productDescription,
      updatedAt: new Date().toISOString(),
    });

    try {
      if (selectedProduct.categoryId || selectedProduct.CategoryId) {
        await catalogService.updateProduct(pid, {
          productName: selectedProduct.productName || selectedProduct.ProductName,
          categoryId: selectedProduct.categoryId || selectedProduct.CategoryId,
          brandId: selectedProduct.brandId || selectedProduct.BrandId || null,
          baseUnitId: selectedProduct.baseUnitId || selectedProduct.BaseUnitId || null,
          sku: selectedProduct.sku || selectedProduct.SKU || selectedProduct.productCode || selectedProduct.ProductCode,
          barcode: selectedProduct.barcode || selectedProduct.Barcode || null,
          manufacturerPartNo: selectedProduct.manufacturerPartNo || selectedProduct.ManufacturerPartNo || null,
          inventoryTrackingType: selectedProduct.inventoryTrackingType || selectedProduct.InventoryTrackingType || 'STANDARD',
          warrantyMonths: Number(selectedProduct.warrantyMonths ?? selectedProduct.WarrantyMonths ?? 12),
          warrantyType: selectedProduct.warrantyType || selectedProduct.WarrantyType || 'MANUFACTURER',
          reorderPoint: Number(selectedProduct.reorderPoint ?? selectedProduct.ReorderPoint ?? 5),
          specificationsJson: specsJson,
          description: productDescription.trim() || null,
          isActive: selectedProduct.isActive ?? selectedProduct.IsActive ?? true,
          isSellable: true,
          isPurchasable: true,
        });
      }
      setFeedback({
        type: 'success',
        text: `Đã lưu nội dung hiển thị Storefront cho "${selectedProduct.productName || selectedProduct.ProductName}".`,
      });
    } catch (err) {
      setFeedback({
        type: 'success',
        text: `Đã lưu bản xem trước & đồng bộ cục bộ Storefront cho "${selectedProduct.productName || selectedProduct.ProductName}" (${err.message || 'dữ liệu mẫu cục bộ'}).`,
      });
    } finally {
      setSavingProduct(false);
    }
  };

  const toggleSection = (key) => {
    setDisplayConfig((prev) => ({
      ...prev,
      sections: { ...prev.sections, [key]: !prev.sections[key], exposeInternalWarehouseBin: false },
    }));
  };

  const moveSectionOrder = (idx, dir) => {
    setDisplayConfig((prev) => {
      const target = idx + dir;
      if (target < 0 || target >= prev.sectionOrder.length) return prev;
      const next = [...prev.sectionOrder];
      const tmp = next[idx];
      next[idx] = next[target];
      next[target] = tmp;
      return { ...prev, sectionOrder: next };
    });
  };

  const toggleSpecVisibility = (specKey) => {
    setDisplayConfig((prev) => {
      const hidden = new Set(prev.hiddenSpecKeys || []);
      if (hidden.has(specKey)) hidden.delete(specKey);
      else hidden.add(specKey);
      return { ...prev, hiddenSpecKeys: [...hidden] };
    });
  };

  const previewData = useMemo(() => {
    const pid = selectedProduct?.productId || selectedProduct?.ProductId || 'preview';
    const pname = selectedProduct?.productName || selectedProduct?.ProductName || 'Sản phẩm mẫu';
    const price = Number(selectedProduct?.minPrice ?? selectedProduct?.MinPrice ?? 15990000);
    const specsJson = serializeProductSpecificationsEnvelope(productFlatSpecs, productRichProfile);
    const extracted = extractPublicDisplaySpecs({
      specificationsJson: specsJson,
      seedSpecs: selectedProduct?.specs || {},
      schemaFields: indMasterCfg.product.defaultAttributes,
      hiddenSpecKeys: displayConfig.hiddenSpecKeys,
      publicSpecKeys: displayConfig.publicSpecKeys,
    });
    const imgs = (productRichProfile.galleryImages || []).map((i) => i.url).filter(Boolean);
    if (imgs.length === 0 && (selectedProduct?.primaryImageUrl || selectedProduct?.PrimaryImageUrl)) {
      imgs.push(selectedProduct.primaryImageUrl || selectedProduct.PrimaryImageUrl);
    }
    return {
      productId: pid,
      productName: pname,
      sku: selectedProduct?.sku || selectedProduct?.SKU || selectedProduct?.productCode || 'SKU-DEMO',
      price,
      images: imgs,
      specs: extracted.specs,
      richProfile: extracted.richProfile,
    };
  }, [selectedProduct, productFlatSpecs, productRichProfile, indMasterCfg.product.defaultAttributes, displayConfig]);

  const handleSaveLayoutDraft = async () => {
    setSavingConfig(true);
    setFeedback(null);
    try {
      await v17Service.saveLayoutDraft({
        pageType: 'HOME',
        blocksJson: JSON.stringify(displayConfig),
        designTokensJson: JSON.stringify({ primary: '#1d4ed8' }),
      });
      setFeedback({ type: 'success', text: 'Đã lưu bản nháp bố cục (Draft) lên Storefront Engine.' });
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Lưu bản nháp bố cục thất bại.' });
    } finally {
      setSavingConfig(false);
    }
  };

  const handlePublishLayout = async () => {
    setSavingConfig(true);
    setFeedback(null);
    try {
      await v17Service.publishLayout('HOME');
      setFeedback({ type: 'success', text: 'Đã xuất bản bố cục (Publish) thành công lên Storefront trực tuyến.' });
      await loadThemeStudio();
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Xuất bản bố cục thất bại.' });
    } finally {
      setSavingConfig(false);
    }
  };

  const handleRollbackLayout = () => {
    const defaults = getDefaultStorefrontDisplayConfig(industryCode);
    setDisplayConfig(defaults);
    setFeedback({ type: 'info', text: 'Đã khôi phục (Rollback) cấu hình hiển thị về chuẩn mặc định ngành. Nhấn Lưu nháp hoặc Xuất bản để áp dụng.' });
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1 style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <LayoutTemplate size={24} className="text-primary" /> Quản lý Hiển thị Thông tin trên Storefront
          </h1>
          <p>
            Điều phối nội dung hiển thị trên trang chi tiết sản phẩm (PDP) cho <strong>{activeOrg?.organizationName}</strong> ({indMasterCfg.industryName}):
            bố cục chuẩn Tin Học Ngôi Sao / Shopee / Huy Thanh, nhiều ảnh sản phẩm, bảng thông số lặp và bài viết có ảnh xen kẽ.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${configSource === 'api' ? 'badge-success' : 'badge-info'}`}>
            Nguồn cấu hình: {configSource === 'api' ? 'Live ProductService' : configSource === 'local' ? 'Đồng bộ cục bộ' : 'Mặc định ngành'}
          </span>
          <button type="button" className="btn-outline" onClick={loadConfigAndProducts}>
            <RefreshCw size={15} /> Làm mới
          </button>
          <button type="button" className="btn-outline" onClick={handleSaveLayoutDraft} disabled={savingConfig}>
            Lưu nháp (Draft)
          </button>
          <button type="button" className="btn-outline" onClick={handlePublishLayout} disabled={savingConfig}>
            Xuất bản (Publish)
          </button>
          <button type="button" className="btn-outline" onClick={handleRollbackLayout} disabled={savingConfig}>
            Khôi phục (Rollback)
          </button>
          <button type="button" className="btn-primary" onClick={handleSaveDisplayConfig} disabled={savingConfig}>
            <Save size={15} /> {savingConfig ? 'Đang xuất bản...' : 'Lưu & Xuất bản cấu hình'}
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="tabs-bar">
        <button type="button" className={`tab-btn ${activeTab === 'layout' ? 'active' : ''}`} onClick={() => setActiveTab('layout')}>
          <LayoutTemplate size={15} /> 1. Bố cục & Khối hiển thị theo ngành
        </button>
        <button type="button" className={`tab-btn ${activeTab === 'content' ? 'active' : ''}`} onClick={() => setActiveTab('content')}>
          <Package size={15} /> 2. Biên tập nội dung chi tiết từng sản phẩm
        </button>
        <button type="button" className={`tab-btn ${activeTab === 'preview' ? 'active' : ''}`} onClick={() => setActiveTab('preview')}>
          <Eye size={15} /> 3. Xem trước trực tiếp Storefront PDP
        </button>
        <button type="button" className={`tab-btn ${activeTab === 'themes' ? 'active' : ''}`} onClick={() => setActiveTab('themes')}>
          <Sparkles size={15} /> 4. Kho Multi-Theme &amp; Headless API ({themeCatalog.length})
        </button>
      </div>

      {activeTab === 'themes' && (
        <div style={{ display: 'grid', gap: '1rem', marginTop: '0.75rem' }}>
          <div className="card" style={{ padding: '1rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
            <div>
              <strong>Giao diện đang kích hoạt:</strong> <code>{storefrontMeta?.ActiveThemeCode || storefrontMeta?.activeThemeCode || 'Mặc định ngành'}</code>{' '}
              · <strong>Chế độ:</strong> <span className="badge badge-info">{storefrontMeta?.StorefrontMode || storefrontMeta?.storefrontMode || 'ECOMMERCE'}</span>
            </div>
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              <button type="button" className="btn-secondary btn-sm" onClick={() => handleApplyTheme(null, 'SHOWCASE_CATALOG', false)}>Chế độ Trưng bày (Showcase)</button>
              <button type="button" className="btn-secondary btn-sm" onClick={() => handleApplyTheme(null, 'ECOMMERCE', false)}>Chế độ E-Commerce (Giỏ hàng)</button>
              <button type="button" className="btn-primary btn-sm" onClick={() => handleApplyTheme(null, null, true)}>Tạo Headless API Key (Custom Web)</button>
            </div>
          </div>
          {generatedApiKey && (
            <div className="alert alert-success">
              <strong>Headless Storefront API Key (sao chép ngay, chỉ hiện 1 lần):</strong> <code>{generatedApiKey}</code>
            </div>
          )}
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: '0.9rem' }}>
            {themeCatalog.map((t) => {
              const code = t.ThemeCode || t.themeCode;
              const isCurrent = code === (storefrontMeta?.ActiveThemeCode || storefrontMeta?.activeThemeCode);
              return (
                <div key={code} className="card" style={{ padding: '1rem', display: 'grid', gap: '0.5rem', border: isCurrent ? '2px solid var(--primary)' : undefined }}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong>{t.ThemeName || t.themeName}</strong>
                    <span className="badge badge-secondary">{t.PricingTier || t.pricingTier}</span>
                  </div>
                  <code style={{ fontSize: '0.76rem' }}>{code}</code>
                  <p className="text-muted" style={{ fontSize: '0.82rem', margin: 0 }}>{t.Description || t.description}</p>
                  <button type="button" className={isCurrent ? 'btn-secondary btn-sm' : 'btn-primary btn-sm'} disabled={isCurrent} onClick={() => handleApplyTheme(code, null, false)}>
                    {isCurrent ? 'Đang sử dụng' : 'Áp dụng giao diện này'}
                  </button>
                </div>
              );
            })}
          </div>
        </div>
      )}

      {/* TAB 1: CẤU HÌNH BỐ CỤC & QUY TẮC HIỂN THỊ */}
      {activeTab === 'layout' && (
        <div style={{ display: 'grid', gap: '1.15rem' }}>
          {/* Chọn phong cách PDP */}
          <div className="card" style={{ display: 'grid', gap: '0.85rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
              <h3 style={{ margin: 0 }}>Phong cách trang chi tiết sản phẩm (PDP Preset)</h3>
              <button
                type="button"
                className="btn-outline btn-sm"
                onClick={() => setDisplayConfig(getDefaultStorefrontDisplayConfig(industryCode))}
              >
                <Sparkles size={13} /> Khôi phục mặc định ngành {indMasterCfg.industryName}
              </button>
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))', gap: '0.75rem' }}>
              {STOREFRONT_LAYOUT_PRESETS.map((preset) => {
                const active = displayConfig.layoutPreset === preset.code;
                const recommended = preset.recommendedFor.includes(industryCode);
                return (
                  <button
                    key={preset.code}
                    type="button"
                    className={`sf-choice-card ${active ? 'active' : ''}`}
                    onClick={() => setDisplayConfig((prev) => ({ ...prev, layoutPreset: preset.code }))}
                  >
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6, width: '100%' }}>
                      <strong style={{ fontSize: '0.88rem' }}>{preset.name}</strong>
                      {recommended && <span className="badge badge-success" style={{ fontSize: '0.68rem' }}>Khuyên dùng</span>}
                    </div>
                    <span className="text-secondary" style={{ fontSize: '0.78rem', lineHeight: 1.45 }}>
                      {preset.description}
                    </span>
                  </button>
                );
              })}
            </div>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(340px, 1fr))', gap: '1.15rem' }}>
            {/* Bật/tắt các khối thông tin */}
            <div className="card" style={{ display: 'grid', gap: '0.75rem' }}>
              <h3 style={{ margin: 0 }}>Kiểm soát khối thông tin hiển thị trên Storefront</h3>
              <div style={{ display: 'grid', gap: '0.5rem', fontSize: '0.85rem' }}>
                {[
                  { key: 'showBreadcrumb', label: 'Thanh Breadcrumb danh mục sản phẩm' },
                  { key: 'showSkuAndMpn', label: 'Mã SKU / Model Part (MPN) / Mã kiểm định' },
                  { key: 'showGalleryThumbnails', label: 'Thư viện nhiều ảnh thu nhỏ (Thumbnails)' },
                  { key: 'showGalleryCaptions', label: 'Chú thích góc chụp & thẻ ảnh (Cận cảnh / Hộp)' },
                  { key: 'showGalleryLightbox', label: 'Phóng to toàn màn hình khi bấm vào ảnh (Lightbox)' },
                  { key: 'showHighlights', label: 'Hộp Điểm nổi bật (Highlights) ngay vùng Buy Box' },
                  { key: 'showQuickSpecs', label: 'Tóm tắt thông số nhanh cạnh nút Mua hàng' },
                  { key: 'showBranchAvailability', label: 'Tình trạng sẵn hàng tại Showroom (Click & Collect)' },
                  { key: 'showRepeatingTables', label: 'Bảng chi tiết lặp (Linh kiện PC / Danh sách Đá tấm)' },
                  { key: 'showSpecGroups', label: 'Bảng thông số kỹ thuật phân nhóm đầy đủ' },
                  { key: 'showRichDescription', label: 'Bài mô tả chi tiết có hình ảnh xen kẽ' },
                  { key: 'showSizeGuide', label: 'Bảng hướng dẫn chọn Size / Đo ni tay' },
                  { key: 'showWarrantyPolicy', label: 'Chính sách bảo hành, đổi trả & bảo quản' },
                  { key: 'showReviewsQa', label: 'Mục Đánh giá & Tư vấn Hỏi đáp (Q&A)' },
                ].map((item) => (
                  <label key={item.key} style={{ display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}>
                    <input
                      type="checkbox"
                      checked={Boolean(displayConfig.sections?.[item.key])}
                      onChange={() => toggleSection(item.key)}
                    />
                    <span>{item.label}</span>
                  </label>
                ))}
              </div>

              <div
                className="surface-muted"
                style={{ padding: '0.7rem 0.85rem', borderRadius: 8, display: 'flex', gap: 8, alignItems: 'flex-start', fontSize: '0.78rem' }}
              >
                <Lock size={15} className="text-warning" style={{ flexShrink: 0, marginTop: 2 }} />
                <div>
                  <strong>Ràng buộc bảo mật tự động (Fail-Closed):</strong> Vị trí kệ / ngăn / két sắt trong kho (<code>LocationCode</code>) và Giá vốn (<code>CostPrice / AvgCost</code>) bị khóa ẩn hoàn toàn khỏi Storefront công khai.
                </div>
              </div>
            </div>

            {/* Thứ tự khối chi tiết & Quyền hiển thị từng trường thông số */}
            <div style={{ display: 'grid', gap: '1rem', alignContent: 'start' }}>
              <div className="card" style={{ display: 'grid', gap: '0.75rem' }}>
                <h3 style={{ margin: 0 }}>Thứ tự sắp xếp các khối nội dung chi tiết</h3>
                <div style={{ display: 'grid', gap: 6 }}>
                  {displayConfig.sectionOrder.map((secKey, idx) => {
                    const meta = STOREFRONT_SECTION_META.find((m) => m.key === secKey);
                    return (
                      <div
                        key={secKey}
                        className="surface-muted"
                        style={{
                          padding: '0.55rem 0.75rem',
                          borderRadius: 6,
                          display: 'flex',
                          justifyContent: 'space-between',
                          alignItems: 'center',
                          fontSize: '0.84rem',
                        }}
                      >
                        <span>
                          <strong>{idx + 1}.</strong> {meta?.label || secKey}
                        </span>
                        <div style={{ display: 'inline-flex', gap: 4 }}>
                          <button type="button" className="btn-icon-sm" disabled={idx === 0} onClick={() => moveSectionOrder(idx, -1)}>
                            <ArrowUp size={13} />
                          </button>
                          <button
                            type="button"
                            className="btn-icon-sm"
                            disabled={idx === displayConfig.sectionOrder.length - 1}
                            onClick={() => moveSectionOrder(idx, 1)}
                          >
                            <ArrowDown size={13} />
                          </button>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>

              <div className="card" style={{ display: 'grid', gap: '0.75rem' }}>
                <h3 style={{ margin: 0 }}>Chọn thuộc tính ngành được phép công khai</h3>
                <p className="text-muted" style={{ margin: 0, fontSize: '0.78rem' }}>
                  Bỏ chọn những thuộc tính bạn chỉ muốn lưu quản trị nội bộ, không hiển thị lên Storefront.
                </p>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(190px, 1fr))', gap: 6, fontSize: '0.83rem' }}>
                  {(indMasterCfg.product.defaultAttributes || []).map((attr) => {
                    const isHidden = (displayConfig.hiddenSpecKeys || []).includes(attr.key);
                    return (
                      <label
                        key={attr.key}
                        className="surface-muted"
                        style={{ padding: '0.45rem 0.65rem', borderRadius: 6, display: 'flex', alignItems: 'center', gap: 8, cursor: 'pointer' }}
                      >
                        <input type="checkbox" checked={!isHidden} onChange={() => toggleSpecVisibility(attr.key)} />
                        <span>{attr.label}</span>
                      </label>
                    );
                  })}
                </div>
              </div>
            </div>
          </div>

          {/* Tùy chỉnh tiêu đề & thông điệp hiển thị */}
          <div className="card" style={{ display: 'grid', gap: '0.75rem' }}>
            <h3 style={{ margin: 0 }}>Tùy chỉnh Tiêu đề các mục & Dải cam kết Storefront</h3>
            <div className="input-group-grid">
              <div className="input-field">
                <label>Tiêu đề khối Điểm nổi bật</label>
                <input
                  value={displayConfig.labels.highlightsTitle}
                  onChange={(e) => setDisplayConfig((p) => ({ ...p, labels: { ...p.labels, highlightsTitle: e.target.value } }))}
                />
              </div>
              <div className="input-field">
                <label>Tiêu đề mục Thông số kỹ thuật</label>
                <input
                  value={displayConfig.labels.specsSectionTitle}
                  onChange={(e) => setDisplayConfig((p) => ({ ...p, labels: { ...p.labels, specsSectionTitle: e.target.value } }))}
                />
              </div>
              <div className="input-field">
                <label>Tiêu đề mục Bài mô tả chi tiết</label>
                <input
                  value={displayConfig.labels.descriptionSectionTitle}
                  onChange={(e) => setDisplayConfig((p) => ({ ...p, labels: { ...p.labels, descriptionSectionTitle: e.target.value } }))}
                />
              </div>
              <div className="input-field">
                <label>Dải cam kết tin cậy (Trust Ribbon)</label>
                <input
                  value={displayConfig.labels.trustRibbonText}
                  onChange={(e) => setDisplayConfig((p) => ({ ...p, labels: { ...p.labels, trustRibbonText: e.target.value } }))}
                />
              </div>
            </div>
          </div>
        </div>
      )}

      {/* TAB 2: STUDIO BIÊN TẬP NỘI DUNG TỪNG SẢN PHẨM */}
      {activeTab === 'content' && (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <div className="card" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'end', flexWrap: 'wrap', gap: 12 }}>
            <div className="input-field" style={{ flex: 1, minWidth: 280 }}>
              <label>Chọn sản phẩm cần biên tập thông tin hiển thị Storefront ({products.length} sản phẩm)</label>
              <select value={selectedProductId} onChange={(e) => setSelectedProductId(e.target.value)}>
                {products.map((p) => {
                  const id = p.productId || p.ProductId;
                  const code = p.productCode || p.ProductCode;
                  const name = p.productName || p.ProductName;
                  return (
                    <option key={id} value={id}>
                      [{code}] {name}
                    </option>
                  );
                })}
              </select>
            </div>
            <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              <button type="button" className="btn-outline" onClick={() => setActiveTab('preview')}>
                <Eye size={15} /> Xem trước PDP
              </button>
              <button
                type="button"
                className="btn-primary"
                onClick={handleSaveProductStorefrontContent}
                disabled={savingProduct || !selectedProduct}
              >
                <Save size={15} /> {savingProduct ? 'Đang lưu...' : 'Lưu nội dung sản phẩm'}
              </button>
            </div>
          </div>

          <div className="card" style={{ display: 'grid', gap: '0.8rem' }}>
            <div className="input-group-grid">
              <div className="input-field">
                <label>Nhãn nổi bật trên trang sản phẩm (Storefront Badge)</label>
                <input
                  value={productRichProfile.storefrontMeta?.badgeText || ''}
                  onChange={(e) =>
                    setProductRichProfile((prev) => ({
                      ...prev,
                      storefrontMeta: { ...prev.storefrontMeta, badgeText: e.target.value },
                    }))
                  }
                  placeholder="VD: PC Lắp Sẵn · Bảo Hành Từng Linh Kiện / Kim Cương GIA 14K"
                />
              </div>
              <div className="input-field">
                <label>Trạng thái hiển thị Storefront</label>
                <select
                  value={productRichProfile.storefrontMeta?.showOnStorefront === false ? '0' : '1'}
                  onChange={(e) =>
                    setProductRichProfile((prev) => ({
                      ...prev,
                      storefrontMeta: { ...prev.storefrontMeta, showOnStorefront: e.target.value === '1' },
                    }))
                  }
                >
                  <option value="1">Hiển thị công khai trên Storefront</option>
                  <option value="0">Tạm ẩn khỏi Storefront (chỉ bán POS nội bộ)</option>
                </select>
              </div>
            </div>
            <div className="input-field">
              <label>Đoạn mở đầu mô tả ngắn</label>
              <textarea
                rows={2}
                value={productDescription}
                onChange={(e) => setProductDescription(e.target.value)}
                placeholder="Tóm tắt ngắn gọn ưu điểm chính của sản phẩm..."
              />
            </div>
          </div>

          <RichProductContentEditor
            richProfile={productRichProfile}
            onChange={setProductRichProfile}
            industryCode={industryCode}
            productName={selectedProduct?.productName || selectedProduct?.ProductName || ''}
          />
        </div>
      )}

      {/* TAB 3: XEM TRƯỚC TRỰC TIẾP STOREFRONT PDP */}
      {activeTab === 'preview' && (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <div className="card" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
              <strong>Xem trước Storefront PDP:</strong>
              <span className="badge badge-primary">{displayConfig.layoutPreset}</span>
              <span className="text-muted" style={{ fontSize: '0.82rem' }}>{previewData.productName}</span>
            </div>
            <div style={{ display: 'flex', gap: 8, alignItems: 'center' }}>
              <button
                type="button"
                className={`btn-sm ${previewViewport === 'desktop' ? 'btn-primary' : 'btn-outline'}`}
                onClick={() => setPreviewViewport('desktop')}
              >
                <Monitor size={14} /> Desktop
              </button>
              <button
                type="button"
                className={`btn-sm ${previewViewport === 'mobile' ? 'btn-primary' : 'btn-outline'}`}
                onClick={() => setPreviewViewport('mobile')}
              >
                <Smartphone size={14} /> Mobile
              </button>
              {previewData.productId && previewData.productId !== 'preview' && (
                <Link to={`/products/${previewData.productId}`} className="btn-outline btn-sm" target="_blank" rel="noreferrer">
                  <ExternalLink size={14} /> Mở trang thực tế
                </Link>
              )}
            </div>
          </div>

          <div
            className="card"
            style={{
              margin: '0 auto',
              width: '100%',
              maxWidth: previewViewport === 'mobile' ? 430 : '100%',
              padding: previewViewport === 'mobile' ? '1rem' : '1.5rem',
              display: 'grid',
              gap: '1.25rem',
              border: '2px dashed var(--primary-border)',
            }}
          >
            {/* Preview Header + Buy Box */}
            <div style={{ display: 'grid', gridTemplateColumns: previewViewport === 'mobile' ? '1fr' : '1fr 1.15fr', gap: '1.25rem', alignItems: 'start' }}>
              <div style={{ display: 'grid', gap: 8 }}>
                <div style={{ height: 280, background: '#fff', border: '1px solid var(--border-subtle)', borderRadius: 10, padding: 12, display: 'grid', placeItems: 'center' }}>
                  {previewData.images[0] ? (
                    <img src={previewData.images[0]} alt={previewData.productName} style={{ maxHeight: '100%', maxWidth: '100%', objectFit: 'contain' }} />
                  ) : (
                    <span className="text-muted">Chưa có ảnh sản phẩm</span>
                  )}
                </div>
                {displayConfig.sections.showGalleryThumbnails && previewData.images.length > 1 && (
                  <div className="sf-thumbs">
                    {previewData.images.map((url, idx) => (
                      <div key={idx} className={`sf-thumb-btn ${idx === 0 ? 'active' : ''}`}>
                        <img src={url} alt={`Thumb ${idx + 1}`} />
                      </div>
                    ))}
                  </div>
                )}
              </div>

              <div style={{ display: 'grid', gap: '0.75rem' }}>
                {displayConfig.sections.showSkuAndMpn && (
                  <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', alignItems: 'center' }}>
                    <span className="badge badge-info">SKU: {previewData.sku}</span>
                    {previewData.richProfile.storefrontMeta?.badgeText && (
                      <span className="badge badge-primary">{previewData.richProfile.storefrontMeta.badgeText}</span>
                    )}
                  </div>
                )}
                <h2 style={{ margin: 0, fontSize: '1.35rem' }}>{previewData.productName}</h2>
                <div className="sf-price-banner">
                  <span className="sf-price-big">{formatVnd(previewData.price)}</span>
                </div>
                {displayConfig.sections.showHighlights && previewData.richProfile.highlights.length > 0 && (
                  <div className="sf-highlights-box">
                    <strong>{displayConfig.labels.highlightsTitle}</strong>
                    <ul>
                      {previewData.richProfile.highlights.map((h, i) => (
                        <li key={i}>{h}</li>
                      ))}
                    </ul>
                  </div>
                )}
                <div className="text-muted" style={{ fontSize: '0.8rem' }}>
                  {displayConfig.labels.trustRibbonText}
                </div>
              </div>
            </div>

            {/* Các khối chi tiết theo đúng sectionOrder & toggle */}
            {displayConfig.sectionOrder.map((secKey) => {
              if (secKey === 'repeatingTables' && displayConfig.sections.showRepeatingTables) {
                return <RepeatingTablesSection key={secKey} tables={previewData.richProfile.repeatingTables} />;
              }
              if (secKey === 'specGroups' && displayConfig.sections.showSpecGroups) {
                return (
                  <div key={secKey} className="sf-detail-panel">
                    <h3 style={{ margin: '0 0 0.75rem', fontSize: '1.02rem' }}>{displayConfig.labels.specsSectionTitle}</h3>
                    <SpecsGroupsSection
                      specGroups={previewData.richProfile.specGroups}
                      flatSpecs={previewData.specs}
                      title={displayConfig.labels.specsSectionTitle}
                    />
                  </div>
                );
              }
              if (secKey === 'richDescription' && displayConfig.sections.showRichDescription) {
                return (
                  <div key={secKey} className="sf-detail-panel">
                    <h3 style={{ margin: '0 0 0.75rem', fontSize: '1.02rem' }}>{displayConfig.labels.descriptionSectionTitle}</h3>
                    <RichStoryRenderer
                      blocks={previewData.richProfile.richBlocks}
                      fallbackDescription={productDescription}
                      productName={previewData.productName}
                      organizationName={activeOrg?.organizationName}
                      collapsible={false}
                    />
                  </div>
                );
              }
              if (secKey === 'sizeGuide' && displayConfig.sections.showSizeGuide) {
                return <SizeGuideSection key={secKey} sizeGuide={previewData.richProfile.sizeGuide} />;
              }
              if (secKey === 'warrantyPolicy' && displayConfig.sections.showWarrantyPolicy) {
                return (
                  <PoliciesSection
                    key={secKey}
                    policies={previewData.richProfile.policies}
                    title={displayConfig.labels.policySectionTitle}
                  />
                );
              }
              return null;
            })}
          </div>
        </div>
      )}
    </div>
  );
}

export default StorefrontDisplayManagement;
