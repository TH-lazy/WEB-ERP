import { useCallback, useEffect, useState } from 'react';
import { CheckCircle2, Layers, Plus, RefreshCw, ShieldAlert, ShieldCheck, XCircle } from 'lucide-react';
import { saasService } from '../../../services/saasService';

const DEPLOYMENT_MODELS = [
  { value: 'SINGLE_STORE', label: 'Gói 1 Cửa hàng (Single Store)' },
  { value: 'SINGLE_INDUSTRY_CHAIN', label: 'Gói Chuỗi Cửa hàng Cùng ngành' },
  { value: 'MULTI_INDUSTRY_CHAIN', label: 'Gói Chuỗi Đa ngành & Hệ sinh thái' },
];

const FEATURE_CODES = [
  'MODULE_INBOUND_LITE',
  'MODULE_STOREFRONT_SHOWCASE',
  'MODULE_MULTI_THEME',
  'MODULE_PROMOTIONS',
  'MODULE_POS_STANDARD',
  'MODULE_POS_TRADING_GRID',
  'MODULE_FNB_BOM',
  'MODULE_FNB_TABLE_KDS',
  'MODULE_STOREFRONT_ECOM',
  'MODULE_STOREFRONT_QR',
  'MODULE_STOREFRONT_CUSTOM_DOMAIN',
  'MODULE_ACCOUNTING',
  'MODULE_WORKFLOW',
  'MODULE_PRINT_DESIGNER',
  'MODULE_ECOSYSTEM',
];

const INITIAL_PLAN = {
  planCode: '',
  planName: '',
  description: '',
  deploymentModel: 'SINGLE_STORE',
  priceMonthlyVnd: 990000,
  priceYearlyVnd: 9900000,
  maxUsers: 20,
  maxBranches: 1,
  maxWarehouses: 2,
  maxProducts: 5000,
  maxStorageMb: 4096,
  maxIndustries: 1,
  trialDays: 14,
  defaultGraceDays: 7,
  lockLoginAfterGraceDays: 23,
  isActive: true,
};

export default function PlanCatalogPage() {
  const [plans, setPlans] = useState([]);
  const [entitlements, setEntitlements] = useState([]);
  const [requests, setRequests] = useState([]);
  const [auditLogs, setAuditLogs] = useState([]);
  const [tab, setTab] = useState('PLANS'); // PLANS | REQUESTS | AUDIT
  const [form, setForm] = useState(INITIAL_PLAN);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const [planRes, reqRes, auditRes] = await Promise.all([
        saasService.getPlatformPlans(true),
        saasService.getPlanRequests(''),
        saasService.getPlatformAuditLogs(1, 30),
      ]);
      setPlans(planRes?.data?.plans || []);
      setEntitlements(planRes?.data?.entitlements || []);
      setRequests(Array.isArray(reqRes?.data) ? reqRes.data : []);
      setAuditLogs(auditRes?.data?.items || auditRes?.data?.Items || []);
    } catch (err) {
      setError(err?.message || 'Không thể tải danh mục gói & yêu cầu.');
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const handleSavePlan = async (e) => {
    e.preventDefault();
    setSaving(true);
    setError('');
    setNotice('');
    try {
      await saasService.upsertPlatformPlan({
        ...form,
        priceMonthlyVnd: Number(form.priceMonthlyVnd) || 0,
        priceYearlyVnd: Number(form.priceYearlyVnd) || 0,
        maxUsers: Number(form.maxUsers) || 10,
        maxBranches: form.deploymentModel === 'SINGLE_STORE' ? 1 : Number(form.maxBranches) || 5,
        maxIndustries: form.deploymentModel === 'MULTI_INDUSTRY_CHAIN' ? Number(form.maxIndustries) || 9 : 1,
        maxWarehouses: Number(form.maxWarehouses) || 2,
        maxProducts: Number(form.maxProducts) || 3000,
        maxStorageMb: Number(form.maxStorageMb) || 2048,
        trialDays: Number(form.trialDays) || 14,
        defaultGraceDays: Number(form.defaultGraceDays) || 7,
        lockLoginAfterGraceDays: Number(form.lockLoginAfterGraceDays) || 23,
      });
      setNotice(`Đã lưu cấu hình gói ${form.planCode}.`);
      setForm(INITIAL_PLAN);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lưu gói thất bại.');
    } finally {
      setSaving(false);
    }
  };

  const toggleFeature = async (planCode, featureCode, current) => {
    try {
      await saasService.upsertPlanEntitlement({ planCode, featureCode, isEnabled: !current });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Cập nhật tính năng thất bại.');
    }
  };

  const handleReviewRequest = async (requestId, decision) => {
    try {
      await saasService.reviewPlanRequest(requestId, {
        decision,
        reviewNote: decision === 'APPROVED' ? 'Đã duyệt nâng cấp từ SuperAdmin Portal' : 'Từ chối yêu cầu',
        durationDays: 365,
      });
      setNotice(`Đã ${decision === 'APPROVED' ? 'duyệt' : 'từ chối'} yêu cầu.`);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Không thể xử lý yêu cầu.');
    }
  };

  const isEnabled = (planCode, featureCode) => {
    const found = entitlements.find((e) => (e.PlanCode || e.planCode) === planCode && (e.FeatureCode || e.featureCode) === featureCode);
    return Boolean(found?.IsEnabled ?? found?.isEnabled);
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            <Layers size={22} /> Quản trị Gói Dịch vụ, Ma trận Quyền lợi & Duyệt Yêu cầu
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Thiết lập Gói 1 cửa hàng, Chuỗi cùng ngành, Chuỗi đa ngành, chính sách ân hạn (Grace 7 ngày + Read-Only 23 ngày) và kiểm toán nền tảng.
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger"><ShieldAlert size={16} /> {error}</div>}
      {notice && <div className="alert alert-success"><CheckCircle2 size={16} /> {notice}</div>}

      <div style={{ display: 'flex', gap: 8 }}>
        <button type="button" className={tab === 'PLANS' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('PLANS')}>
          Danh mục Gói & Entitlements ({plans.length})
        </button>
        <button type="button" className={tab === 'REQUESTS' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('REQUESTS')}>
          Yêu cầu Nâng cấp / Gia hạn ({requests.filter((r) => (r.Status || r.status) === 'PENDING').length} chờ)
        </button>
        <button type="button" className={tab === 'AUDIT' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('AUDIT')}>
          Nhật ký Kiểm toán SuperAdmin ({auditLogs.length})
        </button>
      </div>

      {tab === 'PLANS' && (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <form className="card" onSubmit={handleSavePlan} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
            <div className="input-field">
              <label>Mã gói *</label>
              <input required value={form.planCode} onChange={(e) => setForm({ ...form, planCode: e.target.value.toUpperCase() })} placeholder="VD: PKG_CHAIN_PRO" />
            </div>
            <div className="input-field">
              <label>Tên gói *</label>
              <input required value={form.planName} onChange={(e) => setForm({ ...form, planName: e.target.value })} placeholder="Gói Chuỗi Chuyên nghiệp" />
            </div>
            <div className="input-field">
              <label>Mô hình kinh doanh *</label>
              <select value={form.deploymentModel} onChange={(e) => setForm({ ...form, deploymentModel: e.target.value })}>
                {DEPLOYMENT_MODELS.map((m) => <option key={m.value} value={m.value}>{m.label}</option>)}
              </select>
            </div>
            <div className="input-field">
              <label>Giá tháng (₫)</label>
              <input type="number" min="0" value={form.priceMonthlyVnd} onChange={(e) => setForm({ ...form, priceMonthlyVnd: e.target.value })} />
            </div>
            <div className="input-field">
              <label>Số Chi nhánh tối đa</label>
              <input type="number" min="1" disabled={form.deploymentModel === 'SINGLE_STORE'} value={form.deploymentModel === 'SINGLE_STORE' ? 1 : form.maxBranches} onChange={(e) => setForm({ ...form, maxBranches: e.target.value })} />
            </div>
            <div className="input-field">
              <label>Số Ngành tối đa</label>
              <input type="number" min="1" max="9" disabled={form.deploymentModel !== 'MULTI_INDUSTRY_CHAIN'} value={form.deploymentModel !== 'MULTI_INDUSTRY_CHAIN' ? 1 : form.maxIndustries} onChange={(e) => setForm({ ...form, maxIndustries: e.target.value })} />
            </div>
            <div className="input-field">
              <label>Số User tối đa</label>
              <input type="number" min="1" value={form.maxUsers} onChange={(e) => setForm({ ...form, maxUsers: e.target.value })} />
            </div>
            <div className="input-field">
              <label>Ân hạn (ngày)</label>
              <input type="number" min="0" value={form.defaultGraceDays} onChange={(e) => setForm({ ...form, defaultGraceDays: e.target.value })} />
            </div>
            <button type="submit" className="btn-primary" disabled={saving}>
              <Plus size={15} /> {saving ? 'Đang lưu...' : 'Lưu / Cập nhật Gói'}
            </button>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã gói / Tên</th>
                  <th>Mô hình</th>
                  <th className="num-cell">Giá / tháng</th>
                  <th className="num-cell">Chi nhánh · Ngành · Users</th>
                  <th>Ân hạn / Read-Only</th>
                  <th>Ma trận Module (Bấm để bật/tắt)</th>
                </tr>
              </thead>
              <tbody>
                {plans.map((p) => {
                  const code = p.PlanCode || p.planCode;
                  return (
                    <tr key={code}>
                      <td>
                        <strong>{code}</strong>
                        <div className="text-muted" style={{ fontSize: '0.78rem' }}>{p.PlanName || p.planName}</div>
                      </td>
                      <td><span className="badge badge-info">{p.DeploymentModel || p.deploymentModel}</span></td>
                      <td className="num-cell tabular">{Number(p.PriceMonthlyVnd ?? p.priceMonthlyVnd ?? 0).toLocaleString('vi-VN')} ₫</td>
                      <td className="num-cell tabular">
                        {p.MaxBranches ?? p.maxBranches} CN · {p.MaxIndustries ?? p.maxIndustries ?? 1} Ngành · {p.MaxUsers ?? p.maxUsers} Users
                      </td>
                      <td>{p.DefaultGraceDays ?? 7}d Grace + {p.LockLoginAfterGraceDays ?? 23}d RO</td>
                      <td>
                        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }}>
                          {FEATURE_CODES.map((fc) => {
                            const on = isEnabled(code, fc);
                            return (
                              <button
                                key={fc}
                                type="button"
                                onClick={() => toggleFeature(code, fc, on)}
                                className={`badge ${on ? 'badge-success' : 'badge-neutral'}`}
                                style={{ cursor: 'pointer', border: 'none', fontSize: '0.7rem' }}
                              >
                                {fc.replace('MODULE_', '')}
                              </button>
                            );
                          })}
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'REQUESTS' && (
        <div className="card" style={{ overflowX: 'auto' }}>
          <table className="data-table">
            <thead>
              <tr>
                <th>Doanh nghiệp</th>
                <th>Gói hiện tại → Yêu cầu</th>
                <th>Loại / Ghi chú</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {requests.length === 0 ? (
                <tr><td colSpan={5} style={{ textAlign: 'center', padding: '1.5rem' }} className="text-muted">Chưa có yêu cầu nâng cấp / gia hạn nào.</td></tr>
              ) : requests.map((r) => {
                const st = r.Status || r.status;
                const id = r.RequestId || r.requestId;
                return (
                  <tr key={id}>
                    <td><strong>{r.OrganizationCode || r.organizationCode}</strong></td>
                    <td><code>{r.CurrentPlanCode || '—'}</code> → <strong>{r.RequestedPlanCode || r.requestedPlanCode}</strong> ({r.RequestedCycle})</td>
                    <td>{r.RequestType} — {r.RequestNote || '—'}</td>
                    <td><span className={`badge ${st === 'APPROVED' ? 'badge-success' : st === 'REJECTED' ? 'badge-danger' : 'badge-warning'}`}>{st}</span></td>
                    <td>
                      {st === 'PENDING' && (
                        <div style={{ display: 'flex', gap: 6 }}>
                          <button type="button" className="btn-primary btn-sm" onClick={() => handleReviewRequest(id, 'APPROVED')}><ShieldCheck size={14} /> Duyệt</button>
                          <button type="button" className="btn-secondary btn-sm" onClick={() => handleReviewRequest(id, 'REJECTED')}><XCircle size={14} /> Từ chối</button>
                        </div>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'AUDIT' && (
        <div className="card" style={{ overflowX: 'auto' }}>
          <table className="data-table">
            <thead>
              <tr>
                <th>Thời gian</th>
                <th>Người thực hiện</th>
                <th>Hành động</th>
                <th>Đối tượng</th>
                <th>Nội dung</th>
              </tr>
            </thead>
            <tbody>
              {auditLogs.map((a) => (
                <tr key={a.PlatformAuditId || a.platformAuditId}>
                  <td>{new Date(a.CreatedAtUtc || a.createdAtUtc).toLocaleString('vi-VN')}</td>
                  <td><code>{a.ActorUsername || a.actorUsername}</code></td>
                  <td><span className="badge badge-info">{a.ActionType || a.actionType}</span></td>
                  <td>{a.TargetOrgCode || a.targetOrgCode || 'PLATFORM'}</td>
                  <td>{a.Summary || a.summary}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
