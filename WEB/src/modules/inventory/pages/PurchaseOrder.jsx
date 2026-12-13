import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, Calendar, CheckCircle, Plus, RefreshCw, Send, Trash2, Truck } from 'lucide-react';
import { purchaseService } from '../../../services/purchaseService';
import { inventoryService } from '../../../services/inventoryService';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import { formatVnd } from '../../../data/multiIndustrySeed';
import './InventoryForm.css';

function PurchaseOrder() {
  const { activeOrg } = useTenantAuth();
  const [suppliers, setSuppliers] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [poList, setPoList] = useState({ items: [], totalCount: 0 });
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [live, setLive] = useState(false);

  const [supplierId, setSupplierId] = useState('');
  const [warehouseRef, setWarehouseRef] = useState('');
  const [expectedDate, setExpectedDate] = useState(new Date(Date.now() + 3 * 86400000).toISOString().slice(0, 10));
  const [notes, setNotes] = useState('Giao hàng trong giờ hành chính, kèm hóa đơn GTGT để đối soát 3 chiều PO ↔ GRN.');
  const [feedback, setFeedback] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const [catalogProducts, setCatalogProducts] = useState([]);
  const [prodSearch, setProdSearch] = useState('');
  const [items, setItems] = useState([]);

  const loadData = useCallback(async () => {
    try {
      const [supList, whList, pos, prodPaged] = await Promise.all([
        purchaseService.getSuppliers(),
        inventoryService.getWarehouses(),
        purchaseService.getPurchaseOrders({ page, pageSize }),
        catalogService.getProductsPaged({ page: 1, pageSize: 80 }).catch(() => ({ items: [] })),
      ]);
      setSuppliers(Array.isArray(supList) ? supList : []);
      setWarehouses(Array.isArray(whList) ? whList : []);
      setPoList({ items: pos?.items || [], totalCount: Number(pos?.totalCount || 0) });
      const prods = Array.isArray(prodPaged?.items) ? prodPaged.items : [];
      setCatalogProducts(prods);
      if (supList?.[0] && !supplierId) setSupplierId(supList[0].supplierId || supList[0].SupplierId);
      if (whList?.[0] && !warehouseRef) setWarehouseRef(whList[0].warehouseCode || whList[0].WarehouseCode);
      setLive(true);
    } catch {
      setLive(false);
    }
  }, [page, pageSize, supplierId, warehouseRef]);

  useEffect(() => {
    const t = setTimeout(() => { loadData(); }, 0);
    return () => clearTimeout(t);
  }, [loadData, activeOrg.organizationId]);

  const updateItem = (id, field, val) => {
    setItems((prev) => prev.map((x) => (x.id === id ? { ...x, [field]: field === 'orderedQty' || field === 'unitCost' ? Number(val) || 0 : val } : x)));
  };

  const addLineFromProduct = (p) => {
    const pid = p.productId || p.ProductId;
    const vid = p.defaultVariantId || p.DefaultVariantId || pid;
    const sku = p.sku || p.SKU || p.productCode || p.ProductCode;
    const baseUnit = p.baseUnitCode || p.BaseUnitCode || 'PCS';
    const estCost = Math.round(Number(p.minPrice ?? p.MinPrice ?? 10000) * 0.7);
    const rowId = Date.now() + Math.random();
    setItems((prev) => [
      ...prev,
      {
        id: rowId,
        productRef: pid,
        variantRef: vid,
        skuCode: sku,
        productName: p.productName || p.ProductName || sku,
        unitCodeSnapshot: baseUnit,
        allowedUnits: [{ unitCode: baseUnit, factorToBase: 1 }],
        orderedQty: 10,
        unitCost: estCost,
      },
    ]);
    if (pid) {
      catalogService.getAllowedUnits(pid, { organizationId: activeOrg.organizationId }).then((uInfo) => {
        const list = Array.isArray(uInfo?.allowedUnits) ? uInfo.allowedUnits : [];
        if (list.length === 0) return;
        setItems((prev) => prev.map((x) => (x.id === rowId ? { ...x, allowedUnits: list } : x)));
      }).catch(() => {});
    }
  };

  const addLine = () => {
    if (catalogProducts.length > 0) {
      addLineFromProduct(catalogProducts[0]);
    }
  };

  const handleSubmitPo = async () => {
    if (!supplierId) {
      setFeedback({ type: 'error', text: 'Vui lòng chọn Nhà cung cấp trước khi phát hành PO.' });
      return;
    }
    setSubmitting(true);
    setFeedback(null);
    try {
      const res = await purchaseService.createPurchaseOrder({
        organizationId: activeOrg.organizationId,
        warehouseRef: warehouseRef || activeOrg.showrooms?.[0]?.code || 'WH-MOBILE',
        supplierId,
        expectedDate,
        remarks: notes,
        lines: items.map(({ productRef, variantRef, skuCode, unitCodeSnapshot, orderedQty, unitCost }) => ({
          productRef,
          variantRef,
          skuCode,
          unitCodeSnapshot,
          orderedQty,
          unitCost,
        })),
      });
      const createdPoNo = res?.data?.poNo || res?.data?.PoNo || 'PO mới';
      setFeedback({ type: 'success', text: `Đã phát hành đơn mua hàng ${createdPoNo} xuống Shop_PurchaseDb (khép kín đối soát GRN).` });
      loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể phát hành PO.' });
    } finally {
      setSubmitting(false);
    }
  };

  const subtotal = items.reduce((s, x) => s + x.orderedQty * x.unitCost, 0);

  return (
    <div className="inventory-form-page">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Đơn Mua hàng Nhà cung cấp (Purchase Order — PO)</h1>
          <p>
            Lập PO kết nối trực tiếp <code>PurchaseService</code> · Tự động cập nhật <code>ReceivedQty</code> và chặn Over-Receiving khi nhập kho (GRN).
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${live ? 'badge-success' : 'badge-warning'}`}>
            {live ? 'Live PurchaseService' : 'Chưa kết nối API'}
          </span>
          <button type="button" className="btn-outline" onClick={loadData}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-primary" disabled={submitting} onClick={handleSubmitPo}>
            <Send size={16} /> {submitting ? 'Đang gửi PO...' : 'Phát hành PO thật'}
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="form-grid">
        <div className="card form-section">
          <h3>Thông tin đối tác & kho nhận</h3>
          <div className="input-group-grid">
            <div className="input-field">
              <label>Nhà cung cấp</label>
              <div className="with-icon">
                <Truck size={15} />
                <select value={supplierId} onChange={(e) => setSupplierId(e.target.value)}>
                  <option value="">-- Chọn nhà cung cấp --</option>
                  {suppliers.map((s) => (
                    <option key={s.supplierId || s.SupplierId} value={s.supplierId || s.SupplierId}>
                      {s.supplierCode || s.SupplierCode} — {s.supplierName || s.SupplierName}
                    </option>
                  ))}
                </select>
              </div>
            </div>
            <div className="input-field">
              <label>Kho nhận hàng</label>
              <select value={warehouseRef} onChange={(e) => setWarehouseRef(e.target.value)}>
                {warehouses.length > 0 ? (
                  warehouses.map((w) => (
                    <option key={w.warehouseId || w.WarehouseId} value={w.warehouseCode || w.WarehouseCode}>
                      {w.warehouseCode || w.WarehouseCode} — {w.warehouseName || w.WarehouseName}
                    </option>
                  ))
                ) : (
                  <option value={activeOrg.showrooms?.[0]?.code || 'WH-MOBILE'}>{activeOrg.showrooms?.[0]?.code || 'WH-MOBILE'}</option>
                )}
              </select>
            </div>
            <div className="input-field">
              <label>Ngày giao dự kiến</label>
              <div className="with-icon">
                <Calendar size={15} />
                <input type="date" value={expectedDate} onChange={(e) => setExpectedDate(e.target.value)} />
              </div>
            </div>
            <div className="input-field">
              <label>Ghi chú đơn đặt</label>
              <input value={notes} onChange={(e) => setNotes(e.target.value)} />
            </div>
          </div>
        </div>
      </div>

      <div className="card table-section">
        <div className="table-header">
          <h3>Chi tiết mặt hàng đặt mua ({items.length}) — Tổng ước tính: <strong>{formatVnd(subtotal)}</strong></h3>
          <button type="button" className="btn-secondary btn-sm" onClick={addLine}><Plus size={14} /> Thêm dòng</button>
        </div>
        <div style={{ padding: '0 1rem 0.75rem', display: 'flex', flexWrap: 'wrap', gap: 6, alignItems: 'center' }}>
          <input
            type="text"
            className="table-input"
            style={{ maxWidth: 260 }}
            value={prodSearch}
            onChange={(e) => setProdSearch(e.target.value)}
            placeholder="Tìm sản phẩm trong danh mục để đặt..."
          />
          {catalogProducts
            .filter((p) => {
              const kw = prodSearch.trim().toLowerCase();
              if (!kw) return true;
              return `${p.productName || ''} ${p.sku || ''} ${p.productCode || ''}`.toLowerCase().includes(kw);
            })
            .slice(0, 6)
            .map((p) => (
              <button key={p.productId || p.ProductId} type="button" className="btn-outline btn-sm" onClick={() => addLineFromProduct(p)}>
                <Plus size={12} /> {(p.productName || p.ProductName || '').slice(0, 28)}
              </button>
            ))}
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th>SKU</th>
              <th>ĐVT</th>
              <th className="num-cell">SL đặt</th>
              <th className="num-cell">Đơn giá nhập (₫)</th>
              <th className="num-cell">Thành tiền</th>
              <th width="50"></th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1.25rem' }} className="text-muted">Chọn sản phẩm phía trên để thêm vào Đơn mua hàng.</td></tr>
            ) : items.map((it) => (
              <tr key={it.id}>
                <td>
                  <strong>{it.productName || it.skuCode}</strong>
                  <div className="text-muted" style={{ fontSize: '0.75rem' }}><code>{it.skuCode}</code></div>
                </td>
                <td>
                  <select className="table-input" style={{ width: 92 }} value={it.unitCodeSnapshot} onChange={(e) => updateItem(it.id, 'unitCodeSnapshot', e.target.value)}>
                    {(it.allowedUnits || [{ unitCode: it.unitCodeSnapshot }]).map((u) => (
                      <option key={u.unitCode} value={u.unitCode}>{u.unitCode}</option>
                    ))}
                  </select>
                </td>
                <td className="num-cell"><input className="table-input" type="number" min="1" style={{ width: 90 }} value={it.orderedQty} onChange={(e) => updateItem(it.id, 'orderedQty', e.target.value)} /></td>
                <td className="num-cell"><input className="table-input" type="number" min="0" style={{ width: 140 }} value={it.unitCost} onChange={(e) => updateItem(it.id, 'unitCost', e.target.value)} /></td>
                <td className="num-cell tabular"><strong>{formatVnd(it.orderedQty * it.unitCost)}</strong></td>
                <td>
                  <button type="button" className="btn-icon-sm" onClick={() => setItems((p) => p.filter((x) => x.id !== it.id))}>
                    <Trash2 size={14} />
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="card table-container" style={{ marginTop: '1.25rem' }}>
        <div className="table-header">
          <h3>Danh sách Đơn Mua hàng đã phát hành ({poList.totalCount})</h3>
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Số PO</th>
              <th>Nhà cung cấp</th>
              <th>Kho nhận</th>
              <th>Trạng thái đối soát</th>
              <th className="num-cell">Tổng giá trị</th>
              <th>Ngày dự kiến</th>
            </tr>
          </thead>
          <tbody>
            {poList.items.length === 0 ? (
              <tr><td colSpan={6} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có đơn mua hàng nào trong hệ thống.</td></tr>
            ) : (
              poList.items.map((po) => {
                const st = po.poStatus || po.PoStatus;
                return (
                  <tr key={po.purchaseOrderId || po.PurchaseOrderId}>
                    <td><code>{po.poNo || po.PoNo}</code></td>
                    <td><strong>{po.supplierName || po.SupplierName}</strong></td>
                    <td><code>{po.warehouseRef || po.WarehouseRef}</code></td>
                    <td>
                      <span className={`badge ${st === 'RECEIVED' ? 'badge-success' : st === 'PARTIALLY_RECEIVED' ? 'badge-info' : 'badge-warning'}`}>
                        {st}
                      </span>
                    </td>
                    <td className="num-cell tabular"><strong>{formatVnd(po.totalAmount ?? po.TotalAmount ?? 0)}</strong></td>
                    <td className="text-muted">{String(po.expectedDate || po.ExpectedDate || '').slice(0, 10) || '-'}</td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
        <Pagination page={page} pageSize={pageSize} totalCount={poList.totalCount} onPageChange={setPage} onPageSizeChange={(n) => { setPageSize(n); setPage(1); }} itemLabel="đơn PO" />
      </div>
    </div>
  );
}

export default PurchaseOrder;
