import { memo, useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import {
  Bell,
  Building2,
  CheckCheck,
  ChevronRight,
  ExternalLink,
  LogOut,
  Menu,
  Search,
  ShieldCheck,
  Sliders,
  X,
} from 'lucide-react';
import { useTenantAuth } from '../context/TenantAuthContext';
import { useAppearance } from '../context/AppearanceContext';
import { platformService } from '../services/platformService';
import {
  ADMIN_DOMAIN_GROUPS,
  ADMIN_PINNED_ITEMS,
  canAccessNavItem,
  findBreadcrumbByPath,
  normalizeVi,
} from '../config/adminNavigation';
import './Header.css';

function Header({ onOpenMobileMenu }) {
  const navigate = useNavigate();
  const location = useLocation();
  const { activeOrg, adminUser, hasAdminGroup, hasPermission, hasFeature, adminUxMode, logoutAdmin } = useTenantAuth();
  const { openAppearanceDrawer } = useAppearance();
  const hasFnbIndustry =
    String(activeOrg?.primaryIndustryCode || '').toUpperCase() === 'IND-FNB' ||
    (Array.isArray(activeOrg?.industryCodes) && activeOrg.industryCodes.includes('IND-FNB'));

  const [quickJumpOpen, setQuickJumpOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [activeJumpIdx, setActiveJumpIdx] = useState(0);
  const [notifOpen, setNotifOpen] = useState(false);
  const [notifications, setNotifications] = useState([]);
  const [unreadCount, setUnreadCount] = useState(0);

  const activeOrgId = activeOrg?.organizationId || null;

  const loadNotifications = useCallback(async () => {
    if (!activeOrgId) return;
    try {
      const res = await platformService.getNotifications({
        organizationId: activeOrgId,
        page: 1,
        pageSize: 8,
      });
      const data = res?.data || res || {};
      setNotifications(data.items || []);
      setUnreadCount(Number(data.unreadCount || 0));
    } catch {
      /* PlatformService chưa bật -> bỏ qua im lặng */
    }
  }, [activeOrgId]);

  useEffect(() => {
    if (!activeOrgId) return undefined;
    let active = true;
    platformService
      .getNotifications({ organizationId: activeOrgId, page: 1, pageSize: 8 })
      .then((res) => {
        if (!active) return;
        const data = res?.data || res || {};
        setNotifications(data.items || []);
        setUnreadCount(Number(data.unreadCount || 0));
      })
      .catch(() => {});
    return () => {
      active = false;
    };
  }, [activeOrgId]);

  const handleMarkAllRead = async () => {
    try {
      await platformService.markAllNotificationsRead(activeOrg?.organizationId);
      loadNotifications();
    } catch {
      /* ignore */
    }
  };

  // Phím tắt Ctrl+K / Cmd+K mở ô nhảy nhanh màn hình quản trị
  useEffect(() => {
    const onKeyDown = (e) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        setQuickJumpOpen((v) => !v);
      } else if (e.key === 'Escape') {
        setQuickJumpOpen(false);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, []);

  const accessibleItems = useMemo(() => {
    const seen = new Set();
    const out = [];
    ADMIN_PINNED_ITEMS.forEach((item) => {
      if (!canAccessNavItem(item, hasAdminGroup, hasPermission, hasFeature, adminUxMode) || seen.has(item.path)) return;
      seen.add(item.path);
      out.push({
        ...item,
        displayLabel: item.dynamicLabel ? item.dynamicLabel(activeOrg) : item.label,
        groupTitle: 'Ghim nhanh',
      });
    });
    ADMIN_DOMAIN_GROUPS.forEach((group) => {
      group.items.forEach((item) => {
        if (!canAccessNavItem(item, hasAdminGroup, hasPermission, hasFeature, adminUxMode) || seen.has(item.path)) return;
        if (item.requiresFnbIndustry && !hasFnbIndustry) return;
        seen.add(item.path);
        out.push({
          ...item,
          displayLabel: item.dynamicLabel ? item.dynamicLabel(activeOrg) : item.label,
          groupTitle: group.shortTitle,
        });
      });
    });
    return out;
  }, [activeOrg, hasAdminGroup, hasPermission, hasFeature, adminUxMode, hasFnbIndustry]);

  const currentBreadcrumb = findBreadcrumbByPath(location.pathname, activeOrg);

  const filteredJumpItems = useMemo(() => {
    const q = normalizeVi(query);
    if (!q) return accessibleItems;
    return accessibleItems.filter((it) =>
      normalizeVi(`${it.displayLabel} ${it.keywords || ''} ${it.groupTitle} ${it.path}`).includes(q)
    );
  }, [accessibleItems, query]);

  const handleLogout = () => {
    logoutAdmin();
    navigate('/admin/login', { replace: true });
  };

  return (
    <>
      <header className="erp-header">
        <div className="erp-header-left">
          <button
            type="button"
            className="erp-mobile-trigger"
            onClick={onOpenMobileMenu}
            aria-label="Mở menu điều hướng"
          >
            <Menu size={19} />
          </button>

          <nav className="erp-breadcrumb" aria-label="Vị trí trang hiện tại">
            <span className="erp-crumb-group">{currentBreadcrumb.group}</span>
            <ChevronRight size={14} className="text-muted" />
            <strong className="erp-crumb-page">{currentBreadcrumb.page}</strong>
          </nav>

          <span className="badge badge-primary erp-hide-tablet">
            <Building2 size={12} /> {activeOrg?.organizationCode}
          </span>
          <span className="badge badge-success erp-hide-desktop-sm">
            <ShieldCheck size={12} /> {(adminUser?.groups || []).join(' · ') || 'FULL'}
          </span>
        </div>

        <div className="erp-header-right">
          <button
            type="button"
            className="erp-quickjump-trigger"
            onClick={() => {
              setQuery('');
              setQuickJumpOpen(true);
            }}
          >
            <Search size={15} />
            <span className="erp-quickjump-label">Tìm chức năng...</span>
            <kbd>Ctrl K</kbd>
          </button>

          <div style={{ position: 'relative' }}>
            <button
              type="button"
              className="btn-outline btn-sm"
              onClick={() => {
                setNotifOpen((v) => !v);
                if (!notifOpen) loadNotifications();
              }}
              title="Trung tâm thông báo (PlatformService)"
              style={{ position: 'relative' }}
            >
              <Bell size={15} />
              {unreadCount > 0 && (
                <span
                  style={{
                    position: 'absolute',
                    top: -5,
                    right: -5,
                    background: '#dc2626',
                    color: '#fff',
                    borderRadius: 99,
                    fontSize: '0.68rem',
                    fontWeight: 700,
                    padding: '0 5px',
                    lineHeight: '16px',
                  }}
                >
                  {unreadCount}
                </span>
              )}
            </button>

            {notifOpen && (
              <div
                className="card"
                style={{
                  position: 'absolute',
                  right: 0,
                  top: 'calc(100% + 8px)',
                  width: 340,
                  maxHeight: 380,
                  overflowY: 'auto',
                  padding: '0.75rem',
                  zIndex: 60,
                  boxShadow: '0 14px 32px rgba(15, 23, 42, 0.22)',
                }}
              >
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.5rem' }}>
                  <strong>Thông báo hệ thống ({unreadCount} mới)</strong>
                  {unreadCount > 0 && (
                    <button type="button" className="btn-outline btn-sm" onClick={handleMarkAllRead}>
                      <CheckCheck size={13} /> Đọc hết
                    </button>
                  )}
                </div>
                {notifications.length === 0 ? (
                  <p className="text-muted" style={{ fontSize: '0.84rem', margin: '0.5rem 0' }}>Chưa có thông báo nào.</p>
                ) : (
                  notifications.map((n) => {
                    const id = n.NotificationId ?? n.notificationId;
                    const isRead = Boolean(n.IsRead ?? n.isRead);
                    return (
                      <div
                        key={id}
                        style={{
                          padding: '0.5rem',
                          borderRadius: 8,
                          marginBottom: '0.35rem',
                          background: isRead ? 'transparent' : 'rgba(13, 115, 119, 0.08)',
                          border: '1px solid var(--border-color, #e2e8f0)',
                          cursor: 'pointer',
                        }}
                        onClick={async () => {
                          if (!isRead) {
                            await platformService.markNotificationRead(id).catch(() => {});
                            loadNotifications();
                          }
                        }}
                      >
                        <div style={{ fontWeight: isRead ? 500 : 700, fontSize: '0.85rem' }}>{n.Title ?? n.title}</div>
                        <div className="text-muted" style={{ fontSize: '0.78rem', marginTop: 2 }}>{n.Body ?? n.body}</div>
                      </div>
                    );
                  })
                )}
              </div>
            )}
          </div>

          <button
            type="button"
            className="btn-outline btn-sm"
            onClick={() => openAppearanceDrawer('admin')}
            title="Cá nhân hóa giao diện & mật độ hiển thị"
          >
            <Sliders size={15} />
            <span className="erp-hide-tablet">Phong cách</span>
          </button>

          <Link to="/" className="btn-outline btn-sm" title="Mở trang mua sắm Khách hàng">
            <ExternalLink size={14} />
            <span className="erp-hide-tablet">Storefront</span>
          </Link>

          <div className="erp-user-chip erp-hide-desktop-sm">
            <span className="erp-user-name">{adminUser?.displayName || adminUser?.username}</span>
          </div>

          <button
            type="button"
            className="btn-icon-sm text-error"
            title="Đăng xuất phiên Quản trị"
            onClick={handleLogout}
          >
            <LogOut size={15} />
          </button>
        </div>
      </header>

      {/* Command Palette (Ctrl+K) */}
      {quickJumpOpen && (
        <div
          className="overlay-backdrop modal-center"
          onClick={() => setQuickJumpOpen(false)}
          role="dialog"
          aria-modal="true"
          aria-label="Tìm nhanh màn hình quản trị"
        >
          <div className="modal-panel" style={{ maxWidth: 520 }} onClick={(e) => e.stopPropagation()}>
            <div
              style={{
                padding: '0.8rem 1rem',
                borderBottom: '1px solid var(--border-subtle)',
                display: 'flex',
                alignItems: 'center',
                gap: '0.6rem',
              }}
            >
              <Search size={17} className="text-muted" />
              <input
                type="text"
                autoFocus
                value={query}
                onChange={(e) => {
                  setQuery(e.target.value);
                  setActiveJumpIdx(0);
                }}
                onKeyDown={(e) => {
                  if (e.key === 'ArrowDown') {
                    e.preventDefault();
                    setActiveJumpIdx((idx) => Math.min(filteredJumpItems.length - 1, idx + 1));
                  } else if (e.key === 'ArrowUp') {
                    e.preventDefault();
                    setActiveJumpIdx((idx) => Math.max(0, idx - 1));
                  } else if (e.key === 'Enter' && filteredJumpItems[activeJumpIdx]) {
                    e.preventDefault();
                    setQuickJumpOpen(false);
                    navigate(filteredJumpItems[activeJumpIdx].path);
                  }
                }}
                placeholder="Gõ tên phân hệ không dấu (VD: gia von, bien loi nhuan, ap, pos)..."
                style={{
                  flex: 1,
                  border: 'none',
                  background: 'transparent',
                  outline: 'none',
                  fontSize: '0.92rem',
                  color: 'var(--text-main)',
                }}
              />
              <button type="button" className="btn-icon-sm" onClick={() => setQuickJumpOpen(false)}>
                <X size={15} />
              </button>
            </div>
            <div style={{ maxHeight: 360, overflowY: 'auto', padding: '0.45rem' }}>
              {filteredJumpItems.length === 0 ? (
                <div className="empty-state" style={{ padding: '1.75rem' }}>
                  Không tìm thấy màn hình khớp với từ khóa của bạn.
                </div>
              ) : (
                filteredJumpItems.map((it, idx) => {
                  const Icon = it.icon;
                  const isFocused = idx === activeJumpIdx;
                  return (
                    <button
                      key={it.path}
                      type="button"
                      onMouseEnter={() => setActiveJumpIdx(idx)}
                      onClick={() => {
                        setQuickJumpOpen(false);
                        navigate(it.path);
                      }}
                      style={{
                        width: '100%',
                        display: 'flex',
                        alignItems: 'center',
                        justifyContent: 'space-between',
                        gap: '0.75rem',
                        padding: '0.6rem 0.75rem',
                        borderRadius: 'var(--radius-sm)',
                        textAlign: 'left',
                        background: isFocused ? 'var(--primary-soft)' : 'transparent',
                      }}
                      className="erp-jump-row"
                    >
                      <span style={{ display: 'inline-flex', alignItems: 'center', gap: '0.6rem' }}>
                        <Icon size={16} className="text-primary" />
                        <strong style={{ fontSize: '0.86rem' }}>{it.displayLabel}</strong>
                      </span>
                      <span className="badge badge-neutral">{it.groupTitle}</span>
                    </button>
                  );
                })
              )}
            </div>
          </div>
        </div>
      )}
    </>
  );
}

export default memo(Header);
