import { useEffect, useMemo, useState } from 'react';
import { AlertCircle, CheckCircle2, Printer, ShieldCheck, X } from 'lucide-react';
import {
  RECEIPT_TEMPLATES,
  getAllowedReceiptTemplates,
  resolveDefaultReceiptTemplate,
} from '../../config/receiptTemplateRegistry';
import { useIndustryTerminology } from '../../context/TerminologyContext';
import { printService } from '../../services/printService';

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;

const REPRINT_REASONS = [
  { code: 'DAMAGED', label: 'Bản in bị rách / mờ / kẹt mực' },
  { code: 'LOST', label: 'Khách làm mất hóa đơn' },
  { code: 'CUSTOMER_REQ', label: 'Khách yêu cầu thêm liên' },
  { code: 'PRINTER_JAM', label: 'Máy in kẹt giấy / hết giấy' },
  { code: 'OTHER', label: 'Lý do khác' },
];

function openPrintWindowWithHtml(html) {
  const iframe = document.createElement('iframe');
  iframe.style.position = 'fixed';
  iframe.style.right = '0';
  iframe.style.bottom = '0';
  iframe.style.width = '0';
  iframe.style.height = '0';
  iframe.style.border = '0';
  document.body.appendChild(iframe);
  const doc = iframe.contentWindow?.document;
  if (!doc) {
    document.body.removeChild(iframe);
    return false;
  }
  doc.open();
  doc.write(html);
  doc.close();
  setTimeout(() => {
    try {
      iframe.contentWindow?.focus();
      iframe.contentWindow?.print();
    } finally {
      setTimeout(() => {
        if (document.body.contains(iframe)) document.body.removeChild(iframe);
      }, 1500);
    }
  }, 180);
  return true;
}

/**
 * Modal in Hóa đơn & Chứng từ theo Ngành hàng (V11 PrintService Integration + DEF-UAT-004).
 * - Lọc danh sách mẫu in 100% theo industryCode qua PrintService + fallback receiptTemplateRegistry.
 * - Tích hợp đếm số lần in, bắt buộc lý do in lại theo chính sách động, Watermark bản sao và mã xác thực từ Server.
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

  const fallbackTemplates = useMemo(
    () => getAllowedReceiptTemplates(effectiveIndustry),
    [effectiveIndustry]
  );

  const [serverTemplates, setServerTemplates] = useState([]);
  const [templateCode, setTemplateCode] = useState(() =>
    resolveDefaultReceiptTemplate(effectiveIndustry, defaultTemplate)
  );
  const [printCount, setPrintCount] = useState(0);
  const [reprintReasonCode, setReprintReasonCode] = useState('');
  const [reprintNote, setReprintNote] = useState('');
  const [printing, setPrinting] = useState(false);
  const [printNotice, setPrintNotice] = useState(null);

  const documentId = String(receiptData?.orderId || receiptData?.orderNo || '');
  const documentNo = String(receiptData?.orderNo || 'N/A');

  useEffect(() => {
    if (!isOpen) return;
    setTemplateCode(resolveDefaultReceiptTemplate(effectiveIndustry, defaultTemplate));
    setReprintReasonCode('');
    setReprintNote('');
    setPrintNotice(null);

    let active = true;
    (async () => {
      try {
        const [tplRes, histRes] = await Promise.all([
          printService.getTemplates({ documentType: 'SALES_ORDER', industryCode: effectiveIndustry || undefined }),
          documentId ? printService.getDocumentHistory('SALES_ORDER', documentId) : Promise.resolve(null),
        ]);
        if (!active) return;
        const rows = Array.isArray(tplRes?.data) ? tplRes.data : Array.isArray(tplRes) ? tplRes : [];
        setServerTemplates(rows);
        const cnt = Number(histRes?.data?.counter?.TotalPrintCount ?? histRes?.data?.counter?.totalPrintCount ?? histRes?.counter?.TotalPrintCount ?? 0);
        setPrintCount(cnt);
      } catch {
        if (active) {
          setServerTemplates([]);
          setPrintCount(0);
        }
      }
    })();

    return () => {
      active = false;
    };
  }, [isOpen, effectiveIndustry, defaultTemplate, documentId]);

  const selectableTemplates = useMemo(() => {
    if (serverTemplates.length > 0) {
      return serverTemplates.map((st) => ({
        templateId: st.templateId,
        code: st.templateCode,
        label: `${st.templateName}${st.organizationId ? ' ★' : ''}`,
        paperSize: st.paperSize || 'A5',
        printWidthMm: st.paperSize === 'K80' ? '80mm' : st.paperSize === 'A4' ? '210mm' : '148mm',
        modalMaxWidth: st.paperSize === 'K80' ? 460 : 760,
        legacyMeta: RECEIPT_TEMPLATES[st.templateCode] || null,
      }));
    }
    return fallbackTemplates.map((ft) => ({
      templateId: null,
      code: ft.code,
      label: ft.label,
      paperSize: ft.paperSize,
      printWidthMm: ft.printWidthMm,
      modalMaxWidth: ft.modalMaxWidth,
      legacyMeta: ft,
    }));
  }, [serverTemplates, fallbackTemplates]);

  if (!isOpen || !receiptData) return null;

  const selectedEntry =
    selectableTemplates.find((item) => item.code === templateCode) || selectableTemplates[0];
  const activeTemplate = selectedEntry?.legacyMeta || RECEIPT_TEMPLATES.K80_RETAIL;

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

  const isA5 = (selectedEntry?.paperSize || activeTemplate.paperSize) !== 'K80';
  const documentTitle = isA5
    ? t('receipt.warranty.title', activeTemplate.headerTitleFallback)
    : t('receipt.header.title', activeTemplate.headerTitleFallback);

  const handleManagedPrint = async () => {
    setPrinting(true);
    setPrintNotice(null);
    try {
      const res = await printService.executePrintJob({
        documentType: 'SALES_ORDER',
        documentId: documentId || `TEMP-${Date.now()}`,
        documentNo,
        documentStatus: receiptData?.orderStatus || 'COMPLETED',
        templateId: selectedEntry?.templateId || null,
        templateCode: selectedEntry?.code || activeTemplate.code,
        copyCount: 1,
        outputFormat: 'HTML_VECTOR',
        deliveryChannel: 'BROWSER_PRINT',
        reprintReasonCode: printCount > 0 ? reprintReasonCode || undefined : undefined,
        reprintNote: printCount > 0 ? reprintNote.trim() || undefined : undefined,
        payload: receiptData,
      });

      const data = res?.data || res;
      if (data?.requiresApproval) {
        setPrintNotice({
          type: 'warning',
          text: `Lệnh in ${data.printJobNo} vượt ngưỡng in miễn phí và đã chuyển Quản lý phê duyệt tại Trung tâm In ấn.`,
        });
        return;
      }

      setPrintCount(Number(data?.printSequenceNo || printCount + 1));
      setPrintNotice({
        type: 'success',
        text: `Đã ghi nhận lệnh in ${data?.printJobNo} (Lần #${data?.printSequenceNo}) · Mã xác thực: ${data?.verificationCode || 'N/A'}.`,
      });

      if (data?.renderedHtml) {
        openPrintWindowWithHtml(data.renderedHtml);
      } else {
        window.print();
      }
    } catch (err) {
      const msg = err?.message || '';
      if (err?.status === 400 || err?.status === 403 || err?.status === 409) {
        setPrintNotice({ type: 'error', text: msg });
      } else {
        // Fallback an toan khi PrintService (:5109) tam thoi offline de khong gian doan quay POS
        setPrintNotice({
          type: 'warning',
          text: `PrintService tạm ngoại tuyến (${msg || 'offline'}) — đang in dự phòng trực tiếp từ trình duyệt.`,
        });
        window.print();
      }
    } finally {
      setPrinting(false);
    }
  };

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
            width: ${selectedEntry?.printWidthMm || activeTemplate.printWidthMm} !important;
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
          maxWidth: selectedEntry?.modalMaxWidth || activeTemplate.modalMaxWidth,
          maxHeight: '92vh',
          overflowY: 'auto',
          padding: '1rem',
          borderRadius: 14,
          background: 'var(--bg-surface)',
          border: '1px solid var(--border-subtle)',
        }}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: '0.65rem', flexWrap: 'wrap' }}>
          <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', alignItems: 'center' }}>
            {selectableTemplates.map((tpl) => (
              <button
                key={tpl.code}
                type="button"
                className={selectedEntry?.code === tpl.code ? 'btn-primary' : 'btn-secondary'}
                onClick={() => setTemplateCode(tpl.code)}
                style={{ fontSize: '0.78rem' }}
              >
                {tpl.label}
              </button>
            ))}
            <span className={`badge ${printCount > 0 ? 'badge-warning' : 'badge-success'}`} style={{ fontSize: '0.74rem' }}>
              <ShieldCheck size={12} /> {printCount > 0 ? `Đã in ${printCount} lần` : 'Chưa in (Bản gốc)'}
            </span>
          </div>
          <div style={{ display: 'flex', gap: 6 }}>
            <button
              type="button"
              className="btn-primary"
              disabled={printing}
              onClick={handleManagedPrint}
              style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.82rem' }}
            >
              <Printer size={15} /> {printing ? 'Đang tạo lệnh in...' : printCount > 0 ? `In lại (Lần #${printCount + 1})` : 'In chính thức'}
            </button>
            <button type="button" className="btn-secondary" onClick={onClose} style={{ padding: '0.35rem 0.55rem' }}>
              <X size={16} />
            </button>
          </div>
        </div>

        {printCount > 0 && (
          <div
            style={{
              display: 'grid',
              gridTemplateColumns: '1fr 1fr',
              gap: '0.5rem',
              marginBottom: '0.65rem',
              padding: '0.6rem',
              borderRadius: 8,
              background: 'var(--bg-muted)',
              border: '1px solid var(--border-subtle)',
            }}
          >
            <div className="input-field" style={{ margin: 0 }}>
              <label style={{ fontSize: '0.76rem' }}>Lý do in lại (theo chính sách kiểm soát)</label>
              <select value={reprintReasonCode} onChange={(e) => setReprintReasonCode(e.target.value)}>
                <option value="">-- Chọn lý do in lại --</option>
                {REPRINT_REASONS.map((r) => (
                  <option key={r.code} value={r.code}>{r.label}</option>
                ))}
              </select>
            </div>
            <div className="input-field" style={{ margin: 0 }}>
              <label style={{ fontSize: '0.76rem' }}>Ghi chú thêm (tùy chọn)</label>
              <input
                value={reprintNote}
                onChange={(e) => setReprintNote(e.target.value)}
                placeholder="VD: Khách xin thêm liên thanh toán..."
              />
            </div>
          </div>
        )}

        {printNotice && (
          <div
            className={`alert-banner ${printNotice.type === 'warning' ? 'error' : printNotice.type}`}
            style={{ marginBottom: '0.65rem', fontSize: '0.82rem' }}
          >
            {printNotice.type === 'success' ? <CheckCircle2 size={15} /> : <AlertCircle size={15} />}
            <span>{printNotice.text}</span>
          </div>
        )}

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
