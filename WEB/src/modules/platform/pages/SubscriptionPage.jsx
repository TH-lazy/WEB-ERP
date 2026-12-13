import { useCallback, useEffect, useState } from 'react';
import { Check, Crown, HardDrive, Package, RefreshCw, Users, Warehouse } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { platformService } from '../../../services/platformService';
import { saasService } from '../../../services/saasService';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function QuotaBar({ label, used, max, unit = '', iconElement }) {
  const pct = max > 0 ? Math.min(100, Math.round((Number(used || 0) / Number(max)) * 100)) : 0;
  return (
    <div className="card" style={{ padding: '0.9rem' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.4rem' }}>
        <span style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', fontWeight: 600 }}>
          {iconElement} {label}
        </span>
        <span style={{ fontFamily: 'var(--font-mono)', fontSize: '0.88rem' }}>
          {Number(used || 0).toLocaleString('vi-VN')}{unit} / {Number(max || 0).toLocaleString('vi-VN')}{unit} ({pct}%)
        </span>
      </div>
      <div style={{ height: 8, borderRadius: 99, background: 'var(--border-color, #e2e8f0)', overflow: 'hidden' }}>
        <div style={{ width: `${pct}%`, height: '100%', background: pct >= 85 ? '#dc2626' : '#0d7377', transition: 'width 0.3s' }} />
      </div>
    </div>
  );
}

function SubscriptionPage() {
  const { activeOrg } = useTenantAuth();
  const [plans, setPlans] = useState([]);
  const [current, setCurrent] = useState(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [pRes, cRes] = await Promise.all([
        platformService.getPlans(),
        platformService.getCurrentSubscription(activeOrg?.organizationId),
      ]);
      setPlans(pRes?.data || pRes || []);
      setCurrent(cRes?.data || cRes || null);
    } catch (err) {
      setError(err.message || 'Không tải được dữ liệu Gói thuê bao SaaS.');
    } finally {
      setLoading(false);
    }
  }, [activeOrg?.organizationId]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleSelectPlan = async (planCode) => {
    setError('');
    setNotice('');
    try {
      await saasService.requestPlanChange({
        organizationCode: activeOrg?.organizationCode || 'STORE',
        requestedPlanCode: planCode,
        requestedCycle: 'YEARLY',
        requestType: planCode === activePlanCode ? 'RENEW' : 'UPGRADE',
        requestNote: `Yêu cầu từ Admin ${activeOrg?.organizationName || ''}`,
      });
      setNotice(`Đã gửi yêu cầu ${planCode === activePlanCode ? 'gia hạn' : 'nâng cấp sang'} gói ${planCode} tới Quản trị Nền tảng (SuperAdmin) để phê duyệt.`);
    } catch (err) {
      setError(err.message);
    }
  };

  const activePlanCode = current?.PlanCode ?? current?.planCode;

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Crown size={22} /> Gói thuê bao SaaS &amp; Hạn mức Tài nguyên (Quota Metering)
          </h1>
          <p className="text-muted">
            Quản trị gói dịch vụ thương mại cho cửa hàng <strong>{activeOrg?.organizationName}</strong> — tự động đo đếm nhân sự, kho, sản phẩm và dung lượng tệp.
          </p>
        </div>
        <button type="button" className="btn-outline" onClick={loadData} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      {current && (
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(230px, 1fr))', gap: '0.85rem', marginBottom: '1.5rem' }}>
          <QuotaBar label="Nhân sự quản trị" used={current.UsedUsers ?? current.usedUsers} max={current.MaxUsers ?? current.maxUsers} iconElement={<Users size={16} />} />
          <QuotaBar label="Số lượng Kho" used={current.UsedWarehouses ?? current.usedWarehouses} max={current.MaxWarehouses ?? current.maxWarehouses} iconElement={<Warehouse size={16} />} />
          <QuotaBar label="Danh mục Sản phẩm" used={current.UsedProducts ?? current.usedProducts} max={current.MaxProducts ?? current.maxProducts} iconElement={<Package size={16} />} />
          <QuotaBar label="Dung lượng File" used={current.UsedStorageMb ?? current.usedStorageMb} max={current.MaxStorageMb ?? current.maxStorageMb} unit=" MB" iconElement={<HardDrive size={16} />} />
        </div>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(280px, 1fr))', gap: '1rem' }}>
        {plans.map((p) => {
          const code = p.PlanCode ?? p.planCode;
          const isCurrent = code === activePlanCode;
          return (
            <div key={code} className="card" style={{ padding: '1.25rem', border: isCurrent ? '2px solid #0d7377' : undefined, display: 'flex', flexDirection: 'column', justifyContent: 'space-between' }}>
              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.4rem' }}>
                  <h3 style={{ margin: 0 }}>{p.PlanName ?? p.planName}</h3>
                  {isCurrent && <span className="badge badge-success">Đang dùng</span>}
                </div>
                <p className="text-muted" style={{ fontSize: '0.86rem', minHeight: 42 }}>{p.Description ?? p.description}</p>
                <div style={{ fontSize: '1.45rem', fontWeight: 800, color: '#0d7377', margin: '0.75rem 0' }}>
                  {fmtVnd(p.PriceMonthlyVnd ?? p.priceMonthlyVnd)} <span style={{ fontSize: '0.8rem', fontWeight: 500 }}>/ tháng</span>
                </div>
                <ul style={{ listStyle: 'none', padding: 0, margin: '0 0 1rem', fontSize: '0.88rem', lineHeight: 1.8 }}>
                  <li><Check size={14} /> Tối đa <strong>{p.MaxUsers ?? p.maxUsers}</strong> nhân sự &amp; <strong>{p.MaxWarehouses ?? p.maxWarehouses}</strong> kho</li>
                  <li><Check size={14} /> Tối đa <strong>{Number(p.MaxProducts ?? p.maxProducts).toLocaleString('vi-VN')}</strong> sản phẩm</li>
                  <li><Check size={14} /> Dung lượng lưu trữ <strong>{Number(p.MaxStorageMb ?? p.maxStorageMb).toLocaleString('vi-VN')} MB</strong></li>
                  <li><Check size={14} /> Sổ cái Kế toán GL (TT200): <strong>{(p.IncludesAccounting ?? p.includesAccounting) ? 'Có' : 'Không'}</strong></li>
                  <li><Check size={14} /> Phê duyệt Đa cấp Workflow: <strong>{(p.IncludesWorkflow ?? p.includesWorkflow) ? 'Có' : 'Không'}</strong></li>
                  <li><Check size={14} /> Tích điểm Liên chuỗi SSO: <strong>{(p.IncludesEcosystem ?? p.includesEcosystem) ? 'Có' : 'Không'}</strong></li>
                </ul>
              </div>
              <button
                type="button"
                className={isCurrent ? 'btn-outline' : 'btn-primary'}
                disabled={isCurrent}
                onClick={() => handleSelectPlan(code)}
                style={{ width: '100%' }}
              >
                {isCurrent ? 'Gói hiện tại' : `Chuyển sang gói ${code}`}
              </button>
            </div>
          );
        })}
      </div>
    </div>
  );
}

export default SubscriptionPage;
