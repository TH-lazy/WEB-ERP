import { useState } from 'react';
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
  PhoneCall,
  Store,
  Truck,
  User,
  Wrench,
} from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { getIndustryStorefrontConfig } from '../industryStorefrontConfig';
import '../StorefrontShop.css';

const PREFERRED_PAYMENT_OPTIONS = [
  {
    id: 'COD',
    title: 'Thanh toán khi nhận hàng (COD)',
    desc: 'Kiểm tra hàng rồi thanh toán tiền mặt cho đơn vị giao hàng',
  },
  {
    id: 'BANK_TRANSFER_AFTER_CONFIRM',
    title: 'Chuyển khoản VietQR tự động đối soát',
    desc: 'Quét mã VietQR để hệ thống tự động đối soát giao dịch ngay lập tức',
  },
  {
    id: 'VNPAY',
    title: 'Cổng thanh toán VNPay (ATM / Visa / QR)',
    desc: 'Thanh toán trực tuyến an toàn qua cổng VNPay (Sandbox / Live)',
  },
  {
    id: 'MOMO',
    title: 'Ví điện tử MoMo',
    desc: 'Thanh toán nhanh bằng ứng dụng Ví MoMo có xác thực HMAC',
  },
  {
    id: 'PAY_AT_STORE',
    title: 'Thanh toán trực tiếp tại cửa hàng',
    desc: 'Giữ hàng và thanh toán trực tiếp khi đến nhận tại Showroom',
  },
  {
    id: 'INSTALLMENT_CONSULT',
    title: 'Cần tư vấn trả góp',
    desc: 'Nhân viên gọi tư vấn phương án trả góp 3 / 6 / 12 tháng phù hợp',
  },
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

  const [customerName, setCustomerName] = useState(customerUser?.displayName || '');
  const [customerPhone, setCustomerPhone] = useState(customerUser?.phoneNumber || customerUser?.phone || '');
  const [shippingAddress, setShippingAddress] = useState('');
  const [pickupBranch, setPickupBranch] = useState(activeOrg.showrooms?.[0]?.code || 'HCM-MAIN');
  const [installWindow, setInstallWindow] = useState('Sáng (08:30 – 11:30)');
  const [paymentMethod, setPaymentMethod] = useState('COD');
  const [installmentMonths, setInstallmentMonths] = useState(6);
  const [customerNote, setCustomerNote] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [submittedOrder, setSubmittedOrder] = useState(null);
  const [copiedCode, setCopiedCode] = useState(false);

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
      ? 'Nhận & Kiểm định tại Showroom'
      : 'Nhận tại Showroom (Click & Collect)';

  const handleCheckout = async (e) => {
    e.preventDefault();
    if (cart.length === 0) return;
    setSubmitting(true);
    setFeedback(null);
    try {
      const selectedOption = PREFERRED_PAYMENT_OPTIONS.find((opt) => opt.id === paymentMethod);
      const extraIndustryNote =
        industryCode === 'IND-APPLIANCE' && deliveryMode === 'DELIVERY'
          ? ` · Khung giờ lắp đặt: ${installWindow}`
          : '';
      const noteParts = [
        deliveryMode === 'PICKUP' ? pickupLabel : deliveryLabel,
        extraIndustryNote ? extraIndustryNote.replace(/^ · /, '') : '',
        `Thanh toán dự kiến: ${selectedOption?.title || paymentMethod}${paymentMethod === 'INSTALLMENT_CONSULT' ? ` (${installmentMonths} tháng)` : ''}`,
        customerNote.trim() ? `Ghi chú khách: ${customerNote.trim()}` : '',
      ].filter(Boolean);

      // ERP-SPEC-004: Khách hàng gửi yêu cầu đặt hàng (Channel = WEB -> OrderStatus = PENDING_CONFIRMATION).
      // TUYỆT ĐỐI KHÔNG gọi POST /api/payments và KHÔNG yêu cầu khách tự chuyển khoản ngay trên Checkout.
      const res = await orderService.createOrder({
        channel: 'WEB',
        organizationId: activeOrg.organizationId,
        warehouseRef:
          deliveryMode === 'PICKUP'
            ? pickupBranch
            : cart[0]?.warehouseRef || activeOrg.showrooms?.[0]?.code || 'HCM-MAIN',
        customerName: customerName.trim(),
        customerPhone: customerPhone.trim(),
        shippingAddress: deliveryMode === 'PICKUP' ? `Nhận tại chi nhánh ${pickupBranch}` : shippingAddress.trim(),
        promotionCode: coupon || null,
        orderDiscountAmount: discount,
        shippingFee,
        preferredPaymentMethod: paymentMethod,
        notes: noteParts.join(' · '),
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
      const createdOrderNo = created.orderNo || created.OrderNo || 'SO-PENDING';
      const createdGrandTotal = Number(created.grandTotal ?? created.GrandTotal ?? total);

      clearCart();
      setSubmittedOrder({
        orderId: created.orderId || created.OrderId || null,
        orderNo: createdOrderNo,
        status: created.status || created.orderStatus || 'PENDING_CONFIRMATION',
        grandTotal: createdGrandTotal,
        paymentMethod,
        paymentTitle: selectedOption?.title || paymentMethod,
        installmentMonths,
        customerName: customerName.trim(),
        customerPhone: customerPhone.trim(),
        shippingAddress: deliveryMode === 'PICKUP' ? `Nhận tại chi nhánh ${pickupBranch}` : shippingAddress.trim(),
        organizationCode: activeOrg.organizationCode,
        organizationName: activeOrg.organizationName,
        hotline: activeOrg.hotline || '',
      });
      setFeedback({
        type: 'success',
        text: `Đã tiếp nhận yêu cầu đặt hàng ${createdOrderNo} tại ${activeOrg.organizationName}. Nhân viên bán hàng sẽ sớm gọi điện xác nhận với bạn.`,
      });
    } catch (err) {
      setFeedback({
        type: 'error',
        text: err?.message
          ? `Không thể gửi yêu cầu đặt hàng: ${err.message}`
          : 'Không thể gửi yêu cầu đặt hàng do lỗi hệ thống hoặc kết nối. Vui lòng thử lại.',
      });
    } finally {
      setSubmitting(false);
    }
  };

  const handleCopyOrderNo = async () => {
    if (!submittedOrder?.orderNo || !navigator?.clipboard) return;
    try {
      await navigator.clipboard.writeText(submittedOrder.orderNo);
      setCopiedCode(true);
      setTimeout(() => setCopiedCode(false), 1800);
    } catch {
      // Ignore clipboard denial
    }
  };

  if (submittedOrder) {
    return (
      <div className="sf-page" style={{ gap: '1.25rem', maxWidth: 820, margin: '0 auto' }}>
        <div className="page-header-actions">
          <div className="header-title">
            <h1 className="sf-display-title">Đã tiếp nhận yêu cầu đặt hàng</h1>
            <p>
              Đơn hàng của bạn đã được chuyển tới bộ phận bán hàng <strong>{submittedOrder.organizationName}</strong>.
            </p>
          </div>
          <Link to="/account" className="btn-outline">
            Theo dõi đơn hàng
          </Link>
        </div>

        {feedback && (
          <div className={`alert-banner ${feedback.type}`}>
            <CheckCircle size={17} /> <span>{feedback.text}</span>
          </div>
        )}

        <section className="card" style={{ display: 'grid', gap: '1.1rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
            <div>
              <div className="text-muted" style={{ fontSize: '0.8rem' }}>Mã yêu cầu đơn hàng</div>
              <div style={{ fontSize: '1.4rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8 }}>
                <span>{submittedOrder.orderNo}</span>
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
            <span className="badge badge-warning" style={{ fontSize: '0.82rem', padding: '0.4rem 0.8rem' }}>
              <Clock size={14} /> Chờ cửa hàng xác nhận
            </span>
          </div>

          <div style={{ display: 'grid', gap: '0.55rem', paddingTop: '0.75rem', borderTop: '1px solid var(--border-subtle)' }}>
            <div className="summary-row">
              <span>Người nhận</span>
              <strong>{submittedOrder.customerName} · {submittedOrder.customerPhone}</strong>
            </div>
            <div className="summary-row">
              <span>Địa chỉ / Nhận hàng</span>
              <strong>{submittedOrder.shippingAddress}</strong>
            </div>
            <div className="summary-row">
              <span>Phương thức thanh toán dự kiến</span>
              <strong>
                {submittedOrder.paymentTitle}
                {submittedOrder.paymentMethod === 'INSTALLMENT_CONSULT' ? ` (${submittedOrder.installmentMonths} tháng)` : ''}
              </strong>
            </div>
            <div className="summary-row grand-total">
              <span>Tổng giá trị dự kiến</span>
              <span className="text-primary">{formatVnd(submittedOrder.grandTotal)}</span>
            </div>
          </div>

          <div
            style={{
              padding: '0.9rem 1rem',
              borderRadius: 10,
              background: 'var(--bg-muted)',
              border: '1px solid var(--border-subtle)',
              fontSize: '0.85rem',
              lineHeight: 1.55,
              display: 'flex',
              gap: 10,
              alignItems: 'flex-start',
            }}
          >
            <PhoneCall size={18} className="text-primary" style={{ flexShrink: 0, marginTop: 2 }} />
            <div>
              <strong>Bước tiếp theo:</strong>
              <div className="text-muted" style={{ marginTop: 4 }}>
                Đơn hàng của bạn đã được chuyển tới bộ phận bán hàng. Nhân viên sẽ gọi điện xác nhận tồn kho, lịch giao hàng và phương thức thanh toán trước khi xử lý &amp; giao hàng. Bạn <strong>chưa cần thanh toán</strong> ở bước này và có thể hủy yêu cầu bất cứ lúc nào trong mục <strong>Lịch sử đơn hàng</strong> trước khi cửa hàng xác nhận.
                {submittedOrder.hotline ? ` Hotline hỗ trợ: ${submittedOrder.hotline}.` : ''}
              </div>
            </div>
          </div>

          <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
            <button type="button" className="btn-primary" onClick={() => navigate('/account')}>
              Theo dõi đơn hàng của tôi
            </button>
            <Link to="/products" className="btn-outline">
              Tiếp tục mua sắm
            </Link>
          </div>
        </section>
      </div>
    );
  }

  return (
    <form className="sf-page" style={{ gap: '1.25rem' }} onSubmit={handleCheckout}>
      <div className="page-header-actions">
        <div className="header-title">
          <h1 className="sf-display-title">Gửi yêu cầu đặt hàng</h1>
          <p>
            Đơn hàng sẽ được gửi về bộ phận bán hàng <strong>{activeOrg.organizationName}</strong> để nhân viên gọi xác nhận trước khi xử lý &amp; thanh toán.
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
        {/* Left: Shipping & Preferred Payment */}
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.15rem' }}>
          <section className="card" style={{ display: 'grid', gap: '1rem' }}>
            <h3 style={{ fontSize: '1.02rem', display: 'flex', alignItems: 'center', gap: 8 }}>
              <User size={18} className="text-primary" /> 1. Hình thức nhận hàng &amp; Thông tin liên hệ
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
                <small className="text-muted">Nhân viên xác nhận &amp; chuẩn bị sẵn hàng tại chi nhánh</small>
              </button>
            </div>

            <div className="input-group-grid">
              <div className="input-field">
                <label>Họ và tên người nhận *</label>
                <input
                  type="text"
                  value={customerName}
                  onChange={(e) => setCustomerName(e.target.value)}
                  placeholder="Nhập họ tên người nhận"
                  required
                />
              </div>
              <div className="input-field">
                <label>Số điện thoại để nhân viên gọi xác nhận *</label>
                <input
                  type="text"
                  value={customerPhone}
                  onChange={(e) => setCustomerPhone(e.target.value)}
                  placeholder="0909123456"
                  required
                />
              </div>
            </div>

            {deliveryMode === 'DELIVERY' ? (
              <>
                <div className="input-field">
                  <label>
                    <MapPin size={14} /> Địa chỉ giao hàng chi tiết *
                  </label>
                  <input
                    type="text"
                    value={shippingAddress}
                    onChange={(e) => setShippingAddress(e.target.value)}
                    placeholder="Số nhà, đường, phường/xã, quận/huyện, tỉnh/thành..."
                    required
                  />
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

            <div className="input-field">
              <label>Ghi chú thêm cho cửa hàng (tùy chọn)</label>
              <input
                type="text"
                value={customerNote}
                onChange={(e) => setCustomerNote(e.target.value)}
                placeholder="Ví dụ: Cần xuất hóa đơn VAT công ty, gọi trước 30 phút khi giao..."
              />
            </div>
          </section>

          <section className="card" style={{ display: 'grid', gap: '1rem' }}>
            <div>
              <h3 style={{ fontSize: '1.02rem', display: 'flex', alignItems: 'center', gap: 8, margin: 0 }}>
                <CreditCard size={18} className="text-primary" /> 2. Phương thức thanh toán dự kiến
              </h3>
              <p className="text-muted" style={{ fontSize: '0.82rem', marginTop: 4 }}>
                Nhân viên sẽ xác nhận lại hình thức thanh toán phù hợp khi liên hệ. Bạn chưa cần chuyển khoản ngay tại bước này.
              </p>
            </div>

            <div className="sf-choice-grid">
              {PREFERRED_PAYMENT_OPTIONS.filter((m) => !(industryCode === 'IND-FNB' && m.id === 'INSTALLMENT_CONSULT')).map((m) => (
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

            {paymentMethod === 'INSTALLMENT_CONSULT' && (
              <div className="input-field">
                <label>Kỳ hạn trả góp mong muốn tư vấn</label>
                <select value={installmentMonths} onChange={(e) => setInstallmentMonths(Number(e.target.value))}>
                  <option value={3}>3 tháng — Dự kiến {formatVnd(Math.round(total / 3))}/tháng</option>
                  <option value={6}>6 tháng — Dự kiến {formatVnd(Math.round(total / 6))}/tháng</option>
                  <option value={12}>12 tháng — Dự kiến {formatVnd(Math.round(total / 12))}/tháng</option>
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
              <span>Phí vận chuyển dự kiến</span>
              <span>{shippingFee === 0 ? 'Miễn phí' : formatVnd(shippingFee)}</span>
            </div>
            <div className="summary-row">
              <span>Thuế GTGT ({defaultTaxRate}%)</span>
              <span>{formatVnd(tax)}</span>
            </div>
            <div className="summary-row grand-total">
              <span>Tổng giá trị dự kiến</span>
              <span className="text-primary">{formatVnd(total)}</span>
            </div>
          </div>

          <button type="submit" className="btn-primary" style={{ width: '100%' }} disabled={submitting || cart.length === 0}>
            {submitting ? 'Đang gửi yêu cầu...' : 'Gửi yêu cầu đặt hàng'}
          </button>
        </aside>
      </div>
    </form>
  );
}

export default CheckoutPage;
