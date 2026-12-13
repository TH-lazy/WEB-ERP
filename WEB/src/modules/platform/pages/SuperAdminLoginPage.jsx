import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Crown, Lock, ShieldCheck, User } from 'lucide-react';
import { useSuperAdminAuth } from '../../../context/SuperAdminAuthContext';

export default function SuperAdminLoginPage() {
  const navigate = useNavigate();
  const { loginSuperAdmin } = useSuperAdminAuth();
  const [username, setUsername] = useState('superadmin');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    setError('');
    try {
      await loginSuperAdmin(username, password);
      navigate('/superadmin/tenants', { replace: true });
    } catch (err) {
      setError(err?.message || 'Đăng nhập SuperAdmin thất bại.');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div style={{ minHeight: '100vh', display: 'grid', placeItems: 'center', background: 'linear-gradient(135deg, #0f172a 0%, #1e293b 100%)', padding: '1.5rem' }}>
      <form className="card" onSubmit={handleSubmit} style={{ width: '100%', maxWidth: 420, padding: '2rem', display: 'flex', flexDirection: 'column', gap: '1rem' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: '0.65rem' }}>
          <div style={{ width: 42, height: 42, borderRadius: 10, background: '#2563eb', color: '#fff', display: 'grid', placeItems: 'center' }}>
            <Crown size={22} />
          </div>
          <div>
            <h1 style={{ margin: 0, fontSize: '1.2rem' }}>ERP ELITE — SaaS Control Plane</h1>
            <p className="text-muted" style={{ margin: 0, fontSize: '0.8rem' }}>Cổng Quản trị Nhà cung cấp Phần mềm (:7000)</p>
          </div>
        </div>

        {error && (
          <div className="alert alert-danger" role="alert" style={{ fontSize: '0.84rem' }}>
            {error}
          </div>
        )}

        <div className="input-field">
          <label>Tài khoản SuperAdmin</label>
          <div style={{ position: 'relative' }}>
            <User size={15} style={{ position: 'absolute', left: 10, top: '50%', transform: 'translateY(-50%)', opacity: 0.55 }} />
            <input
              required
              value={username}
              onChange={(e) => setUsername(e.target.value)}
              style={{ paddingLeft: 32, width: '100%' }}
              placeholder="superadmin"
            />
          </div>
        </div>

        <div className="input-field">
          <label>Mật khẩu</label>
          <div style={{ position: 'relative' }}>
            <Lock size={15} style={{ position: 'absolute', left: 10, top: '50%', transform: 'translateY(-50%)', opacity: 0.55 }} />
            <input
              type="password"
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              style={{ paddingLeft: 32, width: '100%' }}
              placeholder="••••••••"
            />
          </div>
        </div>

        <button type="submit" className="btn-primary" disabled={loading} style={{ width: '100%', justifyContent: 'center' }}>
          <ShieldCheck size={16} /> {loading ? 'Đang xác thực...' : 'Đăng nhập SuperAdmin Portal'}
        </button>

        <div className="text-muted" style={{ fontSize: '0.75rem', textAlign: 'center' }}>
          Phiên làm việc được cô lập hoàn toàn khỏi các cửa hàng Tenant Admin (:6001..:6009).
        </div>
      </form>
    </div>
  );
}
