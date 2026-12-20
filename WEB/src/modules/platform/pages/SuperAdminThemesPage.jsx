import { useCallback, useEffect, useState } from 'react';
import { CheckCircle2, Layers, Palette, Plus, RefreshCw, ShieldAlert, Sliders } from 'lucide-react';
import { v17Service } from '../../../services/v17Service';
import { saasService } from '../../../services/saasService';

const INITIAL_THEME = {
  themeCode: '',
  themeName: '',
  description: '',
  category: 'FNB',
  compatibleIndustriesJson: '["IND-FNB"]',
  engineType: 'SECTION_JSON',
  pricingTier: 'FREE',
  priceVnd: 0,
  currentVersion: '1.0.0',
  defaultTokensJson: '{"primary":"#2563eb","bg":"#ffffff","radius":"12px"}',
  defaultSectionsJson: '["hero_banner","quick_categories","product_grid","trust_badges"]',
  isPrivate: false,
  privateOrgId: '',
  isActive: true,
};

const ALL_FEATURES = [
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

export default function SuperAdminThemesPage() {
  const [themes, setThemes] = useState([]);
  const [orgs, setOrgs] = useState([]);
  const [themeForm, setThemeForm] = useState(INITIAL_THEME);
  const [overrideForm, setOverrideForm] = useState({ orgId: '', featureCode: 'MODULE_MULTI_THEME', isEnabled: true, notes: '' });
  const [tab, setTab] = useState('THEMES');
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const [tRes, oRes] = await Promise.all([
        v17Service.getPlatformThemes('', true),
        saasService.getPlatformOrganizations({ page: 1, pageSize: 100 }),
      ]);
      setThemes(Array.isArray(tRes?.data) ? tRes.data : []);
      const items = oRes?.data?.items || oRes?.data?.Items || [];
      setOrgs(items);
      if (items.length > 0) {
        setOverrideForm((prev) => (prev.orgId ? prev : { ...prev, orgId: items[0].OrganizationId || items[0].organizationId }));
      }
    } catch (err) {
      setError(err?.message || 'Không thể tải Kho Giao diện Marketplace.');
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadAll(); }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const handleSaveTheme = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await v17Service.upsertPlatformTheme({
        ...themeForm,
        priceVnd: Number(themeForm.priceVnd) || 0,
        privateOrgId: themeForm.isPrivate && themeForm.privateOrgId ? themeForm.privateOrgId : null,
      });
      setNotice(`Đã lưu Theme "${themeForm.themeCode}" vào Kho Giao diện Marketplace.`);
      setThemeForm(INITIAL_THEME);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lưu Theme thất bại.');
    }
  };

  const handleSaveOverride = async (e) => {
    e.preventDefault();
    if (!overrideForm.orgId) return;
    setError('');
    setNotice('');
    try {
      await v17Service.upsertTenantFeatureOverride(overrideForm.orgId, {
        featureCode: overrideForm.featureCode,
        isEnabled: overrideForm.isEnabled,
        notes: overrideForm.notes || 'Bật/tắt Add-on từ SuperAdmin Control Plane',
      });
      setNotice(`Đã cập nhật Add-on ${overrideForm.featureCode} (${overrideForm.isEnabled ? 'BẬT' : 'TẮT'}) cho doanh nghiệp.`);
    } catch (err) {
      setError(err?.message || 'Cập nhật Add-on thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            <Palette size={22} /> Kho Giao diện Multi-Theme & Quản trị Add-on SaaS
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Quản trị Theme độc lập theo ngành (Khách A & Khách B cùng F&B dùng 2 giao diện khác nhau), Theme độc quyền (Private) và bật/tắt Add-on theo từng Tenant.
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger"><ShieldAlert size={16} /> {error}</div>}
      {notice && <div className="alert alert-success"><CheckCircle2 size={16} /> {notice}</div>}

      <div style={{ display: 'flex', gap: 8 }}>
        <button type="button" className={tab === 'THEMES' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('THEMES')}>
          <Palette size={15} /> Kho Giao diện Marketplace ({themes.length})
        </button>
        <button type="button" className={tab === 'ADDONS' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('ADDONS')}>
          <Sliders size={15} /> Cấp Add-on Lẻ theo Tenant
        </button>
      </div>

      {tab === 'THEMES' && (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <form className="card" onSubmit={handleSaveTheme} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
            <div className="input-field">
              <label>Mã Theme *</label>
              <input required value={themeForm.themeCode} onChange={(e) => setThemeForm({ ...themeForm, themeCode: e.target.value })} placeholder="fnb-roastery-v2" />
            </div>
            <div className="input-field">
              <label>Tên hiển thị *</label>
              <input required value={themeForm.themeName} onChange={(e) => setThemeForm({ ...themeForm, themeName: e.target.value })} placeholder="F&B — Specialty Roastery" />
            </div>
            <div className="input-field">
              <label>Nhóm ngành</label>
              <select value={themeForm.category} onChange={(e) => setThemeForm({ ...themeForm, category: e.target.value })}>
                <option value="FNB">F&B</option>
                <option value="GROCERY">Siêu thị / Tạp hóa</option>
                <option value="TECH">Công nghệ / Điện máy</option>
                <option value="JEWELRY">Vàng bạc / Trang sức</option>
                <option value="FASHION">Thời trang / Mỹ phẩm</option>
                <option value="GENERAL">Đa ngành / Showcase</option>
              </select>
            </div>
            <div className="input-field">
              <label>Loại Engine</label>
              <select value={themeForm.engineType} onChange={(e) => setThemeForm({ ...themeForm, engineType: e.target.value })}>
                <option value="SECTION_JSON">Tier 1 — Built-in Section JSON</option>
                <option value="REMOTE_BUNDLE">Tier 2 — Sandboxed Custom Bundle</option>
                <option value="HEADLESS">Tier 3 — Headless Custom App</option>
              </select>
            </div>
            <div className="input-field">
              <label>Phân hạng giá</label>
              <select value={themeForm.pricingTier} onChange={(e) => setThemeForm({ ...themeForm, pricingTier: e.target.value })}>
                <option value="FREE">FREE (Miễn phí)</option>
                <option value="PRO">PRO (Gói Pro)</option>
                <option value="PAID_ADDON">PAID_ADDON (Mua đứt)</option>
              </select>
            </div>
            <div className="input-field">
              <label>Giá Theme (₫)</label>
              <input type="number" min="0" value={themeForm.priceVnd} onChange={(e) => setThemeForm({ ...themeForm, priceVnd: e.target.value })} />
            </div>
            <div className="input-field">
              <label>Độc quyền cho 1 Tenant?</label>
              <select value={themeForm.isPrivate ? '1' : '0'} onChange={(e) => setThemeForm({ ...themeForm, isPrivate: e.target.value === '1' })}>
                <option value="0">Công khai (Marketplace)</option>
                <option value="1">Độc quyền (Private Client B)</option>
              </select>
            </div>
            {themeForm.isPrivate && (
              <div className="input-field">
                <label>Chọn Tenant sở hữu độc quyền</label>
                <select value={themeForm.privateOrgId} onChange={(e) => setThemeForm({ ...themeForm, privateOrgId: e.target.value })}>
                  <option value="">-- Chọn doanh nghiệp --</option>
                  {orgs.map((o) => (
                    <option key={o.OrganizationId || o.organizationId} value={o.OrganizationId || o.organizationId}>
                      {o.OrganizationCode || o.organizationCode} — {o.OrganizationName || o.organizationName}
                    </option>
                  ))}
                </select>
              </div>
            )}
            <button type="submit" className="btn-primary">
              <Plus size={15} /> Lưu vào Marketplace
            </button>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã Theme</th>
                  <th>Tên & Mô tả</th>
                  <th>Nhóm / Engine</th>
                  <th>Phân hạng</th>
                  <th className="num-cell">Giá bán</th>
                  <th>Phạm vi</th>
                </tr>
              </thead>
              <tbody>
                {themes.map((t) => (
                  <tr key={t.ThemeCode || t.themeCode}>
                    <td><code>{t.ThemeCode || t.themeCode}</code></td>
                    <td>
                      <strong>{t.ThemeName || t.themeName}</strong>
                      <div className="text-muted" style={{ fontSize: '0.78rem' }}>{t.Description || t.description}</div>
                    </td>
                    <td>
                      <span className="badge badge-info">{t.Category || t.category}</span>{' '}
                      <span className="badge badge-secondary">{t.EngineType || t.engineType}</span>
                    </td>
                    <td><span className="badge badge-primary">{t.PricingTier || t.pricingTier}</span></td>
                    <td className="num-cell">{Number(t.PriceVnd ?? t.priceVnd ?? 0).toLocaleString('vi-VN')} ₫</td>
                    <td>{(t.IsPrivate || t.isPrivate) ? <span className="badge badge-warning">Private Tenant</span> : <span className="badge badge-success">Public Marketplace</span>}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'ADDONS' && (
        <form className="card" onSubmit={handleSaveOverride} style={{ padding: '1.25rem', maxWidth: 680, display: 'grid', gap: '0.85rem' }}>
          <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 6 }}>
            <Layers size={18} /> Cấp / Thu hồi Module Add-on lẻ cho Doanh nghiệp (Không cần đổi gói cứng)
          </h3>
          <div className="input-field">
            <label>Doanh nghiệp thuê bao</label>
            <select value={overrideForm.orgId} onChange={(e) => setOverrideForm({ ...overrideForm, orgId: e.target.value })}>
              {orgs.map((o) => (
                <option key={o.OrganizationId || o.organizationId} value={o.OrganizationId || o.organizationId}>
                  {o.OrganizationCode || o.organizationCode} — {o.OrganizationName || o.organizationName}
                </option>
              ))}
            </select>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 180px', gap: 10 }}>
            <div className="input-field">
              <label>Mã Module / Add-on</label>
              <select value={overrideForm.featureCode} onChange={(e) => setOverrideForm({ ...overrideForm, featureCode: e.target.value })}>
                {ALL_FEATURES.map((f) => <option key={f} value={f}>{f}</option>)}
              </select>
            </div>
            <div className="input-field">
              <label>Trạng thái ghi đè</label>
              <select value={overrideForm.isEnabled ? '1' : '0'} onChange={(e) => setOverrideForm({ ...overrideForm, isEnabled: e.target.value === '1' })}>
                <option value="1">BẬT (Mở khóa Add-on)</option>
                <option value="0">TẮT (Thu hồi)</option>
              </select>
            </div>
          </div>
          <div className="input-field">
            <label>Ghi chú hợp đồng</label>
            <input value={overrideForm.notes} onChange={(e) => setOverrideForm({ ...overrideForm, notes: e.target.value })} placeholder="VD: Khách gói Showcase mua thêm Custom Domain" />
          </div>
          <button type="submit" className="btn-primary" style={{ justifySelf: 'start' }}>
            Áp dụng Add-on ngay lập tức
          </button>
        </form>
      )}
    </div>
  );
}
