import { useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import {
  AlertCircle,
  ArrowLeft,
  Building2,
  Check,
  CheckCircle,
  ExternalLink,
  Lock,
  ShieldCheck,
  Sliders,
  User,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useAppearance } from '../../../context/AppearanceContext';
import { DEFAULT_ORGANIZATIONS, DEMO_ADMIN_ACCOUNTS, INDUSTRY_CATALOG } from '../../../data/organizationsConfig';

const GROUP_LABELS = {
  PURCHASE: 'Nhập hàng',
  MANAGE: 'Quản lý',
  REPORT: 'Báo cáo',
  SALES: 'Bán hàng',
};

const IS_DEV = import.meta.env.DEV;

function LoginPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { loginAdmin, activeOrg, isPortLocked } = useTenantAuth();
  const { preferences, resolvedAccent, openAppearanceDrawer } = useAppearance();

  // U5 (Security): Chỉ điền sẵn tài khoản mẫu trong môi trường DEV; bản Production khởi tạo rỗng hoàn toàn
  const [username, setUsername] = useState(() => (IS_DEV ? activeOrg?.demoAdminUsername || 'admin_mobile' : ''));
  const [password, setPassword] = useState(() => (IS_DEV ? 'Admin@123' : ''));
  const [loading, setLoading] = useState(false);
  const [message, setMessage] = useState(null);

  const redirectTo = searchParams.get('redirect') || '/admin/dashboard';
  const primaryInd = INDUSTRY_CATALOG[activeOrg?.primaryIndustryCode];

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    setMessage(null);
    try {
      const staff = await loginAdmin(username.trim(), password);
      const safeTarget =
        redirectTo.startsWith('/admin') && !redirectTo.startsWith('/admin/login')
          ? redirectTo
          : '/admin/dashboard';
      setMessage({
        type: 'success',
        text: `Đăng nhập thành công vào ${staff.organizationName || staff.organizationCode}. Đang chuyển hướng...`,
      });
      setTimeout(() => navigate(safeTarget, { replace: true }), 420);
    } catch (err) {
      setMessage({ type: 'error', text: err.message || 'Đăng nhập quản trị thất bại.' });
    } finally {
      setLoading(false);
    }
  };

  const applyDemoAccount = (acc) => {
    setUsername(acc.username);
    setPassword('Admin@123');
    setMessage(null);
  };

  const visibleAccounts = isPortLocked
    ? DEMO_ADMIN_ACCOUNTS.filter((a) => a.organizationId === activeOrg.organizationId)
    : DEMO_ADMIN_ACCOUNTS;

  return (
    <div
      data-shell="admin"
      data-theme={preferences.adminTheme}
      data-accent={resolvedAccent}
      style={{
        minHeight: '100vh',
        background: 'var(--bg-canvas)',
        color: 'var(--text-main)',
        display: 'flex',
        flexDirection: 'column',
      }}
    >
      {/* Top Utility Strip */}
      <div
        style={{
          padding: '0.85rem 1.5rem',
          borderBottom: '1px solid var(--border-subtle)',
          background: 'var(--bg-surface)',
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          gap: '1rem',
          flexWrap: 'wrap',
        }}
      >
        {isPortLocked ? (
          <a
            href={`http://localhost:${activeOrg.storefrontPort}`}
            target="_blank"
            rel="noreferrer"
            className="btn-outline btn-sm"
          >
            <ExternalLink size={14} /> Mở Storefront :{activeOrg.storefrontPort}
          </a>
        ) : (
          <Link to="/" className="btn-outline btn-sm">
            <ArrowLeft size={14} /> Về Storefront Khách hàng
          </Link>
        )}
        <button type="button" className="btn-outline btn-sm" onClick={() => openAppearanceDrawer('admin')}>
          <Sliders size={14} /> Đổi phong cách giao diện
        </button>
      </div>

      {/* Main Centered Split Portal */}
      <div
        style={{
          flex: 1,
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'center',
          padding: '2rem 1.25rem',
        }}
      >
        <div
          style={{
            width: '100%',
            maxWidth: IS_DEV ? 1020 : 480,
            display: 'grid',
            gridTemplateColumns: IS_DEV ? 'repeat(auto-fit, minmax(340px, 1fr))' : '1fr',
            gap: '1.5rem',
            alignItems: 'start',
          }}
        >
          {/* Left: Staff Login Form */}
          <form onSubmit={handleSubmit} className="card" style={{ padding: '2rem', display: 'grid', gap: '1.15rem' }}>
            <div>
              <span className="badge badge-primary" style={{ marginBottom: '0.5rem' }}>
                <ShieldCheck size={13} />{' '}
                {isPortLocked
                  ? `Cổng Quản trị Riêng :${activeOrg.adminPort} · ${activeOrg.organizationCode}`
                  : 'Cổng Điều hành Nội bộ (ERP Backoffice)'}
              </span>
              <h1 style={{ fontSize: '1.5rem', marginBottom: '0.3rem' }}>
                {isPortLocked ? activeOrg.organizationName.split('—')[0].trim() : 'Đăng nhập Nhân sự'}
              </h1>
              <p className="text-muted" style={{ fontSize: '0.86rem', lineHeight: 1.5 }}>
                {isPortLocked ? (
                  <>
                    Cổng này khóa cứng cho ngành <strong>{primaryInd?.name}</strong> (<code>{activeOrg.organizationCode}</code>). Nhân sự cửa hàng khác sẽ bị hệ thống từ chối truy cập.
                  </>
                ) : (
                  <>
                    Phiên làm việc tự động khóa cứng theo <code>OrganizationId</code>, phạm vi dữ liệu Kho/Chi nhánh và 4 nhóm quyền nghiệp vụ.
                  </>
                )}
              </p>
            </div>

            {message && (
              <div className={`alert-banner ${message.type}`}>
                {message.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
                <span>{message.text}</span>
              </div>
            )}

            <div className="input-field">
              <label>Tài khoản nhân viên (STAFF)</label>
              <div className="with-icon">
                <User size={16} />
                <input
                  required
                  autoComplete="username"
                  value={username}
                  onChange={(e) => setUsername(e.target.value)}
                  placeholder={IS_DEV ? `VD: ${activeOrg?.demoAdminUsername || 'admin_mobile'}` : 'Nhập tên đăng nhập...'}
                />
              </div>
            </div>

            <div className="input-field">
              <label>Mật khẩu xác thực</label>
              <div className="with-icon">
                <Lock size={16} />
                <input
                  type="password"
                  required
                  autoComplete="current-password"
                  value={password}
                  onChange={(e) => setPassword(e.target.value)}
                  placeholder="Nhập mật khẩu..."
                />
              </div>
            </div>

            <button type="submit" className="btn-primary" disabled={loading} style={{ width: '100%' }}>
              {loading ? 'Đang cấp phát JWT & kiểm tra phạm vi cửa hàng...' : 'Đăng nhập Hệ thống ERP'}
            </button>
          </form>

          {/* Right: Store Admin Account Selector (DEV-only — ẩn hoàn toàn trên Production build) */}
          {IS_DEV && (
            <div className="card" style={{ padding: '1.65rem', display: 'grid', gap: '0.9rem' }}>
            <div>
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.25rem' }}>
                <Building2 size={18} className="text-primary" />
                <h3 style={{ fontSize: '1.05rem', margin: 0 }}>
                  {isPortLocked ? 'Tài khoản Quản trị Cửa hàng này' : '8 Cửa hàng Đơn ngành (Cổng :6001 → :6008)'}
                </h3>
              </div>
              <p className="text-muted" style={{ fontSize: '0.82rem', margin: 0 }}>
                Mật khẩu mặc định: <code>Admin@123</code>.{' '}
                {isPortLocked
                  ? 'Thử nhập tài khoản cửa hàng khác (VD: admin_pc / admin_fnb) để kiểm chứng lớp bảo vệ cô lập Store.'
                  : 'Chọn một cửa hàng bên dưới để kiểm nghiệm phân quyền & cô lập dữ liệu:'}
              </p>
            </div>

            <div style={{ display: 'grid', gap: '0.55rem', maxHeight: 420, overflowY: 'auto', paddingRight: 2 }}>
              {visibleAccounts.map((acc) => {
                const org = DEFAULT_ORGANIZATIONS.find((o) => o.organizationId === acc.organizationId);
                const isSelected = username === acc.username;
                return (
                  <button
                    key={acc.username}
                    type="button"
                    onClick={() => applyDemoAccount(acc)}
                    style={{
                      textAlign: 'left',
                      padding: '0.75rem 0.9rem',
                      borderRadius: 'var(--radius-md)',
                      background: isSelected ? 'var(--primary-soft)' : 'var(--bg-muted)',
                      border: isSelected ? '1.5px solid var(--primary)' : '1px solid var(--border-subtle)',
                      color: 'var(--text-main)',
                      transition: 'var(--transition-fast)',
                    }}
                  >
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
                      <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.88rem' }}>
                        {isSelected && <Check size={15} className="text-primary" />}
                        {acc.username}
                      </strong>
                      <div style={{ display: 'flex', gap: '0.35rem', alignItems: 'center' }}>
                        <span className="badge badge-primary">:{acc.adminPort}</span>
                        <span className={`badge ${acc.customerAuthMode === 'ECOSYSTEM_SSO' ? 'badge-info' : 'badge-neutral'}`}>
                          {acc.customerAuthMode === 'ECOSYSTEM_SSO' ? 'Liên chuỗi' : 'Cô lập'}
                        </span>
                      </div>
                    </div>
                    <div className="text-secondary" style={{ fontSize: '0.8rem', marginTop: '0.2rem', fontWeight: 500 }}>
                      {acc.organizationName}
                    </div>
                    <div className="text-muted" style={{ fontSize: '0.73rem', marginTop: '0.2rem' }}>
                      Ngành độc quyền: <strong>{org?.industries?.[0]?.industryName}</strong> · Storefront: <code>:{acc.storefrontPort}</code>
                    </div>
                    <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.3rem', marginTop: '0.4rem' }}>
                      {acc.groups.map((g) => (
                        <span key={g} className="badge badge-success" style={{ fontSize: '0.67rem', padding: '0.1rem 0.44rem' }}>
                          {GROUP_LABELS[g] || g}
                        </span>
                      ))}
                    </div>
                  </button>
                );
              })}
            </div>
          </div>
          )}
        </div>
      </div>
    </div>
  );
}

export default LoginPage;
