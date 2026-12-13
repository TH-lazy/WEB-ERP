import { useMemo, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import {
  AlertTriangle,
  Building2,
  Cpu,
  Footprints,
  Gem,
  Layers,
  LogOut,
  MapPin,
  Moon,
  Phone,
  Search,
  Shield,
  Shirt,
  ShoppingBasket,
  ShoppingCart,
  Sliders,
  Smartphone,
  Sparkles,
  Store,
  Sun,
  Tv,
  User,
} from 'lucide-react';
import { useTenantAuth } from '../context/TenantAuthContext';
import { useAppearance } from '../context/AppearanceContext';
import { INDUSTRY_CATALOG, ORG_CATALOG_SEED, normalizeVi } from '../data/organizationsConfig';
import { formatVnd } from '../data/multiIndustrySeed';
import { getIndustryStorefrontConfig } from '../modules/shop/industryStorefrontConfig';
import './StorefrontLayout.css';

const INDUSTRY_ICONS = {
  'IND-MOBILE': Smartphone,
  'IND-PC': Cpu,
  'IND-APPLIANCE': Tv,
  'IND-FASHION': Shirt,
  'IND-FOOTWEAR': Footprints,
  'IND-JEWELRY': Gem,
  'IND-BEAUTY': Sparkles,
  'IND-FNB': ShoppingBasket,
  'IND-GROCERY': ShoppingBasket,
};

function StorefrontLayout({ children }) {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const activeCategory = searchParams.get('category') || '';

  const {
    portalMode,
    isPortLocked,
    organizations,
    activeOrg,
    switchOrganization,
    customerUser,
    logoutCustomer,
    cartCount,
  } = useTenantAuth();

  const {
    preferences,
    resolvedAccent,
    effectiveStorefrontTheme,
    isFeatureEnabled,
    updatePreference,
    openAppearanceDrawer,
  } = useAppearance();

  const [keyword, setKeyword] = useState('');
  const [showSuggest, setShowSuggest] = useState(false);

  const industryCode = activeOrg.primaryIndustryCode || 'IND-MOBILE';
  const industryCfg = getIndustryStorefrontConfig(industryCode);
  const BrandIcon = INDUSTRY_ICONS[industryCode] || Store;

  const suggestions = useMemo(() => {
    const kw = normalizeVi(keyword);
    if (kw.length < 2) return [];
    const tokens = kw.split(/\s+/).filter(Boolean);
    return ORG_CATALOG_SEED.filter((p) => p.organizationId === activeOrg.organizationId)
      .filter((p) => {
        const hay = normalizeVi(`${p.productName} ${p.sku} ${p.brandName} ${p.categoryName || ''}`);
        return tokens.every((t) => hay.includes(t));
      })
      .slice(0, 5);
  }, [keyword, activeOrg.organizationId]);

  const handleSearchSubmit = (e) => {
    e.preventDefault();
    setShowSuggest(false);
    navigate(`/products?search=${encodeURIComponent(keyword.trim())}`);
  };

  const toggleStorefrontTheme = () => {
    updatePreference(
      { storefrontTheme: effectiveStorefrontTheme === 'dark' ? 'light' : 'dark' },
      { syncRemote: false }
    );
  };

  return (
    <div
      className="sf-shell"
      data-shell="storefront"
      data-industry={industryCode}
      data-theme={effectiveStorefrontTheme}
      data-accent={resolvedAccent}
      data-density={preferences.density}
    >
      {/* Maintenance Banner động từ SETTINGS_SERVICE Feature Flag */}
      {isFeatureEnabled('feature.maintenance_banner') && (
        <div className="sf-maintenance-banner">
          <div className="sf-container sf-maintenance-inner">
            <AlertTriangle size={15} />
            <span>
              Thông báo từ {activeOrg.organizationName}: Hệ thống đang bật lịch bảo trì định kỳ — một số giao dịch xuất hóa đơn có thể xử lý chậm hơn vài phút.
            </span>
          </div>
        </div>
      )}

      {/* Brand Accent Topbar */}
      <div className="sf-topbar">
        <div className="sf-container sf-topbar-inner">
          <div className="sf-topbar-left">
            {isPortLocked ? (
              <>
                <span className="sf-topbar-item">
                  <Building2 size={14} /> <strong>{activeOrg.organizationName}</strong>
                </span>
                <span className="sf-topbar-item sf-hide-mobile">
                  · {activeOrg.customerAuthMode === 'ECOSYSTEM_SSO'
                    ? 'Thành viên ELITE Group (Tích điểm liên chuỗi)'
                    : 'Hội viên riêng biệt (Cô lập theo cửa hàng)'}
                </span>
              </>
            ) : (
              <>
                <span className="sf-topbar-item">
                  <Building2 size={14} /> Chọn cửa hàng ngành:
                </span>
                <select
                  className="sf-org-select"
                  value={activeOrg.organizationId}
                  onChange={(e) => {
                    switchOrganization(e.target.value);
                    navigate('/');
                  }}
                  aria-label="Chọn cửa hàng đơn ngành"
                >
                  {organizations.map((org) => (
                    <option key={org.organizationId} value={org.organizationId}>
                      :{org.storefrontPort} — {org.organizationName} ({org.customerAuthMode === 'ECOSYSTEM_SSO' ? 'Liên chuỗi' : 'Cô lập'})
                    </option>
                  ))}
                </select>
              </>
            )}
            <span className="sf-topbar-item sf-hide-mobile">
              <Phone size={13} /> Hotline: <strong>{activeOrg.hotline}</strong>
            </span>
          </div>

          <div className="sf-topbar-right">
            <span className="sf-topbar-item sf-hide-mobile">
              <MapPin size={13} /> {activeOrg.showrooms?.[0]?.name || 'Showroom chính hãng'}
            </span>
            <button
              type="button"
              className="sf-topbar-btn"
              onClick={toggleStorefrontTheme}
              title={effectiveStorefrontTheme === 'dark' ? 'Chuyển sang giao diện Sáng' : 'Chuyển sang giao diện Tối'}
            >
              {effectiveStorefrontTheme === 'dark' ? <Sun size={13} /> : <Moon size={13} />}
              <span>{effectiveStorefrontTheme === 'dark' ? 'Sáng' : 'Tối'}</span>
            </button>
            <button
              type="button"
              className="sf-topbar-btn"
              onClick={() => openAppearanceDrawer('storefront')}
              title="Tùy chỉnh phong cách giao diện cá nhân"
            >
              <Sliders size={13} />
              <span>Giao diện</span>
            </button>
            {portalMode === 'HUB' && (
              <Link to="/admin/dashboard" className="sf-admin-entry">
                <Shield size={13} /> Quản trị ERP
              </Link>
            )}
          </div>
        </div>
      </div>

      {/* Main Retail Header */}
      <header className="sf-header">
        <div className="sf-container">
          <div className="sf-header-main">
            <Link to="/" className="sf-brand">
              <div className="sf-brand-badge">
                <BrandIcon size={20} />
              </div>
              <div className="sf-brand-text">
                <div className="sf-brand-name">
                  {activeOrg.organizationName.split('—')[0].trim()}
                </div>
                <small className="sf-brand-sub">{industryCfg.vibeLabel}</small>
              </div>
            </Link>

            <div className="sf-search-wrap">
              <form className="sf-search-form" onSubmit={handleSearchSubmit}>
                <Search size={18} className="sf-search-icon" />
                <input
                  type="text"
                  value={keyword}
                  onFocus={() => setShowSuggest(true)}
                  onBlur={() => setTimeout(() => setShowSuggest(false), 180)}
                  onChange={(e) => setKeyword(e.target.value)}
                  placeholder={industryCfg.searchPlaceholder}
                />
                <button type="submit" className="sf-search-submit">
                  Tìm kiếm
                </button>
              </form>

              {showSuggest && suggestions.length > 0 && (
                <div className="sf-suggestions">
                  {suggestions.map((item) => (
                    <Link
                      key={item.productId}
                      to={`/products/${item.productId}`}
                      className="sf-suggestion-item"
                      onClick={() => setShowSuggest(false)}
                    >
                      <div className="sf-suggestion-left">
                        {item.primaryImageUrl && (
                          <img src={item.primaryImageUrl} alt="" className="sf-suggestion-thumb" />
                        )}
                        <div>
                          <div className="sf-suggestion-title">{item.productName}</div>
                          <small className="text-muted">
                            {item.sku} · {item.categoryName || INDUSTRY_CATALOG[item.industryCode]?.shortName}
                          </small>
                        </div>
                      </div>
                      <strong className="sf-suggestion-price">{formatVnd(item.minPrice)}</strong>
                    </Link>
                  ))}
                </div>
              )}
            </div>

            <div className="sf-header-actions">
              {customerUser ? (
                <div className="sf-account-group">
                  <Link to="/account" className="sf-action-btn">
                    <User size={17} />
                    <div className="sf-action-copy">
                      <small>Tài khoản</small>
                      <strong>{customerUser.displayName || customerUser.username}</strong>
                    </div>
                  </Link>
                  <button
                    type="button"
                    className="sf-icon-btn"
                    title="Đăng xuất khách hàng"
                    onClick={logoutCustomer}
                  >
                    <LogOut size={16} />
                  </button>
                </div>
              ) : (
                <Link to="/account/login" className="sf-action-btn">
                  <User size={17} />
                  <div className="sf-action-copy">
                    <small>Khách hàng</small>
                    <strong>Đăng nhập</strong>
                  </div>
                </Link>
              )}

              <Link to="/cart" className="sf-cart-btn">
                <ShoppingCart size={18} />
                <span>{industryCode === 'IND-JEWELRY' ? 'Túi chọn' : 'Giỏ hàng'}</span>
                <span className="sf-cart-count">{cartCount}</span>
              </Link>
            </div>
          </div>

          {/* Sub-Category Navigation Bar chuyên biệt theo ngành */}
          <nav className="sf-nav-bar" aria-label="Danh mục sản phẩm chuyên ngành">
            <div className="sf-nav-list">
              <Link to="/products" className={`sf-nav-pill ${!activeCategory ? 'active' : ''}`}>
                <Layers size={14} /> Tất cả sản phẩm
              </Link>
              {(industryCfg.quickNavCategories || []).map((catName) => (
                <Link
                  key={catName}
                  to={`/products?category=${encodeURIComponent(catName)}`}
                  className={`sf-nav-pill ${activeCategory === catName ? 'active' : ''}`}
                >
                  {catName}
                </Link>
              ))}
            </div>
          </nav>
        </div>
      </header>

      <main className="sf-main">
        <div className="sf-container">{children}</div>
      </main>

      <footer className="sf-footer">
        <div className="sf-container sf-footer-grid">
          <div className="sf-footer-col">
            <div className="sf-footer-brand">
              <span className="sf-brand-badge" style={{ width: 32, height: 32 }}>
                <BrandIcon size={16} />
              </span>
              <strong>{activeOrg.organizationName}</strong>
            </div>
            <p className="text-muted" style={{ fontSize: '0.84rem', marginTop: '0.5rem' }}>
              {activeOrg.tagline}
            </p>
            <div className="sf-footer-meta">
              <div>Trụ sở: {activeOrg.headquarters}</div>
              <div>Tổng đài miễn cước: <strong>{activeOrg.hotline}</strong></div>
            </div>
          </div>

          <div className="sf-footer-col">
            <h4>Danh mục {INDUSTRY_CATALOG[industryCode]?.shortName}</h4>
            <ul>
              {(industryCfg.quickNavCategories || []).slice(0, 5).map((catName) => (
                <li key={catName}>
                  <Link to={`/products?category=${encodeURIComponent(catName)}`}>
                    {catName}
                  </Link>
                </li>
              ))}
            </ul>
          </div>

          <div className="sf-footer-col">
            <h4>Cam kết Chuyên ngành</h4>
            <ul>
              {(industryCfg.footerCommitments || []).map((line) => (
                <li key={line}>{line}</li>
              ))}
            </ul>
          </div>

          <div className="sf-footer-col">
            <h4>Nền tảng Thương mại</h4>
            <p className="text-muted" style={{ fontSize: '0.82rem', lineHeight: 1.55 }}>
              Vận hành trên kiến trúc <strong>ERP ELITE Single-Industry Store</strong>. Dữ liệu danh mục, tồn kho và đơn hàng được cô lập độc lập theo mã <code>{activeOrg.organizationCode}</code>.
            </p>
            <div style={{ marginTop: '0.75rem', display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
              <Link to="/account" className="btn-outline btn-sm">Tra cứu đơn hàng</Link>
              {portalMode === 'HUB' && (
                <Link to="/admin/login" className="btn-secondary btn-sm">Cổng nhân viên</Link>
              )}
            </div>
          </div>
        </div>
        <div className="sf-footer-bottom">
          <div className="sf-container" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.5rem' }}>
            <span>© 2026 {activeOrg.organizationName}. Bảo lưu mọi quyền.</span>
            <span>Tiền tệ niêm yết: VND (₫) · Đã bao gồm/tính tách thuế GTGT theo ngành</span>
          </div>
        </div>
      </footer>
    </div>
  );
}

export default StorefrontLayout;
