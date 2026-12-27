import { Navigate, useLocation, Link } from 'react-router-dom';
import { ShieldAlert } from 'lucide-react';
import { useTenantAuth } from '../context/TenantAuthContext';

export function CustomerRoute({ children }) {
  const { customerUser } = useTenantAuth();
  const location = useLocation();

  if (!customerUser) {
    const redirect = encodeURIComponent(location.pathname + location.search);
    return <Navigate to={`/account/login?redirect=${redirect}`} replace />;
  }
  return children;
}

export function AdminRoute({ children, requiredGroup = null, requiredPermission = null, requiredFeature = null }) {
  const { adminUser, hasAdminGroup, hasPermission, hasFeature } = useTenantAuth();
  const location = useLocation();

  if (!adminUser) {
    const redirect = encodeURIComponent(location.pathname + location.search);
    return <Navigate to={`/admin/login?redirect=${redirect}`} replace />;
  }

  const deniedGroup = requiredGroup && !hasAdminGroup(requiredGroup);
  const deniedPerm = requiredPermission && !hasPermission(requiredPermission);
  const deniedFeature = requiredFeature && typeof hasFeature === 'function' && !hasFeature(requiredFeature);

  if (deniedFeature) {
    return (
      <div className="page-container" style={{ maxWidth: 560, margin: '3rem auto' }}>
        <div className="card empty-state">
          <span className="stat-icon" style={{ background: 'var(--warning-soft, #fef3c7)', color: 'var(--warning, #d97706)', width: 48, height: 48 }}>
            <ShieldAlert size={24} />
          </span>
          <h2 style={{ fontSize: '1.2rem', marginTop: '0.25rem' }}>Tính năng không nằm trong gói SaaS hiện tại</h2>
          <p className="text-muted">
            Phân hệ yêu cầu quyền lợi <code>{requiredFeature}</code>. Vui lòng nâng cấp gói thuê bao hoặc đăng ký Add-on tại mục Gói dịch vụ SaaS.
          </p>
          <div style={{ display: 'flex', gap: 8, marginTop: '0.5rem' }}>
            <Link to="/admin/system/subscription" className="btn-primary">
              Xem gói SaaS & Nâng cấp
            </Link>
            <Link to="/admin/dashboard" className="btn-secondary">
              Về Tổng quan
            </Link>
          </div>
        </div>
      </div>
    );
  }

  if (deniedGroup || deniedPerm) {
    return (
      <div className="page-container" style={{ maxWidth: 540, margin: '3rem auto' }}>
        <div className="card empty-state">
          <span className="stat-icon" style={{ background: 'var(--error-soft)', color: 'var(--error)', width: 48, height: 48 }}>
            <ShieldAlert size={24} />
          </span>
          <h2 style={{ fontSize: '1.2rem', marginTop: '0.25rem' }}>403 — Không đủ quyền truy cập</h2>
          <p className="text-muted">
            Tài khoản <strong>{adminUser.username}</strong> ({adminUser.organizationCode}) chưa được cấp mã quyền{' '}
            <code>{requiredPermission || requiredGroup}</code>.
          </p>
          <Link to="/admin/dashboard" className="btn-primary" style={{ marginTop: '0.5rem' }}>
            Về Tổng quan Quản trị
          </Link>
        </div>
      </div>
    );
  }

  return children;
}
