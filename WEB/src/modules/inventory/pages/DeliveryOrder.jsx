import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, CheckCircle, Cpu, Printer, RefreshCw, Truck } from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import './InventoryForm.css';

function DeliveryOrder() {
  const { activeOrg } = useTenantAuth();
  const [deliveries, setDeliveries] = useState({ items: [], totalCount: 0 });
  const [serials, setSerials] = useState({ items: [], totalCount: 0 });
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [serialNo, setSerialNo] = useState('');
  const [orderNo, setOrderNo] = useState('');
  const [customerName, setCustomerName] = useState('');
  const [feedback, setFeedback] = useState(null);

  const loadData = useCallback(async () => {
    try {
      const [delivRes, serRes] = await Promise.allSettled([
        orderService.getDeliveries(page, pageSize),
        inventoryService.getSerials('', '', 1, 20),
      ]);
      const errs = [];
      if (delivRes.status === 'fulfilled') {
        setDeliveries({ items: Array.isArray(delivRes.value?.items) ? delivRes.value.items.filter(Boolean) : [], totalCount: Number(delivRes.value?.totalCount || 0) });
      } else {
        errs.push(delivRes.reason?.message || 'Không tải được phiếu giao hàng');
      }
      if (serRes.status === 'fulfilled') {
        setSerials({ items: Array.isArray(serRes.value?.items) ? serRes.value.items.filter(Boolean) : [], totalCount: Number(serRes.value?.totalCount || 0) });
      } else {
        errs.push(serRes.reason?.message || 'Không tải được danh sách IMEI/Serial');
      }
      if (errs.length > 0) setFeedback({ type: 'error', text: errs.join(' · ') });
    } catch (err) {
      setFeedback({ type: 'error', text: err?.message || 'Không thể tải dữ liệu giao hàng & serial.' });
    }
  }, [page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => { loadData(); }, 0);
    return () => clearTimeout(t);
  }, [loadData, activeOrg?.organizationId]);

  const handleAssignSerial = async (e) => {
    e.preventDefault();
    setFeedback(null);
    try {
      const res = await inventoryService.assignSerial({ serialNo, orderNo, customerName });
      const d = res?.data;
      setFeedback({
        type: 'success',
        text: `Đã gán IMEI/Serial ${d?.serialNo || serialNo} cho đơn ${orderNo} & kích hoạt bảo hành đến ${String(d?.warrantyExpiryUtc || d?.WarrantyExpiryUtc || '').slice(0, 10)}.`,
      });
      setSerialNo('');
      loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể gán IMEI/Serial.' });
    }
  };

  return (
    <div className="inventory-form-page">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Lệnh Giao hàng (DO) & Gán IMEI / Serial Bảo hành</h1>
          <p>Dữ liệu vận đơn trực tiếp từ <code>ord.Shipments</code> kèm gán mã IMEI/Serial kích hoạt bảo hành điện tử (V4.4).</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadData}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-secondary" onClick={() => window.print()}><Printer size={15} /> In vận đơn</button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <form onSubmit={handleAssignSerial} className="card form-section" style={{ marginBottom: '1.25rem' }}>
        <h3 style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
          <Cpu size={17} className="text-primary" /> Gán IMEI / Serial xuất bán & Kích hoạt Bảo hành Điện tử
        </h3>
        <div className="input-group-grid">
          <div className="input-field">
            <label>Mã IMEI / Serial trong kho</label>
            <input required value={serialNo} onChange={(e) => setSerialNo(e.target.value)} placeholder="VD: IMEI-359821094412399" />
          </div>
          <div className="input-field">
            <label>Mã đơn hàng (OrderNo)</label>
            <input required value={orderNo} onChange={(e) => setOrderNo(e.target.value)} placeholder="VD: SO-2026..." />
          </div>
          <div className="input-field">
            <label>Tên khách hàng</label>
            <input value={customerName} onChange={(e) => setCustomerName(e.target.value)} placeholder="Nguyễn Văn A" />
          </div>
          <div className="input-field" style={{ justifyContent: 'end' }}>
            <button type="submit" className="btn-primary">Gán Serial & Kích hoạt BH</button>
          </div>
        </div>
      </form>

      <div className="card table-container" style={{ marginBottom: '1.25rem' }}>
        <div className="table-header">
          <h3><Truck size={16} /> Danh sách Vận đơn / Phiếu Giao hàng ({deliveries.totalCount})</h3>
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Mã vận đơn (DO)</th>
              <th>Đơn hàng</th>
              <th>Khách hàng</th>
              <th>Đơn vị vận chuyển</th>
              <th>Mã Tracking</th>
              <th className="num-cell">Tổng SL</th>
              <th>Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            {deliveries.items.length === 0 ? (
              <tr><td colSpan={7} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có phiếu giao hàng nào được xuất cho cửa hàng này.</td></tr>
            ) : (
              deliveries.items.map((d) => (
                <tr key={d.shipmentId || d.ShipmentId}>
                  <td><code>{d.shipmentNo || d.ShipmentNo}</code></td>
                  <td><code>{d.orderNo || d.OrderNo}</code></td>
                  <td><strong>{d.customerName || d.CustomerName || 'Khách lẻ'}</strong></td>
                  <td>{d.carrierName || d.CarrierName || '-'}</td>
                  <td><code>{d.trackingNumber || d.TrackingNumber || '-'}</code></td>
                  <td className="num-cell tabular">{d.totalItems ?? d.TotalItems ?? 0}</td>
                  <td><span className="badge badge-info">{d.shipmentStatus || d.ShipmentStatus}</span></td>
                </tr>
              ))
            )}
          </tbody>
        </table>
        <Pagination page={page} pageSize={pageSize} totalCount={deliveries.totalCount} onPageChange={setPage} onPageSizeChange={(n) => { setPageSize(n); setPage(1); }} itemLabel="vận đơn" />
      </div>

      <div className="card table-container">
        <div className="table-header">
          <h3>Sổ quản lý IMEI / Serial & Bảo hành điện tử ({serials.totalCount})</h3>
        </div>
        <table className="data-table">
          <thead>
            <tr>
              <th>IMEI / Serial</th>
              <th>Sản phẩm</th>
              <th>Trạng thái</th>
              <th>Đơn hàng</th>
              <th>Khách hàng</th>
              <th>Hạn bảo hành</th>
            </tr>
          </thead>
          <tbody>
            {serials.items.map((s) => {
              const st = s.serialStatus || s.SerialStatus;
              return (
                <tr key={s.serialItemId || s.SerialItemId}>
                  <td><code>{s.serialNo || s.SerialNo}</code></td>
                  <td><strong>{s.productName || s.ProductName}</strong></td>
                  <td><span className={`badge ${st === 'IN_STOCK' ? 'badge-info' : 'badge-success'}`}>{st}</span></td>
                  <td><code>{s.orderNo || s.OrderNo || '-'}</code></td>
                  <td>{s.customerName || s.CustomerName || '-'}</td>
                  <td>{String(s.warrantyExpiryUtc || s.WarrantyExpiryUtc || '').slice(0, 10) || '-'}</td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default DeliveryOrder;
