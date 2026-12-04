import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { AlertTriangle, BadgeDollarSign, CheckCircle2, RefreshCw, Save, Search, SlidersHorizontal } from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

function PricingManagementPage() {
  const { activeOrg, hasPermission } = useTenantAuth();
  const [searchParams] = useSearchParams();
  const [search, setSearch] = useState(searchParams.get('sku') || '');
  const [marginStatus, setMarginStatus] = useState('ALL');
  const [lowThreshold, setLowThreshold] = useState(10);
  const [page, setPage] = useState(1);
  const [matrix, setMatrix] = useState({ items: [], totalCount: 0, summary: null });
  const [loading, setLoading] = useState(false);
  const [edits, setEdits] = useState({});
  const [bulkMode, setBulkMode] = useState('TARGET_MARGIN');
  const [bulkPercent, setBulkPercent] = useState(20);
  const [changeReason, setChangeReason] = useState('Điều chỉnh giá theo biến động giá nhập lô mới');
  const [feedback, setFeedback] = useState(null);

  const canManage = hasPermission('pricing.prices.manage');

  const loadMatrix = useCallback(async () => {
    setLoading(true);
    try {
      const data = await catalogService.getPricingMatrix({
        search,
        marginStatus,
        lowMarginThreshold: lowThreshold,
        page,
        pageSize: 25,
      });
      setMatrix({
        items: Array.isArray(data?.items) ? data.items : [],
        totalCount: Number(data?.totalCount ?? 0),
        summary: data?.summary || null,
      });
    } catch {
      setMatrix({ items: [], totalCount: 0, summary: null });
    } finally {
      setLoading(false);
    }
  }, [search, marginStatus, lowThreshold, page]);

  useEffect(() => {
    const t = setTimeout(() => { loadMatrix(); }, 0);
    return () => clearTimeout(t);
  }, [loadMatrix, activeOrg?.organizationId]);

  const summary = matrix.summary || {};
  const dirtyCount = useMemo(() => Object.keys(edits).length, [edits]);

  const setField = (variantId, field, value, item) => {
    setEdits((prev) => {
      const cur = prev[variantId] || {
        productVariantId: variantId,
        newSellingPrice: Number(item.currentSellingPrice ?? item.CurrentSellingPrice ?? 0),
        minSellingPrice: item.minSellingPrice ?? item.MinSellingPrice ?? null,
        targetMarginPercent: item.targetMarginPercent ?? item.TargetMarginPercent ?? null,
        autoPriceMode: item.autoPriceMode ?? item.AutoPriceMode ?? 'MANUAL',
        costSnapshot: Number(item.latestReceiptCost ?? item.LatestReceiptCost ?? item.avgCost ?? item.AvgCost ?? 0),
      };
      return { ...prev, [variantId]: { ...cur, [field]: value } };
    });
  };

  const applyFormulaToVisible = () => {
    const pct = Number(bulkPercent);
    if (Number.isNaN(pct) || pct < 0 || (bulkMode === 'TARGET_MARGIN' && pct >= 100)) {
      setFeedback({ type: 'error', text: 'Tỷ lệ % không hợp lệ (Target Margin phải nhỏ hơn 100%).' });
      return;
    }
    const nextEdits = { ...edits };
    matrix.items.forEach((item) => {
      const vid = item.variantId ?? item.VariantId;
      const latest = Number(item.latestReceiptCost ?? item.LatestReceiptCost ?? 0);
      const avg = Number(item.avgCost ?? item.AvgCost ?? 0);
      const baseCost = bulkMode === 'MARKUP_ON_AVG' ? (avg || latest) : (latest || avg);
      if (baseCost <= 0) return;
      const newPrice =
        bulkMode === 'TARGET_MARGIN'
          ? Math.round(baseCost / (1 - pct / 100))
          : Math.round(baseCost * (1 + pct / 100));
      nextEdits[vid] = {
        productVariantId: vid,
        newSellingPrice: newPrice,
        minSellingPrice: Math.ceil(baseCost),
        targetMarginPercent: bulkMode === 'TARGET_MARGIN' ? pct : null,
        autoPriceMode: bulkMode,
        costSnapshot: baseCost,
      };
    });
    setEdits(nextEdits);
    setFeedback({ type: 'info', text: `Đã tính giá đề xuất cho ${Object.keys(nextEdits).length} SKU. Nhấn "Lưu bảng giá" để áp dụng.` });
  };

  const handleSaveAll = async () => {
    if (dirtyCount === 0) return;
    try {
      const items = Object.values(edits).map((e) => ({
        productVariantId: e.productVariantId,
        newSellingPrice: Number(e.newSellingPrice),
        minSellingPrice: e.minSellingPrice === '' || e.minSellingPrice === null ? null : Number(e.minSellingPrice),
        targetMarginPercent: e.targetMarginPercent === '' || e.targetMarginPercent === null ? null : Number(e.targetMarginPercent),
        autoPriceMode: e.autoPriceMode || 'MANUAL',
        costSnapshot: Number(e.costSnapshot || 0),
      }));
      const res = await catalogService.bulkUpdatePricing({ changeReason, items });
      setEdits({});
      setFeedback({ type: 'success', text: `Đã cập nhật thành công giá bán cho ${res?.updatedCount ?? items.length} SKU.` });
      loadMatrix();
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Cập nhật giá bán thất bại.' });
    }
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Trung tâm Quản lý Giá bán & Biên lợi nhuận</h1>
          <p>
            So sánh trực tiếp <strong>Giá bán hiện hành</strong> với <strong>Giá vốn BQ (MWAC)</strong>, <strong>Giá nhập lô gần nhất</strong> & <strong>Giá lô FIFO kế tiếp</strong> · Tổ chức <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadMatrix} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
          {canManage && (
            <button type="button" className="btn-primary" onClick={handleSaveAll} disabled={dirtyCount === 0}>
              <Save size={15} /> Lưu bảng giá ({dirtyCount})
            </button>
          )}
        </div>
      </div>

      {feedback && (
        <div
          className="card"
          style={{
            marginBottom: '1rem',
            padding: '0.75rem 1rem',
            borderLeft: `4px solid ${feedback.type === 'error' ? 'var(--error)' : feedback.type === 'success' ? 'var(--success)' : 'var(--primary)'}`,
          }}
        >
          {feedback.text}
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card" onClick={() => { setMarginStatus('ALL'); setPage(1); }} style={{ cursor: 'pointer' }}>
          <div className="stat-header"><span className="stat-title">Tổng số SKU quản trị</span><span className="stat-icon"><BadgeDollarSign size={18} /></span></div>
          <strong className="stat-value tabular">{Number(summary.totalSkus ?? summary.TotalSkus ?? matrix.totalCount)}</strong>
        </div>
        <div className="card stat-card" onClick={() => { setMarginStatus('LOSS'); setPage(1); }} style={{ cursor: 'pointer' }}>
          <div className="stat-header">
            <span className="stat-title">SKU đang BÁN LỖ (&lt; Giá vốn)</span>
            <span className="stat-icon" style={{ background: 'var(--error-soft)', color: 'var(--error)' }}><AlertTriangle size={18} /></span>
          </div>
          <strong className="stat-value tabular" style={{ color: 'var(--error)' }}>
            {Number(summary.lossSkuCount ?? summary.LossSkuCount ?? 0)}
          </strong>
        </div>
        <div className="card stat-card" onClick={() => { setMarginStatus('LOW_MARGIN'); setPage(1); }} style={{ cursor: 'pointer' }}>
          <div className="stat-header">
            <span className="stat-title">SKU biên mỏng (&lt; {lowThreshold}%)</span>
            <span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><SlidersHorizontal size={18} /></span>
          </div>
          <strong className="stat-value tabular" style={{ color: 'var(--warning)' }}>
            {Number(summary.lowMarginSkuCount ?? summary.LowMarginSkuCount ?? 0)}
          </strong>
        </div>
        <div className="card stat-card" onClick={() => { setMarginStatus('HEALTHY'); setPage(1); }} style={{ cursor: 'pointer' }}>
          <div className="stat-header">
            <span className="stat-title">SKU biên lợi nhuận tốt</span>
            <span className="stat-icon" style={{ background: 'var(--success-soft)', color: 'var(--success)' }}><CheckCircle2 size={18} /></span>
          </div>
          <strong className="stat-value tabular" style={{ color: 'var(--success)' }}>
            {Number(summary.healthySkuCount ?? summary.HealthySkuCount ?? 0)}
          </strong>
        </div>
      </div>

      {/* Bộ lọc & Công cụ Bulk Reprice */}
      <div className="card" style={{ marginBottom: '1rem', padding: '0.85rem 1rem', display: 'flex', flexWrap: 'wrap', gap: '0.65rem', alignItems: 'center', justifyContent: 'space-between' }}>
        <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.55rem', alignItems: 'center' }}>
          <div style={{ position: 'relative' }}>
            <Search size={14} style={{ position: 'absolute', left: 10, top: 10, color: 'var(--text-muted)' }} />
            <input
              type="text"
              className="table-input"
              style={{ paddingLeft: 30, minWidth: 220 }}
              value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }}
              placeholder="Tìm SKU / Tên sản phẩm..."
            />
          </div>
          <select className="table-input" value={marginStatus} onChange={(e) => { setMarginStatus(e.target.value); setPage(1); }}>
            <option value="ALL">Tất cả trạng thái biên</option>
            <option value="LOSS">Chỉ xem SKU đang BÁN LỖ</option>
            <option value="LOW_MARGIN">Chỉ xem SKU biên mỏng</option>
            <option value="HEALTHY">Biên lợi nhuận tốt</option>
            <option value="MISSING_COST">Chưa có giá vốn nhập</option>
          </select>
          <input
            type="number"
            className="table-input"
            style={{ width: 95 }}
            value={lowThreshold}
            min={1}
            max={80}
            onChange={(e) => setLowThreshold(Number(e.target.value) || 10)}
            title="Ngưỡng biên mỏng (%)"
          />
        </div>

        {canManage && (
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem', alignItems: 'center' }}>
            <select className="table-input" value={bulkMode} onChange={(e) => setBulkMode(e.target.value)}>
              <option value="TARGET_MARGIN">Định giá theo Biên mục tiêu (%)</option>
              <option value="MARKUP_ON_LATEST">Cộng lãi trên Giá nhập gần nhất (%)</option>
              <option value="MARKUP_ON_AVG">Cộng lãi trên Giá vốn BQ (%)</option>
            </select>
            <input
              type="number"
              className="table-input"
              style={{ width: 78 }}
              value={bulkPercent}
              onChange={(e) => setBulkPercent(e.target.value)}
            />
            <button type="button" className="btn-outline btn-sm" onClick={applyFormulaToVisible}>
              Áp công thức hàng loạt
            </button>
          </div>
        )}
      </div>

      {canManage && dirtyCount > 0 && (
        <div className="card" style={{ marginBottom: '0.75rem', padding: '0.65rem 1rem', display: 'flex', gap: '0.75rem', alignItems: 'center' }}>
          <span style={{ fontSize: '0.84rem', fontWeight: 600 }}>Lý do đổi giá ({dirtyCount} SKU):</span>
          <input
            type="text"
            className="table-input"
            style={{ flex: 1 }}
            value={changeReason}
            onChange={(e) => setChangeReason(e.target.value)}
          />
        </div>
      )}

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>SKU / Sản phẩm</th>
              <th className="num-cell">Giá vốn BQ (MWAC)</th>
              <th className="num-cell">Giá nhập gần nhất</th>
              <th className="num-cell">Lô FIFO kế tiếp</th>
              <th className="num-cell">Giá bán hiện hành</th>
              <th className="num-cell">Giá sàn (Min)</th>
              <th className="num-cell">Lãi/Lỗ trên giá mới</th>
              <th>Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            {matrix.items.length === 0 ? (
              <tr>
                <td colSpan={8} className="text-muted" style={{ textAlign: 'center', padding: '2rem' }}>
                  {loading ? 'Đang tải ma trận giá...' : 'Không có dữ liệu sản phẩm khớp bộ lọc.'}
                </td>
              </tr>
            ) : (
              matrix.items.map((item) => {
                const vid = item.variantId ?? item.VariantId;
                const edit = edits[vid];
                const avgCost = Number(item.avgCost ?? item.AvgCost ?? 0);
                const latestCost = Number(item.latestReceiptCost ?? item.LatestReceiptCost ?? 0);
                const nextFifo = Number(item.nextFifoCost ?? item.NextFifoCost ?? 0);
                const sellPrice = edit ? Number(edit.newSellingPrice) : Number(item.currentSellingPrice ?? item.CurrentSellingPrice ?? 0);
                const minPrice = edit ? (edit.minSellingPrice ?? '') : (item.minSellingPrice ?? item.MinSellingPrice ?? '');
                const refCost = latestCost > 0 ? latestCost : avgCost;
                const gp = sellPrice - refCost;
                const marginPct = sellPrice > 0 && refCost > 0 ? ((gp / sellPrice) * 100) : 0;
                const status =
                  refCost <= 0
                    ? 'MISSING_COST'
                    : gp < 0
                      ? 'LOSS'
                      : marginPct < lowThreshold
                        ? 'LOW_MARGIN'
                        : 'HEALTHY';

                return (
                  <tr key={vid} style={status === 'LOSS' ? { background: 'var(--error-soft)' } : undefined}>
                    <td>
                      <strong style={{ display: 'block', fontSize: '0.86rem' }}>{item.productName ?? item.ProductName}</strong>
                      <small className="text-muted"><code>{item.skuCode ?? item.SkuCode}</code> · {item.variantName ?? item.VariantName}</small>
                    </td>
                    <td className="num-cell tabular">{formatVnd(avgCost)}</td>
                    <td className="num-cell tabular"><strong>{formatVnd(latestCost)}</strong></td>
                    <td className="num-cell tabular">{formatVnd(nextFifo)}</td>
                    <td className="num-cell">
                      {canManage ? (
                        <input
                          type="number"
                          className="table-input tabular"
                          style={{ width: 130, textAlign: 'right' }}
                          value={sellPrice}
                          onChange={(e) => setField(vid, 'newSellingPrice', Number(e.target.value), item)}
                        />
                      ) : (
                        <strong className="tabular">{formatVnd(sellPrice)}</strong>
                      )}
                    </td>
                    <td className="num-cell">
                      {canManage ? (
                        <input
                          type="number"
                          className="table-input tabular"
                          style={{ width: 120, textAlign: 'right' }}
                          value={minPrice}
                          placeholder="—"
                          onChange={(e) => setField(vid, 'minSellingPrice', e.target.value === '' ? null : Number(e.target.value), item)}
                        />
                      ) : (
                        <span className="tabular">{minPrice ? formatVnd(Number(minPrice)) : '—'}</span>
                      )}
                    </td>
                    <td className="num-cell tabular" style={{ color: gp < 0 ? 'var(--error)' : 'var(--success)', fontWeight: 700 }}>
                      {gp < 0 ? `-${formatVnd(Math.abs(gp))}` : formatVnd(gp)}
                      <small style={{ display: 'block', fontWeight: 500 }}>({marginPct.toFixed(1)}%)</small>
                    </td>
                    <td>
                      {status === 'LOSS' && <span className="badge badge-danger">BÁN LỖ</span>}
                      {status === 'LOW_MARGIN' && <span className="badge badge-warning">BIÊN MỎNG</span>}
                      {status === 'HEALTHY' && <span className="badge badge-success">TỐT</span>}
                      {status === 'MISSING_COST' && <span className="badge badge-neutral">CHƯA CÓ GIÁ VỐN</span>}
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

export default PricingManagementPage;
