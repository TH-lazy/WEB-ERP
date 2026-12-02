import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  Check,
  CheckCircle,
  Download,
  Flag,
  History,
  Lock,
  Moon,
  Palette,
  RefreshCw,
  RotateCcw,
  Save,
  Shield,
  Sliders,
  Sun,
  Upload,
  User,
} from 'lucide-react';
import { settingsService } from '../../../services/settingsService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import { useAppearance } from '../../../context/AppearanceContext';
import { ACCENT_OPTIONS, ADMIN_THEME_OPTIONS, STOREFRONT_THEME_OPTIONS } from '../../../components/appearanceOptions';

const FALLBACK_SETTINGS = [
  { settingKey: 'organization.company_name', groupCode: 'ORGANIZATION', groupName: 'Doanh nghiệp', displayName: 'Tên pháp lý doanh nghiệp', dataType: 'STRING', effectiveValue: 'Công ty TNHH Bán lẻ Đa ngành ELITE MegaMall', effectiveSource: 'TENANT', isTenantOverridable: true, isBranchOverridable: false, isUserOverridable: false },
  { settingKey: 'organization.tax_code', groupCode: 'ORGANIZATION', groupName: 'Doanh nghiệp', displayName: 'Mã số thuế', dataType: 'STRING', effectiveValue: '0316868001', effectiveSource: 'TENANT', isTenantOverridable: true, isBranchOverridable: false, isUserOverridable: false },
  { settingKey: 'general.support_hotline', groupCode: 'GENERAL', groupName: 'Thông tin chung', displayName: 'Hotline hỗ trợ khách hàng', dataType: 'STRING', effectiveValue: '1900-6868', effectiveSource: 'TENANT', isTenantOverridable: true, isBranchOverridable: true, isUserOverridable: false },
  { settingKey: 'localization.language', groupCode: 'LOCALIZATION', groupName: 'Ngôn ngữ & Múi giờ', displayName: 'Ngôn ngữ giao diện', dataType: 'SELECT', allowedValuesJson: '["vi-VN","en-US"]', effectiveValue: 'vi-VN', effectiveSource: 'DEFAULT', isTenantOverridable: true, isBranchOverridable: true, isUserOverridable: true },
  { settingKey: 'localization.timezone', groupCode: 'LOCALIZATION', groupName: 'Ngôn ngữ & Múi giờ', displayName: 'Múi giờ hệ thống', dataType: 'SELECT', allowedValuesJson: '["Asia/Ho_Chi_Minh","UTC","Asia/Singapore"]', effectiveValue: 'Asia/Ho_Chi_Minh', effectiveSource: 'DEFAULT', isTenantOverridable: true, isBranchOverridable: true, isUserOverridable: true },
  { settingKey: 'currency.default', groupCode: 'CURRENCY', groupName: 'Tiền tệ & Số liệu', displayName: 'Tiền tệ mặc định', dataType: 'SELECT', allowedValuesJson: '["VND","USD"]', effectiveValue: 'VND', effectiveSource: 'DEFAULT', isTenantOverridable: true, isBranchOverridable: false, isUserOverridable: false },
  { settingKey: 'appearance.theme', groupCode: 'APPEARANCE', groupName: 'Giao diện & Chủ đề', displayName: 'Chế độ giao diện (Theme)', dataType: 'SELECT', allowedValuesJson: '["light","dark"]', effectiveValue: 'light', effectiveSource: 'USER', isTenantOverridable: true, isBranchOverridable: true, isUserOverridable: true },
  { settingKey: 'appearance.table_density', groupCode: 'APPEARANCE', groupName: 'Giao diện & Chủ đề', displayName: 'Mật độ hiển thị bảng dữ liệu', dataType: 'SELECT', allowedValuesJson: '["comfortable","compact"]', effectiveValue: 'comfortable', effectiveSource: 'USER', isTenantOverridable: true, isBranchOverridable: true, isUserOverridable: true },
  { settingKey: 'security.session_timeout_minutes', groupCode: 'SECURITY', groupName: 'Chính sách bảo mật', displayName: 'Thời hạn phiên đăng nhập (phút)', dataType: 'INT', effectiveValue: '30', effectiveSource: 'SYSTEM', isTenantOverridable: true, isBranchOverridable: false, isUserOverridable: false },
  { settingKey: 'security.password_min_length', groupCode: 'SECURITY', groupName: 'Chính sách bảo mật', displayName: 'Độ dài mật khẩu tối thiểu', dataType: 'INT', effectiveValue: '8', effectiveSource: 'SYSTEM', isTenantOverridable: false, isBranchOverridable: false, isUserOverridable: false },
  { settingKey: 'notification.low_stock_threshold', groupCode: 'NOTIFICATION', groupName: 'Thông báo', displayName: 'Ngưỡng cảnh báo tồn kho thấp', dataType: 'INT', effectiveValue: '10', effectiveSource: 'TENANT', isTenantOverridable: true, isBranchOverridable: true, isUserOverridable: false },
];

const FALLBACK_FLAGS = [
  { featureKey: 'feature.pos_barcode', featureName: 'Quét mã vạch POS tốc độ cao', moduleCode: 'ORDER', isEnabled: true, source: 'DEFAULT', description: 'Tìm nhanh SKU/Barcode EAN-13 trên POS' },
  { featureKey: 'feature.flash_sale', featureName: 'Flash Sale & Đếm ngược Storefront', moduleCode: 'SHOP', isEnabled: true, source: 'DEFAULT', description: 'Hiển thị khung giờ săn deal trên trang khách hàng' },
  { featureKey: 'feature.electronic_warranty', featureName: 'Bảo hành điện tử IMEI/Serial', moduleCode: 'ORDER', isEnabled: true, source: 'TENANT', description: 'Phiếu bảo hành điện tử cho Điện thoại / PC / Điện máy' },
  { featureKey: 'feature.fefo_batch_tracking', featureName: 'Quản lý Lô & Hạn sử dụng (FEFO)', moduleCode: 'INVENTORY', isEnabled: true, source: 'TENANT', description: 'Ưu tiên xuất lô gần hạn cho Mỹ phẩm & F&B' },
  { featureKey: 'feature.split_shipment', featureName: 'Giao hàng nhiều đợt (Split Shipment)', moduleCode: 'ORDER', isEnabled: true, source: 'DEFAULT', description: 'Tách 1 đơn hàng thành nhiều phiếu giao' },
  { featureKey: 'feature.maintenance_banner', featureName: 'Banner thông báo bảo trì Storefront', moduleCode: 'SETTINGS', isEnabled: false, source: 'DEFAULT', description: 'Hiển thị dải thông báo bảo trì đầu trang mua sắm' },
];

function Settings() {
  const { activeOrg } = useTenantAuth();
  const {
    preferences,
    syncStatus,
    updatePreference,
    resetPreferences,
    exportPreferencesJson,
    importPreferencesJson,
    refreshFeatureFlags,
  } = useAppearance();

  const [tab, setTab] = useState('APPEARANCE'); // APPEARANCE | TENANT | SYSTEM | USER | FEATURES | HISTORY
  const [settings, setSettings] = useState([]);
  const [draft, setDraft] = useState({});
  const [features, setFeatures] = useState([]);
  const [history, setHistory] = useState([]);
  const [historyTotal, setHistoryTotal] = useState(0);
  const [historyPage, setHistoryPage] = useState(1);
  const [historyPageSize, setHistoryPageSize] = useState(20);
  const [apiMode, setApiMode] = useState('checking');
  const [saving, setSaving] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [jsonModalText, setJsonModalText] = useState('');
  const [showJsonBox, setShowJsonBox] = useState(false);

  const loadAll = useCallback(async () => {
    try {
      const [eff, flg, hist] = await Promise.all([
        settingsService.getEffective(),
        settingsService.getFeatureFlags(),
        settingsService.getHistory(historyPage, historyPageSize),
      ]);
      setSettings(eff);
      const map = {};
      eff.forEach((s) => {
        map[s.settingKey] = s.effectiveValue ?? '';
      });
      setDraft(map);
      setFeatures(flg);
      const histItems = hist?.items || [];
      setHistory(histItems);
      setHistoryTotal(Number(hist?.totalCount ?? histItems.length));
      setApiMode('live');
    } catch {
      setSettings(FALLBACK_SETTINGS);
      const map = {};
      FALLBACK_SETTINGS.forEach((s) => {
        map[s.settingKey] = s.effectiveValue ?? '';
      });
      setDraft(map);
      setFeatures(FALLBACK_FLAGS);
      setHistory([]);
      setHistoryTotal(0);
      setApiMode('mock');
    }
  }, [historyPage, historyPageSize]);

  useEffect(() => {
    loadAll();
  }, [loadAll, activeOrg?.organizationId]);

  const visibleSettings = useMemo(() => {
    if (tab === 'USER') return settings.filter((s) => s.isUserOverridable);
    if (tab === 'TENANT') return settings.filter((s) => s.isTenantOverridable);
    return settings;
  }, [settings, tab]);

  const handleSaveScope = async () => {
    setSaving(true);
    setFeedback(null);
    const items = visibleSettings.map((s) => ({
      settingKey: s.settingKey,
      settingValue: String(draft[s.settingKey] ?? ''),
    }));

    // Đồng bộ ngay lập tức với AppearanceContext nếu bảng có chứa khóa giao diện
    const patch = {};
    if (draft['appearance.table_density'] && ['comfortable', 'compact'].includes(draft['appearance.table_density'])) {
      patch.density = draft['appearance.table_density'];
    }
    if (draft['appearance.theme']) {
      patch.adminTheme = draft['appearance.theme'] === 'dark' ? 'carbon' : 'slate';
    }
    if (Object.keys(patch).length > 0) {
      updatePreference(patch, { syncRemote: false });
    }

    try {
      if (tab === 'SYSTEM') await settingsService.updateSystem(items);
      else if (tab === 'TENANT') await settingsService.updateTenant(items);
      else if (tab === 'USER') await settingsService.updatePreferences(items);
      setFeedback({ type: 'success', text: `Đã lưu ${items.length} thiết lập cấp ${tab} vào SETTINGS_SERVICE (:5106) kèm phiên bản & Audit Log.` });
      await loadAll();
    } catch (err) {
      setFeedback({
        type: apiMode === 'mock' ? 'success' : 'error',
        text: apiMode === 'mock'
          ? `[Chế độ Offline] Đã áp dụng tạm cấu hình cấp ${tab} trên phiên hiện tại.`
          : err.message || 'Không thể lưu thiết lập.',
      });
    } finally {
      setSaving(false);
    }
  };

  const handleToggleFeature = async (flag) => {
    const nextVal = !flag.isEnabled;
    setFeedback(null);
    try {
      await settingsService.toggleFeatureFlag(flag.featureKey, nextVal);
      await refreshFeatureFlags();
      setFeedback({ type: 'success', text: `Đã ${nextVal ? 'BẬT' : 'TẮT'} tính năng "${flag.featureName}" cho ${activeOrg?.organizationCode}.` });
      await loadAll();
    } catch (err) {
      if (apiMode === 'mock') {
        setFeatures((prev) => prev.map((f) => (f.featureKey === flag.featureKey ? { ...f, isEnabled: nextVal, source: 'TENANT' } : f)));
        setFeedback({ type: 'success', text: `[Chế độ Offline] Đã ${nextVal ? 'BẬT' : 'TẮT'} "${flag.featureName}".` });
      } else {
        setFeedback({ type: 'error', text: err.message || 'Không thể cập nhật Feature Flag.' });
      }
    }
  };

  const handleExportJson = () => {
    setJsonModalText(exportPreferencesJson());
    setShowJsonBox(true);
    setFeedback({ type: 'info', text: 'Đã xuất cấu hình giao diện cá nhân ra định dạng JSON chuẩn (Schema v1).' });
  };

  const handleImportJson = () => {
    try {
      importPreferencesJson(jsonModalText);
      setShowJsonBox(false);
      setFeedback({ type: 'success', text: 'Đã nạp & áp dụng cấu hình giao diện cá nhân thành công!' });
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'JSON không hợp lệ.' });
    }
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Thiết lập Hệ thống Đa cấp & Cá nhân hóa Giao diện</h1>
          <p>
            Kết nối <code>SETTINGS_SERVICE (:5106)</code> · Kế thừa <strong>User &gt; Branch &gt; Tenant &gt; System &gt; Default</strong> · Tổ chức <strong>{activeOrg?.organizationCode}</strong>
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live Settings API (:5106)' : 'Chế độ Offline'}
          </span>
          <button type="button" className="btn-outline" onClick={loadAll}>
            <RefreshCw size={15} /> Làm mới
          </button>
          {['TENANT', 'SYSTEM', 'USER'].includes(tab) && (
            <button type="button" className="btn-primary" disabled={saving} onClick={handleSaveScope}>
              <Save size={16} /> {saving ? 'Đang lưu...' : `Lưu cấp ${tab}`}
            </button>
          )}
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      {/* Navigation Tabs */}
      <div className="tabs-bar">
        <button type="button" className={`tab-btn ${tab === 'APPEARANCE' ? 'active' : ''}`} onClick={() => setTab('APPEARANCE')}>
          <Palette size={15} /> Studio Giao diện Cá nhân
        </button>
        <button type="button" className={`tab-btn ${tab === 'TENANT' ? 'active' : ''}`} onClick={() => setTab('TENANT')}>
          <Sliders size={15} /> Doanh nghiệp (Tenant)
        </button>
        <button type="button" className={`tab-btn ${tab === 'SYSTEM' ? 'active' : ''}`} onClick={() => setTab('SYSTEM')}>
          <Shield size={15} /> Hệ thống & Bảo mật
        </button>
        <button type="button" className={`tab-btn ${tab === 'USER' ? 'active' : ''}`} onClick={() => setTab('USER')}>
          <User size={15} /> Ghi đè Cá nhân (DB)
        </button>
        <button type="button" className={`tab-btn ${tab === 'FEATURES' ? 'active' : ''}`} onClick={() => setTab('FEATURES')}>
          <Flag size={15} /> Feature Flags ({features.length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'HISTORY' ? 'active' : ''}`} onClick={() => setTab('HISTORY')}>
          <History size={15} /> Lịch sử & Phiên bản
        </button>
      </div>

      {/* TAB 1: STUDIO GIAO DIỆN & PHONG CÁCH CÁ NHÂN */}
      {tab === 'APPEARANCE' && (
        <div style={{ display: 'grid', gap: '1.25rem' }}>
          <div className="card" style={{ display: 'grid', gap: '1.25rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
              <div>
                <h3 style={{ fontSize: '1.05rem', marginBottom: '0.2rem' }}>1. Chọn Phong cách Không gian Quản trị (Backoffice ERP)</h3>
                <p className="text-muted" style={{ fontSize: '0.84rem' }}>
                  Thay đổi ngay lập tức toàn bộ bảng màu, độ tương phản thanh điều hướng và mặt bàn làm việc ERP ({syncStatus === 'synced' ? 'Đã đồng bộ User Settings DB' : 'Lưu tự động trên trình duyệt'}).
                </p>
              </div>
              <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                <button type="button" className="btn-outline btn-sm" onClick={handleExportJson}>
                  <Download size={14} /> Xuất/Nhập JSON
                </button>
                <button type="button" className="btn-outline btn-sm" onClick={resetPreferences}>
                  <RotateCcw size={14} /> Khôi phục mặc định
                </button>
              </div>
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: '1rem' }}>
              {ADMIN_THEME_OPTIONS.map((opt) => {
                const active = preferences.adminTheme === opt.id;
                return (
                  <button
                    key={opt.id}
                    type="button"
                    onClick={() => updatePreference({ adminTheme: opt.id })}
                    style={{
                      padding: '1rem',
                      borderRadius: 'var(--radius-lg)',
                      border: active ? '2px solid var(--primary)' : '1px solid var(--border-subtle)',
                      background: active ? 'var(--primary-soft)' : 'var(--bg-muted)',
                      textAlign: 'left',
                      display: 'flex',
                      flexDirection: 'column',
                      gap: '0.75rem',
                    }}
                  >
                    {/* Visual Miniature Preview */}
                    <div
                      style={{
                        height: 84,
                        borderRadius: 'var(--radius-sm)',
                        overflow: 'hidden',
                        display: 'flex',
                        border: '1px solid var(--border-highlight)',
                      }}
                    >
                      <div style={{ width: '28%', background: opt.sidebarColor, padding: '0.45rem', display: 'grid', alignContent: 'start', gap: 4 }}>
                        <span style={{ height: 6, width: '70%', borderRadius: 3, background: 'var(--primary)' }} />
                        <span style={{ height: 4, width: '85%', borderRadius: 2, background: 'rgba(148,163,184,0.45)' }} />
                        <span style={{ height: 4, width: '65%', borderRadius: 2, background: 'rgba(148,163,184,0.35)' }} />
                      </div>
                      <div style={{ flex: 1, background: opt.canvasColor, padding: '0.5rem', display: 'grid', gap: 6 }}>
                        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 5 }}>
                          <span style={{ background: opt.cardColor, borderRadius: 4, border: '1px solid rgba(148,163,184,0.22)' }} />
                          <span style={{ background: opt.cardColor, borderRadius: 4, border: '1px solid rgba(148,163,184,0.22)' }} />
                        </div>
                        <span style={{ background: opt.cardColor, borderRadius: 4, border: '1px solid rgba(148,163,184,0.22)' }} />
                      </div>
                    </div>

                    <div>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        <strong style={{ fontSize: '0.92rem' }}>{opt.label}</strong>
                        {active && <span className="badge badge-primary"><Check size={12} /> Đang dùng</span>}
                      </div>
                      <p className="text-muted" style={{ fontSize: '0.8rem', marginTop: '0.25rem', lineHeight: 1.4 }}>
                        {opt.desc}
                      </p>
                    </div>
                  </button>
                );
              })}
            </div>
          </div>

          <div className="form-grid">
            {/* Storefront Style & Accent */}
            <div className="card" style={{ display: 'grid', gap: '1.1rem' }}>
              <div>
                <h3 style={{ fontSize: '1rem', marginBottom: '0.25rem' }}>2. Giao diện Storefront Bán lẻ & Màu nhấn</h3>
                <p className="text-muted" style={{ fontSize: '0.82rem' }}>
                  Tách biệt hoàn toàn phong cách trang khách mua lẻ với không gian quản trị nội bộ.
                </p>
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.75rem' }}>
                {STOREFRONT_THEME_OPTIONS.map((opt) => {
                  const active = preferences.storefrontTheme === opt.id;
                  return (
                    <button
                      key={opt.id}
                      type="button"
                      onClick={() => updatePreference({ storefrontTheme: opt.id })}
                      style={{
                        padding: '0.85rem',
                        borderRadius: 'var(--radius-md)',
                        border: active ? '2px solid var(--primary)' : '1px solid var(--border-subtle)',
                        background: active ? 'var(--primary-soft)' : 'var(--bg-muted)',
                        textAlign: 'left',
                        display: 'grid',
                        gap: '0.3rem',
                      }}
                    >
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        {opt.id === 'light' ? <Sun size={17} className="text-warning" /> : <Moon size={17} className="text-primary" />}
                        {active && <Check size={15} className="text-primary" />}
                      </div>
                      <strong style={{ fontSize: '0.88rem' }}>{opt.label}</strong>
                      <small className="text-muted" style={{ lineHeight: 1.35 }}>{opt.desc}</small>
                    </button>
                  );
                })}
              </div>

              <div>
                <div style={{ fontSize: '0.84rem', fontWeight: 600, marginBottom: '0.5rem' }}>
                  Màu nhấn cá nhân (Mặc định tự đổi theo Tổ chức {activeOrg?.organizationCode})
                </div>
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem' }}>
                  {ACCENT_OPTIONS.map((acc) => {
                    const active = preferences.accentPreset === acc.id;
                    return (
                      <button
                        key={acc.id}
                        type="button"
                        onClick={() => updatePreference({ accentPreset: acc.id })}
                        className={active ? 'btn-primary btn-sm' : 'btn-outline btn-sm'}
                      >
                        <span
                          style={{
                            width: 12,
                            height: 12,
                            borderRadius: '50%',
                            background: acc.swatch,
                            border: '1px solid rgba(255,255,255,0.6)',
                          }}
                        />
                        {acc.label}
                      </button>
                    );
                  })}
                </div>
              </div>
            </div>

            {/* Density, Font Scale & Motion */}
            <div className="card" style={{ display: 'grid', gap: '1rem', alignContent: 'start' }}>
              <h3 style={{ fontSize: '1rem', margin: 0 }}>3. Mật độ Dữ liệu & Trợ năng Hiển thị</h3>

              <div className="input-field">
                <label>Mật độ bảng dữ liệu & chứng từ</label>
                <select
                  value={preferences.density}
                  onChange={(e) => updatePreference({ density: e.target.value })}
                >
                  <option value="comfortable">Tiêu chuẩn (Comfortable — Thoáng mắt)</option>
                  <option value="compact">Thu gọn cao độ (Compact — Tăng 35% dòng hiển thị cho Kế toán/Kho)</option>
                </select>
              </div>

              <div className="input-field">
                <label>Cỡ chữ toàn hệ thống</label>
                <select
                  value={preferences.fontScale}
                  onChange={(e) => updatePreference({ fontScale: e.target.value })}
                >
                  <option value="sm">Nhỏ gọn (14px — Màn hình Laptop 13-14 inch)</option>
                  <option value="md">Tiêu chuẩn (15px — Cân bằng tối ưu)</option>
                  <option value="lg">Lớn rõ (16px — Màn hình độ phân giải cao / Quầy POS)</option>
                </select>
              </div>

              <label className="surface-muted" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', cursor: 'pointer' }}>
                <span style={{ fontSize: '0.85rem', fontWeight: 500 }}>Thu gọn thanh Sidebar quản trị mặc định</span>
                <input
                  type="checkbox"
                  checked={preferences.sidebarCollapsed}
                  onChange={(e) => updatePreference({ sidebarCollapsed: e.target.checked }, { syncRemote: false })}
                />
              </label>

              <label className="surface-muted" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', cursor: 'pointer' }}>
                <span style={{ fontSize: '0.85rem', fontWeight: 500 }}>Tắt hiệu ứng chuyển cảnh ( Tốc độ phản hồi tức thì )</span>
                <input
                  type="checkbox"
                  checked={preferences.reducedMotion}
                  onChange={(e) => updatePreference({ reducedMotion: e.target.checked }, { syncRemote: false })}
                />
              </label>
            </div>
          </div>

          {showJsonBox && (
            <div className="card" style={{ display: 'grid', gap: '0.75rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <h4 style={{ margin: 0 }}>Cấu hình JSON Cá nhân hóa (Schema v1 — Sẵn sàng đồng bộ mở rộng)</h4>
                <button type="button" className="btn-text" onClick={() => setShowJsonBox(false)}>Đóng</button>
              </div>
              <textarea
                className="table-input mono"
                style={{ minHeight: 150, padding: '0.75rem' }}
                value={jsonModalText}
                onChange={(e) => setJsonModalText(e.target.value)}
              />
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
                <button type="button" className="btn-primary btn-sm" onClick={handleImportJson}>
                  <Upload size={14} /> Áp dụng JSON này
                </button>
              </div>
            </div>
          )}
        </div>
      )}

      {/* TABS 2-4: MULTI-SCOPE SETTINGS TABLE (TENANT / SYSTEM / USER) */}
      {['TENANT', 'SYSTEM', 'USER'].includes(tab) && (
        <div className="card table-container">
          <table className="data-table">
            <thead>
              <tr>
                <th>Thiết lập & Phân nhóm</th>
                <th>Giá trị hiệu lực</th>
                <th>Nguồn kế thừa</th>
                <th>Chính sách ghi đè</th>
              </tr>
            </thead>
            <tbody>
              {visibleSettings.map((s) => {
                let options = null;
                try {
                  if (s.allowedValuesJson) options = JSON.parse(s.allowedValuesJson);
                } catch {
                  options = null;
                }
                return (
                  <tr key={s.settingKey}>
                    <td>
                      <strong>{s.displayName}</strong>
                      <div style={{ marginTop: 2 }}>
                        <code>{s.settingKey}</code> · <small className="text-muted">{s.groupName}</small>
                      </div>
                    </td>
                    <td style={{ minWidth: 250 }}>
                      {Array.isArray(options) ? (
                        <select
                          className="filter-select"
                          style={{ width: '100%' }}
                          value={draft[s.settingKey] ?? ''}
                          onChange={(e) => setDraft((prev) => ({ ...prev, [s.settingKey]: e.target.value }))}
                        >
                          {options.map((opt) => (
                            <option key={opt} value={opt}>{opt}</option>
                          ))}
                        </select>
                      ) : (
                        <input
                          className="table-input"
                          type={s.dataType === 'INT' ? 'number' : 'text'}
                          value={draft[s.settingKey] ?? ''}
                          onChange={(e) => setDraft((prev) => ({ ...prev, [s.settingKey]: e.target.value }))}
                        />
                      )}
                    </td>
                    <td>
                      <span className="badge badge-primary">{s.effectiveSource}</span>
                    </td>
                    <td style={{ fontSize: '0.8rem' }}>
                      {s.isUserOverridable ? (
                        <span className="text-success" style={{ fontWeight: 600 }}>Cho phép cá nhân hóa</span>
                      ) : (
                        <span className="text-warning" style={{ display: 'inline-flex', alignItems: 'center', gap: 4, fontWeight: 600 }}>
                          <Lock size={13} /> Chính sách bắt buộc
                        </span>
                      )}
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}

      {/* TAB 5: FEATURE FLAGS */}
      {tab === 'FEATURES' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(310px, 1fr))', gap: '1rem' }}>
          {features.map((f) => (
            <div key={f.featureKey} className="card" style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: '0.85rem' }}>
              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.5rem' }}>
                  <strong style={{ fontSize: '0.94rem' }}>{f.featureName}</strong>
                  <span className={`badge ${f.isEnabled ? 'badge-success' : 'badge-neutral'}`}>
                    {f.isEnabled ? 'Đang bật' : 'Đã tắt'}
                  </span>
                </div>
                <div style={{ marginTop: '0.35rem', display: 'flex', gap: '0.35rem', alignItems: 'center', flexWrap: 'wrap' }}>
                  <code>{f.featureKey}</code>
                  <span className="badge badge-info">{f.moduleCode}</span>
                </div>
                <p className="text-muted" style={{ fontSize: '0.83rem', marginTop: '0.5rem', lineHeight: 1.45 }}>
                  {f.description}
                </p>
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', paddingTop: '0.65rem', borderTop: '1px solid var(--border-subtle)' }}>
                <small className="text-muted">Nguồn: <strong>{f.source}</strong></small>
                <button
                  type="button"
                  className={f.isEnabled ? 'btn-outline btn-sm' : 'btn-primary btn-sm'}
                  onClick={() => handleToggleFeature(f)}
                >
                  {f.isEnabled ? 'Tắt tính năng' : 'Kích hoạt'}
                </button>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* TAB 6: AUDIT HISTORY */}
      {tab === 'HISTORY' && (
        <div className="card table-container">
          <table className="data-table">
            <thead>
              <tr>
                <th>Thời gian</th>
                <th>Phạm vi</th>
                <th>Khóa cấu hình</th>
                <th>Thay đổi giá trị</th>
                <th>Người thực hiện</th>
              </tr>
            </thead>
            <tbody>
              {history.length === 0 ? (
                <tr>
                  <td colSpan={5} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                    Chưa có lịch sử cập nhật cấu hình nào được ghi nhận.
                  </td>
                </tr>
              ) : (
                history.map((h) => (
                  <tr key={h.auditId}>
                    <td>{new Date(h.createdAtUtc).toLocaleString('vi-VN')}</td>
                    <td><span className="badge badge-info">{h.scopeLevel}</span></td>
                    <td><code>{h.settingKey}</code></td>
                    <td>
                      <code>{h.oldValue ?? '(trống)'}</code> → <strong className="text-primary">{h.newValue ?? '(trống)'}</strong>
                    </td>
                    <td><code>{h.actorUsername || 'system'}</code></td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
          <Pagination
            page={historyPage}
            pageSize={historyPageSize}
            totalCount={historyTotal}
            onPageChange={setHistoryPage}
            onPageSizeChange={(next) => {
              setHistoryPageSize(next);
              setHistoryPage(1);
            }}
            itemLabel="lịch sử cấu hình"
          />
        </div>
      )}
    </div>
  );
}

export default Settings;
