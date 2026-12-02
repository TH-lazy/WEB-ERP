import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  CheckCircle,
  CreditCard,
  Eye,
  RefreshCw,
  Search,
  ShoppingBag,
  X,
  XCircle,
} from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import { SEED_ORDERS, formatVnd } from '../../../data/multiIndustrySeed';

function OrderList() {
  const { activeOrgId } = useTenantAuth();
  const [orders, setOrders] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [loading, setLoading] = useState(true);
  const [apiMode, setApiMode] = useState('checking');
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('ALL');
  const [selectedOrder, setSelectedOrder] = useState(null);
  const [feedback, setFeedback] = useState(null);

  const loadOrders = useCallback(async () => {
    setLoading(true);
    try {
      const paged = await orderService.getOrdersPaged({
        search: search.trim() || undefined,
        orderStatus: statusFilter !== 'ALL' ? statusFilter : undefined,
        page,
        pageSize,
      });
      const items = Array.isArray(paged?.items) ? paged.items : [];
      setOrders(items);
      setTotalCount(Number(paged?.totalCount ?? items.length));
      setApiMode('live');
    } catch {
      const kw = search.trim().toLowerCase();
      const filtered = SEED_ORDERS.filter((o) => {
        const no = (o.orderNo || o.OrderNo || '').toLowerCase();
        const cus = (o.customerName || o.CustomerName || '').toLowerCase();
        const st = (o.orderStatus || o.OrderStatus || '').toUpperCase();
        return (!kw || no.includes(kw) || cus.includes(kw)) && (statusFilter === 'ALL' || st === statusFilter);
      });
      const start = (page - 1) * pageSize;
      setOrders(filtered.slice(start, start + pageSize));
      setTotalCount(filtered.length);
      setApiMode('mock');
    } finally {
      setLoading(false);
    }
  }, [search, statusFilter, page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadOrders();
    }, 150);
    return () => clearTimeout(t);
  }, [loadOrders, activeOrgId]);

  const filteredOrders = orders;

  const handleViewDetail = async (orderId) => {
    setFeedback(null);
    try {
      const detail = await orderService.getOrderById(orderId);
      setSelectedOrder(detail);
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể tải chi tiết đơn hàng từ API.' });
    }
  };

  const handleQuickPay = async (order) => {
    const orderId = order.orderId || order.OrderId;
    const grandTotal = Number(order.grandTotal ?? order.GrandTotal ?? 0);
    const paidAmount = Number(order.paidAmount ?? order.PaidAmount ?? 0);
    const remaining = Math.max(0, grandTotal - paidAmount);
    if (remaining <= 0) return;

    try {
      await orderService.recordPayment({
        orderId,
        paymentMethod: 'VIETQR',
        providerName: 'VIETQR_BANK',
        expectedAmount: remaining,
        actualReceivedAmount: remaining,
        createdBy: 'sales-admin',
      });
      setFeedback({ type: 'success', text: `Đã ghi nhận thu ${formatVnd(remaining)} cho đơn ${order.orderNo || order.OrderNo}.` });
      await loadOrders();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể ghi nhận thanh toán.' });
    }
  };

  const handleCancelOrder = async (order) => {
    const orderId = order.orderId || order.OrderId;
    try {
      await orderService.cancelOrder(orderId, 'Hủy đơn từ màn hình Quản lý Đơn hàng', 'sales-admin');
      setFeedback({ type: 'success', text: `Đã hủy đơn ${order.orderNo || order.OrderNo} và giải phóng tồn giữ chỗ.` });
      await loadOrders();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể hủy đơn hàng.' });
    }
  };

  const getStatusBadge = (status) => {
    const s = (status || '').toUpperCase();
    if (s === 'COMPLETED' || s === 'CONFIRMED') return <span className="badge badge-success">{s}</span>;
    if (s === 'RESERVED' || s === 'PARTIAL_SHIPPED') return <span className="badge badge-warning">{s}</span>;
    if (s === 'SHIPPED') return <span className="badge badge-info">{s}</span>;
    if (s === 'CANCELLED' || s === 'PAID_OUT_OF_STOCK' || s === 'RETURNED') return <span className="badge badge-error">{s}</span>;
    return <span className="badge badge-neutral">{s}</span>;
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Danh sách Đơn bán hàng (POS & TMĐT)</h1>
          <p>Kết nối <code>ORDER_SERVICE (:5103)</code> · Theo dõi giữ chỗ kho, giao hàng từng phần và thu tiền đa phương thức.</p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live Order API' : 'Dữ liệu mẫu Offline'}
          </span>
          <button type="button" className="btn-outline" onClick={loadOrders}><RefreshCw size={15} /> Làm mới</button>
          <Link to="/admin/orders/create" className="btn-primary">
            <ShoppingBag size={16} /> Mở Quầy POS
          </Link>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="card table-filters">
        <div className="search-box">
          <Search size={17} />
          <input
            type="text"
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPage(1);
            }}
            placeholder="Tìm theo số đơn hàng, tên khách mua..."
          />
        </div>
        <div className="filter-actions">
          <select
            className="filter-select"
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
          >
            <option value="ALL">Tất cả trạng thái đơn</option>
            <option value="RESERVED">RESERVED</option>
            <option value="CONFIRMED">CONFIRMED</option>
            <option value="SHIPPED">SHIPPED</option>
            <option value="COMPLETED">COMPLETED</option>
            <option value="RETURNED">RETURNED</option>
            <option value="CANCELLED">CANCELLED</option>
          </select>
        </div>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>Số đơn / Kênh</th>
              <th>Khách hàng</th>
              <th>Kho xuất</th>
              <th className="num-cell">Tổng thanh toán (₫)</th>
              <th>TT Thanh toán</th>
              <th>Trạng thái đơn</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={7} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">Đang tải đơn hàng...</td></tr>
            ) : filteredOrders.map((order) => {
              const id = order.orderId || order.OrderId;
              const no = order.orderNo || order.OrderNo;
              const channel = order.channel || order.Channel || 'POS';
              const cus = order.customerName || order.CustomerName || 'Khách lẻ';
              const wh = order.warehouseRef || order.WarehouseRef || 'HCM-MAIN';
              const total = Number(order.grandTotal ?? order.GrandTotal ?? 0);
              const payStatus = order.paymentStatus || order.PaymentStatus || 'UNPAID';
              const status = order.orderStatus || order.OrderStatus || 'RESERVED';

              return (
                <tr key={id}>
                  <td>
                    <code className="sku-code">{no}</code>
                    <div style={{ marginTop: 2 }}><small className="text-muted">{channel}</small></div>
                  </td>
                  <td>
                    <div className="product-info-mini">
                      <strong>{cus}</strong>
                      <span>{order.notes || order.Notes || ''}</span>
                    </div>
                  </td>
                  <td><code>{wh}</code></td>
                  <td className="num-cell"><strong>{formatVnd(total)}</strong></td>
                  <td>
                    <span className={`badge ${payStatus === 'PAID' ? 'badge-success' : 'badge-warning'}`}>
                      {payStatus}
                    </span>
                  </td>
                  <td>{getStatusBadge(status)}</td>
                  <td>
                    <div className="actions-cell">
                      <button type="button" className="btn-icon-sm" title="Chi tiết dòng hàng" onClick={() => handleViewDetail(id)}>
                        <Eye size={14} />
                      </button>
                      {payStatus !== 'PAID' && status !== 'CANCELLED' && (
                        <button type="button" className="btn-icon-sm text-success" title="Thu đủ số còn lại" onClick={() => handleQuickPay(order)}>
                          <CreditCard size={14} />
                        </button>
                      )}
                      {(status === 'RESERVED' || status === 'CONFIRMED') && (
                        <button type="button" className="btn-icon-sm text-error" title="Hủy đơn & nhả kho" onClick={() => handleCancelOrder(order)}>
                          <XCircle size={14} />
                        </button>
                      )}
                    </div>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
        <Pagination
          page={page}
          pageSize={pageSize}
          totalCount={totalCount}
          onPageChange={setPage}
          onPageSizeChange={(next) => {
            setPageSize(next);
            setPage(1);
          }}
          itemLabel="đơn hàng"
        />
      </div>

      {selectedOrder && (
        <div className="card">
          <div className="table-header" style={{ padding: '0 0 0.85rem 0', marginBottom: '0.85rem' }}>
            <h3>
              Chi tiết chứng từ {selectedOrder.order?.OrderNo || selectedOrder.order?.orderNo} ({selectedOrder.order?.OrderStatus || selectedOrder.order?.orderStatus})
            </h3>
            <button type="button" className="btn-icon-sm" onClick={() => setSelectedOrder(null)}><X size={16} /></button>
          </div>

          <div className="table-container">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã SKU</th>
                  <th>Tên sản phẩm</th>
                  <th className="num-cell">Đặt / Đã giao / Đã trả</th>
                  <th className="num-cell">Phân bổ Voucher</th>
                  <th className="num-cell">Thành tiền ròng</th>
                </tr>
              </thead>
              <tbody>
                {(selectedOrder.lines || []).map((l) => (
                  <tr key={l.OrderLineId || l.orderLineId}>
                    <td><code>{l.SkuCode || l.skuCode}</code></td>
                    <td><strong>{l.ProductNameSnapshot || l.productNameSnapshot}</strong></td>
                    <td className="num-cell tabular">{l.Qty ?? l.qty} / {l.ShippedQty ?? l.shippedQty} / {l.ReturnedQty ?? l.returnedQty}</td>
                    <td className="num-cell tabular text-success">-{formatVnd(l.AllocatedOrderDiscount ?? l.allocatedOrderDiscount ?? 0)}</td>
                    <td className="num-cell tabular"><strong>{formatVnd(l.LineTotal ?? l.lineTotal ?? 0)}</strong></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}

export default OrderList;
