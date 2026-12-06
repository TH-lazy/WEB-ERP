import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  CheckCircle,
  Edit3,
  Eye,
  EyeOff,
  GitMerge,
  Layers,
  Plus,
  RefreshCw,
  Search,
  Sliders,
  Sparkles,
  Trash2,
  X,
} from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { INDUSTRY_CATALOG } from '../../../data/organizationsConfig';
import {
  getIndustryMasterConfig,
  parseJsonSafe,
  validateMasterCode,
} from '../../../utils/masterDataIndustryConfig';

function CategoryManagement() {
  const { activeOrg } = useTenantAuth();
  const indCfg = useMemo(() => getIndustryMasterConfig(activeOrg?.primaryIndustryCode), [activeOrg?.primaryIndustryCode]);

  const [categories, setCategories] = useState([]);
  const [formulas, setFormulas] = useState([]);
  const [priceBoardItems, setPriceBoardItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [includeInactive, setIncludeInactive] = useState(false);
  const [selectedIndustry, setSelectedIndustry] = useState('ALL');
  const [search, setSearch] = useState('');
  const [toast, setToast] = useState(null);

  const [editModal, setEditModal] = useState(null);
  const [modalTab, setModalTab] = useState('basic'); // basic | attrs
  const [mergeModal, setMergeModal] = useState(null);
  const [saving, setSaving] = useState(false);

  const industryOptions = useMemo(() => {
    const fromOrg = (activeOrg?.industries || []).map((i) => ({
      code: i.industryCode,
      name: i.industryName || INDUSTRY_CATALOG[i.industryCode]?.name || i.industryCode,
    }));
    if (fromOrg.length > 0) return fromOrg;
    if (activeOrg?.primaryIndustryCode) {
      return [
        {
          code: activeOrg.primaryIndustryCode,
          name: INDUSTRY_CATALOG[activeOrg.primaryIndustryCode]?.name || activeOrg.primaryIndustryCode,
        },
      ];
    }
    return Object.entries(INDUSTRY_CATALOG).map(([code, v]) => ({ code, name: v.name }));
  }, [activeOrg]);

  const showToast = (type, text) => {
    setToast({ type, text });
    setTimeout(() => setToast(null), 4500);
  };

  const loadCategories = useCallback(async () => {
    setLoading(true);
    try {
      const [data, fList, boardRes] = await Promise.all([
        catalogService.getCategories({
          includeInactive,
          industryCode: selectedIndustry === 'ALL' ? undefined : selectedIndustry,
        }),
        catalogService.getPricingFormulas({ includeInactive: false }).catch(() => []),
        catalogService.getDailyPriceBoard({}).catch(() => ({ items: [] })),
      ]);
      setCategories(Array.isArray(data) ? data : []);
      setFormulas(Array.isArray(fList) ? fList : []);
      setPriceBoardItems(Array.isArray(boardRes?.items) ? boardRes.items : []);
    } catch (err) {
      showToast('error', err?.message || 'Không thể tải danh sách danh mục.');
    } finally {
      setLoading(false);
    }
  }, [includeInactive, selectedIndustry]);

  useEffect(() => {
    loadCategories();
  }, [loadCategories, activeOrg?.organizationId]);

  const categoryById = useMemo(() => {
    const map = {};
    categories.forEach((c) => { map[c.categoryId] = c; });
    return map;
  }, [categories]);

  const getHierarchyPath = useCallback((cat) => {
    const parts = [cat.categoryName];
    let cur = cat;
    const seen = new Set([cat.categoryId]);
    while (cur?.parentCategoryId && categoryById[cur.parentCategoryId] && !seen.has(cur.parentCategoryId)) {
      cur = categoryById[cur.parentCategoryId];
      seen.add(cur.categoryId);
      parts.unshift(cur.categoryName);
    }
    return parts;
  }, [categoryById]);

  const filtered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return categories.filter((c) => {
      if (!q) return true;
      return (
        (c.categoryCode || '').toLowerCase().includes(q) ||
        (c.categoryName || '').toLowerCase().includes(q) ||
        (c.industryCode || '').toLowerCase().includes(q)
      );
    });
  }, [categories, search]);

  const activeCategories = useMemo(() => categories.filter((c) => c.isActive), [categories]);

  const stats = useMemo(() => {
    const activeCount = categories.filter((c) => c.isActive).length;
    const inactiveCount = categories.length - activeCount;
    const totalActiveProducts = categories.reduce((sum, c) => sum + Number(c.productCount || 0), 0);
    const withSchemaCount = categories.filter((c) => parseJsonSafe(c.attributeSchemaJson, []).length > 0).length;
    return { activeCount, inactiveCount, totalActiveProducts, withSchemaCount };
  }, [categories]);

  const openCreateModal = () => {
    const defaultInd = selectedIndustry !== 'ALL'
      ? selectedIndustry
      : (activeOrg?.primaryIndustryCode || industryOptions[0]?.code || 'IND-PC');
    const cfg = getIndustryMasterConfig(defaultInd);
    setModalTab('basic');
    setEditModal({
      mode: 'create',
      categoryCode: '',
      categoryName: '',
      industryCode: defaultInd,
      parentCategoryId: '',
      displayOrder: activeCategories.length + 1,
      defaultVatRate: cfg.category.defaultVatRate ?? 10,
      showOnBackoffice: true,
      showOnStorefront: true,
      defaultPricingFormulaId: '',
      defaultPriceScheduleItemCode: '',
      isActive: true,
      attributeFields: cfg.category.presets[0]?.fields?.map((f) => ({ ...f })) || [],
    });
  };

  const openEditModal = (cat) => {
    const parsedFields = parseJsonSafe(cat.attributeSchemaJson, []);
    setModalTab('basic');
    setEditModal({
      mode: 'edit',
      categoryId: cat.categoryId,
      categoryCode: cat.categoryCode,
      categoryName: cat.categoryName,
      industryCode: cat.industryCode || activeOrg?.primaryIndustryCode || '',
      parentCategoryId: cat.parentCategoryId || '',
      displayOrder: Number(cat.displayOrder ?? 0),
      defaultVatRate: Number(cat.defaultVatRate ?? 10),
      showOnBackoffice: cat.showOnBackoffice ?? true,
      showOnStorefront: cat.showOnStorefront ?? true,
      defaultPricingFormulaId: cat.defaultPricingFormulaId || '',
      defaultPriceScheduleItemCode: cat.defaultPriceScheduleItemCode || '',
      isActive: Boolean(cat.isActive),
      attributeFields: Array.isArray(parsedFields) ? parsedFields : [],
    });
  };

  const handleSaveCategory = async (e) => {
    e.preventDefault();
    if (!editModal) return;

    if (editModal.mode === 'create' && editModal.categoryCode.trim()) {
      const codeErr = validateMasterCode(editModal.categoryCode, 'Mã danh mục ngành');
      if (codeErr) {
        setModalTab('basic');
        return showToast('error', codeErr);
      }
    }
    const vat = Number(editModal.defaultVatRate);
    if (Number.isNaN(vat) || vat < 0 || vat > 100) {
      setModalTab('basic');
      return showToast('error', 'Mức thuế GTGT mặc định phải từ 0% đến 100%.');
    }

    const cleanedAttrs = (editModal.attributeFields || [])
      .map((f, idx) => ({
        key: (f.key || `attr_${idx + 1}`).trim().toLowerCase().replace(/[^a-z0-9_]/g, '_'),
        label: (f.label || '').trim(),
        placeholder: (f.placeholder || '').trim(),
      }))
      .filter((f) => f.label);

    const schemaJson = cleanedAttrs.length > 0 ? JSON.stringify(cleanedAttrs) : null;

    setSaving(true);
    try {
      const common = {
        categoryName: editModal.categoryName.trim(),
        industryCode: editModal.industryCode || undefined,
        parentCategoryId: editModal.parentCategoryId || null,
        displayOrder: Number(editModal.displayOrder) || 0,
        attributeSchemaJson: schemaJson,
        defaultVatRate: vat,
        showOnBackoffice: Boolean(editModal.showOnBackoffice),
        showOnStorefront: Boolean(editModal.showOnStorefront),
        defaultPricingFormulaId: editModal.defaultPricingFormulaId || null,
        defaultPriceScheduleItemCode: editModal.defaultPriceScheduleItemCode || null,
        isActive: Boolean(editModal.isActive),
      };
      if (editModal.mode === 'create') {
        const created = await catalogService.createCategory({
          categoryCode: editModal.categoryCode.trim().toUpperCase(),
          ...common,
        });
        const genCode = created?.categoryCode || created?.CategoryCode || editModal.categoryCode.trim().toUpperCase();
        showToast('success', `Đã tạo danh mục "${common.categoryName}"${genCode ? ` (${genCode})` : ''} kèm ${cleanedAttrs.length} thuộc tính kỹ thuật.`);
      } else {
        await catalogService.updateCategory(editModal.categoryId, common);
        showToast('success', `Đã cập nhật danh mục "${common.categoryName}".`);
      }
      setEditModal(null);
      await loadCategories();
    } catch (err) {
      showToast('error', err?.message || 'Không thể lưu danh mục.');
    } finally {
      setSaving(false);
    }
  };

  const handleQuickToggle = async (cat) => {
    try {
      await catalogService.updateCategory(cat.categoryId, {
        categoryName: cat.categoryName,
        industryCode: cat.industryCode || undefined,
        parentCategoryId: cat.parentCategoryId || null,
        displayOrder: Number(cat.displayOrder ?? 0),
        attributeSchemaJson: cat.attributeSchemaJson || null,
        defaultVatRate: Number(cat.defaultVatRate ?? 10),
        showOnBackoffice: cat.showOnBackoffice ?? true,
        showOnStorefront: cat.showOnStorefront ?? true,
        isActive: !cat.isActive,
      });
      showToast('success', `${!cat.isActive ? 'Đã kích hoạt' : 'Đã ẩn'} danh mục "${cat.categoryName}".`);
      await loadCategories();
    } catch (err) {
      showToast('error', err?.message || 'Không thể đổi trạng thái danh mục.');
    }
  };

  const handleMerge = async (e) => {
    e.preventDefault();
    if (!mergeModal?.sourceCategoryId || !mergeModal?.targetCategoryId) return;
    setSaving(true);
    try {
      const res = await catalogService.mergeCategories({
        sourceCategoryId: mergeModal.sourceCategoryId,
        targetCategoryId: mergeModal.targetCategoryId,
        deactivateSource: Boolean(mergeModal.deactivateSource),
      });
      showToast('success', `Đã gom nhóm xong và chuyển ${res?.movedProductCount ?? 0} sản phẩm sang danh mục đích.`);
      setMergeModal(null);
      await loadCategories();
    } catch (err) {
      showToast('error', err?.message || 'Không thể gom nhóm danh mục.');
    } finally {
      setSaving(false);
    }
  };

  const modalIndustryCfg = useMemo(
    () => getIndustryMasterConfig(editModal?.industryCode || activeOrg?.primaryIndustryCode),
    [editModal?.industryCode, activeOrg?.primaryIndustryCode]
  );

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1 style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <Layers size={24} /> Quản lý Danh mục Ngành hàng ({activeOrg?.organizationName})
          </h1>
          <p>
            Xương sống phân cấp đa tầng ngành <strong>{indCfg.industryName}</strong> · Gắn bộ thuộc tính kỹ thuật động cho form Sản phẩm,
            thuế GTGT mặc định và kênh hiển thị (Backoffice / Storefront).
          </p>
        </div>
        <div className="header-buttons">
          <button
            type="button"
            className="btn-outline"
            onClick={() => setMergeModal({ sourceCategoryId: '', targetCategoryId: '', deactivateSource: true })}
          >
            <GitMerge size={16} /> Gom nhóm danh mục
          </button>
          <button type="button" className="btn-primary" onClick={openCreateModal}>
            <Plus size={16} /> Tạo danh mục mới
          </button>
        </div>
      </div>

      {toast && (
        <div className={`alert-banner ${toast.type === 'error' ? 'error' : 'success'}`}>
          <CheckCircle size={16} />
          <span>{toast.text}</span>
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <span className="stat-title">Danh mục đang hoạt động</span>
          <strong className="stat-value text-success">{stats.activeCount}</strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Đã gắn bộ thuộc tính kỹ thuật</span>
          <strong className="stat-value text-primary">{stats.withSchemaCount} / {categories.length}</strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Tổng sản phẩm hoạt động</span>
          <strong className="stat-value">{stats.totalActiveProducts.toLocaleString('vi-VN')}</strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Danh mục ẩn / gom cũ</span>
          <strong className="stat-value text-muted">{stats.inactiveCount}</strong>
        </div>
      </div>

      <div className="card table-filters">
        <div className="search-box">
          <Search size={15} />
          <input
            type="text"
            placeholder="Tìm mã danh mục, tên danh mục..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
          />
        </div>
        <div className="filter-actions">
          {industryOptions.length > 1 && (
            <select
              className="filter-select"
              value={selectedIndustry}
              onChange={(e) => setSelectedIndustry(e.target.value)}
            >
              <option value="ALL">Tất cả ngành của cửa hàng</option>
              {industryOptions.map((ind) => (
                <option key={ind.code} value={ind.code}>{ind.name}</option>
              ))}
            </select>
          )}
          <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.84rem', cursor: 'pointer' }}>
            <input
              type="checkbox"
              checked={includeInactive}
              onChange={(e) => setIncludeInactive(e.target.checked)}
            />
            Hiện danh mục đã ẩn
          </label>
          <button type="button" className="btn-outline btn-sm" onClick={loadCategories} disabled={loading}>
            <RefreshCw size={14} /> Làm mới
          </button>
        </div>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th width="64" style={{ textAlign: 'center' }}>Thứ tự</th>
              <th>Mã danh mục</th>
              <th>Tên danh mục & Phân cấp</th>
              <th>Thuộc tính kỹ thuật áp dụng</th>
              <th className="num-cell">Thuế GTGT</th>
              <th>Kênh hiển thị</th>
              <th className="num-cell">SP hoạt động</th>
              <th>Trạng thái</th>
              <th style={{ textAlign: 'right' }}>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr><td colSpan={9} style={{ textAlign: 'center', padding: 28 }}>Đang tải danh mục...</td></tr>
            ) : filtered.length === 0 ? (
              <tr><td colSpan={9} style={{ textAlign: 'center', padding: 28 }}>Chưa có danh mục nào phù hợp bộ lọc.</td></tr>
            ) : (
              filtered.map((cat) => {
                const pathParts = getHierarchyPath(cat);
                const attrs = parseJsonSafe(cat.attributeSchemaJson, []);
                const showBO = cat.showOnBackoffice ?? true;
                const showSF = cat.showOnStorefront ?? true;
                return (
                  <tr key={cat.categoryId} style={{ opacity: cat.isActive ? 1 : 0.6 }}>
                    <td style={{ textAlign: 'center', fontWeight: 600 }}>{cat.displayOrder}</td>
                    <td><code>{cat.categoryCode}</code></td>
                    <td>
                      <strong>{cat.categoryName}</strong>
                      {pathParts.length > 1 && (
                        <div className="text-muted" style={{ fontSize: '0.75rem' }}>
                          {pathParts.join(' → ')}
                        </div>
                      )}
                      {(cat.defaultFormulaCode || cat.defaultPriceScheduleItemCode) && (
                        <div style={{ display: 'flex', gap: 4, flexWrap: 'wrap', marginTop: 3 }}>
                          {cat.defaultFormulaCode && (
                            <span className="badge badge-info" style={{ fontSize: '0.7rem' }}>
                              CT: {cat.defaultFormulaCode}
                            </span>
                          )}
                          {cat.defaultPriceScheduleItemCode && (
                            <span className="badge badge-warning" style={{ fontSize: '0.7rem' }}>
                              Giá ngày: {cat.defaultPriceScheduleItemCode}
                            </span>
                          )}
                        </div>
                      )}
                    </td>
                    <td>
                      {attrs.length > 0 ? (
                        <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4 }}>
                          {attrs.slice(0, 4).map((a) => (
                            <span key={a.key} className="badge badge-neutral" style={{ fontSize: '0.72rem' }}>
                              {a.label}
                            </span>
                          ))}
                          {attrs.length > 4 && (
                            <span className="badge badge-info" style={{ fontSize: '0.72rem' }}>+{attrs.length - 4}</span>
                          )}
                        </div>
                      ) : (
                        <span className="text-muted" style={{ fontSize: '0.78rem' }}>Dùng mặc định ngành</span>
                      )}
                    </td>
                    <td className="num-cell tabular">
                      <strong>{Number(cat.defaultVatRate ?? 10)}%</strong>
                    </td>
                    <td>
                      <div style={{ display: 'flex', gap: 4, flexWrap: 'wrap' }}>
                        <span className={`badge ${showBO ? 'badge-info' : 'badge-neutral'}`} style={{ fontSize: '0.72rem' }}>
                          BO {showBO ? '✓' : '✕'}
                        </span>
                        <span className={`badge ${showSF ? 'badge-success' : 'badge-neutral'}`} style={{ fontSize: '0.72rem' }}>
                          SF {showSF ? '✓' : '✕'}
                        </span>
                      </div>
                    </td>
                    <td className="num-cell tabular">
                      <strong>{Number(cat.productCount || 0).toLocaleString('vi-VN')}</strong>
                    </td>
                    <td>
                      <span className={`badge ${cat.isActive ? 'badge-success' : 'badge-warning'}`}>
                        {cat.isActive ? 'Hoạt động' : 'Đã ẩn'}
                      </span>
                    </td>
                    <td style={{ textAlign: 'right' }}>
                      <div style={{ display: 'inline-flex', gap: 6 }}>
                        <button type="button" className="btn-outline btn-sm" onClick={() => openEditModal(cat)}>
                          <Edit3 size={13} /> Sửa
                        </button>
                        <button
                          type="button"
                          className="btn-outline btn-sm"
                          onClick={() => handleQuickToggle(cat)}
                          title={cat.isActive ? 'Ẩn danh mục' : 'Hiện lại danh mục'}
                        >
                          {cat.isActive ? <EyeOff size={13} /> : <Eye size={13} />}
                        </button>
                        <button
                          type="button"
                          className="btn-outline btn-sm"
                          onClick={() => setMergeModal({ sourceCategoryId: cat.categoryId, targetCategoryId: '', deactivateSource: true })}
                          title="Gom toàn bộ sản phẩm sang danh mục khác"
                        >
                          <GitMerge size={13} />
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      {/* Modal Tạo / Sửa Danh mục — 2 Tab chống rối */}
      {editModal && (
        <div className="modal-overlay" style={{ position: 'fixed', inset: 0, background: 'rgba(15,23,42,0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 1000, padding: 16 }}>
          <div className="card" style={{ width: '100%', maxWidth: 680, maxHeight: '90vh', overflowY: 'auto', padding: 20 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
              <h3 style={{ margin: 0 }}>
                {editModal.mode === 'create' ? 'Tạo danh mục ngành mới' : `Chỉnh sửa danh mục (${editModal.categoryCode})`}
              </h3>
              <button type="button" className="btn-icon-sm" onClick={() => setEditModal(null)}>
                <X size={16} />
              </button>
            </div>

            <div className="tabs-bar" style={{ marginBottom: 14 }}>
              <button type="button" className={`tab-btn ${modalTab === 'basic' ? 'active' : ''}`} onClick={() => setModalTab('basic')}>
                <Layers size={14} /> 1. Phân cấp, VAT & Hiển thị (*)
              </button>
              <button type="button" className={`tab-btn ${modalTab === 'attrs' ? 'active' : ''}`} onClick={() => setModalTab('attrs')}>
                <Sliders size={14} /> 2. Thuộc tính kỹ thuật ({editModal.attributeFields.length})
              </button>
            </div>

            <form onSubmit={handleSaveCategory} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              {modalTab === 'basic' ? (
                <div className="input-group-grid">
                  <div className="input-field">
                    <label>Mã danh mục ngành (để trống = Tự sinh DM-00001)</label>
                    <input
                      disabled={editModal.mode === 'edit'}
                      placeholder="Để trống để hệ thống tự sinh (VD: DM-00001)"
                      value={editModal.categoryCode}
                      onChange={(e) => setEditModal({ ...editModal, categoryCode: e.target.value.toUpperCase() })}
                    />
                  </div>
                  <div className="input-field">
                    <label>Tên hiển thị danh mục *</label>
                    <input
                      required
                      placeholder={modalIndustryCfg.category.namePlaceholder}
                      value={editModal.categoryName}
                      onChange={(e) => setEditModal({ ...editModal, categoryName: e.target.value })}
                    />
                  </div>
                  <div className="input-field">
                    <label>Danh mục cha (Phân cấp đa tầng)</label>
                    <select
                      value={editModal.parentCategoryId}
                      onChange={(e) => setEditModal({ ...editModal, parentCategoryId: e.target.value })}
                    >
                      <option value="">— Danh mục gốc (Cấp 1) —</option>
                      {activeCategories
                        .filter((c) => c.categoryId !== editModal.categoryId)
                        .map((c) => (
                          <option key={c.categoryId} value={c.categoryId}>
                            {getHierarchyPath(c).join(' → ')} ({c.categoryCode})
                          </option>
                        ))}
                    </select>
                  </div>
                  <div className="input-field">
                    <label>Ngành hàng</label>
                    <select
                      value={editModal.industryCode}
                      onChange={(e) => setEditModal({ ...editModal, industryCode: e.target.value })}
                    >
                      {industryOptions.map((ind) => (
                        <option key={ind.code} value={ind.code}>{ind.name}</option>
                      ))}
                    </select>
                  </div>
                  <div className="input-field">
                    <label>Mức thuế GTGT mặc định (%)</label>
                    <input
                      type="number"
                      step="0.5"
                      min="0"
                      max="100"
                      value={editModal.defaultVatRate}
                      onChange={(e) => setEditModal({ ...editModal, defaultVatRate: e.target.value })}
                    />
                  </div>
                  <div className="input-field">
                    <label>Thứ tự hiển thị</label>
                    <input
                      type="number"
                      min="0"
                      value={editModal.displayOrder}
                      onChange={(e) => setEditModal({ ...editModal, displayOrder: e.target.value })}
                    />
                  </div>
                  <div className="input-field">
                    <label>Công thức tính giá mặc định (V8.0)</label>
                    <select
                      value={editModal.defaultPricingFormulaId || ''}
                      onChange={(e) => setEditModal({ ...editModal, defaultPricingFormulaId: e.target.value })}
                    >
                      <option value="">— Không gắn công thức (Giá cố định) —</option>
                      {formulas.map((f) => (
                        <option key={f.formulaId} value={f.formulaId}>
                          {f.formulaCode} — {f.formulaName} ({f.calculationMode})
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="input-field">
                    <label>Mã Bảng Giá Ngày mặc định (V8.0)</label>
                    <select
                      value={editModal.defaultPriceScheduleItemCode || ''}
                      onChange={(e) => setEditModal({ ...editModal, defaultPriceScheduleItemCode: e.target.value })}
                    >
                      <option value="">— Theo công thức / Giá sản phẩm —</option>
                      {priceBoardItems.map((s) => (
                        <option key={s.itemCode} value={s.itemCode}>
                          {s.itemCode} — {s.itemName} ({s.unitCode})
                        </option>
                      ))}
                    </select>
                  </div>
                  <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                    <label>Phạm vi hiển thị & Trạng thái</label>
                    <div style={{ display: 'flex', gap: 18, flexWrap: 'wrap', paddingTop: 4 }}>
                      <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.86rem', cursor: 'pointer' }}>
                        <input
                          type="checkbox"
                          checked={editModal.showOnBackoffice}
                          onChange={(e) => setEditModal({ ...editModal, showOnBackoffice: e.target.checked })}
                        />
                        Hiển thị trên Backoffice (Quản trị & POS)
                      </label>
                      <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.86rem', cursor: 'pointer' }}>
                        <input
                          type="checkbox"
                          checked={editModal.showOnStorefront}
                          onChange={(e) => setEditModal({ ...editModal, showOnStorefront: e.target.checked })}
                        />
                        Hiển thị trên Storefront (Website bán hàng)
                      </label>
                      <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.86rem', cursor: 'pointer' }}>
                        <input
                          type="checkbox"
                          checked={editModal.isActive}
                          onChange={(e) => setEditModal({ ...editModal, isActive: e.target.checked })}
                        />
                        Đang hoạt động
                      </label>
                    </div>
                  </div>
                </div>
              ) : (
                <div style={{ display: 'grid', gap: 12 }}>
                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6, alignItems: 'center' }}>
                    <span className="text-muted" style={{ fontSize: '0.8rem', display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                      <Sparkles size={13} /> Mẫu nhanh ngành {modalIndustryCfg.industryName}:
                    </span>
                    {modalIndustryCfg.category.presets.map((preset) => (
                      <button
                        key={preset.name}
                        type="button"
                        className="btn-outline btn-sm"
                        onClick={() => setEditModal({ ...editModal, attributeFields: preset.fields.map((f) => ({ ...f })) })}
                      >
                        + {preset.name}
                      </button>
                    ))}
                  </div>

                  <p className="text-muted" style={{ fontSize: '0.8rem', margin: 0 }}>
                    Khi nhân viên tạo Sản phẩm thuộc danh mục này, màn hình Sản phẩm sẽ tự động hiển thị đúng các trường thông số kỹ thuật bên dưới.
                  </p>

                  {editModal.attributeFields.map((field, idx) => (
                    <div key={idx} style={{ display: 'grid', gridTemplateColumns: '1fr 120px 1.2fr 36px', gap: 8, alignItems: 'center' }}>
                      <input
                        placeholder="Tên thông số (VD: CPU / Tuổi vàng)"
                        value={field.label}
                        onChange={(e) => {
                          const next = [...editModal.attributeFields];
                          next[idx] = { ...next[idx], label: e.target.value };
                          setEditModal({ ...editModal, attributeFields: next });
                        }}
                      />
                      <input
                        placeholder="Mã khóa"
                        value={field.key}
                        onChange={(e) => {
                          const next = [...editModal.attributeFields];
                          next[idx] = { ...next[idx], key: e.target.value };
                          setEditModal({ ...editModal, attributeFields: next });
                        }}
                      />
                      <input
                        placeholder="Gợi ý nhập (VD: Intel Core i7...)"
                        value={field.placeholder || ''}
                        onChange={(e) => {
                          const next = [...editModal.attributeFields];
                          next[idx] = { ...next[idx], placeholder: e.target.value };
                          setEditModal({ ...editModal, attributeFields: next });
                        }}
                      />
                      <button
                        type="button"
                        className="btn-icon-sm text-error"
                        onClick={() => setEditModal({
                          ...editModal,
                          attributeFields: editModal.attributeFields.filter((_, i) => i !== idx),
                        })}
                      >
                        <Trash2 size={14} />
                      </button>
                    </div>
                  ))}

                  <div>
                    <button
                      type="button"
                      className="btn-outline btn-sm"
                      onClick={() => setEditModal({
                        ...editModal,
                        attributeFields: [
                          ...editModal.attributeFields,
                          { key: `spec_${editModal.attributeFields.length + 1}`, label: '', placeholder: '' },
                        ],
                      })}
                    >
                      <Plus size={14} /> Thêm dòng thuộc tính kỹ thuật
                    </button>
                  </div>
                </div>
              )}

              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 8 }}>
                <button type="button" className="btn-outline" onClick={() => setEditModal(null)}>Hủy</button>
                <button type="submit" className="btn-primary" disabled={saving}>
                  {saving ? 'Đang lưu...' : 'Lưu danh mục'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal Gom nhóm Danh mục */}
      {mergeModal && (
        <div className="modal-overlay" style={{ position: 'fixed', inset: 0, background: 'rgba(15,23,42,0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 1000 }}>
          <div className="card" style={{ width: '100%', maxWidth: 500, padding: 20 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 14 }}>
              <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
                <GitMerge size={18} /> Gom nhóm & Chuyển sản phẩm
              </h3>
              <button type="button" className="btn-icon-sm" onClick={() => setMergeModal(null)}>
                <X size={16} />
              </button>
            </div>
            <form onSubmit={handleMerge} style={{ display: 'flex', flexDirection: 'column', gap: 12 }}>
              <div className="input-field">
                <label>Danh mục nguồn (sẽ chuyển hết SP đi) *</label>
                <select
                  required
                  value={mergeModal.sourceCategoryId}
                  onChange={(e) => setMergeModal({ ...mergeModal, sourceCategoryId: e.target.value })}
                >
                  <option value="">— Chọn danh mục nguồn —</option>
                  {categories.map((c) => (
                    <option key={c.categoryId} value={c.categoryId}>
                      {c.categoryName} ({c.categoryCode}) · {c.productCount} SP
                    </option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Danh mục đích (nhận toàn bộ SP) *</label>
                <select
                  required
                  value={mergeModal.targetCategoryId}
                  onChange={(e) => setMergeModal({ ...mergeModal, targetCategoryId: e.target.value })}
                >
                  <option value="">— Chọn danh mục đích —</option>
                  {activeCategories
                    .filter((c) => c.categoryId !== mergeModal.sourceCategoryId)
                    .map((c) => (
                      <option key={c.categoryId} value={c.categoryId}>
                        {c.categoryName} ({c.categoryCode})
                      </option>
                    ))}
                </select>
              </div>
              <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: '0.85rem' }}>
                <input
                  type="checkbox"
                  checked={mergeModal.deactivateSource}
                  onChange={(e) => setMergeModal({ ...mergeModal, deactivateSource: e.target.checked })}
                />
                Tự động ẩn danh mục nguồn sau khi chuyển xong
              </label>
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8, marginTop: 6 }}>
                <button type="button" className="btn-outline" onClick={() => setMergeModal(null)}>Hủy</button>
                <button type="submit" className="btn-primary" disabled={saving}>
                  {saving ? 'Đang gom nhóm...' : 'Xác nhận gom nhóm'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export default CategoryManagement;
