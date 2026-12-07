import { useEffect, useMemo, useState } from 'react';
import { AlertCircle, CheckCircle2, Printer, ShieldCheck, Star, WifiOff, X } from 'lucide-react';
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
  { code: 'LOST', label: 'Khách làm mất chứng từ' },
  { code: 'CUSTOMER_REQ', label: 'Khách yêu cầu thêm liên' },
  { code: 'PRINTER_JAM', label: 'Máy in kẹt giấy / hết giấy' },
  { code: 'OTHER', label: 'Lý do khác' },
];

const RESOLVED_SCOPE_BADGES = {
  USER_PREF: 'Mẫu mặc định cá nhân của bạn',
  ROUTING_USER: 'Định tuyến riêng cho tài khoản',
  ROUTING_CONTEXT: 'Định tuyến theo Quầy / Kho / Vai trò',
  USER_DEFAULT: 'Mẫu cá nhân mặc định',
  TENANT_DEFAULT: 'Mẫu mặc định của cửa hàng',
  SYSTEM_DEFAULT: 'Mẫu chuẩn hệ thống',
};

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
 * Modal in Hóa đơn & Chứng từ Thống nhất (ERP-SPEC-006 V11.1 · DEF-V11-003/004/007 · DEF-UAT-004).
 * - Tự động gọi GET /api/print/resolve để chọn đúng mẫu theo 6 cấp ưu tiên (User > Routing > Tenant > System).
 * - Chỉ hiển thị mẫu đã xuất bản (PUBLISHED); hỗ trợ nút "Đặt làm mẫu mặc định của tôi".
 * - Hỗ trợ in ngay lệnh đã được Manager duyệt (APPROVED_READY -> /release).
 * - Tuyệt đối không bypass window.print() khi gặp lỗi 400/401/403/409/500.
 */
export default function ReceiptPrintModal({
  isOpen,
  onClose,
  receiptData,
  documentType = 'SALES_ORDER',
  industryCode: propIndustryCode,
  defaultTemplate,
}) {
  const { industryCode: ctxIndustryCode, t } = useIndustryTerminology();
  const effectiveIndustry = propIndustryCode || receiptData?.industryCode || ctxIndustryCode || '';

  const fallbackTemplates = useMemo(
    () => (documentType === 'SALES_ORDER' ? getAllowedReceiptTemplates(effectiveIndustry) : []),
    [effectiveIndustry, documentType]
  );

  const [serverTemplates, setServerTemplates] = useState([]);
  const [resolvedScope, setResolvedScope] = useState('');
  const [selectedTemplateId, setSelectedTemplateId] = useState(null);
  const [templateCode, setTemplateCode] = useState(() =>
    resolveDefaultReceiptTemplate(effectiveIndustry, defaultTemplate)
  );
  const [printCount, setPrintCount] = useState(0);
  const [approvedReadyJob, setApprovedReadyJob] = useState(null);
  const [reprintReasonCode, setReprintReasonCode] = useState('');
  const [reprintNote, setReprintNote] = useState('');
  const [printing, setPrinting] = useState(false);
  const [savingPref, setSavingPref] = useState(false);
  const [networkOffline, setNetworkOffline] = useState(false);
  const [offlineWatermarkActive, setOfflineWatermarkActive] = useState(false);
  const [printNotice, setPrintNotice] = useState(null);

  const documentId = String(receiptData?.documentId || receiptData?.orderId || receiptData?.invoiceId || receiptData?.orderNo || '');
  const documentNo = String(receiptData?.documentNo || receiptData?.orderNo || receiptData?.invoiceNo || 'N/A');

  useEffect(() => {
    if (!isOpen) return;
    setTemplateCode(resolveDefaultReceiptTemplate(effectiveIndustry, defaultTemplate));
    setSelectedTemplateId(null);
    setResolvedScope('');
    setReprintReasonCode('');
    setReprintNote('');
    setApprovedReadyJob(null);
    setNetworkOffline(false);
    setOfflineWatermarkActive(false);
    setPrintNotice(null);

    let active = true;
    (async () => {
      try {
        const [resolveRes, histRes] = await Promise.all([
          printService.resolveTemplate({
            documentType,
            industryCode: effectiveIndustry || undefined,
          }),
          documentId ? printService.getDocumentHistory(documentType, documentId) : Promise.resolve(null),
        ]);
        if (!active) return;

        const rData = resolveRes?.data || resolveRes || {};
        const avail = Array.isArray(rData.availableTemplates) ? rData.availableTemplates : [];
        const resolved = rData.resolved || null;
        setServerTemplates(avail);

        if (resolved?.templateId) {
          setSelectedTemplateId(resolved.templateId);
          setTemplateCode(resolved.templateCode);
          setResolvedScope(resolved.resolvedByScope || '');
        } else if (avail.length > 0) {
          const def = avail.find((x) => x.isDefault) || avail[0];
          setSelectedTemplateId(def.templateId);
          setTemplateCode(def.templateCode);
        }

        const hData = histRes?.data || histRes || {};
        const cnt = Number(hData?.counter?.TotalPrintCount ?? hData?.counter?.totalPrintCount ?? 0);
        setPrintCount(cnt);

        const histList = Array.isArray(hData?.history) ? hData.history : [];
        const ready = histList.find((j) => (j.JobStatus || j.jobStatus) === 'APPROVED_READY') || null;
        setApprovedReadyJob(ready);
      } catch (err) {
        if (!active) return;
        setServerTemplates([]);
        setPrintCount(0);
        if (!err?.status) {
          setNetworkOffline(true);
        }
      }
    })();

    return () => {
      active = false;
    };
  }, [isOpen, documentType, effectiveIndustry, defaultTemplate, documentId]);

  const selectableTemplates = useMemo(() => {
    if (serverTemplates.length > 0) {
      return serverTemplates.map((st) => ({
        templateId: st.templateId,
        code: st.templateCode,
        label: `${st.templateName}${st.scopeLevel === 'USER' ? ' (Cá nhân)' : st.organizationId ? ' ★' : ''}`,
        paperSize: st.paperSize || 'A5',
        printWidthMm: st.paperSize === 'K80' ? '80mm' : st.paperSize === 'A4' ? '210mm' : '148mm',
        modalMaxWidth: st.paperSize === 'K80' ? 480 : 780,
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
    selectableTemplates.find((item) => (selectedTemplateId ? item.templateId === selectedTemplateId : item.code === templateCode)) ||
    selectableTemplates[0];
  const activeTemplate = selectedEntry?.legacyMeta || RECEIPT_TEMPLATES.K80_RETAIL;

  const {
    orgName = receiptData?.Company?.Name || 'ERP ELITE STORE',
    orgAddress = receiptData?.Company?.Address || '',
    orgHotline = receiptData?.Company?.Hotline || '',
    orderNo = documentNo,
    createdAt = receiptData?.Order?.CreatedAt || receiptData?.Invoice?.IssuedAt || new Date().toLocaleString('vi-VN'),
    cashier = receiptData?.Order?.CashierName || '',
    customer = null,
    lines = receiptData?.Lines || [],
    subTotal = receiptData?.Summary?.SubTotal ?? 0,
    discountTotal = receiptData?.Summary?.DiscountTotal ?? 0,
    taxAmount = receiptData?.Summary?.TaxAmount ?? 0,
    grandTotal = receiptData?.Summary?.GrandTotal ?? 0,
    buybackTotal = receiptData?.Summary?.BuybackTotal ?? 0,
    netSettlementAmount = grandTotal,
    payments = [],
    changeAmount = 0,
  } = receiptData;

  const isA5 = (selectedEntry?.paperSize || activeTemplate.paperSize) !== 'K80';
  const documentTitle =
    documentType === 'VAT_INVOICE'
      ? 'HÓA ĐƠN GIÁ TRỊ GIA TĂNG (BẢN THỂ HIỆN)'
      : documentType === 'GOODS_RECEIPT'
      ? 'PHIẾU NHẬP KHO HÀNG HÓA (GRN)'
      : isA5
      ? t('receipt.warranty.title', activeTemplate.headerTitleFallback)
      : t('receipt.header.title', activeTemplate.headerTitleFallback);

  const handleSetMyDefault = async () => {
    if (!selectedEntry?.templateId) return;
    setSavingPref(true);
    try {
      await printService.upsertMyPreference(documentType, {
        templateId: selectedEntry.templateId,
        defaultCopies: 1,
        autoPrint: false,
      });
      setResolvedScope('USER_PREF');
      setPrintNotice({ type: 'success', text: `Đã đặt "${selectedEntry.label}" làm mẫu mặc định cá nhân của bạn.` });
    } catch (err) {
      setPrintNotice({ type: 'error', text: err.message || 'Không thể lưu mẫu mặc định cá nhân.' });
    } finally {
      setSavingPref(false);
    }
  };

  const handleReleaseApproved = async () => {
    const jobId = approvedReadyJob?.PrintJobId || approvedReadyJob?.printJobId;
    if (!jobId) return;
    setPrinting(true);
    setPrintNotice(null);
    try {
      const res = await printService.releaseApprovedJob(jobId);
      const data = res?.data || res;
      setApprovedReadyJob(null);
      setPrintCount(Number(data?.printSequenceNo || printCount));
      setPrintNotice({
        type: 'success',
        text: `Đã phát hành lệnh được duyệt ${data?.printJobNo} (Lần #${data?.printSequenceNo}) · Mã xác thực: ${data?.verificationCode || 'N/A'}.`,
      });
      if (data?.renderedHtml) openPrintWindowWithHtml(data.renderedHtml);
    } catch (err) {
      setPrintNotice({ type: 'error', text: err.message || 'Không thể phát hành lệnh in đã duyệt.' });
    } finally {
      setPrinting(false);
    }
  };

  const handleManagedPrint = async () => {
    setPrinting(true);
    setPrintNotice(null);
    setNetworkOffline(false);
    try {
      const res = await printService.executePrintJob({
        documentType,
        documentId: documentId || `TEMP-${Date.now()}`,
        documentNo,
        documentStatus: receiptData?.orderStatus || receiptData?.documentStatus || 'COMPLETED',
        industryCode: effectiveIndustry || undefined,
        templateId: selectedEntry?.templateId || null,
        templateCode: selectedEntry?.templateId ? null : selectedEntry?.code || null,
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
          text: `Lệnh in ${data.printJobNo} vượt ngưỡng in không cần duyệt và đã chuyển Quản lý phê duyệt tại Trung tâm In ấn.`,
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
      }
    } catch (err) {
      // DEF-V11-007: Tuyet doi KHONG bypass window.print() khi loi Auth/Policy/Server (400/401/403/404/409/500)
      if (err?.status) {
        setPrintNotice({ type: 'error', text: err.message || `Không thể tạo lệnh in (HTTP ${err.status}).` });
      } else {
        setNetworkOffline(true);
        setPrintNotice({
          type: 'error',
          text: 'Mất kết nối mạng tới PrintService. Bạn chỉ có thể dùng nút "In dự phòng ngoại tuyến" (có đóng dấu cảnh báo chưa ghi sổ kiểm toán).',
        });
      }
    } finally {
      setPrinting(false);
    }
  };

  const handleOfflineEmergencyPrint = () => {
    setOfflineWatermarkActive(true);
    setTimeout(() => {
      window.print();
      setTimeout(() => setOfflineWatermarkActive(false), 1200);
    }, 80);
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label="In chứng từ"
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
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, marginBottom: '0.6rem', flexWrap: 'wrap' }}>
          <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', alignItems: 'center' }}>
            {selectableTemplates.map((tpl) => {
              const isSelected = selectedEntry?.templateId
                ? tpl.templateId === selectedEntry.templateId
                : tpl.code === selectedEntry?.code;
              return (
                <button
                  key={tpl.templateId || tpl.code}
                  type="button"
                  className={isSelected ? 'btn-primary' : 'btn-secondary'}
                  onClick={() => {
                    setSelectedTemplateId(tpl.templateId);
                    setTemplateCode(tpl.code);
                  }}
                  style={{ fontSize: '0.78rem' }}
                >
                  {tpl.label}
                </button>
              );
            })}
            {selectedEntry?.templateId && (
              <button
                type="button"
                className="btn-outline"
                disabled={savingPref}
                onClick={handleSetMyDefault}
                style={{ fontSize: '0.75rem', padding: '0.28rem 0.5rem' }}
                title="Lần sau bấm nút In sẽ tự chọn mẫu này cho riêng bạn"
              >
                <Star size={12} /> {savingPref ? 'Đang lưu...' : 'Đặt mặc định của tôi'}
              </button>
            )}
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

        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center', marginBottom: '0.6rem', fontSize: '0.76rem' }}>
          <span className={`badge ${printCount > 0 ? 'badge-warning' : 'badge-success'}`}>
            <ShieldCheck size={12} /> {printCount > 0 ? `Đã in ${printCount} lần` : 'Chưa in (Bản gốc)'}
          </span>
          {resolvedScope && (
            <span className="badge badge-info">
              Đang áp dụng: {RESOLVED_SCOPE_BADGES[resolvedScope] || resolvedScope}
            </span>
          )}
        </div>

        {approvedReadyJob && (
          <div className="alert-banner success" style={{ marginBottom: '0.65rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}>
            <span>
              Quản lý đã phê duyệt lệnh in lại <code>{approvedReadyJob.PrintJobNo || approvedReadyJob.printJobNo}</code> (Lần #{approvedReadyJob.PrintSequenceNo || approvedReadyJob.printSequenceNo}).
            </span>
            <button type="button" className="btn-primary" disabled={printing} onClick={handleReleaseApproved} style={{ fontSize: '0.78rem' }}>
              <Printer size={13} /> In ngay lệnh đã duyệt
            </button>
          </div>
        )}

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
            style={{ marginBottom: '0.65rem', fontSize: '0.82rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8, flexWrap: 'wrap' }}
          >
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
              {printNotice.type === 'success' ? <CheckCircle2 size={15} /> : <AlertCircle size={15} />}
              {printNotice.text}
            </span>
            {networkOffline && (
              <button type="button" className="btn-outline" style={{ fontSize: '0.76rem' }} onClick={handleOfflineEmergencyPrint}>
                <WifiOff size={13} /> In dự phòng ngoại tuyến (có đóng dấu cảnh báo)
              </button>
            )}
          </div>
        )}

        <div
          id="erp-print-area"
          style={{
            position: 'relative',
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
          {offlineWatermarkActive && (
            <div
              style={{
                position: 'absolute',
                inset: 0,
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                pointerEvents: 'none',
                zIndex: 50,
              }}
            >
              <div
                style={{
                  transform: 'rotate(-24deg)',
                  fontSize: '1.15rem',
                  fontWeight: 800,
                  color: 'rgba(220, 38, 38, 0.35)',
                  border: '2px solid rgba(220, 38, 38, 0.35)',
                  padding: '8px 14px',
                  textAlign: 'center',
                }}
              >
                BẢN IN DỰ PHÒNG NGOẠI TUYẾN — CHƯA GHI SỔ KIỂM TOÁN
              </div>
            </div>
          )}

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
              <strong>{t('crm.customer.singular', 'Khách hàng / Đối tác')}:</strong>{' '}
              {customer?.fullName || customer?.FullName || receiptData?.Invoice?.BuyerName || receiptData?.Receipt?.SupplierName || t('pos.customer.walkIn', 'Khách lẻ')}
              {customer?.phone || customer?.Phone ? ` — SĐT: ${customer.phone || customer.Phone}` : ''}
            </div>
            {(customer?.taxCode || customer?.TaxCode || receiptData?.Invoice?.BuyerTaxCode) && (
              <div>
                <strong>MST:</strong> {customer?.taxCode || customer?.TaxCode || receiptData?.Invoice?.BuyerTaxCode}
              </div>
            )}
            {cashier && <div><strong>Người lập / Thu ngân:</strong> {cashier}</div>}
          </div>

          {Array.isArray(lines) && lines.length > 0 && (
            <table style={{ width: '100%', borderCollapse: 'collapse', marginBottom: 10, fontSize: '0.76rem' }}>
              <thead>
                <tr style={{ borderTop: '1px solid #334155', borderBottom: '1px solid #334155' }}>
                  <th style={{ textAlign: 'left', padding: '5px 3px' }}>{t('pos.item.label', 'Hàng hóa')}</th>
                  <th style={{ textAlign: 'right', padding: '5px 3px' }}>{t('pos.qty.label', 'SL')}</th>
                  <th style={{ textAlign: 'right', padding: '5px 3px' }}>{t('pos.unitPrice.label', 'Đơn giá')}</th>
                  <th style={{ textAlign: 'right', padding: '5px 3px' }}>{t('pos.lineTotal.label', 'Thành tiền')}</th>
                </tr>
              </thead>
              <tbody>
                {lines.map((ln, idx) => (
                  <tr key={ln.id || idx} style={{ borderBottom: '1px dashed #cbd5e1' }}>
                    <td style={{ padding: '5px 3px' }}>
                      <strong>{ln.productName || ln.ProductName || ln.name}</strong>
                      {(ln.skuCode || ln.SkuCode || ln.sku) && (
                        <div style={{ fontSize: '0.7rem', color: '#475569' }}>Mã: {ln.skuCode || ln.SkuCode || ln.sku}</div>
                      )}
                    </td>
                    <td style={{ textAlign: 'right', padding: '5px 3px' }}>
                      {ln.qty ?? ln.Qty ?? 0} {ln.unitCode || ln.UnitCode || ln.unit || ''}
                    </td>
                    <td style={{ textAlign: 'right', padding: '5px 3px' }}>{fmt(ln.unitPrice ?? ln.UnitPrice ?? ln.unitCost ?? ln.UnitCost ?? 0)}</td>
                    <td style={{ textAlign: 'right', padding: '5px 3px', fontWeight: 700 }}>{fmt(ln.lineTotal ?? ln.LineTotal ?? 0)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}

          <div style={{ borderTop: '1px solid #334155', paddingTop: 6, fontSize: '0.8rem', display: 'flex', flexDirection: 'column', gap: 3 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <span>Cộng tiền hàng:</span>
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
              <span>{netSettlementAmount < 0 ? 'CỬA HÀNG CHI TRẢ KHÁCH:' : 'TỔNG THANH TOÁN:'}</span>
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

          <div style={{ textAlign: 'center', marginTop: 14, fontSize: '0.73rem', color: '#475569' }}>
            {t('receipt.footer.note', 'Cảm ơn Quý khách đã tin tưởng mua sắm!')}
          </div>
        </div>
      </div>
    </div>
  );
}
