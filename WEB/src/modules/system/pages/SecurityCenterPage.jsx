import { useCallback, useEffect, useState } from 'react';
import { KeyRound, Laptop, LogOut, RefreshCw, ShieldCheck, ShieldOff, Smartphone } from 'lucide-react';
import { apiRequest } from '../../../services/apiClient';

function SecurityCenterPage() {
  const [sessions, setSessions] = useState([]);
  const [mfaStatus, setMfaStatus] = useState({ isEnabled: false });
  const [mfaEnroll, setMfaEnroll] = useState(null);
  const [totpCode, setTotpCode] = useState('');
  const [recoveryCodes, setRecoveryCodes] = useState([]);
  const [pwdForm, setPwdForm] = useState({ currentPassword: '', newPassword: '', confirmPassword: '' });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [sRes, mRes] = await Promise.all([
        apiRequest('/api/me/sessions'),
        apiRequest('/api/me/mfa'),
      ]);
      setSessions(sRes?.data || []);
      setMfaStatus(mRes?.data || { isEnabled: false });
    } catch (err) {
      setError(err.message || 'Không tải được trạng thái phiên & MFA từ IdentityService.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleRevokeSession = async (sessionId) => {
    setError('');
    setNotice('');
    try {
      await apiRequest(`/api/me/sessions/${sessionId}`, { method: 'DELETE' });
      setNotice('Đã thu hồi phiên đăng nhập thành công.');
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleRevokeAll = async () => {
    setError('');
    setNotice('');
    try {
      const res = await apiRequest('/api/me/sessions/revoke-all', { method: 'POST' });
      setNotice(`Đã đăng xuất toàn bộ ${res?.data?.revokedCount ?? 0} phiên trên mọi thiết bị.`);
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleChangePassword = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    if (pwdForm.newPassword !== pwdForm.confirmPassword) {
      setError('Xác nhận mật khẩu mới không khớp.');
      return;
    }
    try {
      await apiRequest('/api/auth/change-password', {
        method: 'POST',
        body: { currentPassword: pwdForm.currentPassword, newPassword: pwdForm.newPassword },
      });
      setPwdForm({ currentPassword: '', newPassword: '', confirmPassword: '' });
      setNotice('Đã đổi mật khẩu thành công (PBKDF2 100k) và thu hồi toàn bộ phiên cũ.');
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleEnrollMfa = async () => {
    setError('');
    setNotice('');
    try {
      const res = await apiRequest('/api/me/mfa/enroll', { method: 'POST' });
      setMfaEnroll(res?.data || null);
      setRecoveryCodes([]);
    } catch (err) {
      setError(err.message);
    }
  };

  const handleVerifyMfa = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      const res = await apiRequest('/api/me/mfa/verify', {
        method: 'POST',
        body: { code: totpCode },
      });
      setRecoveryCodes(res?.data?.recoveryCodes || []);
      setMfaEnroll(null);
      setTotpCode('');
      setNotice('Đã kích hoạt bảo mật 2 lớp (TOTP MFA). Hãy lưu lại 8 mã khôi phục bên dưới!');
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleDisableMfa = async () => {
    setError('');
    setNotice('');
    try {
      await apiRequest('/api/me/mfa/disable', { method: 'POST' });
      setMfaEnroll(null);
      setRecoveryCodes([]);
      setNotice('Đã tắt bảo mật 2 lớp (MFA).');
      loadData();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <ShieldCheck size={22} /> Trung tâm Bảo mật, Phiên đăng nhập &amp; MFA (TOTP)
          </h1>
          <p className="text-muted">
            Quản lý thiết bị đang đăng nhập, cưỡng bức đăng xuất tất cả thiết bị, đổi mật khẩu PBKDF2 và bật xác thực 2 lớp Google/Microsoft Authenticator.
          </p>
        </div>
        <button type="button" className="btn-outline" onClick={loadData} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(340px, 1fr))', gap: '1rem', marginBottom: '1.25rem' }}>
        {/* MFA TOTP Card */}
        <div className="card" style={{ padding: '1.15rem' }}>
          <h3 style={{ display: 'flex', alignItems: 'center', gap: '0.45rem', marginBottom: '0.5rem' }}>
            <Smartphone size={18} /> Bảo mật 2 lớp (TOTP MFA)
          </h3>
          <p className="text-muted" style={{ fontSize: '0.86rem', marginBottom: '0.85rem' }}>
            Trạng thái hiện tại:{' '}
            <strong style={{ color: mfaStatus.isEnabled ? '#16a34a' : '#d97706' }}>
              {mfaStatus.isEnabled ? 'Đang bật (Khuyến nghị cho Admin)' : 'Chưa kích hoạt'}
            </strong>
          </p>

          {!mfaStatus.isEnabled && !mfaEnroll && (
            <button type="button" className="btn-primary" onClick={handleEnrollMfa}>
              <ShieldCheck size={15} /> Khởi tạo TOTP Authenticator
            </button>
          )}

          {mfaEnroll && (
            <form onSubmit={handleVerifyMfa} style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
              <div style={{ padding: '0.65rem', borderRadius: 8, background: 'var(--bg-subtle, #f1f5f9)', fontSize: '0.82rem', wordBreak: 'break-all' }}>
                <div><strong>Khóa bí mật Base32:</strong> <code>{mfaEnroll.secretBase32}</code></div>
                <div style={{ marginTop: 4 }}><strong>URI (nhập vào app Authenticator):</strong> <code>{mfaEnroll.otpAuthUri}</code></div>
              </div>
              <div style={{ display: 'flex', gap: '0.5rem' }}>
                <input
                  className="form-control"
                  required
                  maxLength={6}
                  placeholder="Nhập mã 6 số từ ứng dụng"
                  value={totpCode}
                  onChange={(e) => setTotpCode(e.target.value)}
                />
                <button type="submit" className="btn-primary">Xác nhận bật</button>
              </div>
            </form>
          )}

          {mfaStatus.isEnabled && (
            <button type="button" className="btn-outline" onClick={handleDisableMfa}>
              <ShieldOff size={15} /> Tắt bảo mật 2 lớp
            </button>
          )}

          {recoveryCodes.length > 0 && (
            <div style={{ marginTop: '0.85rem', padding: '0.75rem', borderRadius: 8, border: '1px solid #16a34a' }}>
              <strong>8 Mã khôi phục dùng 1 lần (lưu ngoại tuyến ngay):</strong>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.35rem', marginTop: '0.45rem', fontFamily: 'var(--font-mono)' }}>
                {recoveryCodes.map((c) => <code key={c}>{c}</code>)}
              </div>
            </div>
          )}
        </div>

        {/* Change Password Card */}
        <div className="card" style={{ padding: '1.15rem' }}>
          <h3 style={{ display: 'flex', alignItems: 'center', gap: '0.45rem', marginBottom: '0.75rem' }}>
            <KeyRound size={18} /> Đổi mật khẩu (Tự thu hồi phiên cũ)
          </h3>
          <form onSubmit={handleChangePassword} style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
            <input
              type="password"
              className="form-control"
              required
              placeholder="Mật khẩu hiện tại"
              value={pwdForm.currentPassword}
              onChange={(e) => setPwdForm({ ...pwdForm, currentPassword: e.target.value })}
            />
            <input
              type="password"
              className="form-control"
              required
              minLength={8}
              placeholder="Mật khẩu mới (tối thiểu 8 ký tự)"
              value={pwdForm.newPassword}
              onChange={(e) => setPwdForm({ ...pwdForm, newPassword: e.target.value })}
            />
            <input
              type="password"
              className="form-control"
              required
              minLength={8}
              placeholder="Nhập lại mật khẩu mới"
              value={pwdForm.confirmPassword}
              onChange={(e) => setPwdForm({ ...pwdForm, confirmPassword: e.target.value })}
            />
            <button type="submit" className="btn-primary">Cập nhật mật khẩu</button>
          </form>
        </div>
      </div>

      {/* Active Sessions Table */}
      <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem', flexWrap: 'wrap', gap: '0.5rem' }}>
          <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: '0.45rem' }}>
            <Laptop size={18} /> Danh sách Phiên đăng nhập ({sessions.length})
          </h3>
          <button type="button" className="btn-outline btn-sm" onClick={handleRevokeAll}>
            <LogOut size={14} /> Đăng xuất tất cả thiết bị
          </button>
        </div>
        <table className="data-table" style={{ width: '100%' }}>
          <thead>
            <tr>
              <th>Mã phiên (SID)</th>
              <th>IP / Thiết bị</th>
              <th>Đăng nhập lúc (UTC)</th>
              <th>Hết hạn (UTC)</th>
              <th>Trạng thái</th>
              <th style={{ textAlign: 'right' }}>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {sessions.map((s) => (
              <tr key={s.sessionId}>
                <td><code>{String(s.sessionId).slice(0, 12)}...</code></td>
                <td>
                  <div>{s.ipAddress || 'unknown'}</div>
                  <small className="text-muted">{String(s.userAgent || '').slice(0, 48)}</small>
                </td>
                <td>{String(s.loginAtUtc || '').replace('T', ' ').slice(0, 19)}</td>
                <td>{String(s.expiredAtUtc || '').replace('T', ' ').slice(0, 19)}</td>
                <td>
                  <span className={`badge ${s.isRevoked ? 'badge-secondary' : 'badge-success'}`}>
                    {s.isRevoked ? `Đã thu hồi (${s.revokedReason || 'Revoked'})` : 'Đang hoạt động'}
                  </span>
                </td>
                <td style={{ textAlign: 'right' }}>
                  {!s.isRevoked && (
                    <button type="button" className="btn-outline btn-sm" onClick={() => handleRevokeSession(s.sessionId)}>
                      Thu hồi
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default SecurityCenterPage;
