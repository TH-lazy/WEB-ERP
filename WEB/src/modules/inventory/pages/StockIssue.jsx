import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, ArrowUpCircle, Calendar, CheckCircle, Lock, Plus, RefreshCw, Save, Trash2, User } from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import './InventoryForm.css';

function StockIssue() {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const [warehouses, setWarehouses] = useState([]);
  const [warehouseRef, setWarehouseRef] = useState('');
  const [availableBalances, setAvailableBalances] = useState([]);
  const [selectedBalanceIdx, setSelectedBalanceIdx] = useState('0');
  const [refNo, setRefNo] = useState(() => `SO-${new Date().toISOString().slice(0, 10).replace(/-/g, '')}-001`);
  const [customer, setCustomer] = useState('Khách lẻ tại quầy');
  const [submitting, setSubmitting] = useState(false);
  const [loading, setLoading] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [items, setItems] = useState([]);

  const loadStoreInventory = useCallback(async () => {
    setLoading(true);
    try {
      const [whList, paged] = await Promise.all([
        inventoryService.getWarehouses().catch(() => []),
        inventoryService.getBalancesPaged({ page: 1, pageSize: 50 }).catch(() => ({ items: [] })),
      ]);
      const normWh = (Array.isArray(whList) ? whList : []).map((w) => ({
        warehouseCode: w.warehouseCode || w.WarehouseCode,
        warehouseName: w.warehouseName || w.WarehouseName,
      }));
      setWarehouses(normWh);
      if (normWh.length > 0) {
        setWarehouseRef((prev) => (normWh.some((w) => w.warehouseCode === prev) ? prev : normWh[0].warehouseCode));
      }
      const balList = Array.isArray(paged?.items) ? paged.items : [];
      setAvailableBalances(balList);
      setItems((prev) => {
        if (prev.length > 0 || balList.length === 0) return prev;
        const b = balList[0];
        return [
          {
            id: Date.now(),
            variantRef: b.variantRef || b.VariantRef,
            name: b.variantNameSnapshot || b.productNameSnapshot || b.skuCode,
            sku: b.skuCode || '-',
            qty: 1,
            unit: b.stockUnitCodeSnapshot || 'PCS',
            available: Number(b.qtyAvailable ?? 0),
          },
        ];
      });
    } catch (err) {
      setFeedback({ type: 'error', text: `Không thể tải tồn kho của ${activeOrg?.organizationCode}: ${err.message}` });
    } finally {
      setLoading(false);
    }
  }, [activeOrg?.organizationCode]);

  useEffect(() => {
    setItems([]);
    loadStoreInventory();
  }, [loadStoreInventory, activeOrgId]);

  const updateQty = (id, value) => {
    setItems((prev) => prev.map((it) => (it.id === id ? { ...it, qty: Number(value) || 0 } : it)));
  };

  const addItemFromBalance = () => {
    const idx = Number(selectedBalanceIdx);
    const b = availableBalances[idx];
    if (!b) return;
    const varRef = b.variantRef || b.VariantRef;
    setItems((prev) => {
      if (prev.some((x) => x.variantRef === varRef)) {
        return prev.map((x) => (x.variantRef === varRef ? { ...x, qty: x.qty + 1 } : x));
      }
      return [
        ...prev,
        {
          id: Date.now() + Math.random(),
          variantRef: varRef,
          name: b.variantNameSnapshot || b.productNameSnapshot || b.skuCode,
          sku: b.skuCode || '-',
          qty: 1,
          unit: b.stockUnitCodeSnapshot || 'PCS',
          available: Number(b.qtyAvailable ?? 0),
        },
      ];
    });
  };

  const removeItem = (id) => {
    setItems((prev) => prev.filter((it) => it.id !== id));
  };

  const executeInventoryAction = async (mode) => {
    if (items.length === 0 || !warehouseRef) return;
    setSubmitting(true);
    setFeedback(null);
    try {
      for (let i = 0; i < items.length; i += 1) {
        const item = items[i];
        if (mode === 'reserve') {
          await inventoryService.reserveStock({
            warehouseRef,
            variantRef: item.variantRef,
            qty: item.qty,
            referenceType: 'SO',
            referenceNo: refNo,
            reason: `Giữ chỗ cho ${customer}`,
          });
        } else {
          await inventoryService.issueStock({
            warehouseRef,
            variantRef: item.variantRef,
            qty: item.qty,
            referenceType: 'SO',
            referenceNo: refNo,
            reason: `Xuất kho cho ${customer}`,
          });
        }
      }
      setFeedback({
        type: 'success',
        text: mode === 'reserve'
          ? `Đã giữ chỗ (Reserve) thành công ${items.length} dòng hàng tại kho ${warehouseRef}.`
          : `Đã xuất kho thực tế (Issue) thành công ${items.length} dòng hàng từ kho ${warehouseRef}.`,
      });
      await loadStoreInventory();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Thao tác xuất/giữ chỗ kho thất bại.' });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="inventory-form-page">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Phiếu Xuất Kho & Giữ Chỗ Tồn — {activeOrg?.organizationName}</h1>
          <p>Dữ liệu tồn kho cô lập tuyệt đối cho cửa hàng <strong>{activeOrg?.organizationCode}</strong>.</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadStoreInventory} disabled={loading}>
            <RefreshCw size={16} /> Làm mới tồn
          </button>
          <button type="button" className="btn-outline" disabled={submitting || items.length === 0} onClick={() => executeInventoryAction('reserve')}>
            <Lock size={16} /> Giữ chỗ (Reserve)
          </button>
          <button type="button" className="btn-primary" disabled={submitting || items.length === 0} onClick={() => executeInventoryAction('issue')}>
            <ArrowUpCircle size={16} /> Xuất kho ngay (Issue)
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={18} /> : <AlertCircle size={18} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="card form-section-card">
        <div className="form-grid-3">
          <div className="form-field">
            <label>Kho xuất hàng ({activeOrg?.organizationCode})</label>
            <select value={warehouseRef} onChange={(e) => setWarehouseRef(e.target.value)}>
              {warehouses.map((w) => (
                <option key={w.warehouseCode} value={w.warehouseCode}>
                  {w.warehouseCode} — {w.warehouseName}
                </option>
              ))}
            </select>
          </div>
          <div className="form-field">
            <label><Calendar size={14} /> Số chứng từ tham chiếu</label>
            <input value={refNo} onChange={(e) => setRefNo(e.target.value)} />
          </div>
          <div className="form-field">
            <label><User size={14} /> Đối tượng nhận hàng</label>
            <input value={customer} onChange={(e) => setCustomer(e.target.value)} />
          </div>
        </div>
      </div>

      <div className="card form-section-card">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10, marginBottom: 12, flexWrap: 'wrap' }}>
          <h3 style={{ margin: 0 }}>Danh sách hàng xuất từ kho {warehouseRef || '—'}</h3>
          <div style={{ display: 'flex', gap: 8, flex: '1 1 320px', justifyContent: 'flex-end' }}>
            <select
              value={selectedBalanceIdx}
              onChange={(e) => setSelectedBalanceIdx(e.target.value)}
              style={{ maxWidth: 360, flex: 1 }}
            >
              {availableBalances.length === 0 ? (
                <option value="0">— Kho chưa có tồn khả dụng —</option>
              ) : (
                availableBalances.map((b, i) => (
                  <option key={`${b.variantRef}-${i}`} value={i}>
                    {b.skuCode} · {b.variantNameSnapshot || b.productNameSnapshot} (Khả dụng: {b.qtyAvailable})
                  </option>
                ))
              )}
            </select>
            <button type="button" className="btn-secondary" onClick={addItemFromBalance} disabled={availableBalances.length === 0}>
              <Plus size={15} /> Thêm dòng
            </button>
          </div>
        </div>

        <table className="data-table">
          <thead>
            <tr>
              <th>SKU</th>
              <th>Sản phẩm thuộc {activeOrg?.organizationCode}</th>
              <th style={{ textAlign: 'right' }}>Tồn khả dụng</th>
              <th style={{ width: 120 }}>Số lượng xuất</th>
              <th>ĐVT</th>
              <th style={{ width: 60 }}>Xóa</th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr>
                <td colSpan={6} style={{ textAlign: 'center', padding: 24 }}>
                  Chưa chọn dòng hàng xuất. Chọn từ danh sách tồn kho của cửa hàng ở phía trên.
                </td>
              </tr>
            ) : (
              items.map((item) => (
                <tr key={item.id}>
                  <td><code>{item.sku}</code></td>
                  <td style={{ fontWeight: 600 }}>{item.name}</td>
                  <td style={{ textAlign: 'right' }}>{item.available}</td>
                  <td>
                    <input type="number" min="1" max={Math.max(1, item.available)} value={item.qty} onChange={(e) => updateQty(item.id, e.target.value)} />
                  </td>
                  <td>{item.unit}</td>
                  <td>
                    <button type="button" className="btn-icon danger" onClick={() => removeItem(item.id)}>
                      <Trash2 size={15} />
                    </button>
                  </td>
                </tr>
              ))
            )}
          </tbody>
        </table>

        <div style={{ display: 'flex', justifyContent: 'flex-end', marginTop: 14 }}>
          <button type="button" className="btn-primary" disabled={submitting || items.length === 0} onClick={() => executeInventoryAction('issue')}>
            <Save size={15} /> Xác nhận xuất kho
          </button>
        </div>
      </div>
    </div>
  );
}

export default StockIssue;
