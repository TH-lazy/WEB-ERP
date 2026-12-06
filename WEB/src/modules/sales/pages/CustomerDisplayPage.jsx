import { useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { CheckCircle2, ShoppingBag } from 'lucide-react';
import PublicPriceBoardPage from '../../pricing/pages/PublicPriceBoardPage';
import VietQrPaymentBox from '../../../components/pos/VietQrPaymentBox';

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;
export const POS_DISPLAY_CHANNEL_NAME = 'erp_elite_pos_display';

/**
 * Màn hình phụ hướng về Khách hàng (Dual-purpose Customer Display — Benchmark B3, AC-P11).
 * - Lắng nghe BroadcastChannel('erp_elite_pos_display') từ tab POS thu ngân (same-origin, 0 độ trễ).
 * - Khi IDLE (hoặc sau 10 giây kể từ khi hoàn tất đơn) -> tự động hiển thị Bảng Giá Niêm Yết TV (/price-board).
 * - Khi đang thanh toán -> hiển thị Giỏ hàng + Tổng cộng + Mã VietQR động (TUYỆT ĐỐI 0 giá vốn/biên lợi nhuận).
 */
export default function CustomerDisplayPage() {
  const [searchParams] = useSearchParams();
  const defaultOrg = searchParams.get('org') || searchParams.get('orgCode') || 'STORE-JEWELRY';
  const defaultTheme = searchParams.get('theme') || '';

  const [displayState, setDisplayState] = useState({
    mode: 'IDLE', // IDLE | CART | COMPLETED
    orgCode: defaultOrg,
    orgName: '',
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
        setDisplayState((prev) => ({ ...prev, mode: 'IDLE', items: [], vietQr: null }));
        return;
      }

      if (msg.type === 'CART_UPDATE' || msg.type === 'PAYMENT_QR') {
        // Strict sanitization: only accept public customer-facing fields (NEVER cost/margin)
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

        setDisplayState({
          mode: safeItems.length > 0 ? 'CART' : 'IDLE',
          orgCode: msg.orgCode || defaultOrg,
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
        });
        return;
      }

      if (msg.type === 'ORDER_COMPLETED') {
        setDisplayState((prev) => ({
          ...prev,
          mode: 'COMPLETED',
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
      <div
        style={{
          minHeight: '100vh',
          background: 'linear-gradient(135deg, #064e3b 0%, #065f46 100%)',
          color: '#ecfdf5',
          display: 'flex',
          flexDirection: 'column',
          alignItems: 'center',
          justifyContent: 'center',
          padding: '2rem',
          textAlign: 'center',
          gap: '1rem',
        }}
      >
        <CheckCircle2 size={72} color="#34d399" />
        <h1 style={{ margin: 0, fontSize: '2.4rem', fontWeight: 900 }}>CẢM ƠN QUÝ KHÁCH!</h1>
        <p style={{ fontSize: '1.25rem', margin: 0 }}>
          Đơn hàng <strong>{displayState.orderNo}</strong> đã thanh toán thành công{' '}
          <strong>{fmt(Math.abs(displayState.netSettlementAmount))}</strong>.
        </p>
        <p style={{ fontSize: '0.95rem', opacity: 0.85 }}>
          Màn hình sẽ tự động trở về Bảng Giá Niêm Yết sau 10 giây...
        </p>
      </div>
    );
  }

  return (
    <div
      style={{
        minHeight: '100vh',
        background: '#0f172a',
        color: '#f8fafc',
        padding: '1.5rem 2rem',
        display: 'grid',
        gridTemplateColumns: 'minmax(0, 1.6fr) minmax(300px, 1fr)',
        gap: '1.5rem',
        fontFamily: 'system-ui, -apple-system, Segoe UI, Roboto, sans-serif',
      }}
    >
      {/* Left: Customer Cart List */}
      <div
        style={{
          background: 'rgba(255,255,255,0.04)',
          border: '1px solid rgba(148,163,184,0.2)',
          borderRadius: 16,
          padding: '1.25rem',
          display: 'flex',
          flexDirection: 'column',
        }}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem' }}>
          <div>
            <div style={{ fontSize: '0.85rem', color: '#60a5fa', fontWeight: 700, textTransform: 'uppercase' }}>
              {displayState.orgName || displayState.orgCode}
            </div>
            <h1 style={{ margin: '0.15rem 0 0', fontSize: '1.5rem', display: 'flex', alignItems: 'center', gap: 8 }}>
              <ShoppingBag size={22} /> Giỏ hàng của Quý khách
            </h1>
          </div>
          <div style={{ textAlign: 'right', fontSize: '0.9rem', color: '#cbd5e1' }}>
            Khách hàng: <strong>{displayState.customerName}</strong>
          </div>
        </div>

        <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: '1rem' }}>
          <thead>
            <tr style={{ borderBottom: '1px solid rgba(148,163,184,0.25)', color: '#94a3b8' }}>
              <th style={{ textAlign: 'left', padding: '0.6rem 0.5rem' }}>Sản phẩm</th>
              <th style={{ textAlign: 'right', padding: '0.6rem 0.5rem' }}>SL</th>
              <th style={{ textAlign: 'right', padding: '0.6rem 0.5rem' }}>Đơn giá</th>
              <th style={{ textAlign: 'right', padding: '0.6rem 0.5rem' }}>Thành tiền</th>
            </tr>
          </thead>
          <tbody>
            {displayState.items.map((it, idx) => (
              <tr key={it.id || idx} style={{ borderBottom: '1px dashed rgba(148,163,184,0.2)' }}>
                <td style={{ padding: '0.75rem 0.5rem', fontWeight: 600 }}>
                  {it.lineType === 'BUYBACK' ? '[THU MUA] ' : ''}
                  {it.name}
                </td>
                <td style={{ textAlign: 'right', padding: '0.75rem 0.5rem' }}>
                  {it.qty} {it.unitCode}
                </td>
                <td style={{ textAlign: 'right', padding: '0.75rem 0.5rem' }}>{fmt(it.unitPrice)}</td>
                <td style={{ textAlign: 'right', padding: '0.75rem 0.5rem', fontWeight: 800, color: it.lineType === 'BUYBACK' ? '#fbbf24' : '#38bdf8' }}>
                  {it.lineType === 'BUYBACK' ? `-${fmt(it.lineTotal)}` : fmt(it.lineTotal)}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Right: Summary & Dynamic VietQR */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
        <div
          style={{
            background: 'rgba(255,255,255,0.05)',
            border: '1px solid rgba(148,163,184,0.2)',
            borderRadius: 16,
            padding: '1.25rem',
            display: 'flex',
            flexDirection: 'column',
            gap: '0.6rem',
          }}
        >
          <div style={{ display: 'flex', justifyContent: 'space-between', color: '#cbd5e1' }}>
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
            <div style={{ display: 'flex', justifyContent: 'space-between', color: '#cbd5e1' }}>
              <span>Thuế VAT:</span>
              <span>{fmt(displayState.taxAmount)}</span>
            </div>
          )}
          {displayState.buybackTotal > 0 && (
            <div style={{ display: 'flex', justifyContent: 'space-between', color: '#fbbf24' }}>
              <span>Trừ thu mua cũ:</span>
              <span>-{fmt(displayState.buybackTotal)}</span>
            </div>
          )}
          <div
            style={{
              borderTop: '2px solid rgba(148,163,184,0.3)',
              paddingTop: '0.75rem',
              marginTop: '0.25rem',
              display: 'flex',
              justifyContent: 'space-between',
              alignItems: 'baseline',
            }}
          >
            <span style={{ fontSize: '1.05rem', fontWeight: 700 }}>
              {displayState.netSettlementAmount < 0 ? 'CỬA HÀNG TRẢ KHÁCH' : 'TỔNG THANH TOÁN'}
            </span>
            <span style={{ fontSize: '2rem', fontWeight: 900, color: '#38bdf8' }}>
              {fmt(Math.abs(displayState.netSettlementAmount))}
            </span>
          </div>
        </div>

        {displayState.netSettlementAmount > 0 && displayState.vietQr?.bankAccountNo && (
          <VietQrPaymentBox
            bankBin={displayState.vietQr.bankBin}
            bankAccountNo={displayState.vietQr.bankAccountNo}
            bankAccountName={displayState.vietQr.bankAccountName}
            amount={displayState.vietQr.amount ?? displayState.netSettlementAmount}
            addInfo={displayState.vietQr.addInfo || displayState.orderNo || 'THANH TOAN POS'}
            size={240}
          />
        )}
      </div>
    </div>
  );
}
