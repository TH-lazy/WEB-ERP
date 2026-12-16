import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowLeft, ArrowRight, Minus, Package, Plus, ShoppingCart, Tag, Trash2, Truck } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { UNIT_LABELS_VI, getIndustryStorefrontConfig } from '../industryStorefrontConfig';
import { v17Service } from '../../../services/v17Service';
import { computeCartTotalsWithPromotion } from '../../../utils/v17UiGating';
import '../StorefrontShop.css';

function CartPage() {
  const navigate = useNavigate();
  const { activeOrg, cart, updateCartQty, removeFromCart } = useTenantAuth();
  const [coupon, setCoupon] = useState('');
  const [voucherAmount, setVoucherAmount] = useState(0);
  const [shippingDiscount, setShippingDiscount] = useState(0);
  const [voucherMsg, setVoucherMsg] = useState('');

  const industryCode = activeOrg.primaryIndustryCode || 'IND-MOBILE';
  const industryCfg = getIndustryStorefrontConfig(industryCode);
  const freeShipLimit = industryCfg.freeShippingThreshold ?? 500000;

  const subtotal = cart.reduce((sum, item) => sum + Number(item.price) * Number(item.qty), 0);
  const baseShippingFee = freeShipLimit > 0 && subtotal > 0 && subtotal < freeShipLimit ? 30000 : 0;

  // V17.0/V17.2: Xác thực & tính toán Voucher + FREESHIP 100% từ Server Promotion Engine
  const applyCode = async (rawCode) => {
    const code = rawCode.trim().toUpperCase();
    setCoupon(code);
    if (!code) {
      setVoucherAmount(0);
      setShippingDiscount(0);
      setVoucherMsg('');
      return;
    }
    try {
      const res = await v17Service.evaluatePromotion({
        organizationId: activeOrg.organizationId,
        promoCode: code,
        subtotal,
        shippingFee: baseShippingFee,
        channel: 'WEB',
      });
      const data = res?.data || res || {};
      if (data.isValid || data.IsValid) {
        const disc = Number(data.discountAmount ?? data.DiscountAmount ?? 0);
        const shipDisc = Number(data.shippingDiscount ?? data.ShippingDiscount ?? 0);
        setVoucherAmount(disc);
        setShippingDiscount(shipDisc);
        const parts = [];
        if (disc > 0) parts.push(`-${formatVnd(disc)}`);
        if (shipDisc > 0) parts.push(`Freeship -${formatVnd(shipDisc)}`);
        setVoucherMsg(data.message || data.Message || `Đã áp dụng mã ${code} (${parts.join(' · ') || 'Hợp lệ'}).`);
      } else {
        setVoucherAmount(0);
        setShippingDiscount(0);
        setVoucherMsg(data.message || data.Message || 'Mã khuyến mãi không hợp lệ hoặc chưa đủ điều kiện.');
      }
    } catch (err) {
      setVoucherAmount(0);
      setShippingDiscount(0);
      setVoucherMsg(err?.message || 'Không thể kiểm tra mã khuyến mãi trên máy chủ.');
    }
  };

  const defaultTaxRate = industryCode === 'IND-FNB' || industryCode === 'IND-FASHION' || industryCode === 'IND-FOOTWEAR' || industryCode === 'IND-BEAUTY' ? 8 : 10;
  const { discount, shippingDiscount: appliedShippingDiscount, netShippingFee, tax, total } = computeCartTotalsWithPromotion({
    subtotal,
    baseShippingFee,
    discountAmount: voucherAmount,
    shippingDiscount,
    taxRatePct: defaultTaxRate,
  });
  const remainingForFreeShip = Math.max(0, freeShipLimit - subtotal);
  const freeShipPct = freeShipLimit > 0 ? Math.min(100, Math.round((subtotal / freeShipLimit) * 100)) : 100;

  return (
    <div className="sf-page" style={{ gap: '1.25rem' }}>
      <div className="page-header-actions">
        <div className="header-title">
          <h1 className="sf-display-title">
            {industryCode === 'IND-JEWELRY'
              ? `Túi chọn Chế tác (${cart.length} món)`
              : industryCode === 'IND-GROCERY'
                ? `Giỏ đi chợ của bạn (${cart.length} mặt hàng)`
                : industryCode === 'IND-FNB'
                  ? `Khay gọi món của bạn (${cart.length} món)`
                  : `Giỏ hàng của bạn (${cart.length} mặt hàng)`}
          </h1>
          <p>
            Đơn hàng được cô lập tại hệ thống <strong>{activeOrg.organizationName}</strong>.
          </p>
        </div>
        <Link to="/products" className="btn-outline">
          <ArrowLeft size={16} /> Tiếp tục chọn hàng
        </Link>
      </div>

      {/* Thanh tiến độ Freeship thông minh theo mức giá thực tế từng ngành */}
      {cart.length > 0 && (
        <div className="card" style={{ padding: '0.85rem 1.15rem', display: 'grid', gap: '0.45rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: '0.84rem', flexWrap: 'wrap', gap: '0.5rem' }}>
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontWeight: 600 }}>
              <Truck size={16} className="text-primary" />
              {freeShipLimit === 0
                ? 'Miễn phí vận chuyển & lắp đặt tận nhà cho mọi đơn Điện máy!'
                : remainingForFreeShip === 0
                  ? 'Đơn hàng của bạn đã đủ điều kiện MIỄN PHÍ vận chuyển!'
                  : `Mua thêm ${formatVnd(remainingForFreeShip)} để được Miễn phí vận chuyển (mốc ${formatVnd(freeShipLimit)})`}
            </span>
            <strong className="tabular text-primary">{freeShipPct}%</strong>
          </div>
          <div style={{ height: 6, borderRadius: 99, background: 'var(--bg-muted)', overflow: 'hidden' }}>
            <div style={{ width: `${freeShipPct}%`, height: '100%', background: 'var(--primary)', transition: 'width 200ms ease' }} />
          </div>
        </div>
      )}

      {cart.length === 0 ? (
        <div className="card empty-state">
          <ShoppingCart size={42} className="text-muted" />
          <h3>Giỏ hàng đang trống</h3>
          <p>Hãy khám phá các sản phẩm chính hãng tại {activeOrg.organizationName} để thêm vào giỏ.</p>
          <Link to="/products" className="btn-primary">
            Khám phá danh mục ngay
          </Link>
        </div>
      ) : (
        <div className="sf-commerce-split">
          {/* Left: Product Line Cards */}
          <div className="sf-cart-list">
            {cart.map((item) => (
              <div key={item.variantRef} className="sf-cart-row">
                <div className="sf-cart-thumb">
                  {item.image ? (
                    <img src={item.image} alt={item.name} />
                  ) : (
                    <Package size={24} className="text-muted" />
                  )}
                </div>

                <div>
                  <strong style={{ fontSize: '0.94rem', display: 'block', marginBottom: '0.2rem' }}>{item.name}</strong>
                  <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                    SKU: <code>{item.skuCode}</code> · ĐVT: {UNIT_LABELS_VI[item.unitCode] || item.unitCode} · Kho: {item.warehouseRef}
                  </div>
                  <div className="text-secondary tabular" style={{ fontSize: '0.84rem', marginTop: '0.25rem' }}>
                    Đơn giá: <strong>{formatVnd(item.price)}</strong>
                  </div>
                </div>

                <div className="sf-qty-stepper">
                  <button type="button" onClick={() => updateCartQty(item.variantRef, -1)} aria-label="Giảm">
                    <Minus size={14} />
                  </button>
                  <span>{item.qty}</span>
                  <button type="button" onClick={() => updateCartQty(item.variantRef, 1)} aria-label="Tăng">
                    <Plus size={14} />
                  </button>
                </div>

                <div className="tabular text-right" style={{ minWidth: 115 }}>
                  <strong style={{ fontSize: '0.98rem', color: 'var(--primary)' }}>
                    {formatVnd(item.price * item.qty)}
                  </strong>
                </div>

                <button
                  type="button"
                  className="btn-icon-sm text-error"
                  title="Xóa khỏi giỏ"
                  onClick={() => removeFromCart(item.variantRef)}
                >
                  <Trash2 size={15} />
                </button>
              </div>
            ))}
          </div>

          {/* Right: Sticky Summary & Voucher */}
          <aside className="sf-summary-sticky">
            <h3 style={{ fontSize: '1.05rem', margin: 0 }}>Tóm tắt đơn hàng</h3>

            <div>
              <div style={{ display: 'flex', gap: '0.45rem' }}>
                <input
                  type="text"
                  className="table-input"
                  style={{ flex: 1, height: '2.35rem' }}
                  placeholder="Nhập mã ưu đãi..."
                  value={coupon}
                  onChange={(e) => setCoupon(e.target.value)}
                />
                <button type="button" className="btn-outline btn-sm" style={{ height: '2.35rem' }} onClick={() => applyCode(coupon)}>
                  <Tag size={14} /> Áp dụng
                </button>
              </div>
              <div style={{ display: 'flex', gap: '0.4rem', marginTop: '0.5rem', flexWrap: 'wrap' }}>
                <button type="button" className="badge badge-primary" onClick={() => applyCode('ERP10')}>
                  + Chọn ERP10 (-10%)
                </button>
                {subtotal >= 1000000 && (
                  <button type="button" className="badge badge-info" onClick={() => applyCode('ELITE200K')}>
                    + Chọn ELITE200K (-200K)
                  </button>
                )}
              </div>
              {voucherMsg && (
                <small className="text-secondary" style={{ display: 'block', marginTop: '0.45rem', lineHeight: 1.4 }}>
                  {voucherMsg}
                </small>
              )}
            </div>

            <div style={{ display: 'grid', gap: '0.55rem', paddingTop: '0.5rem', borderTop: '1px solid var(--border-subtle)' }}>
              <div className="summary-row">
                <span>Tạm tính ({cart.length} món)</span>
                <span>{formatVnd(subtotal)}</span>
              </div>
              <div className="summary-row">
                <span>Chiết khấu Voucher</span>
                <span className="text-success">-{formatVnd(discount)}</span>
              </div>
              {baseShippingFee > 0 && (
                <div className="summary-row">
                  <span>Phí vận chuyển dự kiến</span>
                  <span>{formatVnd(netShippingFee)}</span>
                </div>
              )}
              {appliedShippingDiscount > 0 && (
                <div className="summary-row">
                  <span>Ưu đãi Miễn phí vận chuyển (FREESHIP)</span>
                  <span className="text-success">-{formatVnd(appliedShippingDiscount)}</span>
                </div>
              )}
              <div className="summary-row">
                <span>Thuế GTGT tạm tính ({defaultTaxRate}%)</span>
                <span>{formatVnd(tax)}</span>
              </div>
              <div className="summary-row grand-total">
                <span>Tổng giá trị dự kiến</span>
                <span className="text-primary">{formatVnd(total)}</span>
              </div>
            </div>

            <button
              type="button"
              className="btn-primary"
              style={{ width: '100%' }}
              onClick={() => navigate('/checkout', { state: { coupon: coupon.trim().toUpperCase(), discount, shippingDiscount: appliedShippingDiscount, shippingFee: netShippingFee, subtotal, tax, total } })}
            >
              Tiến hành đặt hàng <ArrowRight size={17} />
            </button>
          </aside>
        </div>
      )}
    </div>
  );
}

export default CartPage;
