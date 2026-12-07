import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  CheckCircle2,
  ClipboardList,
  Copy,
  Eye,
  FileText,
  GitBranch,
  Printer,
  RefreshCw,
  RotateCcw,
  Save,
  Search,
  Settings,
  ShieldCheck,
  Sliders,
  Star,
  Tag,
  Trash2,
  X,
  XCircle,
} from 'lucide-react';
import { printService } from '../../../services/printService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import { formatDateTimeVN } from '../../../utils/dateFormat';
import TemplateVisualDesigner from '../components/TemplateVisualDesigner';

const DOC_TYPE_LABELS = {
  SALES_ORDER: 'Hóa đơn bán hàng / POS',
  VAT_INVOICE: 'Hóa đơn GTGT (NĐ 123)',
  GOODS_RECEIPT: 'Phiếu Kho (GRN / Xuất)',
  PRODUCT_LABEL: 'Tem nhãn sản phẩm (BarTender)',
  SALES_REPORT: 'Báo cáo Doanh thu',
};

const SCOPE_LABELS = {
  USER: 'CÁ NHÂN (Của bạn)',
  WAREHOUSE: 'KHO HÀNG',
  BRANCH: 'CHI NHÁNH',
  ROLE: 'VAI TRÒ',
  TENANT: 'CỬA HÀNG',
  SYSTEM: 'HỆ THỐNG',
};

const REPRINT_REASON_LABELS = {
  DAMAGED: 'Bản in bị rách / mờ',
  LOST: 'Khách làm mất hóa đơn',
  CUSTOMER_REQ: 'Khách yêu cầu thêm liên',
  PRINTER_JAM: 'Kẹt giấy / hết giấy',
  RELABEL: 'Dán lại tem hỏng',
  OTHER: 'Lý do khác',
};

function openPrintIframeWithHtml(html) {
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
    return;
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
}

export default function PrintCenterPage() {
  const { activeOrg, adminUser, hasPermission } = useTenantAuth();
  const [activeTab, setActiveTab] = useState('templates');
  const [feedback, setFeedback] = useState(null);
  const [loading, setLoading] = useState(false);

  // Tab 1: Templates & Visual Designer
  const [datasets, setDatasets] = useState([]);
  const [templates, setTemplates] = useState([]);
  const [tplFilterKind, setTplFilterKind] = useState('');
  const [cloneModal, setCloneModal] = useState(null);
  const [cloneCode, setCloneCode] = useState('');
  const [cloneName, setCloneName] = useState('');
  const [cloneScope, setCloneScope] = useState('USER');
  const [cloneTargetCode, setCloneTargetCode] = useState('');
  const [designerTarget, setDesignerTarget] = useState(null);

  // Tab 2: My Preferences & Routing Rules
  const [myPrefs, setMyPrefs] = useState([]);
  const [routingRules, setRoutingRules] = useState([]);
  const [printers, setPrinters] = useState([]);
  const [routingForm, setRoutingForm] = useState({
    ruleName: '',
    documentType: 'SALES_ORDER',
    userId: '',
    roleCode: '',
    workstationCode: '',
    branchCode: '',
    warehouseRef: '',
    templateId: '',
    primaryPrinterId: '',
    defaultCopies: 1,
    priority: 10,
  });

  // Tab 3: Dynamic Policies
  const [policies, setPolicies] = useState([]);
  const [savingPolicy, setSavingPolicy] = useState('');

  // Tab 4: Audit Logs, Approval & Release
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

  // Tab 5: Printers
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

  const canCreateTenantTpl = hasPermission('print.template.create');
  const canUpdateTenantTpl = hasPermission('print.template.update');
  const canPublishTenantTpl = hasPermission('print.template.publish');
  const canCustomizePersonal = hasPermission('print.template.customize_personal') || canCreateTenantTpl;
  const canManageRouting = hasPermission('print.routing.manage');
  const canManagePolicies = hasPermission('print.policy.manage');
  const canViewAudit = hasPermission('print.audit.view');
  const canApproveReprint = hasPermission('print.reprint.approve');
  const canManagePrinters = hasPermission('print.printer.manage');

  const notify = (type, text) => setFeedback({ type, text });

  const loadTemplatesAndDatasets = useCallback(async () => {
    setLoading(true);
    try {
      const [dsRes, tplRes, prefRes] = await Promise.all([
        printService.getDatasets(),
        printService.getTemplates({
          templateKind: tplFilterKind || undefined,
          industryCode: activeOrg?.industryCode || undefined,
          onlyPublished: false,
        }),
        printService.getMyPreferences().catch(() => ({ data: [] })),
      ]);
      setDatasets(Array.isArray(dsRes?.data) ? dsRes.data : Array.isArray(dsRes) ? dsRes : []);
      setTemplates(Array.isArray(tplRes?.data) ? tplRes.data : Array.isArray(tplRes) ? tplRes : []);
      setMyPrefs(Array.isArray(prefRes?.data) ? prefRes.data : Array.isArray(prefRes) ? prefRes : []);
    } catch (err) {
      notify('error', err.message || 'Không thể tải danh mục mẫu in từ PrintService (:5109).');
    } finally {
      setLoading(false);
    }
  }, [tplFilterKind, activeOrg?.industryCode]);

  const loadRoutingAndPrefs = useCallback(async () => {
    setLoading(true);
    try {
      const [prefRes, rulesRes, tplRes, prRes] = await Promise.allSettled([
        printService.getMyPreferences(),
        printService.getRoutingRules(),
        printService.getTemplates({ industryCode: activeOrg?.industryCode || undefined, onlyPublished: true }),
        printService.getPrinters(),
      ]);
      const toArr = (v) => (Array.isArray(v?.data) ? v.data : Array.isArray(v) ? v : []);
      const errs = [];
      if (prefRes.status === 'fulfilled') setMyPrefs(toArr(prefRes.value));
      else errs.push(`Sở thích cá nhân: ${prefRes.reason?.message || 'Lỗi tải'}`);
      if (rulesRes.status === 'fulfilled') setRoutingRules(toArr(rulesRes.value));
      else errs.push(`Quy tắc định tuyến: ${rulesRes.reason?.message || 'Lỗi tải'}`);
      if (tplRes.status === 'fulfilled') setTemplates(toArr(tplRes.value));
      else errs.push(`Mẫu in: ${tplRes.reason?.message || 'Lỗi tải'}`);
      if (prRes.status === 'fulfilled') setPrinters(toArr(prRes.value));
      else errs.push(`Máy in: ${prRes.reason?.message || 'Lỗi tải'}`);
      if (errs.length > 0) notify('error', errs.join(' · '));
    } catch (err) {
      notify('error', err?.message || 'Không thể tải dữ liệu định tuyến và sở thích in cá nhân.');
    } finally {
      setLoading(false);
    }
  }, [activeOrg?.industryCode]);

  const loadPolicies = useCallback(async () => {
    setLoading(true);
    try {
      const res = await printService.getPolicies();
      setPolicies(Array.isArray(res?.data) ? res.data : Array.isArray(res) ? res : []);
    } catch (err) {
      notify('error', err.message || 'Không thể tải cấu hình chính sách in ấn.');
    } finally {
      setLoading(false);
    }
  }, []);

  const loadAuditLogs = useCallback(async () => {
    if (!canViewAudit) return;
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
  }, [auditFilters, canViewAudit]);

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
    else if (activeTab === 'routing') loadRoutingAndPrefs();
    else if (activeTab === 'policies') loadPolicies();
    else if (activeTab === 'audit' && canViewAudit) loadAuditLogs();
    else if (activeTab === 'printers') loadPrinters();
  }, [activeTab, activeOrg?.organizationId, canViewAudit, loadTemplatesAndDatasets, loadRoutingAndPrefs, loadPolicies, loadAuditLogs, loadPrinters]);

  const datasetMap = useMemo(() => {
    const m = {};
    datasets.forEach((d) => {
      m[d.datasetCode || d.DatasetCode] = d;
    });
    return m;
  }, [datasets]);

  const myPrefByDocType = useMemo(() => {
    const m = {};
    myPrefs.forEach((p) => {
      m[p.documentType] = p;
    });
    return m;
  }, [myPrefs]);

  const publishedTemplatesByDocType = useMemo(() => {
    const m = {};
    templates
      .filter((t) => t.activeVersionId && t.activeVersionStatus === 'PUBLISHED')
      .forEach((t) => {
        if (!m[t.documentType]) m[t.documentType] = [];
        m[t.documentType].push(t);
      });
    return m;
  }, [templates]);

  const handleOpenClone = (tpl) => {
    setCloneModal(tpl);
    setCloneScope(canCreateTenantTpl ? 'TENANT' : 'USER');
    setCloneCode(`${tpl.templateCode}_${canCreateTenantTpl ? 'CUSTOM' : 'MY'}`);
    setCloneName(`${tpl.templateName} (${canCreateTenantTpl ? 'Tùy biến' : 'Cá nhân'})`);
    setCloneTargetCode('');
  };

  const handleConfirmClone = async (e) => {
    e.preventDefault();
    if (!cloneModal) return;
    try {
      const res = await printService.cloneTemplate(cloneModal.templateId, {
        newTemplateCode: cloneCode.trim(),
        newTemplateName: cloneName.trim(),
        scopeLevel: cloneScope,
        scopeTargetCode: cloneTargetCode.trim() || null,
      });
      notify('success', res?.message || 'Đã nhân bản mẫu in thành bản nháp (DRAFT). Hãy mở Thiết kế để tùy chỉnh và Xuất bản.');
      setCloneModal(null);
      await loadTemplatesAndDatasets();
    } catch (err) {
      notify('error', err.message || 'Không thể nhân bản mẫu in.');
    }
  };

  const handleOpenDesigner = async (tpl) => {
    try {
      const res = await printService.getTemplateById(tpl.templateId);
      const detail = res?.data || res;
      const isPersonalOwned =
        detail?.template?.scopeLevel === 'USER' &&
        detail?.template?.ownerUserId &&
        adminUser?.userId &&
        String(detail.template.ownerUserId).toLowerCase() === String(adminUser.userId).toLowerCase();

      const canEditThisTemplate =
        Boolean(detail?.template?.organizationId) &&
        ((detail.template.scopeLevel === 'USER' && (isPersonalOwned || canUpdateTenantTpl)) ||
          (detail.template.scopeLevel !== 'USER' && canUpdateTenantTpl));

      const canPublishThisTemplate =
        Boolean(detail?.template?.organizationId) &&
        ((detail.template.scopeLevel === 'USER' && (isPersonalOwned || canPublishTenantTpl)) ||
          (detail.template.scopeLevel !== 'USER' && canPublishTenantTpl));

      let targetVer = (detail?.versions || []).find((v) => v.status === 'DRAFT');
      if (!targetVer && canEditThisTemplate) {
        const draftRes = await printService.createDraftVersion(tpl.templateId, 'Mở phiên bản nháp Visual Designer v2.0');
        targetVer = draftRes?.data || draftRes;
      }
      if (!targetVer) {
        targetVer = (detail?.versions || [])[0];
      }

      setDesignerTarget({
        template: detail.template,
        version: targetVer,
        dataset: datasetMap[detail.template.datasetCode] || null,
        isReadOnly: !canEditThisTemplate || targetVer?.status !== 'DRAFT',
        canSave: canEditThisTemplate,
        canPublish: canPublishThisTemplate,
      });
    } catch (err) {
      notify('error', err.message || 'Không thể mở Trình thiết kế mẫu in.');
    }
  };

  const handleSetMyDefaultTemplate = async (docType, templateId) => {
    try {
      const res = await printService.upsertMyPreference(docType, { templateId, defaultCopies: 1, autoPrint: false });
      setMyPrefs(Array.isArray(res?.data) ? res.data : myPrefs);
      notify('success', res?.message || `Đã đặt mẫu mặc định cá nhân cho ${DOC_TYPE_LABELS[docType] || docType}.`);
    } catch (err) {
      notify('error', err.message || 'Không thể lưu mẫu mặc định cá nhân.');
    }
  };

  const handleResetMyPreference = async (docType) => {
    try {
      await printService.deleteMyPreference(docType);
      setMyPrefs((prev) => prev.filter((p) => p.documentType !== docType));
      notify('success', `Đã đặt lại ${DOC_TYPE_LABELS[docType] || docType} về dùng mẫu định tuyến/mặc định của cửa hàng.`);
    } catch (err) {
      notify('error', err.message || 'Không thể đặt lại mẫu mặc định.');
    }
  };

  const handleSaveRoutingRule = async (e) => {
    e.preventDefault();
    if (!routingForm.templateId) {
      notify('error', 'Vui lòng chọn 1 mẫu in đã xuất bản (PUBLISHED) cho quy tắc định tuyến.');
      return;
    }
    try {
      const trimmedUserId = routingForm.userId.trim();
      if (trimmedUserId && !/^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/.test(trimmedUserId)) {
        notify('error', 'UserId phải đúng định dạng GUID (VD: 11111111-2222-3333-4444-555555555555) hoặc để trống.');
        return;
      }
      await printService.upsertRoutingRule({
        ...routingForm,
        userId: trimmedUserId || null,
        primaryPrinterId: routingForm.primaryPrinterId || null,
        defaultCopies: Number(routingForm.defaultCopies) || 1,
        priority: Number(routingForm.priority) || 10,
      });
      notify('success', 'Đã lưu quy tắc định tuyến mẫu in.');
      setRoutingForm((p) => ({ ...p, ruleName: '', userId: '', roleCode: '', workstationCode: '', branchCode: '', warehouseRef: '' }));
      await loadRoutingAndPrefs();
    } catch (err) {
      notify('error', err.message || 'Không thể lưu quy tắc định tuyến.');
    }
  };

  const handleDeleteRoutingRule = async (ruleId) => {
    try {
      await printService.deleteRoutingRule(ruleId);
      notify('success', 'Đã xóa quy tắc định tuyến.');
      await loadRoutingAndPrefs();
    } catch (err) {
      notify('error', err.message || 'Không thể xóa quy tắc định tuyến.');
    }
  };

  const handlePolicyFieldChange = (docType, field, value) => {
    setPolicies((prev) => prev.map((p) => (p.documentType === docType ? { ...p, [field]: value } : p)));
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
      notify(
        'success',
        decision === 'APPROVE'
          ? 'Đã duyệt lệnh in lại sang APPROVED_READY. Thu ngân hoặc Quản lý có thể bấm "In bản đã duyệt" ngay.'
          : 'Đã từ chối lệnh in lại.'
      );
      await loadAuditLogs();
    } catch (err) {
      notify('error', err.message || 'Không thể xử lý phê duyệt in lại.');
    }
  };

  const handleReleaseApprovedJob = async (jobId) => {
    try {
      const res = await printService.releaseApprovedJob(jobId);
      const data = res?.data || res;
      notify('success', `Đã xuất bản in lệnh được duyệt ${data.printJobNo} (Lần #${data.printSequenceNo}) · Mã xác thực: ${data.verificationCode}`);
      if (data?.renderedHtml) openPrintIframeWithHtml(data.renderedHtml);
      await loadAuditLogs();
    } catch (err) {
      notify('error', err.message || 'Không thể phát hành lệnh in đã duyệt.');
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
      setVerifyResult({ ok: false, error: err.message || 'Mã xác thực không tồn tại trong doanh nghiệp này.' });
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
          <h1>Trung tâm Quản trị In ấn &amp; Tem nhãn (Print Center V11.1)</h1>
          <p>
            Thiết kế mẫu kéo-thả (Report IR v2), định tuyến 6 cấp theo User/Quầy/Cửa hàng, mẫu tem <strong>BarTender 2021 Enterprise</strong> &amp; kiểm toán in ấn của{' '}
            <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <button
            type="button"
            className="btn-outline"
            onClick={() => {
              if (activeTab === 'templates') loadTemplatesAndDatasets();
              else if (activeTab === 'routing') loadRoutingAndPrefs();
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
          <FileText size={15} /> Kho Mẫu in &amp; Thiết kế ({templates.length})
        </button>
        <button type="button" className={activeTab === 'routing' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('routing')}>
          <GitBranch size={15} /> Định tuyến &amp; Mẫu mặc định của tôi
        </button>
        <button type="button" className={activeTab === 'policies' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('policies')}>
          <Sliders size={15} /> Chính sách In lại (Động)
        </button>
        {canViewAudit && (
          <button type="button" className={activeTab === 'audit' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('audit')}>
            <ClipboardList size={15} /> Nhật ký In &amp; Duyệt/Phát hành
          </button>
        )}
        <button type="button" className={activeTab === 'printers' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('printers')}>
          <Printer size={15} /> Máy in &amp; BarTender 2021
        </button>
      </div>

      {/* TAB 1: TEMPLATES */}
      {activeTab === 'templates' && (
        <div className="card table-container">
          <div className="table-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
            <div>
              <h3>Danh mục Mẫu in hiệu lực (Cá nhân · Cửa hàng · Hệ thống)</h3>
              <p className="text-muted" style={{ fontSize: '0.82rem', margin: 0 }}>
                Nhân bản mẫu thành bản <strong>Cá nhân (USER)</strong> hoặc <strong>Cửa hàng (TENANT)</strong> → kéo-thả trường &amp; khối nội dung → Xuất bản (<code>PUBLISHED</code>) mới được dùng in chính thức.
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
                <th>Phạm vi / Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && templates.length === 0 ? (
                <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1.5rem' }}>Đang tải danh mục mẫu in...</td></tr>
              ) : templates.length === 0 ? (
                <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1.5rem' }} className="text-muted">Chưa có mẫu in khả dụng.</td></tr>
              ) : (
                templates.map((tpl) => {
                  const isPublished = Boolean(tpl.activeVersionId) && tpl.activeVersionStatus === 'PUBLISHED';
                  const isMyPref = myPrefByDocType[tpl.documentType]?.templateId === tpl.templateId;
                  return (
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
                          {tpl.engineType === 'BARTENDER_BTW' ? <><Tag size={12} /> BarTender .btw</> : 'Report IR v2'}
                        </span>
                      </td>
                      <td>
                        <code>{tpl.paperSize}</code>
                        <div className="text-muted" style={{ fontSize: '0.74rem' }}>Ngành: {tpl.industryCode}</div>
                      </td>
                      <td>
                        <span className={`badge ${tpl.scopeLevel === 'USER' ? 'badge-primary' : tpl.organizationId ? 'badge-success' : 'badge-secondary'}`}>
                          {SCOPE_LABELS[tpl.scopeLevel] || tpl.scopeLevel}
                        </span>{' '}
                        <span className={`badge ${isPublished ? 'badge-success' : 'badge-warning'}`}>
                          v{tpl.activeVersionNo || 1} · {isPublished ? 'PUBLISHED' : 'DRAFT (Chưa xuất bản)'}
                        </span>
                        {isMyPref && <span className="badge badge-info" style={{ marginLeft: 4 }}>★ Mặc định của tôi</span>}
                      </td>
                      <td>
                        <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                          {canCustomizePersonal && (
                            <button type="button" className="btn-outline" style={{ padding: '0.28rem 0.5rem', fontSize: '0.76rem' }} onClick={() => handleOpenClone(tpl)}>
                              <Copy size={13} /> Nhân bản
                            </button>
                          )}
                          <button type="button" className="btn-secondary" style={{ padding: '0.28rem 0.5rem', fontSize: '0.76rem' }} onClick={() => handleOpenDesigner(tpl)}>
                            <Eye size={13} /> {tpl.organizationId ? 'Thiết kế kéo-thả' : 'Xem mẫu'}
                          </button>
                          {isPublished && !isMyPref && (
                            <button
                              type="button"
                              className="btn-outline"
                              style={{ padding: '0.28rem 0.5rem', fontSize: '0.76rem' }}
                              onClick={() => handleSetMyDefaultTemplate(tpl.documentType, tpl.templateId)}
                              title="Cùng 1 nút In sẽ ưu tiên mẫu này cho riêng bạn"
                            >
                              <Star size={13} /> Dùng mặc định
                            </button>
                          )}
                        </div>
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      )}

      {/* TAB 2: PER-USER PREFERENCES & ROUTING RULES */}
      {activeTab === 'routing' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="card" style={{ padding: '1rem' }}>
            <h3 style={{ marginTop: 0, marginBottom: '0.25rem' }}>1. Mẫu In Mặc định Cá nhân của tôi (Ưu tiên số 1 khi bấm 1 Nút In)</h3>
            <p className="text-muted" style={{ fontSize: '0.82rem', marginTop: 0 }}>
              Chọn mẫu ưa thích cho riêng tài khoản của bạn — tuyệt đối không ảnh hưởng mẫu in của nhân viên khác hay cửa hàng khác.
            </p>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(290px, 1fr))', gap: '0.75rem' }}>
              {['SALES_ORDER', 'VAT_INVOICE', 'GOODS_RECEIPT', 'PRODUCT_LABEL'].map((docType) => {
                const pref = myPrefByDocType[docType];
                const choices = publishedTemplatesByDocType[docType] || [];
                return (
                  <div key={docType} style={{ padding: '0.75rem', borderRadius: 8, background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)' }}>
                    <div style={{ fontWeight: 700, fontSize: '0.86rem', marginBottom: '0.4rem' }}>{DOC_TYPE_LABELS[docType]}</div>
                    <div style={{ display: 'flex', gap: '0.4rem', alignItems: 'center' }}>
                      <select
                        className="table-input"
                        style={{ flex: 1 }}
                        value={pref?.templateId || ''}
                        onChange={(e) => {
                          if (e.target.value) handleSetMyDefaultTemplate(docType, e.target.value);
                          else if (pref) handleResetMyPreference(docType);
                        }}
                      >
                        <option value="">— Theo quy tắc định tuyến / mặc định cửa hàng —</option>
                        {choices.map((t) => (
                          <option key={t.templateId} value={t.templateId}>
                            [{SCOPE_LABELS[t.scopeLevel] || t.scopeLevel}] {t.templateName} ({t.paperSize})
                          </option>
                        ))}
                      </select>
                      {pref && (
                        <button type="button" className="btn-outline" style={{ padding: '0.32rem 0.5rem' }} onClick={() => handleResetMyPreference(docType)} title="Đặt lại về mặc định cửa hàng">
                          <RotateCcw size={14} />
                        </button>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          </div>

          <div className="card" style={{ padding: '1rem' }}>
            <h3 style={{ marginTop: 0, marginBottom: '0.25rem' }}>2. Quy tắc Định tuyến Tự động (Vai trò · Quầy POS · Kho · Chi nhánh)</h3>
            <p className="text-muted" style={{ fontSize: '0.82rem', marginTop: 0 }}>
              Áp dụng khi nhân viên chưa chọn mẫu cá nhân. Chuỗi ưu tiên 6 cấp: <code>USER_PREF &gt; ROUTING_USER &gt; ROUTING_CONTEXT (Quầy &gt; Kho &gt; Chi nhánh &gt; Vai trò) &gt; USER_DEFAULT &gt; TENANT_DEFAULT &gt; SYSTEM_DEFAULT</code>.
            </p>

            {canManageRouting && (
              <form onSubmit={handleSaveRoutingRule} style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '0.65rem', alignItems: 'end', marginBottom: '1rem', padding: '0.8rem', borderRadius: 8, background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)' }}>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Tên quy tắc</label>
                  <input required placeholder="VD: Quầy POS-01 in K80" value={routingForm.ruleName} onChange={(e) => setRoutingForm((p) => ({ ...p, ruleName: e.target.value }))} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Loại chứng từ</label>
                  <select value={routingForm.documentType} onChange={(e) => setRoutingForm((p) => ({ ...p, documentType: e.target.value, templateId: '' }))}>
                    {Object.entries(DOC_TYPE_LABELS).map(([k, lbl]) => <option key={k} value={k}>{lbl}</option>)}
                  </select>
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>UserId cụ thể (GUID, tùy chọn)</label>
                  <input placeholder="Để trống nếu áp theo ngữ cảnh" value={routingForm.userId} onChange={(e) => setRoutingForm((p) => ({ ...p, userId: e.target.value }))} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Vai trò (RoleCode)</label>
                  <input placeholder="VD: CASHIER, WAREHOUSE" value={routingForm.roleCode} onChange={(e) => setRoutingForm((p) => ({ ...p, roleCode: e.target.value }))} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Mã quầy (Workstation)</label>
                  <input placeholder="VD: POS-01" value={routingForm.workstationCode} onChange={(e) => setRoutingForm((p) => ({ ...p, workstationCode: e.target.value }))} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Mã chi nhánh (BranchCode)</label>
                  <input placeholder="VD: HCM-MAIN" value={routingForm.branchCode} onChange={(e) => setRoutingForm((p) => ({ ...p, branchCode: e.target.value }))} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Mã kho (WarehouseRef)</label>
                  <input placeholder="VD: WH-HCM-01" value={routingForm.warehouseRef} onChange={(e) => setRoutingForm((p) => ({ ...p, warehouseRef: e.target.value }))} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Mẫu in đích (PUBLISHED)</label>
                  <select required value={routingForm.templateId} onChange={(e) => setRoutingForm((p) => ({ ...p, templateId: e.target.value }))}>
                    <option value="">-- Chọn mẫu đã xuất bản --</option>
                    {(publishedTemplatesByDocType[routingForm.documentType] || []).map((t) => (
                      <option key={t.templateId} value={t.templateId}>{t.templateName} ({t.paperSize})</option>
                    ))}
                  </select>
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Máy in đích (tùy chọn)</label>
                  <select value={routingForm.primaryPrinterId} onChange={(e) => setRoutingForm((p) => ({ ...p, primaryPrinterId: e.target.value }))}>
                    <option value="">-- Mặc định trình duyệt --</option>
                    {printers.map((pr) => <option key={pr.printerId} value={pr.printerId}>{pr.printerName}</option>)}
                  </select>
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label>Độ ưu tiên (nhỏ chạy trước)</label>
                  <input type="number" min={1} max={1000} value={routingForm.priority} onChange={(e) => setRoutingForm((p) => ({ ...p, priority: Number(e.target.value) }))} />
                </div>
                <button type="submit" className="btn-primary"><Save size={14} /> Thêm quy tắc</button>
              </form>
            )}

            <table className="data-table">
              <thead>
                <tr>
                  <th>Tên quy tắc / Ưu tiên</th>
                  <th>Chứng từ</th>
                  <th>Điều kiện khớp (User · Role · Quầy · Kho · CN)</th>
                  <th>Mẫu in &amp; Máy in đích</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {routingRules.length === 0 ? (
                  <tr><td colSpan={5} style={{ textAlign: 'center', padding: '1.25rem' }} className="text-muted">Chưa có quy tắc định tuyến nào. Hệ thống đang dùng Mẫu cá nhân → Mẫu mặc định cửa hàng → Hệ thống.</td></tr>
                ) : (
                  routingRules.map((r) => (
                    <tr key={r.ruleId}>
                      <td>
                        <strong>{r.ruleName || 'Quy tắc định tuyến'}</strong>
                        <div className="text-muted" style={{ fontSize: '0.74rem' }}>Ưu tiên: #{r.priority} · {r.defaultCopies} bản</div>
                      </td>
                      <td>{DOC_TYPE_LABELS[r.documentType] || r.documentType}</td>
                      <td style={{ fontSize: '0.8rem' }}>
                        {[
                          r.userId && `User: ${String(r.userId).slice(0, 8)}…`,
                          r.roleCode && `Role: ${r.roleCode}`,
                          r.workstationCode && `Quầy: ${r.workstationCode}`,
                          r.warehouseRef && `Kho: ${r.warehouseRef}`,
                          r.branchCode && `CN: ${r.branchCode}`,
                        ].filter(Boolean).join(' · ') || 'Toàn cửa hàng'}
                      </td>
                      <td>
                        <strong>{r.templateName}</strong> (<code>{r.paperSize}</code>)
                        {r.primaryPrinterName && <div className="text-muted" style={{ fontSize: '0.74rem' }}>Máy in: {r.primaryPrinterName}</div>}
                      </td>
                      <td>
                        {canManageRouting && (
                          <button type="button" className="btn-outline" style={{ padding: '0.25rem 0.5rem' }} onClick={() => handleDeleteRoutingRule(r.ruleId)}>
                            <Trash2 size={13} /> Xóa
                          </button>
                        )}
                      </td>
                    </tr>
                  ))
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* TAB 3: DYNAMIC POLICIES */}
      {activeTab === 'policies' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="card" style={{ padding: '1rem' }}>
            <h3 style={{ marginBottom: '0.25rem' }}>Cấu hình Động Ngưỡng In lại, Trạng thái Hợp lệ &amp; Lưu Bản gốc</h3>
            <p className="text-muted" style={{ fontSize: '0.84rem', margin: 0 }}>
              <code>MaxFreePrints</code>: số lần in không cần duyệt; <code>RequireApprovalAfterCount</code>: ngưỡng bắt buộc Quản lý duyệt (nhập <code>0</code> để tắt); <code>HardMaxPrints</code>: trần khóa cứng tối đa; <code>AllowedDocStatusesJson</code>: mảng JSON các trạng thái được phép in (VD <code>[&quot;*&quot;]</code> hoặc <code>[&quot;COMPLETED&quot;,&quot;PAID&quot;]</code>).
            </p>
          </div>

          {policies.map((pol) => (
            <div key={pol.documentType} className="card" style={{ padding: '1rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '0.85rem' }}>
                <div>
                  <h4 style={{ margin: 0 }}>{pol.displayName || DOC_TYPE_LABELS[pol.documentType] || pol.documentType}</h4>
                  <span className="text-muted" style={{ fontSize: '0.78rem' }}>
                    Mã chứng từ: <code>{pol.documentType}</code> · Phiên bản khóa: <code>{pol.rowVersionHex || 'N/A'}</code> · Cập nhật: {formatDateTimeVN(pol.updatedAtUtc)} bởi <strong>{pol.updatedBy}</strong>
                  </span>
                </div>
                {canManagePolicies && (
                  <button type="button" className="btn-primary" disabled={savingPolicy === pol.documentType} onClick={() => handleSavePolicy(pol)}>
                    <Save size={14} /> {savingPolicy === pol.documentType ? 'Đang lưu...' : 'Lưu chính sách'}
                  </button>
                )}
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(195px, 1fr))', gap: '0.7rem' }}>
                <div className="input-field">
                  <label>Số lần in không cần duyệt (MaxFree)</label>
                  <input type="number" min={0} max={1000} disabled={!canManagePolicies} value={pol.maxFreePrints} onChange={(e) => handlePolicyFieldChange(pol.documentType, 'maxFreePrints', Number(e.target.value))} />
                </div>
                <div className="input-field">
                  <label>Ngưỡng duyệt Manager (0 = tắt)</label>
                  <input type="number" min={0} max={1000} disabled={!canManagePolicies} value={pol.requireApprovalAfterCount} onChange={(e) => handlePolicyFieldChange(pol.documentType, 'requireApprovalAfterCount', Number(e.target.value))} />
                </div>
                <div className="input-field">
                  <label>Giới hạn cứng tối đa (0 = mở)</label>
                  <input type="number" min={0} max={10000} disabled={!canManagePolicies} value={pol.hardMaxPrints} onChange={(e) => handlePolicyFieldChange(pol.documentType, 'hardMaxPrints', Number(e.target.value))} />
                </div>
                <div className="input-field">
                  <label>Ngưỡng cảnh báo bất thường</label>
                  <input type="number" min={0} max={100000} disabled={!canManagePolicies} value={pol.anomalyAlertThreshold} onChange={(e) => handlePolicyFieldChange(pol.documentType, 'anomalyAlertThreshold', Number(e.target.value))} />
                </div>
                <div className="input-field">
                  <label>Trạng thái chứng từ được phép in (JSON)</label>
                  <input type="text" disabled={!canManagePolicies} value={pol.allowedDocStatusesJson || '["*"]'} onChange={(e) => handlePolicyFieldChange(pol.documentType, 'allowedDocStatusesJson', e.target.value)} />
                </div>
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(260px, 1fr))', gap: '0.7rem', marginTop: '0.7rem' }}>
                <div className="input-field">
                  <label>Watermark khi in lại (hỗ trợ {'{{PrintSequenceNo}}'})</label>
                  <input type="text" disabled={!canManagePolicies} value={pol.reprintWatermarkText || ''} onChange={(e) => handlePolicyFieldChange(pol.documentType, 'reprintWatermarkText', e.target.value)} />
                </div>
                <div className="input-field">
                  <label>Watermark khi chứng từ nháp (DRAFT)</label>
                  <input type="text" disabled={!canManagePolicies} value={pol.draftWatermarkText || ''} onChange={(e) => handlePolicyFieldChange(pol.documentType, 'draftWatermarkText', e.target.value)} />
                </div>
              </div>

              <div style={{ display: 'flex', gap: '1.2rem', flexWrap: 'wrap', marginTop: '0.75rem', fontSize: '0.84rem' }}>
                {[
                  ['requireReprintReason', 'Bắt buộc nhập lý do từ lần in thứ 2'],
                  ['watermarkOnReprint', 'Tự đóng dấu Watermark bản sao'],
                  ['watermarkOnDraft', 'Đóng dấu Bản nháp'],
                  ['archivePdfOnFirstPrint', 'Tự động lưu bản chụp lần in đầu tiên (Archive Snapshot)'],
                ].map(([k, lbl]) => (
                  <label key={k} style={{ display: 'inline-flex', alignItems: 'center', gap: 6, cursor: 'pointer' }}>
                    <input type="checkbox" disabled={!canManagePolicies} checked={Boolean(pol[k])} onChange={(e) => handlePolicyFieldChange(pol.documentType, k, e.target.checked)} />
                    {lbl}
                  </label>
                ))}
              </div>
            </div>
          ))}
        </div>
      )}

      {/* TAB 4: AUDIT LOGS, APPROVAL & RELEASE APPROVED */}
      {activeTab === 'audit' && canViewAudit && (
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
              <div className="stat-header"><span className="stat-title">Chờ duyệt / Đã duyệt chờ in</span></div>
              <strong className="stat-value tabular" style={{ color: 'var(--warning)' }}>
                {summary.PendingApprovalCount ?? summary.pendingApprovalCount ?? 0} chờ · {summary.ApprovedReadyCount ?? summary.approvedReadyCount ?? 0} sẵn sàng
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
            <strong>Xác thực chứng từ đã in (trong doanh nghiệp {activeOrg?.organizationCode}):</strong>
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
              <select className="table-input" value={auditFilters.documentType} onChange={(e) => setAuditFilters((p) => ({ ...p, documentType: e.target.value, page: 1 }))}>
                <option value="">Tất cả loại chứng từ</option>
                {Object.entries(DOC_TYPE_LABELS).map(([k, lbl]) => <option key={k} value={k}>{lbl}</option>)}
              </select>
              <input className="table-input" placeholder="Tìm số phiếu / mã lệnh in..." value={auditFilters.documentNo} onChange={(e) => setAuditFilters((p) => ({ ...p, documentNo: e.target.value, page: 1 }))} />
              <input className="table-input" placeholder="Lọc theo người in..." value={auditFilters.actorUsername} onChange={(e) => setAuditFilters((p) => ({ ...p, actorUsername: e.target.value, page: 1 }))} />
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.83rem' }}>
                <input type="checkbox" checked={auditFilters.onlyReprints} onChange={(e) => setAuditFilters((p) => ({ ...p, onlyReprints: e.target.checked, page: 1 }))} />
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
                  <th>Trạng thái &amp; Thao tác</th>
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
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>{formatDateTimeVN(j.CreatedAtUtc || j.createdAtUtc)}</div>
                        </td>
                        <td>
                          <strong>{j.DocumentNo || j.documentNo || j.DocumentId || j.documentId}</strong>
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>{DOC_TYPE_LABELS[j.DocumentType || j.documentType] || j.DocumentType || j.documentType}</div>
                        </td>
                        <td>
                          {j.TemplateNameSnapshot || j.templateNameSnapshot}
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}><code>{j.TemplateCodeSnapshot || j.templateCodeSnapshot}</code> · v{j.TemplateVersionNo ?? j.templateVersionNo}</div>
                        </td>
                        <td>
                          <span className={`badge ${seq > 1 ? 'badge-warning' : 'badge-success'}`}>Lần #{seq} {seq === 1 ? '(Gốc)' : '(Sao)'}</span>
                          <div className="text-muted" style={{ fontSize: '0.74rem' }}>{j.CopyCount ?? j.copyCount ?? 1} bản {(j.LabelCount ?? j.labelCount ?? 0) > 0 ? `· ${j.LabelCount ?? j.labelCount} tem` : ''}</div>
                        </td>
                        <td>
                          <strong>{j.ActorUsername || j.actorUsername}</strong>
                          {(j.ApprovedByUsername || j.approvedByUsername) && (
                            <div className="text-muted" style={{ fontSize: '0.74rem' }}>Duyệt: {j.ApprovedByUsername || j.approvedByUsername}</div>
                          )}
                        </td>
                        <td>
                          {reasonCode && <div style={{ fontSize: '0.78rem' }}><strong>{REPRINT_REASON_LABELS[reasonCode] || reasonCode}</strong></div>}
                          {(j.ReprintNote || j.reprintNote) && <div className="text-muted" style={{ fontSize: '0.74rem' }}>{j.ReprintNote || j.reprintNote}</div>}
                          {(j.WatermarkApplied || j.watermarkApplied) && <div style={{ fontSize: '0.72rem', color: 'var(--warning)' }}>{j.WatermarkApplied || j.watermarkApplied}</div>}
                        </td>
                        <td>
                          <span className={`badge ${status === 'PRINTED_CONFIRMED' ? 'badge-success' : status === 'APPROVED_READY' ? 'badge-info' : status === 'PENDING_APPROVAL' ? 'badge-warning' : 'badge-secondary'}`}>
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
                          {status === 'APPROVED_READY' && (
                            <div style={{ marginTop: 4 }}>
                              <button type="button" className="btn-primary" style={{ padding: '0.22rem 0.5rem', fontSize: '0.74rem' }} onClick={() => handleReleaseApprovedJob(jobId)}>
                                <Printer size={12} /> In bản đã duyệt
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

      {/* TAB 5: PRINTERS */}
      {activeTab === 'printers' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          {canManagePrinters && (
            <form onSubmit={handleCreatePrinter} className="card" style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
              <div className="input-field">
                <label>Tên máy in (Windows / LAN)</label>
                <input required placeholder="VD: Zebra ZD421 - Kho HCM" value={printerForm.printerName} onChange={(e) => setPrinterForm((p) => ({ ...p, printerName: e.target.value }))} />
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
                <input placeholder="VD: \\\\PRINTSRV\\Zebra_ZD421 hoặc 192.168.1.50:9100" value={printerForm.connectionAddress} onChange={(e) => setPrinterForm((p) => ({ ...p, connectionAddress: e.target.value }))} />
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

      {/* MODAL CLONE TEMPLATE (PER-USER OR TENANT/BRANCH/WAREHOUSE) */}
      {cloneModal && (
        <div role="dialog" aria-modal="true" style={{ position: 'fixed', inset: 0, zIndex: 1200, background: 'rgba(15,23,42,0.6)', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '1rem' }}>
          <form onSubmit={handleConfirmClone} className="card" style={{ width: '100%', maxWidth: 500, padding: '1.25rem', background: 'var(--bg-surface)', border: '1px solid var(--border-subtle)' }}>
            <h3 style={{ marginTop: 0 }}>Nhân bản mẫu in tùy biến</h3>
            <p className="text-muted" style={{ fontSize: '0.84rem' }}>
              Tạo bản sao nháp (<code>DRAFT</code>) từ <code>{cloneModal.templateCode}</code>. Bản sao chỉ dùng in chính thức sau khi bạn tùy chỉnh và bấm <strong>Xuất bản</strong>.
            </p>
            <div className="input-field" style={{ marginBottom: '0.7rem' }}>
              <label>Phạm vi áp dụng (ScopeLevel)</label>
              <select value={cloneScope} onChange={(e) => setCloneScope(e.target.value)}>
                <option value="USER">Mẫu cá nhân dùng riêng của tôi (USER — không ảnh hưởng ai khác)</option>
                {canCreateTenantTpl && <option value="TENANT">Mẫu chung toàn Cửa hàng / Doanh nghiệp (TENANT)</option>}
                {canCreateTenantTpl && <option value="BRANCH">Mẫu riêng theo Chi nhánh (BRANCH)</option>}
                {canCreateTenantTpl && <option value="WAREHOUSE">Mẫu riêng theo Kho hàng (WAREHOUSE)</option>}
              </select>
            </div>
            {(cloneScope === 'BRANCH' || cloneScope === 'WAREHOUSE') && (
              <div className="input-field" style={{ marginBottom: '0.7rem' }}>
                <label>Mã Chi nhánh / Kho đích</label>
                <input value={cloneTargetCode} onChange={(e) => setCloneTargetCode(e.target.value)} placeholder="VD: HCM-MAIN hoặc WH-HCM-01" />
              </div>
            )}
            <div className="input-field" style={{ marginBottom: '0.7rem' }}>
              <label>Mã mẫu mới (duy nhất trong phạm vi)</label>
              <input required value={cloneCode} onChange={(e) => setCloneCode(e.target.value)} />
            </div>
            <div className="input-field" style={{ marginBottom: '1rem' }}>
              <label>Tên hiển thị mẫu in</label>
              <input required value={cloneName} onChange={(e) => setCloneName(e.target.value)} />
            </div>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
              <button type="button" className="btn-outline" onClick={() => setCloneModal(null)}>Hủy</button>
              <button type="submit" className="btn-primary"><Copy size={14} /> Tạo bản nháp</button>
            </div>
          </form>
        </div>
      )}

      {/* 3-COLUMN VISUAL DESIGNER & BARTENDER EDITOR MODAL */}
      {designerTarget && (
        <TemplateVisualDesigner
          template={designerTarget.template}
          version={designerTarget.version}
          dataset={designerTarget.dataset}
          isReadOnly={designerTarget.isReadOnly}
          canSave={designerTarget.canSave}
          canPublish={designerTarget.canPublish}
          onClose={() => setDesignerTarget(null)}
          onSaved={async (published, savedName) => {
            notify(
              'success',
              published
                ? `Đã xuất bản chính thức mẫu "${savedName}" — sẵn sàng in tại POS / Hóa đơn / Kho.`
                : `Đã lưu bản nháp mẫu "${savedName}".`
            );
            if (published) setDesignerTarget(null);
            await loadTemplatesAndDatasets();
          }}
        />
      )}
    </div>
  );
}
