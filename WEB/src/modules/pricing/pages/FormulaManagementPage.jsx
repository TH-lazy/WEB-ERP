import { useCallback, useEffect, useMemo, useState } from 'react';
import { Calculator, CheckCircle2, Layers, Plus, Save, SlidersHorizontal } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { catalogService } from '../../../services/catalogService';
import { calculateFormulaLine, normalizeTaxRatePercent, parseVisibleFields } from '../../../utils/formulaCalcEngine';

const CALC_MODES = [
  { value: 'GOLD_TLV_PLUS_LABOR', label: 'Vàng TLT - TLH = TLV + Tiền công/Đá/Chế tác', formulaType: 'JEWELRY_GOLD_CRAFT' },
  { value: 'GOLD_GRAM_QTY_PRICE', label: 'Vàng cân Gram (SL × Đơn giá + Công)', formulaType: 'JEWELRY_GOLD_CRAFT' },
  { value: 'FRESH_WEIGHT_PLUS_PREP', label: 'Thực phẩm tươi cân ký (KG × Giá ngày + Sơ chế)', formulaType: 'FRESH_WEIGHT_PREP' },
  { value: 'LENGTH_AREA_PLUS_FEE', label: 'Vật liệu mét / m2 + Phí cắt gia công', formulaType: 'CUSTOM_WEIGHT_FEE' },
  { value: 'FIXED_UNIT_PRICE', label: 'Giá cố định (SL × Đơn giá - Chiết khấu)', formulaType: 'FIXED' },
];

const ALL_VISIBLE_FIELDS = [
  { key: 'TLT', label: 'TLT (Tổng trọng lượng)' },
  { key: 'TLH', label: 'TLH (Trọng lượng hột/đá)' },
  { key: 'TLV', label: 'TLV (Trọng lượng vàng = TLT - TLH)' },
  { key: 'Qty', label: 'Số lượng / Trọng lượng' },
  { key: 'UnitCode', label: 'Đơn vị tính (Ly/Chỉ/Gram/Kg)' },
  { key: 'UnitPrice', label: 'Đơn giá' },
  { key: 'LaborFee', label: 'Tiền công' },
  { key: 'StoneFee', label: 'Tiền hột/đá' },
  { key: 'CraftFee', label: 'Tiền chế tác' },
  { key: 'PrepFee', label: 'Phí sơ chế / cắt nhỏ' },
  { key: 'LineDiscount', label: 'Chiết khấu dòng' },
];

const EMPTY_FORMULA = {
  formulaId: null,
  formulaCode: '',
  formulaName: '',
  formulaGroupName: '',
  calculationMode: 'GOLD_TLV_PLUS_LABOR',
  formulaType: 'JEWELRY_GOLD_CRAFT',
  expressionText: '(TLT - TLH) * ĐơnGiá + TiềnCông + TiềnĐá',
  defaultUnitCode: 'CHI',
  defaultScheduleItemCode: '',
  defaultGoldPurityPercent: '',
  applyPurityFactor: false,
  allowManualPriceEdit: true,
  defaultLaborFee: 0,
  defaultStoneFee: 0,
  defaultCraftFee: 0,
  defaultPrepFee: 0,
  defaultWastagePct: 0,
  defaultTaxRate: 10,
  visibleFields: ['TLT', 'TLH', 'TLV', 'UnitCode', 'UnitPrice', 'LaborFee', 'StoneFee', 'LineDiscount'],
  isActive: true,
};

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;

export default function FormulaManagementPage() {
  const { activeOrg } = useTenantAuth();
  const industryCode = activeOrg?.primaryIndustryCode || 'IND-JEWELRY';

  const [formulas, setFormulas] = useState([]);
  const [categories, setCategories] = useState([]);
  const [schedules, setSchedules] = useState([]);
  const [selectedId, setSelectedId] = useState(null);
  const [form, setForm] = useState(EMPTY_FORMULA);
  const [boundCategoryIds, setBoundCategoryIds] = useState([]);
  const [applyScheduleToCategories, setApplyScheduleToCategories] = useState(true);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  // Sandbox simulator state
  const [sim, setSim] = useState({
    totalWeight: 150,
    stoneWeight: 10,
    qty: 1.5,
    unitCode: 'LY',
    scheduleUnitCode: 'CHI',
    unitPrice: 8550000,
    laborFee: 250000,
    stoneFee: 0,
    craftFee: 0,
    prepFee: 15000,
    lineDiscount: 0,
    taxRate: 10,
  });

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [fList, catList, boardRes] = await Promise.all([
        catalogService.getPricingFormulas({ includeInactive: true }),
        catalogService.getCategories({ includeInactive: false }),
        catalogService.getDailyPriceBoard({}).catch(() => ({ items: [] })),
      ]);
      setFormulas(fList || []);
      setCategories(catList || []);
      setSchedules(boardRes?.items || []);
      if (fList && fList.length > 0 && !selectedId) {
        selectFormula(fList[0]);
      }
    } catch (err) {
      setError(err?.message || 'Không tải được danh sách công thức tính giá.');
    } finally {
      setLoading(false);
    }
  }, [selectedId]);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const selectFormula = (f) => {
    setSelectedId(f.formulaId);
    setForm({
      formulaId: f.formulaId,
      formulaCode: f.formulaCode || '',
      formulaName: f.formulaName || '',
      formulaGroupName: f.formulaGroupName || '',
      calculationMode: f.calculationMode || 'GOLD_TLV_PLUS_LABOR',
      formulaType: f.formulaType || 'JEWELRY_GOLD_CRAFT',
      expressionText: f.expressionText || '',
      defaultUnitCode: f.defaultUnitCode || 'CHI',
      defaultScheduleItemCode: f.defaultScheduleItemCode || '',
      defaultGoldPurityPercent: f.defaultGoldPurityPercent ?? '',
      applyPurityFactor: Boolean(f.applyPurityFactor),
      allowManualPriceEdit: f.allowManualPriceEdit !== false,
      defaultLaborFee: Number(f.defaultLaborFee) || 0,
      defaultStoneFee: Number(f.defaultStoneFee) || 0,
      defaultCraftFee: Number(f.defaultCraftFee) || 0,
      defaultPrepFee: Number(f.defaultPrepFee) || 0,
      defaultWastagePct: Number(f.defaultWastagePct) || 0,
      defaultTaxRate: normalizeTaxRatePercent(f.defaultTaxRate),
      visibleFields: parseVisibleFields(f.visibleFieldsJson, f.calculationMode),
      isActive: f.isActive !== false,
    });
    const csvIds = (f.assignedCategoryIdsCsv || '')
      .split(',')
      .map((s) => s.trim())
      .filter(Boolean);
    setBoundCategoryIds(csvIds);
    setSim((prev) => ({
      ...prev,
      unitCode: f.defaultUnitCode || prev.unitCode,
      laborFee: Number(f.defaultLaborFee) || 0,
      stoneFee: Number(f.defaultStoneFee) || 0,
      craftFee: Number(f.defaultCraftFee) || 0,
      prepFee: Number(f.defaultPrepFee) || 0,
      taxRate: normalizeTaxRatePercent(f.defaultTaxRate),
    }));
  };

  const handleNewFormula = () => {
    setSelectedId('NEW');
    setForm({
      ...EMPTY_FORMULA,
      calculationMode: industryCode === 'IND-FNB' ? 'FRESH_WEIGHT_PLUS_PREP' : 'GOLD_TLV_PLUS_LABOR',
      formulaType: industryCode === 'IND-FNB' ? 'FRESH_WEIGHT_PREP' : 'JEWELRY_GOLD_CRAFT',
      defaultUnitCode: industryCode === 'IND-FNB' ? 'KG' : 'CHI',
      visibleFields: parseVisibleFields(null, industryCode === 'IND-FNB' ? 'FRESH_WEIGHT_PLUS_PREP' : 'GOLD_TLV_PLUS_LABOR'),
    });
    setBoundCategoryIds([]);
    setNotice('');
    setError('');
  };

  const toggleVisibleField = (key) => {
    setForm((prev) => {
      const exists = prev.visibleFields.includes(key);
      return {
        ...prev,
        visibleFields: exists
          ? prev.visibleFields.filter((k) => k !== key)
          : [...prev.visibleFields, key],
      };
    });
  };

  const toggleCategory = (catId) => {
    setBoundCategoryIds((prev) =>
      prev.includes(catId) ? prev.filter((id) => id !== catId) : [...prev, catId]
    );
  };

  const handleSaveFormula = async (e) => {
    e.preventDefault();
    if (!form.formulaCode.trim() || !form.formulaName.trim()) {
      setError('Mã công thức và Tên công thức là bắt buộc.');
      return;
    }
    setSaving(true);
    setError('');
    setNotice('');
    try {
      const modeMeta = CALC_MODES.find((m) => m.value === form.calculationMode);
      const saved = await catalogService.upsertPricingFormula({
        formulaId: form.formulaId || null,
        industryCode,
        formulaCode: form.formulaCode.trim().toUpperCase(),
        formulaName: form.formulaName.trim(),
        formulaType: modeMeta?.formulaType || form.formulaType,
        calculationMode: form.calculationMode,
        formulaGroupName: form.formulaGroupName.trim() || null,
        expressionText: form.expressionText.trim(),
        defaultUnitCode: form.defaultUnitCode.trim().toUpperCase() || 'CHI',
        defaultScheduleItemCode: form.defaultScheduleItemCode.trim().toUpperCase() || null,
        defaultGoldPurityPercent: form.defaultGoldPurityPercent !== '' ? Number(form.defaultGoldPurityPercent) : null,
        applyPurityFactor: Boolean(form.applyPurityFactor),
        visibleFieldsJson: JSON.stringify(form.visibleFields),
        allowManualPriceEdit: Boolean(form.allowManualPriceEdit),
        defaultLaborFee: Number(form.defaultLaborFee) || 0,
        defaultStoneFee: Number(form.defaultStoneFee) || 0,
        defaultCraftFee: Number(form.defaultCraftFee) || 0,
        defaultPrepFee: Number(form.defaultPrepFee) || 0,
        defaultWastagePct: Number(form.defaultWastagePct) || 0,
        defaultTaxRate: Number(form.defaultTaxRate) || 0,
        isActive: Boolean(form.isActive),
      });

      const targetFormulaId = saved?.formulaId || form.formulaId;
      if (targetFormulaId) {
        await catalogService.bindFormulaCategories(targetFormulaId, {
          categoryIds: boundCategoryIds,
          defaultScheduleItemCode: form.defaultScheduleItemCode.trim().toUpperCase() || null,
          applyScheduleCode: applyScheduleToCategories,
        });
      }

      setNotice(`Đã lưu công thức "${form.formulaName}" và đồng bộ gắn cho ${boundCategoryIds.length} danh mục ngành!`);
      const fresh = await catalogService.getPricingFormulas({ includeInactive: true });
      setFormulas(fresh || []);
      const match = (fresh || []).find((x) => x.formulaId === targetFormulaId);
      if (match) selectFormula(match);
    } catch (err) {
      setError(err?.message || 'Không thể lưu công thức tính giá.');
    } finally {
      setSaving(false);
    }
  };

  const simResult = useMemo(() => {
    return calculateFormulaLine({
      calculationMode: form.calculationMode,
      totalWeight: sim.totalWeight,
      stoneWeight: sim.stoneWeight,
      qty: sim.qty,
      unitCode: sim.unitCode,
      scheduleUnitCode: sim.scheduleUnitCode,
      unitPrice: sim.unitPrice,
      goldPurityPercent: form.defaultGoldPurityPercent,
      applyPurityFactor: form.applyPurityFactor,
      wastagePercent: form.defaultWastagePct,
      laborFee: sim.laborFee,
      stoneFee: sim.stoneFee,
      craftFee: sim.craftFee,
      prepFee: sim.prepFee,
      lineDiscount: sim.lineDiscount,
      taxRate: sim.taxRate,
    });
  }, [form, sim]);

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="card" style={{ padding: '1rem 1.25rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
        <div>
          <h1 style={{ margin: 0, fontSize: '1.3rem', display: 'flex', alignItems: 'center', gap: 8 }}>
            <SlidersHorizontal size={22} /> Công thức Tính giá & Gắn Nhóm Hàng
          </h1>
          <p className="text-muted" style={{ margin: '0.2rem 0 0', fontSize: '0.84rem' }}>
            Thiết kế công thức theo ngành (Vàng TLT/TLH/TLV, Cân ký, Giá cố định), chọn cột hiển thị trên POS Grid và gán hàng loạt cho Danh mục.
          </p>
        </div>
        <button type="button" className="btn-primary" onClick={handleNewFormula} style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
          <Plus size={16} /> Tạo công thức mới
        </button>
      </div>

      {notice && (
        <div className="card" style={{ padding: '0.65rem 1rem', borderColor: 'rgba(16,185,129,0.4)', background: 'rgba(16,185,129,0.08)', color: '#047857', display: 'flex', alignItems: 'center', gap: 8 }}>
          <CheckCircle2 size={16} /> {notice}
        </div>
      )}
      {error && (
        <div className="card" role="alert" style={{ padding: '0.65rem 1rem', borderColor: 'rgba(220,38,38,0.4)', background: 'rgba(220,38,38,0.08)', color: '#b91c1c' }}>
          {error}
        </div>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(260px, 320px) minmax(0, 1fr)', gap: '1rem', alignItems: 'start' }}>
        {/* Left List */}
        <div className="card" style={{ padding: '0.85rem', display: 'flex', flexDirection: 'column', gap: 8 }}>
          <h3 style={{ margin: '0 0 0.25rem', fontSize: '0.95rem' }}>Danh sách công thức ({formulas.length})</h3>
          {loading ? (
            <div className="text-muted" style={{ fontSize: '0.84rem' }}>Đang tải...</div>
          ) : formulas.length === 0 ? (
            <div className="text-muted" style={{ fontSize: '0.84rem' }}>Chưa có công thức nào.</div>
          ) : (
            formulas.map((f) => {
              const active = selectedId === f.formulaId;
              return (
                <button
                  key={f.formulaId}
                  type="button"
                  onClick={() => selectFormula(f)}
                  style={{
                    textAlign: 'left',
                    padding: '0.65rem 0.75rem',
                    borderRadius: 10,
                    border: active ? '2px solid var(--primary, #2563eb)' : '1px solid var(--border, #e2e8f0)',
                    background: active ? 'rgba(37,99,235,0.06)' : 'var(--surface, #fff)',
                    cursor: 'pointer',
                  }}
                >
                  <div style={{ fontWeight: 700, fontSize: '0.86rem' }}>{f.formulaName}</div>
                  <div className="text-muted" style={{ fontSize: '0.75rem', marginTop: 2 }}>
                    <code>{f.formulaCode}</code> · {f.calculationMode}
                  </div>
                  <div style={{ fontSize: '0.74rem', color: '#2563eb', marginTop: 4 }}>
                    ĐVT: <strong>{f.defaultUnitCode}</strong> · Đã gán {f.assignedCategoryCount || 0} danh mục
                  </div>
                </button>
              );
            })
          )}
        </div>

        {/* Right Detail Editor + Category Binding + Sandbox */}
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <form className="card" onSubmit={handleSaveFormula} style={{ padding: '1rem 1.25rem', display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3 style={{ margin: 0, fontSize: '1rem' }}>
                {form.formulaId ? `Chỉnh sửa công thức: ${form.formulaCode}` : 'Tạo công thức mới'}
              </h3>
              <button type="submit" className="btn-primary" disabled={saving} style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <Save size={15} /> {saving ? 'Đang lưu...' : 'Lưu công thức & Gán danh mục'}
              </button>
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '0.65rem' }}>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Mã công thức *</label>
                <input required value={form.formulaCode} onChange={(e) => setForm({ ...form, formulaCode: e.target.value.toUpperCase() })} placeholder="VD: GOLD-9999-LY" />
              </div>
              <div style={{ gridColumn: 'span 2' }}>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Tên công thức *</label>
                <input required value={form.formulaName} onChange={(e) => setForm({ ...form, formulaName: e.target.value })} placeholder="VD: Vàng 9999 (TLT - TLH = TLV theo Ly + Công)" />
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Chế độ tính (CalculationMode)</label>
                <select
                  value={form.calculationMode}
                  onChange={(e) => {
                    const mode = e.target.value;
                    setForm({
                      ...form,
                      calculationMode: mode,
                      visibleFields: parseVisibleFields(null, mode),
                    });
                  }}
                >
                  {CALC_MODES.map((m) => (
                    <option key={m.value} value={m.value}>{m.label}</option>
                  ))}
                </select>
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Nhóm công thức</label>
                <input value={form.formulaGroupName} onChange={(e) => setForm({ ...form, formulaGroupName: e.target.value })} placeholder="VD: Vàng 24K / 9999" />
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>ĐVT mặc định trên POS</label>
                <select value={form.defaultUnitCode} onChange={(e) => setForm({ ...form, defaultUnitCode: e.target.value })}>
                  {['LY', 'PHAN', 'CHI', 'LUONG', 'GRAM', 'KG', 'M', 'PCS'].map((u) => (
                    <option key={u} value={u}>{u}</option>
                  ))}
                </select>
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Liên kết Mã Bảng Giá Ngày</label>
                <select value={form.defaultScheduleItemCode} onChange={(e) => setForm({ ...form, defaultScheduleItemCode: e.target.value })}>
                  <option value="">— Không liên kết —</option>
                  {schedules.map((s) => (
                    <option key={s.itemCode} value={s.itemCode}>
                      {s.itemCode} — {s.itemName} ({fmt(s.sellPrice)}/{s.unitCode})
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Tiền công mặc định</label>
                <input type="number" min="0" value={form.defaultLaborFee} onChange={(e) => setForm({ ...form, defaultLaborFee: Number(e.target.value) })} />
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Tiền hột/đá mặc định</label>
                <input type="number" min="0" value={form.defaultStoneFee} onChange={(e) => setForm({ ...form, defaultStoneFee: Number(e.target.value) })} />
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Phí sơ chế mặc định</label>
                <input type="number" min="0" value={form.defaultPrepFee} onChange={(e) => setForm({ ...form, defaultPrepFee: Number(e.target.value) })} />
              </div>
              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>VAT mặc định (%)</label>
                <input type="number" min="0" max="30" step="0.5" value={form.defaultTaxRate} onChange={(e) => setForm({ ...form, defaultTaxRate: Number(e.target.value) })} />
              </div>
            </div>

            <div>
              <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Mô tả biểu thức hiển thị cho thu ngân</label>
              <input value={form.expressionText} onChange={(e) => setForm({ ...form, expressionText: e.target.value })} />
            </div>

            {/* Visible Fields Checkboxes */}
            <div>
              <div style={{ fontSize: '0.82rem', fontWeight: 700, marginBottom: 6 }}>
                Các cột hiển thị trên POS Grid (VisibleFieldsJson)
              </div>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 10 }}>
                {ALL_VISIBLE_FIELDS.map((f) => (
                  <label key={f.key} style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.8rem', cursor: 'pointer' }}>
                    <input
                      type="checkbox"
                      checked={form.visibleFields.includes(f.key)}
                      onChange={() => toggleVisibleField(f.key)}
                    />
                    {f.label}
                  </label>
                ))}
              </div>
            </div>

            <div style={{ display: 'flex', gap: 16, flexWrap: 'wrap' }}>
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.82rem' }}>
                <input type="checkbox" checked={form.allowManualPriceEdit} onChange={(e) => setForm({ ...form, allowManualPriceEdit: e.target.checked })} />
                Cho phép thu ngân sửa Đơn giá trực tiếp (khi có quyền <code>pricing.prices.override</code>)
              </label>
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.82rem' }}>
                <input type="checkbox" checked={form.applyPurityFactor} onChange={(e) => setForm({ ...form, applyPurityFactor: e.target.checked })} />
                Nhân hệ số tuổi vàng %
              </label>
            </div>

            {/* Category Binding */}
            <div style={{ borderTop: '1px solid var(--border, #e2e8f0)', paddingTop: '0.75rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 6, flexWrap: 'wrap', gap: 8 }}>
                <span style={{ fontSize: '0.86rem', fontWeight: 700, display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                  <Layers size={15} /> Gán công thức mặc định cho Danh mục ngành ({boundCategoryIds.length} đã chọn)
                </span>
                <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.78rem' }}>
                  <input type="checkbox" checked={applyScheduleToCategories} onChange={(e) => setApplyScheduleToCategories(e.target.checked)} />
                  Đồng bộ luôn Mã Bảng Giá Ngày xuống các danh mục đã chọn
                </label>
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(210px, 1fr))', gap: 6 }}>
                {categories.map((c) => {
                  const checked = boundCategoryIds.includes(c.categoryId);
                  return (
                    <label
                      key={c.categoryId}
                      style={{
                        display: 'flex',
                        alignItems: 'center',
                        gap: 6,
                        padding: '0.4rem 0.6rem',
                        borderRadius: 8,
                        border: checked ? '1px solid var(--primary, #2563eb)' : '1px solid var(--border, #e2e8f0)',
                        background: checked ? 'rgba(37,99,235,0.06)' : 'transparent',
                        fontSize: '0.8rem',
                        cursor: 'pointer',
                      }}
                    >
                      <input type="checkbox" checked={checked} onChange={() => toggleCategory(c.categoryId)} />
                      <span>
                        <strong>{c.categoryName}</strong>{' '}
                        <span className="text-muted">({c.categoryCode})</span>
                      </span>
                    </label>
                  );
                })}
              </div>
            </div>
          </form>

          {/* Live Formula Sandbox Simulator */}
          <div className="card" style={{ padding: '1rem 1.25rem' }}>
            <h3 style={{ margin: '0 0 0.65rem', fontSize: '0.98rem', display: 'flex', alignItems: 'center', gap: 6 }}>
              <Calculator size={17} /> Mô phỏng Công thức Trực tiếp (Live Sandbox Simulator)
            </h3>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(135px, 1fr))', gap: 8, marginBottom: '0.75rem' }}>
              {form.calculationMode === 'GOLD_TLV_PLUS_LABOR' ? (
                <>
                  <div>
                    <label style={{ fontSize: '0.75rem' }}>TLT ({sim.unitCode})</label>
                    <input type="number" step="0.01" value={sim.totalWeight} onChange={(e) => setSim({ ...sim, totalWeight: Number(e.target.value) })} />
                  </div>
                  <div>
                    <label style={{ fontSize: '0.75rem' }}>TLH ({sim.unitCode})</label>
                    <input type="number" step="0.01" value={sim.stoneWeight} onChange={(e) => setSim({ ...sim, stoneWeight: Number(e.target.value) })} />
                  </div>
                </>
              ) : (
                <div>
                  <label style={{ fontSize: '0.75rem' }}>Số lượng / Cân nặng</label>
                  <input type="number" step="0.01" value={sim.qty} onChange={(e) => setSim({ ...sim, qty: Number(e.target.value) })} />
                </div>
              )}
              <div>
                <label style={{ fontSize: '0.75rem' }}>ĐVT bán</label>
                <select value={sim.unitCode} onChange={(e) => setSim({ ...sim, unitCode: e.target.value })}>
                  {['LY', 'PHAN', 'CHI', 'LUONG', 'GRAM', 'KG', 'PCS'].map((u) => <option key={u} value={u}>{u}</option>)}
                </select>
              </div>
              <div>
                <label style={{ fontSize: '0.75rem' }}>ĐVT bảng giá</label>
                <select value={sim.scheduleUnitCode} onChange={(e) => setSim({ ...sim, scheduleUnitCode: e.target.value })}>
                  <option value="">Trùng ĐVT bán</option>
                  {['CHI', 'LUONG', 'GRAM', 'KG'].map((u) => <option key={u} value={u}>{u}</option>)}
                </select>
              </div>
              <div>
                <label style={{ fontSize: '0.75rem' }}>Đơn giá</label>
                <input type="number" value={sim.unitPrice} onChange={(e) => setSim({ ...sim, unitPrice: Number(e.target.value) })} />
              </div>
              <div>
                <label style={{ fontSize: '0.75rem' }}>Tiền công / Sơ chế</label>
                <input type="number" value={form.calculationMode === 'FRESH_WEIGHT_PLUS_PREP' ? sim.prepFee : sim.laborFee} onChange={(e) => setSim({ ...sim, ...(form.calculationMode === 'FRESH_WEIGHT_PLUS_PREP' ? { prepFee: Number(e.target.value) } : { laborFee: Number(e.target.value) }) })} />
              </div>
            </div>

            <div
              style={{
                padding: '0.75rem 1rem',
                borderRadius: 10,
                background: 'var(--surface-2, #f8fafc)',
                border: '1px solid var(--border, #e2e8f0)',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                flexWrap: 'wrap',
                gap: 10,
              }}
            >
              <div style={{ fontSize: '0.84rem' }}>
                {simResult.validationError ? (
                  <span style={{ color: '#dc2626', fontWeight: 700 }}>{simResult.validationError}</span>
                ) : (
                  <>
                    {simResult.goldWeight != null && (
                      <span>TLV = <strong>{simResult.goldWeight} {sim.unitCode}</strong> · </span>
                    )}
                    Tiền nguyên liệu: <strong>{fmt(simResult.baseMaterialAmount)}</strong> · Phụ phí: <strong>{fmt(simResult.totalFees)}</strong> · VAT: <strong>{fmt(simResult.taxAmount)}</strong>
                  </>
                )}
              </div>
              <div style={{ fontSize: '1.25rem', fontWeight: 900, color: '#059669' }}>
                Thành tiền: {fmt(simResult.lineTotal)}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
