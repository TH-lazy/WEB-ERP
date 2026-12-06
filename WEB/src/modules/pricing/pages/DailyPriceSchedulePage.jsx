import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Calendar,
  CheckCircle2,
  Copy,
  ExternalLink,
  Info,
  Plus,
  RefreshCw,
  Save,
  TrendingDown,
  TrendingUp,
  Tv,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useIndustryCapabilities, useIndustryTerminology } from '../../../context/TerminologyContext';
import { catalogService } from '../../../services/catalogService';

const fmt = (n) => Math.round(Number(n) || 0).toLocaleString('vi-VN');

const INPUT_STYLE = {
  width: '100%',
  padding: '0.42rem 0.6rem',
  borderRadius: 8,
  border: '1px solid var(--border-subtle)',
  background: 'var(--bg-input)',
  color: 'var(--text-main)',
  fontSize: '0.84rem',
};

export default function DailyPriceSchedulePage() {
  const { activeOrg } = useTenantAuth();
  const industryCode = activeOrg?.primaryIndustryCode || '';
  const capabilities = useIndustryCapabilities(industryCode);
  const { t } = useIndustryTerminology();

  const [board, setBoard] = useState({ organization: null, items: [], updatedTodayCount: 0, carriedForwardCount: 0, publishedCount: 0 });
  const [rows, setRows] = useState([]);
  const [dirtyCodes, setDirtyCodes] = useState(() => new Set());
  const [businessDate, setBusinessDate] = useState('');
  const [filterMode, setFilterMode] = useState('ALL');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const [showAdd, setShowAdd] = useState(false);
  const [manualCodeMode, setManualCodeMode] = useState(false);
  const [newItem, setNewItem] = useState(() => ({
    itemCode: '',
    itemName: '',
    unitCode: capabilities.defaultUnitCode || 'PCS',
    buyPrice: 0,
    sellPrice: 0,
    goldPurityPercent: '',
    pricingMode: capabilities.priceBoardShowsBuyPrice ? 'SPOT_MARKET' : 'DAILY_MARKET',
    isPublishedToBoard: true,
    displayOrder: 100,
    boardGroupName: '',
    note: '',
  }));

  const orgCode = board?.organization?.organizationCode || activeOrg?.organizationCode || '';

  const loadBoard = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await catalogService.getDailyPriceBoard({
        businessDate: businessDate || undefined,
      });
      setBoard(data);
      setRows((data.items || []).map((it) => ({ ...it })));
      setDirtyCodes(new Set());
    } catch (err) {
      setError(err?.message || 'Không tải được Bảng Giá Theo Ngày.');
    } finally {
      setLoading(false);
    }
  }, [businessDate]);

  useEffect(() => {
    loadBoard();
  }, [loadBoard]);

  const handleFieldChange = (itemCode, field, value) => {
    setRows((prev) =>
      prev.map((r) => (r.itemCode === itemCode ? { ...r, [field]: value } : r))
    );
    setDirtyCodes((prev) => {
      const next = new Set(prev);
      next.add(itemCode);
      return next;
    });
  };

  const handlePublishDirty = async (publishAll = false) => {
    const targets = publishAll ? rows : rows.filter((r) => dirtyCodes.has(r.itemCode));
    if (targets.length === 0) {
      setNotice('Chưa có dòng nào thay đổi. Hãy chỉnh sửa đơn giá rồi bấm Công bố.');
      return;
    }
    setSaving(true);
    setError('');
    setNotice('');
    try {
      const res = await catalogService.bulkPublishPriceSchedules({
        industryCode: targets[0]?.industryCode || industryCode || 'GENERIC',
        items: targets.map((r) => ({
          itemCode: r.itemCode,
          itemName: r.itemName,
          unitCode: r.unitCode || capabilities.defaultUnitCode || 'PCS',
          buyPrice: Number(r.buyPrice) || 0,
          sellPrice: Number(r.sellPrice) || 0,
          goldPurityPercent: r.goldPurityPercent !== '' && r.goldPurityPercent != null ? Number(r.goldPurityPercent) : null,
          pricingMode: r.pricingMode || 'DAILY_MARKET',
          isPublishedToBoard: Boolean(r.isPublishedToBoard),
          displayOrder: Number(r.displayOrder) || 100,
          boardGroupName: r.boardGroupName || null,
          note: r.note || null,
        })),
      });
      setNotice(`Đã công bố phiên giá mới cho ${res?.publishedCount ?? targets.length} mặt hàng! Phiên cũ đã tự động đóng hiệu lực.`);
      await loadBoard();
    } catch (err) {
      setError(err?.message || 'Không thể công bố phiên giá mới.');
    } finally {
      setSaving(false);
    }
  };

  const handleAddNew = async (e) => {
    e.preventDefault();
    if (!newItem.itemName.trim()) {
      setError('Tên mặt hàng là bắt buộc.');
      return;
    }
    if (manualCodeMode && !newItem.itemCode.trim()) {
      setError('Vui lòng nhập Mã giá hoặc tắt tự nhập mã để hệ thống tự sinh (BG-0001).');
      return;
    }
    setSaving(true);
    setError('');
    try {
      const created = await catalogService.upsertPriceSchedule({
        industryCode: industryCode || 'GENERIC',
        itemCode: manualCodeMode ? newItem.itemCode.trim().toUpperCase() : '',
        itemName: newItem.itemName.trim(),
        unitCode: newItem.unitCode.trim().toUpperCase() || capabilities.defaultUnitCode || 'PCS',
        buyPrice: Number(newItem.buyPrice) || 0,
        sellPrice: Number(newItem.sellPrice) || 0,
        goldPurityPercent: newItem.goldPurityPercent !== '' ? Number(newItem.goldPurityPercent) : null,
        pricingMode: newItem.pricingMode || 'DAILY_MARKET',
        isPublishedToBoard: Boolean(newItem.isPublishedToBoard),
        displayOrder: Number(newItem.displayOrder) || 100,
        boardGroupName: newItem.boardGroupName.trim() || null,
        note: newItem.note.trim() || null,
      });
      setShowAdd(false);
      setManualCodeMode(false);
      setNewItem({
        itemCode: '',
        itemName: '',
        unitCode: capabilities.defaultUnitCode || 'PCS',
        buyPrice: 0,
        sellPrice: 0,
        goldPurityPercent: '',
        pricingMode: capabilities.priceBoardShowsBuyPrice ? 'SPOT_MARKET' : 'DAILY_MARKET',
        isPublishedToBoard: true,
        displayOrder: 100,
        boardGroupName: '',
        note: '',
      });
      setNotice(`Đã thêm mặt hàng mới (${created?.itemCode || 'BG'}) vào Bảng Giá Theo Ngày.`);
      await loadBoard();
    } catch (err) {
      setError(err?.message || 'Không thêm được mặt hàng mới.');
    } finally {
      setSaving(false);
    }
  };

  const publicBoardUrl = useMemo(() => {
    const theme = capabilities.priceBoardTheme || 'retail';
    return `/price-board?org=${encodeURIComponent(orgCode)}&theme=${theme}`;
  }, [orgCode, capabilities]);

  const copyPublicLink = () => {
    const full = `${window.location.origin}${publicBoardUrl}`;
    navigator.clipboard?.writeText(full).then(() => {
      setNotice(`Đã sao chép liên kết Bảng Giá TV: ${full}`);
    }).catch(() => {
      setNotice(`Liên kết Bảng Giá TV: ${full}`);
    });
  };

  const filteredRows = useMemo(() => {
    const kw = search.trim().toLowerCase();
    return rows.filter((r) => {
      if (filterMode === 'UPDATED_TODAY' && r.priceSourceStatus !== 'UPDATED_TODAY') return false;
      if (filterMode === 'CARRIED_FORWARD' && r.priceSourceStatus !== 'CARRIED_FORWARD') return false;
      if (filterMode === 'PUBLISHED' && !r.isPublishedToBoard) return false;
      if (kw) {
        const hay = `${r.itemCode} ${r.itemName} ${r.boardGroupName || ''}`.toLowerCase();
        if (!hay.includes(kw)) return false;
      }
      return true;
    });
  }, [rows, filterMode, search]);

  const totalCols = capabilities.priceBoardShowsBuyPrice ? 10 : 9;

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div
        className="card"
        style={{
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          flexWrap: 'wrap',
          gap: '0.75rem',
          padding: '1rem 1.25rem',
        }}
      >
        <div>
          <h1 style={{ margin: 0, fontSize: '1.3rem', display: 'flex', alignItems: 'center', gap: 8 }}>
            <Tv size={22} /> {t('pricing.board.title', 'Bảng Giá Ngày & Phiên (Carry-Forward)')}
          </h1>
          <p className="text-muted" style={{ margin: '0.2rem 0 0', fontSize: '0.84rem' }}>
            {t('pricing.board.subtitle', 'Mặt hàng chưa đổi giá hôm nay tự động kế thừa phiên gần nhất. Chỉnh sửa trực tiếp và công bố lên Bảng Giá TV & POS.')}
          </p>
        </div>

        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <button type="button" className="btn-secondary" onClick={copyPublicLink} style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
            <Copy size={15} /> Copy link TV
          </button>
          <a
            href={publicBoardUrl}
            target="_blank"
            rel="noopener noreferrer"
            className="btn-secondary"
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6, textDecoration: 'none' }}
          >
            <ExternalLink size={15} /> Mở màn hình TV ↗
          </a>
          <button
            type="button"
            className="btn-secondary"
            onClick={() => setShowAdd((v) => !v)}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}
          >
            <Plus size={15} /> Thêm mã giá mới
          </button>
          <button
            type="button"
            className="btn-primary"
            disabled={saving || dirtyCodes.size === 0}
            onClick={() => handlePublishDirty(false)}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}
          >
            <Save size={15} /> {saving ? 'Đang công bố...' : `Công bố phiên mới (${dirtyCodes.size})`}
          </button>
        </div>
      </div>

      {!capabilities.hasDailyPriceBoard && (
        <div
          className="card"
          style={{
            padding: '0.75rem 1rem',
            background: 'var(--bg-muted)',
            border: '1px solid var(--border-subtle)',
            display: 'flex',
            alignItems: 'center',
            gap: 10,
            fontSize: '0.84rem',
            color: 'var(--text-secondary)',
          }}
        >
          <Info size={18} color="var(--primary)" />
          <span>
            Ngành <strong>{capabilities.displayName}</strong> vận hành chủ yếu theo giá niêm yết từng sản phẩm. Khi mở màn hình TV (<code>/price-board</code>) mà chưa có mã giá ngày, hệ thống sẽ tự động hiển thị <strong>Storefront Showcase</strong> các sản phẩm nổi bật.
          </span>
        </div>
      )}

      {/* KPI Cards */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '0.75rem' }}>
        <div className="card" style={{ padding: '0.85rem 1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.78rem' }}>Tổng mặt hàng hiệu lực</div>
          <div style={{ fontSize: '1.45rem', fontWeight: 800 }}>{rows.length}</div>
        </div>
        <div className="card" style={{ padding: '0.85rem 1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.78rem' }}>Cập nhật hôm nay</div>
          <div style={{ fontSize: '1.45rem', fontWeight: 800, color: 'var(--success)' }}>{board.updatedTodayCount}</div>
        </div>
        <div className="card" style={{ padding: '0.85rem 1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.78rem' }}>Kế thừa (Carry-Forward)</div>
          <div style={{ fontSize: '1.45rem', fontWeight: 800, color: 'var(--warning)' }}>{board.carriedForwardCount}</div>
        </div>
        <div className="card" style={{ padding: '0.85rem 1rem' }}>
          <div className="text-muted" style={{ fontSize: '0.78rem' }}>Hiển thị trên Bảng Giá TV</div>
          <div style={{ fontSize: '1.45rem', fontWeight: 800, color: 'var(--primary)' }}>{board.publishedCount}</div>
        </div>
      </div>

      {notice && (
        <div
          className="card"
          style={{
            padding: '0.65rem 1rem',
            borderColor: 'rgba(16, 185, 129, 0.4)',
            background: 'rgba(16, 185, 129, 0.08)',
            color: 'var(--success)',
            display: 'flex',
            alignItems: 'center',
            gap: 8,
            fontSize: '0.86rem',
          }}
        >
          <CheckCircle2 size={16} /> {notice}
        </div>
      )}
      {error && (
        <div
          className="card"
          role="alert"
          style={{
            padding: '0.65rem 1rem',
            borderColor: 'rgba(220, 38, 38, 0.4)',
            background: 'rgba(220, 38, 38, 0.08)',
            color: 'var(--danger)',
            fontSize: '0.86rem',
          }}
        >
          {error}
        </div>
      )}

      {showAdd && (
        <form className="card" onSubmit={handleAddNew} style={{ padding: '1rem 1.25rem', display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
            <h3 style={{ margin: 0, fontSize: '1rem' }}>Thêm mã mặt hàng mới vào Bảng Giá Ngày</h3>
            <label style={{ fontSize: '0.78rem', display: 'inline-flex', alignItems: 'center', gap: 5, cursor: 'pointer', color: 'var(--primary)' }}>
              <input
                type="checkbox"
                checked={manualCodeMode}
                onChange={(e) => {
                  setManualCodeMode(e.target.checked);
                  if (!e.target.checked) setNewItem((prev) => ({ ...prev, itemCode: '' }));
                }}
              />
              Tự nhập mã bảng giá
            </label>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(175px, 1fr))', gap: '0.65rem' }}>
            {manualCodeMode ? (
              <input
                style={INPUT_STYLE}
                required
                placeholder="Mã giá (VD: BG-0001) *"
                value={newItem.itemCode}
                onChange={(e) => setNewItem({ ...newItem, itemCode: e.target.value })}
              />
            ) : (
              <input
                style={{ ...INPUT_STYLE, background: 'var(--bg-muted)', color: 'var(--text-muted)' }}
                disabled
                readOnly
                value="Tự động tạo mã (BG-0001)"
              />
            )}
            <input style={INPUT_STYLE} required placeholder="Tên hiển thị *" value={newItem.itemName} onChange={(e) => setNewItem({ ...newItem, itemName: e.target.value })} />
            <input style={INPUT_STYLE} placeholder={`ĐVT (VD: ${capabilities.defaultUnitCode})`} value={newItem.unitCode} onChange={(e) => setNewItem({ ...newItem, unitCode: e.target.value })} />
            {capabilities.priceBoardShowsBuyPrice && (
              <input style={INPUT_STYLE} type="number" min="0" placeholder={t('pricing.board.buyPrice', 'Giá mua vào')} value={newItem.buyPrice} onChange={(e) => setNewItem({ ...newItem, buyPrice: e.target.value })} />
            )}
            <input style={INPUT_STYLE} type="number" min="0" required placeholder={`${t('pricing.board.sellPrice', 'Giá bán ra')} *`} value={newItem.sellPrice} onChange={(e) => setNewItem({ ...newItem, sellPrice: e.target.value })} />
            {capabilities.priceBoardShowsPurity && (
              <input style={INPUT_STYLE} type="number" step="0.01" placeholder="Hàm lượng % (tùy chọn)" value={newItem.goldPurityPercent} onChange={(e) => setNewItem({ ...newItem, goldPurityPercent: e.target.value })} />
            )}
            <input style={INPUT_STYLE} placeholder="Nhóm bảng TV" value={newItem.boardGroupName} onChange={(e) => setNewItem({ ...newItem, boardGroupName: e.target.value })} />
            <input style={INPUT_STYLE} type="number" placeholder="Thứ tự TV" value={newItem.displayOrder} onChange={(e) => setNewItem({ ...newItem, displayOrder: e.target.value })} />
          </div>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.84rem' }}>
              <input type="checkbox" checked={newItem.isPublishedToBoard} onChange={(e) => setNewItem({ ...newItem, isPublishedToBoard: e.target.checked })} />
              Công bố ngay lên Bảng Giá TV (/price-board)
            </label>
            <div style={{ display: 'flex', gap: 8 }}>
              <button type="button" className="btn-secondary" onClick={() => setShowAdd(false)}>Hủy</button>
              <button type="submit" className="btn-primary" disabled={saving}>Lưu & Công bố</button>
            </div>
          </div>
        </form>
      )}

      {/* Filter Bar */}
      <div className="card" style={{ padding: '0.85rem 1rem', display: 'flex', gap: 10, flexWrap: 'wrap', alignItems: 'center', justifyContent: 'space-between' }}>
        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
          {[
            { id: 'ALL', label: `Tất cả (${rows.length})` },
            { id: 'UPDATED_TODAY', label: `Đổi hôm nay (${board.updatedTodayCount})` },
            { id: 'CARRIED_FORWARD', label: `Kế thừa (${board.carriedForwardCount})` },
            { id: 'PUBLISHED', label: `Đang hiện TV (${board.publishedCount})` },
          ].map((tab) => (
            <button
              key={tab.id}
              type="button"
              className={filterMode === tab.id ? 'btn-primary' : 'btn-secondary'}
              style={{ fontSize: '0.8rem', padding: '0.35rem 0.7rem' }}
              onClick={() => setFilterMode(tab.id)}
            >
              {tab.label}
            </button>
          ))}
        </div>

        <div style={{ display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            <Calendar size={15} />
            <input
              style={{ ...INPUT_STYLE, width: 'auto' }}
              type="date"
              value={businessDate}
              onChange={(e) => setBusinessDate(e.target.value)}
              title="Xem bảng giá hiệu lực tại ngày"
            />
          </div>
          <input
            style={{ ...INPUT_STYLE, width: 220 }}
            type="text"
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Tìm mã / tên mặt hàng..."
          />
          <button type="button" className="btn-secondary" onClick={loadBoard} disabled={loading}>
            <RefreshCw size={15} />
          </button>
        </div>
      </div>

      {/* Main Editable Daily Grid */}
      <div className="card" style={{ padding: 0, overflowX: 'auto' }}>
        <table className="data-table" style={{ width: '100%', borderCollapse: 'collapse' }}>
          <thead>
            <tr>
              <th>Mã / Tên mặt hàng</th>
              <th>Nhóm TV</th>
              <th>ĐVT</th>
              {capabilities.priceBoardShowsBuyPrice && (
                <th style={{ textAlign: 'right' }}>{t('pricing.board.buyPrice', 'Giá Mua vào')}</th>
              )}
              <th style={{ textAlign: 'right' }}>{t('pricing.board.sellPrice', 'Giá Bán ra')}</th>
              <th style={{ textAlign: 'right' }}>Biến động</th>
              <th>Trạng thái phiên</th>
              <th style={{ textAlign: 'center' }}>Hiện TV</th>
              <th style={{ width: 76 }}>Thứ tự</th>
              <th>Ghi chú</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr>
                <td colSpan={totalCols} style={{ textAlign: 'center', padding: '2rem' }}>Đang tải Bảng Giá Theo Ngày...</td>
              </tr>
            ) : filteredRows.length === 0 ? (
              <tr>
                <td colSpan={totalCols} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                  Chưa có dòng giá nào khớp bộ lọc.
                </td>
              </tr>
            ) : (
              filteredRows.map((row) => {
                const isDirty = dirtyCodes.has(row.itemCode);
                const isToday = row.priceSourceStatus === 'UPDATED_TODAY';
                const delta = Number(row.sellDelta) || 0;
                return (
                  <tr
                    key={row.itemCode}
                    style={{
                      background: isDirty ? 'var(--primary-soft)' : undefined,
                    }}
                  >
                    <td>
                      <div style={{ fontWeight: 700 }}>{row.itemName}</div>
                      <div className="text-muted" style={{ fontSize: '0.75rem' }}>
                        <code>{row.itemCode}</code>
                        {capabilities.priceBoardShowsPurity && row.goldPurityPercent ? ` · Hàm lượng ${row.goldPurityPercent}%` : ''}
                        {isDirty ? <span style={{ color: 'var(--primary)', fontWeight: 700 }}> · Chưa lưu</span> : null}
                      </div>
                    </td>
                    <td>
                      <input
                        style={{ ...INPUT_STYLE, width: 130, fontSize: '0.8rem' }}
                        type="text"
                        value={row.boardGroupName || ''}
                        onChange={(e) => handleFieldChange(row.itemCode, 'boardGroupName', e.target.value)}
                      />
                    </td>
                    <td>
                      <input
                        style={{ ...INPUT_STYLE, width: 68, fontSize: '0.8rem', textAlign: 'center' }}
                        type="text"
                        value={row.unitCode || ''}
                        onChange={(e) => handleFieldChange(row.itemCode, 'unitCode', e.target.value.toUpperCase())}
                      />
                    </td>
                    {capabilities.priceBoardShowsBuyPrice && (
                      <td style={{ textAlign: 'right' }}>
                        <input
                          style={{ ...INPUT_STYLE, width: 120, textAlign: 'right', fontWeight: 600 }}
                          type="number"
                          min="0"
                          value={row.buyPrice}
                          onChange={(e) => handleFieldChange(row.itemCode, 'buyPrice', Number(e.target.value))}
                        />
                      </td>
                    )}
                    <td style={{ textAlign: 'right' }}>
                      <input
                        style={{ ...INPUT_STYLE, width: 120, textAlign: 'right', fontWeight: 700, color: 'var(--success)' }}
                        type="number"
                        min="0"
                        value={row.sellPrice}
                        onChange={(e) => handleFieldChange(row.itemCode, 'sellPrice', Number(e.target.value))}
                      />
                    </td>
                    <td style={{ textAlign: 'right', whiteSpace: 'nowrap', fontSize: '0.8rem' }}>
                      {delta > 0 ? (
                        <span style={{ color: 'var(--success)', fontWeight: 700, display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                          <TrendingUp size={13} /> +{fmt(delta)} ({row.sellDeltaPercent}%)
                        </span>
                      ) : delta < 0 ? (
                        <span style={{ color: 'var(--danger)', fontWeight: 700, display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                          <TrendingDown size={13} /> {fmt(delta)} ({row.sellDeltaPercent}%)
                        </span>
                      ) : (
                        <span className="text-muted">0đ</span>
                      )}
                    </td>
                    <td>
                      <span
                        className="badge"
                        style={{
                          background: isToday ? 'rgba(16, 185, 129, 0.14)' : 'rgba(245, 158, 11, 0.16)',
                          color: isToday ? 'var(--success)' : 'var(--warning)',
                          fontWeight: 700,
                          fontSize: '0.74rem',
                        }}
                      >
                        {isToday ? 'Cập nhật hôm nay' : 'Kế thừa phiên trước'}
                      </span>
                      <div className="text-muted" style={{ fontSize: '0.72rem', marginTop: 2 }}>
                        Ngày {String(row.businessDate || '').slice(0, 10)}
                      </div>
                    </td>
                    <td style={{ textAlign: 'center' }}>
                      <input
                        type="checkbox"
                        checked={Boolean(row.isPublishedToBoard)}
                        onChange={(e) => handleFieldChange(row.itemCode, 'isPublishedToBoard', e.target.checked)}
                      />
                    </td>
                    <td>
                      <input
                        style={{ ...INPUT_STYLE, width: 64, textAlign: 'center' }}
                        type="number"
                        value={row.displayOrder ?? 100}
                        onChange={(e) => handleFieldChange(row.itemCode, 'displayOrder', Number(e.target.value))}
                      />
                    </td>
                    <td>
                      <input
                        style={{ ...INPUT_STYLE, width: 150, fontSize: '0.8rem' }}
                        type="text"
                        value={row.note || ''}
                        onChange={(e) => handleFieldChange(row.itemCode, 'note', e.target.value)}
                        placeholder="Ghi chú phiên..."
                      />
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
