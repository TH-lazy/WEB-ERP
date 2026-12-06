import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  CheckCircle2,
  ClipboardList,
  Copy,
  Eye,
  FileText,
  Printer,
  RefreshCw,
  Save,
  Search,
  Settings,
  ShieldCheck,
  Sliders,
  Tag,
  UploadCloud,
  X,
  XCircle,
} from 'lucide-react';
import { printService } from '../../../services/printService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import { formatDateTimeVN } from '../../../utils/dateFormat';

const DOC_TYPE_LABELS = {
  SALES_ORDER: 'Hóa đơn bán hàng / POS',
  VAT_INVOICE: 'Hóa đơn GTGT (NĐ 123)',
  GOODS_RECEIPT: 'Phiếu Kho (GRN / Xuất)',
  PRODUCT_LABEL: 'Tem nhãn sản phẩm (BarTender)',
  SALES_REPORT: 'Báo cáo Doanh thu',
};

const REPRINT_REASON_LABELS = {
  DAMAGED: 'Bản in bị rách / mờ',
  LOST: 'Khách làm mất hóa đơn',
  CUSTOMER_REQ: 'Khách yêu cầu thêm liên',
  PRINTER_JAM: 'Kẹt giấy / hết giấy',
  RELABEL: 'Dán lại tem hỏng',
  OTHER: 'Lý do khác',
};

function safeParseJson(str, fallback = {}) {
  try {
    return str ? JSON.parse(str) : fallback;
  } catch {
    return fallback;
  }
}

export default function PrintCenterPage() {
  const { activeOrg, hasPermission } = useTenantAuth();
  const [activeTab, setActiveTab] = useState('templates');
  const [feedback, setFeedback] = useState(null);
  const [loading, setLoading] = useState(false);

  // Tab 1: Templates & Quick Customizer
  const [datasets, setDatasets] = useState([]);
  const [templates, setTemplates] = useState([]);
  const [tplFilterKind, setTplFilterKind] = useState('');
  const [cloneModal, setCloneModal] = useState(null);
  const [cloneCode, setCloneCode] = useState('');
  const [cloneName, setCloneName] = useState('');
  const [editorState, setEditorState] = useState(null);
  const [previewHtml, setPreviewHtml] = useState('');

  // Tab 2: Dynamic Policies
  const [policies, setPolicies] = useState([]);
  const [savingPolicy, setSavingPolicy] = useState('');

  // Tab 3: Audit Logs & Verify
  const [auditData, setAuditData] = useState({ items: [], summary: {} });
  const [auditFilters, setAuditFilters] = useState({
    documentType: '',
    documentNo: '',
    actorUsername: '',
    jobStatus: '',
    onlyReprints: false,
    page: 1,
    pageSize: 15,
  });
  const [verifyCodeInput, setVerifyCodeInput] = useState('');
  const [verifyResult, setVerifyResult] = useState(null);

  // Tab 4: Printers (BarTender 2021 Enterprise & POS)
  const [printers, setPrinters] = useState([]);
  const [printerForm, setPrinterForm] = useState({
    printerName: '',
    printerType: 'BARCODE_LABEL',
    commandLanguage: 'BARTENDER',
    connectionMode: 'BARTENDER_WORKER',
    connectionAddress: '',
    workstationCode: 'WAREHOUSE-01',
    dpi: 203,
    offsetXMm: 0,
    offsetYMm: 0,
    darkness: 15,
    printSpeed: 4,
  });

  const canManageTemplates = hasPermission('print.template.update') || hasPermission('print.template.create');
  const canPublishTemplates = hasPermission('print.template.publish');
  const canManagePolicies = hasPermission('print.policy.manage');
  const canApproveReprint = hasPermission('print.reprint.approve');
  const canManagePrinters = hasPermission('print.printer.manage');

  const notify = (type, text) => setFeedback({ type, text });

  const loadTemplatesAndDatasets = useCallback(async () => {
    setLoading(true);
    try {
      const [dsRes, tplRes] = await Promise.all([
        printService.getDatasets(),
        printService.getTemplates({
          templateKind: tplFilterKind || undefined,
          industryCode: activeOrg?.industryCode || undefined,
        }),
      ]);
      setDatasets(Array.isArray(dsRes?.data) ? dsRes.data : Array.isArray(dsRes) ? dsRes : []);
      setTemplates(Array.isArray(tplRes?.data) ? tplRes.data : Array.isArray(tplRes) ? tplRes : []);
    } catch (err) {
      notify('error', err.message || 'Không thể tải danh mục mẫu in từ PrintService (:5109).');
    } finally {
      setLoading(false);
    }
  }, [tplFilterKind, activeOrg?.industryCode]);

  const loadPolicies = useCallback(async () => {
    setLoading(true);
    try {
      const res = await printService.getPolicies();
      const rows = Array.isArray(res?.data) ? res.data : Array.isArray(res) ? res : [];
      setPolicies(rows);
    } catch (err) {
      notify('error', err.message || 'Không thể tải cấu hình chính sách in ấn.');
    } finally {
      setLoading(false);
    }
  }, []);

  const loadAuditLogs = useCallback(async () => {
    setLoading(true);
    try {
      const res = await printService.getAuditLogs(auditFilters);
      const payload = res?.data || res || {};
      setAuditData({
        items: Array.isArray(payload.items) ? payload.items : [],
        summary: payload.summary || {},
      });
    } catch (err) {
      notify('error', err.message || 'Không thể tải nhật ký kiểm toán in ấn.');
    } finally {
      setLoading(false);
    }
  }, [auditFilters]);

  const loadPrinters = useCallback(async () => {
    setLoading(true);
    try {
      const res = await printService.getPrinters();
      setPrinters(Array.isArray(res?.data) ? res.data : Array.isArray(res) ? res : []);
    } catch (err) {
      notify('error', err.message || 'Không thể tải danh mục máy in.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (activeTab === 'templates') loadTemplatesAndDatasets();
    else if (activeTab === 'policies') loadPolicies();
    else if (activeTab === 'audit') loadAuditLogs();
    else if (activeTab === 'printers') loadPrinters();
  }, [activeTab, activeOrg?.organizationId, loadTemplatesAndDatasets, loadPolicies, loadAuditLogs, loadPrinters]);

  const datasetMap = useMemo(() => {
    const m = {};
    datasets.forEach((d) => {
      m[d.datasetCode || d.DatasetCode] = d;
    });
    return m;
  }, [datasets]);

  const handleOpenClone = (tpl) => {
    setCloneModal(tpl);
    setCloneCode(`${tpl.templateCode}_CUSTOM`);
    setCloneName(`${tpl.templateName} (Tùy biến)`);
  };

  const handleConfirmClone = async (e) => {
    e.preventDefault();
    if (!cloneModal) return;
    try {
      const res = await printService.cloneTemplate(cloneModal.templateId, {
        newTemplateCode: cloneCode.trim(),
        newTemplateName: cloneName.trim(),
        scopeLevel: 'TENANT',
      });
      notify('success', res?.message || 'Đã nhân bản mẫu in thành công. Bạn có thể tùy chỉnh và xuất bản ngay.');
      setCloneModal(null);
      await loadTemplatesAndDatasets();
    } catch (err) {
      notify('error', err.message || 'Không thể nhân bản mẫu in.');
    }
  };

  const handleOpenEditor = async (tpl) => {
    try {
      const res = await printService.getTemplateById(tpl.templateId);
      const detail = res?.data || res;
      let targetVer = (detail?.versions || []).find((v) => v.status === 'DRAFT');
      if (!targetVer && detail?.template?.organizationId) {
        const draftRes = await printService.createDraftVersion(tpl.templateId, 'Mở phiên bản nháp chỉnh sửa giao diện');
        targetVer = draftRes?.data || draftRes;
      }
      if (!targetVer) {
        targetVer = (detail?.versions || [])[0];
      }

      const layout = safeParseJson(targetVer?.layoutJson, {});
      const paper = safeParseJson(targetVer?.paperConfigJson, { size: tpl.paperSize || 'A5', widthMm: 148 });
      setEditorState({
        template: detail.template,
        version: targetVer,
        isReadOnly: !detail.template.organizationId || targetVer.status !== 'DRAFT',
        templateName: detail.template.templateName,
        paperSize: detail.template.paperSize || paper.size || 'A5',
        paperWidthMm: paper.widthMm || (detail.template.paperSize === 'K80' ? 80 : detail.template.paperSize === 'A4' ? 210 : 148),
        title: layout.title || '',
        subtitle: layout.subtitle || '',
        footerNote: layout.footerNote || '',
        showCustomer: layout.showCustomer !== false,
        showTaxCode: layout.showTaxCode !== false,
        showSignatures: Boolean(layout.showSignatures),
        showQrVerify: layout.showQrVerify !== false,
        columns: Array.isArray(layout.columns)
          ? layout.columns
          : [
              { key: 'ProductName', label: 'Hàng hóa', align: 'left', visible: true },
              { key: 'Qty', label: 'SL', align: 'right', visible: true },
              { key: 'UnitPrice', label: 'Đơn giá', align: 'right', visible: true },
              { key: 'LineTotal', label: 'Thành tiền', align: 'right', visible: true },
            ],
        rawLayout: layout,
        rawPaper: paper,
      });
      setPreviewHtml('');
    } catch (err) {
      notify('error', err.message || 'Không thể mở trình tùy biến mẫu in.');
    }
  };

  const buildEditorJsons = () => {
    if (!editorState) return { layoutJson: '{}', paperConfigJson: '{}' };
    const nextLayout = {
      ...editorState.rawLayout,
      title: editorState.title,
      subtitle: editorState.subtitle,
      footerNote: editorState.footerNote,
      showCustomer: editorState.showCustomer,
      showTaxCode: editorState.showTaxCode,
      showSignatures: editorState.showSignatures,
      showQrVerify: editorState.showQrVerify,
      columns: editorState.columns,
    };
    const nextPaper = {
      ...editorState.rawPaper,
      size: editorState.paperSize,
      widthMm: Number(editorState.paperWidthMm) || 148,
    };
    return {
      layoutJson: JSON.stringify(nextLayout),
      paperConfigJson: JSON.stringify(nextPaper),
    };
  };

  const handlePreviewEditor = async () => {
    if (!editorState) return;
    try {
      const { layoutJson, paperConfigJson } = buildEditorJsons();
      const ds = datasetMap[editorState.template.datasetCode];
      const samplePayload = safeParseJson(ds?.samplePayloadJson, {});
      const res = await printService.previewTemplate({
        templateId: editorState.template.templateId,
        layoutJson,
        paperConfigJson,
        payload: samplePayload,
      });
      setPreviewHtml(res?.data?.renderedHtml || res?.renderedHtml || '');
    } catch (err) {
      notify('error', err.message || 'Không thể xem trước mẫu in.');
    }
  };

  const handleSaveEditorDraft = async (andPublish = false) => {
    if (!editorState) return;
    try {
      const { layoutJson, paperConfigJson } = buildEditorJsons();
      await printService.saveDraftVersion(editorState.template.templateId, editorState.version.versionId, {
        templateName: editorState.templateName,
        paperSize: editorState.paperSize,
        paperConfigJson,
        layoutJson,
        changeSummary: 'Cập nhật bố cục & câu chữ từ Print Center',
      });
      if (andPublish) {
        await printService.publishVersion(editorState.template.templateId, editorState.version.versionId, true);
        notify('success', `Đã xuất bản chính thức mẫu "${editorState.templateName}" (v${editorState.version.versionNo}) và đặt làm mặc định.`);
        setEditorState(null);
      } else {
        notify('success', 'Đã lưu bản nháp mẫu in thành công.');
      }
      await loadTemplatesAndDatasets();
    } catch (err) {
      notify('error', err.message || 'Lỗi khi lưu/xuất bản mẫu in.');
    }
  };

  const handlePolicyFieldChange = (docType, field, value) => {
    setPolicies((prev) =>
      prev.map((p) => (p.documentType === docType ? { ...p, [field]: value } : p))
    );
  };

  const handleSavePolicy = async (policy) => {
    setSavingPolicy(policy.documentType);
    try {
      const res = await printService.upsertPolicy(policy.documentType, {
        displayName: policy.displayName,
        maxFreePrints: Number(policy.maxFreePrints) || 0,
        hardMaxPrints: Number(policy.hardMaxPrints) || 0,
        requireReprintReason: Boolean(policy.requireReprintReason),
        requireApprovalAfterCount: Number(policy.requireApprovalAfterCount) || 0,
        watermarkOnReprint: Boolean(policy.watermarkOnReprint),
        reprintWatermarkText: policy.reprintWatermarkText,
        watermarkOnDraft: Boolean(policy.watermarkOnDraft),
        draftWatermarkText: policy.draftWatermarkText,
        allowedDocStatusesJson: policy.allowedDocStatusesJson || '["*"]',
        archivePdfOnFirstPrint: Boolean(policy.archivePdfOnFirstPrint),
        anomalyAlertThreshold: Number(policy.anomalyAlertThreshold) || 0,
      });
      notify('success', res?.message || `Đã lưu chính sách động cho ${policy.documentType}.`);
      await loadPolicies();
    } catch (err) {
      notify('error', err.message || 'Không thể lưu chính sách in ấn.');
    } finally {
      setSavingPolicy('');
    }
  };

  const handleDecideReprint = async (jobId, decision) => {
    try {
      await printService.decideReprint(
        jobId,
        decision,
        decision === 'APPROVE' ? 'Quản lý phê duyệt in lại từ Print Center' : 'Từ chối yêu cầu in lại'
      );
      notify('success', decision === 'APPROVE' ? 'Đã phê duyệt lệnh in lại.' : 'Đã từ chối lệnh in lại.');
      await loadAuditLogs();
    } catch (err) {
      notify('error', err.message || 'Không thể xử lý phê duyệt in lại.');
    }
  };

  const handleVerifyCode = async (e) => {
    e.preventDefault();
    if (!verifyCodeInput.trim()) return;
    setVerifyResult(null);
    try {
      const res = await printService.verifyPrintCode(verifyCodeInput.trim());
      setVerifyResult({ ok: true, data: res?.data || res });
    } catch (err) {
      setVerifyResult({ ok: false, error: err.message || 'Mã xác thực không tồn tại.' });
    }
  };

  const handleCreatePrinter = async (e) => {
    e.preventDefault();
    if (!printerForm.printerName.trim()) return;
    try {
      await printService.upsertPrinter({
        ...printerForm,
        dpi: Number(printerForm.dpi) || 203,
        offsetXMm: Number(printerForm.offsetXMm) || 0,
        offsetYMm: Number(printerForm.offsetYMm) || 0,
        darkness: Number(printerForm.darkness) || 15,
        printSpeed: Number(printerForm.printSpeed) || 4,
      });
      notify('success', `Đã đăng ký máy in "${printerForm.printerName}".`);
      setPrinterForm((prev) => ({ ...prev, printerName: '', connectionAddress: '' }));
      await loadPrinters();
    } catch (err) {
      notify('error', err.message || 'Không thể lưu cấu hình máy in.');
    }
  };

  const summary = auditData.summary || {};

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Trung tâm Quản trị In ấn &amp; Tem nhãn (Print Center)</h1>
          <p>
            Quản lý mẫu hóa đơn/báo cáo tùy biến, mẫu tem <strong>BarTender 2021 Enterprise</strong>, cấu hình động ngưỡng in lại &amp; nhật ký kiểm toán của{' '}
            <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <button
            type="button"
            className="btn-outline"
            onClick={() => {
              if (activeTab === 'templates') loadTemplatesAndDatasets();
              else if (activeTab === 'policies') loadPolicies();
              else if (activeTab === 'audit') loadAuditLogs();
              else loadPrinters();
            }}
          >
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`} style={{ marginBottom: '1rem' }}>
          {feedback.type === 'success' ? <CheckCircle2 size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
          <button type="button" className="btn-outline" style={{ marginLeft: 'auto', padding: '0.2rem 0.5rem' }} onClick={() => setFeedback(null)}>
            <X size={14} />
          </button>
        </div>
      )}

      <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', marginBottom: '1rem' }}>
        <button type="button" className={activeTab === 'templates' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('templates')}>
          <FileText size={15} /> Kho Mẫu in &amp; Tùy biến ({templates.length})
        </button>
        <button type="button" className={activeTab === 'policies' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('policies')}>
          <Sliders size={15} /> Chính sách In lại &amp; Lưu gốc (Động)
        </button>
        <button type="button" className={activeTab === 'audit' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('audit')}>
          <ClipboardList size={15} /> Nhật ký In &amp; Xác thực QR
        </button>
        <button type="button" className={activeTab === 'printers' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('printers')}>
          <Printer size={15} /> Máy in &amp; BarTender 2021
        </button>
      </div>

      {/* TAB 1: TEMPLATES */}
      {activeTab === 'templates' && (
        <div className="card table-container">
          <div className="table-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
            <div>
              <h3>Danh mục Mẫu in hiệu lực (Hóa đơn · Chứng từ · Tem BarTender)</h3>
              <p className="text-muted" style={{ fontSize: '0.82rem', margin: 0 }}>
                Nhân bản (Clone) mẫu chuẩn hệ thống để chỉnh sửa câu chữ, cột hiển thị, chữ ký &amp; xuất bản phiên bản mới mà không cần sửa code.
              </p>
            </div>
            <select className="table-input" value={tplFilterKind} onChange={(e) => setTplFilterKind(e.target.value)}>
              <option value="">Tất cả loại mẫu</option>
              <option value="DOCUMENT">Chứng từ / Hóa đơn</option>
              <option value="REPORT">Báo cáo</option>
              <option value="LABEL">Tem nhãn (BarTender)</option>
            </select>
          </div>

          <table className="data-table">
            <thead>
              <tr>
                <th>Mã mẫu / Tên mẫu</th>
                <th>Loại chứng từ</th>
                <th>Engine</th>
                <th>Khổ giấy / Ngành</th>
                <th>Phạm vi / Phiên bản</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && templates.length === 0 ? (
                <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1.5rem' }}>Đang tải danh mục mẫu in...</td></tr>
              ) : templates.length === 0 ? (
                <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1.5rem' }} className="text-muted">Chưa có mẫu in khả dụng.</td></tr>
              ) : (
                templates.map((tpl) => (
                  <tr key={tpl.templateId}>
                    <td>
                      <strong>{tpl.templateName}</strong>
                      <div className="text-muted" style={{ fontSize: '0.76rem' }}>
                        <code>{tpl.templateCode}</code> · Dataset: <code>{tpl.datasetCode}</code>
                      </div>
                    </td>
                    <td>{DOC_TYPE_LABELS[tpl.documentType] || tpl.documentType}</td>
                    <td>
                      <span className={`badge ${tpl.engineType === 'BARTENDER_BTW' ? 'badge-warning' : 'badge-info'}`}>
                        {tpl.engineType === 'BARTENDER_BTW' ? <><Tag size={12} /> BarTender .btw</> : 'Report IR Vector'}
                      </span>
                    </td>
                    <td>
                      <code>{tpl.paperSize}</code>
                      <div className="text-muted" style={{ fontSize: '0.74rem' }}>Ngành: {tpl.industryCode}</div>
                    </td>
                    <td>
                      <span className={`badge ${tpl.organizationId ? 'badge-success' : 'badge-secondary'}`}>
                        {tpl.scopeLevel} · v{tpl.activeVersionNo || 1} ({tpl.activeVersionStatus || 'DRAFT'})
                      </span>
                      {tpl.isDefault && <span className="badge badge-primary" style={{ marginLeft: 4 }}>Mặc định</span>}
                    </td>
                    <td>
                      <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                        {canManageTemplates && (
                          <button type="button" className="btn-outline" style={{ padding: '0.3rem 0.55rem', fontSize: '0.78rem' }} onClick={() => handleOpenClone(tpl)}>
                            <Copy size={13} /> Nhân bản
                          </button>
                        )}
                        <button type="button" className="btn-secondary" style={{ padding: '0.3rem 0.55rem', fontSize: '0.78rem' }} onClick={() => handleOpenEditor(tpl)}>
                          <Eye size={13} /> {tpl.organizationId && canManageTemplates ? 'Tùy biến' : 'Xem cấu trúc'}
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      {/* TAB 2: DYNAMIC POLICIES */}
      {activeTab === 'policies' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="card" style={{ padding: '1rem' }}>
            <h3 style={{ marginBottom: '0.25rem' }}>Cấu hình Động Ngưỡng In lại, Watermark &amp; Lưu trữ Bản gốc</h3>
            <p className="text-muted" style={{ fontSize: '0.84rem', margin: 0 }}>
              Mọi thông số dưới đây áp dụng tức thì tại <code>PrintService</code> (không cần khởi động lại hệ thống). Nhập <code>0</code> để tắt giới hạn tương ứng.
            </p>
          </div>

          {policies.map((pol) => (
            <div key={pol.documentType} className="card" style={{ padding: '1rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '0.85rem' }}>
                <div>
                  <h4 style={{ margin: 0 }}>{pol.displayName || DOC_TYPE_LABELS[pol.documentType] || pol.documentType}</h4>
                  <span className="text-muted" style={{ fontSize: '0.78rem' }}>
                    Mã chứng từ: <code>{pol.documentType}</code> · Cập nhật: {formatDateTimeVN(pol.updatedAtUtc)} bởi <strong>{pol.updatedBy}</strong>
                  </span>
                </div>
                {canManagePolicies && (
                  <button
                    type="button"
                    className="btn-primary"
                    disabled={savingPolicy === pol.documentType}
                    onClick={() => handleSavePolicy(pol)}
                  >
                    <Save size={14} /> {savingPolicy === pol.documentType ? 'Đang lưu...' : 'Lưu chính sách'}
                  </button>
                )}
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))', gap: '0.75rem' }}>
                <div className="input-field">
                  <label>Số lần in miễn phí (MaxFreePrints)</label>
                  <input
                    type="number"
                    min={0}
                    max={1000}
                    disabled={!canManagePolicies}
                    value={pol.maxFreePrints}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'maxFreePrints', Number(e.target.value))}
                  />
                </div>
                <div className="input-field">
                  <label>Cần Manager duyệt sau lần thứ (0 = không cần)</label>
                  <input
                    type="number"
                    min={0}
                    max={1000}
                    disabled={!canManagePolicies}
                    value={pol.requireApprovalAfterCount}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'requireApprovalAfterCount', Number(e.target.value))}
                  />
                </div>
                <div className="input-field">
                  <label>Giới hạn cứng tối đa (HardMaxPrints, 0 = mở)</label>
                  <input
                    type="number"
                    min={0}
                    max={10000}
                    disabled={!canManagePolicies}
                    value={pol.hardMaxPrints}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'hardMaxPrints', Number(e.target.value))}
                  />
                </div>
                <div className="input-field">
                  <label>Ngưỡng cảnh báo bất thường</label>
                  <input
                    type="number"
                    min={0}
                    max={100000}
                    disabled={!canManagePolicies}
                    value={pol.anomalyAlertThreshold}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'anomalyAlertThreshold', Number(e.target.value))}
                  />
                </div>
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: '0.75rem', marginTop: '0.75rem' }}>
                <div className="input-field">
                  <label>Chữ Watermark khi in lại (hỗ trợ {'{{PrintSequenceNo}}'})</label>
                  <input
                    type="text"
                    disabled={!canManagePolicies}
                    value={pol.reprintWatermarkText || ''}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'reprintWatermarkText', e.target.value)}
                  />
                </div>
                <div className="input-field">
                  <label>Chữ Watermark khi chứng từ nháp (DRAFT)</label>
                  <input
                    type="text"
                    disabled={!canManagePolicies}
                    value={pol.draftWatermarkText || ''}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'draftWatermarkText', e.target.value)}
                  />
                </div>
              </div>

              <div style={{ display: 'flex', gap: '1.25rem', flexWrap: 'wrap', marginTop: '0.8rem', fontSize: '0.85rem' }}>
                <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
                  <input
                    type="checkbox"
                    disabled={!canManagePolicies}
                    checked={Boolean(pol.requireReprintReason)}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'requireReprintReason', e.target.checked)}
                  />
                  Bắt buộc nhập lý do từ lần in thứ 2
                </label>
                <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
                  <input
                    type="checkbox"
                    disabled={!canManagePolicies}
                    checked={Boolean(pol.watermarkOnReprint)}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'watermarkOnReprint', e.target.checked)}
                  />
                  Tự đóng dấu Watermark bản sao
                </label>
                <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
                  <input
                    type="checkbox"
                    disabled={!canManagePolicies}
                    checked={Boolean(pol.watermarkOnDraft)}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'watermarkOnDraft', e.target.checked)}
                  />
                  Đóng dấu Bản nháp
                </label>
                <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, cursor: 'pointer', fontWeight: 600 }}>
                  <input
                    type="checkbox"
                    disabled={!canManagePolicies}
                    checked={Boolean(pol.archivePdfOnFirstPrint)}
                    onChange={(e) => handlePolicyFieldChange(pol.documentType, 'archivePdfOnFirstPrint', e.target.checked)}
                  />
                  Tự động lưu bản chụp lần in đầu tiên (Archive Snapshot)
                </label>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* TAB 3: AUDIT LOGS & VERIFY */}
      {activeTab === 'audit' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="stats-grid">
            <div className="card stat-card">
              <div className="stat-header"><span className="stat-title">Tổng lệnh in đã ghi nhận</span></div>
              <strong className="stat-value tabular">{summary.TotalCount ?? summary.totalCount ?? 0}</strong>
            </div>
            <div className="card stat-card">
              <div className="stat-header"><span className="stat-title">Lệnh in lại (Lần ≥ 2)</span></div>
              <strong className="stat-value tabular">{summary.ReprintJobsCount ?? summary.reprintJobsCount ?? 0}</strong>
            </div>
            <div className="card stat-card">
              <div className="stat-header"><span className="stat-title">Chờ Manager duyệt in lại</span></div>
              <strong className="stat-value tabular" style={{ color: 'var(--warning)' }}>
                {summary.PendingApprovalCount ?? summary.pendingApprovalCount ?? 0}
              </strong>
            </div>
            <div className="card stat-card">
              <div className="stat-header"><span className="stat-title">Tổng bản in / Tem đã xuất</span></div>
              <strong className="stat-value tabular">
                {summary.TotalCopiesPrinted ?? summary.totalCopiesPrinted ?? 0} bản · {summary.TotalLabelsPrinted ?? summary.totalLabelsPrinted ?? 0} tem
              </strong>
            </div>
          </div>

          <form onSubmit={handleVerifyCode} className="card" style={{ padding: '0.9rem', display: 'flex', gap: '0.65rem', flexWrap: 'wrap', alignItems: 'center' }}>
            <ShieldCheck size={18} />
            <strong>Xác thực chứng từ đã in:</strong>
            <input
              className="table-input"
              style={{ minWidth: 240 }}
              placeholder="Nhập mã VRF-XXXX-XXXX-XXXX trên phiếu in..."
              value={verifyCodeInput}
              onChange={(e) => setVerifyCodeInput(e.target.value)}
            />
            <button type="submit" className="btn-secondary"><Search size={14} /> Kiểm tra tính toàn vẹn</button>
            {verifyResult && (
              <span style={{ fontSize: '0.84rem', color: verifyResult.ok ? 'var(--success)' : 'var(--error)' }}>
                {verifyResult.ok
                  ? `HỢP LỆ — ${verifyResult.data.PrintJobNo || verifyResult.data.printJobNo} · Chứng từ ${verifyResult.data.DocumentNo || verifyResult.data.documentNo} (Lần ${verifyResult.data.PrintSequenceNo || verifyResult.data.printSequenceNo}) bởi ${verifyResult.data.ActorUsername || verifyResult.data.actorUsername}`
                  : verifyResult.error}
              </span>
            )}
          </form>

          <div className="card table-container">
            <div className="table-header" style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', alignItems: 'center' }}>
              <select
                className="table-input"
                value={auditFilters.documentType}
                onChange={(e) => setAuditFilters((p) => ({ ...p, documentType: e.target.value, page: 1 }))}
              >
                <option value="">Tất cả loại chứng từ</option>
                {Object.entries(DOC_TYPE_LABELS).map(([k, lbl]) => (
                  <option key={k} value={k}>{lbl}</option>
                ))}
              </select>
              <input
                className="table-input"
                placeholder="Tìm số phiếu / mã lệnh in..."
                value={auditFilters.documentNo}
                onChange={(e) => setAuditFilters((p) => ({ ...p, documentNo: e.target.value, page: 1 }))}
              />
              <input
                className="table-input"
                placeholder="Lọc theo người in..."
                value={auditFilters.actorUsername}
                onChange={(e) => setAuditFilters((p) => ({ ...p, actorUsername: e.target.value, page: 1 }))}
              />
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.83rem' }}>
                <input
                  type="checkbox"
                  checked={auditFilters.onlyReprints}
                  onChange={(e) => setAuditFilters((p) => ({ ...p, onlyReprints: e.target.checked, page: 1 }))}
                />
                Chỉ lệnh in lại
              </label>
            </div>

            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã lệnh / Thời điểm</th>
                  <th>Chứng từ</th>
                  <th>Mẫu in &amp; Phiên bản</th>
                  <th>Lần in / SL</th>
                  <th>Người in / Duyệt</th>
                  <th>Lý do &amp; Watermark</th>
                  <th>Trạng thái</th>
                </tr>
              </thead>
              <tbody>
                {auditData.items.length === 0 ? (
                  <tr><td colSpan={7} style={{ textAlign: 'center', padding: '1.5rem' }} className="text-muted">Chưa có lịch sử in ấn phù hợp bộ lọc.</td></tr>
                ) : (
                  auditData.items.map((j) => {
                    const jobId = j.PrintJobId || j.printJobId;
                    const seq = j.PrintSequenceNo ?? j.printSequenceNo ?? 1;
                    const status = j.JobStatus || j.jobStatus;
                    const reasonCode = j.ReprintReasonCode || j.reprintReasonCode;
                    return (
                      <tr key={jobId}>
                        <td>
                          <code>{j.PrintJobNo || j.printJobNo}</code>
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                            {formatDateTimeVN(j.CreatedAtUtc || j.createdAtUtc)}
                          </div>
                        </td>
                        <td>
                          <strong>{j.DocumentNo || j.documentNo || j.DocumentId || j.documentId}</strong>
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                            {DOC_TYPE_LABELS[j.DocumentType || j.documentType] || j.DocumentType || j.documentType}
                          </div>
                        </td>
                        <td>
                          {j.TemplateNameSnapshot || j.templateNameSnapshot}
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                            <code>{j.TemplateCodeSnapshot || j.templateCodeSnapshot}</code> · v{j.TemplateVersionNo ?? j.templateVersionNo}
                          </div>
                        </td>
                        <td>
                          <span className={`badge ${seq > 1 ? 'badge-warning' : 'badge-success'}`}>
                            Lần #{seq} {seq === 1 ? '(Gốc)' : '(Sao)'}
                          </span>
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                            {j.CopyCount ?? j.copyCount ?? 1} bản {(j.LabelCount ?? j.labelCount ?? 0) > 0 ? `· ${j.LabelCount ?? j.labelCount} tem` : ''}
                          </div>
                        </td>
                        <td>
                          <strong>{j.ActorUsername || j.actorUsername}</strong>
                          {(j.ApprovedByUsername || j.approvedByUsername) && (
                            <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                              Duyệt: {j.ApprovedByUsername || j.approvedByUsername}
                            </div>
                          )}
                        </td>
                        <td>
                          {reasonCode && <div style={{ fontSize: '0.78rem' }}><strong>{REPRINT_REASON_LABELS[reasonCode] || reasonCode}</strong></div>}
                          {(j.ReprintNote || j.reprintNote) && <div className="text-muted" style={{ fontSize: '0.74rem' }}>{j.ReprintNote || j.reprintNote}</div>}
                          {(j.WatermarkApplied || j.watermarkApplied) && (
                            <div style={{ fontSize: '0.72rem', color: 'var(--warning)' }}>{j.WatermarkApplied || j.watermarkApplied}</div>
                          )}
                        </td>
                        <td>
                          <span className={`badge ${status === 'PRINTED_CONFIRMED' ? 'badge-success' : status === 'PENDING_APPROVAL' ? 'badge-warning' : 'badge-secondary'}`}>
                            {status}
                          </span>
                          {status === 'PENDING_APPROVAL' && canApproveReprint && (
                            <div style={{ display: 'flex', gap: 4, marginTop: 4 }}>
                              <button type="button" className="btn-primary" style={{ padding: '0.2rem 0.45rem', fontSize: '0.72rem' }} onClick={() => handleDecideReprint(jobId, 'APPROVE')}>
                                <CheckCircle2 size={12} /> Duyệt
                              </button>
                              <button type="button" className="btn-outline" style={{ padding: '0.2rem 0.45rem', fontSize: '0.72rem' }} onClick={() => handleDecideReprint(jobId, 'REJECT')}>
                                <XCircle size={12} /> Từ chối
                              </button>
                            </div>
                          )}
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>

            <Pagination
              page={auditFilters.page}
              pageSize={auditFilters.pageSize}
              totalCount={Number(summary.TotalCount ?? summary.totalCount ?? 0)}
              onPageChange={(p) => setAuditFilters((prev) => ({ ...prev, page: p }))}
              onPageSizeChange={(n) => setAuditFilters((prev) => ({ ...prev, pageSize: n, page: 1 }))}
              itemLabel="lệnh in"
            />
          </div>
        </div>
      )}

      {/* TAB 4: PRINTERS */}
      {activeTab === 'printers' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          {canManagePrinters && (
            <form onSubmit={handleCreatePrinter} className="card" style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
              <div className="input-field">
                <label>Tên máy in (Windows / LAN)</label>
                <input
                  required
                  placeholder="VD: Zebra ZD421 - Kho HCM"
                  value={printerForm.printerName}
                  onChange={(e) => setPrinterForm((p) => ({ ...p, printerName: e.target.value }))}
                />
              </div>
              <div className="input-field">
                <label>Loại máy in</label>
                <select value={printerForm.printerType} onChange={(e) => setPrinterForm((p) => ({ ...p, printerType: e.target.value }))}>
                  <option value="BARCODE_LABEL">Máy in Tem mã vạch</option>
                  <option value="THERMAL_RECEIPT">Máy in Bill nhiệt (K80/K58)</option>
                  <option value="OFFICE_A4">Máy in Văn phòng (A4/A5)</option>
                </select>
              </div>
              <div className="input-field">
                <label>Ngôn ngữ / Driver</label>
                <select value={printerForm.commandLanguage} onChange={(e) => setPrinterForm((p) => ({ ...p, commandLanguage: e.target.value }))}>
                  <option value="BARTENDER">BarTender 2021 Enterprise (.btw)</option>
                  <option value="ESCPOS">ESC/POS (Bill nhiệt)</option>
                  <option value="PDF">PDF Vector</option>
                  <option value="ZPL">ZPL II (Zebra)</option>
                  <option value="TSPL">TSPL2 (Xprinter / TSC)</option>
                </select>
              </div>
              <div className="input-field">
                <label>Chế độ kết nối</label>
                <select value={printerForm.connectionMode} onChange={(e) => setPrinterForm((p) => ({ ...p, connectionMode: e.target.value }))}>
                  <option value="BARTENDER_WORKER">BarTender 2021 Worker (.NET 4.8)</option>
                  <option value="LOCAL_BRIDGE_SPOOLER">Local Print Bridge (Spooler)</option>
                  <option value="TCP_9100">Mạng LAN TCP/9100</option>
                  <option value="BROWSER_PDF">Trình duyệt PDF</option>
                </select>
              </div>
              <div className="input-field">
                <label>Địa chỉ / Tên share máy in</label>
                <input
                  placeholder="VD: \\\\PRINTSRV\\Zebra_ZD421 hoặc 192.168.1.50:9100"
                  value={printerForm.connectionAddress}
                  onChange={(e) => setPrinterForm((p) => ({ ...p, connectionAddress: e.target.value }))}
                />
              </div>
              <div className="input-field">
                <label>DPI đầu in</label>
                <select value={printerForm.dpi} onChange={(e) => setPrinterForm((p) => ({ ...p, dpi: Number(e.target.value) }))}>
                  <option value={203}>203 DPI</option>
                  <option value={300}>300 DPI</option>
                  <option value={600}>600 DPI</option>
                </select>
              </div>
              <button type="submit" className="btn-primary"><Settings size={15} /> Đăng ký máy in</button>
            </form>
          )}

          <div className="card table-container">
            <div className="table-header"><h3>Danh mục Máy in đã khai báo ({printers.length})</h3></div>
            <table className="data-table">
              <thead>
                <tr>
                  <th>Tên máy in</th>
                  <th>Loại &amp; Ngôn ngữ</th>
                  <th>Kênh kết nối &amp; Địa chỉ</th>
                  <th>Hiệu chuẩn (DPI / Offset / Đậm)</th>
                  <th>Trạng thái</th>
                </tr>
              </thead>
              <tbody>
                {printers.length === 0 ? (
                  <tr><td colSpan={5} style={{ textAlign: 'center', padding: '1.5rem' }} className="text-muted">Chưa khai báo máy in vật lý nào cho doanh nghiệp này.</td></tr>
                ) : (
                  printers.map((pr) => (
                    <tr key={pr.printerId}>
                      <td><strong>{pr.printerName}</strong></td>
                      <td>{pr.printerType} · <code>{pr.commandLanguage}</code></td>
                      <td>
                        <code>{pr.connectionMode}</code>
                        {pr.connectionAddress && <div className="text-muted" style={{ fontSize: '0.76rem' }}>{pr.connectionAddress}</div>}
                      </td>
                      <td>{pr.dpi} DPI · X:{pr.offsetXMm}mm / Y:{pr.offsetYMm}mm · Đậm:{pr.darkness}</td>
                      <td><span className="badge badge-success">{pr.agentStatus}</span></td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* MODAL CLONE TEMPLATE */}
      {cloneModal && (
        <div role="dialog" aria-modal="true" style={{ position: 'fixed', inset: 0, zIndex: 1200, background: 'rgba(15,23,42,0.6)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <form onSubmit={handleConfirmClone} className="card" style={{ width: '100%', maxWidth: 480, padding: '1.25rem', background: 'var(--bg-surface)', border: '1px solid var(--border-subtle)' }}>
            <h3 style={{ marginTop: 0 }}>Nhân bản mẫu in tùy biến</h3>
            <p className="text-muted" style={{ fontSize: '0.84rem' }}>
              Tạo bản sao độc lập từ <code>{cloneModal.templateCode}</code> cho <strong>{activeOrg?.organizationCode}</strong> để chỉnh câu chữ và cột hiển thị.
            </p>
            <div className="input-field" style={{ marginBottom: '0.75rem' }}>
              <label>Mã mẫu mới (duy nhất)</label>
              <input required value={cloneCode} onChange={(e) => setCloneCode(e.target.value)} />
            </div>
            <div className="input-field" style={{ marginBottom: '1rem' }}>
              <label>Tên hiển thị mẫu in</label>
              <input required value={cloneName} onChange={(e) => setCloneName(e.target.value)} />
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
              <button type="button" className="btn-outline" onClick={() => setCloneModal(null)}>Hủy</button>
              <button type="submit" className="btn-primary"><Copy size={14} /> Tạo bản sao nháp</button>
            </div>
          </form>
        </div>
      )}

      {/* MODAL QUICK LAYOUT CUSTOMIZER & LIVE PREVIEW */}
      {editorState && (
        <div role="dialog" aria-modal="true" style={{ position: 'fixed', inset: 0, zIndex: 1250, background: 'rgba(15,23,42,0.68)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <div className="card" style={{ width: '100%', maxWidth: 1080, maxHeight: '92vh', overflowY: 'auto', padding: '1.25rem', background: 'var(--bg-surface)', border: '1px solid var(--border-subtle)' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem', gap: 8, flexWrap: 'wrap' }}>
              <div>
                <h3 style={{ margin: 0 }}>
                  Tùy biến Mẫu in: {editorState.template.templateCode} (v{editorState.version.versionNo} · {editorState.version.status})
                </h3>
                {editorState.isReadOnly && (
                  <small style={{ color: 'var(--warning)' }}>
                    Mẫu chuẩn SYSTEM chỉ đọc — hãy bấm &quot;Nhân bản&quot; ngoài danh sách để tạo bản tùy biến riêng của doanh nghiệp.
                  </small>
                )}
              </div>
              <div style={{ display: 'flex', gap: '0.5rem' }}>
                <button type="button" className="btn-secondary" onClick={handlePreviewEditor}><Eye size={14} /> Xem trước (Server)</button>
                {!editorState.isReadOnly && canManageTemplates && (
                  <button type="button" className="btn-outline" onClick={() => handleSaveEditorDraft(false)}><Save size={14} /> Lưu nháp</button>
                )}
                {!editorState.isReadOnly && canPublishTemplates && (
                  <button type="button" className="btn-primary" onClick={() => handleSaveEditorDraft(true)}><UploadCloud size={14} /> Xuất bản chính thức</button>
                )}
                <button type="button" className="btn-outline" onClick={() => setEditorState(null)}><X size={15} /></button>
              </div>
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: previewHtml ? '1fr 1fr' : '1fr', gap: '1rem' }}>
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                <div style={{ display: 'grid', gridTemplateColumns: '1fr 140px 120px', gap: '0.5rem' }}>
                  <div className="input-field">
                    <label>Tên mẫu hiển thị</label>
                    <input disabled={editorState.isReadOnly} value={editorState.templateName} onChange={(e) => setEditorState((p) => ({ ...p, templateName: e.target.value }))} />
                  </div>
                  <div className="input-field">
                    <label>Khổ giấy</label>
                    <select disabled={editorState.isReadOnly} value={editorState.paperSize} onChange={(e) => {
                      const sz = e.target.value;
                      const w = sz === 'K80' ? 80 : sz === 'K58' ? 58 : sz === 'A4' ? 210 : 148;
                      setEditorState((p) => ({ ...p, paperSize: sz, paperWidthMm: w }));
                    }}>
                      <option value="K80">K80 (80mm)</option>
                      <option value="K58">K58 (58mm)</option>
                      <option value="A5">A5 (148mm)</option>
                      <option value="A4">A4 (210mm)</option>
                    </select>
                  </div>
                  <div className="input-field">
                    <label>Rộng (mm)</label>
                    <input type="number" disabled={editorState.isReadOnly} value={editorState.paperWidthMm} onChange={(e) => setEditorState((p) => ({ ...p, paperWidthMm: Number(e.target.value) }))} />
                  </div>
                </div>

                <div className="input-field">
                  <label>Tiêu đề phiếu in (có thể sửa câu chữ tùy ý)</label>
                  <input disabled={editorState.isReadOnly} value={editorState.title} onChange={(e) => setEditorState((p) => ({ ...p, title: e.target.value }))} />
                </div>
                <div className="input-field">
                  <label>Dòng phụ đề (Subtitle)</label>
                  <input disabled={editorState.isReadOnly} value={editorState.subtitle} onChange={(e) => setEditorState((p) => ({ ...p, subtitle: e.target.value }))} />
                </div>
                <div className="input-field">
                  <label>Ghi chú chân trang (Footer Note)</label>
                  <textarea rows={2} disabled={editorState.isReadOnly} value={editorState.footerNote} onChange={(e) => setEditorState((p) => ({ ...p, footerNote: e.target.value }))} />
                </div>

                <div style={{ display: 'flex', gap: '1rem', flexWrap: 'wrap', fontSize: '0.84rem' }}>
                  <label style={{ display: 'inline-flex', gap: 5, alignItems: 'center' }}>
                    <input type="checkbox" disabled={editorState.isReadOnly} checked={editorState.showCustomer} onChange={(e) => setEditorState((p) => ({ ...p, showCustomer: e.target.checked }))} />
                    Hiển thị khách hàng
                  </label>
                  <label style={{ display: 'inline-flex', gap: 5, alignItems: 'center' }}>
                    <input type="checkbox" disabled={editorState.isReadOnly} checked={editorState.showTaxCode} onChange={(e) => setEditorState((p) => ({ ...p, showTaxCode: e.target.checked }))} />
                    Hiển thị MST
                  </label>
                  <label style={{ display: 'inline-flex', gap: 5, alignItems: 'center' }}>
                    <input type="checkbox" disabled={editorState.isReadOnly} checked={editorState.showSignatures} onChange={(e) => setEditorState((p) => ({ ...p, showSignatures: e.target.checked }))} />
                    Khối chữ ký 2 bên
                  </label>
                  <label style={{ display: 'inline-flex', gap: 5, alignItems: 'center' }}>
                    <input type="checkbox" disabled={editorState.isReadOnly} checked={editorState.showQrVerify} onChange={(e) => setEditorState((p) => ({ ...p, showQrVerify: e.target.checked }))} />
                    Khối mã xác thực &amp; số lần in
                  </label>
                </div>

                <div>
                  <strong style={{ fontSize: '0.85rem' }}>Cấu hình các cột bảng chi tiết (bật/tắt &amp; đổi tên cột):</strong>
                  <div style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem', marginTop: '0.45rem' }}>
                    {editorState.columns.map((col, idx) => (
                      <div key={`${col.key}-${idx}`} style={{ display: 'grid', gridTemplateColumns: '28px 130px 1fr 90px', gap: '0.45rem', alignItems: 'center' }}>
                        <input
                          type="checkbox"
                          disabled={editorState.isReadOnly}
                          checked={col.visible !== false}
                          onChange={(e) => {
                            const next = editorState.columns.map((c, i) => (i === idx ? { ...c, visible: e.target.checked } : c));
                            setEditorState((p) => ({ ...p, columns: next }));
                          }}
                        />
                        <code style={{ fontSize: '0.78rem' }}>{col.key}</code>
                        <input
                          className="table-input"
                          disabled={editorState.isReadOnly}
                          value={col.label}
                          onChange={(e) => {
                            const next = editorState.columns.map((c, i) => (i === idx ? { ...c, label: e.target.value } : c));
                            setEditorState((p) => ({ ...p, columns: next }));
                          }}
                        />
                        <select
                          className="table-input"
                          disabled={editorState.isReadOnly}
                          value={col.align || 'left'}
                          onChange={(e) => {
                            const next = editorState.columns.map((c, i) => (i === idx ? { ...c, align: e.target.value } : c));
                            setEditorState((p) => ({ ...p, columns: next }));
                          }}
                        >
                          <option value="left">Trái</option>
                          <option value="center">Giữa</option>
                          <option value="right">Phải</option>
                        </select>
                      </div>
                    ))}
                  </div>
                </div>
              </div>

              {previewHtml && (
                <div style={{ border: '1px solid var(--border-subtle)', borderRadius: 8, overflow: 'hidden', background: '#fff' }}>
                  <iframe
                    title="Xem trước bản in từ PrintService"
                    srcDoc={previewHtml}
                    style={{ width: '100%', height: 540, border: 'none', background: '#fff' }}
                  />
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
