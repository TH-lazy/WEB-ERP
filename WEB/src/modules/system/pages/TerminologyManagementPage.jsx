import { useCallback, useEffect, useMemo, useState } from 'react';
import { BookOpen, CheckCircle2, RotateCcw, Save, Search } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useIndustryTerminology } from '../../../context/TerminologyContext';
import { terminologyService } from '../../../services/terminologyService';

const MODULES = [
  { id: 'ALL', label: 'Tất cả phân hệ' },
  { id: 'PRODUCT', label: 'Sản phẩm' },
  { id: 'POS', label: 'Bán hàng POS' },
  { id: 'PRICING', label: 'Bảng giá & Công thức' },
  { id: 'RECEIPT', label: 'Hóa đơn & Chứng từ' },
  { id: 'STOREFRONT', label: 'Storefront & Màn hình phụ' },
  { id: 'CRM', label: 'Khách hàng (CRM)' },
];

const SCOPE_BADGE = {
  ORGANIZATION: { label: 'Tùy biến cửa hàng', bg: 'var(--primary-soft)', color: 'var(--primary)' },
  INDUSTRY: { label: 'Mặc định theo ngành', bg: 'rgba(16, 185, 129, 0.14)', color: 'var(--success)' },
  NEUTRAL: { label: 'Mặc định hệ thống', bg: 'var(--bg-muted)', color: 'var(--text-secondary)' },
};

export default function TerminologyManagementPage() {
  const { activeOrg } = useTenantAuth();
  const { refreshTerminology } = useIndustryTerminology();
  const industryCode = activeOrg?.primaryIndustryCode || '';

  const [moduleCode, setModuleCode] = useState('ALL');
  const [search, setSearch] = useState('');
  const [items, setItems] = useState([]);
  const [drafts, setDrafts] = useState({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadList = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await terminologyService.getManageList({
        industryCode: industryCode || undefined,
        moduleCode: moduleCode === 'ALL' ? undefined : moduleCode,
      });
      setItems(data);
      setDrafts({});
    } catch (err) {
      setError(err?.message || 'Không tải được danh sách từ điển thuật ngữ.');
    } finally {
      setLoading(false);
    }
  }, [industryCode, moduleCode]);

  useEffect(() => {
    loadList();
  }, [loadList]);

  const filtered = useMemo(() => {
    const kw = search.trim().toLowerCase();
    if (!kw) return items;
    return items.filter((it) =>
      `${it.termKey} ${it.description} ${it.effectiveText} ${it.industryDefaultText || ''}`
        .toLowerCase()
        .includes(kw)
    );
  }, [items, search]);

  const dirtyKeys = Object.keys(drafts);

  const handleSave = async () => {
    if (dirtyKeys.length === 0) return;
    setSaving(true);
    setError('');
    setNotice('');
    try {
      const payload = dirtyKeys.map((termKey) => ({
        termKey,
        displayText: drafts[termKey],
      }));
      await terminologyService.upsertTenant(payload);
      await refreshTerminology();
      setNotice(`Đã lưu tùy biến ${payload.length} thuật ngữ cho cửa hàng ${activeOrg?.organizationName || ''}!`);
      await loadList();
    } catch (err) {
      setError(err?.message || 'Không thể lưu tùy biến thuật ngữ.');
    } finally {
      setSaving(false);
    }
  };

  const handleReset = async () => {
    setSaving(true);
    setError('');
    setNotice('');
    try {
      const res = await terminologyService.resetTenant(moduleCode === 'ALL' ? null : moduleCode);
      await refreshTerminology();
      setNotice(`Đã khôi phục ${res?.resetCount ?? 0} thuật ngữ về mặc định chuẩn theo ngành ${industryCode || 'chung'}.`);
      await loadList();
    } catch (err) {
      setError(err?.message || 'Không thể khôi phục mặc định.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div
        className="card"
        style={{
          padding: '1rem 1.25rem',
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          flexWrap: 'wrap',
          gap: 10,
        }}
      >
        <div>
          <h1 style={{ margin: 0, fontSize: '1.3rem', display: 'flex', alignItems: 'center', gap: 8 }}>
            <BookOpen size={22} /> Từ điển Thuật ngữ Ngành & Tùy biến Nhãn
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0', fontSize: '0.84rem' }}>
            Kiến trúc 3 tầng (Tùy biến Cửa hàng &gt; Chuẩn Ngành <strong>{industryCode || 'GENERIC'}</strong> &gt; Lõi Trung tính). Để trống ô nhập để quay về mặc định ngành.
          </p>
        </div>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <button
            type="button"
            className="btn-secondary"
            disabled={saving}
            onClick={handleReset}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}
          >
            <RotateCcw size={15} /> Khôi phục mặc định ngành
          </button>
          <button
            type="button"
            className="btn-primary"
            disabled={saving || dirtyKeys.length === 0}
            onClick={handleSave}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}
          >
            <Save size={15} /> {saving ? 'Đang lưu...' : `Lưu tùy biến (${dirtyKeys.length})`}
          </button>
        </div>
      </div>

      {notice && (
        <div className="card" style={{ padding: '0.65rem 1rem', borderColor: 'rgba(16,185,129,0.4)', background: 'rgba(16,185,129,0.08)', color: 'var(--success)', display: 'flex', alignItems: 'center', gap: 8 }}>
          <CheckCircle2 size={16} /> {notice}
        </div>
      )}
      {error && (
        <div className="card" role="alert" style={{ padding: '0.65rem 1rem', borderColor: 'rgba(220,38,38,0.4)', background: 'rgba(220,38,38,0.08)', color: 'var(--danger)' }}>
          {error}
        </div>
      )}

      {/* Module Tabs + Search */}
      <div className="card" style={{ padding: '0.85rem 1rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
          {MODULES.map((m) => (
            <button
              key={m.id}
              type="button"
              className={moduleCode === m.id ? 'btn-primary' : 'btn-secondary'}
              style={{ fontSize: '0.8rem', padding: '0.35rem 0.7rem' }}
              onClick={() => setModuleCode(m.id)}
            >
              {m.label}
            </button>
          ))}
        </div>
        <div style={{ position: 'relative', width: 260 }}>
          <Search size={15} style={{ position: 'absolute', left: 10, top: '50%', transform: 'translateY(-50%)', color: 'var(--text-muted)' }} />
          <input
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Tìm mã TermKey hoặc nhãn hiển thị..."
            style={{
              width: '100%',
              padding: '0.42rem 0.65rem 0.42rem 2rem',
              borderRadius: 8,
              border: '1px solid var(--border-subtle)',
              background: 'var(--bg-input)',
              color: 'var(--text-main)',
              fontSize: '0.84rem',
            }}
          />
        </div>
      </div>

      {/* Terminology Table */}
      <div className="card" style={{ padding: 0, overflowX: 'auto' }}>
        <table className="data-table" style={{ width: '100%', borderCollapse: 'collapse' }}>
          <thead>
            <tr>
              <th style={{ width: 230 }}>Mã khóa (TermKey)</th>
              <th>Mặc định Ngành / Hệ thống</th>
              <th style={{ width: 320 }}>Tùy biến của Cửa hàng (Live Preview)</th>
              <th style={{ width: 160 }}>Nguồn hiệu lực</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr>
                <td colSpan={4} style={{ textAlign: 'center', padding: '2rem' }}>Đang tải từ điển thuật ngữ...</td>
              </tr>
            ) : filtered.length === 0 ? (
              <tr>
                <td colSpan={4} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">Không có thuật ngữ nào khớp bộ lọc.</td>
              </tr>
            ) : (
              filtered.map((it) => {
                const draftVal = Object.prototype.hasOwnProperty.call(drafts, it.termKey)
                  ? drafts[it.termKey]
                  : it.orgOverrideText || '';
                const isDirty = Object.prototype.hasOwnProperty.call(drafts, it.termKey);
                const badge = SCOPE_BADGE[it.resolvedScope] || SCOPE_BADGE.NEUTRAL;
                const baseline = it.industryDefaultText || it.neutralDefaultText;
                return (
                  <tr key={it.termKey} style={{ background: isDirty ? 'var(--primary-soft)' : undefined }}>
                    <td>
                      <code style={{ fontWeight: 700, fontSize: '0.8rem' }}>{it.termKey}</code>
                      <div className="text-muted" style={{ fontSize: '0.74rem', marginTop: 2 }}>{it.description}</div>
                    </td>
                    <td>
                      <div style={{ fontWeight: 600, fontSize: '0.85rem' }}>{baseline}</div>
                      {it.industryDefaultText && it.industryDefaultText !== it.neutralDefaultText && (
                        <div className="text-muted" style={{ fontSize: '0.72rem', marginTop: 2 }}>
                          Lõi trung tính: {it.neutralDefaultText}
                        </div>
                      )}
                    </td>
                    <td>
                      <input
                        type="text"
                        value={draftVal}
                        onChange={(e) => setDrafts((prev) => ({ ...prev, [it.termKey]: e.target.value }))}
                        placeholder={baseline}
                        style={{
                          width: '100%',
                          padding: '0.4rem 0.65rem',
                          borderRadius: 8,
                          border: isDirty ? '1px solid var(--primary)' : '1px solid var(--border-subtle)',
                          background: 'var(--bg-input)',
                          color: 'var(--text-main)',
                          fontSize: '0.84rem',
                        }}
                      />
                    </td>
                    <td>
                      <span
                        className="badge"
                        style={{
                          background: badge.bg,
                          color: badge.color,
                          fontWeight: 700,
                          fontSize: '0.74rem',
                        }}
                      >
                        {badge.label}
                      </span>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}
