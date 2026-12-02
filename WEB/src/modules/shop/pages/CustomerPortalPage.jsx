import { useEffect, useState } from 'react';
import { Award, Globe2, MapPin, Package, Shield, ShieldCheck, Truck } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useAppearance } from '../../../context/AppearanceContext';
import { orderService } from '../../../services/orderService';
import { crmService } from '../../../services/crmService';
import { DEMO_ECOSYSTEM_WALLET } from '../../../data/organizationsConfig';
import { SEED_ORDERS, formatVnd } from '../../../data/multiIndustrySeed';
import '../StorefrontShop.css';

function CustomerPortalPage() {
  const { customerUser, activeOrg } = useTenantAuth();
  const { isFeatureEnabled } = useAppearance();
  const isEcosystem = activeOrg?.customerAuthMode === 'ECOSYSTEM_SSO';

  const [tab, setTab] = useState('orders');
  const [orders, setOrders] = useState(SEED_ORDERS);
  const [ecoData, setEcoData] = useState(isEcosystem ? DEMO_ECOSYSTEM_WALLET : null);
  const [addresses, setAddresses] = useState([
    { id: 1, label: 'Nhà riêng', recipient: customerUser?.displayName || 'Nguyễn Hoàng Minh', phone: '0909123456', addr: '123 Lê Lợi, Q.1, TP.HCM', isDefault: true },
    { id: 2, label: 'Văn phòng', recipient: customerUser?.displayName || 'Nguyễn Hoàng Minh', phone: '0909123456', addr: 'Tòa nhà Bitexco, Q.1, TP.HCM', isDefault: false },
  ]);
  const [newAddr, setNewAddr] = useState('');

  useEffect(() => {
    let alive = true;
    (async () => {
      try {
        const list = await orderService.getOrders();
        if (alive && Array.isArray(list) && list.length > 0) setOrders(list);
      } catch {
        // Fallback SEED_ORDERS
      }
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
  }, [activeOrg.organizationId, activeOrg.ecosystemId, isEcosystem, customerUser?.username]);

  const handleAddAddress = (e) => {
    e.preventDefault();
    if (!newAddr.trim()) return;
    setAddresses((prev) => [
      ...prev,
      { id: Date.now(), label: 'Địa chỉ bổ sung', recipient: customerUser?.displayName || 'Khách hàng', phone: '0909123456', addr: newAddr.trim(), isDefault: false },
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
          7250
      )
    : Number(customerUser?.loyaltyPoints ?? 1200);

  const ecoTransactions = ecoData?.transactions || [];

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
          <h1 className="sf-display-title" style={{ fontSize: '1.55rem' }}>Xin chào, {customerUser?.displayName || customerUser?.username}</h1>
          <p className="text-muted" style={{ fontSize: '0.86rem' }}>
            {customerUser?.email || 'khachhang@erpelite.vn'} · Đang mua sắm tại <strong>{activeOrg.organizationName}</strong>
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
          <Package size={15} /> Lịch sử đơn hàng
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

      <div className="card">
        {tab === 'orders' && (
          <div className="table-container">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã đơn hàng</th>
                  <th>Trạng thái giao vận</th>
                  <th>Thanh toán</th>
                  <th className="num-cell">Tổng thanh toán</th>
                  <th>Ghi chú</th>
                </tr>
              </thead>
              <tbody>
                {orders.map((o) => (
                  <tr key={o.orderId || o.OrderId}>
                    <td><code className="sku-code">{o.orderNo || o.OrderNo}</code></td>
                    <td><span className="badge badge-info"><Truck size={12} /> {o.orderStatus || o.OrderStatus}</span></td>
                    <td><span className="badge badge-success">{o.paymentStatus || o.PaymentStatus}</span></td>
                    <td className="num-cell"><strong>{formatVnd(o.grandTotal ?? o.GrandTotal ?? 0)}</strong></td>
                    <td className="text-muted">{o.notes || o.Notes || '-'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {tab === 'addresses' && (
          <div style={{ display: 'grid', gap: '0.85rem' }}>
            {addresses.map((a) => (
              <div key={a.id} className="surface-muted" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
                <div>
                  <strong>{a.label}</strong> — {a.recipient} ({a.phone})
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

            <div className="sf-choice-grid">
              <div className="surface-muted">
                <strong>Mã ERP10</strong>
                <p className="text-muted" style={{ fontSize: '0.83rem' }}>Giảm 10% toàn bộ giỏ hàng, tự động phân bổ theo tỷ trọng dòng hàng.</p>
              </div>
              <div className="surface-muted">
                <strong>Mã ELITE200K</strong>
                <p className="text-muted" style={{ fontSize: '0.83rem' }}>Giảm ngay 200.000 ₫ cho đơn hàng từ 1.000.000 ₫ trở lên.</p>
              </div>
            </div>
          </div>
        )}

        {tab === 'warranty' && (
          <div>
            <h3 style={{ marginBottom: '0.85rem' }}>Tra cứu Bảo hành điện tử theo IMEI / Serial</h3>
            <div className="table-container">
              <table className="data-table">
                <thead>
                  <tr>
                    <th>Sản phẩm</th>
                    <th>Mã Serial / IMEI</th>
                    <th>Hiệu lực đến</th>
                    <th>Trạng thái bảo hành</th>
                  </tr>
                </thead>
                <tbody>
                  <tr>
                    <td><strong>MacBook Pro 14 inch M3</strong></td>
                    <td><code>C02M3ELITE202601</code></td>
                    <td>24/11/2027</td>
                    <td><span className="badge badge-success">Đang bảo hành chính hãng</span></td>
                  </tr>
                  <tr>
                    <td><strong>iPhone 15 Pro Max VN/A</strong></td>
                    <td><code>IMEI-359821094412345</code></td>
                    <td>24/05/2028</td>
                    <td><span className="badge badge-success">Bảo hành chính hãng 24 tháng</span></td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

export default CustomerPortalPage;
