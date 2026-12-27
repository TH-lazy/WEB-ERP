import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Building2,
  CheckCircle2,
  Crown,
  ExternalLink,
  Globe,
  KeyRound,
  Lock,
  Plus,
  RefreshCw,
  Search,
  ShieldAlert,
  Unlock,
} from 'lucide-react';
import { saasService } from '../../../services/saasService';

const INDUSTRY_OPTIONS = [
  { code: 'IND-MOBILE', name: 'Điện thoại & Tablet' },
  { code: 'IND-PC', name: 'Máy tính, Laptop & Linh kiện' },
  { code: 'IND-APPLIANCE', name: 'Điện máy & Điện lạnh' },
  { code: 'IND-FASHION', name: 'Thời trang Nam Nữ' },
  { code: 'IND-FOOTWEAR', name: 'Giày dép & Túi xách' },
  { code: 'IND-JEWELRY', name: 'Vàng bạc & Đá quý' },
  { code: 'IND-BEAUTY', name: 'Mỹ phẩm & Chăm sóc da' },
  { code: 'IND-FNB', name: 'Nhà hàng, Cafe & Đồ uống (F&B)' },
  { code: 'IND-GROCERY', name: 'Siêu thị & Tạp hóa (FMCG)' },
];

const STOREFRONT_MODES = [
  { value: 'ECOMMERCE', label: 'E-Commerce (Web bán hàng đầy đủ)' },
  { value: 'QR_ORDER', label: 'QR Menu (Gọi món tại bàn F&B)' },
  { value: 'SHOWCASE_CATALOG', label: 'Showcase (Trưng bày + Bảng giá live)' },
  { value: 'DISABLED', label: 'Tắt Storefront (Chỉ dùng ERP/POS)' },
];

const DEFAULT_PLAN_OPTIONS = [
  { code: 'PKG_CATALOG_SHOWCASE', label: 'PKG_CATALOG_SHOWCASE — Gói Cơ Bản (Showcase)' },
  { code: 'PKG_SINGLE_STD', label: 'PKG_SINGLE_STD — Gói 1 Cửa Hàng Tiêu chuẩn' },
  { code: 'PKG_SINGLE_PRO', label: 'PKG_SINGLE_PRO — Gói 1 Cửa Hàng Chuyên nghiệp' },
  { code: 'PKG_CHAIN_SINGLE_IND', label: 'PKG_CHAIN_SINGLE_IND — Chuỗi Cùng Ngành' },
  { code: 'PKG_CHAIN_MULTI_IND', label: 'PKG_CHAIN_MULTI_IND — Chuỗi Đa Ngành' },
  { code: 'STARTER', label: 'STARTER — Khởi Nghiệp' },
  { code: 'GROWTH', label: 'GROWTH — Tăng Trưởng' },
  { code: 'ENTERPRISE', label: 'ENTERPRISE — Tập Đoàn (Full ERP)' },
];

function resolveTenantHubBaseUrl() {
  const configured = import.meta.env.VITE_TENANT_HUB_URL;
  if (configured) return String(configured).replace(/\/+$/, '');
  if (typeof window !== 'undefined' && window.location.port === '7000') {
    return `${window.location.protocol}//${window.location.hostname}:6100`;
  }
  return typeof window !== 'undefined' ? window.location.origin : '';
}

const INITIAL_WIZARD = {
  organizationCode: '',
  organizationName: '',
  slug: '',
  primaryIndustryCode: 'IND-JEWELRY',
  storefrontMode: 'ECOMMERCE',
  primaryColor: '#2563eb',
  hotline: '',
  headquarters: '',
  ownerEmail: '',
  ownerPhone: '',
  taxCode: '',
  planCode: 'GROWTH',
  billingCycle: 'YEARLY',
  durationDays: 365,
  licenseStatus: 'ACTIVE',
  adminUsername: '',
  adminPassword: '',
  adminDisplayName: '',
  defaultWarehouseCode: '',
};

export default function PlatformTenantConsolePage() {
  const [orgs, setOrgs] = useState([]);
  const [licenses, setLicenses] = useState([]);
  const [planOptions, setPlanOptions] = useState(DEFAULT_PLAN_OPTIONS);
  const tenantHubBaseUrl = useMemo(() => resolveTenantHubBaseUrl(), []);
  const [keyword, setKeyword] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  // Wizard Modal state
  const [showWizard, setShowWizard] = useState(false);
  const [wizardForm, setWizardForm] = useState(INITIAL_WIZARD);
  const [submitting, setSubmitting] = useState(false);
  const [provisionResult, setProvisionResult] = useState(null);

  // License Modal state
  const [licModalOrg, setLicModalOrg] = useState(null);
  const [licForm, setLicForm] = useState({
    planCode: 'GROWTH',
    status: 'ACTIVE',
    billingCycle: 'YEARLY',
    durationDays: 365,
    maxUsersOverride: '',
    maxBranchesOverride: '',
    notes: '',
  });

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [orgRes, licRes, planRes] = await Promise.all([
        saasService.getPlatformOrganizations({ keyword, lifecycleStatus: statusFilter, page: 1, pageSize: 100 }),
        saasService.getAllLicenses(),
        saasService.getPlatformPlans(false).catch(() => null),
      ]);
      setOrgs(orgRes?.data?.items || orgRes?.data?.Items || []);
      setLicenses(Array.isArray(licRes?.data) ? licRes.data : []);
      const rawPlans = planRes?.data?.plans || planRes?.data?.Plans || (Array.isArray(planRes?.data) ? planRes.data : []);
      if (Array.isArray(rawPlans) && rawPlans.length > 0) {
        setPlanOptions(
          rawPlans.map((p) => {
            const code = p.PlanCode || p.planCode;
            const name = p.PlanName || p.planName || code;
            return { code, label: `${code} — ${name}` };
          })
        );
      }
    } catch (err) {
      setError(err?.message || 'Không thể tải danh sách doanh nghiệp & gói License (yêu cầu quyền Platform SuperAdmin).');
    } finally {
      setLoading(false);
    }
  }, [keyword, statusFilter]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const licenseByOrgId = useMemo(() => {
    const map = new Map();
    licenses.forEach((l) => {
      const id = l.OrganizationId || l.organizationId;
      if (id) map.set(String(id).toLowerCase(), l);
    });
    return map;
  }, [licenses]);

  const stats = useMemo(() => {
    const total = orgs.length;
    const active = orgs.filter((o) => (o.LifecycleStatus || o.lifecycleStatus || 'ACTIVE') === 'ACTIVE').length;
    const suspended = orgs.filter((o) => ['SUSPENDED', 'CLOSED'].includes(o.LifecycleStatus || o.lifecycleStatus)).length;
    const expiring = licenses.filter((l) => Number(l.DaysRemaining ?? l.daysRemaining ?? 999) <= 30).length;
    return { total, active, suspended, expiring };
  }, [orgs, licenses]);

  const handleProvision = async (e) => {
    e.preventDefault();
    setSubmitting(true);
    setError('');
    setNotice('');
    try {
      const ind = INDUSTRY_OPTIONS.find((i) => i.code === wizardForm.primaryIndustryCode);
      const res = await saasService.provisionOrganization({
        ...wizardForm,
        industryName: ind?.name || wizardForm.primaryIndustryCode,
        durationDays: Number(wizardForm.durationDays) || 365,
      });
      setProvisionResult(res?.data || null);
      setNotice('Đã khởi tạo doanh nghiệp, gói License và tài khoản Admin thành công!');
      await loadData();
    } catch (err) {
      setError(err?.message || 'Khởi tạo doanh nghiệp thất bại.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleToggleSuspend = async (org) => {
    const orgId = org.OrganizationId || org.organizationId;
    const currentStatus = org.LifecycleStatus || org.lifecycleStatus || 'ACTIVE';
    const nextStatus = currentStatus === 'SUSPENDED' ? 'ACTIVE' : 'SUSPENDED';
    setError('');
    setNotice('');
    try {
      await saasService.updateOrganizationStatus(orgId, {
        lifecycleStatus: nextStatus,
        suspendedReason: nextStatus === 'SUSPENDED' ? 'Tạm khóa bởi Platform SuperAdmin' : null,
      });
      setNotice(`Đã chuyển doanh nghiệp ${org.OrganizationCode || org.organizationCode} sang trạng thái ${nextStatus}.`);
      await loadData();
    } catch (err) {
      setError(err?.message || 'Không thể cập nhật trạng thái doanh nghiệp.');
    }
  };

  const handleChangeStorefrontMode = async (org, nextMode) => {
    const orgId = org.OrganizationId || org.organizationId;
    try {
      await saasService.updateOrganizationStatus(orgId, { storefrontMode: nextMode });
      setNotice(`Đã cập nhật chế độ Storefront của ${org.OrganizationCode || org.organizationCode} thành ${nextMode}.`);
      await loadData();
    } catch (err) {
      setError(err?.message || 'Không thể cập nhật chế độ Storefront.');
    }
  };

  const openLicenseModal = (org) => {
    const orgId = org.OrganizationId || org.organizationId;
    const existing = licenseByOrgId.get(String(orgId).toLowerCase());
    setLicModalOrg(org);
    setLicForm({
      planCode: existing?.PlanCode || existing?.planCode || 'GROWTH',
      status: existing?.Status || existing?.status || 'ACTIVE',
      billingCycle: existing?.BillingCycle || existing?.billingCycle || 'YEARLY',
      durationDays: 365,
      maxUsersOverride: '',
      maxBranchesOverride: '',
      notes: '',
    });
  };

  const handleSaveLicense = async (e) => {
    e.preventDefault();
    if (!licModalOrg) return;
    setSubmitting(true);
    setError('');
    try {
      await saasService.issueOrUpdateLicense({
        organizationId: licModalOrg.OrganizationId || licModalOrg.organizationId,
        organizationCode: licModalOrg.OrganizationCode || licModalOrg.organizationCode,
        planCode: licForm.planCode,
        status: licForm.status,
        billingCycle: licForm.billingCycle,
        durationDays: Number(licForm.durationDays) || 365,
        maxUsersOverride: licForm.maxUsersOverride ? Number(licForm.maxUsersOverride) : null,
        maxBranchesOverride: licForm.maxBranchesOverride ? Number(licForm.maxBranchesOverride) : null,
        notes: licForm.notes || null,
      });
      setNotice('Đã cấp phát / gia hạn License thành công.');
      setLicModalOrg(null);
      await loadData();
    } catch (err) {
      setError(err?.message || 'Cập nhật License thất bại.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', margin: 0 }}>
            <Crown size={24} /> Trung Tâm Quản Trị Nền Tảng SaaS & License
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Khởi tạo doanh nghiệp thuê bao 1-click, cấp phát/gia hạn gói License, quản trị chế độ Storefront Hybrid và kiểm soát vòng đời Tenant.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem' }}>
          <button type="button" className="btn-secondary" onClick={loadData} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
          <button
            type="button"
            className="btn-primary"
            onClick={() => {
              setProvisionResult(null);
              setWizardForm(INITIAL_WIZARD);
              setShowWizard(true);
            }}
          >
            <Plus size={16} /> Tạo Doanh Nghiệp Mới
          </button>
        </div>
      </div>

      {error && (
        <div className="alert alert-danger" role="alert" style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
          <ShieldAlert size={18} /> <span>{error}</span>
        </div>
      )}
      {notice && (
        <div className="alert alert-success" role="status" style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
          <CheckCircle2 size={18} /> <span>{notice}</span>
        </div>
      )}

      {/* KPI Cards */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: '0.75rem' }}>
        <div className="card" style={{ padding: '1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.82rem' }}>Tổng Doanh Nghiệp (Tenants)</div>
          <div style={{ fontSize: '1.6rem', fontWeight: 700, marginTop: '0.25rem' }}>{stats.total}</div>
        </div>
        <div className="card" style={{ padding: '1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.82rem' }}>Đang hoạt động (ACTIVE)</div>
          <div style={{ fontSize: '1.6rem', fontWeight: 700, marginTop: '0.25rem', color: 'var(--color-success, #16a34a)' }}>{stats.active}</div>
        </div>
        <div className="card" style={{ padding: '1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.82rem' }}>License sắp hết hạn (&le; 30 ngày)</div>
          <div style={{ fontSize: '1.6rem', fontWeight: 700, marginTop: '0.25rem', color: 'var(--color-warning, #d97706)' }}>{stats.expiring}</div>
        </div>
        <div className="card" style={{ padding: '1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.82rem' }}>Đang tạm khóa (SUSPENDED)</div>
          <div style={{ fontSize: '1.6rem', fontWeight: 700, marginTop: '0.25rem', color: 'var(--color-danger, #dc2626)' }}>{stats.suspended}</div>
        </div>
      </div>

      {/* Filters */}
      <div className="card" style={{ padding: '0.85rem 1rem', display: 'flex', gap: '0.75rem', flexWrap: 'wrap', alignItems: 'center' }}>
        <div style={{ position: 'relative', flex: '1 1 260px' }}>
          <Search size={15} style={{ position: 'absolute', left: 10, top: '50%', transform: 'translateY(-50%)', opacity: 0.55 }} />
          <input
            type="text"
            className="form-input"
            style={{ paddingLeft: 32, width: '100%' }}
            placeholder="Tìm mã doanh nghiệp, tên, slug hoặc email chủ sở hữu..."
            value={keyword}
            onChange={(e) => setKeyword(e.target.value)}
          />
        </div>
        <select className="form-input" value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)} style={{ minWidth: 180 }}>
          <option value="">Tất cả trạng thái</option>
          <option value="ACTIVE">Đang hoạt động</option>
          <option value="SUSPENDED">Đang tạm khóa</option>
          <option value="CLOSED">Đã đóng</option>
        </select>
      </div>

      {/* Tenant Table */}
      <div className="card" style={{ overflowX: 'auto' }}>
        <table className="data-table" style={{ width: '100%' }}>
          <thead>
            <tr>
              <th>Doanh nghiệp</th>
              <th>Ngành chính</th>
              <th>Gói License & Hạn dùng</th>
              <th>Nhân sự / CN</th>
              <th>Storefront Hybrid</th>
              <th>Trạng thái</th>
              <th style={{ textAlign: 'right' }}>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={7} style={{ textAlign: 'center', padding: '1.5rem' }}>Đang tải danh sách doanh nghiệp...</td></tr>
            ) : orgs.length === 0 ? (
              <tr><td colSpan={7} style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có doanh nghiệp nào khớp bộ lọc.</td></tr>
            ) : (
              orgs.map((org) => {
                const orgId = org.OrganizationId || org.organizationId;
                const code = org.OrganizationCode || org.organizationCode;
                const name = org.OrganizationName || org.organizationName;
                const slug = org.Slug || org.slug;
                const ind = org.PrimaryIndustryCode || org.primaryIndustryCode || '—';
                const status = org.LifecycleStatus || org.lifecycleStatus || 'ACTIVE';
                const sfMode = org.StorefrontMode || org.storefrontMode || 'ECOMMERCE';
                const lic = licenseByOrgId.get(String(orgId).toLowerCase());
                const daysLeft = lic ? Number(lic.DaysRemaining ?? lic.daysRemaining ?? 0) : null;

                return (
                  <tr key={orgId}>
                    <td>
                      <div style={{ fontWeight: 600, display: 'flex', alignItems: 'center', gap: '0.4rem' }}>
                        <Building2 size={15} /> {name}
                      </div>
                      <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                        <code>{code}</code> · slug: <code>/s/{slug}</code>
                      </div>
                    </td>
                    <td><span className="badge">{ind}</span></td>
                    <td>
                      {lic ? (
                        <div>
                          <span className="badge badge-primary">{lic.PlanCode || lic.planCode}</span>{' '}
                          <span style={{ fontSize: '0.8rem', color: daysLeft <= 15 ? '#dc2626' : 'inherit' }}>
                            ({daysLeft >= 0 ? `Còn ${daysLeft} ngày` : `Quá hạn ${Math.abs(daysLeft)} ngày`})
                          </span>
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>{lic.LicenseKey || lic.licenseKey}</div>
                        </div>
                      ) : (
                        <span className="text-muted">Chưa cấp License</span>
                      )}
                    </td>
                    <td style={{ fontVariantNumeric: 'tabular-nums' }}>
                      <div>{org.ActiveStaffCount ?? 0} NV / {lic?.EffectiveMaxUsers ?? '∞'}</div>
                      <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                        {org.ActiveBranchCount ?? 1} CN · {org.ActiveDepartmentCount ?? 0} Bộ phận
                      </div>
                    </td>
                    <td>
                      <select
                        className="form-input"
                        style={{ fontSize: '0.8rem', padding: '0.25rem 0.4rem' }}
                        value={sfMode}
                        onChange={(e) => handleChangeStorefrontMode(org, e.target.value)}
                      >
                        {STOREFRONT_MODES.map((m) => (
                          <option key={m.value} value={m.value}>{m.value}</option>
                        ))}
                      </select>
                      {sfMode !== 'DISABLED' && slug && (
                        <div style={{ marginTop: '0.25rem', fontSize: '0.76rem', display: 'flex', gap: 10, flexWrap: 'wrap' }}>
                          <a href={`${tenantHubBaseUrl}/s/${slug}`} target="_blank" rel="noopener noreferrer" style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                            <Globe size={12} /> Mở /s/{slug} <ExternalLink size={11} />
                          </a>
                          <a href={`${tenantHubBaseUrl}/admin/login`} target="_blank" rel="noopener noreferrer" style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                            <Building2 size={12} /> Admin Hub <ExternalLink size={11} />
                          </a>
                        </div>
                      )}
                    </td>
                    <td>
                      <span className={`badge ${status === 'ACTIVE' ? 'badge-success' : 'badge-danger'}`}>
                        {status}
                      </span>
                    </td>
                    <td style={{ textAlign: 'right', whiteSpace: 'nowrap' }}>
                      <button type="button" className="btn-secondary" style={{ marginRight: '0.4rem' }} onClick={() => openLicenseModal(org)}>
                        <KeyRound size={14} /> License
                      </button>
                      <button type="button" className="btn-secondary" onClick={() => handleToggleSuspend(org)}>
                        {status === 'SUSPENDED' ? <><Unlock size={14} /> Mở khóa</> : <><Lock size={14} /> Khóa</>}
                      </button>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      {/* Modal 1: Wizard Tạo Doanh Nghiệp Mới */}
      {showWizard && (
        <div className="modal-overlay" role="dialog" aria-modal="true">
          <div className="modal-content card" style={{ maxWidth: 740, width: '95%', maxHeight: '90vh', overflowY: 'auto', padding: '1.25rem' }}>
            <h2 style={{ marginTop: 0 }}>Khởi Tạo Doanh Nghiệp Thuê Bao & Gói License (1-Click Onboarding)</h2>
            {provisionResult ? (
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                <div className="alert alert-success">
                  Đã khởi tạo doanh nghiệp thành công! Dưới đây là thông tin bàn giao cho Admin doanh nghiệp:
                </div>
                <div className="card" style={{ padding: '0.9rem', background: 'var(--bg-subtle, #f8fafc)', display: 'flex', flexDirection: 'column', gap: '0.35rem' }}>
                  <div>
                    <strong>Cổng Đăng nhập Quản trị (Admin Hub):</strong>{' '}
                    <a href={`${tenantHubBaseUrl}/admin/login`} target="_blank" rel="noopener noreferrer">
                      <code>{`${tenantHubBaseUrl}/admin/login`}</code> <ExternalLink size={12} />
                    </a>
                  </div>
                  <div>
                    <strong>Đường dẫn Storefront (Slug):</strong>{' '}
                    <a href={`${tenantHubBaseUrl}${provisionResult.storefrontSlugPath}`} target="_blank" rel="noopener noreferrer">
                      <code>{`${tenantHubBaseUrl}${provisionResult.storefrontSlugPath}`}</code> <ExternalLink size={12} />
                    </a>
                  </div>
                  <div><strong>Subdomain tự động:</strong> <code>{provisionResult.storefrontSubdomain}</code></div>
                  <div><strong>Tài khoản ORG_ADMIN:</strong> <code>{provisionResult.adminCredentials?.username}</code> (Bắt buộc đổi mật khẩu lần đầu)</div>
                  <div style={{ marginTop: '0.35rem' }}>
                    <strong>Kết quả đồng bộ Microservices:</strong>{' '}
                    {Object.entries(provisionResult.provisioningSteps || {}).map(([k, v]) => (
                      <span key={k} className="badge" style={{ marginRight: 6 }}>{k}: {v}</span>
                    ))}
                  </div>
                </div>
                <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
                  <button type="button" className="btn-primary" onClick={() => setShowWizard(false)}>Đóng</button>
                </div>
              </div>
            ) : (
              <form onSubmit={handleProvision} style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.75rem' }}>
                <div>
                  <label className="form-label">Mã doanh nghiệp (Code) *</label>
                  <input className="form-input" required placeholder="VD: KIMPHAT-GOLD" value={wizardForm.organizationCode}
                    onChange={(e) => setWizardForm({ ...wizardForm, organizationCode: e.target.value.toUpperCase() })} />
                </div>
                <div>
                  <label className="form-label">Tên doanh nghiệp *</label>
                  <input className="form-input" required placeholder="VD: Tiệm Vàng Kim Phát" value={wizardForm.organizationName}
                    onChange={(e) => setWizardForm({ ...wizardForm, organizationName: e.target.value })} />
                </div>
                <div>
                  <label className="form-label">Slug Storefront (chữ thường, gạch ngang) *</label>
                  <input className="form-input" required placeholder="VD: kimphat-gold" value={wizardForm.slug}
                    onChange={(e) => setWizardForm({ ...wizardForm, slug: e.target.value.toLowerCase().replace(/[^a-z0-9-]/g, '') })} />
                </div>
                <div>
                  <label className="form-label">Ngành hàng chính *</label>
                  <select className="form-input" value={wizardForm.primaryIndustryCode}
                    onChange={(e) => setWizardForm({ ...wizardForm, primaryIndustryCode: e.target.value })}>
                    {INDUSTRY_OPTIONS.map((i) => <option key={i.code} value={i.code}>{i.name} ({i.code})</option>)}
                  </select>
                </div>
                <div>
                  <label className="form-label">Chế độ Storefront Hybrid *</label>
                  <select className="form-input" value={wizardForm.storefrontMode}
                    onChange={(e) => setWizardForm({ ...wizardForm, storefrontMode: e.target.value })}>
                    {STOREFRONT_MODES.map((m) => <option key={m.value} value={m.value}>{m.label}</option>)}
                  </select>
                </div>
                <div>
                  <label className="form-label">Gói License & Thời hạn (ngày) *</label>
                  <div style={{ display: 'flex', gap: '0.5rem' }}>
                    <select className="form-input" style={{ flex: 1 }} value={wizardForm.planCode}
                      onChange={(e) => setWizardForm({ ...wizardForm, planCode: e.target.value })}>
                      {planOptions.map((p) => <option key={p.code} value={p.code}>{p.label}</option>)}
                    </select>
                    <input type="number" min={7} max={3650} className="form-input" style={{ width: 95 }} value={wizardForm.durationDays}
                      onChange={(e) => setWizardForm({ ...wizardForm, durationDays: e.target.value })} />
                  </div>
                </div>
                <div>
                  <label className="form-label">Email chủ doanh nghiệp</label>
                  <input type="email" className="form-input" value={wizardForm.ownerEmail}
                    onChange={(e) => setWizardForm({ ...wizardForm, ownerEmail: e.target.value })} />
                </div>
                <div>
                  <label className="form-label">Hotline / SĐT liên hệ</label>
                  <input className="form-input" value={wizardForm.hotline}
                    onChange={(e) => setWizardForm({ ...wizardForm, hotline: e.target.value })} />
                </div>
                <div style={{ gridColumn: '1 / -1', borderTop: '1px solid var(--border-color, #e2e8f0)', paddingTop: '0.6rem', fontWeight: 600 }}>
                  Tài khoản Admin đầu tiên của Doanh nghiệp (ORG_ADMIN)
                </div>
                <div>
                  <label className="form-label">Tên đăng nhập Admin *</label>
                  <input className="form-input" required placeholder="VD: admin_kimphat" value={wizardForm.adminUsername}
                    onChange={(e) => setWizardForm({ ...wizardForm, adminUsername: e.target.value })} />
                </div>
                <div>
                  <label className="form-label">Mật khẩu tạm (tối thiểu 8 ký tự) *</label>
                  <input type="password" className="form-input" required minLength={8} value={wizardForm.adminPassword}
                    onChange={(e) => setWizardForm({ ...wizardForm, adminPassword: e.target.value })} />
                </div>
                <div style={{ gridColumn: '1 / -1' }}>
                  <label className="form-label">Tên hiển thị Admin</label>
                  <input className="form-input" placeholder="VD: Giám đốc Nguyễn Văn A" value={wizardForm.adminDisplayName}
                    onChange={(e) => setWizardForm({ ...wizardForm, adminDisplayName: e.target.value })} />
                </div>
                <div style={{ gridColumn: '1 / -1', display: 'flex', justifyContent: 'flex-end', gap: '0.5rem', marginTop: '0.5rem' }}>
                  <button type="button" className="btn-secondary" onClick={() => setShowWizard(false)}>Hủy</button>
                  <button type="submit" className="btn-primary" disabled={submitting}>
                    {submitting ? 'Đang khởi tạo...' : 'Khởi tạo Doanh nghiệp & Cấp License'}
                  </button>
                </div>
              </form>
            )}
          </div>
        </div>
      )}

      {/* Modal 2: Cấp phát / Gia hạn / Override License */}
      {licModalOrg && (
        <div className="modal-overlay" role="dialog" aria-modal="true">
          <div className="modal-content card" style={{ maxWidth: 520, width: '95%', padding: '1.25rem' }}>
            <h2 style={{ marginTop: 0 }}>Cấp / Gia hạn License — {licModalOrg.OrganizationName || licModalOrg.organizationName}</h2>
            <form onSubmit={handleSaveLicense} style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.75rem' }}>
                <div>
                  <label className="form-label">Gói License</label>
                  <select className="form-input" value={licForm.planCode} onChange={(e) => setLicForm({ ...licForm, planCode: e.target.value })}>
                    {planOptions.map((p) => <option key={p.code} value={p.code}>{p.label}</option>)}
                  </select>
                </div>
                <div>
                  <label className="form-label">Trạng thái</label>
                  <select className="form-input" value={licForm.status} onChange={(e) => setLicForm({ ...licForm, status: e.target.value })}>
                    <option value="ACTIVE">ACTIVE</option>
                    <option value="TRIAL">TRIAL</option>
                    <option value="SUSPENDED">SUSPENDED (Khóa truy cập)</option>
                    <option value="EXPIRED">EXPIRED</option>
                  </select>
                </div>
                <div>
                  <label className="form-label">Thời hạn mới (số ngày từ hôm nay)</label>
                  <input type="number" min={1} max={3650} className="form-input" value={licForm.durationDays}
                    onChange={(e) => setLicForm({ ...licForm, durationDays: e.target.value })} />
                </div>
                <div>
                  <label className="form-label">Chu kỳ thanh toán</label>
                  <select className="form-input" value={licForm.billingCycle} onChange={(e) => setLicForm({ ...licForm, billingCycle: e.target.value })}>
                    <option value="MONTHLY">MONTHLY</option>
                    <option value="YEARLY">YEARLY</option>
                  </select>
                </div>
                <div>
                  <label className="form-label">Override Max Users (để trống = theo gói)</label>
                  <input type="number" min={1} className="form-input" placeholder="Mặc định gói" value={licForm.maxUsersOverride}
                    onChange={(e) => setLicForm({ ...licForm, maxUsersOverride: e.target.value })} />
                </div>
                <div>
                  <label className="form-label">Override Max Chi nhánh</label>
                  <input type="number" min={1} className="form-input" placeholder="Mặc định gói" value={licForm.maxBranchesOverride}
                    onChange={(e) => setLicForm({ ...licForm, maxBranchesOverride: e.target.value })} />
                </div>
              </div>
              <div>
                <label className="form-label">Ghi chú hợp đồng / lý do điều chỉnh</label>
                <input className="form-input" value={licForm.notes} onChange={(e) => setLicForm({ ...licForm, notes: e.target.value })} />
              </div>
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
                <button type="button" className="btn-secondary" onClick={() => setLicModalOrg(null)}>Hủy</button>
                <button type="submit" className="btn-primary" disabled={submitting}>
                  {submitting ? 'Đang lưu...' : 'Lưu thay đổi License'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
