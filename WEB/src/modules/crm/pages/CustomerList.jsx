import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  Award,
  Building2,
  CheckCircle,
  Download,
  Edit,
  FolderTree,
  Mail,
  Phone,
  Plus,
  QrCode,
  RefreshCw,
  Search,
  Star,
  User,
  X,
} from 'lucide-react';
import { crmService } from '../../../services/crmService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import CccdQrScannerModal from '../../../components/pos/CccdQrScannerModal';
import { formatVnd } from '../../../data/multiIndustrySeed';
import {
  LOYALTY_TIER_OPTIONS,
  getIndustryMasterConfig,
  validateMasterCode,
  validateOptionalEmail,
  validateVietnameseTaxCode,
} from '../../../utils/masterDataIndustryConfig';

const TIER_META = Object.fromEntries(LOYALTY_TIER_OPTIONS.map((t) => [t.value, t]));

const EMPTY_CUSTOMER_FORM = {
  customerId: null,
  customerCode: '',
  fullName: '',
  customerType: 'INDIVIDUAL',
  companyName: '',
  taxCode: '',
  invoiceEmail: '',
  creditLimit: 0,
  loyaltyTier: 'BRONZE',
  preferenceNotes: '',
  groupId: '',
  phone: '',
  email: '',
  identityNo: '',
  oldIdentityNo: '',
  dateOfBirth: '',
  gender: '',
  permanentAddress: '',
  identityIssuedDate: '',
  identityIssuedPlace: 'Cục Cảnh sát QLHC về TTXH',
  addressLine: '',
  notes: '',
  isActive: true,
};

const EMPTY_GROUP_FORM = {
  groupId: null,
  groupCode: '',
  groupName: '',
  discountPercent: 0,
  minPoints: 0,
  isActive: true,
};

function CustomerList() {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const indCfg = useMemo(() => getIndustryMasterConfig(activeOrg?.primaryIndustryCode), [activeOrg?.primaryIndustryCode]);
  const customerTypeLabelMap = useMemo(
    () => Object.fromEntries(indCfg.customer.types.map((t) => [t.value, t.label])),
    [indCfg.customer.types]
  );

  const [activeTab, setActiveTab] = useState('customers'); // customers | groups
  const [customers, setCustomers] = useState([]);
  const [groups, setGroups] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [search, setSearch] = useState('');
  const [selectedGroupId, setSelectedGroupId] = useState('');
  const [typeFilter, setTypeFilter] = useState('');
  const [apiMode, setApiMode] = useState('checking');
  const [feedback, setFeedback] = useState(null);

  const [showCustForm, setShowCustForm] = useState(false);
  const [showCccdQrModal, setShowCccdQrModal] = useState(false);
  const [custFormTab, setCustFormTab] = useState('basic'); // basic | company | loyalty
  const [savingCust, setSavingCust] = useState(false);
  const [custForm, setCustForm] = useState(EMPTY_CUSTOMER_FORM);

  const [showGroupForm, setShowGroupForm] = useState(false);
  const [savingGroup, setSavingGroup] = useState(false);
  const [groupForm, setGroupForm] = useState(EMPTY_GROUP_FORM);

  const loadData = useCallback(async () => {
    try {
      const [paged, grpList] = await Promise.all([
        crmService.getCustomers(search.trim(), page, pageSize, selectedGroupId, typeFilter),
        crmService.getCustomerGroups(true),
      ]);
      const normalizedGroups = (Array.isArray(grpList) ? grpList : []).map((g) => ({
        groupId: g.groupId || g.GroupId,
        groupCode: g.groupCode || g.GroupCode,
        groupName: g.groupName || g.GroupName,
        discountPercent: Number(g.discountPercent ?? g.DiscountPercent ?? 0),
        minPoints: Number(g.minPoints ?? g.MinPoints ?? 0),
        customerCount: Number(g.customerCount ?? g.CustomerCount ?? 0),
        isActive: g.isActive ?? g.IsActive ?? true,
      }));
      const rawItems = Array.isArray(paged?.items) ? paged.items : Array.isArray(paged) ? paged : [];
      const normalizedCusts = rawItems.map((c) => ({
        customerId: c.customerId || c.CustomerId,
        customerCode: c.customerCode || c.CustomerCode,
        fullName: c.fullName || c.FullName,
        phone: c.phone || c.Phone || '',
        email: c.email || c.Email || '',
        identityNo: c.identityNo || c.IdentityNo || '',
        oldIdentityNo: c.oldIdentityNo || c.OldIdentityNo || '',
        dateOfBirth: (c.dateOfBirth || c.DateOfBirth) ? String(c.dateOfBirth || c.DateOfBirth).slice(0, 10) : '',
        gender: c.gender || c.Gender || '',
        permanentAddress: c.permanentAddress || c.PermanentAddress || '',
        identityIssuedDate: (c.identityIssuedDate || c.IdentityIssuedDate) ? String(c.identityIssuedDate || c.IdentityIssuedDate).slice(0, 10) : '',
        identityIssuedPlace: c.identityIssuedPlace || c.IdentityIssuedPlace || '',
        customerType: c.customerType || c.CustomerType || 'INDIVIDUAL',
        companyName: c.companyName || c.CompanyName || '',
        taxCode: c.taxCode || c.TaxCode || '',
        invoiceEmail: c.invoiceEmail || c.InvoiceEmail || '',
        creditLimit: Number(c.creditLimit ?? c.CreditLimit ?? 0),
        loyaltyTier: c.loyaltyTier || c.LoyaltyTier || 'BRONZE',
        preferenceNotes: c.preferenceNotes || c.PreferenceNotes || '',
        groupId: c.groupId || c.GroupId || '',
        groupCode: c.groupCode || c.GroupCode || '',
        groupName: c.groupName || c.GroupName || 'Khách lẻ',
        addressLine: c.addressLine || c.AddressLine || '',
        notes: c.notes || c.Notes || '',
        pointBalance: Number(c.pointBalance ?? c.PointBalance ?? 0),
        totalDebt: Number(c.totalDebt ?? c.TotalDebt ?? 0),
        isActive: c.isActive ?? c.IsActive ?? true,
      }));
      setGroups(normalizedGroups);
      setCustomers(normalizedCusts);
      setTotalCount(Number(paged?.totalCount ?? normalizedCusts.length));
      setApiMode('live');
    } catch {
      setGroups([]);
      setCustomers([]);
      setTotalCount(0);
      setApiMode('error');
    }
  }, [search, page, pageSize, selectedGroupId, typeFilter]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadData();
    }, 150);
    return () => clearTimeout(t);
  }, [loadData, activeOrgId]);

  const openCreateCustomer = () => {
    const prefix = (activeOrg?.organizationCode || 'KH').replace('STORE-', 'KH-');
    const code = `${prefix}-${String(Date.now()).slice(-4)}`;
    setCustForm({
      ...EMPTY_CUSTOMER_FORM,
      customerCode: code,
      groupId: selectedGroupId || groups[0]?.groupId || '',
    });
    setCustFormTab('basic');
    setShowCustForm(true);
    setActiveTab('customers');
    setFeedback(null);
  };

  const openEditCustomer = (c) => {
    setCustForm({ ...EMPTY_CUSTOMER_FORM, ...c });
    setCustFormTab('basic');
    setShowCustForm(true);
    setFeedback(null);
  };

  const handleSaveCustomer = async (e) => {
    e.preventDefault();
    setFeedback(null);

    if (!custForm.customerId && custForm.customerCode.trim()) {
      const codeErr = validateMasterCode(custForm.customerCode, 'Mã khách hàng');
      if (codeErr) {
        setCustFormTab('basic');
        return setFeedback({ type: 'error', text: codeErr });
      }
    }
    if (!custForm.fullName.trim()) {
      setCustFormTab('basic');
      return setFeedback({ type: 'error', text: 'Họ tên / Người đại diện không được để trống.' });
    }
    const emailErr = validateOptionalEmail(custForm.email, 'Email liên hệ');
    if (emailErr) {
      setCustFormTab('basic');
      return setFeedback({ type: 'error', text: emailErr });
    }
    const invEmailErr = validateOptionalEmail(custForm.invoiceEmail, 'Email nhận hóa đơn GTGT');
    if (invEmailErr) {
      setCustFormTab('company');
      return setFeedback({ type: 'error', text: invEmailErr });
    }
    const taxErr = validateVietnameseTaxCode(custForm.taxCode);
    if (taxErr) {
      setCustFormTab('company');
      return setFeedback({ type: 'error', text: taxErr });
    }
    if (Number(custForm.creditLimit) < 0) {
      setCustFormTab('loyalty');
      return setFeedback({ type: 'error', text: 'Hạn mức công nợ không được âm.' });
    }

    setSavingCust(true);
    try {
      const payload = {
        customerCode: custForm.customerCode.trim().toUpperCase(),
        fullName: custForm.fullName.trim(),
        customerType: custForm.customerType || 'INDIVIDUAL',
        companyName: custForm.companyName.trim() || null,
        taxCode: custForm.taxCode.trim() || null,
        invoiceEmail: custForm.invoiceEmail.trim() || null,
        creditLimit: Math.max(0, Number(custForm.creditLimit) || 0),
        loyaltyTier: custForm.loyaltyTier || 'BRONZE',
        preferenceNotes: custForm.preferenceNotes.trim() || null,
        groupId: custForm.groupId || null,
        phone: custForm.phone.trim() || null,
        email: custForm.email.trim() || null,
        identityNo: custForm.identityNo.trim() || null,
        oldIdentityNo: custForm.oldIdentityNo.trim() || null,
        dateOfBirth: custForm.dateOfBirth || null,
        gender: custForm.gender || null,
        permanentAddress: custForm.permanentAddress.trim() || null,
        identityIssuedDate: custForm.identityIssuedDate || null,
        identityIssuedPlace: custForm.identityIssuedPlace.trim() || null,
        addressLine: custForm.addressLine.trim() || custForm.permanentAddress.trim() || null,
        notes: custForm.notes.trim() || null,
        isActive: Boolean(custForm.isActive),
      };
      if (custForm.customerId) {
        await crmService.updateCustomer(custForm.customerId, payload);
        setFeedback({ type: 'success', text: `Đã cập nhật hồ sơ khách hàng "${payload.fullName}".` });
      } else {
        const res = await crmService.createCustomer(payload);
        const genCode = res?.data?.customerCode || res?.customerCode || payload.customerCode;
        setFeedback({ type: 'success', text: `Đã thêm khách hàng ${genCode} — ${payload.fullName}.` });
      }
      setShowCustForm(false);
      setCustForm(EMPTY_CUSTOMER_FORM);
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể lưu khách hàng. Kiểm tra CrmService (:5105).' });
    } finally {
      setSavingCust(false);
    }
  };

  const openCreateGroup = () => {
    setGroupForm({ ...EMPTY_GROUP_FORM, groupCode: `GRP-${groups.length + 1}` });
    setShowGroupForm(true);
    setActiveTab('groups');
    setFeedback(null);
  };

  const openEditGroup = (g) => {
    setGroupForm({
      groupId: g.groupId,
      groupCode: g.groupCode,
      groupName: g.groupName,
      discountPercent: g.discountPercent,
      minPoints: g.minPoints,
      isActive: g.isActive ?? true,
    });
    setShowGroupForm(true);
    setFeedback(null);
  };

  const handleSaveGroup = async (e) => {
    e.preventDefault();
    setFeedback(null);
    if (!groupForm.groupId) {
      const codeErr = validateMasterCode(groupForm.groupCode, 'Mã nhóm khách hàng');
      if (codeErr) return setFeedback({ type: 'error', text: codeErr });
    }
    setSavingGroup(true);
    try {
      const payload = {
        groupCode: groupForm.groupCode.trim().toUpperCase(),
        groupName: groupForm.groupName.trim(),
        discountPercent: Math.max(0, Math.min(100, Number(groupForm.discountPercent) || 0)),
        minPoints: Math.max(0, Number(groupForm.minPoints) || 0),
        isActive: Boolean(groupForm.isActive),
      };
      if (groupForm.groupId) {
        await crmService.updateCustomerGroup(groupForm.groupId, payload);
        setFeedback({ type: 'success', text: `Đã cập nhật danh mục khách hàng "${payload.groupName}".` });
      } else {
        await crmService.createCustomerGroup(payload);
        setFeedback({ type: 'success', text: `Đã tạo danh mục khách hàng ${payload.groupCode} — ${payload.groupName}.` });
      }
      setShowGroupForm(false);
      setGroupForm(EMPTY_GROUP_FORM);
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể lưu danh mục khách hàng.' });
    } finally {
      setSavingGroup(false);
    }
  };

  const handleExportCsv = () => {
    const headers = ['MaKH', 'HoTen', 'LoaiKH', 'CongTy', 'MST', 'SDT', 'Email', 'HangTV', 'Diem', 'HanMucCongNo', 'DuNo'];
    const rows = customers.map((c) => [
      c.customerCode,
      c.fullName,
      customerTypeLabelMap[c.customerType] || c.customerType,
      c.companyName,
      c.taxCode,
      c.phone,
      c.email,
      TIER_META[c.loyaltyTier]?.label || c.loyaltyTier,
      c.pointBalance,
      c.creditLimit,
      c.totalDebt,
    ]);
    const csv = '\uFEFF' + [headers, ...rows].map((r) => r.map((v) => `"${String(v ?? '').replace(/"/g, '""')}"`).join(',')).join('\n');
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `khach-hang-${activeOrg?.organizationCode || 'store'}-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Khách hàng & Phân nhóm CRM ({activeOrg?.organizationName})</h1>
          <p>
            Quản lý hồ sơ khách hàng ngành <strong>{indCfg.industryName}</strong>: phân tách Khách lẻ / B2B / Đối tác,
            thông tin xuất Hóa đơn GTGT, hạn mức công nợ, hạng thành viên Loyalty và nhu cầu riêng.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live CRM API (:5105)' : 'Mất kết nối API'}
          </span>
          <button type="button" className="btn-outline" onClick={loadData}>
            <RefreshCw size={15} /> Làm mới
          </button>
          <button type="button" className="btn-outline" onClick={handleExportCsv} disabled={customers.length === 0}>
            <Download size={16} /> Xuất CSV
          </button>
          <button type="button" className="btn-outline" onClick={openCreateGroup}>
            <FolderTree size={15} /> Thêm Nhóm KH
          </button>
          <button type="button" className="btn-outline" onClick={() => setShowCccdQrModal(true)}>
            <QrCode size={15} /> Quét QR CCCD
          </button>
          <button type="button" className="btn-primary" onClick={openCreateCustomer}>
            <Plus size={16} /> Thêm Khách hàng
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <span className="stat-title">Tổng hồ sơ khách hàng ({activeOrg?.organizationCode})</span>
          <strong className="stat-value">{totalCount.toLocaleString('vi-VN')}</strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Tổng hạn mức công nợ cấp</span>
          <strong className="stat-value text-primary">
            {formatVnd(customers.reduce((s, c) => s + Number(c.creditLimit || 0), 0))}
          </strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Tổng dư nợ phải thu hiện tại</span>
          <strong className="stat-value text-warning">
            {formatVnd(customers.reduce((s, c) => s + Number(c.totalDebt || 0), 0))}
          </strong>
        </div>
      </div>

      <div className="tabs-bar">
        <button type="button" className={`tab-btn ${activeTab === 'customers' ? 'active' : ''}`} onClick={() => setActiveTab('customers')}>
          Hồ sơ Khách hàng ({totalCount})
        </button>
        <button type="button" className={`tab-btn ${activeTab === 'groups' ? 'active' : ''}`} onClick={() => setActiveTab('groups')}>
          Nhóm & Chính sách Chiết khấu ({groups.length})
        </button>
      </div>

      {showCustForm && (
        <form onSubmit={handleSaveCustomer} className="card form-section">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h3 style={{ border: 'none', padding: 0 }}>
              {custForm.customerId ? `Chỉnh sửa Khách hàng (${custForm.customerCode})` : 'Thêm mới Hồ sơ Khách hàng'}
            </h3>
            <button type="button" className="btn-icon-sm" onClick={() => setShowCustForm(false)}><X size={15} /></button>
          </div>

          <div className="tabs-bar" style={{ marginBottom: '0.75rem' }}>
            <button type="button" className={`tab-btn ${custFormTab === 'basic' ? 'active' : ''}`} onClick={() => setCustFormTab('basic')}>
              <User size={14} /> 1. Thông tin cơ bản (*)
            </button>
            <button type="button" className={`tab-btn ${custFormTab === 'company' ? 'active' : ''}`} onClick={() => setCustFormTab('company')}>
              <Building2 size={14} /> 2. Doanh nghiệp & Hóa đơn GTGT
            </button>
            <button type="button" className={`tab-btn ${custFormTab === 'loyalty' ? 'active' : ''}`} onClick={() => setCustFormTab('loyalty')}>
              <Award size={14} /> 3. Công nợ, Hạng TV & Nhu cầu
            </button>
          </div>

          {custFormTab === 'basic' && (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Mã khách hàng (để trống = Tự sinh KH-000001)</label>
                <input
                  disabled={Boolean(custForm.customerId)}
                  value={custForm.customerCode}
                  onChange={(e) => setCustForm({ ...custForm, customerCode: e.target.value.toUpperCase() })}
                  placeholder="Để trống để tự sinh (VD: KH-000001)"
                />
              </div>
              <div className="input-field">
                <label>Họ tên / Người đại diện *</label>
                <input
                  required
                  value={custForm.fullName}
                  onChange={(e) => setCustForm({ ...custForm, fullName: e.target.value })}
                  placeholder={indCfg.customer.namePlaceholder}
                />
              </div>
              <div className="input-field">
                <label>Loại khách hàng *</label>
                <select value={custForm.customerType} onChange={(e) => setCustForm({ ...custForm, customerType: e.target.value })}>
                  {indCfg.customer.types.map((t) => (
                    <option key={t.value} value={t.value}>{t.label}</option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Nhóm chiết khấu</label>
                <select value={custForm.groupId} onChange={(e) => setCustForm({ ...custForm, groupId: e.target.value })}>
                  <option value="">-- Chọn nhóm khách hàng --</option>
                  {groups.map((g) => (
                    <option key={g.groupId} value={g.groupId}>
                      {g.groupName} (CK {g.discountPercent}%)
                    </option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Số điện thoại *</label>
                <input
                  required
                  value={custForm.phone}
                  onChange={(e) => setCustForm({ ...custForm, phone: e.target.value })}
                  placeholder="0909123456"
                />
              </div>
              <div className="input-field">
                <label>Email liên hệ</label>
                <input
                  type="email"
                  value={custForm.email}
                  onChange={(e) => setCustForm({ ...custForm, email: e.target.value })}
                  placeholder="khachhang@email.vn"
                />
              </div>
              <div className="input-field">
                <label>Số CCCD / CMND</label>
                <div style={{ display: 'flex', gap: 6 }}>
                  <input
                    value={custForm.identityNo}
                    onChange={(e) => setCustForm({ ...custForm, identityNo: e.target.value })}
                    placeholder="VD: 079092001234"
                    style={{ flex: 1 }}
                  />
                  <button type="button" className="btn-outline btn-sm" onClick={() => setShowCccdQrModal(true)} title="Quét QR CCCD điền tự động">
                    <QrCode size={14} />
                  </button>
                </div>
              </div>
              <div className="input-field">
                <label>CMND cũ (9 số)</label>
                <input
                  value={custForm.oldIdentityNo}
                  onChange={(e) => setCustForm({ ...custForm, oldIdentityNo: e.target.value })}
                  placeholder="Nếu có từ QR CCCD"
                />
              </div>
              <div className="input-field">
                <label>Ngày sinh</label>
                <input
                  type="date"
                  value={custForm.dateOfBirth}
                  onChange={(e) => setCustForm({ ...custForm, dateOfBirth: e.target.value })}
                />
              </div>
              <div className="input-field">
                <label>Giới tính</label>
                <select value={custForm.gender} onChange={(e) => setCustForm({ ...custForm, gender: e.target.value })}>
                  <option value="">-- Chọn giới tính --</option>
                  <option value="MALE">Nam</option>
                  <option value="FEMALE">Nữ</option>
                  <option value="OTHER">Khác</option>
                </select>
              </div>
              <div className="input-field">
                <label>Ngày cấp CCCD</label>
                <input
                  type="date"
                  value={custForm.identityIssuedDate}
                  onChange={(e) => setCustForm({ ...custForm, identityIssuedDate: e.target.value })}
                />
              </div>
              <div className="input-field">
                <label>Nơi cấp CCCD</label>
                <input
                  value={custForm.identityIssuedPlace}
                  onChange={(e) => setCustForm({ ...custForm, identityIssuedPlace: e.target.value })}
                  placeholder="Cục Cảnh sát QLHC về TTXH"
                />
              </div>
              <div className="input-field">
                <label>Trạng thái hồ sơ</label>
                <select value={custForm.isActive ? '1' : '0'} onChange={(e) => setCustForm({ ...custForm, isActive: e.target.value === '1' })}>
                  <option value="1">Đang hoạt động</option>
                  <option value="0">Tạm khóa</option>
                </select>
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>Nơi thường trú (theo CCCD)</label>
                <input
                  value={custForm.permanentAddress}
                  onChange={(e) => setCustForm({ ...custForm, permanentAddress: e.target.value })}
                  placeholder="Nơi thường trú ghi trên CCCD..."
                />
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>Địa chỉ giao hàng / bảo hành</label>
                <input
                  value={custForm.addressLine}
                  onChange={(e) => setCustForm({ ...custForm, addressLine: e.target.value })}
                  placeholder="Số nhà, đường, quận/huyện, tỉnh/TP..."
                />
              </div>
            </div>
          )}

          {custFormTab === 'company' && (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Tên công ty / Tổ chức (Xuất Hóa đơn GTGT)</label>
                <input
                  value={custForm.companyName}
                  onChange={(e) => setCustForm({ ...custForm, companyName: e.target.value })}
                  placeholder={indCfg.customer.companyPlaceholder}
                />
              </div>
              <div className="input-field">
                <label>Mã số thuế doanh nghiệp (MST)</label>
                <input
                  value={custForm.taxCode}
                  onChange={(e) => setCustForm({ ...custForm, taxCode: e.target.value })}
                  placeholder="VD: 0301445566 hoặc 0301445566-001"
                />
              </div>
              <div className="input-field">
                <label>Email nhận Hóa đơn điện tử (GTGT)</label>
                <input
                  type="email"
                  value={custForm.invoiceEmail}
                  onChange={(e) => setCustForm({ ...custForm, invoiceEmail: e.target.value })}
                  placeholder="ketoan@company.vn"
                />
              </div>
            </div>
          )}

          {custFormTab === 'loyalty' && (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Hạn mức công nợ (₫) — Liên kết Công nợ phải thu</label>
                <input
                  type="number"
                  min="0"
                  step="1000000"
                  value={custForm.creditLimit}
                  onChange={(e) => setCustForm({ ...custForm, creditLimit: e.target.value })}
                />
              </div>
              <div className="input-field">
                <label>Hạng thành viên — Liên kết Điểm thưởng Loyalty</label>
                <select value={custForm.loyaltyTier} onChange={(e) => setCustForm({ ...custForm, loyaltyTier: e.target.value })}>
                  {LOYALTY_TIER_OPTIONS.map((t) => (
                    <option key={t.value} value={t.value}>{t.label}</option>
                  ))}
                </select>
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>{indCfg.customer.preferenceLabel}</label>
                <textarea
                  rows={2}
                  value={custForm.preferenceNotes}
                  onChange={(e) => setCustForm({ ...custForm, preferenceNotes: e.target.value })}
                  placeholder={indCfg.customer.preferencePlaceholder}
                />
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>Ghi chú nội bộ CSKH</label>
                <input
                  value={custForm.notes}
                  onChange={(e) => setCustForm({ ...custForm, notes: e.target.value })}
                  placeholder="Lịch sử chăm sóc, khung giờ liên hệ thuận tiện..."
                />
              </div>
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem', marginTop: '0.5rem' }}>
            <button type="button" className="btn-outline" onClick={() => setShowCustForm(false)}>Hủy</button>
            <button type="submit" className="btn-primary" disabled={savingCust}>
              {savingCust ? 'Đang lưu...' : custForm.customerId ? 'Cập nhật Khách hàng' : 'Lưu Khách hàng'}
            </button>
          </div>
        </form>
      )}

      {showGroupForm && (
        <form onSubmit={handleSaveGroup} className="card form-section">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h3 style={{ border: 'none', padding: 0 }}>
              {groupForm.groupId ? `Chỉnh sửa Nhóm KH (${groupForm.groupCode})` : 'Thêm Nhóm Khách hàng'}
            </h3>
            <button type="button" className="btn-icon-sm" onClick={() => setShowGroupForm(false)}><X size={15} /></button>
          </div>
          <div className="input-group-grid">
            <div className="input-field">
              <label>Mã nhóm *</label>
              <input
                required
                disabled={Boolean(groupForm.groupId)}
                value={groupForm.groupCode}
                onChange={(e) => setGroupForm({ ...groupForm, groupCode: e.target.value.toUpperCase() })}
                placeholder="VD: VIP-B2B"
              />
            </div>
            <div className="input-field">
              <label>Tên nhóm *</label>
              <input
                required
                value={groupForm.groupName}
                onChange={(e) => setGroupForm({ ...groupForm, groupName: e.target.value })}
                placeholder="VD: Đối tác Thân thiết"
              />
            </div>
            <div className="input-field">
              <label>Chiết khấu mặc định (%)</label>
              <input
                type="number"
                min="0"
                max="100"
                step="0.5"
                value={groupForm.discountPercent}
                onChange={(e) => setGroupForm({ ...groupForm, discountPercent: e.target.value })}
              />
            </div>
            <div className="input-field">
              <label>Điểm tối thiểu đạt hạng</label>
              <input
                type="number"
                min="0"
                value={groupForm.minPoints}
                onChange={(e) => setGroupForm({ ...groupForm, minPoints: e.target.value })}
              />
            </div>
          </div>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
            <button type="button" className="btn-outline" onClick={() => setShowGroupForm(false)}>Hủy</button>
            <button type="submit" className="btn-primary" disabled={savingGroup}>
              {savingGroup ? 'Đang lưu...' : 'Lưu Nhóm KH'}
            </button>
          </div>
        </form>
      )}

      {activeTab === 'customers' ? (
        <>
          <div className="card table-filters">
            <div className="search-box">
              <Search size={17} />
              <input
                type="text"
                value={search}
                onChange={(e) => { setSearch(e.target.value); setPage(1); }}
                placeholder="Tìm họ tên, tên công ty, mã KH, SĐT, MST hoặc CCCD..."
              />
            </div>
            <div className="filter-actions">
              <select
                className="filter-select"
                value={typeFilter}
                onChange={(e) => { setTypeFilter(e.target.value); setPage(1); }}
              >
                <option value="">Tất cả loại khách hàng</option>
                {indCfg.customer.types.map((t) => (
                  <option key={t.value} value={t.value}>{t.label}</option>
                ))}
              </select>
              <select
                className="filter-select"
                value={selectedGroupId}
                onChange={(e) => { setSelectedGroupId(e.target.value); setPage(1); }}
              >
                <option value="">Tất cả nhóm chiết khấu</option>
                {groups.map((g) => (
                  <option key={g.groupId} value={g.groupId}>{g.groupName}</option>
                ))}
              </select>
            </div>
          </div>

          <div className="card table-container">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Khách hàng / Công ty & MST</th>
                  <th>Loại KH & Nhóm</th>
                  <th>Liên hệ</th>
                  <th>Hạng TV & Điểm</th>
                  <th className="num-cell">Hạn mức / Dư nợ (₫)</th>
                  <th>Nhu cầu riêng</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {customers.length === 0 ? (
                  <tr>
                    <td colSpan={7} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                      Chưa có khách hàng nào cho cửa hàng {activeOrg?.organizationCode}. Nhấn &ldquo;Thêm Khách hàng&rdquo; để tạo mới.
                    </td>
                  </tr>
                ) : (
                  customers.map((c) => {
                    const tierMeta = TIER_META[c.loyaltyTier] || TIER_META.BRONZE;
                    return (
                      <tr key={c.customerId} style={{ opacity: c.isActive ? 1 : 0.6 }}>
                        <td>
                          <strong>{c.fullName}</strong>
                          <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                            <code>{c.customerCode}</code>
                            {c.identityNo ? ` · CCCD: ${c.identityNo}` : ''}
                          </div>
                          {c.companyName && (
                            <div style={{ fontSize: '0.76rem', color: 'var(--color-primary)' }}>
                              {c.companyName} {c.taxCode ? `(MST: ${c.taxCode})` : ''}
                            </div>
                          )}
                        </td>
                        <td>
                          <span className="badge badge-info">{customerTypeLabelMap[c.customerType] || c.customerType}</span>
                          <div className="text-muted" style={{ fontSize: '0.76rem', marginTop: 3 }}>
                            {c.groupName || 'Chưa phân nhóm'}
                          </div>
                        </td>
                        <td>
                          <div style={{ fontSize: '0.82rem', display: 'flex', alignItems: 'center', gap: 4 }}>
                            <Phone size={12} /> {c.phone || '—'}
                          </div>
                          {c.email && (
                            <div className="text-muted" style={{ fontSize: '0.76rem', display: 'flex', alignItems: 'center', gap: 4 }}>
                              <Mail size={11} /> {c.email}
                            </div>
                          )}
                        </td>
                        <td>
                          <span className={`badge ${tierMeta.badge}`}>{tierMeta.label}</span>
                          <div style={{ fontSize: '0.78rem', marginTop: 4 }}>
                            <Link to="/admin/crm/loyalty" style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                              <Star size={12} /> {Number(c.pointBalance || 0).toLocaleString('vi-VN')} điểm
                            </Link>
                          </div>
                        </td>
                        <td className="num-cell tabular">
                          <div className="text-muted" style={{ fontSize: '0.76rem' }}>
                            HM: {formatVnd(c.creditLimit || 0)}
                          </div>
                          <div>
                            <Link to="/admin/crm/debts" className={c.totalDebt > 0 ? 'text-warning' : 'text-success'} style={{ fontWeight: 600 }}>
                              Nợ: {formatVnd(c.totalDebt || 0)}
                            </Link>
                          </div>
                        </td>
                        <td style={{ maxWidth: 240, fontSize: '0.79rem' }}>
                          {c.preferenceNotes || <span className="text-muted">—</span>}
                        </td>
                        <td>
                          <button type="button" className="btn-outline btn-sm" onClick={() => openEditCustomer(c)}>
                            <Edit size={13} /> Sửa
                          </button>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
            <Pagination
              page={page}
              pageSize={pageSize}
              totalCount={totalCount}
              onPageChange={setPage}
              onPageSizeChange={(n) => { setPageSize(n); setPage(1); }}
            />
          </div>
        </>
      ) : (
        <div className="card table-container">
          <table className="data-table">
            <thead>
              <tr>
                <th>Mã nhóm</th>
                <th>Tên nhóm khách hàng</th>
                <th className="num-cell">Chiết khấu (%)</th>
                <th className="num-cell">Điểm tối thiểu</th>
                <th className="num-cell">Số KH</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {groups.length === 0 ? (
                <tr><td colSpan={7} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">Chưa có nhóm khách hàng nào.</td></tr>
              ) : (
                groups.map((g) => (
                  <tr key={g.groupId}>
                    <td><code>{g.groupCode}</code></td>
                    <td><strong>{g.groupName}</strong></td>
                    <td className="num-cell tabular">{g.discountPercent}%</td>
                    <td className="num-cell tabular">{Number(g.minPoints || 0).toLocaleString('vi-VN')}</td>
                    <td className="num-cell tabular">{g.customerCount}</td>
                    <td>
                      <span className={`badge ${g.isActive ? 'badge-success' : 'badge-neutral'}`}>
                        {g.isActive ? 'Hoạt động' : 'Tạm ẩn'}
                      </span>
                    </td>
                    <td>
                      <button type="button" className="btn-outline btn-sm" onClick={() => openEditGroup(g)}>
                        <Edit size={13} /> Sửa
                      </button>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      )}

      <CccdQrScannerModal
        isOpen={showCccdQrModal}
        onClose={() => setShowCccdQrModal(false)}
        onParsed={async (cccd) => {
          setFeedback(null);
          try {
            const existing = await crmService.lookupCustomerByIdentity(cccd.identityNo, '');
            if (existing) {
              setCustForm({
                ...EMPTY_CUSTOMER_FORM,
                customerId: existing.customerId || existing.CustomerId,
                customerCode: existing.customerCode || existing.CustomerCode || '',
                fullName: existing.fullName || existing.FullName || cccd.fullName,
                phone: existing.phone || existing.Phone || '',
                email: existing.email || existing.Email || '',
                identityNo: existing.identityNo || existing.IdentityNo || cccd.identityNo,
                oldIdentityNo: existing.oldIdentityNo || existing.OldIdentityNo || cccd.oldIdentityNo || '',
                dateOfBirth: (existing.dateOfBirth || existing.DateOfBirth) ? String(existing.dateOfBirth || existing.DateOfBirth).slice(0, 10) : (cccd.dateOfBirth || ''),
                gender: existing.gender || existing.Gender || cccd.gender || '',
                permanentAddress: existing.permanentAddress || existing.PermanentAddress || cccd.permanentAddress || '',
                identityIssuedDate: (existing.identityIssuedDate || existing.IdentityIssuedDate) ? String(existing.identityIssuedDate || existing.IdentityIssuedDate).slice(0, 10) : (cccd.identityIssuedDate || ''),
                identityIssuedPlace: existing.identityIssuedPlace || existing.IdentityIssuedPlace || cccd.identityIssuedPlace || '',
                addressLine: existing.addressLine || existing.AddressLine || cccd.permanentAddress || '',
                customerType: existing.customerType || existing.CustomerType || 'INDIVIDUAL',
                companyName: existing.companyName || existing.CompanyName || '',
                taxCode: existing.taxCode || existing.TaxCode || '',
                invoiceEmail: existing.invoiceEmail || existing.InvoiceEmail || '',
                creditLimit: Number(existing.creditLimit ?? existing.CreditLimit ?? 0),
                loyaltyTier: existing.loyaltyTier || existing.LoyaltyTier || 'BRONZE',
                preferenceNotes: existing.preferenceNotes || existing.PreferenceNotes || '',
                groupId: existing.groupId || existing.GroupId || '',
                notes: existing.notes || existing.Notes || '',
                isActive: existing.isActive ?? existing.IsActive ?? true,
              });
              setCustFormTab('basic');
              setShowCustForm(true);
              setActiveTab('customers');
              setFeedback({
                type: 'success',
                text: `Đã tìm thấy khách hàng cũ (${existing.customerCode || existing.CustomerCode}) trùng CCCD ${cccd.identityNo} — Mở chế độ cập nhật chống tạo trùng!`,
              });
              return;
            }
          } catch (lookupErr) {
            if (lookupErr?.status && lookupErr.status !== 404) {
              setFeedback({
                type: 'warning',
                text: `Không thể tra cứu trùng CCCD trên CRM (${lookupErr.message || `HTTP ${lookupErr.status}`}). Vui lòng kiểm tra kỹ trước khi lưu mới.`,
              });
            }
          }

          const prefix = (activeOrg?.organizationCode || 'KH').replace('STORE-', 'KH-');
          setCustForm((prev) => ({
            ...EMPTY_CUSTOMER_FORM,
            ...(showCustForm ? prev : {}),
            customerCode: (showCustForm && prev.customerCode) ? prev.customerCode : `${prefix}-${String(cccd.identityNo).slice(-6)}`,
            fullName: cccd.fullName || prev.fullName,
            identityNo: cccd.identityNo || '',
            oldIdentityNo: cccd.oldIdentityNo || '',
            dateOfBirth: cccd.dateOfBirth || '',
            gender: cccd.gender || '',
            permanentAddress: cccd.permanentAddress || '',
            addressLine: prev.addressLine || cccd.permanentAddress || '',
            identityIssuedDate: cccd.identityIssuedDate || '',
            identityIssuedPlace: cccd.identityIssuedPlace || 'Cục Cảnh sát QLHC về TTXH',
            groupId: prev.groupId || selectedGroupId || groups[0]?.groupId || '',
          }));
          setCustFormTab('basic');
          setShowCustForm(true);
          setActiveTab('customers');
          setFeedback({
            type: 'success',
            text: `Đã giải mã QR CCCD ${cccd.identityNo} (${cccd.fullName}) cục bộ — bổ sung SĐT rồi bấm Lưu Khách hàng.`,
          });
        }}
      />
    </div>
  );
}

export default CustomerList;
