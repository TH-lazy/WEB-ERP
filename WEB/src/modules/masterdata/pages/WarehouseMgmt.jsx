import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  CheckCircle,
  Edit3,
  Home,
  MapPin,
  Phone,
  Plus,
  RefreshCw,
  ShieldAlert,
  ShieldCheck,
  User,
  X,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { inventoryService } from '../../../services/inventoryService';
import { getIndustryMasterConfig, validateMasterCode } from '../../../utils/masterDataIndustryConfig';

const EMPTY_WH_FORM = {
  warehouseId: null,
  warehouseCode: '',
  warehouseName: '',
  warehouseType: 'SALES',
  addressLine: '',
  contactName: '',
  phoneNumber: '',
  isDefaultWarehouse: false,
  allowNegativeStock: false,
  isActive: true,
};

function WarehouseMgmt() {
  const { activeOrg } = useTenantAuth();
  const indCfg = useMemo(() => getIndustryMasterConfig(activeOrg?.primaryIndustryCode), [activeOrg?.primaryIndustryCode]);
  const whTypeLabelMap = useMemo(
    () => Object.fromEntries(indCfg.warehouse.types.map((t) => [t.value, t.label])),
    [indCfg.warehouse.types]
  );

  const [warehouses, setWarehouses] = useState([]);
  const [typeFilter, setTypeFilter] = useState('');
  const [showForm, setShowForm] = useState(false);
  const [formTab, setFormTab] = useState('basic'); // basic | contact
  const [form, setForm] = useState(EMPTY_WH_FORM);
  const [saving, setSaving] = useState(false);
  const [feedback, setFeedback] = useState(null);

  const loadWarehouses = useCallback(async () => {
    try {
      const list = await inventoryService.getWarehouses(true);
      if (Array.isArray(list)) {
        setWarehouses(list.map((w) => ({
          warehouseId: w.warehouseId || w.WarehouseId,
          warehouseCode: w.warehouseCode || w.WarehouseCode,
          warehouseName: w.warehouseName || w.WarehouseName,
          warehouseType: w.warehouseType || w.WarehouseType || 'SALES',
          addressLine: w.addressLine || w.AddressLine || '',
          contactName: w.contactName || w.ContactName || '',
          phoneNumber: w.phoneNumber || w.PhoneNumber || '',
          isDefaultWarehouse: Boolean(w.isDefaultWarehouse ?? w.IsDefaultWarehouse ?? false),
          allowNegativeStock: Boolean(w.allowNegativeStock ?? w.AllowNegativeStock ?? false),
          isActive: Boolean(w.isActive ?? w.IsActive ?? true),
          defaultLocationCode: w.defaultLocationCode || w.DefaultLocationCode || '',
        })));
      }
    } catch {
      setWarehouses([]);
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadWarehouses(); }, 0);
    return () => clearTimeout(t);
  }, [loadWarehouses, activeOrg?.organizationId]);

  const openCreate = () => {
    setForm({ ...EMPTY_WH_FORM, warehouseType: 'SALES', allowNegativeStock: false, isActive: true });
    setFormTab('basic');
    setShowForm(true);
    setFeedback(null);
  };

  const openEdit = (wh) => {
    setForm({ ...EMPTY_WH_FORM, ...wh });
    setFormTab('basic');
    setShowForm(true);
    setFeedback(null);
  };

  const handleSave = async (e) => {
    e.preventDefault();
    setFeedback(null);
    if (!form.warehouseId) {
      const codeErr = validateMasterCode(form.warehouseCode, 'Mã kho hàng');
      if (codeErr) {
        setFormTab('basic');
        return setFeedback({ type: 'error', text: codeErr });
      }
    }
    if (!form.warehouseName.trim()) {
      setFormTab('basic');
      return setFeedback({ type: 'error', text: 'Tên kho hàng không được để trống.' });
    }

    setSaving(true);
    try {
      await inventoryService.upsertWarehouse({
        warehouseId: form.warehouseId || null,
        organizationId: activeOrg.organizationId,
        warehouseCode: form.warehouseCode.trim().toUpperCase(),
        warehouseName: form.warehouseName.trim(),
        warehouseType: form.warehouseType || 'SALES',
        addressLine: form.addressLine.trim() || null,
        contactName: form.contactName.trim() || null,
        phoneNumber: form.phoneNumber.trim() || null,
        isDefaultWarehouse: Boolean(form.isDefaultWarehouse),
        allowNegativeStock: Boolean(form.allowNegativeStock),
        isActive: Boolean(form.isActive),
      });
      setFeedback({
        type: 'success',
        text: form.warehouseId
          ? `Đã cập nhật kho hàng ${form.warehouseCode.toUpperCase()}.`
          : `Đã khai báo kho hàng ${form.warehouseCode.toUpperCase()} kèm vị trí lưu trữ chính.`,
      });
      setShowForm(false);
      setForm(EMPTY_WH_FORM);
      await loadWarehouses();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể lưu kho hàng.' });
    } finally {
      setSaving(false);
    }
  };

  const displayed = useMemo(
    () => warehouses.filter((w) => !typeFilter || w.warehouseType === typeFilter),
    [warehouses, typeFilter]
  );

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Hệ thống Kho bãi & Chính sách Tồn kho ({activeOrg?.organizationName})</h1>
          <p>
            Quản lý kho ngành <strong>{indCfg.industryName}</strong> (<code>{activeOrg?.organizationCode}</code>): phân loại kho bán hàng / bảo hành / hàng lỗi,
            người phụ trách và kiểm soát chống xuất âm kho.
          </p>
        </div>
        <div className="header-buttons">
          <select className="filter-select" value={typeFilter} onChange={(e) => setTypeFilter(e.target.value)}>
            <option value="">Tất cả loại kho ({warehouses.length})</option>
            {indCfg.warehouse.types.map((t) => (
              <option key={t.value} value={t.value}>{t.label}</option>
            ))}
          </select>
          <button type="button" className="btn-outline" onClick={loadWarehouses}><RefreshCw size={15} /> Làm mới</button>
          <button type="button" className="btn-primary" onClick={openCreate}>
            <Plus size={16} /> Khai báo kho mới
          </button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
        </div>
      )}

      {showForm && (
        <form onSubmit={handleSave} className="card form-section" style={{ marginBottom: '1.25rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <h3 style={{ border: 'none', padding: 0 }}>
              {form.warehouseId ? `Chỉnh sửa Kho hàng (${form.warehouseCode})` : 'Khai báo Kho hàng mới'}
            </h3>
            <button type="button" className="btn-icon-sm" onClick={() => setShowForm(false)}><X size={15} /></button>
          </div>

          <div className="tabs-bar" style={{ marginBottom: '0.75rem' }}>
            <button type="button" className={`tab-btn ${formTab === 'basic' ? 'active' : ''}`} onClick={() => setFormTab('basic')}>
              1. Thông tin & Chính sách kho (*)
            </button>
            <button type="button" className={`tab-btn ${formTab === 'contact' ? 'active' : ''}`} onClick={() => setFormTab('contact')}>
              2. Địa chỉ & Người phụ trách
            </button>
          </div>

          {formTab === 'basic' ? (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Mã kho *</label>
                <input
                  required
                  disabled={Boolean(form.warehouseId)}
                  value={form.warehouseCode}
                  onChange={(e) => setForm({ ...form, warehouseCode: e.target.value.toUpperCase() })}
                  placeholder={indCfg.warehouse.codePlaceholder}
                />
              </div>
              <div className="input-field">
                <label>Tên kho / Showroom *</label>
                <input
                  required
                  value={form.warehouseName}
                  onChange={(e) => setForm({ ...form, warehouseName: e.target.value })}
                  placeholder={indCfg.warehouse.namePlaceholder}
                />
              </div>
              <div className="input-field">
                <label>Loại kho *</label>
                <select value={form.warehouseType} onChange={(e) => setForm({ ...form, warehouseType: e.target.value })}>
                  {indCfg.warehouse.types.map((t) => (
                    <option key={t.value} value={t.value}>{t.label}</option>
                  ))}
                </select>
              </div>
              <div className="input-field">
                <label>Trạng thái hoạt động</label>
                <select value={form.isActive ? '1' : '0'} onChange={(e) => setForm({ ...form, isActive: e.target.value === '1' })}>
                  <option value="1">Đang hoạt động</option>
                  <option value="0">Tạm ngưng</option>
                </select>
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>Chính sách kiểm soát tồn kho</label>
                <div style={{ display: 'flex', gap: 20, flexWrap: 'wrap', paddingTop: 4 }}>
                  <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: '0.86rem', cursor: 'pointer' }}>
                    <input
                      type="checkbox"
                      checked={form.allowNegativeStock}
                      onChange={(e) => setForm({ ...form, allowNegativeStock: e.target.checked })}
                    />
                    <span>
                      <strong>Cho phép âm kho</strong>{' '}
                      <span className="text-muted">({indCfg.warehouse.negativeStockNote})</span>
                    </span>
                  </label>
                  <label style={{ display: 'flex', alignItems: 'center', gap: 8, fontSize: '0.86rem', cursor: 'pointer' }}>
                    <input
                      type="checkbox"
                      checked={form.isDefaultWarehouse}
                      onChange={(e) => setForm({ ...form, isDefaultWarehouse: e.target.checked })}
                    />
                    Đặt làm kho mặc định khi tạo đơn
                  </label>
                </div>
              </div>
            </div>
          ) : (
            <div className="input-group-grid">
              <div className="input-field">
                <label>Người phụ trách kho (Thủ kho)</label>
                <input
                  value={form.contactName}
                  onChange={(e) => setForm({ ...form, contactName: e.target.value })}
                  placeholder="VD: Nguyễn Văn Thành"
                />
              </div>
              <div className="input-field">
                <label>Số điện thoại phụ trách</label>
                <input
                  value={form.phoneNumber}
                  onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })}
                  placeholder="VD: 0909 888 777"
                />
              </div>
              <div className="input-field" style={{ gridColumn: '1 / -1' }}>
                <label>Địa chỉ kho hàng</label>
                <input
                  value={form.addressLine}
                  onChange={(e) => setForm({ ...form, addressLine: e.target.value })}
                  placeholder="Số nhà, đường, quận/huyện, tỉnh/thành phố..."
                />
              </div>
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
            <button type="button" className="btn-outline" onClick={() => setShowForm(false)}>Hủy</button>
            <button type="submit" className="btn-primary" disabled={saving}>
              {saving ? 'Đang lưu...' : form.warehouseId ? 'Cập nhật kho' : 'Lưu vào SQL Server'}
            </button>
          </div>
        </form>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(340px, 1fr))', gap: '1.15rem' }}>
        {displayed.length === 0 ? (
          <div className="card text-muted" style={{ padding: '2rem', textAlign: 'center' }}>
            Chưa có kho hàng nào phù hợp bộ lọc.
          </div>
        ) : (
          displayed.map((wh) => (
            <div key={wh.warehouseId} className="card" style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem', opacity: wh.isActive ? 1 : 0.65 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.75rem' }}>
                <div style={{ display: 'flex', gap: '0.75rem', alignItems: 'center' }}>
                  <span className="stat-icon"><Home size={20} /></span>
                  <div>
                    <h3 style={{ fontSize: '1rem', margin: 0 }}>{wh.warehouseName}</h3>
                    <span className="text-muted" style={{ fontSize: '0.78rem' }}>
                      <code>{wh.warehouseCode}</code>
                      {wh.defaultLocationCode ? ` · Vị trí: ${wh.defaultLocationCode}` : ''}
                    </span>
                  </div>
                </div>
                <span className={`badge ${wh.isActive ? 'badge-success' : 'badge-neutral'}`}>
                  {wh.isActive ? 'Hoạt động' : 'Tạm ngưng'}
                </span>
              </div>

              <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                <span className="badge badge-info">{whTypeLabelMap[wh.warehouseType] || wh.warehouseType}</span>
                {wh.isDefaultWarehouse && <span className="badge badge-primary">Kho mặc định</span>}
                <span className={`badge ${wh.allowNegativeStock ? 'badge-warning' : 'badge-success'}`} style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                  {wh.allowNegativeStock ? <ShieldAlert size={12} /> : <ShieldCheck size={12} />}
                  {wh.allowNegativeStock ? 'Cho phép âm kho' : 'Chặn xuất âm kho'}
                </span>
              </div>

              <div className="text-muted" style={{ fontSize: '0.82rem', display: 'grid', gap: 4 }}>
                <div style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                  <MapPin size={13} /> <span>{wh.addressLine || 'Chưa cập nhật địa chỉ kho'}</span>
                </div>
                <div style={{ display: 'flex', alignItems: 'center', gap: 12, flexWrap: 'wrap' }}>
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                    <User size={13} /> Phụ trách: <strong>{wh.contactName || 'Chưa phân công'}</strong>
                  </span>
                  {wh.phoneNumber && (
                    <span style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                      <Phone size={12} /> {wh.phoneNumber}
                    </span>
                  )}
                </div>
              </div>

              <div style={{ marginTop: 'auto', paddingTop: '0.85rem', borderTop: '1px solid var(--border-subtle)', display: 'flex', gap: '0.5rem' }}>
                <button type="button" className="btn-outline btn-sm" onClick={() => openEdit(wh)}>
                  <Edit3 size={13} /> Sửa
                </button>
                <Link to="/admin/inventory/stock" className="btn-outline btn-sm" style={{ flex: 1 }}>Xem tồn kho</Link>
                <Link to="/admin/inventory/transfer" className="btn-secondary btn-sm" style={{ flex: 1 }}>Điều chuyển</Link>
              </div>
            </div>
          ))
        )}
      </div>
    </div>
  );
}

export default WarehouseMgmt;
