import { useCallback, useEffect, useState } from 'react';
import { Calculator, CheckCircle2, Layers, PackageMinus, Plus, RefreshCw } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { apiRequest } from '../../../services/apiClient';
import { catalogService } from '../../../services/catalogService';
import { inventoryService } from '../../../services/inventoryService';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function ManufacturingWorkOrdersPage() {
  const { activeOrg } = useTenantAuth();
  const [orders, setOrders] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [products, setProducts] = useState([]);
  const [mrpResults, setMrpResults] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [form, setForm] = useState({ workOrderNo: '', warehouseId: '', finishedVariantId: '', plannedQty: 100 });
  const [actionModal, setActionModal] = useState(null); // { type: 'ISSUE' | 'COMPLETE', order }
  const [issueCost, setIssueCost] = useState('5000000');
  const [completeForm, setCompleteForm] = useState({ goodCompletedQty: 100, scrapQty: 0, overheadLaborCost154: 1000000, scrapReason: '' });

  const loadLookups = useCallback(async () => {
    try {
      const [whList, prodRes] = await Promise.all([
        inventoryService.getWarehouses(),
        catalogService.getProductsPaged({ organizationId: activeOrg?.organizationId, page: 1, pageSize: 100 }),
      ]);
      const safeWh = toSafeArray(whList);
      const safeProd = toSafeArray(prodRes?.items || prodRes?.data?.items || prodRes);
      setWarehouses(safeWh);
      setProducts(safeProd);
      setForm((prev) => ({
        ...prev,
        warehouseId: prev.warehouseId || (safeWh[0]?.warehouseId || safeWh[0]?.WarehouseId || ''),
        finishedVariantId: prev.finishedVariantId || (safeProd[0]?.defaultVariantId || safeProd[0]?.DefaultVariantId || safeProd[0]?.productId || ''),
      }));
    } catch {
      // ignore lookup warning; main table will show error if offline
    }
  }, [activeOrg?.organizationId]);

  const loadOrders = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await apiRequest('/api/manufacturing/work-orders');
      setOrders(toSafeArray(res?.data));
    } catch (err) {
      setError(err?.message || 'Không tải được danh sách Lệnh sản xuất.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadLookups();
    loadOrders();
  }, [loadLookups, loadOrders]);

  const handleRelease = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await apiRequest('/api/manufacturing/work-orders/release', {
        method: 'POST',
        body: { ...form, plannedQty: Number(form.plannedQty) },
      });
      setNotice(`Đã phát hành lệnh sản xuất ${form.workOrderNo}.`);
      setForm((prev) => ({ ...prev, workOrderNo: '' }));
      loadOrders();
    } catch (err) {
      setError(err?.message || 'Không thể phát hành lệnh sản xuất.');
    }
  };

  const handleRunMrp = async () => {
    if (!form.finishedVariantId) {
      setError('Vui lòng chọn thành phẩm / biến thể cần tính MRP.');
      return;
    }
    setError('');
    setNotice('');
    try {
      const res = await apiRequest('/api/manufacturing/mrp/net-requirements', {
        method: 'POST',
        body: [{ componentVariantId: form.finishedVariantId, grossRequiredQty: Number(form.plannedQty || 1), safetyStockQty: 5 }],
      });
      setMrpResults(toSafeArray(res?.data));
      setNotice('Đã hoàn tất tính toán nhu cầu vật tư ròng MRP.');
    } catch (err) {
      setError(err?.message || 'Không thể tính MRP.');
    }
  };

  const handleIssueMaterials = async (e) => {
    e.preventDefault();
    if (!actionModal?.order) return;
    const woId = actionModal.order.WorkOrderId || actionModal.order.workOrderId;
    setError('');
    setNotice('');
    try {
      await apiRequest(`/api/manufacturing/work-orders/${woId}/issue-materials`, {
        method: 'POST',
        body: { materialCost: Number(issueCost) },
      });
      setNotice(`Đã xuất nguyên vật liệu (${fmtVnd(issueCost)}) vào WIP 154 cho lệnh ${actionModal.order.WorkOrderNo || actionModal.order.workOrderNo}.`);
      setActionModal(null);
      loadOrders();
    } catch (err) {
      setError(err?.message || 'Không thể xuất nguyên vật liệu.');
    }
  };

  const handleCompleteOrder = async (e) => {
    e.preventDefault();
    if (!actionModal?.order) return;
    const woId = actionModal.order.WorkOrderId || actionModal.order.workOrderId;
    setError('');
    setNotice('');
    try {
      await apiRequest(`/api/manufacturing/work-orders/${woId}/complete`, {
        method: 'POST',
        body: {
          goodCompletedQty: Number(completeForm.goodCompletedQty),
          scrapQty: Number(completeForm.scrapQty || 0),
          overheadLaborCost154: Number(completeForm.overheadLaborCost154 || 0),
          scrapReason: completeForm.scrapReason || null,
        },
      });
      setNotice(`Đã nghiệm thu thành phẩm (TK 155) & đồng bộ tồn kho/GL cho lệnh ${actionModal.order.WorkOrderNo || actionModal.order.workOrderNo}.`);
      setActionModal(null);
      loadOrders();
    } catch (err) {
      setError(err?.message || 'Không thể hoàn tất lệnh sản xuất.');
    }
  };

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Layers size={22} /> Lệnh Sản xuất (Work Orders), MRP &amp; Giá thành WIP 154
          </h1>
          <p className="text-muted">Phát hành lệnh sản xuất từ kho/sản phẩm thực, tính MRP ròng, xuất NVL vào TK 154 và nghiệm thu thành phẩm TK 155.</p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem' }}>
          <button type="button" className="btn-outline" onClick={handleRunMrp} disabled={loading}>
            <Calculator size={15} /> Tính MRP ròng
          </button>
          <button type="button" className="btn-outline" onClick={loadOrders} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      <form className="card" onSubmit={handleRelease} style={{ padding: '1rem', marginBottom: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: '0.6rem', alignItems: 'end' }}>
        <div className="input-field">
          <label>Mã Lệnh SX *</label>
          <input required value={form.workOrderNo} onChange={(e) => setForm({ ...form, workOrderNo: e.target.value })} placeholder="WO-2026-001" />
        </div>
        <div className="input-field">
          <label>Kho sản xuất *</label>
          <select required value={form.warehouseId} onChange={(e) => setForm({ ...form, warehouseId: e.target.value })}>
            <option value="">-- Chọn kho --</option>
            {warehouses.map((w) => {
              const id = w.warehouseId || w.WarehouseId;
              const code = w.warehouseCode || w.WarehouseCode;
              const name = w.warehouseName || w.WarehouseName || code;
              return <option key={id} value={id}>{code} — {name}</option>;
            })}
          </select>
        </div>
        <div className="input-field">
          <label>Thành phẩm (SKU) *</label>
          <select required value={form.finishedVariantId} onChange={(e) => setForm({ ...form, finishedVariantId: e.target.value })}>
            <option value="">-- Chọn sản phẩm --</option>
            {products.map((p) => {
              const vid = p.defaultVariantId || p.DefaultVariantId || p.productId;
              const sku = p.sku || p.productCode || '';
              const name = p.productName || p.name || sku;
              return <option key={vid} value={vid}>{sku ? `${sku} — ` : ''}{name}</option>;
            })}
          </select>
        </div>
        <div className="input-field">
          <label>SL Kế hoạch *</label>
          <input type="number" min="1" required value={form.plannedQty} onChange={(e) => setForm({ ...form, plannedQty: e.target.value })} />
        </div>
        <button type="submit" className="btn-primary"><Plus size={15} /> Phát hành lệnh SX</button>
      </form>

      {mrpResults.length > 0 && (
        <div className="card" style={{ padding: '1rem', marginBottom: '1rem', overflowX: 'auto' }}>
          <h3 style={{ marginTop: 0 }}>Kết quả Nhu cầu Vật tư Ròng (MRP Net Requirements)</h3>
          <table className="data-table">
            <thead>
              <tr>
                <th>Biến thể (VariantId)</th>
                <th className="num-cell">Nhu cầu gộp</th>
                <th className="num-cell">Tồn khả dụng</th>
                <th className="num-cell">Tồn an toàn</th>
                <th className="num-cell">Đề xuất mua thêm</th>
              </tr>
            </thead>
            <tbody>
              {mrpResults.map((r, i) => (
                <tr key={r.ComponentVariantId || i}>
                  <td><code>{r.ComponentVariantId || r.componentVariantId}</code></td>
                  <td className="num-cell">{Number(r.GrossRequiredQty ?? r.grossRequiredQty ?? 0)}</td>
                  <td className="num-cell">{Number(r.AvailableOnHand ?? r.availableOnHand ?? 0)}</td>
                  <td className="num-cell">{Number(r.SafetyStockQty ?? r.safetyStockQty ?? 0)}</td>
                  <td className="num-cell"><strong>{Number(r.NetPurchaseSuggestionQty ?? r.netPurchaseSuggestionQty ?? 0)}</strong></td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {actionModal && (
        <div className="card" style={{ padding: '1rem', marginBottom: '1rem', border: '1px solid var(--primary)' }}>
          {actionModal.type === 'ISSUE' ? (
            <form onSubmit={handleIssueMaterials} style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', alignItems: 'end' }}>
              <div className="input-field" style={{ flex: 1, minWidth: 220 }}>
                <label>Xuất NVL vào WIP 154 cho {actionModal.order.WorkOrderNo || actionModal.order.workOrderNo} (VNĐ) *</label>
                <input type="number" min="1" required value={issueCost} onChange={(e) => setIssueCost(e.target.value)} />
              </div>
              <button type="submit" className="btn-primary"><PackageMinus size={15} /> Xác nhận xuất NVL</button>
              <button type="button" className="btn-outline" onClick={() => setActionModal(null)}>Đóng</button>
            </form>
          ) : (
            <form onSubmit={handleCompleteOrder} style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: '0.6rem', alignItems: 'end' }}>
              <div className="input-field"><label>SL Đạt chuẩn *</label><input type="number" min="1" required value={completeForm.goodCompletedQty} onChange={(e) => setCompleteForm({ ...completeForm, goodCompletedQty: e.target.value })} /></div>
              <div className="input-field"><label>SL Phế phẩm</label><input type="number" min="0" value={completeForm.scrapQty} onChange={(e) => setCompleteForm({ ...completeForm, scrapQty: e.target.value })} /></div>
              <div className="input-field"><label>Chi phí NC/SXC (154)</label><input type="number" min="0" value={completeForm.overheadLaborCost154} onChange={(e) => setCompleteForm({ ...completeForm, overheadLaborCost154: e.target.value })} /></div>
              <div className="input-field"><label>Lý do phế phẩm</label><input value={completeForm.scrapReason} onChange={(e) => setCompleteForm({ ...completeForm, scrapReason: e.target.value })} placeholder="Tùy chọn" /></div>
              <div style={{ display: 'flex', gap: '0.4rem' }}>
                <button type="submit" className="btn-primary"><CheckCircle2 size={15} /> Hoàn tất TP 155</button>
                <button type="button" className="btn-outline" onClick={() => setActionModal(null)}>Đóng</button>
              </div>
            </form>
          )}
        </div>
      )}

      <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
        <table className="data-table">
          <thead>
            <tr>
              <th>Mã Lệnh SX</th>
              <th className="num-cell">SL Kế hoạch</th>
              <th className="num-cell">Đạt chuẩn</th>
              <th className="num-cell">Phế phẩm</th>
              <th className="num-cell">Chi phí WIP 154</th>
              <th className="num-cell">Đơn giá TP 155</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {orders.length === 0 ? (
              <tr><td colSpan={8} className="text-muted">Chưa có lệnh sản xuất nào.</td></tr>
            ) : orders.map((o) => {
              const status = o.Status || o.status;
              const isOpen = status === 'RELEASED' || status === 'IN_PROGRESS';
              return (
                <tr key={o.WorkOrderId || o.workOrderId}>
                  <td><code>{o.WorkOrderNo || o.workOrderNo}</code></td>
                  <td className="num-cell">{Number(o.PlannedQty ?? o.plannedQty)}</td>
                  <td className="num-cell">{Number(o.CompletedGoodQty ?? o.completedGoodQty)}</td>
                  <td className="num-cell">{Number(o.ScrapQty ?? o.scrapQty)}</td>
                  <td className="num-cell">{fmtVnd(Number(o.MaterialCost154 ?? o.materialCost154 ?? 0) + Number(o.OverheadLaborCost154 ?? o.overheadLaborCost154 ?? 0))}</td>
                  <td className="num-cell"><strong>{fmtVnd(o.FinishedUnitCost155 ?? o.finishedUnitCost155)}</strong></td>
                  <td><span className="badge badge-info">{status}</span></td>
                  <td>
                    {isOpen && (
                      <div style={{ display: 'flex', gap: '0.35rem' }}>
                        <button type="button" className="btn-outline btn-sm" onClick={() => setActionModal({ type: 'ISSUE', order: o })}>Xuất NVL</button>
                        <button type="button" className="btn-primary btn-sm" onClick={() => {
                          setCompleteForm({ goodCompletedQty: Number(o.PlannedQty ?? o.plannedQty ?? 1), scrapQty: 0, overheadLaborCost154: 0, scrapReason: '' });
                          setActionModal({ type: 'COMPLETE', order: o });
                        }}>Hoàn tất</button>
                      </div>
                    )}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default ManufacturingWorkOrdersPage;
