import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { AlertCircle, Check, Globe2, Lock, Mail, Phone, Shield, ShoppingBag, User, UserPlus } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';

const IS_DEV = import.meta.env.DEV;

function CustomerLoginPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const { loginCustomer, registerCustomer, activeOrg, cart } = useTenantAuth();
  const explicitRedirect = searchParams.get('redirect');
  // U2: Nếu giỏ trống và không có redirect chỉ định -> điều hướng về /products thay vì /cart trống
  const redirectTo = explicitRedirect || (Array.isArray(cart) && cart.length > 0 ? '/cart' : '/products');

  const defaultDemoUser = activeOrg?.demoCustomerUsername || 'vip_0909123456';
  const isEcosystem = activeOrg?.customerAuthMode === 'ECOSYSTEM_SSO';

  const [mode, setMode] = useState(searchParams.get('mode') === 'register' ? 'register' : 'login');
  // U5 (Security): Chỉ điền sẵn tài khoản mẫu trong DEV; Production khởi tạo rỗng hoàn toàn
  const [username, setUsername] = useState(() => (IS_DEV ? defaultDemoUser : ''));
  const [password, setPassword] = useState(() => (IS_DEV ? 'Customer@123' : ''));
  // Register state
  const [regFullName, setRegFullName] = useState('');
  const [regPhone, setRegPhone] = useState('');
  const [regUsername, setRegUsername] = useState('');
  const [regEmail, setRegEmail] = useState('');
  const [regPassword, setRegPassword] = useState('');
  const [regConfirmPassword, setRegConfirmPassword] = useState('');

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleLoginSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    try {
      await loginCustomer(username, password);
      navigate(redirectTo, { replace: true });
    } catch (err) {
      setError(err.message || 'Đăng nhập thất bại.');
    } finally {
      setLoading(false);
    }
  };

  const handleRegisterSubmit = async (e) => {
    e.preventDefault();
    setError('');

    const cleanPhone = regPhone.replace(/[\s\-.()]/g, '');
    if (!/^\d{10,11}$/.test(cleanPhone)) {
      setError('Số điện thoại phải gồm 10–11 chữ số.');
      return;
    }
    if (regPassword.length < 8 || !/[A-Za-z]/.test(regPassword) || !/\d/.test(regPassword)) {
      setError('Mật khẩu phải dài tối thiểu 8 ký tự và có cả chữ cái lẫn chữ số.');
      return;
    }
    if (regPassword !== regConfirmPassword) {
      setError('Mật khẩu xác nhận không khớp.');
      return;
    }

    setLoading(true);
    try {
      await registerCustomer({
        fullName: regFullName,
        phone: cleanPhone,
        username: regUsername.trim() || cleanPhone,
        email: regEmail,
        password: regPassword,
      });
      navigate(redirectTo, { replace: true });
    } catch (err) {
      setError(err.message || 'Đăng ký tài khoản thất bại.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div style={{ maxWidth: 500, margin: '1.5rem auto' }}>
      <div className="card" style={{ padding: '2rem', display: 'grid', gap: '1.15rem' }}>
        <div style={{ textAlign: 'center', display: 'grid', justifyItems: 'center', gap: '0.45rem' }}>
          <span className="stat-icon" style={{ width: 46, height: 46 }}>
            {mode === 'login' ? <ShoppingBag size={22} /> : <UserPlus size={22} />}
          </span>
          <span className={`badge ${isEcosystem ? 'badge-info' : 'badge-neutral'}`}>
            {isEcosystem ? (
              <>
                <Globe2 size={13} /> Thành viên Liên chuỗi ELITE Group (SSO)
              </>
            ) : (
              <>
                <Shield size={13} /> Tài khoản Cô lập Riêng Cửa hàng (ISOLATED)
              </>
            )}
          </span>
          <h1 className="sf-display-title" style={{ fontSize: '1.45rem' }}>
            {mode === 'login' ? 'Đăng nhập Hội viên' : 'Đăng ký Tài khoản Mới'}
          </h1>
          <p className="text-muted" style={{ fontSize: '0.85rem', lineHeight: 1.5 }}>
            {isEcosystem ? (
              <>
                Một tài khoản <strong>ELITE Group</strong> duy nhất để đăng nhập, đặt hàng & tích/đổi điểm liên chuỗi giữa{' '}
                <strong>Mobile (:5001)</strong>, <strong>PC (:5002)</strong> và <strong>Điện Máy (:5003)</strong>.
              </>
            ) : (
              <>
                Dữ liệu tài khoản, đơn hàng và điểm thưởng được bảo mật & cô lập 100% riêng cho{' '}
                <strong>{activeOrg.organizationName}</strong> (tuân thủ NĐ 13/2023/NĐ-CP).
              </>
            )}
          </p>
        </div>

        <div className="tabs-bar" style={{ justifyContent: 'center', marginBottom: 0 }}>
          <button
            type="button"
            className={`tab-btn ${mode === 'login' ? 'active' : ''}`}
            onClick={() => {
              setMode('login');
              setError('');
            }}
          >
            <ShoppingBag size={14} /> Đăng nhập
          </button>
          <button
            type="button"
            className={`tab-btn ${mode === 'register' ? 'active' : ''}`}
            onClick={() => {
              setMode('register');
              setError('');
            }}
          >
            <UserPlus size={14} /> Đăng ký tài khoản mới
          </button>
        </div>

        {error && (
          <div className="alert-banner error">
            <AlertCircle size={16} /> <span>{error}</span>
          </div>
        )}

        {mode === 'login' ? (
          <form onSubmit={handleLoginSubmit} style={{ display: 'grid', gap: '1rem' }}>
            <div className="input-field">
              <label>Tài khoản / Số điện thoại</label>
              <div className="with-icon">
                <User size={16} />
                <input autoComplete="username" value={username} onChange={(e) => setUsername(e.target.value)} required />
              </div>
            </div>

            <div className="input-field">
              <label>Mật khẩu</label>
              <div className="with-icon">
                <Lock size={16} />
                <input type="password" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} required />
              </div>
            </div>

            <button type="submit" className="btn-primary" disabled={loading} style={{ width: '100%' }}>
              {loading ? 'Đang xác thực...' : 'Đăng nhập & Tiếp tục mua sắm'}
            </button>

            {IS_DEV && (
              <div className="surface-muted" style={{ fontSize: '0.8rem', display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '0.5rem', flexWrap: 'wrap' }}>
                <span className="text-muted">
                  Tài khoản mẫu: <code>{defaultDemoUser}</code> / <code>Customer@123</code>
                </span>
                <button
                  type="button"
                  className="btn-text"
                  style={{ fontSize: '0.78rem', padding: 0 }}
                  onClick={() => {
                    setUsername(defaultDemoUser);
                    setPassword('Customer@123');
                    setError('');
                  }}
                >
                  <Check size={13} /> Điền sẵn
                </button>
              </div>
            )}
          </form>
        ) : (
          <form onSubmit={handleRegisterSubmit} style={{ display: 'grid', gap: '0.9rem' }}>
            <div className="input-field">
              <label>Họ và tên *</label>
              <div className="with-icon">
                <User size={16} />
                <input
                  autoComplete="name"
                  value={regFullName}
                  onChange={(e) => setRegFullName(e.target.value)}
                  placeholder="Ví dụ: Nguyễn Minh Quân"
                  required
                />
              </div>
            </div>

            <div className="input-group-grid">
              <div className="input-field">
                <label>Số điện thoại *</label>
                <div className="with-icon">
                  <Phone size={16} />
                  <input
                    autoComplete="tel"
                    value={regPhone}
                    onChange={(e) => setRegPhone(e.target.value)}
                    placeholder="0909123456"
                    required
                  />
                </div>
              </div>
              <div className="input-field">
                <label>Tên đăng nhập (tùy chọn)</label>
                <input
                  autoComplete="username"
                  value={regUsername}
                  onChange={(e) => setRegUsername(e.target.value)}
                  placeholder="Mặc định theo SĐT"
                />
              </div>
            </div>

            <div className="input-field">
              <label>Email (tùy chọn)</label>
              <div className="with-icon">
                <Mail size={16} />
                <input
                  type="email"
                  autoComplete="email"
                  value={regEmail}
                  onChange={(e) => setRegEmail(e.target.value)}
                  placeholder="khachhang@example.com"
                />
              </div>
            </div>

            <div className="input-group-grid">
              <div className="input-field">
                <label>Mật khẩu *</label>
                <div className="with-icon">
                  <Lock size={16} />
                  <input
                    type="password"
                    autoComplete="new-password"
                    value={regPassword}
                    onChange={(e) => setRegPassword(e.target.value)}
                    placeholder="Tối thiểu 8 ký tự (chữ + số)"
                    required
                  />
                </div>
              </div>
              <div className="input-field">
                <label>Nhập lại mật khẩu *</label>
                <div className="with-icon">
                  <Lock size={16} />
                  <input
                    type="password"
                    autoComplete="new-password"
                    value={regConfirmPassword}
                    onChange={(e) => setRegConfirmPassword(e.target.value)}
                    placeholder="Nhập lại mật khẩu"
                    required
                  />
                </div>
              </div>
            </div>

            <button type="submit" className="btn-primary" disabled={loading} style={{ width: '100%' }}>
              {loading ? 'Đang tạo tài khoản...' : 'Đăng ký & Đăng nhập ngay'}
            </button>
          </form>
        )}
      </div>
    </div>
  );
}

export default CustomerLoginPage;
