import { useState } from 'react';
import { Printer, X } from 'lucide-react';

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;

/**
 * Modal in Hóa đơn K80 (Bán lẻ) & Giấy Đảm Bảo Vàng/Trang Sức A5 (IMP-UX-003).
 * Dùng @media print ẩn toàn bộ shell quản trị và chỉ in #erp-print-area.
 */
export default function ReceiptPrintModal({
  isOpen,
  onClose,
  receiptData,
  defaultTemplate = 'K80_RETAIL', // K80_RETAIL | A5_GOLD_GUARANTEE
}) {
  const [template, setTemplate] = useState(defaultTemplate);

  if (!isOpen || !receiptData) return null;

  const {
    orgName = 'ERP ELITE STORE',
    orgAddress = '',
    orgHotline = '',
    orderNo = '',
    createdAt = new Date().toLocaleString('vi-VN'),
    cashier = '',
    customer = null,
    lines = [],
    subTotal = 0,
    discountTotal = 0,
    taxAmount = 0,
    grandTotal = 0,
    buybackTotal = 0,
    netSettlementAmount = grandTotal,
    payments = [],
    changeAmount = 0,
  } = receiptData;

  const isA5 = template === 'A5_GOLD_GUARANTEE';

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label="In hóa đơn bán hàng"
      style={{
        position: 'fixed',
        inset: 0,
        zIndex: 1200,
        background: 'rgba(15, 23, 42, 0.65)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        padding: '1rem',
      }}
    >
      <style>{`
        @media print {
          body * { visibility: hidden !important; }
          #erp-print-area, #erp-print-area * { visibility: visible !important; }
          #erp-print-area {
            position: fixed !important;
            left: 0 !important;
            top: 0 !important;
            width: ${isA5 ? '148mm' : '80mm'} !important;
            padding: 8mm !important;
            background: #fff !important;
            color: #000 !important;
            box-shadow: none !important;
            border: none !important;
          }
        }
      `}</style>

      <div
        className="card"
        style={{
          width: '100%',
          maxWidth: isA5 ? 740 : 440,
          maxHeight: '92vh',
          overflowY: 'auto',
          padding: '1rem',
          borderRadius: 14,
        }}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: '0.75rem' }}>
          <div style={{ display: 'flex', gap: 6 }}>
            <button
              type="button"
              className={template === 'K80_RETAIL' ? 'btn-primary' : 'btn-secondary'}
              onClick={() => setTemplate('K80_RETAIL')}
              style={{ fontSize: '0.8rem' }}
            >
              Khổ K80 (Bill nhiệt)
            </button>
            <button
              type="button"
              className={template === 'A5_GOLD_GUARANTEE' ? 'btn-primary' : 'btn-secondary'}
              onClick={() => setTemplate('A5_GOLD_GUARANTEE')}
              style={{ fontSize: '0.8rem' }}
            >
              Khổ A5 (Giấy Đảm Bảo Vàng)
            </button>
          </div>
          <div style={{ display: 'flex', gap: 6 }}>
            <button
              type="button"
              className="btn-primary"
              onClick={() => window.print()}
              style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.82rem' }}
            >
              <Printer size={15} /> In ngay
            </button>
            <button type="button" className="btn-secondary" onClick={onClose} style={{ padding: '0.35rem 0.55rem' }}>
              <X size={16} />
            </button>
          </div>
        </div>

        <div
          id="erp-print-area"
          style={{
            background: '#ffffff',
            color: '#111827',
            border: '1px solid #cbd5e1',
            borderRadius: 8,
            padding: isA5 ? '1.25rem' : '0.9rem',
            fontFamily: isA5 ? 'Georgia, serif' : 'monospace, sans-serif',
            fontSize: isA5 ? '0.86rem' : '0.8rem',
            lineHeight: 1.45,
          }}
        >
          <div style={{ textAlign: 'center', borderBottom: '1px dashed #94a3b8', paddingBottom: 8, marginBottom: 10 }}>
            <div style={{ fontWeight: 800, fontSize: isA5 ? '1.15rem' : '0.98rem', textTransform: 'uppercase' }}>
              {orgName}
            </div>
            {orgAddress && <div style={{ fontSize: '0.76rem' }}>{orgAddress}</div>}
            {orgHotline && <div style={{ fontSize: '0.76rem' }}>Hotline: {orgHotline}</div>}
            <div style={{ fontWeight: 700, marginTop: 6, fontSize: isA5 ? '1rem' : '0.88rem' }}>
              {isA5 ? 'GIẤY ĐẢM BẢO VÀNG / HÓA ĐƠN MUA BÁN' : 'HÓA ĐƠN BÁN HÀNG (POS)'}
            </div>
            <div style={{ fontSize: '0.75rem' }}>
              Số phiếu: <strong>{orderNo || 'N/A'}</strong> · {createdAt}
            </div>
          </div>

          <div style={{ marginBottom: 10, fontSize: '0.78rem' }}>
            <div>
              <strong>Khách hàng:</strong> {customer?.fullName || customer?.FullName || 'Khách lẻ'}
              {customer?.phone || customer?.Phone ? ` — SĐT: ${customer.phone || customer.Phone}` : ''}
            </div>
            {(customer?.identityNo || customer?.IdentityNo) && (
              <div>
                <strong>CCCD/CMND:</strong> {customer.identityNo || customer.IdentityNo}
                {customer?.identityIssuedDate || customer?.IdentityIssuedDate
                  ? ` (Cấp: ${String(customer.identityIssuedDate || customer.IdentityIssuedDate).slice(0, 10)})`
                  : ''}
              </div>
            )}
            {(customer?.permanentAddress || customer?.PermanentAddress || customer?.addressLine || customer?.AddressLine) && (
              <div>
                <strong>Địa chỉ:</strong>{' '}
                {customer.permanentAddress || customer.PermanentAddress || customer.addressLine || customer.AddressLine}
              </div>
            )}
            {cashier && <div><strong>Thu ngân:</strong> {cashier}</div>}
          </div>

          <table style={{ width: '100%', borderCollapse: 'collapse', marginBottom: 10, fontSize: '0.76rem' }}>
            <thead>
              <tr style={{ borderTop: '1px solid #334155', borderBottom: '1px solid #334155' }}>
                <th style={{ textAlign: 'left', padding: '4px 2px' }}>Hàng hóa</th>
                {isA5 && <th style={{ textAlign: 'right', padding: '4px 2px' }}>TLT / TLH / TLV</th>}
                <th style={{ textAlign: 'right', padding: '4px 2px' }}>SL</th>
                <th style={{ textAlign: 'right', padding: '4px 2px' }}>Đơn giá</th>
                {isA5 && <th style={{ textAlign: 'right', padding: '4px 2px' }}>Công/Phí</th>}
                <th style={{ textAlign: 'right', padding: '4px 2px' }}>Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              {lines.map((ln, idx) => (
                <tr key={ln.id || idx} style={{ borderBottom: '1px dashed #cbd5e1' }}>
                  <td style={{ padding: '4px 2px' }}>
                    <strong>{ln.lineType === 'BUYBACK' ? '[THU MUA] ' : ''}{ln.productName}</strong>
                    {ln.goldPurityPercent ? <div style={{ fontSize: '0.7rem' }}>Tuổi: {ln.goldPurityPercent}%</div> : null}
                  </td>
                  {isA5 && (
                    <td style={{ textAlign: 'right', padding: '4px 2px' }}>
                      {ln.totalWeight != null
                        ? `${ln.totalWeight} / ${ln.stoneWeight ?? 0} / ${ln.goldWeight ?? ln.qty} ${ln.unitCode}`
                        : `${ln.qty} ${ln.unitCode}`}
                    </td>
                  )}
                  <td style={{ textAlign: 'right', padding: '4px 2px' }}>
                    {ln.qty} {ln.unitCode}
                  </td>
                  <td style={{ textAlign: 'right', padding: '4px 2px' }}>{fmt(ln.unitPrice)}</td>
                  {isA5 && (
                    <td style={{ textAlign: 'right', padding: '4px 2px' }}>
                      {fmt((Number(ln.laborFee) || 0) + (Number(ln.stoneFee) || 0) + (Number(ln.craftFee) || 0) + (Number(ln.prepFee) || 0))}
                    </td>
                  )}
                  <td style={{ textAlign: 'right', padding: '4px 2px', fontWeight: 700 }}>
                    {ln.lineType === 'BUYBACK' ? `-${fmt(ln.lineTotal)}` : fmt(ln.lineTotal)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>

          <div style={{ borderTop: '1px solid #334155', paddingTop: 6, fontSize: '0.8rem', display: 'flex', flexDirection: 'column', gap: 3 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <span>Tổng tiền hàng bán:</span>
              <strong>{fmt(subTotal || grandTotal)}</strong>
            </div>
            {discountTotal > 0 && (
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span>Chiết khấu:</span>
                <span>-{fmt(discountTotal)}</span>
              </div>
            )}
            {taxAmount > 0 && (
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span>Thuế VAT:</span>
                <span>{fmt(taxAmount)}</span>
              </div>
            )}
            {buybackTotal > 0 && (
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span>Tổng thu mua / đổi cũ:</span>
                <span>-{fmt(buybackTotal)}</span>
              </div>
            )}
            <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.95rem', fontWeight: 800, marginTop: 4 }}>
              <span>{netSettlementAmount < 0 ? 'CỬA HÀNG CHI TRẢ KHÁCH:' : 'KHÁCH THANH TOÁN:'}</span>
              <span>{fmt(Math.abs(netSettlementAmount))}</span>
            </div>
            {payments.length > 0 && (
              <div style={{ marginTop: 4, fontSize: '0.75rem', borderTop: '1px dashed #cbd5e1', paddingTop: 4 }}>
                {payments.map((p, i) => (
                  <div key={i} style={{ display: 'flex', justifyContent: 'space-between' }}>
                    <span>Phương thức ({p.method}):</span>
                    <span>{fmt(p.amount)}</span>
                  </div>
                ))}
                {changeAmount > 0 && (
                  <div style={{ display: 'flex', justifyContent: 'space-between', fontWeight: 700 }}>
                    <span>Tiền thối lại:</span>
                    <span>{fmt(changeAmount)}</span>
                  </div>
                )}
              </div>
            )}
          </div>

          {isA5 && (
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, marginTop: 22, textAlign: 'center', fontSize: '0.78rem' }}>
              <div>
                <strong>KHÁCH HÀNG</strong>
                <div style={{ fontSize: '0.7rem', color: '#64748b' }}>(Ký, ghi rõ họ tên)</div>
                <div style={{ height: 48 }} />
              </div>
              <div>
                <strong>ĐẠI DIỆN CỬA HÀNG</strong>
                <div style={{ fontSize: '0.7rem', color: '#64748b' }}>(Ký, đóng dấu & bảo đảm)</div>
                <div style={{ height: 48 }} />
              </div>
            </div>
          )}

          <div style={{ textAlign: 'center', marginTop: 14, fontSize: '0.73rem', color: '#475569' }}>
            Cảm ơn Quý khách đã tin tưởng mua sắm! Vui lòng giữ phiếu để bảo hành / thu đổi.
          </div>
        </div>
      </div>
    </div>
  );
}
