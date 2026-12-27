import { Suspense, lazy } from 'react';
import { Link, Navigate, Route, Routes, useLocation, useNavigate } from 'react-router-dom';
import { Building2, Crown, Layers, LogOut, Palette } from 'lucide-react';
import { useSuperAdminAuth } from '../../../context/SuperAdminAuthContext';
import ErrorBoundary from '../../../components/ErrorBoundary';

const SuperAdminLoginPage = lazy(() => import('./SuperAdminLoginPage'));
const PlatformTenantConsolePage = lazy(() => import('./PlatformTenantConsolePage'));
const PlanCatalogPage = lazy(() => import('./PlanCatalogPage'));
const SuperAdminThemesPage = lazy(() => import('./SuperAdminThemesPage'));

function SuperAdminLayout({ children }) {
  const { superAdminUser, logoutSuperAdmin } = useSuperAdminAuth();
  const location = useLocation();
  const navigate = useNavigate();

  const handleLogout = async () => {
    await logoutSuperAdmin();
    navigate('/superadmin/login', { replace: true });
  };

  return (
    <div style={{ minHeight: '100vh', display: 'grid', gridTemplateColumns: '250px minmax(0, 1fr)', background: 'var(--bg-body, #f8fafc)' }}>
      <aside style={{ background: '#0f172a', color: '#e2e8f0', padding: '1.25rem 1rem', display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
        <div>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, paddingBottom: '1rem', borderBottom: '1px solid rgba(255,255,255,0.1)' }}>
            <Crown size={22} color="#60a5fa" />
            <div>
              <div style={{ fontWeight: 700, fontSize: '0.95rem', color: '#fff' }}>ERP ELITE SaaS</div>
              <div style={{ fontSize: '0.72rem', color: '#94a3b8' }}>SuperAdmin Control Plane</div>
            </div>
          </div>

          <nav style={{ display: 'flex', flexDirection: 'column', gap: 6, marginTop: '1rem' }}>
            <Link
              to="/superadmin/tenants"
              style={{
                display: 'flex', alignItems: 'center', gap: 8, padding: '0.6rem 0.75rem', borderRadius: 8, textDecoration: 'none',
                background: location.pathname.includes('/tenants') ? '#2563eb' : 'transparent', color: '#fff', fontSize: '0.88rem',
              }}
            >
              <Building2 size={16} /> Doanh nghiệp & License
            </Link>
            <Link
              to="/superadmin/plans"
              style={{
                display: 'flex', alignItems: 'center', gap: 8, padding: '0.6rem 0.75rem', borderRadius: 8, textDecoration: 'none',
                background: location.pathname.includes('/plans') ? '#2563eb' : 'transparent', color: '#fff', fontSize: '0.88rem',
              }}
            >
              <Layers size={16} /> Gói cước, Duyệt & Audit
            </Link>
            <Link
              to="/superadmin/themes"
              style={{
                display: 'flex', alignItems: 'center', gap: 8, padding: '0.6rem 0.75rem', borderRadius: 8, textDecoration: 'none',
                background: location.pathname.includes('/themes') ? '#2563eb' : 'transparent', color: '#fff', fontSize: '0.88rem',
              }}
            >
              <Palette size={16} /> Kho Theme & Add-ons
            </Link>
          </nav>
        </div>

        <div style={{ borderTop: '1px solid rgba(255,255,255,0.1)', paddingTop: '0.85rem', display: 'flex', flexDirection: 'column', gap: 8 }}>
          <div style={{ fontSize: '0.78rem', color: '#cbd5e1' }}>
            Đăng nhập: <strong>{superAdminUser?.username || 'superadmin'}</strong>
          </div>
          <button type="button" className="btn-secondary" onClick={handleLogout} style={{ width: '100%', justifyContent: 'center' }}>
            <LogOut size={15} /> Đăng xuất
          </button>
        </div>
      </aside>

      <main style={{ padding: '1.25rem 1.5rem', overflowX: 'hidden' }}>
        <ErrorBoundary>{children}</ErrorBoundary>
      </main>
    </div>
  );
}

export default function SuperAdminShell() {
  const { isAuthenticated } = useSuperAdminAuth();

  return (
    <Suspense fallback={<div style={{ padding: '2rem', textAlign: 'center' }}>Đang tải SuperAdmin Portal...</div>}>
      <Routes>
        <Route path="login" element={isAuthenticated ? <Navigate to="/superadmin/tenants" replace /> : <SuperAdminLoginPage />} />
        <Route
          path="tenants"
          element={isAuthenticated ? <SuperAdminLayout><PlatformTenantConsolePage /></SuperAdminLayout> : <Navigate to="/superadmin/login" replace />}
        />
        <Route
          path="plans"
          element={isAuthenticated ? <SuperAdminLayout><PlanCatalogPage /></SuperAdminLayout> : <Navigate to="/superadmin/login" replace />}
        />
        <Route
          path="themes"
          element={isAuthenticated ? <SuperAdminLayout><SuperAdminThemesPage /></SuperAdminLayout> : <Navigate to="/superadmin/login" replace />}
        />
        <Route path="*" element={<Navigate to={isAuthenticated ? '/superadmin/tenants' : '/superadmin/login'} replace />} />
      </Routes>
    </Suspense>
  );
}
