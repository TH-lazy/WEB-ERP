import { useCallback, useEffect, useState } from 'react';
import { Layers, Plus, RefreshCw } from 'lucide-react';
import { apiRequest } from '../../../services/apiClient';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function ManufacturingWorkOrdersPage() {
  const [orders, setOrders] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [form, setForm] = useState({ workOrderNo: '', warehouseId: '', finishedVariantId: '', plannedQty: 100 });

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
    loadOrders();
  }, [loadOrders]);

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

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Layers size={22} /> Lệnh Sản xuất (Work Orders), MRP &amp; Giá thành WIP 154
          </h1>
          <p className="text-muted">Phát hành lệnh sản xuất, xuất NVL vào TK 154, ghi nhận phế phẩm và nhập kho thành phẩm TK 155.</p>
        </div>
        <button type="button" className="btn-outline" onClick={loadOrders} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      <form className="card" onSubmit={handleRelease} style={{ padding: '1rem', marginBottom: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '0.6rem', alignItems: 'end' }}>
        <div className="input-field"><label>Mã Lệnh SX *</label><input required value={form.workOrderNo} onChange={(e) => setForm({ ...form, workOrderNo: e.target.value })} placeholder="WO-2026-001" /></div>
        <div className="input-field"><label>WarehouseId *</label><input required value={form.warehouseId} onChange={(e) => setForm({ ...form, warehouseId: e.target.value })} placeholder="UUID Kho sản xuất" /></div>
        <div className="input-field"><label>FinishedVariantId *</label><input required value={form.finishedVariantId} onChange={(e) => setForm({ ...form, finishedVariantId: e.target.value })} placeholder="UUID Thành phẩm" /></div>
        <div className="input-field"><label>SL Kế hoạch *</label><input type="number" min="1" required value={form.plannedQty} onChange={(e) => setForm({ ...form, plannedQty: e.target.value })} /></div>
        <button type="submit" className="btn-primary"><Plus size={15} /> Phát hành lệnh SX</button>
      </form>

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
            </tr>
          </thead>
          <tbody>
            {orders.length === 0 ? (
              <tr><td colSpan={7} className="text-muted">Chưa có lệnh sản xuất nào.</td></tr>
            ) : orders.map((o) => (
              <tr key={o.WorkOrderId || o.workOrderId}>
                <td><code>{o.WorkOrderNo || o.workOrderNo}</code></td>
                <td className="num-cell">{Number(o.PlannedQty ?? o.plannedQty)}</td>
                <td className="num-cell">{Number(o.CompletedGoodQty ?? o.completedGoodQty)}</td>
                <td className="num-cell">{Number(o.ScrapQty ?? o.scrapQty)}</td>
                <td className="num-cell">{fmtVnd(Number(o.MaterialCost154 ?? o.materialCost154 ?? 0) + Number(o.OverheadLaborCost154 ?? o.overheadLaborCost154 ?? 0))}</td>
                <td className="num-cell"><strong>{fmtVnd(o.FinishedUnitCost155 ?? o.finishedUnitCost155)}</strong></td>
                <td><span className="badge badge-info">{o.Status || o.status}</span></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default ManufacturingWorkOrdersPage;
