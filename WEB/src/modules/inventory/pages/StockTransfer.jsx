import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, ArrowRightLeft, CheckCircle, MapPin, RefreshCw } from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import './InventoryForm.css';

function StockTransfer() {
  const { activeOrg } = useTenantAuth();
  const [warehouses, setWarehouses] = useState([]);
  const [balances, setBalances] = useState([]);
  const [transfers, setTransfers] = useState({ items: [], totalCount: 0 });
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);

  const [fromWhId, setFromWhId] = useState('');
  const [toWhId, setToWhId] = useState('');
  const [variantRef, setVariantRef] = useState('');
  const [qty, setQty] = useState(2);
  const [notes, setNotes] = useState('Điều chuyển cân bằng tồn kho nội bộ 2 bước (In-Transit)');
  const [feedback, setFeedback] = useState(null);
  const [busy, setBusy] = useState(false);

  const loadData = useCallback(async () => {
    try {
      const [whsRes, balsRes, trfsRes] = await Promise.allSettled([
        inventoryService.getWarehouses(),
        inventoryService.getBalancesPaged({ page: 1, pageSize: 50 }),
        inventoryService.getTransfers(page, pageSize),
      ]);
      const errs = [];
      if (whsRes.status === 'fulfilled') {
        const whs = Array.isArray(whsRes.value) ? whsRes.value.filter(Boolean) : [];
        setWarehouses(whs);
        if (whs[0] && !fromWhId) setFromWhId(whs[0].warehouseId || whs[0].WarehouseId);
        if (whs[1] && !toWhId) setToWhId(whs[1].warehouseId || whs[1].WarehouseId);
      } else {
        errs.push(whsRes.reason?.message || 'Không tải được danh sách kho');
      }
      if (balsRes.status === 'fulfilled') {
        const items = Array.isArray(balsRes.value?.items) ? balsRes.value.items.filter(Boolean) : [];
        setBalances(items);
        if (items[0] && !variantRef) setVariantRef(items[0].variantRef || items[0].VariantRef);
      } else {
        errs.push(balsRes.reason?.message || 'Không tải được tồn kho');
      }
      if (trfsRes.status === 'fulfilled') {
        setTransfers({ items: Array.isArray(trfsRes.value?.items) ? trfsRes.value.items.filter(Boolean) : [], totalCount: Number(trfsRes.value?.totalCount || 0) });
      } else {
        errs.push(trfsRes.reason?.message || 'Không tải được phiếu điều chuyển');
      }
      if (errs.length > 0) setFeedback({ type: 'error', text: errs.join(' · ') });
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể tải dữ liệu điều chuyển kho.' });
    }
  }, [page, pageSize, fromWhId, toWhId, variantRef]);

  useEffect(() => {
    const t = setTimeout(() => { loadData(); }, 0);
    return () => clearTimeout(t);
  }, [loadData, activeOrg?.organizationId]);

  const handleCreateOut = async () => {
    if (!fromWhId || !toWhId || !variantRef) {
      setFeedback({ type: 'error', text: 'Vui lòng chọn Kho nguồn, Kho đích và Sản phẩm cần điều chuyển.' });
      return;
    }
    setBusy(true);
    setFeedback(null);
    try {
      const res = await inventoryService.createTransferOut({
        organizationId: activeOrg.organizationId,
        fromWarehouseId: fromWhId,
        toWarehouseId: toWhId,
        variantRef,
        qty: Number(qty),
        notes,
      });
      setFeedback({ type: 'success', text: `Đã xuất điều chuyển ${res?.data?.transferNo || ''} (Trạng thái IN_TRANSIT — đang cộng vào QtyInTransit kho đích).` });
      loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể tạo phiếu điều chuyển.' });
    } finally {
      setBusy(false);
    }
  };

  const handleCompleteIn = async (transferId, transferNo) => {
    setBusy(true);
    setFeedback(null);
    try {
      await inventoryService.completeTransferIn(transferId);
      setFeedback({ type: 'success', text: `Đã xác nhận kho đích nhận đủ hàng cho phiếu ${transferNo} (COMPLETED).` });
      loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể xác nhận nhập kho đích.' });
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="inventory-form-page">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Điều chuyển Tồn kho 2 Bước (Out → In-Transit → Complete In)</h1>
          <p>Trừ tồn kho nguồn sang <code>QtyInTransit</code> kho đích và chỉ cộng <code>QtyOnHand</code> khi kho đích xác nhận nhận hàng.</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadData}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-primary" disabled={busy} onClick={handleCreateOut}>
            <ArrowRightLeft size={16} /> Phát lệnh Xuất chuyển (IN_TRANSIT)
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
        <h3>Thông tin lệnh điều chuyển</h3>
        <div className="input-group-grid">
          <div className="input-field">
            <label><MapPin size={14} /> Kho xuất nguồn</label>
            <select value={fromWhId} onChange={(e) => setFromWhId(e.target.value)}>
              <option value="">-- Chọn kho nguồn --</option>
              {warehouses.map((w) => (
                <option key={w.warehouseId || w.WarehouseId} value={w.warehouseId || w.WarehouseId}>
                  {w.warehouseCode || w.WarehouseCode} — {w.warehouseName || w.WarehouseName}
                </option>
              ))}
            </select>
          </div>
          <div className="input-field">
            <label><MapPin size={14} /> Kho tiếp nhận đích</label>
            <select value={toWhId} onChange={(e) => setToWhId(e.target.value)}>
              <option value="">-- Chọn kho đích --</option>
              {warehouses.map((w) => (
                <option key={w.warehouseId || w.WarehouseId} value={w.warehouseId || w.WarehouseId}>
                  {w.warehouseCode || w.WarehouseCode} — {w.warehouseName || w.WarehouseName}
                </option>
              ))}
            </select>
          </div>
          <div className="input-field">
            <label>Mặt hàng (SKU)</label>
            <select value={variantRef} onChange={(e) => setVariantRef(e.target.value)}>
              {balances.map((b, idx) => (
                <option key={`${b.variantRef}-${idx}`} value={b.variantRef}>
                  {b.skuCode} — {b.productNameSnapshot} (Khả dụng: {b.qtyAvailable})
                </option>
              ))}
            </select>
          </div>
          <div className="input-field">
            <label>Số lượng chuyển</label>
            <input type="number" min="1" value={qty} onChange={(e) => setQty(e.target.value)} />
          </div>
          <div className="input-field" style={{ gridColumn: '1 / -1' }}>
            <label>Ghi chú vận chuyển</label>
            <input value={notes} onChange={(e) => setNotes(e.target.value)} />
          </div>
        </div>
      </div>

      <div className="card table-container" style={{ marginTop: '1.25rem' }}>
        <div className="table-header">
          <h3>Lịch sử Phiếu Điều chuyển Kho ({transfers.totalCount})</h3>
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Số phiếu</th>
              <th>Kho xuất → Kho nhận</th>
              <th>Sản phẩm</th>
              <th className="num-cell">Số lượng</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {transfers.items.length === 0 ? (
              <tr><td colSpan={6} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có phiếu điều chuyển nào.</td></tr>
            ) : (
              transfers.items.map((t) => {
                const status = t.transferStatus || t.TransferStatus;
                const tid = t.transferId || t.TransferId;
                const tno = t.transferNo || t.TransferNo;
                return (
                  <tr key={tid}>
                    <td><code>{tno}</code></td>
                    <td><code>{t.fromWarehouseCode || t.FromWarehouseCode}</code> → <code>{t.toWarehouseCode || t.ToWarehouseCode}</code></td>
                    <td><strong>{t.productName || t.ProductName}</strong> <span className="text-muted">({t.skuCode || t.SkuCode})</span></td>
                    <td className="num-cell tabular"><strong>{t.qty ?? t.Qty}</strong></td>
                    <td>
                      <span className={`badge ${status === 'COMPLETED' ? 'badge-success' : 'badge-warning'}`}>{status}</span>
                    </td>
                    <td>
                      {status === 'IN_TRANSIT' ? (
                        <button type="button" className="btn-success btn-sm" disabled={busy} onClick={() => handleCompleteIn(tid, tno)}>
                          Xác nhận Nhận kho đích
                        </button>
                      ) : (
                        <span className="text-muted">Đã hoàn tất</span>
                      )}
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
        <Pagination page={page} pageSize={pageSize} totalCount={transfers.totalCount} onPageChange={setPage} onPageSizeChange={(n) => { setPageSize(n); setPage(1); }} itemLabel="phiếu chuyển" />
      </div>
    </div>
  );
}

export default StockTransfer;
