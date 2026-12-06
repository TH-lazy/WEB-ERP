import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  Building2,
  CheckCircle,
  Clock,
  CreditCard,
  Edit,
  FolderTree,
  Globe,
  Phone,
  Plus,
  RefreshCw,
  Search,
  ShieldCheck,
  Star,
  X,
} from 'lucide-react';
import { purchaseService } from '../../../services/purchaseService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import {
  COOPERATION_STATUS_OPTIONS,
  PAYMENT_METHOD_OPTIONS,
  getIndustryMasterConfig,
  validateMasterCode,
  validateOptionalEmail,
  validateVietnameseTaxCode,
} from '../../../utils/masterDataIndustryConfig';

const INDUSTRY_TO_SUP_CAT = {
  'IND-MOBILE': 'SUP-TECH',
  'IND-PC': 'SUP-TECH',
  'IND-APPLIANCE': 'SUP-APPL',
  'IND-FASHION': 'SUP-FASH',
  'IND-FOOTWEAR': 'SUP-FASH',
  'IND-JEWELRY': 'SUP-JEW',
  'IND-BEAUTY': 'SUP-BEAU',
  'IND-FNB': 'SUP-FNB',
};

const KNOWN_INDUSTRY_SUP_CODES = new Set(Object.values(INDUSTRY_TO_SUP_CAT));

const PAYMENT_METHOD_LABEL = Object.fromEntries(PAYMENT_METHOD_OPTIONS.map((o) => [o.value, o.label]));
const COOP_STATUS_META = Object.fromEntries(COOPERATION_STATUS_OPTIONS.map((o) => [o.value, o]));

const EMPTY_SUPPLIER_FORM = {
  supplierId: null,
  supplierCode: '',
  supplierName: '',
  categoryId: '',
  taxCode: '',
  contactName: '',
  phoneNumber: '',
  email: '',
  billingEmail: '',
  addressLine: '',
  paymentTermDays: 30,
  creditLimit: 0,
  rating: 4.8,
  leadTimeDays: 3,
  minOrderValue: 0,
  defaultPaymentMethod: 'BANK_TRANSFER',
  cooperationStatus: 'ACTIVE',
  bankAccountNo: '',
  bankName: '',
  warrantyPolicyNotes: '',
  isActive: true,
};

const EMPTY_CATEGORY_FORM = {
  categoryId: null,
  categoryCode: '',
  categoryName: '',
  description: '',
  displayOrder: 1,
  defaultInspectionPolicy: '',
  isActive: true,
};

function SupplierMgmt() {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const indCfg = useMemo(() => getIndustryMasterConfig(activeOrg?.primaryIndustryCode), [activeOrg?.primaryIndustryCode]);
  const allowedSupCatCode = INDUSTRY_TO_SUP_CAT[activeOrg?.primaryIndustryCode] || null;

  const [activeTab, setActiveTab] = useState('suppliers'); // suppliers | categories
  const [suppliers, setSuppliers] = useState([]);
  const [categories, setCategories] = useState([]);
  const [search, setSearch] = useState('');
  const [selectedCategoryId, setSelectedCategoryId] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [apiMode, setApiMode] = useState('checking');
  const [feedback, setFeedback] = useState(null);

  const [showSupplierForm, setShowSupplierForm] = useState(false);
  const [supFormTab, setSupFormTab] = useState('basic'); // basic | trade | legal
  const [savingSupplier, setSavingSupplier] = useState(false);
  const [supForm, setSupForm] = useState(EMPTY_SUPPLIER_FORM);

  const [showCategoryForm, setShowCategoryForm] = useState(false);
  const [savingCategory, setSavingCategory] = useState(false);
  const [catForm, setCatForm] = useState(EMPTY_CATEGORY_FORM);

  const loadData = useCallback(async () => {
    try {
      const [supList, catList] = await Promise.all([
        purchaseService.getSuppliers(search.trim(), selectedCategoryId, statusFilter),
        purchaseService.getSupplierCategories(true),
      ]);
      const normalizedCats = (Array.isArray(catList) ? catList : [])
        .map((c) => ({
          categoryId: c.categoryId || c.CategoryId,
          categoryCode: c.categoryCode || c.CategoryCode,
          categoryName: c.categoryName || c.CategoryName,
          description: c.description || c.Description || '',
          displayOrder: Number(c.displayOrder ?? c.DisplayOrder ?? 0),
          defaultInspectionPolicy: c.defaultInspectionPolicy || c.DefaultInspectionPolicy || '',
          supplierCount: Number(c.supplierCount ?? c.SupplierCount ?? 0),
          isActive: c.isActive ?? c.IsActive ?? true,
        }))
        .filter((c) => !allowedSupCatCode || !KNOWN_INDUSTRY_SUP_CODES.has(c.categoryCode) || c.categoryCode === allowedSupCatCode);

      const normalizedSups = (Array.isArray(supList) ? supList : []).map((s) => {
        const isActive = s.isActive ?? s.IsActive ?? true;
        return {
          supplierId: s.supplierId || s.SupplierId,
          supplierCode: s.supplierCode || s.SupplierCode,
          supplierName: s.supplierName || s.SupplierName,
          categoryId: s.categoryId || s.CategoryId || '',
          categoryCode: s.categoryCode || s.CategoryCode || '',
          categoryName: s.categoryName || s.CategoryName || '',
          taxCode: s.taxCode || s.TaxCode || '',
          contactName: s.contactName || s.ContactName || '',
          phoneNumber: s.phoneNumber || s.PhoneNumber || s.phone || '',
          email: s.email || s.Email || '',
          billingEmail: s.billingEmail || s.BillingEmail || '',
          addressLine: s.addressLine || s.AddressLine || '',
          paymentTermDays: Number(s.paymentTermDays ?? s.PaymentTermDays ?? 30),
          creditLimit: Number(s.creditLimit ?? s.CreditLimit ?? 0),
          rating: Number(s.rating ?? s.Rating ?? 4.8),
          leadTimeDays: Number(s.leadTimeDays ?? s.LeadTimeDays ?? 3),
          minOrderValue: Number(s.minOrderValue ?? s.MinOrderValue ?? 0),
          defaultPaymentMethod: s.defaultPaymentMethod || s.DefaultPaymentMethod || 'BANK_TRANSFER',
          cooperationStatus: s.cooperationStatus || s.CooperationStatus || (isActive ? 'ACTIVE' : 'SUSPENDED'),
          bankAccountNo: s.bankAccountNo || s.BankAccountNo || '',
          bankName: s.bankName || s.BankName || '',
          warrantyPolicyNotes: s.warrantyPolicyNotes || s.WarrantyPolicyNotes || '',
          isActive,
        };
      });
      setCategories(normalizedCats);
      setSuppliers(normalizedSups);
      setApiMode('live');
    } catch {
      setCategories([]);
      setSuppliers([]);
      setApiMode('error');
    }
  }, [search, selectedCategoryId, statusFilter, allowedSupCatCode]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadData();
    }, 150);
    return () => clearTimeout(t);
  }, [loadData, activeOrgId]);

  const displayedSuppliers = useMemo(() => {
    const q = search.trim().toLowerCase();
    return suppliers.filter((s) => {
      const matchCat = !selectedCategoryId || s.categoryId === selectedCategoryId;
      const matchStatus = !statusFilter || s.cooperationStatus === statusFilter;
      const matchQ =
        !q ||
        (s.supplierName || '').toLowerCase().includes(q) ||
        (s.supplierCode || '').toLowerCase().includes(q) ||
        (s.taxCode || '').toLowerCase().includes(q) ||
        (s.phoneNumber || '').toLowerCase().includes(q) ||
        (s.billingEmail || '').toLowerCase().includes(q);
      return matchCat && matchStatus && matchQ;
    });
  }, [suppliers, search, selectedCategoryId, statusFilter]);

  const openCreateSupplier = () => {
    const prefix = (activeOrg?.organizationCode || 'NCC').replace('STORE-', 'NCC-');
    const nextCode = `${prefix}-${String(suppliers.length + 1).padStart(3, '0')}`;
    setSupForm({
      ...EMPTY_SUPPLIER_FORM,
      supplierCode: nextCode,
      categoryId: selectedCategoryId || categories[0]?.categoryId || '',
      leadTimeDays: indCfg.supplier.defaultLeadTimeDays ?? 3,
    });
    setSupFormTab('basic');
    setShowSupplierForm(true);
    setActiveTab('suppliers');
    setFeedback(null);
  };

  const openEditSupplier = (sup) => {
    setSupForm({ ...EMPTY_SUPPLIER_FORM, ...sup });
    setSupFormTab('basic');
    setShowSupplierForm(true);
    setFeedback(null);
  };

  const handleSaveSupplier = async (e) => {
    e.preventDefault();
    setFeedback(null);

    if (!supForm.supplierId && supForm.supplierCode.trim()) {
      const codeErr = validateMasterCode(supForm.supplierCode, 'Mã nhà cung cấp');
      if (codeErr) {
        setSupFormTab('basic');
        return setFeedback({ type: 'error', text: codeErr });
      }
    }
    if (!supForm.supplierName.trim()) {
      setSupFormTab('basic');
      return setFeedback({ type: 'error', text: 'Tên nhà cung cấp không được để trống.' });
    }
    const emailErr = validateOptionalEmail(supForm.email, 'Email đặt hàng');
    if (emailErr) {
      setSupFormTab('basic');
      return setFeedback({ type: 'error', text: emailErr });
    }
    const billingErr = validateOptionalEmail(supForm.billingEmail, 'Email nhận hóa đơn / kế toán');
    if (billingErr) {
      setSupFormTab('trade');
      return setFeedback({ type: 'error', text: billingErr });
    }
    const taxErr = validateVietnameseTaxCode(supForm.taxCode);
    if (taxErr) {
      setSupFormTab('legal');
      return setFeedback({ type: 'error', text: taxErr });
    }
    const ratingVal = Number(supForm.rating);
    if (Number.isNaN(ratingVal) || ratingVal < 1 || ratingVal > 5) {
      setSupFormTab('trade');
      return setFeedback({ type: 'error', text: 'Điểm SLA phải nằm trong khoảng 1.0 – 5.0.' });
    }

    setSavingSupplier(true);
    try {
      const payload = {
        supplierCode: supForm.supplierCode.trim().toUpperCase(),
        supplierName: supForm.supplierName.trim(),
        categoryId: supForm.categoryId || null,
        taxCode: supForm.taxCode.trim() || null,
        contactName: supForm.contactName.trim() || null,
        phoneNumber: supForm.phoneNumber.trim() || null,
        email: supForm.email.trim() || null,
        billingEmail: supForm.billingEmail.trim() || null,
        addressLine: supForm.addressLine.trim() || null,
        paymentTermDays: Math.max(0, Number(supForm.paymentTermDays) || 0),
        creditLimit: Math.max(0, Number(supForm.creditLimit) || 0),
        rating: ratingVal,
        leadTimeDays: Math.max(0, Number(supForm.leadTimeDays) || 0),
        minOrderValue: Math.max(0, Number(supForm.minOrderValue) || 0),
        defaultPaymentMethod: supForm.defaultPaymentMethod || 'BANK_TRANSFER',
        cooperationStatus: supForm.cooperationStatus || 'ACTIVE',
        bankAccountNo: supForm.bankAccountNo.trim() || null,
        bankName: supForm.bankName.trim() || null,
        warrantyPolicyNotes: supForm.warrantyPolicyNotes.trim() || null,
        isActive: supForm.cooperationStatus === 'ACTIVE',
      };

      if (supForm.supplierId) {
        await purchaseService.updateSupplier(supForm.supplierId, payload);
        setFeedback({ type: 'success', text: `Đã cập nhật nhà cung cấp "${payload.supplierName}".` });
      } else {
        const res = await purchaseService.createSupplier(payload);
        const genCode = res?.data?.supplierCode || res?.supplierCode || payload.supplierCode;
        setFeedback({ type: 'success', text: `Đã thêm mới nhà cung cấp ${genCode} — ${payload.supplierName}.` });
      }
      setShowSupplierForm(false);
      setSupForm(EMPTY_SUPPLIER_FORM);
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể lưu nhà cung cấp. Kiểm tra PurchaseService (:5104).' });
    } finally {
      setSavingSupplier(false);
    }
  };

  const openCreateCategory = () => {
    setCatForm({
      ...EMPTY_CATEGORY_FORM,
      categoryCode: `SUP-${String(categories.length + 1).padStart(2, '0')}`,
      displayOrder: categories.length + 1,
      isActive: true,
    });
    setShowCategoryForm(true);
    setActiveTab('categories');
    setFeedback(null);
  };

  const openEditCategory = (cat) => {
    setCatForm({
      categoryId: cat.categoryId,
      categoryCode: cat.categoryCode,
      categoryName: cat.categoryName,
      description: cat.description || '',
      displayOrder: Number(cat.displayOrder ?? 0),
      defaultInspectionPolicy: cat.defaultInspectionPolicy || '',
      isActive: cat.isActive ?? true,
    });
    setShowCategoryForm(true);
    setFeedback(null);
  };

  const handleSaveCategory = async (e) => {
    e.preventDefault();
    setFeedback(null);

    if (!catForm.categoryId) {
      const codeErr = validateMasterCode(catForm.categoryCode, 'Mã danh mục NCC');
      if (codeErr) return setFeedback({ type: 'error', text: codeErr });
    }
    if (!catForm.categoryName.trim()) {
      return setFeedback({ type: 'error', text: 'Tên danh mục nhà cung cấp không được để trống.' });
    }

    setSavingCategory(true);
    try {
      const payload = {
        categoryCode: catForm.categoryCode.trim().toUpperCase(),
        categoryName: catForm.categoryName.trim(),
        description: catForm.description.trim() || null,
        displayOrder: Number(catForm.displayOrder) || 0,
        defaultInspectionPolicy: catForm.defaultInspectionPolicy.trim() || null,
        isActive: Boolean(catForm.isActive),
      };
      if (catForm.categoryId) {
        await purchaseService.updateSupplierCategory(catForm.categoryId, payload);
        setFeedback({ type: 'success', text: `Đã cập nhật danh mục nhà cung cấp "${payload.categoryName}".` });
      } else {
        await purchaseService.createSupplierCategory(payload);
        setFeedback({ type: 'success', text: `Đã tạo danh mục nhà cung cấp ${payload.categoryCode} — ${payload.categoryName}.` });
      }
      setShowCategoryForm(false);
      setCatForm(EMPTY_CATEGORY_FORM);
      await loadData();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể lưu danh mục nhà cung cấp.' });
    } finally {
      setSavingCategory(false);
    }
  };

  const pagedSuppliers = displayedSuppliers.slice((page - 1) * pageSize, page * pageSize);

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Nhà cung cấp & Danh mục NCC ({activeOrg?.organizationName})</h1>
          <p>
            Quản lý phân nhóm cung ứng ngành <strong>{indCfg.industryName}</strong>, điều khoản giao hàng (Lead time, MOQ),
            tài khoản thanh toán và chính sách bảo hành/kiểm định NCC.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live Purchase API (:5104)' : 'Mất kết nối API'}
          </span>
          <button type="button" className="btn-outline" onClick={loadData}>
            <RefreshCw size={15} /> Làm mới
          </button>
          <button type="button" className="btn-outline" onClick={openCreateCategory}>
            <FolderTree size={15} /> Thêm Danh mục NCC
          </button>
          <button type="button" className="btn-primary" onClick={openCreateSupplier}>
            <Plus size={16} /> Thêm Nhà cung cấp
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="tabs-bar">
        <button
          type="button"
          className={`tab-btn ${activeTab === 'suppliers' ? 'active' : ''}`}
          onClick={() => setActiveTab('suppliers')}
        >
          Danh sách Nhà cung cấp ({suppliers.length})
        </button>
        <button
          type="button"
          className={`tab-btn ${activeTab === 'categories' ? 'active' : ''}`}
          onClick={() => setActiveTab('categories')}
        >
          Danh mục Nhà cung cấp ({categories.length})
        </button>
      </div>

      {showSupplierForm && (
        <form onSubmit={handleSaveSupplier} className="card form-section">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h3 style={{ border: 'none', padding: 0 }}>
              {supForm.supplierId ? `Chỉnh sửa Nhà cung cấp (${supForm.supplierCode})` : 'Thêm mới Nhà cung cấp'}
            </h3>
            <button type="button" className="btn-icon-sm" onClick={() => setShowSupplierForm(false)}>
              <X size={15} />
            </button>
          </div>

          <div className="tabs-bar" style={{ marginBottom: '0.75rem' }}>
            <button type="button" className={`tab-btn ${supFormTab === 'basic' ? 'active' : ''}`} onClick={() => setSupFormTab('basic')}>
              <Building2 size={14} /> 1. Thông tin cơ bản (*)
            </button>
            <button type="button" className={`tab-btn ${supFormTab === 'trade' ? 'active' : ''}`} onClick={() => setSupFormTab('trade')}>
              <Clock size={14} /> 2. Giao dịch & Đặt hàng
            </button>
            <button type="button" className={`tab-btn ${supFormTab === 'legal' ? 'active' : ''}`} onClick={() => setSupFormTab('legal')}>
              <CreditCard size={14} /> 3. Pháp lý, Ngân hàng & Bảo hành
            </button>
          </div>

          {supFormTab === 'basic' && (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Mã nhà cung cấp (để trống = Tự sinh NCC-00001)</label>
                <input
                  disabled={Boolean(supForm.supplierId)}
                  value={supForm.supplierCode}
                  onChange={(e) => setSupForm({ ...supForm, supplierCode: e.target.value.toUpperCase() })}
                  placeholder="Để trống để tự sinh (VD: NCC-00001)"
                />
              </div>
              <div className="input-field">
                <label>Tên nhà cung cấp *</label>
                <input
                  required
                  value={supForm.supplierName}
                  onChange={(e) => setSupForm({ ...supForm, supplierName: e.target.value })}
                  placeholder={indCfg.supplier.namePlaceholder}
                />
              </div>
              <div className="input-field">
                <label>Danh mục nhà cung cấp</label>
                <select value={supForm.categoryId} onChange={(e) => setSupForm({ ...supForm, categoryId: e.target.value })}>
                  <option value="">-- Chọn danh mục --</option>
                  {categories.map((c) => (
                    <option key={c.categoryId} value={c.categoryId}>
                      {c.categoryCode} — {c.categoryName}
                    </option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Trạng thái hợp tác</label>
                <select value={supForm.cooperationStatus} onChange={(e) => setSupForm({ ...supForm, cooperationStatus: e.target.value })}>
                  {COOPERATION_STATUS_OPTIONS.map((o) => (
                    <option key={o.value} value={o.value}>{o.label}</option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Người liên hệ</label>
                <input
                  value={supForm.contactName}
                  onChange={(e) => setSupForm({ ...supForm, contactName: e.target.value })}
                  placeholder="VD: Nguyễn Văn An"
                />
              </div>
              <div className="input-field">
                <label>Số điện thoại</label>
                <input
                  value={supForm.phoneNumber}
                  onChange={(e) => setSupForm({ ...supForm, phoneNumber: e.target.value })}
                  placeholder="VD: 028 3822 9988"
                />
              </div>
              <div className="input-field">
                <label>Email đặt hàng (PO)</label>
                <input
                  type="email"
                  value={supForm.email}
                  onChange={(e) => setSupForm({ ...supForm, email: e.target.value })}
                  placeholder="orders@supplier.vn"
                />
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>Địa chỉ trụ sở / kho giao hàng</label>
                <input
                  value={supForm.addressLine}
                  onChange={(e) => setSupForm({ ...supForm, addressLine: e.target.value })}
                  placeholder="Số nhà, đường, quận/huyện, tỉnh/thành phố..."
                />
              </div>
            </div>
          )}

          {supFormTab === 'trade' && (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Email nhận hóa đơn / kế toán</label>
                <input
                  type="email"
                  value={supForm.billingEmail}
                  onChange={(e) => setSupForm({ ...supForm, billingEmail: e.target.value })}
                  placeholder="accounting@supplier.vn"
                />
              </div>
              <div className="input-field">
                <label>Hình thức thanh toán mặc định</label>
                <select
                  value={supForm.defaultPaymentMethod}
                  onChange={(e) => setSupForm({ ...supForm, defaultPaymentMethod: e.target.value })}
                >
                  {PAYMENT_METHOD_OPTIONS.map((o) => (
                    <option key={o.value} value={o.value}>{o.label}</option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Thời gian giao hàng dự kiến / Lead time (ngày)</label>
                <input
                  type="number"
                  min="0"
                  max="365"
                  value={supForm.leadTimeDays}
                  onChange={(e) => setSupForm({ ...supForm, leadTimeDays: e.target.value })}
                />
              </div>
              <div className="input-field">
                <label>Giá trị đặt tối thiểu — MOQ (₫)</label>
                <input
                  type="number"
                  min="0"
                  step="100000"
                  value={supForm.minOrderValue}
                  onChange={(e) => setSupForm({ ...supForm, minOrderValue: e.target.value })}
                />
              </div>
              <div className="input-field">
                <label>Công nợ thanh toán (ngày)</label>
                <input
                  type="number"
                  min="0"
                  max="365"
                  value={supForm.paymentTermDays}
                  onChange={(e) => setSupForm({ ...supForm, paymentTermDays: e.target.value })}
                />
              </div>
              <div className="input-field">
                <label>Hạn mức tín dụng (₫)</label>
                <input
                  type="number"
                  min="0"
                  step="1000000"
                  value={supForm.creditLimit}
                  onChange={(e) => setSupForm({ ...supForm, creditLimit: e.target.value })}
                />
              </div>
              <div className="input-field">
                <label>Điểm SLA (1.0 – 5.0)</label>
                <input
                  type="number"
                  step="0.1"
                  min="1"
                  max="5"
                  value={supForm.rating}
                  onChange={(e) => setSupForm({ ...supForm, rating: e.target.value })}
                />
              </div>
            </div>
          )}

          {supFormTab === 'legal' && (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Mã số thuế (MST)</label>
                <input
                  value={supForm.taxCode}
                  onChange={(e) => setSupForm({ ...supForm, taxCode: e.target.value })}
                  placeholder="VD: 0301445566 hoặc 0301445566-001"
                />
              </div>
              <div className="input-field">
                <label>Tên ngân hàng</label>
                <input
                  value={supForm.bankName}
                  onChange={(e) => setSupForm({ ...supForm, bankName: e.target.value })}
                  placeholder="VD: Vietcombank — CN TP.HCM"
                />
              </div>
              <div className="input-field">
                <label>Số tài khoản ngân hàng</label>
                <input
                  value={supForm.bankAccountNo}
                  onChange={(e) => setSupForm({ ...supForm, bankAccountNo: e.target.value })}
                  placeholder="VD: 0071001234567"
                />
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>Ghi chú điều khoản / chính sách bảo hành & đổi trả NCC</label>
                <textarea
                  rows={3}
                  value={supForm.warrantyPolicyNotes}
                  onChange={(e) => setSupForm({ ...supForm, warrantyPolicyNotes: e.target.value })}
                  placeholder={indCfg.supplier.warrantyPlaceholder}
                />
              </div>
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: '0.5rem' }}>
            <span className="text-muted" style={{ fontSize: '0.78rem' }}>
              Mã không dấu/khoảng trắng · MST chuẩn 10 số · SLA 1.0–5.0
            </span>
            <div style={{ display: 'flex', gap: '0.5rem' }}>
              <button type="button" className="btn-outline" onClick={() => setShowSupplierForm(false)}>Hủy</button>
              <button type="submit" className="btn-primary" disabled={savingSupplier}>
                {savingSupplier ? 'Đang lưu...' : supForm.supplierId ? 'Cập nhật NCC' : 'Lưu Nhà cung cấp'}
              </button>
            </div>
          </div>
        </form>
      )}

      {showCategoryForm && (
        <form onSubmit={handleSaveCategory} className="card form-section">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h3 style={{ border: 'none', padding: 0 }}>
              {catForm.categoryId ? `Chỉnh sửa Danh mục NCC (${catForm.categoryCode})` : 'Thêm Danh mục Nhà cung cấp'}
            </h3>
            <button type="button" className="btn-icon-sm" onClick={() => setShowCategoryForm(false)}>
              <X size={15} />
            </button>
          </div>
          <div className="input-group-grid">
            <div className="input-field">
              <label>Mã danh mục *</label>
              <input
                required
                disabled={Boolean(catForm.categoryId)}
                value={catForm.categoryCode}
                onChange={(e) => setCatForm({ ...catForm, categoryCode: e.target.value.toUpperCase() })}
                placeholder={indCfg.supplier.catCodePlaceholder}
              />
            </div>
            <div className="input-field">
              <label>Tên danh mục *</label>
              <input
                required
                value={catForm.categoryName}
                onChange={(e) => setCatForm({ ...catForm, categoryName: e.target.value })}
                placeholder={indCfg.supplier.catNamePlaceholder}
              />
            </div>
            <div className="input-field">
              <label>Mức ưu tiên / Thứ tự hiển thị</label>
              <input
                type="number"
                min="0"
                value={catForm.displayOrder}
                onChange={(e) => setCatForm({ ...catForm, displayOrder: e.target.value })}
              />
            </div>
            <div className="input-field">
              <label>Trạng thái hiển thị</label>
              <select
                value={catForm.isActive ? '1' : '0'}
                onChange={(e) => setCatForm({ ...catForm, isActive: e.target.value === '1' })}
              >
                <option value="1">Hoạt động</option>
                <option value="0">Tạm ẩn</option>
              </select>
            </div>
            <div className="input-field" style={{ gridColumn: '1 / -1' }}>
              <label>Mô tả nhóm cung ứng</label>
              <input
                value={catForm.description}
                onChange={(e) => setCatForm({ ...catForm, description: e.target.value })}
                placeholder="Mô tả phạm vi cung cấp của nhóm nhà cung cấp này..."
              />
            </div>
            <div className="input-field" style={{ gridColumn: '1 / -1' }}>
              <label>Chính sách kiểm định / đổi trả mặc định của nhóm</label>
              <textarea
                rows={2}
                value={catForm.defaultInspectionPolicy}
                onChange={(e) => setCatForm({ ...catForm, defaultInspectionPolicy: e.target.value })}
                placeholder={indCfg.supplier.inspectionPlaceholder}
              />
            </div>
          </div>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
            <button type="button" className="btn-outline" onClick={() => setShowCategoryForm(false)}>Hủy</button>
            <button type="submit" className="btn-primary" disabled={savingCategory}>
              {savingCategory ? 'Đang lưu...' : catForm.categoryId ? 'Cập nhật Danh mục' : 'Lưu Danh mục NCC'}
            </button>
          </div>
        </form>
      )}

      {activeTab === 'suppliers' ? (
        <>
          <div className="card table-filters">
            <div className="search-box">
              <Search size={17} />
              <input
                type="text"
                value={search}
                onChange={(e) => { setSearch(e.target.value); setPage(1); }}
                placeholder="Tìm tên NCC, mã NCC, MST, SĐT hoặc email kế toán..."
              />
            </div>
            <div className="filter-actions">
              <select
                className="filter-select"
                value={selectedCategoryId}
                onChange={(e) => { setSelectedCategoryId(e.target.value); setPage(1); }}
              >
                <option value="">Tất cả danh mục NCC</option>
                {categories.map((c) => (
                  <option key={c.categoryId} value={c.categoryId}>{c.categoryName}</option>
                ))}
              </select>
              <select
                className="filter-select"
                value={statusFilter}
                onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}
              >
                <option value="">Tất cả trạng thái hợp tác</option>
                {COOPERATION_STATUS_OPTIONS.map((o) => (
                  <option key={o.value} value={o.value}>{o.label}</option>
                ))}
              </select>
            </div>
          </div>

          <div className="card table-container">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Nhà cung cấp / MST</th>
                  <th>Danh mục</th>
                  <th>Liên hệ & Email</th>
                  <th>Giao hàng & Thanh toán</th>
                  <th>Công nợ / Hạn mức</th>
                  <th>SLA</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {pagedSuppliers.length === 0 ? (
                  <tr>
                    <td colSpan={8} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                      Chưa có nhà cung cấp nào cho cửa hàng {activeOrg?.organizationCode}.
                    </td>
                  </tr>
                ) : (
                  pagedSuppliers.map((s) => {
                    const stMeta = COOP_STATUS_META[s.cooperationStatus] || COOP_STATUS_META.ACTIVE;
                    return (
                      <tr key={s.supplierId}>
                        <td>
                          <strong>{s.supplierName}</strong>
                          <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                            <code>{s.supplierCode}</code>
                            {s.taxCode ? ` · MST: ${s.taxCode}` : ''}
                          </div>
                          {s.bankAccountNo && (
                            <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                              TK: {s.bankAccountNo} {s.bankName ? `(${s.bankName})` : ''}
                            </div>
                          )}
                        </td>
                        <td>
                          <span className="badge badge-info">{s.categoryName || 'Chưa phân nhóm'}</span>
                        </td>
                        <td>
                          <div>{s.contactName || '—'}</div>
                          <div className="text-muted" style={{ fontSize: '0.78rem', display: 'flex', alignItems: 'center', gap: 4 }}>
                            <Phone size={11} /> {s.phoneNumber || '—'}
                          </div>
                          {s.email && (
                            <div className="text-muted" style={{ fontSize: '0.75rem', display: 'flex', alignItems: 'center', gap: 4 }}>
                              <Globe size={11} /> PO: {s.email}
                            </div>
                          )}
                          {s.billingEmail && (
                            <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                              HĐ: {s.billingEmail}
                            </div>
                          )}
                        </td>
                        <td>
                          <div style={{ fontSize: '0.82rem', fontWeight: 500 }}>
                            {PAYMENT_METHOD_LABEL[s.defaultPaymentMethod] || s.defaultPaymentMethod}
                          </div>
                          <div className="text-muted" style={{ fontSize: '0.76rem' }}>
                            Lead time: <strong>{s.leadTimeDays} ngày</strong>
                            {s.minOrderValue > 0 ? ` · MOQ: ${Number(s.minOrderValue).toLocaleString('vi-VN')}₫` : ''}
                          </div>
                        </td>
                        <td className="tabular">
                          <div><strong>{s.paymentTermDays} ngày</strong></div>
                          <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                            HM: {Number(s.creditLimit || 0).toLocaleString('vi-VN')}₫
                          </div>
                        </td>
                        <td>
                          <span className="badge badge-warning" style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                            <Star size={11} /> {Number(s.rating || 4.8).toFixed(1)}
                          </span>
                        </td>
                        <td>
                          <span className={`badge ${stMeta.badge}`}>{stMeta.label}</span>
                        </td>
                        <td>
                          <button type="button" className="btn-outline btn-sm" onClick={() => openEditSupplier(s)}>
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
              totalCount={displayedSuppliers.length}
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
                <th width="70">Ưu tiên</th>
                <th>Mã danh mục</th>
                <th>Tên danh mục & Mô tả</th>
                <th>Chính sách kiểm định / đổi trả mặc định</th>
                <th className="num-cell">Số NCC</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {categories.length === 0 ? (
                <tr>
                  <td colSpan={7} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                    Chưa có danh mục nhà cung cấp nào.
                  </td>
                </tr>
              ) : (
                categories.map((c) => (
                  <tr key={c.categoryId}>
                    <td style={{ textAlign: 'center', fontWeight: 600 }}>{c.displayOrder}</td>
                    <td><code>{c.categoryCode}</code></td>
                    <td>
                      <strong>{c.categoryName}</strong>
                      {c.description && <div className="text-muted" style={{ fontSize: '0.78rem' }}>{c.description}</div>}
                    </td>
                    <td style={{ maxWidth: 360, fontSize: '0.82rem' }}>
                      {c.defaultInspectionPolicy ? (
                        <span style={{ display: 'inline-flex', gap: 5, alignItems: 'flex-start' }}>
                          <ShieldCheck size={14} style={{ flexShrink: 0, marginTop: 2, color: 'var(--color-primary)' }} />
                          <span>{c.defaultInspectionPolicy}</span>
                        </span>
                      ) : (
                        <span className="text-muted">Chưa thiết lập</span>
                      )}
                    </td>
                    <td className="num-cell tabular">{c.supplierCount}</td>
                    <td>
                      <span className={`badge ${c.isActive ? 'badge-success' : 'badge-neutral'}`}>
                        {c.isActive ? 'Hoạt động' : 'Tạm ẩn'}
                      </span>
                    </td>
                    <td>
                      <button type="button" className="btn-outline btn-sm" onClick={() => openEditCategory(c)}>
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
    </div>
  );
}

export default SupplierMgmt;
