import { memo, useEffect, useMemo, useRef, useState } from 'react';
import { NavLink, useLocation, useNavigate } from 'react-router-dom';
import {
  Building2,
  ChevronDown,
  ChevronRight,
  LogOut,
  Package,
  PanelLeftClose,
  PanelLeftOpen,
  Search,
  SlidersHorizontal,
  X,
} from 'lucide-react';
import { useTenantAuth } from '../context/TenantAuthContext';
import { useAppearance } from '../context/AppearanceContext';
import { inventoryService } from '../services/inventoryService';
import { catalogService } from '../services/catalogService';
import {
  ADMIN_DOMAIN_GROUPS,
  ADMIN_PINNED_ITEMS,
  canAccessNavItem,
  findDomainIdByPath,
  normalizeVi,
} from '../config/adminNavigation';
import { getIndustryCapabilities } from '../config/industryCapabilities';

// U4: Module-level TTL + in-flight dedupe cache (30s) khử gọi lặp dashboard-summary & pricing/matrix khi chuyển trang / StrictMode
const BADGE_CACHE_TTL_MS = 30000;
const badgeCacheMap = new Map();
const badgeInFlightMap = new Map();

function fetchOperationalBadgesDeduped(cacheKey, canViewAnalytics, canViewPricing) {
  const now = Date.now();
  const cached = badgeCacheMap.get(cacheKey);
  if (cached && now - cached.ts < BADGE_CACHE_TTL_MS) {
    return Promise.resolve(cached.data);
  }
  const existing = badgeInFlightMap.get(cacheKey);
  if (existing) return existing;

  const promise = Promise.allSettled([
    canViewAnalytics ? inventoryService.getDashboardSummary({ lowThreshold: 10 }) : Promise.resolve(null),
    canViewPricing ? catalogService.getPricingMatrix({ marginStatus: 'LOSS', page: 1, pageSize: 1 }) : Promise.resolve(null),
  ])
    .then(([invRes, priceRes]) => {
      const invKpi = invRes.status === 'fulfilled' ? invRes.value?.kpi : null;
      const priceSum = priceRes.status === 'fulfilled' ? priceRes.value?.summary : null;
      const data = {
        lowStockCount: Number(invKpi?.lowStockCount ?? invKpi?.LowStockCount ?? 0),
        lossSkuCount: Number(priceSum?.lossSkuCount ?? priceSum?.LossSkuCount ?? 0),
      };
      badgeCacheMap.set(cacheKey, { ts: Date.now(), data });
      return data;
    })
    .finally(() => {
      badgeInFlightMap.delete(cacheKey);
    });

  badgeInFlightMap.set(cacheKey, promise);
  return promise;
}
import './Sidebar.css';

// Giữ export tương thích ngược nếu module khác từng import ADMIN_MENU_GROUPS
export const ADMIN_MENU_GROUPS = ADMIN_DOMAIN_GROUPS;

function buildDefaultOpenGroups() {
  const map = {};
  ADMIN_DOMAIN_GROUPS.forEach((g) => {
    map[g.id] = Boolean(g.defaultOpen);
  });
  return map;
}

function Sidebar({ mobileOpen = false, onCloseMobile }) {
  const navigate = useNavigate();
  const location = useLocation();
  const { activeOrg, activeOrgId, adminUser, hasAdminGroup, hasPermission, hasFeature, licenseInfo, logoutAdmin } = useTenantAuth();
  const adminUxMode = licenseInfo?.adminUxMode || licenseInfo?.AdminUxMode || 'FULL_ERP';
  const { preferences, updatePreference } = useAppearance();

  const collapsed = preferences.sidebarCollapsed;
  const storageKey = `erp_elite_sidebar_groups_${adminUser?.userId || adminUser?.username || 'default'}`;

  const [openGroups, setOpenGroups] = useState(() => {
    try {
      const saved = localStorage.getItem(storageKey);
      if (saved) return { ...buildDefaultOpenGroups(), ...JSON.parse(saved) };
    } catch {
      /* ignore */
    }
    return buildDefaultOpenGroups();
  });

  const [filterText, setFilterText] = useState('');
  const [flyoutGroupId, setFlyoutGroupId] = useState(null);
  const [badges, setBadges] = useState({ lowStockCount: 0, lossSkuCount: 0 });
  const sidebarRef = useRef(null);

  // Tự động mở nhóm chứa route hiện hành khi điều hướng (Ctrl+K hoặc deep link)
  useEffect(() => {
    const activeDomain = findDomainIdByPath(location.pathname);
    if (!activeDomain) return;
    const t = setTimeout(() => {
      setOpenGroups((prev) => {
        if (prev[activeDomain]) return prev;
        const next = { ...prev, [activeDomain]: true };
        try {
          localStorage.setItem(storageKey, JSON.stringify(next));
        } catch {
          /* ignore */
        }
        return next;
      });
      setFlyoutGroupId(null);
    }, 0);
    return () => clearTimeout(t);
  }, [location.pathname, storageKey]);

  // Đóng Flyout khi bấm Escape hoặc click ngoài Sidebar
  useEffect(() => {
    if (!flyoutGroupId) return undefined;
    const onKey = (e) => {
      if (e.key === 'Escape') setFlyoutGroupId(null);
    };
    const onClickOutside = (e) => {
      if (sidebarRef.current && !sidebarRef.current.contains(e.target)) {
        setFlyoutGroupId(null);
      }
    };
    window.addEventListener('keydown', onKey);
    window.addEventListener('mousedown', onClickOutside);
    return () => {
      window.removeEventListener('keydown', onKey);
      window.removeEventListener('mousedown', onClickOutside);
    };
  }, [flyoutGroupId]);

  // DEF-V7-008 + U4: Chỉ gọi khi đủ quyền & khử gọi trùng bằng 30s TTL + in-flight cache
  const adminUsernameKey = adminUser?.username || '';
  useEffect(() => {
    if (!activeOrgId || !adminUsernameKey) return undefined;
    const canViewAnalytics = hasPermission('report.analytics.view');
    const canViewPricing = hasPermission('pricing.prices.view');
    if (!canViewAnalytics && !canViewPricing) {
      return undefined;
    }

    let alive = true;
    const cacheKey = `${activeOrgId}:${adminUsernameKey}:${canViewAnalytics ? 1 : 0}:${canViewPricing ? 1 : 0}`;
    fetchOperationalBadgesDeduped(cacheKey, canViewAnalytics, canViewPricing).then((data) => {
      if (alive && data) setBadges(data);
    });
    return () => {
      alive = false;
    };
  }, [activeOrgId, adminUsernameKey, hasPermission]);

  const visiblePinned = useMemo(
    () => ADMIN_PINNED_ITEMS.filter((item) => canAccessNavItem(item, hasAdminGroup, hasPermission, hasFeature, adminUxMode)),
    [hasAdminGroup, hasPermission, hasFeature, adminUxMode]
  );

  const normalizedQuery = normalizeVi(filterText);

  const visibleGroups = useMemo(() => {
    const industryCap = getIndustryCapabilities(activeOrg?.primaryIndustryCode);
    const hasFnbIndustry =
      Boolean(industryCap.hasFnbDining) ||
      (Array.isArray(activeOrg?.industries) && activeOrg.industries.includes('IND-FNB'));
    const deferDailyPriceItems = !industryCap.hasDailyPriceBoard;
    const advancedPricingItems = [];

    const mainGroups = ADMIN_DOMAIN_GROUPS.map((group) => {
      const accessible = group.items
        .filter((item) => canAccessNavItem(item, hasAdminGroup, hasPermission, hasFeature, adminUxMode))
        .filter((item) => !item.requiresFnbIndustry || hasFnbIndustry)
        .map((item) => ({
          ...item,
          displayLabel: item.dynamicLabel ? item.dynamicLabel(activeOrg) : item.label,
        }));

      const kept = [];
      accessible.forEach((item) => {
        if (deferDailyPriceItems && item.requiresDailyPriceBoard) {
          advancedPricingItems.push(item);
        } else {
          kept.push(item);
        }
      });

      const matched = normalizedQuery
        ? kept.filter((item) => {
            const hay = normalizeVi(`${item.displayLabel} ${item.keywords || ''} ${group.title} ${item.path}`);
            return hay.includes(normalizedQuery);
          })
        : kept;

      return { ...group, items: matched };
    }).filter((group) => group.items.length > 0);

    // U3: Gom gọn 3 mục giá phiên/công thức vào nhóm phụ cho các ngành giá cố định (IND-PC, IND-MOBILE, IND-FASHION...)
    if (advancedPricingItems.length > 0) {
      const matchedAdv = normalizedQuery
        ? advancedPricingItems.filter((item) => {
            const hay = normalizeVi(`${item.displayLabel} ${item.keywords || ''} cau hinh gia nang cao ${item.path}`);
            return hay.includes(normalizedQuery);
          })
        : advancedPricingItems;
      if (matchedAdv.length > 0) {
        mainGroups.push({
          id: 'ADVANCED_PRICING',
          title: 'Cấu hình Giá nâng cao',
          shortTitle: 'Giá nâng cao',
          icon: SlidersHorizontal,
          defaultOpen: false,
          items: matchedAdv,
        });
      }
    }

    return mainGroups;
  }, [activeOrg, hasAdminGroup, hasPermission, hasFeature, adminUxMode, normalizedQuery]);

  const toggleGroup = (groupId) => {
    if (collapsed) {
      setFlyoutGroupId((prev) => (prev === groupId ? null : groupId));
      return;
    }
    setOpenGroups((current) => {
      const next = { ...current, [groupId]: !current[groupId] };
      try {
        localStorage.setItem(storageKey, JSON.stringify(next));
      } catch {
        /* ignore */
      }
      return next;
    });
  };

  const handleLogout = () => {
    logoutAdmin();
    navigate('/admin/login', { replace: true });
  };

  const initials = (adminUser?.displayName || adminUser?.username || 'AD')
    .split(/\s+/)
    .map((part) => part[0])
    .join('')
    .slice(0, 2)
    .toUpperCase();

  return (
    <aside
      ref={sidebarRef}
      className={`sidebar ${collapsed ? 'sidebar-collapsed' : 'sidebar-expanded'} ${mobileOpen ? 'mobile-open' : ''}`}
    >
      <div className="sidebar-brand">
        <div className="brand-logo">
          <Package size={20} />
        </div>
        {!collapsed && (
          <div className="brand-copy">
            <h2>ERP ELITE</h2>
            <small>Backoffice Workspace</small>
          </div>
        )}
        <button
          type="button"
          className="sidebar-collapse-btn hide-mobile"
          onClick={() => {
            setFlyoutGroupId(null);
            updatePreference({ sidebarCollapsed: !collapsed }, { syncRemote: false });
          }}
          title={collapsed ? 'Mở rộng thanh điều hướng' : 'Thu gọn thanh điều hướng'}
          aria-label={collapsed ? 'Mở rộng thanh điều hướng' : 'Thu gọn thanh điều hướng'}
        >
          {collapsed ? <PanelLeftOpen size={16} /> : <PanelLeftClose size={16} />}
        </button>
        {mobileOpen && (
          <button type="button" className="sidebar-collapse-btn show-mobile" onClick={onCloseMobile} aria-label="Đóng menu">
            <X size={17} />
          </button>
        )}
      </div>

      {/* Tenant Isolation Scope Card */}
      {!collapsed && (
        <div className="sidebar-org-box">
          <div className="sidebar-org-code">
            <Building2 size={13} />
            <span>{activeOrg?.organizationCode || 'ORG'}</span>
          </div>
          <div className="sidebar-org-name">{activeOrg?.organizationName}</div>
          <div className="sidebar-org-meta">
            Cô lập dữ liệu · {(activeOrg?.industries || []).length} ngành hàng
          </div>
        </div>
      )}

      {/* Khu vực Ghim đầu trang (Pinned — không gập) */}
      {visiblePinned.length > 0 && (
        <div className="sidebar-pinned" aria-label="Truy cập nhanh">
          {visiblePinned.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.id}
                to={item.path}
                data-nav-id={item.id}
                title={collapsed ? item.label : undefined}
                onClick={onCloseMobile}
                className={({ isActive }) =>
                  `pinned-link ${item.accent ? 'pinned-link--accent' : ''} ${isActive ? 'active' : ''}`
                }
              >
                <span className="sub-icon"><Icon size={16} /></span>
                {!collapsed && <span className="sub-text">{item.label}</span>}
              </NavLink>
            );
          })}
        </div>
      )}

      {/* Ô lọc nhanh ngay đầu Sidebar (hỗ trợ tiếng Việt không dấu) */}
      {!collapsed && (
        <div className="sidebar-filter-wrap">
          <Search size={14} className="sidebar-filter-icon" />
          <input
            type="text"
            className="sidebar-filter-input"
            value={filterText}
            onChange={(e) => setFilterText(e.target.value)}
            placeholder="Lọc menu (VD: gia von, ap, pos)..."
            aria-label="Lọc nhanh mục menu quản trị"
          />
          {filterText && (
            <button
              type="button"
              className="sidebar-filter-clear"
              onClick={() => setFilterText('')}
              aria-label="Xóa từ khóa lọc menu"
            >
              <X size={13} />
            </button>
          )}
        </div>
      )}

      <nav className="sidebar-nav" aria-label="Điều hướng Quản trị ERP">
        {visibleGroups.length === 0 ? (
          !collapsed && (
            <div className="sidebar-empty-filter">
              Không có chức năng khớp từ khóa &ldquo;{filterText}&rdquo;.
            </div>
          )
        ) : (
          visibleGroups.map((group) => {
            const GroupIcon = group.icon;
            const isOpen = normalizedQuery ? true : Boolean(openGroups[group.id]);
            const hasActiveChild = group.items.some((it) => location.pathname === it.path);
            const groupBadgeTotal = group.items.reduce(
              (acc, it) => acc + (it.badgeKey ? Number(badges[it.badgeKey] || 0) : 0),
              0
            );
            const isFlyoutOpen = collapsed && flyoutGroupId === group.id;

            return (
              <div
                key={group.id}
                className={`nav-group ${isOpen ? 'open' : ''} ${hasActiveChild ? 'has-active' : ''}`}
                onMouseEnter={() => { if (collapsed) setFlyoutGroupId(group.id); }}
                onMouseLeave={() => { if (collapsed) setFlyoutGroupId((cur) => (cur === group.id ? null : cur)); }}
              >
                <button
                  type="button"
                  className={`group-header ${hasActiveChild ? 'group-header--active' : ''}`}
                  onClick={() => toggleGroup(group.id)}
                  aria-expanded={collapsed ? isFlyoutOpen : isOpen}
                  aria-controls={`nav-group-panel-${group.id}`}
                  title={collapsed ? group.title : undefined}
                >
                  <span className="group-icon">
                    <GroupIcon size={16} />
                  </span>
                  {!collapsed && (
                    <>
                      <span className="group-title">{group.title}</span>
                      {groupBadgeTotal > 0 && (
                        <span className="nav-badge nav-badge--warning" title={`${groupBadgeTotal} cảnh báo`}>
                          {groupBadgeTotal > 99 ? '99+' : groupBadgeTotal}
                        </span>
                      )}
                      <span className="group-arrow">
                        {isOpen ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
                      </span>
                    </>
                  )}
                  {collapsed && groupBadgeTotal > 0 && <span className="nav-dot" aria-hidden="true" />}
                </button>

                {/* Danh sách con khi Sidebar mở rộng */}
                {!collapsed && (
                  <div id={`nav-group-panel-${group.id}`} className="group-items">
                    {group.items.map((item) => {
                      const ItemIcon = item.icon;
                      const badgeVal = item.badgeKey ? Number(badges[item.badgeKey] || 0) : 0;
                      return (
                        <NavLink
                          key={item.path}
                          to={item.path}
                          data-nav-id={item.id}
                          onClick={onCloseMobile}
                          className={({ isActive }) => `sub-link ${isActive ? 'active' : ''}`}
                        >
                          <span className="sub-icon">
                            <ItemIcon size={15} />
                          </span>
                          <span className="sub-text">{item.displayLabel}</span>
                          {badgeVal > 0 && (
                            <span className={`nav-badge nav-badge--${item.badgeTone || 'warning'}`}>
                              {badgeVal > 99 ? '99+' : badgeVal}
                            </span>
                          )}
                        </NavLink>
                      );
                    })}
                  </div>
                )}

                {/* Popover Flyout Panel khi Sidebar ở chế độ thu gọn (72px) */}
                {isFlyoutOpen && (
                  <div
                    id={`nav-group-panel-${group.id}`}
                    className="sidebar-flyout"
                    role="menu"
                    aria-label={group.title}
                  >
                    <div className="sidebar-flyout-title">{group.title}</div>
                    {group.items.map((item) => {
                      const ItemIcon = item.icon;
                      const badgeVal = item.badgeKey ? Number(badges[item.badgeKey] || 0) : 0;
                      return (
                        <NavLink
                          key={item.path}
                          to={item.path}
                          role="menuitem"
                          data-nav-id={item.id}
                          onClick={() => {
                            setFlyoutGroupId(null);
                            onCloseMobile?.();
                          }}
                          className={({ isActive }) => `flyout-link ${isActive ? 'active' : ''}`}
                        >
                          <ItemIcon size={15} />
                          <span>{item.displayLabel}</span>
                          {badgeVal > 0 && (
                            <span className={`nav-badge nav-badge--${item.badgeTone || 'warning'}`}>
                              {badgeVal > 99 ? '99+' : badgeVal}
                            </span>
                          )}
                        </NavLink>
                      );
                    })}
                  </div>
                )}
              </div>
            );
          })
        )}
      </nav>

      <div className="sidebar-footer">
        <div className="user-mini-profile">
          <div className="user-avatar-sm" title={adminUser?.displayName || adminUser?.username}>
            {initials}
          </div>
          {!collapsed && (
            <div className="user-meta">
              <p className="user-name">{adminUser?.displayName || adminUser?.username || 'Quản trị viên'}</p>
              <p className="user-status">{(adminUser?.roles || ['STAFF']).join(', ')}</p>
            </div>
          )}
          {!collapsed && (
            <button
              type="button"
              className="sidebar-logout-btn"
              title="Đăng xuất Quản trị"
              onClick={handleLogout}
            >
              <LogOut size={15} />
            </button>
          )}
        </div>
      </div>
    </aside>
  );
}

export default memo(Sidebar);
