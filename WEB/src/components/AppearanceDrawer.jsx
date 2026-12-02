import { Check, Moon, Palette, RotateCcw, Sliders, Sparkles, Sun, X } from 'lucide-react';
import { useAppearance } from '../context/AppearanceContext';
import { useTenantAuth } from '../context/TenantAuthContext';
import { ACCENT_OPTIONS, ADMIN_THEME_OPTIONS, STOREFRONT_THEME_OPTIONS } from './appearanceOptions';

function AppearanceDrawer() {
  const { activeOrg } = useTenantAuth();
  const {
    preferences,
    resolvedAccent,
    effectiveStorefrontTheme,
    syncStatus,
    updatePreference,
    resetPreferences,
    drawerOpen,
    drawerTarget,
    closeAppearanceDrawer,
  } = useAppearance();

  if (!drawerOpen) return null;

  return (
    <div
      className="overlay-backdrop"
      data-shell={drawerTarget === 'storefront' ? 'storefront' : 'admin'}
      data-industry={drawerTarget === 'storefront' ? activeOrg?.primaryIndustryCode : undefined}
      data-theme={drawerTarget === 'storefront' ? effectiveStorefrontTheme : preferences.adminTheme}
      data-accent={resolvedAccent}
      onClick={closeAppearanceDrawer}
      role="dialog"
      aria-modal="true"
      aria-label="Cá nhân hóa phong cách giao diện"
    >
      <aside className="drawer-panel" onClick={(e) => e.stopPropagation()}>
        <div
          style={{
            padding: '1.1rem 1.25rem',
            borderBottom: '1px solid var(--border-subtle)',
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: '0.75rem',
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.55rem' }}>
            <span className="stat-icon" style={{ width: 34, height: 34 }}>
              <Sliders size={17} />
            </span>
            <div>
              <h3 style={{ fontSize: '1rem', margin: 0 }}>Phong cách Cá nhân</h3>
              <small className="text-muted">
                {syncStatus === 'synced'
                  ? 'Đã đồng bộ SETTINGS_SERVICE (:5106)'
                  : 'Lưu tự động trên trình duyệt & đồng bộ User'}
              </small>
            </div>
          </div>
          <button type="button" className="btn-icon-sm" onClick={closeAppearanceDrawer} aria-label="Đóng">
            <X size={16} />
          </button>
        </div>

        <div style={{ flex: 1, overflowY: 'auto', padding: '1.15rem 1.25rem', display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
          {/* 1. Phong cách Quản trị Backoffice ERP */}
          <section>
            <div style={{ fontSize: '0.8rem', fontWeight: 700, color: 'var(--text-secondary)', marginBottom: '0.55rem' }}>
              1. Không gian Quản trị Backoffice ERP
            </div>
            <div style={{ display: 'grid', gap: '0.55rem' }}>
              {ADMIN_THEME_OPTIONS.map((opt) => {
                const active = preferences.adminTheme === opt.id;
                return (
                  <button
                    key={opt.id}
                    type="button"
                    onClick={() => updatePreference({ adminTheme: opt.id })}
                    style={{
                      display: 'flex',
                      alignItems: 'center',
                      gap: '0.75rem',
                      padding: '0.7rem 0.85rem',
                      borderRadius: 'var(--radius-md)',
                      border: active ? '2px solid var(--primary)' : '1px solid var(--border-subtle)',
                      background: active ? 'var(--primary-soft)' : 'var(--bg-muted)',
                      textAlign: 'left',
                    }}
                  >
                    <div
                      style={{
                        width: 46,
                        height: 32,
                        borderRadius: 6,
                        overflow: 'hidden',
                        display: 'flex',
                        border: '1px solid var(--border-highlight)',
                        flexShrink: 0,
                      }}
                    >
                      <span style={{ width: '34%', background: opt.sidebarColor }} />
                      <span style={{ flex: 1, background: opt.canvasColor, padding: 3, display: 'flex', alignItems: 'center' }}>
                        <span style={{ width: '100%', height: '65%', background: opt.cardColor, borderRadius: 2 }} />
                      </span>
                    </div>
                    <div style={{ flex: 1, minWidth: 0 }}>
                      <div style={{ fontWeight: 600, fontSize: '0.85rem', color: 'var(--text-main)' }}>{opt.label}</div>
                      <div style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>{opt.desc}</div>
                    </div>
                    {active && <Check size={16} className="text-primary" />}
                  </button>
                );
              })}
            </div>
          </section>

          {/* 2. Phong cách Storefront Bán lẻ */}
          <section>
            <div style={{ fontSize: '0.8rem', fontWeight: 700, color: 'var(--text-secondary)', marginBottom: '0.55rem' }}>
              2. Không gian Storefront Bán lẻ (Khách hàng)
            </div>
            <div style={{ display: 'grid', gap: '0.5rem' }}>
              {STOREFRONT_THEME_OPTIONS.map((opt) => {
                const active = preferences.storefrontTheme === opt.id;
                return (
                  <button
                    key={opt.id}
                    type="button"
                    onClick={() => updatePreference({ storefrontTheme: opt.id })}
                    style={{
                      padding: '0.68rem 0.85rem',
                      borderRadius: 'var(--radius-md)',
                      border: active ? '2px solid var(--primary)' : '1px solid var(--border-subtle)',
                      background: active ? 'var(--primary-soft)' : 'var(--bg-muted)',
                      textAlign: 'left',
                      display: 'flex',
                      alignItems: 'flex-start',
                      gap: '0.65rem',
                    }}
                  >
                    <span style={{ marginTop: 2, flexShrink: 0 }}>
                      {opt.id === 'auto' ? (
                        <Sparkles size={16} className="text-primary" />
                      ) : opt.id === 'light' ? (
                        <Sun size={16} className="text-warning" />
                      ) : (
                        <Moon size={16} className="text-primary" />
                      )}
                    </span>
                    <div style={{ flex: 1, minWidth: 0 }}>
                      <div style={{ fontWeight: 600, fontSize: '0.83rem', color: 'var(--text-main)' }}>{opt.label}</div>
                      <div style={{ fontSize: '0.73rem', color: 'var(--text-muted)', lineHeight: 1.35 }}>{opt.desc}</div>
                    </div>
                    {active && <Check size={15} className="text-primary" style={{ marginTop: 2, flexShrink: 0 }} />}
                  </button>
                );
              })}
            </div>
          </section>

          {/* 3. Màu nhấn thương hiệu / cá nhân */}
          <section>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.55rem' }}>
              <span style={{ fontSize: '0.8rem', fontWeight: 700, color: 'var(--text-secondary)' }}>
                <Palette size={14} style={{ display: 'inline', verticalAlign: '-2px', marginRight: 4 }} />
                3. Màu nhấn chủ đạo
              </span>
              <small className="text-muted" style={{ fontSize: '0.73rem' }}>
                Đang chọn: <strong>{activeOrg?.organizationCode}</strong>
              </small>
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: '0.45rem' }}>
              {ACCENT_OPTIONS.map((acc) => {
                const active = preferences.accentPreset === acc.id;
                return (
                  <button
                    key={acc.id}
                    type="button"
                    onClick={() => updatePreference({ accentPreset: acc.id })}
                    style={{
                      display: 'flex',
                      alignItems: 'center',
                      gap: '0.5rem',
                      padding: '0.48rem 0.65rem',
                      borderRadius: 'var(--radius-sm)',
                      border: active ? '2px solid var(--primary)' : '1px solid var(--border-subtle)',
                      background: active ? 'var(--primary-soft)' : 'var(--bg-surface)',
                      fontSize: '0.8rem',
                      fontWeight: active ? 600 : 500,
                    }}
                  >
                    <span
                      style={{
                        width: 14,
                        height: 14,
                        borderRadius: '50%',
                        background: acc.swatch,
                        flexShrink: 0,
                      }}
                    />
                    <span style={{ flex: 1, textAlign: 'left' }}>{acc.label}</span>
                    {active && <Check size={14} className="text-primary" />}
                  </button>
                );
              })}
            </div>
          </section>

          {/* 4. Mật độ dữ liệu & Cỡ chữ */}
          <section style={{ display: 'grid', gap: '0.85rem' }}>
            <div>
              <div style={{ fontSize: '0.8rem', fontWeight: 700, color: 'var(--text-secondary)', marginBottom: '0.45rem' }}>
                4. Mật độ bảng & chứng từ
              </div>
              <div className="tabs-bar" style={{ width: '100%', display: 'grid', gridTemplateColumns: '1fr 1fr' }}>
                <button
                  type="button"
                  className={`tab-btn ${preferences.density === 'comfortable' ? 'active' : ''}`}
                  style={{ justifyContent: 'center' }}
                  onClick={() => updatePreference({ density: 'comfortable' })}
                >
                  Tiêu chuẩn
                </button>
                <button
                  type="button"
                  className={`tab-btn ${preferences.density === 'compact' ? 'active' : ''}`}
                  style={{ justifyContent: 'center' }}
                  onClick={() => updatePreference({ density: 'compact' })}
                >
                  Thu gọn (ERP cao độ)
                </button>
              </div>
            </div>

            <div>
              <div style={{ fontSize: '0.8rem', fontWeight: 700, color: 'var(--text-secondary)', marginBottom: '0.45rem' }}>
                5. Tỷ lệ cỡ chữ hiển thị
              </div>
              <div className="tabs-bar" style={{ width: '100%', display: 'grid', gridTemplateColumns: '1fr 1fr 1fr' }}>
                {[
                  { id: 'sm', label: 'Nhỏ (14px)' },
                  { id: 'md', label: 'Chuẩn (15px)' },
                  { id: 'lg', label: 'Lớn (16px)' },
                ].map((fs) => (
                  <button
                    key={fs.id}
                    type="button"
                    className={`tab-btn ${preferences.fontScale === fs.id ? 'active' : ''}`}
                    style={{ justifyContent: 'center' }}
                    onClick={() => updatePreference({ fontScale: fs.id })}
                  >
                    {fs.label}
                  </button>
                ))}
              </div>
            </div>

            <label
              style={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                padding: '0.65rem 0.8rem',
                borderRadius: 'var(--radius-sm)',
                background: 'var(--bg-muted)',
                border: '1px solid var(--border-subtle)',
                cursor: 'pointer',
                fontSize: '0.83rem',
              }}
            >
              <span style={{ display: 'inline-flex', alignItems: 'center', gap: '0.45rem', fontWeight: 500 }}>
                <Sparkles size={15} className="text-primary" /> Giảm chuyển động ( Tốc độ tức thì )
              </span>
              <input
                type="checkbox"
                checked={preferences.reducedMotion}
                onChange={(e) => updatePreference({ reducedMotion: e.target.checked })}
              />
            </label>
          </section>
        </div>

        <div
          style={{
            padding: '0.9rem 1.25rem',
            borderTop: '1px solid var(--border-subtle)',
            background: 'var(--bg-muted)',
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: '0.5rem',
          }}
        >
          <button type="button" className="btn-outline btn-sm" onClick={resetPreferences}>
            <RotateCcw size={14} /> Khôi phục mặc định
          </button>
          <button type="button" className="btn-primary btn-sm" onClick={closeAppearanceDrawer}>
            Hoàn tất
          </button>
        </div>
      </aside>
    </div>
  );
}

export default AppearanceDrawer;
