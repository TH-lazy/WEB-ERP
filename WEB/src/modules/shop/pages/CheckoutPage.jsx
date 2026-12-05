import { useEffect, useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowLeft,
  CheckCircle,
  Clock,
  Copy,
  CreditCard,
  MapPin,
  Package,
  ShieldCheck,
  Store,
  Truck,
  User,
  Wrench,
} from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { settingsService } from '../../../services/settingsService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { getIndustryStorefrontConfig } from '../industryStorefrontConfig';
import VietQrPaymentBox from '../../../components/pos/VietQrPaymentBox';
import '../StorefrontShop.css';

const PAYMENT_OPTIONS = [
  { id: 'VIETQR', title: 'Chuyển khoản VietQR', desc: 'Quét mã QR ngân hàng xác nhận tức thì' },
  { id: 'COD', title: 'Thanh toán khi nhận (COD)', desc: 'Kiểm tra hàng rồi thanh toán tiền mặt' },
  { id: 'MOMO', title: 'Ví điện tử MoMo', desc: 'Thanh toán không tiền mặt qua ứng dụng' },
  { id: 'CARD', title: 'Thẻ ATM / Visa / Master', desc: 'Hỗ trợ mọi ngân hàng nội địa & quốc tế' },
  { id: 'INSTALLMENT', title: 'Trả góp 0% lãi suất', desc: 'Kỳ hạn linh hoạt 3, 6 hoặc 12 tháng' },
];

function CheckoutPage() {
  const { state } = useLocation();
  const navigate = useNavigate();
  const { activeOrg, customerUser, cart, clearCart } = useTenantAuth();

  const industryCode = activeOrg.primaryIndustryCode || 'IND-MOBILE';
  const industryCfg = getIndustryStorefrontConfig(industryCode);
  const freeShipThreshold = industryCfg.freeShippingThreshold ?? 500000;
  const defaultTaxRate =
    industryCode === 'IND-FNB' ||
    industryCode === 'IND-FASHION' ||
    industryCode === 'IND-FOOTWEAR' ||
    industryCode === 'IND-BEAUTY'
      ? 8
      : 10;

  const subtotal = cart.reduce((s, i) => s + Number(i.price) * Number(i.qty), 0);
  const discount = state?.discount || 0;
  const coupon = state?.coupon || '';
  const [deliveryMode, setDeliveryMode] = useState('DELIVERY');
  const shippingFee =
    deliveryMode === 'DELIVERY' && freeShipThreshold > 0 && subtotal < freeShipThreshold ? 25000 : 0;
  const tax = Math.round(((subtotal - discount) * defaultTaxRate) / 100);
  const total = subtotal - discount + tax + shippingFee;

  const [customerName, setCustomerName] = useState(customerUser?.displayName || 'Nguyễn Hoàng Minh');
  const [customerPhone, setCustomerPhone] = useState(customerUser?.phone || '0909123456');
  const [shippingAddress, setShippingAddress] = useState('123 Lê Lợi, Quận 1, TP.HCM');
  const [pickupBranch, setPickupBranch] = useState(activeOrg.showrooms?.[0]?.code || 'HCM-MAIN');
  const [installWindow, setInstallWindow] = useState('Sáng (08:30 – 11:30)');
  const [paymentMethod, setPaymentMethod] = useState('VIETQR');
  const [installmentMonths, setInstallmentMonths] = useState(6);
  const [submitting, setSubmitting] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [confirmedOrder, setConfirmedOrder] = useState(null);
  const [copiedCode, setCopiedCode] = useState(false);
  const [bankSettings, setBankSettings] = useState({
    bankBin: '970436',
    bankAccountNo: '',
    bankAccountName: '',
  });

  // Đọc cấu hình ngân hàng VietQR hiệu lực của Organization hiện hành (GET /api/settings/effective là [AllowAnonymous])
  useEffect(() => {
    let alive = true;
    settingsService
      .getEffective()
      .then((effectiveSettings) => {
        if (!alive) return;
        const settingMap = {};
        (Array.isArray(effectiveSettings) ? effectiveSettings : []).forEach((s) => {
          const k = String(s.settingKey ?? s.SettingKey ?? '').toLowerCase();
          const v = s.value ?? s.Value ?? s.effectiveValue ?? '';
          if (k) settingMap[k] = String(v);
        });
        setBankSettings({
          bankBin: settingMap['payment.bankbin'] || '970436',
          bankAccountNo: settingMap['payment.bankaccountno'] || '',
          bankAccountName: settingMap['payment.bankaccountname'] || '',
        });
      })
      .catch(() => {
        // Giữ fallback rỗng nếu không tải được cấu hình; VietQrPaymentBox sẽ hiện hướng dẫn phù hợp
      });
    return () => {
      alive = false;
    };
  }, [activeOrg?.organizationId]);

  const deliveryLabel =
    industryCode === 'IND-JEWELRY'
      ? 'Giao nhận Bảo hiểm VIP tận tay'
      : industryCode === 'IND-FNB'
        ? 'Giao lạnh nhanh 2h tận bếp'
        : industryCode === 'IND-APPLIANCE'
          ? 'Giao cồng kềnh & Lắp đặt miễn phí 4h'
          : 'Giao hàng tận nơi';

  const pickupLabel =
    industryCode === 'IND-JEWELRY'
      ? 'Nhận & Soi mã GIA tại Flagship VIP'
      : 'Nhận tại Showroom (Click & Collect)';

  const handleCheckout = async (e) => {
    e.preventDefault();
    if (cart.length === 0) return;
    setSubmitting(true);
    setFeedback(null);
    try {
      const extraIndustryNote =
        industryCode === 'IND-APPLIANCE' && deliveryMode === 'DELIVERY'
          ? ` · Khung giờ lắp đặt: ${installWindow}`
          : '';
      const res = await orderService.createOrder({
        channel: 'WEB',
        organizationId: activeOrg.organizationId,
        warehouseRef:
          deliveryMode === 'PICKUP'
            ? pickupBranch
            : cart[0]?.warehouseRef || activeOrg.showrooms?.[0]?.code || 'HCM-MAIN',
        customerName,
        customerPhone,
        shippingAddress: deliveryMode === 'PICKUP' ? `Nhận tại chi nhánh ${pickupBranch}` : shippingAddress,
        promotionCode: coupon || null,
        orderDiscountAmount: discount,
        shippingFee,
        notes: `${deliveryMode === 'PICKUP' ? pickupLabel : deliveryLabel}${extraIndustryNote} · Thanh toán: ${paymentMethod}${paymentMethod === 'INSTALLMENT' ? ` (${installmentMonths} tháng 0%)` : ''}`,
        createdBy: customerUser?.username || 'customer',
        lines: cart.map((item) => ({
          warehouseRef: deliveryMode === 'PICKUP' ? pickupBranch : item.warehouseRef,
          productRef: item.productRef,
          variantRef: item.variantRef,
          skuCode: item.skuCode,
          productNameSnapshot: item.name,
          unitCodeSnapshot: item.unitCode || 'PCS',
          qty: item.qty,
          originalUnitPrice: item.price,
          unitPrice: item.price,
          lineDiscount: 0,
          taxRate: item.taxRate ?? defaultTaxRate,
        })),
      });

      const created = res?.data || {};
      const createdOrderNo = created.orderNo || created.OrderNo || '';
      const createdGrandTotal = Number(created.grandTotal ?? created.GrandTotal ?? total);
      const selectedOption = PAYMENT_OPTIONS.find((opt) => opt.id === paymentMethod);

      // DEF-CHECKOUT-001 (Security): Tuyệt đối KHÔNG gọi POST /api/payments từ tài khoản CUSTOMER
      // (POST /api/payments yêu cầu quyền Staff 'order.orders.update').
      // Thanh toán online / VietQR được xác nhận qua Payment Webhook (HMAC) hoặc Thu ngân Admin đối soát.
      clearCart();
      setConfirmedOrder({
        orderId: created.orderId || created.OrderId || null,
        orderNo: createdOrderNo || 'SO-PENDING',
        grandTotal: createdGrandTotal,
        paymentMethod,
        paymentTitle: selectedOption?.title || paymentMethod,
        installmentMonths,
        customerName,
        customerPhone,
        deliveryMode,
        shippingAddress: deliveryMode === 'PICKUP' ? `Nhận tại chi nhánh ${pickupBranch}` : shippingAddress,
        organizationCode: activeOrg.organizationCode,
        organizationName: activeOrg.organizationName,
      });
      setFeedback({
        type: 'success',
        text:
          paymentMethod === 'COD'
            ? `Đặt hàng thành công tại ${activeOrg.organizationCode}! Mã đơn: ${createdOrderNo || 'SO-PENDING'}. Vui lòng chuẩn bị thanh toán khi nhận hàng.`
            : `Đặt hàng thành công tại ${activeOrg.organizationCode}! Mã đơn: ${createdOrderNo || 'SO-PENDING'}. Vui lòng hoàn tất thanh toán theo hướng dẫn bên dưới để đơn được xác nhận.`,
      });
    } catch (err) {
      setFeedback({
        type: 'error',
        text: err?.message
          ? `Không thể đặt hàng: ${err.message}`
          : 'Không thể đặt hàng do lỗi hệ thống hoặc kết nối. Vui lòng kiểm tra giỏ hàng và thử lại.',
      });
    } finally {
      setSubmitting(false);
    }
  };

  const handleCopyOrderNo = async () => {
    if (!confirmedOrder?.orderNo || !navigator?.clipboard) return;
    try {
      await navigator.clipboard.writeText(confirmedOrder.orderNo);
      setCopiedCode(true);
      setTimeout(() => setCopiedCode(false), 1800);
    } catch {
      // Bỏ qua nếu trình duyệt chặn clipboard
    }
  };

  if (confirmedOrder) {
    const isOnlinePayment = confirmedOrder.paymentMethod !== 'COD';
    return (
      <div className="sf-page" style={{ gap: '1.25rem' }}>
        <div className="page-header-actions">
          <div className="header-title">
            <h1 className="sf-display-title">
              {isOnlinePayment ? 'Đơn hàng đã tạo — Chờ xác nhận thanh toán' : 'Đặt hàng thành công'}
            </h1>
            <p>
              Đơn hàng đã được giữ chỗ tồn kho qua Saga tại <strong>{confirmedOrder.organizationName}</strong>.
            </p>
          </div>
          <Link to="/account" className="btn-outline">
            Xem lịch sử đơn hàng
          </Link>
        </div>

        {feedback && (
          <div className={`alert-banner ${feedback.type}`}>
            <CheckCircle size={17} /> <span>{feedback.text}</span>
          </div>
        )}

        <div className="sf-commerce-split">
          <section className="card" style={{ display: 'grid', gap: '1rem', alignContent: 'start' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
              <div>
                <div className="text-muted" style={{ fontSize: '0.8rem' }}>Mã đơn hàng</div>
                <div style={{ fontSize: '1.35rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
                  <span>{confirmedOrder.orderNo}</span>
                  <button
                    type="button"
                    className="btn-outline"
                    style={{ padding: '0.25rem 0.55rem', fontSize: '0.76rem' }}
                    onClick={handleCopyOrderNo}
                  >
                    <Copy size={13} /> {copiedCode ? 'Đã sao chép' : 'Sao chép'}
                  </button>
                </div>
              </div>
              <span
                style={{
                  display: 'inline-flex',
                  alignItems: 'center',
                  gap: 6,
                  padding: '0.35rem 0.75rem',
                  borderRadius: 999,
                  fontSize: '0.8rem',
                  fontWeight: 700,
                  background: isOnlinePayment ? 'rgba(217, 119, 6, 0.14)' : 'rgba(16, 185, 129, 0.14)',
                  color: isOnlinePayment ? '#b45309' : '#047857',
                }}
              >
                {isOnlinePayment ? <Clock size={14} /> : <CheckCircle size={14} />}
                {isOnlinePayment ? 'Chờ xác nhận thanh toán' : 'Xác nhận thanh toán COD'}
              </span>
            </div>

            <div style={{ display: 'grid', gap: '0.5rem', paddingTop: '0.75rem', borderTop: '1px solid var(--border-subtle)' }}>
              <div className="summary-row">
                <span>Người nhận</span>
                <strong>{confirmedOrder.customerName} · {confirmedOrder.customerPhone}</strong>
              </div>
              <div className="summary-row">
                <span>Địa chỉ / Nhận hàng</span>
                <strong>{confirmedOrder.shippingAddress}</strong>
              </div>
              <div className="summary-row">
                <span>Phương thức thanh toán</span>
                <strong>
                  {confirmedOrder.paymentTitle}
                  {confirmedOrder.paymentMethod === 'INSTALLMENT' ? ` (${confirmedOrder.installmentMonths} tháng 0%)` : ''}
                </strong>
              </div>
              <div className="summary-row grand-total">
                <span>Số tiền cần thanh toán</span>
                <span className="text-primary">{formatVnd(confirmedOrder.grandTotal)}</span>
              </div>
            </div>

            <div
              style={{
                padding: '0.85rem 1rem',
                borderRadius: 10,
                background: 'var(--bg-muted)',
                border: '1px solid var(--border-subtle)',
                fontSize: '0.84rem',
                lineHeight: 1.55,
                display: 'flex',
                gap: 10,
                alignItems: 'flex-start',
              }}
            >
              <ShieldCheck size={18} className="text-primary" style={{ flexShrink: 0, marginTop: 2 }} />
              <div>
                {isOnlinePayment ? (
                  <>
                    <strong>Hướng dẫn xác nhận thanh toán an toàn:</strong>
                    <div className="text-muted" style={{ marginTop: 4 }}>
                      Vui lòng chuyển khoản đúng số tiền <strong>{formatVnd(confirmedOrder.grandTotal)}</strong> với nội dung chính xác là mã đơn{' '}
                      <strong>{confirmedOrder.orderNo}</strong>. Sau khi hoàn tất, trạng thái thanh toán sẽ tự động cập nhật khi hệ thống nhận xác thực từ{' '}
                      <strong>Webhook ngân hàng/cổng thanh toán (HMAC)</strong> hoặc sau khi <strong>Thu ngân Admin</strong> đối soát giao dịch.
                    </div>
                  </>
                ) : (
                  <>
                    <strong>Thanh toán khi nhận hàng (COD):</strong>
                    <div className="text-muted" style={{ marginTop: 4 }}>
                      Đơn hàng của bạn đã được tiếp nhận và giữ chỗ tồn kho. Vui lòng giữ điện thoại để nhân viên giao hàng hoặc cửa hàng liên hệ xác nhận.
                    </div>
                  </>
                )}
              </div>
            </div>

            <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
              <button type="button" className="btn-primary" onClick={() => navigate('/account')}>
                Theo dõi đơn hàng của tôi
              </button>
              <Link to="/shop" className="btn-outline">
                Tiếp tục mua sắm
              </Link>
            </div>
          </section>

          {isOnlinePayment && (
            <aside className="sf-summary-sticky" style={{ gap: '0.9rem' }}>
              <h3 style={{ fontSize: '1.02rem', margin: 0 }}>Thanh toán chuyển khoản VietQR</h3>
              <VietQrPaymentBox
                bankBin={bankSettings.bankBin}
                bankAccountNo={bankSettings.bankAccountNo}
                bankAccountName={bankSettings.bankAccountName}
                amount={confirmedOrder.grandTotal}
                addInfo={confirmedOrder.orderNo}
                size={220}
                emptyHint="Cửa hàng đang cập nhật thông tin tài khoản VietQR. Đơn hàng đã được giữ chỗ thành công; bộ phận CSKH/Thu ngân sẽ liên hệ hướng dẫn thanh toán."
              />
            </aside>
          )}
        </div>
      </div>
    );
  }

  return (
    <form className="sf-page" style={{ gap: '1.25rem' }} onSubmit={handleCheckout}>
      <div className="page-header-actions">
        <div className="header-title">
          <h1 className="sf-display-title">Xác nhận & Thanh toán đơn hàng</h1>
          <p>
            Giữ chỗ tồn kho tự động qua Saga tại <strong>{activeOrg.organizationName}</strong>.
          </p>
        </div>
        <Link to="/cart" className="btn-outline">
          <ArrowLeft size={16} /> Quay lại giỏ hàng
        </Link>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'error' ? <AlertTriangle size={17} /> : <CheckCircle size={17} />}{' '}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="sf-commerce-split">
        {/* Left: Shipping & Payment Steps */}
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.15rem' }}>
          <section className="card" style={{ display: 'grid', gap: '1rem' }}>
            <h3 style={{ fontSize: '1.02rem', display: 'flex', alignItems: 'center', gap: 8 }}>
              <User size={18} className="text-primary" /> 1. Hình thức nhận hàng & Người nhận
            </h3>

            <div className="sf-choice-grid">
              <button
                type="button"
                className={`sf-choice-card ${deliveryMode === 'DELIVERY' ? 'active' : ''}`}
                onClick={() => setDeliveryMode('DELIVERY')}
              >
                <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontWeight: 700, fontSize: '0.88rem' }}>
                  <Truck size={16} className="text-primary" /> {deliveryLabel}
                </div>
                <small className="text-muted">
                  {freeShipThreshold === 0
                    ? 'Miễn phí 100% vận chuyển & lắp đặt tận nơi'
                    : `Miễn phí vận chuyển cho đơn từ ${formatVnd(freeShipThreshold)}`}
                </small>
              </button>

              <button
                type="button"
                className={`sf-choice-card ${deliveryMode === 'PICKUP' ? 'active' : ''}`}
                onClick={() => setDeliveryMode('PICKUP')}
              >
                <div style={{ display: 'flex', alignItems: 'center', gap: 6, fontWeight: 700, fontSize: '0.88rem' }}>
                  <Store size={16} className="text-primary" /> {pickupLabel}
                </div>
                <small className="text-muted">Miễn phí 100%, giữ sẵn hàng sau 30 phút</small>
              </button>
            </div>

            <div className="input-group-grid">
              <div className="input-field">
                <label>Họ và tên người nhận *</label>
                <input type="text" value={customerName} onChange={(e) => setCustomerName(e.target.value)} required />
              </div>
              <div className="input-field">
                <label>Số điện thoại liên hệ *</label>
                <input type="text" value={customerPhone} onChange={(e) => setCustomerPhone(e.target.value)} required />
              </div>
            </div>

            {deliveryMode === 'DELIVERY' ? (
              <>
                <div className="input-field">
                  <label>
                    <MapPin size={14} /> Địa chỉ giao hàng chi tiết *
                  </label>
                  <input type="text" value={shippingAddress} onChange={(e) => setShippingAddress(e.target.value)} required />
                </div>
                {industryCode === 'IND-APPLIANCE' && (
                  <div className="input-field">
                    <label>
                      <Wrench size={14} /> Chọn khung giờ kỹ thuật viên lắp đặt tận nhà
                    </label>
                    <select value={installWindow} onChange={(e) => setInstallWindow(e.target.value)}>
                      <option>Sáng (08:30 – 11:30)</option>
                      <option>Chiều (14:00 – 17:00)</option>
                      <option>Tối (18:00 – 20:00)</option>
                    </select>
                  </div>
                )}
              </>
            ) : (
              <div className="input-field">
                <label>
                  <Store size={14} /> Chọn Showroom giữ hàng
                </label>
                <select value={pickupBranch} onChange={(e) => setPickupBranch(e.target.value)}>
                  {(activeOrg.showrooms || []).map((br) => (
                    <option key={br.code} value={br.code}>
                      {br.name} — {br.address} ({br.hours})
                    </option>
                  ))}
                </select>
              </div>
            )}
          </section>

          <section className="card" style={{ display: 'grid', gap: '1rem' }}>
            <h3 style={{ fontSize: '1.02rem', display: 'flex', alignItems: 'center', gap: 8 }}>
              <CreditCard size={18} className="text-primary" /> 2. Phương thức thanh toán
            </h3>

            <div className="sf-choice-grid">
              {PAYMENT_OPTIONS.filter((m) => !(industryCode === 'IND-FNB' && m.id === 'INSTALLMENT')).map((m) => (
                <button
                  key={m.id}
                  type="button"
                  className={`sf-choice-card ${paymentMethod === m.id ? 'active' : ''}`}
                  onClick={() => setPaymentMethod(m.id)}
                >
                  <strong style={{ fontSize: '0.86rem' }}>{m.title}</strong>
                  <small className="text-muted">{m.desc}</small>
                </button>
              ))}
            </div>

            {paymentMethod === 'INSTALLMENT' && (
              <div className="input-field">
                <label>Chọn kỳ hạn trả góp 0% lãi suất</label>
                <select value={installmentMonths} onChange={(e) => setInstallmentMonths(Number(e.target.value))}>
                  <option value={3}>3 tháng — Mỗi tháng {formatVnd(Math.round(total / 3))}</option>
                  <option value={6}>6 tháng — Mỗi tháng {formatVnd(Math.round(total / 6))}</option>
                  <option value={12}>12 tháng — Mỗi tháng {formatVnd(Math.round(total / 12))}</option>
                </select>
              </div>
            )}
          </section>
        </div>

        {/* Right: Sticky Order Summary */}
        <aside className="sf-summary-sticky">
          <h3 style={{ fontSize: '1.02rem', margin: 0 }}>Đơn hàng ({cart.length} sản phẩm)</h3>

          <div style={{ display: 'grid', gap: '0.6rem', maxHeight: 240, overflowY: 'auto', paddingRight: 4 }}>
            {cart.map((it) => (
              <div key={it.variantRef} style={{ display: 'flex', alignItems: 'center', gap: '0.65rem', fontSize: '0.83rem' }}>
                <div className="product-img-sm" style={{ background: '#ffffff' }}>
                  {it.image ? (
                    <img src={it.image} alt="" style={{ width: '100%', height: '100%', objectFit: 'contain' }} />
                  ) : (
                    <Package size={15} />
                  )}
                </div>
                <div style={{ flex: 1, minWidth: 0 }}>
                  <div style={{ fontWeight: 600, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                    {it.name}
                  </div>
                  <small className="text-muted">SL: {it.qty}</small>
                </div>
                <strong className="tabular">{formatVnd(it.price * it.qty)}</strong>
              </div>
            ))}
          </div>

          <div style={{ display: 'grid', gap: '0.5rem', paddingTop: '0.75rem', borderTop: '1px solid var(--border-subtle)' }}>
            <div className="summary-row">
              <span>Tạm tính</span>
              <span>{formatVnd(subtotal)}</span>
            </div>
            {discount > 0 && (
              <div className="summary-row">
                <span>Voucher ({coupon})</span>
                <span className="text-success">-{formatVnd(discount)}</span>
              </div>
            )}
            <div className="summary-row">
              <span>Phí vận chuyển</span>
              <span>{shippingFee === 0 ? 'Miễn phí' : formatVnd(shippingFee)}</span>
            </div>
            <div className="summary-row">
              <span>Thuế GTGT ({defaultTaxRate}%)</span>
              <span>{formatVnd(tax)}</span>
            </div>
            <div className="summary-row grand-total">
              <span>Tổng thanh toán</span>
              <span className="text-primary">{formatVnd(total)}</span>
            </div>
          </div>

          <button type="submit" className="btn-primary" style={{ width: '100%' }} disabled={submitting || cart.length === 0}>
            {submitting ? 'Đang xử lý đơn hàng...' : 'Xác nhận đặt hàng'}
          </button>
        </aside>
      </div>
    </form>
  );
}

export default CheckoutPage;
