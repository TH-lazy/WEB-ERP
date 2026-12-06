import { useEffect, useMemo, useState } from 'react';
import { Printer, X } from 'lucide-react';
import {
  RECEIPT_TEMPLATES,
  getAllowedReceiptTemplates,
  resolveDefaultReceiptTemplate,
} from '../../config/receiptTemplateRegistry';
import { useIndustryTerminology } from '../../context/TerminologyContext';

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;

/**
 * Modal in Hóa đơn & Chứng từ theo Ngành hàng (ERP-SPEC-003 · DEF-UAT-004).
 * - Lọc danh sách mẫu in 100% theo industryCode qua receiptTemplateRegistry.
 * - Tuyệt đối không hiển thị mẫu/tiêu đề thuộc ngành khác (VD: PC chỉ có K80 + A5 Phiếu Bảo Hành).
 */
export default function ReceiptPrintModal({
  isOpen,
  onClose,
  receiptData,
  industryCode: propIndustryCode,
  defaultTemplate,
}) {
  const { industryCode: ctxIndustryCode, t } = useIndustryTerminology();
  const effectiveIndustry = propIndustryCode || receiptData?.industryCode || ctxIndustryCode || '';

  const allowedTemplates = useMemo(
    () => getAllowedReceiptTemplates(effectiveIndustry),
    [effectiveIndustry]
  );

  const [templateCode, setTemplateCode] = useState(() =>
    resolveDefaultReceiptTemplate(effectiveIndustry, defaultTemplate)
  );

  useEffect(() => {
    if (isOpen) {
      setTemplateCode(resolveDefaultReceiptTemplate(effectiveIndustry, defaultTemplate));
    }
  }, [isOpen, effectiveIndustry, defaultTemplate]);

  if (!isOpen || !receiptData) return null;

  const activeTemplate =
    RECEIPT_TEMPLATES[templateCode] && allowedTemplates.some((item) => item.code === templateCode)
      ? RECEIPT_TEMPLATES[templateCode]
      : allowedTemplates[0] || RECEIPT_TEMPLATES.K80_RETAIL;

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

  const isA5 = activeTemplate.paperSize === 'A5';
  const documentTitle = isA5
    ? t('receipt.warranty.title', activeTemplate.headerTitleFallback)
    : t('receipt.header.title', activeTemplate.headerTitleFallback);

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
            width: ${activeTemplate.printWidthMm} !important;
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
          maxWidth: activeTemplate.modalMaxWidth,
          maxHeight: '92vh',
          overflowY: 'auto',
          padding: '1rem',
          borderRadius: 14,
          background: 'var(--bg-surface)',
          border: '1px solid var(--border-subtle)',
        }}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: '0.75rem', flexWrap: 'wrap' }}>
          <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
            {allowedTemplates.map((tpl) => (
              <button
                key={tpl.code}
                type="button"
                className={activeTemplate.code === tpl.code ? 'btn-primary' : 'btn-secondary'}
                onClick={() => setTemplateCode(tpl.code)}
                style={{ fontSize: '0.8rem' }}
              >
                {tpl.label}
              </button>
            ))}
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
            fontFamily: isA5 ? 'system-ui, -apple-system, Segoe UI, Roboto, sans-serif' : 'monospace, sans-serif',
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
            <div style={{ fontWeight: 800, marginTop: 6, fontSize: isA5 ? '1.02rem' : '0.88rem' }}>
              {documentTitle}
            </div>
            <div style={{ fontSize: '0.75rem' }}>
              Số phiếu: <strong>{orderNo || 'N/A'}</strong> · {createdAt}
            </div>
          </div>

          <div style={{ marginBottom: 10, fontSize: '0.78rem' }}>
            <div>
              <strong>{t('crm.customer.singular', 'Khách hàng')}:</strong>{' '}
              {customer?.fullName || customer?.FullName || t('pos.customer.walkIn', 'Khách lẻ')}
              {customer?.phone || customer?.Phone ? ` — SĐT: ${customer.phone || customer.Phone}` : ''}
            </div>
            {(customer?.companyName || customer?.CompanyName || customer?.taxCode || customer?.TaxCode) && (
              <div>
                <strong>Đơn vị / MST:</strong>{' '}
                {[customer?.companyName || customer?.CompanyName, (customer?.taxCode || customer?.TaxCode) ? `MST: ${customer.taxCode || customer.TaxCode}` : '']
                  .filter(Boolean)
                  .join(' · ')}
              </div>
            )}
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
                <th style={{ textAlign: 'left', padding: '5px 3px' }}>{t('pos.item.label', 'Hàng hóa')}</th>
                {activeTemplate.showWeights && <th style={{ textAlign: 'right', padding: '5px 3px' }}>Trọng lượng</th>}
                {activeTemplate.showWarrantyInfo && <th style={{ textAlign: 'center', padding: '5px 3px' }}>Bảo hành</th>}
                <th style={{ textAlign: 'right', padding: '5px 3px' }}>{t('pos.qty.label', 'SL')}</th>
                <th style={{ textAlign: 'right', padding: '5px 3px' }}>{t('pos.unitPrice.label', 'Đơn giá')}</th>
                {activeTemplate.showFees && (
                  <th style={{ textAlign: 'right', padding: '5px 3px' }}>{activeTemplate.feeColumnLabel || t('pos.fee.primary.label', 'Phụ phí')}</th>
                )}
                <th style={{ textAlign: 'right', padding: '5px 3px' }}>
                  {taxAmount > 0 ? `${t('pos.lineTotal.label', 'Thành tiền')} (gồm VAT)` : t('pos.lineTotal.label', 'Thành tiền')}
                </th>
              </tr>
            </thead>
            <tbody>
              {lines.map((ln, idx) => {
                const totalFee =
                  (Number(ln.laborFee) || 0) +
                  (Number(ln.stoneFee) || 0) +
                  (Number(ln.craftFee) || 0) +
                  (Number(ln.prepFee) || 0);
                return (
                  <tr key={ln.id || idx} style={{ borderBottom: '1px dashed #cbd5e1' }}>
                    <td style={{ padding: '5px 3px' }}>
                      <strong>{ln.lineType === 'BUYBACK' ? '[THU ĐỔI] ' : ''}{ln.productName}</strong>
                      {ln.skuCode && <div style={{ fontSize: '0.7rem', color: '#475569' }}>Mã: {ln.skuCode}</div>}
                      {activeTemplate.showWarrantyInfo && ln.serialNo && (
                        <div style={{ fontSize: '0.7rem', color: '#334155' }}>S/N: {ln.serialNo}</div>
                      )}
                      {activeTemplate.showWeights && ln.goldPurityPercent ? (
                        <div style={{ fontSize: '0.7rem' }}>Hàm lượng: {ln.goldPurityPercent}%</div>
                      ) : null}
                    </td>
                    {activeTemplate.showWeights && (
                      <td style={{ textAlign: 'right', padding: '5px 3px' }}>
                        {ln.totalWeight != null
                          ? `${ln.totalWeight} / ${ln.stoneWeight ?? 0} / ${ln.goldWeight ?? ln.qty} ${ln.unitCode}`
                          : `${ln.qty} ${ln.unitCode}`}
                      </td>
                    )}
                    {activeTemplate.showWarrantyInfo && (
                      <td style={{ textAlign: 'center', padding: '5px 3px' }}>
                        {ln.warrantyMonths ? `${ln.warrantyMonths} tháng` : 'Theo tem'}
                      </td>
                    )}
                    <td style={{ textAlign: 'right', padding: '5px 3px' }}>
                      {ln.qty} {ln.unitCode}
                    </td>
                    <td style={{ textAlign: 'right', padding: '5px 3px' }}>{fmt(ln.unitPrice)}</td>
                    {activeTemplate.showFees && (
                      <td style={{ textAlign: 'right', padding: '5px 3px' }}>{fmt(totalFee)}</td>
                    )}
                    <td style={{ textAlign: 'right', padding: '5px 3px', fontWeight: 700 }}>
                      {ln.lineType === 'BUYBACK' ? `-${fmt(ln.lineTotal)}` : fmt(ln.lineTotal)}
                    </td>
                  </tr>
                );
              })}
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
                <span>Tổng thu đổi cũ:</span>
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

          {activeTemplate.showSignatures && (
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 16, marginTop: 22, textAlign: 'center', fontSize: '0.78rem' }}>
              <div>
                <strong>{t('receipt.signature.buyer', 'KHÁCH HÀNG').toUpperCase()}</strong>
                <div style={{ fontSize: '0.7rem', color: '#64748b' }}>{activeTemplate.buyerSignNote || '(Ký, ghi rõ họ tên)'}</div>
                <div style={{ height: 48 }} />
              </div>
              <div>
                <strong>{t('receipt.signature.seller', 'ĐẠI DIỆN CỬA HÀNG').toUpperCase()}</strong>
                <div style={{ fontSize: '0.7rem', color: '#64748b' }}>{activeTemplate.sellerSignNote || '(Ký, đóng dấu)'}</div>
                <div style={{ height: 48 }} />
              </div>
            </div>
          )}

          <div style={{ textAlign: 'center', marginTop: 14, fontSize: '0.73rem', color: '#475569' }}>
            {t('receipt.footer.note', 'Cảm ơn Quý khách đã tin tưởng mua sắm!')}
          </div>
        </div>
      </div>
    </div>
  );
}
