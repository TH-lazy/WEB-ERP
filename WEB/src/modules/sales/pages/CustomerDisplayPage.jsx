import { useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { CheckCircle2, ShoppingBag } from 'lucide-react';
import PublicPriceBoardPage from '../../pricing/pages/PublicPriceBoardPage';
import VietQrPaymentBox from '../../../components/pos/VietQrPaymentBox';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useIndustryTerminology } from '../../../context/TerminologyContext';
import './CustomerDisplay.css';

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;
export const POS_DISPLAY_CHANNEL_NAME = 'erp_elite_pos_display';

/**
 * Màn hình phụ hướng về Khách hàng (Dual-purpose Customer Display — Benchmark B3, DEF-UAT-001).
 * - Lắng nghe BroadcastChannel('erp_elite_pos_display') từ tab POS thu ngân (same-origin, 0 độ trễ).
 * - Khi IDLE -> hiển thị Bảng Giá Niêm Yết hoặc Storefront Showcase tùy ngành hàng (KHÔNG hardcode một ngành cố định).
 * - Khi đang thanh toán -> hiển thị Giỏ hàng + Tổng cộng + Mã VietQR động trên nền tương phản WCAG AAA (0 giá vốn).
 */
export default function CustomerDisplayPage() {
  const [searchParams] = useSearchParams();
  const { activeOrg } = useTenantAuth();

  const defaultOrg = searchParams.get('org') || searchParams.get('orgCode') || activeOrg?.organizationCode || '';
  const defaultTheme = searchParams.get('theme') || '';
  const defaultIndustryParam = searchParams.get('industry') || searchParams.get('industryCode') || '';

  const isDifferentOrg = Boolean(
    defaultOrg &&
    activeOrg?.organizationCode &&
    defaultOrg.trim().toUpperCase() !== String(activeOrg.organizationCode).trim().toUpperCase()
  );

  const [displayState, setDisplayState] = useState({
    mode: 'IDLE', // IDLE | CART | COMPLETED
    orgCode: defaultOrg,
    organizationId: isDifferentOrg ? '' : activeOrg?.organizationId || '',
    industryCode: defaultIndustryParam || (isDifferentOrg ? '' : activeOrg?.primaryIndustryCode || ''),
    orgName: isDifferentOrg ? '' : activeOrg?.organizationName || '',
    customerName: '',
    items: [],
    subTotal: 0,
    discountTotal: 0,
    taxAmount: 0,
    buybackTotal: 0,
    netSettlementAmount: 0,
    orderNo: '',
    vietQr: null,
  });
  const idleTimerRef = useRef(null);

  // DEF-V9-002: Cô lập hoàn toàn thuật ngữ theo ngành của cửa hàng đang hiển thị (không leak activeOrg cũ)
  const { t } = useIndustryTerminology(displayState.industryCode, displayState.organizationId);

  useEffect(() => {
    if (typeof BroadcastChannel === 'undefined') return undefined;
    const channel = new BroadcastChannel(POS_DISPLAY_CHANNEL_NAME);

    channel.onmessage = (event) => {
      const msg = event?.data;
      if (!msg || typeof msg !== 'object') return;

      if (idleTimerRef.current) {
        clearTimeout(idleTimerRef.current);
        idleTimerRef.current = null;
      }

      if (msg.type === 'IDLE') {
        setDisplayState((prev) => ({
          ...prev,
          mode: 'IDLE',
          orgCode: msg.orgCode || prev.orgCode,
          organizationId: msg.organizationId ?? prev.organizationId,
          industryCode: msg.industryCode ?? prev.industryCode,
          items: [],
          vietQr: null,
        }));
        return;
      }

      if (msg.type === 'CART_UPDATE' || msg.type === 'PAYMENT_QR') {
        const safeItems = Array.isArray(msg.items)
          ? msg.items.map((it) => ({
              id: it.id,
              name: it.name || it.productName || '',
              qty: Number(it.qty) || 0,
              unitCode: it.unitCode || 'PCS',
              unitPrice: Number(it.unitPrice) || 0,
              lineType: it.lineType || 'SALE',
              lineTotal: Number(it.lineTotal) || 0,
            }))
          : [];

        setDisplayState((prev) => ({
          mode: safeItems.length > 0 ? 'CART' : 'IDLE',
          orgCode: msg.orgCode || defaultOrg,
          organizationId: msg.organizationId ?? prev.organizationId,
          industryCode: msg.industryCode ?? prev.industryCode,
          orgName: msg.orgName || '',
          customerName: msg.customerName || 'Khách lẻ',
          items: safeItems,
          subTotal: Number(msg.subTotal) || 0,
          discountTotal: Number(msg.discountTotal) || 0,
          taxAmount: Number(msg.taxAmount) || 0,
          buybackTotal: Number(msg.buybackTotal) || 0,
          netSettlementAmount: Number(msg.netSettlementAmount) || 0,
          orderNo: msg.orderNo || '',
          vietQr: msg.vietQr || null,
        }));
        return;
      }

      if (msg.type === 'ORDER_COMPLETED') {
        setDisplayState((prev) => ({
          ...prev,
          mode: 'COMPLETED',
          orgCode: msg.orgCode || prev.orgCode,
          organizationId: msg.organizationId ?? prev.organizationId,
          industryCode: msg.industryCode ?? prev.industryCode,
          orderNo: msg.orderNo || prev.orderNo,
          netSettlementAmount: Number(msg.netSettlementAmount ?? prev.netSettlementAmount) || 0,
          vietQr: null,
        }));
        idleTimerRef.current = setTimeout(() => {
          setDisplayState((prev) => ({ ...prev, mode: 'IDLE', items: [], vietQr: null }));
        }, 10000);
      }
    };

    return () => {
      if (idleTimerRef.current) clearTimeout(idleTimerRef.current);
      channel.close();
    };
  }, [defaultOrg]);

  if (displayState.mode === 'IDLE') {
    return (
      <PublicPriceBoardPage
        overrideOrgCode={displayState.orgCode || defaultOrg}
        overrideTheme={defaultTheme}
      />
    );
  }

  if (displayState.mode === 'COMPLETED') {
    return (
      <div className="customer-display-completed">
        <CheckCircle2 size={72} color="#34d399" />
        <h1 style={{ margin: 0, fontSize: '2.4rem', fontWeight: 900 }}>CẢM ƠN QUÝ KHÁCH!</h1>
        <p style={{ fontSize: '1.25rem', margin: 0 }}>
          Đơn hàng <strong>{displayState.orderNo}</strong> đã thanh toán thành công{' '}
          <strong>{fmt(Math.abs(displayState.netSettlementAmount))}</strong>.
        </p>
        <p style={{ fontSize: '0.95rem', opacity: 0.9 }}>
          Màn hình sẽ tự động trở về chế độ hiển thị cửa hàng sau 10 giây...
        </p>
      </div>
    );
  }

  return (
    <div className="customer-display-root">
      {/* Left: Customer Cart List */}
      <div className="customer-display-panel">
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem', gap: 12, flexWrap: 'wrap' }}>
          <div>
            <div style={{ fontSize: '0.88rem', color: '#60a5fa', fontWeight: 800, textTransform: 'uppercase', letterSpacing: 1 }}>
              {displayState.orgName || displayState.orgCode}
            </div>
            <h1 style={{ margin: '0.2rem 0 0', fontSize: '1.55rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 8, color: '#ffffff' }}>
              <ShoppingBag size={22} color="#60a5fa" /> {t('display.cart.title', 'Chi tiết đơn hàng của Quý khách')}
            </h1>
          </div>
          <div style={{ textAlign: 'right', fontSize: '0.95rem', color: '#e2e8f0' }}>
            {t('crm.customer.singular', 'Khách hàng')}: <strong style={{ color: '#ffffff' }}>{displayState.customerName}</strong>
          </div>
        </div>

        <table className="customer-display-table">
          <thead>
            <tr>
              <th style={{ textAlign: 'left' }}>{t('pos.item.label', 'Sản phẩm')}</th>
              <th style={{ textAlign: 'right' }}>{t('pos.qty.label', 'SL')}</th>
              <th style={{ textAlign: 'right' }}>{t('pos.unitPrice.label', 'Đơn giá')}</th>
              <th style={{ textAlign: 'right' }}>{t('pos.lineTotal.label', 'Thành tiền')}</th>
            </tr>
          </thead>
          <tbody>
            {displayState.items.map((it, idx) => (
              <tr key={it.id || idx}>
                <td style={{ fontWeight: 600, color: '#ffffff' }}>
                  {it.lineType === 'BUYBACK' ? '[THU ĐỔI] ' : ''}
                  {it.name}
                </td>
                <td style={{ textAlign: 'right', color: '#e2e8f0' }}>
                  {it.qty} {it.unitCode}
                </td>
                <td style={{ textAlign: 'right', color: '#e2e8f0' }}>{fmt(it.unitPrice)}</td>
                <td style={{ textAlign: 'right', fontWeight: 800, color: it.lineType === 'BUYBACK' ? '#fbbf24' : '#38bdf8' }}>
                  {it.lineType === 'BUYBACK' ? `-${fmt(it.lineTotal)}` : fmt(it.lineTotal)}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Right: Summary & Dynamic VietQR */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
        <div className="customer-display-panel" style={{ gap: '0.65rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', color: '#e2e8f0' }}>
            <span>Tạm tính:</span>
            <span>{fmt(displayState.subTotal)}</span>
          </div>
          {displayState.discountTotal > 0 && (
            <div style={{ display: 'flex', justifyContent: 'space-between', color: '#4ade80' }}>
              <span>Giảm giá:</span>
              <span>-{fmt(displayState.discountTotal)}</span>
            </div>
          )}
          {displayState.taxAmount > 0 && (
            <div style={{ display: 'flex', justifyContent: 'space-between', color: '#e2e8f0' }}>
              <span>Thuế VAT:</span>
              <span>{fmt(displayState.taxAmount)}</span>
            </div>
          )}
          {displayState.buybackTotal > 0 && (
            <div style={{ display: 'flex', justifyContent: 'space-between', color: '#fbbf24' }}>
              <span>Trừ thu đổi cũ:</span>
              <span>-{fmt(displayState.buybackTotal)}</span>
            </div>
          )}
          <div
            style={{
              borderTop: '2px solid rgba(148,163,184,0.35)',
              paddingTop: '0.8rem',
              marginTop: '0.25rem',
              display: 'flex',
              justifyContent: 'space-between',
              alignItems: 'baseline',
            }}
          >
            <span style={{ fontSize: '1.05rem', fontWeight: 700, color: '#ffffff' }}>
              {displayState.netSettlementAmount < 0 ? 'CỬA HÀNG TRẢ KHÁCH' : 'TỔNG THANH TOÁN'}
            </span>
            <span style={{ fontSize: '2.05rem', fontWeight: 900, color: '#38bdf8', fontVariantNumeric: 'tabular-nums' }}>
              {fmt(Math.abs(displayState.netSettlementAmount))}
            </span>
          </div>
        </div>

        {displayState.netSettlementAmount > 0 && displayState.vietQr?.bankAccountNo && (
          <div className="customer-display-qr-shell">
            <VietQrPaymentBox
              bankBin={displayState.vietQr.bankBin}
              bankAccountNo={displayState.vietQr.bankAccountNo}
              bankAccountName={displayState.vietQr.bankAccountName}
              amount={displayState.vietQr.amount ?? displayState.netSettlementAmount}
              addInfo={displayState.vietQr.addInfo || displayState.orderNo || 'THANH TOAN POS'}
              size={240}
            />
          </div>
        )}
      </div>
    </div>
  );
}
