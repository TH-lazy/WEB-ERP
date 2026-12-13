import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import Sidebar from './Sidebar';
import Header from './Header';
import { useAppearance } from '../context/AppearanceContext';
import { useTenantAuth } from '../context/TenantAuthContext';
import './Layout.css';

function Layout({ children }) {
  const { preferences, resolvedAccent } = useAppearance();
  const { licenseInfo } = useTenantAuth();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [runtimeLicAlert, setRuntimeLicAlert] = useState(null);

  useEffect(() => {
    const onLicEvent = (e) => {
      if (e?.detail?.status) setRuntimeLicAlert(e.detail);
    };
    window.addEventListener('erp:license-status', onLicEvent);
    return () => window.removeEventListener('erp:license-status', onLicEvent);
  }, []);

  const effStatus = runtimeLicAlert?.status || licenseInfo?.effectiveStatus || licenseInfo?.EffectiveStatus || 'ACTIVE';
  const accessMode = licenseInfo?.accessMode || licenseInfo?.AccessMode || 'FULL';
  const daysRem = runtimeLicAlert?.daysRemaining ?? licenseInfo?.daysRemaining ?? licenseInfo?.DaysRemaining;
  const showLicBanner =
    effStatus === 'GRACE_PERIOD' ||
    effStatus === 'READ_ONLY' ||
    effStatus === 'EXPIRED' ||
    effStatus === 'BLOCKED' ||
    accessMode === 'GRACE_WARNING' ||
    accessMode === 'READ_ONLY' ||
    (typeof daysRem === 'number' && daysRem <= 15);

  return (
    <div
      className={`layout-container erp-shell ${preferences.sidebarCollapsed ? 'is-collapsed' : ''}`}
      data-shell="admin"
      data-theme={preferences.adminTheme}
      data-accent={resolvedAccent}
      data-density={preferences.density}
    >
      {mobileMenuOpen && (
        <div
          className="erp-mobile-backdrop"
          onClick={() => setMobileMenuOpen(false)}
          aria-hidden="true"
        />
      )}
      <Sidebar mobileOpen={mobileMenuOpen} onCloseMobile={() => setMobileMenuOpen(false)} />
      <main className="main-content">
        <Header onOpenMobileMenu={() => setMobileMenuOpen(true)} />
        {showLicBanner && (
          <div
            role="alert"
            style={{
              background: accessMode === 'READ_ONLY' || effStatus === 'READ_ONLY' || effStatus === 'BLOCKED' ? '#991b1b' : '#b45309',
              color: '#fff',
              padding: '0.55rem 1rem',
              fontSize: '0.84rem',
              display: 'flex',
              justifyContent: 'space-between',
              alignItems: 'center',
              gap: 12,
            }}
          >
            <span>
              {accessMode === 'READ_ONLY' || effStatus === 'READ_ONLY'
                ? 'Gói dịch vụ đã hết thời gian ân hạn — hệ thống đang ở chế độ CHỈ ĐỌC (Read-Only, chỉ xem & xuất dữ liệu).'
                : effStatus === 'GRACE_PERIOD' || accessMode === 'GRACE_WARNING'
                  ? 'Gói dịch vụ đã hết hạn và đang trong thời gian Ân hạn 7 ngày. Vui lòng gia hạn ngay để tránh chuyển sang chế độ Chỉ đọc.'
                  : `Gói dịch vụ sẽ hết hạn sau ${daysRem} ngày. Vui lòng gửi yêu cầu gia hạn kịp thời.`}
            </span>
            <Link to="/admin/system/subscription" style={{ color: '#fef08a', fontWeight: 700, textDecoration: 'underline', whiteSpace: 'nowrap' }}>
              Gia hạn / Nâng cấp →
            </Link>
          </div>
        )}
        <div className="page-wrapper">{children}</div>
      </main>
    </div>
  );
}

export default Layout;
