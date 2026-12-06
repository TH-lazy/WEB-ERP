import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  Award,
  CheckCircle,
  Clock,
  Eye,
  Globe2,
  MapPin,
  Package,
  RefreshCw,
  Shield,
  ShieldCheck,
  ShoppingBag,
  Truck,
  X,
  XCircle,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useAppearance } from '../../../context/AppearanceContext';
import { orderService } from '../../../services/orderService';
import { crmService } from '../../../services/crmService';
import { DEMO_ECOSYSTEM_WALLET } from '../../../data/organizationsConfig';
import { formatVnd } from '../../../data/multiIndustrySeed';
import '../StorefrontShop.css';

const STATUS_META = {
  PENDING_CONFIRMATION: { label: 'Chờ cửa hàng xác nhận', cls: 'badge-warning', icon: Clock },
  RESERVED: { label: 'Đã giữ chỗ', cls: 'badge-info', icon: Package },
  CONFIRMED: { label: 'Đã xác nhận', cls: 'badge-info', icon: CheckCircle },
  PARTIAL_SHIPPED: { label: 'Đang giao một phần', cls: 'badge-info', icon: Truck },
  SHIPPED: { label: 'Đang giao hàng', cls: 'badge-info', icon: Truck },
  COMPLETED: { label: 'Hoàn tất', cls: 'badge-success', icon: CheckCircle },
  CANCELLED: { label: 'Đã hủy', cls: 'badge-error', icon: XCircle },
  RETURNED: { label: 'Đã hoàn trả', cls: 'badge-neutral', icon: RefreshCw },
};

const PAYMENT_LABEL = {
  UNPAID: { label: 'Chưa thanh toán', cls: 'badge-warning' },
  PARTIAL_PAID: { label: 'Thanh toán một phần', cls: 'badge-info' },
  PAID: { label: 'Đã thanh toán', cls: 'badge-success' },
  OVERPAID: { label: 'Đã thanh toán', cls: 'badge-success' },
  REFUNDED: { label: 'Đã hoàn tiền', cls: 'badge-neutral' },
};

function CustomerPortalPage() {
  const { customerUser, activeOrg } = useTenantAuth();
  const { isFeatureEnabled } = useAppearance();
  const isEcosystem = activeOrg?.customerAuthMode === 'ECOSYSTEM_SSO';

  const [tab, setTab] = useState('orders');
  const [orders, setOrders] = useState([]);
  const [loadingOrders, setLoadingOrders] = useState(true);
  const [ordersError, setOrdersError] = useState('');
  const [actionFeedback, setActionFeedback] = useState(null);
  const [selectedDetail, setSelectedDetail] = useState(null);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [cancellingId, setCancellingId] = useState(null);

  const [ecoData, setEcoData] = useState(isEcosystem ? DEMO_ECOSYSTEM_WALLET : null);
  const [addresses, setAddresses] = useState([
    {
      id: 1,
      label: 'Địa chỉ mặc định',
      recipient: customerUser?.displayName || customerUser?.username || 'Khách hàng',
      phone: customerUser?.phoneNumber || customerUser?.phone || '',
      addr: 'Chưa cập nhật địa chỉ mặc định',
      isDefault: true,
    },
  ]);
  const [newAddr, setNewAddr] = useState('');

  const loadMyOrders = useCallback(async () => {
    setLoadingOrders(true);
    setOrdersError('');
    try {
      const paged = await orderService.getMyOrders(1, 50);
      const items = Array.isArray(paged?.items) ? paged.items : [];
      setOrders(items);
    } catch (err) {
      setOrders([]);
      setOrdersError(err?.message || 'Không thể tải danh sách đơn hàng của bạn. Vui lòng thử lại.');
    } finally {
      setLoadingOrders(false);
    }
  }, []);

  useEffect(() => {
    let alive = true;
    loadMyOrders();
    (async () => {
      if (isEcosystem && activeOrg.ecosystemId) {
        try {
          const data = await crmService.getEcosystemWallet(activeOrg.ecosystemId, customerUser?.username);
          if (alive && data?.wallet) {
            setEcoData(data);
          }
        } catch {
          if (alive) setEcoData(DEMO_ECOSYSTEM_WALLET);
        }
      } else if (alive) {
        setEcoData(null);
      }
    })();
    return () => {
      alive = false;
    };
  }, [loadMyOrders, activeOrg.organizationId, activeOrg.ecosystemId, isEcosystem, customerUser?.username]);

  const handleViewMyOrderDetail = async (orderId) => {
    setLoadingDetail(true);
    setActionFeedback(null);
    try {
      const detail = await orderService.getMyOrderById(orderId);
      setSelectedDetail(detail);
    } catch (err) {
      setActionFeedback({ type: 'error', text: err?.message || 'Không thể tải chi tiết đơn hàng.' });
    } finally {
      setLoadingDetail(false);
    }
  };

  const handleCancelMyOrder = async (order) => {
    const orderId = order.orderId || order.OrderId;
    const orderNo = order.orderNo || order.OrderNo;
    if (!window.confirm(`Bạn chắc chắn muốn hủy yêu cầu đặt hàng ${orderNo}?`)) return;
    setCancellingId(orderId);
    setActionFeedback(null);
    try {
      await orderService.cancelMyOrder(orderId, 'Khách hàng tự hủy yêu cầu đặt hàng trên Storefront');
      setActionFeedback({ type: 'success', text: `Đã hủy yêu cầu đặt hàng ${orderNo} thành công.` });
      if ((selectedDetail?.order?.orderId || selectedDetail?.order?.OrderId) === orderId) {
        setSelectedDetail(null);
      }
      await loadMyOrders();
    } catch (err) {
      setActionFeedback({ type: 'error', text: err?.message || 'Không thể hủy đơn hàng này.' });
    } finally {
      setCancellingId(null);
    }
  };

  const handleAddAddress = (e) => {
    e.preventDefault();
    if (!newAddr.trim()) return;
    setAddresses((prev) => [
      ...prev,
      {
        id: Date.now(),
        label: 'Địa chỉ bổ sung',
        recipient: customerUser?.displayName || 'Khách hàng',
        phone: customerUser?.phoneNumber || customerUser?.phone || '',
        addr: newAddr.trim(),
        isDefault: false,
      },
    ]);
    setNewAddr('');
  };

  const displayPoints = isEcosystem
    ? Number(
        ecoData?.wallet?.pointsBalance ??
          ecoData?.wallet?.PointsBalance ??
          ecoData?.wallet?.currentPoints ??
          ecoData?.wallet?.CurrentPoints ??
          customerUser?.loyaltyPoints ??
          0
      )
    : Number(customerUser?.loyaltyPoints ?? 0);

  const ecoTransactions = ecoData?.transactions || [];

  const renderOrderStatusBadge = (rawStatus) => {
    const code = String(rawStatus || 'PENDING_CONFIRMATION').toUpperCase();
    const meta = STATUS_META[code] || { label: code, cls: 'badge-neutral', icon: Package };
    const Icon = meta.icon;
    return (
      <span className={`badge ${meta.cls}`}>
        <Icon size={12} /> {meta.label}
      </span>
    );
  };

  const renderPaymentBadge = (rawPay) => {
    const code = String(rawPay || 'UNPAID').toUpperCase();
    const meta = PAYMENT_LABEL[code] || { label: code, cls: 'badge-neutral' };
    return <span className={`badge ${meta.cls}`}>{meta.label}</span>;
  };

  return (
    <div className="sf-page" style={{ gap: '1.25rem' }}>
      <div className="card" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '1rem' }}>
        <div>
          <div style={{ display: 'flex', gap: '0.45rem', flexWrap: 'wrap', marginBottom: '0.4rem' }}>
            <span className="badge badge-primary">{customerUser?.tier || 'Khách hàng Thành viên'}</span>
            {isEcosystem ? (
              <span className="badge badge-info">
                <Globe2 size={12} /> Ví Điểm Liên Chuỗi ELITE Group
              </span>
            ) : (
              <span className="badge badge-neutral">
                <Shield size={12} /> Tài khoản Cô lập Riêng Cửa hàng
              </span>
            )}
          </div>
          <h1 className="sf-display-title" style={{ fontSize: '1.55rem' }}>
            Xin chào, {customerUser?.displayName || customerUser?.username}
          </h1>
          <p className="text-muted" style={{ fontSize: '0.86rem' }}>
            Tài khoản: <code>{customerUser?.username}</code>
            {customerUser?.email ? ` · ${customerUser.email}` : ''} · Đang mua sắm tại{' '}
            <strong>{activeOrg.organizationName}</strong>
          </p>
        </div>

        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
          {isFeatureEnabled('feature.loyalty_points') && (
            <div className="surface-muted" style={{ padding: '0.7rem 1.1rem', textAlign: 'right' }}>
              <small className="text-muted">
                {isEcosystem ? 'Ví điểm chung ELITE Group' : `Điểm riêng ${activeOrg.organizationCode}`}
              </small>
              <div className="tabular" style={{ fontSize: '1.2rem', fontWeight: 800, color: 'var(--warning)' }}>
                {displayPoints.toLocaleString('vi-VN')} điểm
              </div>
            </div>
          )}
          <div className="surface-muted" style={{ padding: '0.7rem 1.1rem', textAlign: 'right' }}>
            <small className="text-muted">Đơn tại cửa hàng này</small>
            <div className="tabular" style={{ fontSize: '1.2rem', fontWeight: 800 }}>
              {orders.length} đơn
            </div>
          </div>
        </div>
      </div>

      <div className="tabs-bar">
        <button type="button" className={`tab-btn ${tab === 'orders' ? 'active' : ''}`} onClick={() => setTab('orders')}>
          <Package size={15} /> Lịch sử đơn hàng ({orders.length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'addresses' ? 'active' : ''}`} onClick={() => setTab('addresses')}>
          <MapPin size={15} /> Sổ địa chỉ
        </button>
        {isFeatureEnabled('feature.loyalty_points') && (
          <button type="button" className={`tab-btn ${tab === 'loyalty' ? 'active' : ''}`} onClick={() => setTab('loyalty')}>
            <Award size={15} /> {isEcosystem ? 'Ví Điểm Liên Chuỗi' : 'Điểm thưởng Cửa hàng'}
          </button>
        )}
        {isFeatureEnabled('feature.electronic_warranty') && (
          <button type="button" className={`tab-btn ${tab === 'warranty' ? 'active' : ''}`} onClick={() => setTab('warranty')}>
            <ShieldCheck size={15} /> Bảo hành điện tử
          </button>
        )}
      </div>

      {actionFeedback && (
        <div className={`alert-banner ${actionFeedback.type}`}>
          {actionFeedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{actionFeedback.text}</span>
        </div>
      )}

      <div className="card">
        {tab === 'orders' && (
          <div style={{ display: 'grid', gap: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
              <h3 style={{ margin: 0, fontSize: '1.02rem' }}>Đơn hàng của bạn</h3>
              <button type="button" className="btn-outline" onClick={loadMyOrders} disabled={loadingOrders}>
                <RefreshCw size={14} /> Làm mới
              </button>
            </div>

            {ordersError && (
              <div className="alert-banner error">
                <AlertCircle size={16} /> <span>{ordersError}</span>
              </div>
            )}

            {loadingOrders ? (
              <div className="text-muted" style={{ textAlign: 'center', padding: '2rem' }}>
                Đang tải lịch sử đơn hàng...
              </div>
            ) : orders.length === 0 ? (
              <div style={{ textAlign: 'center', padding: '2.5rem 1rem', display: 'grid', justifyItems: 'center', gap: '0.75rem' }}>
                <ShoppingBag size={36} className="text-muted" />
                <h4 style={{ margin: 0 }}>Bạn chưa có đơn hàng nào</h4>
                <p className="text-muted" style={{ margin: 0, fontSize: '0.86rem' }}>
                  Khám phá danh mục sản phẩm tại {activeOrg.organizationName} và gửi yêu cầu đặt hàng ngay.
                </p>
                <Link to="/products" className="btn-primary">
                  Mua sắm ngay
                </Link>
              </div>
            ) : (
              <div className="table-container">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Mã đơn hàng</th>
                      <th>Sản phẩm / Ngày đặt</th>
                      <th>Trạng thái xử lý</th>
                      <th>Thanh toán</th>
                      <th className="num-cell">Tổng cộng</th>
                      <th>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    {orders.map((o) => {
                      const id = o.orderId || o.OrderId;
                      const no = o.orderNo || o.OrderNo;
                      const status = String(o.orderStatus || o.OrderStatus || '').toUpperCase();
                      const payStatus = o.paymentStatus || o.PaymentStatus || 'UNPAID';
                      const grandTotal = Number(o.grandTotal ?? o.GrandTotal ?? 0);
                      const createdAt = o.createdAtUtc || o.CreatedAtUtc;
                      const firstProd = o.firstProductName || o.FirstProductName;
                      const lineCount = Number(o.lineCount ?? o.LineCount ?? 0);
                      const trackingNo = o.latestTrackingNo || o.LatestTrackingNo;
                      return (
                        <tr key={id}>
                          <td>
                            <code className="sku-code">{no}</code>
                            {trackingNo && (
                              <div style={{ fontSize: '0.74rem', marginTop: 2 }} className="text-muted">
                                Vận đơn: <strong>{trackingNo}</strong>
                              </div>
                            )}
                          </td>
                          <td>
                            <div style={{ fontWeight: 600, fontSize: '0.86rem' }}>
                              {firstProd || 'Đơn hàng Storefront'}
                              {lineCount > 1 ? ` (+${lineCount - 1} SP khác)` : ''}
                            </div>
                            <small className="text-muted">
                              {createdAt ? new Date(createdAt).toLocaleString('vi-VN') : ''}
                            </small>
                          </td>
                          <td>{renderOrderStatusBadge(status)}</td>
                          <td>{renderPaymentBadge(payStatus)}</td>
                          <td className="num-cell tabular">
                            <strong>{formatVnd(grandTotal)}</strong>
                          </td>
                          <td>
                            <div className="actions-cell">
                              <button
                                type="button"
                                className="btn-outline"
                                style={{ padding: '0.3rem 0.6rem', fontSize: '0.78rem' }}
                                onClick={() => handleViewMyOrderDetail(id)}
                                disabled={loadingDetail}
                              >
                                <Eye size={13} /> Chi tiết
                              </button>
                              {status === 'PENDING_CONFIRMATION' && (
                                <button
                                  type="button"
                                  className="btn-outline"
                                  style={{ padding: '0.3rem 0.6rem', fontSize: '0.78rem', color: 'var(--danger)' }}
                                  onClick={() => handleCancelMyOrder(o)}
                                  disabled={cancellingId === id}
                                >
                                  <XCircle size={13} /> {cancellingId === id ? 'Đang hủy...' : 'Hủy yêu cầu'}
                                </button>
                              )}
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}

            {selectedDetail && (
              <div className="surface-muted" style={{ padding: '1rem', borderRadius: 12, display: 'grid', gap: '0.85rem' }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
                  <div>
                    <h4 style={{ margin: 0 }}>
                      Chi tiết đơn hàng {selectedDetail.order?.orderNo || selectedDetail.order?.OrderNo}
                    </h4>
                    <small className="text-muted">
                      Người nhận: {selectedDetail.order?.customerName || selectedDetail.order?.CustomerName} ·{' '}
                      {selectedDetail.order?.shippingAddress || selectedDetail.order?.ShippingAddress}
                    </small>
                  </div>
                  <button type="button" className="btn-icon-sm" onClick={() => setSelectedDetail(null)}>
                    <X size={16} />
                  </button>
                </div>

                <div className="table-container">
                  <table className="data-table">
                    <thead>
                      <tr>
                        <th>SKU</th>
                        <th>Sản phẩm</th>
                        <th className="num-cell">SL</th>
                        <th className="num-cell">Đơn giá</th>
                        <th className="num-cell">Thành tiền</th>
                      </tr>
                    </thead>
                    <tbody>
                      {(selectedDetail.lines || []).map((ln) => (
                        <tr key={ln.orderLineId || ln.OrderLineId}>
                          <td><code>{ln.skuCode || ln.SkuCode}</code></td>
                          <td><strong>{ln.productNameSnapshot || ln.ProductNameSnapshot}</strong></td>
                          <td className="num-cell tabular">{ln.qty ?? ln.Qty}</td>
                          <td className="num-cell tabular">{formatVnd(ln.unitPrice ?? ln.UnitPrice ?? 0)}</td>
                          <td className="num-cell tabular"><strong>{formatVnd(ln.lineTotal ?? ln.LineTotal ?? 0)}</strong></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>

                {(selectedDetail.histories || []).length > 0 && (
                  <div style={{ fontSize: '0.82rem', display: 'grid', gap: '0.35rem' }}>
                    <strong>Lịch sử xử lý đơn:</strong>
                    {(selectedDetail.histories || []).map((h, idx) => (
                      <div key={h.historyId || h.HistoryId || idx} className="text-muted">
                        • <strong>{STATUS_META[String(h.toStatus || h.ToStatus || '').toUpperCase()]?.label || (h.toStatus || h.ToStatus)}</strong>
                        {' — '}
                        {h.reason || h.Reason || ''}
                        {(h.changedAtUtc || h.ChangedAtUtc) ? ` (${new Date(h.changedAtUtc || h.ChangedAtUtc).toLocaleString('vi-VN')})` : ''}
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}
          </div>
        )}

        {tab === 'addresses' && (
          <div style={{ display: 'grid', gap: '0.85rem' }}>
            {addresses.map((a) => (
              <div key={a.id} className="surface-muted" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
                <div>
                  <strong>{a.label}</strong> — {a.recipient} {a.phone ? `(${a.phone})` : ''}
                  <div className="text-muted" style={{ fontSize: '0.85rem' }}>{a.addr}</div>
                </div>
                {a.isDefault && <span className="badge badge-success">Địa chỉ mặc định</span>}
              </div>
            ))}
            <form onSubmit={handleAddAddress} style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
              <input
                className="table-input"
                style={{ flex: 1, minWidth: 240, height: '2.45rem' }}
                value={newAddr}
                onChange={(e) => setNewAddr(e.target.value)}
                placeholder="Nhập địa chỉ nhận hàng mới..."
              />
              <button type="submit" className="btn-primary">Thêm địa chỉ</button>
            </form>
          </div>
        )}

        {tab === 'loyalty' && (
          <div style={{ display: 'grid', gap: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', flexWrap: 'wrap', gap: '0.75rem' }}>
              <div>
                <h3>{isEcosystem ? 'Ví Điểm Thưởng Liên Chuỗi — ELITE Retail Group' : `Ví Điểm Nội Bộ — ${activeOrg.organizationName}`}</h3>
                <p className="text-secondary" style={{ marginTop: '0.25rem' }}>
                  Số dư khả dụng: <strong>{displayPoints.toLocaleString('vi-VN')} điểm</strong> (tương đương{' '}
                  <strong className="text-primary">{formatVnd(displayPoints * 100)}</strong> khi quy đổi chiết khấu).
                </p>
              </div>
              {isEcosystem && (
                <span className="badge badge-info">
                  <Globe2 size={13} /> Liên thông Mobile (:5001) · PC (:5002) · Điện Máy (:5003)
                </span>
              )}
            </div>

            {isEcosystem && ecoTransactions.length > 0 && (
              <div className="table-container">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th>Chuỗi phát sinh</th>
                      <th>Loại giao dịch</th>
                      <th>Mã đơn tham chiếu</th>
                      <th className="num-cell">Biến động điểm</th>
                      <th>Nội dung</th>
                    </tr>
                  </thead>
                  <tbody>
                    {ecoTransactions.map((tx, idx) => {
                      const delta = Number(tx.pointsDelta ?? tx.PointsDelta ?? 0);
                      const orgCode = tx.sourceOrganizationCode || tx.SourceOrganizationCode;
                      const txnType = tx.txnType || tx.TxnType;
                      return (
                        <tr key={tx.ledgerId || tx.LedgerId || idx}>
                          <td><span className="badge badge-primary">{orgCode}</span></td>
                          <td>
                            <span className={`badge ${txnType === 'REDEEM' ? 'badge-warning' : 'badge-success'}`}>
                              {txnType === 'REDEEM' ? 'Tiêu điểm' : 'Tích điểm'}
                            </span>
                          </td>
                          <td><code>{tx.orderRef || tx.OrderRef || tx.refOrderNo || tx.RefOrderNo || '-'}</code></td>
                          <td className="num-cell tabular" style={{ fontWeight: 700, color: delta >= 0 ? 'var(--success)' : 'var(--danger)' }}>
                            {delta >= 0 ? `+${delta.toLocaleString('vi-VN')}` : delta.toLocaleString('vi-VN')}
                          </td>
                          <td className="text-muted">{tx.notes || tx.Notes}</td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        )}

        {tab === 'warranty' && (
          <div style={{ display: 'grid', gap: '0.85rem' }}>
            <p className="text-muted" style={{ margin: 0, fontSize: '0.86rem' }}>
              Bảo hành điện tử được tự động kích hoạt theo Serial/IMEI ngay khi cửa hàng hoàn tất xuất kho &amp; giao hàng cho đơn của bạn.
            </p>
            {orders.filter((o) => ['SHIPPED', 'COMPLETED'].includes(String(o.orderStatus || o.OrderStatus || '').toUpperCase())).length === 0 ? (
              <div className="surface-muted" style={{ padding: '1rem', fontSize: '0.85rem' }}>
                Chưa có sản phẩm nào đã giao hàng để kích hoạt phiếu bảo hành điện tử.
              </div>
            ) : (
              orders
                .filter((o) => ['SHIPPED', 'COMPLETED'].includes(String(o.orderStatus || o.OrderStatus || '').toUpperCase()))
                .map((o) => (
                  <div key={o.orderId || o.OrderId} className="surface-muted" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
                    <div>
                      <strong>{o.firstProductName || o.FirstProductName || 'Sản phẩm chính hãng'}</strong>
                      <div className="text-muted" style={{ fontSize: '0.82rem' }}>
                        Đơn <code>{o.orderNo || o.OrderNo}</code> · Kích hoạt ngày{' '}
                        {new Date(o.updatedAtUtc || o.UpdatedAtUtc || o.createdAtUtc || o.CreatedAtUtc).toLocaleDateString('vi-VN')}
                      </div>
                    </div>
                    <span className="badge badge-success">
                      <ShieldCheck size={12} /> Còn hiệu lực bảo hành
                    </span>
                  </div>
                ))
            )}
          </div>
        )}
      </div>
    </div>
  );
}

export default CustomerPortalPage;
