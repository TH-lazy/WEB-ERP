import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import {
  AlertTriangle,
  BadgeDollarSign,
  CheckCircle2,
  Layers,
  Plus,
  RefreshCw,
  Save,
  Scale,
  Search,
  SlidersHorizontal,
  Tag,
} from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

const EMPTY_PRICE_LIST = {
  priceListId: null,
  priceListCode: '',
  priceListName: '',
  channelScope: 'ALL',
  customerGroupCode: '',
  branchCode: '',
  priority: 100,
  effectiveFromUtc: '',
  effectiveToUtc: '',
  isActive: true,
};

function PricingManagementPage() {
  const { activeOrg, hasPermission } = useTenantAuth();
  const [searchParams] = useSearchParams();
  const [activeTab, setActiveTab] = useState(searchParams.get('tab') === 'price-lists' ? 'price-lists' : 'matrix');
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

  // DEF-V7-008: Quản lý Bảng giá đa cấp (cat.PriceLists)
  const [priceLists, setPriceLists] = useState([]);
  const [loadingLists, setLoadingLists] = useState(false);
  const [listForm, setListForm] = useState(EMPTY_PRICE_LIST);
  const [savingList, setSavingList] = useState(false);

  const canManage = hasPermission('pricing.prices.manage');
  const canViewCostLayers = hasPermission('pricing.cost.view');

  const loadPriceLists = useCallback(async () => {
    setLoadingLists(true);
    try {
      const data = await catalogService.getPriceLists(true);
      setPriceLists(Array.isArray(data) ? data : []);
    } catch {
      setPriceLists([]);
    } finally {
      setLoadingLists(false);
    }
  }, []);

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
    const t = setTimeout(() => {
      loadMatrix();
      loadPriceLists();
    }, 0);
    return () => clearTimeout(t);
  }, [loadMatrix, loadPriceLists, activeOrg?.organizationId]);

  const handleSavePriceList = async (e) => {
    e.preventDefault();
    if (!listForm.priceListCode.trim() || !listForm.priceListName.trim()) {
      setFeedback({ type: 'error', text: 'Vui lòng nhập Mã bảng giá và Tên bảng giá.' });
      return;
    }
    setSavingList(true);
    try {
      await catalogService.upsertPriceList({
        priceListId: listForm.priceListId || null,
        priceListCode: listForm.priceListCode.trim().toUpperCase(),
        priceListName: listForm.priceListName.trim(),
        channelScope: listForm.channelScope || 'ALL',
        customerGroupCode: listForm.customerGroupCode.trim() || null,
        branchCode: listForm.branchCode.trim() || null,
        priority: Number(listForm.priority) || 100,
        effectiveFromUtc: listForm.effectiveFromUtc ? new Date(listForm.effectiveFromUtc).toISOString() : null,
        effectiveToUtc: listForm.effectiveToUtc ? new Date(listForm.effectiveToUtc).toISOString() : null,
        isActive: Boolean(listForm.isActive),
      });
      setFeedback({ type: 'success', text: `Đã lưu bảng giá "${listForm.priceListName.trim()}" (${listForm.priceListCode.trim().toUpperCase()}).` });
      setListForm(EMPTY_PRICE_LIST);
      await loadPriceLists();
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể lưu bảng giá đa cấp.' });
    } finally {
      setSavingList(false);
    }
  };

  const editExistingPriceList = (pl) => {
    const toLocalInput = (iso) => (iso ? String(iso).slice(0, 16) : '');
    setListForm({
      priceListId: pl.priceListId ?? pl.PriceListId ?? null,
      priceListCode: pl.priceListCode ?? pl.PriceListCode ?? '',
      priceListName: pl.priceListName ?? pl.PriceListName ?? '',
      channelScope: pl.channelScope ?? pl.ChannelScope ?? 'ALL',
      customerGroupCode: pl.customerGroupCode ?? pl.CustomerGroupCode ?? '',
      branchCode: pl.branchCode ?? pl.BranchCode ?? '',
      priority: Number(pl.priority ?? pl.Priority ?? 100),
      effectiveFromUtc: toLocalInput(pl.effectiveFromUtc ?? pl.EffectiveFromUtc),
      effectiveToUtc: toLocalInput(pl.effectiveToUtc ?? pl.EffectiveToUtc),
      isActive: Boolean(pl.isActive ?? pl.IsActive ?? true),
    });
  };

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
          <Link to="/admin/orders/formula-pos" className="btn-outline" style={{ textDecoration: 'none' }}>
            <Scale size={15} /> Bảng giá thời điểm & Công thức
          </Link>
          {canViewCostLayers && (
            <Link to="/admin/pricing/cost-layers" className="btn-outline" style={{ textDecoration: 'none' }}>
              <Layers size={15} /> Lớp giá vốn (FIFO/FEFO)
            </Link>
          )}
          <button
            type="button"
            className="btn-outline"
            onClick={() => (activeTab === 'matrix' ? loadMatrix() : loadPriceLists())}
            disabled={loading || loadingLists}
          >
            <RefreshCw size={15} /> Làm mới
          </button>
          {canManage && activeTab === 'matrix' && (
            <button type="button" className="btn-primary" onClick={handleSaveAll} disabled={dirtyCount === 0}>
              <Save size={15} /> Lưu bảng giá ({dirtyCount})
            </button>
          )}
        </div>
      </div>

      {/* Tab chuyển đổi Ma trận giá & Bảng giá đa cấp (DEF-V7-008) */}
      <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '1rem', flexWrap: 'wrap' }}>
        <button
          type="button"
          className={activeTab === 'matrix' ? 'btn-primary btn-sm' : 'btn-outline btn-sm'}
          onClick={() => setActiveTab('matrix')}
        >
          <BadgeDollarSign size={15} /> Ma trận Giá & Biên lợi nhuận
        </button>
        <button
          type="button"
          className={activeTab === 'price-lists' ? 'btn-primary btn-sm' : 'btn-outline btn-sm'}
          onClick={() => setActiveTab('price-lists')}
        >
          <Tag size={15} /> Bảng giá đa cấp ({priceLists.length})
        </button>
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

      {activeTab === 'price-lists' ? (
        <div style={{ display: 'grid', gap: '1rem' }}>
          {canManage && (
            <form className="card" onSubmit={handleSavePriceList} style={{ padding: '1rem', display: 'grid', gap: '0.75rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <strong style={{ fontSize: '0.95rem' }}>
                  {listForm.priceListId ? `Chỉnh sửa bảng giá: ${listForm.priceListCode}` : 'Tạo bảng giá đa cấp mới (Bán lẻ / Sỉ / VIP / Chi nhánh / Khuyến mãi)'}
                </strong>
                {listForm.priceListId && (
                  <button type="button" className="btn-outline btn-sm" onClick={() => setListForm(EMPTY_PRICE_LIST)}>
                    Hủy sửa
                  </button>
                )}
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '0.65rem' }}>
                <input
                  type="text"
                  className="table-input"
                  value={listForm.priceListCode}
                  onChange={(e) => setListForm((p) => ({ ...p, priceListCode: e.target.value }))}
                  placeholder="Mã bảng giá * (VD: VIP-2026)"
                  required
                />
                <input
                  type="text"
                  className="table-input"
                  value={listForm.priceListName}
                  onChange={(e) => setListForm((p) => ({ ...p, priceListName: e.target.value }))}
                  placeholder="Tên bảng giá * (VD: Bảng giá Khách VIP)"
                  required
                />
                <select
                  className="table-input"
                  value={listForm.channelScope}
                  onChange={(e) => setListForm((p) => ({ ...p, channelScope: e.target.value }))}
                >
                  <option value="ALL">Kênh: Tất cả (POS & WEB)</option>
                  <option value="POS">Chỉ tại quầy (POS)</option>
                  <option value="WEB">Chỉ Storefront (WEB)</option>
                  <option value="B2B">Kênh Bán buôn (B2B)</option>
                </select>
                <input
                  type="text"
                  className="table-input"
                  value={listForm.customerGroupCode}
                  onChange={(e) => setListForm((p) => ({ ...p, customerGroupCode: e.target.value }))}
                  placeholder="Nhóm KH (VD: VIP, WHOLESALE)"
                />
                <input
                  type="text"
                  className="table-input"
                  value={listForm.branchCode}
                  onChange={(e) => setListForm((p) => ({ ...p, branchCode: e.target.value }))}
                  placeholder="Mã chi nhánh (bỏ trống = Toàn Org)"
                />
                <input
                  type="number"
                  className="table-input tabular"
                  value={listForm.priority}
                  onChange={(e) => setListForm((p) => ({ ...p, priority: e.target.value }))}
                  placeholder="Độ ưu tiên (nhỏ = ưu tiên cao)"
                  title="Số nhỏ hơn sẽ được ưu tiên áp dụng trước"
                />
                <input
                  type="datetime-local"
                  className="table-input"
                  value={listForm.effectiveFromUtc}
                  onChange={(e) => setListForm((p) => ({ ...p, effectiveFromUtc: e.target.value }))}
                  title="Hiệu lực từ"
                />
                <input
                  type="datetime-local"
                  className="table-input"
                  value={listForm.effectiveToUtc}
                  onChange={(e) => setListForm((p) => ({ ...p, effectiveToUtc: e.target.value }))}
                  title="Hiệu lực đến"
                />
              </div>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.84rem' }}>
                  <input
                    type="checkbox"
                    checked={listForm.isActive}
                    onChange={(e) => setListForm((p) => ({ ...p, isActive: e.target.checked }))}
                  />
                  Đang kích hoạt áp dụng
                </label>
                <button type="submit" className="btn-primary btn-sm" disabled={savingList}>
                  <Plus size={14} /> {savingList ? 'Đang lưu...' : listForm.priceListId ? 'Cập nhật bảng giá' : 'Tạo bảng giá'}
                </button>
              </div>
            </form>
          )}

          <div className="card table-container">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã bảng giá</th>
                  <th>Tên bảng giá</th>
                  <th>Kênh</th>
                  <th>Nhóm KH</th>
                  <th>Chi nhánh</th>
                  <th className="num-cell">Ưu tiên</th>
                  <th>Hiệu lực</th>
                  <th>Trạng thái</th>
                  {canManage && <th>Thao tác</th>}
                </tr>
              </thead>
              <tbody>
                {priceLists.length === 0 ? (
                  <tr>
                    <td colSpan={canManage ? 9 : 8} className="text-muted" style={{ textAlign: 'center', padding: '2rem' }}>
                      {loadingLists ? 'Đang tải danh sách bảng giá...' : 'Chưa có bảng giá đa cấp nào. Hệ thống đang áp dụng giá mặc định theo chi nhánh / tổ chức.'}
                    </td>
                  </tr>
                ) : (
                  priceLists.map((pl) => {
                    const id = pl.priceListId ?? pl.PriceListId;
                    const active = Boolean(pl.isActive ?? pl.IsActive);
                    const from = pl.effectiveFromUtc ?? pl.EffectiveFromUtc;
                    const to = pl.effectiveToUtc ?? pl.EffectiveToUtc;
                    return (
                      <tr key={id}>
                        <td><code>{pl.priceListCode ?? pl.PriceListCode}</code></td>
                        <td><strong>{pl.priceListName ?? pl.PriceListName}</strong></td>
                        <td><span className="badge badge-neutral">{pl.channelScope ?? pl.ChannelScope ?? 'ALL'}</span></td>
                        <td>{pl.customerGroupCode ?? pl.CustomerGroupCode ?? 'Tất cả'}</td>
                        <td>{pl.branchCode ?? pl.BranchCode ?? 'Toàn tổ chức'}</td>
                        <td className="num-cell tabular">{pl.priority ?? pl.Priority ?? 100}</td>
                        <td style={{ fontSize: '0.8rem' }}>
                          {from ? new Date(from).toLocaleDateString('vi-VN') : 'Ngay lập tức'}
                          {' → '}
                          {to ? new Date(to).toLocaleDateString('vi-VN') : 'Không giới hạn'}
                        </td>
                        <td>
                          <span className={`badge ${active ? 'badge-success' : 'badge-neutral'}`}>
                            {active ? 'Đang áp dụng' : 'Ngừng'}
                          </span>
                        </td>
                        {canManage && (
                          <td>
                            <button type="button" className="btn-outline btn-sm" onClick={() => editExistingPriceList(pl)}>
                              Sửa
                            </button>
                          </td>
                        )}
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>
      ) : (
      <>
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
      </>
      )}
    </div>
  );
}

export default PricingManagementPage;
