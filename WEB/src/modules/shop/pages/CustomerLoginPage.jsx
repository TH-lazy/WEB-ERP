import { useState } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { AlertCircle, Check, Globe2, Lock, Shield, ShoppingBag, User } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';

function CustomerLoginPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const redirectTo = searchParams.get('redirect') || '/cart';
  const { loginCustomer, activeOrg } = useTenantAuth();

  const defaultDemoUser = activeOrg?.demoCustomerUsername || 'vip_0909123456';
  const isEcosystem = activeOrg?.customerAuthMode === 'ECOSYSTEM_SSO';

  const [username, setUsername] = useState(defaultDemoUser);
  const [password, setPassword] = useState('Customer@123');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e) => {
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

  return (
    <div style={{ maxWidth: 480, margin: '1.5rem auto' }}>
      <form onSubmit={handleSubmit} className="card" style={{ padding: '2rem', display: 'grid', gap: '1.15rem' }}>
        <div style={{ textAlign: 'center', display: 'grid', justifyItems: 'center', gap: '0.45rem' }}>
          <span className="stat-icon" style={{ width: 46, height: 46 }}>
            <ShoppingBag size={22} />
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
          <h1 className="sf-display-title" style={{ fontSize: '1.45rem' }}>Đăng nhập Hội viên</h1>
          <p className="text-muted" style={{ fontSize: '0.85rem', lineHeight: 1.5 }}>
            {isEcosystem ? (
              <>
                Một tài khoản <strong>ELITE Group</strong> duy nhất để đăng nhập & tích/đổi điểm liên chuỗi giữa{' '}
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

        {error && (
          <div className="alert-banner error">
            <AlertCircle size={16} /> <span>{error}</span>
          </div>
        )}

        <div className="input-field">
          <label>Tài khoản khách hàng</label>
          <div className="with-icon">
            <User size={16} />
            <input value={username} onChange={(e) => setUsername(e.target.value)} required />
          </div>
        </div>

        <div className="input-field">
          <label>Mật khẩu</label>
          <div className="with-icon">
            <Lock size={16} />
            <input type="password" value={password} onChange={(e) => setPassword(e.target.value)} required />
          </div>
        </div>

        <button type="submit" className="btn-primary" disabled={loading} style={{ width: '100%' }}>
          {loading ? 'Đang xác thực...' : 'Đăng nhập & Tiếp tục mua sắm'}
        </button>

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
      </form>
    </div>
  );
}

export default CustomerLoginPage;
