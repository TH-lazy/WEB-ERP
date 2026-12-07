import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, CheckCircle, RefreshCw } from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import './InventoryForm.css';

function StockAdjustment() {
  const { activeOrg } = useTenantAuth();
  const [warehouses, setWarehouses] = useState([]);
  const [balances, setBalances] = useState([]);
  const [adjustments, setAdjustments] = useState({ items: [], totalCount: 0 });
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);

  const [warehouseId, setWarehouseId] = useState('');
  const [variantRef, setVariantRef] = useState('');
  const [countedQty, setCountedQty] = useState(25);
  const [reason, setReason] = useState('Kiểm kê định kỳ cuối tháng — cân bằng sổ sách');
  const [feedback, setFeedback] = useState(null);
  const [busy, setBusy] = useState(false);

  const loadData = useCallback(async () => {
    try {
      const [whsRes, balsRes, adjsRes] = await Promise.allSettled([
        inventoryService.getWarehouses(),
        inventoryService.getBalancesPaged({ page: 1, pageSize: 50 }),
        inventoryService.getAdjustments(page, pageSize),
      ]);
      const errs = [];
      if (whsRes.status === 'fulfilled') {
        const whs = Array.isArray(whsRes.value) ? whsRes.value.filter(Boolean) : [];
        setWarehouses(whs);
        if (whs[0] && !warehouseId) setWarehouseId(whs[0].warehouseId || whs[0].WarehouseId);
      } else {
        errs.push(whsRes.reason?.message || 'Không tải được danh sách kho');
      }
      if (balsRes.status === 'fulfilled') {
        const items = Array.isArray(balsRes.value?.items) ? balsRes.value.items.filter(Boolean) : [];
        setBalances(items);
        if (items[0] && !variantRef) {
          setVariantRef(items[0].variantRef);
          setCountedQty(Number(items[0].qtyOnHand || 0));
        }
      } else {
        errs.push(balsRes.reason?.message || 'Không tải được tồn kho');
      }
      if (adjsRes.status === 'fulfilled') {
        setAdjustments({ items: Array.isArray(adjsRes.value?.items) ? adjsRes.value.items.filter(Boolean) : [], totalCount: Number(adjsRes.value?.totalCount || 0) });
      } else {
        errs.push(adjsRes.reason?.message || 'Không tải được phiếu kiểm kê');
      }
      if (errs.length > 0) setFeedback({ type: 'error', text: errs.join(' · ') });
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể tải dữ liệu kiểm kê kho.' });
    }
  }, [page, pageSize, warehouseId, variantRef]);

  useEffect(() => {
    const t = setTimeout(() => { loadData(); }, 0);
    return () => clearTimeout(t);
  }, [loadData, activeOrg?.organizationId]);

  const selectedBalance = balances.find((b) => b.variantRef === variantRef);

  const handlePostAdjustment = async () => {
    if (!warehouseId || !variantRef) {
      setFeedback({ type: 'error', text: 'Vui lòng chọn Kho kiểm kê và Mặt hàng.' });
      return;
    }
    setBusy(true);
    setFeedback(null);
    try {
      const res = await inventoryService.createAdjustment({
        organizationId: activeOrg.organizationId,
        warehouseId,
        variantRef,
        countedQty: Number(countedQty),
        reason,
      });
      const d = res?.data;
      setFeedback({
        type: 'success',
        text: `Đã chốt biên bản ${d?.adjustmentNo || d?.AdjustmentNo || ''} — Tồn thực tế cập nhật thành ${d?.countedQty ?? countedQty} (Chênh lệch: ${d?.diffQty ?? 0}).`,
      });
      loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể chốt kiểm kê.' });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="inventory-form-page">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Biên bản Kiểm kê & Điều chỉnh Tồn kho (Stocktake)</h1>
          <p>Ghi nhận chênh lệch kiểm đếm thực tế và cân bằng trực tiếp <code>inv.InventoryBalances</code> (chặn điều chỉnh nhỏ hơn tồn giữ chỗ).</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadData}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-success" disabled={busy} onClick={handlePostAdjustment}>
            <CheckCircle size={16} /> Chốt & Cân bằng tồn thật
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="card form-section">
        <h3>Nhập kết quả kiểm đếm</h3>
        <div className="input-group-grid">
          <div className="input-field">
            <label>Kho kiểm kê</label>
            <select value={warehouseId} onChange={(e) => setWarehouseId(e.target.value)}>
              {warehouses.map((w) => (
                <option key={w.warehouseId || w.WarehouseId} value={w.warehouseId || w.WarehouseId}>
                  {w.warehouseCode || w.WarehouseCode} — {w.warehouseName || w.WarehouseName}
                </option>
              ))}
            </select>
          </div>
          <div className="input-field">
            <label>Mặt hàng kiểm đếm</label>
            <select
              value={variantRef}
              onChange={(e) => {
                setVariantRef(e.target.value);
                const found = balances.find((b) => b.variantRef === e.target.value);
                if (found) setCountedQty(Number(found.qtyOnHand || 0));
              }}
            >
              {balances.map((b, idx) => (
                <option key={`${b.variantRef}-${idx}`} value={b.variantRef}>
                  {b.skuCode} — {b.productNameSnapshot} (Sổ sách: {b.qtyOnHand})
                </option>
              ))}
            </select>
          </div>
          <div className="input-field">
            <label>Tồn sổ sách hiện tại</label>
            <input readOnly className="readonly-input" value={selectedBalance ? `${selectedBalance.qtyOnHand} (Giữ chỗ: ${selectedBalance.qtyReserved})` : '-'} />
          </div>
          <div className="input-field">
            <label>Số lượng kiểm đếm thực tế</label>
            <input type="number" min="0" value={countedQty} onChange={(e) => setCountedQty(e.target.value)} />
          </div>
          <div className="input-field" style={{ gridColumn: '1 / -1' }}>
            <label>Lý do điều chỉnh</label>
            <input value={reason} onChange={(e) => setReason(e.target.value)} />
          </div>
        </div>
      </div>

      <div className="card table-container" style={{ marginTop: '1.25rem' }}>
        <div className="table-header">
          <h3>Lịch sử Biên bản Kiểm kê đã chốt ({adjustments.totalCount})</h3>
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Số biên bản</th>
              <th>Kho</th>
              <th>Sản phẩm</th>
              <th className="num-cell">Sổ sách</th>
              <th className="num-cell">Thực tế</th>
              <th className="num-cell">Chênh lệch</th>
              <th>Lý do</th>
            </tr>
          </thead>
          <tbody>
            {adjustments.items.length === 0 ? (
              <tr><td colSpan={7} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có biên bản kiểm kê nào.</td></tr>
            ) : (
              adjustments.items.map((a) => {
                const diff = Number(a.diffQty ?? a.DiffQty ?? 0);
                return (
                  <tr key={a.adjustmentId || a.AdjustmentId}>
                    <td><code>{a.adjustmentNo || a.AdjustmentNo}</code></td>
                    <td><code>{a.warehouseCode || a.WarehouseCode}</code></td>
                    <td><strong>{a.productName || a.ProductName}</strong> <span className="text-muted">({a.skuCode || a.SkuCode})</span></td>
                    <td className="num-cell tabular">{a.systemQty ?? a.SystemQty}</td>
                    <td className="num-cell tabular"><strong>{a.countedQty ?? a.CountedQty}</strong></td>
                    <td className="num-cell tabular" style={{ fontWeight: 700, color: diff < 0 ? 'var(--danger)' : diff > 0 ? 'var(--success)' : 'var(--text-muted)' }}>
                      {diff > 0 ? `+${diff}` : diff}
                    </td>
                    <td className="text-muted">{a.reason || a.Reason}</td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
        <Pagination page={page} pageSize={pageSize} totalCount={adjustments.totalCount} onPageChange={setPage} onPageSizeChange={(n) => { setPageSize(n); setPage(1); }} itemLabel="biên bản" />
      </div>
    </div>
  );
}

export default StockAdjustment;
