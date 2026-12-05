import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Calculator, CheckCircle2, Layers, Plus, Save, SlidersHorizontal } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useIndustryCapabilities, useIndustryTerminology } from '../../../context/TerminologyContext';
import { catalogService } from '../../../services/catalogService';
import { calculateFormulaLine, normalizeTaxRatePercent, parseVisibleFields } from '../../../utils/formulaCalcEngine';

const ALL_CALC_MODES = [
  { value: 'FIXED_UNIT_PRICE', label: 'Giá cố định (SL × Đơn giá - Chiết khấu)', formulaType: 'FIXED' },
  { value: 'LENGTH_AREA_PLUS_FEE', label: 'Đơn giá + Phí dịch vụ / Lắp đặt / Gia công', formulaType: 'CUSTOM_WEIGHT_FEE' },
  { value: 'FRESH_WEIGHT_PLUS_PREP', label: 'Cân ký theo ngày (KG × Đơn giá + Phí sơ chế)', formulaType: 'FRESH_WEIGHT_PREP' },
  { value: 'GOLD_TLV_PLUS_LABOR', label: 'Trọng lượng tinh (TLT - TLH = TLV × Giá + Công)', formulaType: 'JEWELRY_GOLD_CRAFT' },
  { value: 'GOLD_GRAM_QTY_PRICE', label: 'Cân Gram (SL × Đơn giá + Công)', formulaType: 'JEWELRY_GOLD_CRAFT' },
];

const ALL_VISIBLE_FIELDS = [
  { key: 'TLT', label: 'TLT (Tổng trọng lượng)' },
  { key: 'TLH', label: 'TLH (Trọng lượng đá)' },
  { key: 'TLV', label: 'TLV (Trọng lượng tinh)' },
  { key: 'Qty', label: 'Số lượng / Định lượng' },
  { key: 'UnitCode', label: 'Đơn vị tính' },
  { key: 'UnitPrice', label: 'Đơn giá' },
  { key: 'LaborFee', label: 'Phí dịch vụ / Tiền công' },
  { key: 'StoneFee', label: 'Phí phụ kiện / Đá' },
  { key: 'CraftFee', label: 'Phí gia công nâng cao' },
  { key: 'PrepFee', label: 'Phí sơ chế / Đóng gói' },
  { key: 'LineDiscount', label: 'Chiết khấu dòng' },
];

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;

function buildDefaultFormula(capabilities) {
  const mode = capabilities.defaultCalcMode || 'FIXED_UNIT_PRICE';
  const modeMeta = ALL_CALC_MODES.find((m) => m.value === mode) || ALL_CALC_MODES[0];
  return {
    formulaId: null,
    formulaCode: '',
    formulaName: '',
    formulaGroupName: '',
    calculationMode: mode,
    formulaType: modeMeta.formulaType,
    expressionText: modeMeta.label,
    defaultUnitCode: capabilities.defaultUnitCode || 'PCS',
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
    visibleFields: [...(capabilities.defaultVisibleFields || ['Qty', 'UnitCode', 'UnitPrice', 'LineDiscount'])],
    isActive: true,
  };
}

export default function FormulaManagementPage() {
  const { activeOrg } = useTenantAuth();
  const industryCode = activeOrg?.primaryIndustryCode || '';
  const capabilities = useIndustryCapabilities(industryCode);
  const { t } = useIndustryTerminology();

  const allowedModes = useMemo(
    () => ALL_CALC_MODES.filter((m) => capabilities.allowedCalcModes.includes(m.value)),
    [capabilities]
  );
  const allowedFields = useMemo(
    () => ALL_VISIBLE_FIELDS.filter((f) => capabilities.allowedVisibleFields.includes(f.key)),
    [capabilities]
  );
  const allowedUnits = useMemo(
    () => capabilities.allowedUnitCodes || ['PCS'],
    [capabilities]
  );

  const [formulas, setFormulas] = useState([]);
  const [categories, setCategories] = useState([]);
  const [schedules, setSchedules] = useState([]);
  const [selectedId, setSelectedId] = useState(null);
  const [manualCodeMode, setManualCodeMode] = useState(false);
  const [form, setForm] = useState(() => buildDefaultFormula(capabilities));
  const [boundCategoryIds, setBoundCategoryIds] = useState([]);
  const [applyScheduleToCategories, setApplyScheduleToCategories] = useState(false);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const initializedOrgRef = useRef('');

  // Sandbox simulator state (adaptive defaults per industry)
  const [sim, setSim] = useState({
    totalWeight: 10,
    stoneWeight: 1,
    qty: 1,
    unitCode: capabilities.defaultUnitCode || 'PCS',
    scheduleUnitCode: '',
    unitPrice: 1000000,
    laborFee: 0,
    stoneFee: 0,
    craftFee: 0,
    prepFee: 0,
    lineDiscount: 0,
    taxRate: 10,
  });

  const selectFormula = useCallback(
    (f) => {
      const mode = f.calculationMode || capabilities.defaultCalcMode || 'FIXED_UNIT_PRICE';
      const modeMeta = ALL_CALC_MODES.find((m) => m.value === mode) || ALL_CALC_MODES[0];
      setSelectedId(f.formulaId);
      setManualCodeMode(true);
      setForm({
        formulaId: f.formulaId,
        formulaCode: f.formulaCode || '',
        formulaName: f.formulaName || '',
        formulaGroupName: f.formulaGroupName || '',
        calculationMode: mode,
        formulaType: f.formulaType || modeMeta.formulaType,
        expressionText: f.expressionText || '',
        defaultUnitCode: f.defaultUnitCode || capabilities.defaultUnitCode || 'PCS',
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
        visibleFields: parseVisibleFields(f.visibleFieldsJson, mode),
        isActive: f.isActive !== false,
      });
      const csvIds = (f.assignedCategoryIdsCsv || '')
        .split(',')
        .map((s) => s.trim())
        .filter(Boolean);
      setBoundCategoryIds(csvIds);
      setSim((prev) => ({
        ...prev,
        unitCode: f.defaultUnitCode || capabilities.defaultUnitCode || 'PCS',
        laborFee: Number(f.defaultLaborFee) || 0,
        stoneFee: Number(f.defaultStoneFee) || 0,
        craftFee: Number(f.defaultCraftFee) || 0,
        prepFee: Number(f.defaultPrepFee) || 0,
        taxRate: normalizeTaxRatePercent(f.defaultTaxRate),
      }));
    },
    [capabilities]
  );

  // DEF-UAT-003: Không đưa selectedId vào dependency để triệt tiêu vòng lặp re-fetch nhấp nháy!
  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [fList, catList, boardRes] = await Promise.all([
        catalogService.getPricingFormulas({ includeInactive: true, industryCode: industryCode || undefined }),
        catalogService.getCategories({ includeInactive: false, industryCode: industryCode || undefined }),
        capabilities.hasDailyPriceBoard
          ? catalogService.getDailyPriceBoard({}).catch(() => ({ items: [] }))
          : Promise.resolve({ items: [] }),
      ]);
      const safeFormulas = Array.isArray(fList) ? fList : [];
      setFormulas(safeFormulas);
      setCategories(Array.isArray(catList) ? catList : []);
      setSchedules(boardRes?.items || []);

      const orgKey = activeOrg?.organizationId || industryCode || 'default';
      if (initializedOrgRef.current !== orgKey) {
        initializedOrgRef.current = orgKey;
        if (safeFormulas.length > 0) {
          selectFormula(safeFormulas[0]);
        } else {
          setSelectedId('NEW');
          setManualCodeMode(false);
          setForm(buildDefaultFormula(capabilities));
          setBoundCategoryIds([]);
        }
      }
    } catch (err) {
      setError(err?.message || 'Không tải được danh sách công thức tính giá.');
    } finally {
      setLoading(false);
    }
  }, [activeOrg?.organizationId, industryCode, capabilities, selectFormula]);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const handleNewFormula = () => {
    setSelectedId('NEW');
    setManualCodeMode(false);
    setForm(buildDefaultFormula(capabilities));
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
    if (!form.formulaName.trim()) {
      setError('Tên công thức là bắt buộc.');
      return;
    }
    if (manualCodeMode && !form.formulaCode.trim()) {
      setError('Vui lòng nhập Mã công thức hoặc tắt chế độ tự nhập mã để hệ thống tự sinh (CT-0001).');
      return;
    }
    setSaving(true);
    setError('');
    setNotice('');
    try {
      const modeMeta = ALL_CALC_MODES.find((m) => m.value === form.calculationMode) || ALL_CALC_MODES[0];
      const saved = await catalogService.upsertPricingFormula({
        formulaId: form.formulaId || null,
        industryCode: industryCode || 'GENERIC',
        formulaCode: manualCodeMode || form.formulaId ? form.formulaCode.trim().toUpperCase() : '',
        formulaName: form.formulaName.trim(),
        formulaType: modeMeta.formulaType || form.formulaType,
        calculationMode: form.calculationMode,
        formulaGroupName: form.formulaGroupName.trim() || null,
        expressionText: form.expressionText.trim(),
        defaultUnitCode: form.defaultUnitCode.trim().toUpperCase() || capabilities.defaultUnitCode || 'PCS',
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
      const generatedCode = saved?.formulaCode || form.formulaCode;
      if (targetFormulaId) {
        await catalogService.bindFormulaCategories(targetFormulaId, {
          categoryIds: boundCategoryIds,
          defaultScheduleItemCode: form.defaultScheduleItemCode.trim().toUpperCase() || null,
          applyScheduleCode: applyScheduleToCategories,
        });
      }

      setNotice(
        `Đã lưu công thức "${form.formulaName}"${generatedCode ? ` (${generatedCode})` : ''} và đồng bộ gắn cho ${boundCategoryIds.length} danh mục!`
      );
      const fresh = await catalogService.getPricingFormulas({
        includeInactive: true,
        industryCode: industryCode || undefined,
      });
      const safeFresh = Array.isArray(fresh) ? fresh : [];
      setFormulas(safeFresh);
      const match = safeFresh.find((x) => x.formulaId === targetFormulaId);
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

  const inputStyle = {
    width: '100%',
    padding: '0.45rem 0.65rem',
    borderRadius: 8,
    border: '1px solid var(--border-subtle)',
    background: 'var(--bg-input)',
    color: 'var(--text-main)',
    fontSize: '0.86rem',
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="card" style={{ padding: '1rem 1.25rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 10 }}>
        <div>
          <h1 style={{ margin: 0, fontSize: '1.3rem', display: 'flex', alignItems: 'center', gap: 8 }}>
            <SlidersHorizontal size={22} /> {t('pricing.formula.title', 'Quản trị Công thức Tính giá')}
          </h1>
          <p className="text-muted" style={{ margin: '0.2rem 0 0', fontSize: '0.84rem' }}>
            {t('pricing.formula.subtitle', 'Thiết lập quy tắc tính giá bán, cấu hình cột POS và gán hàng loạt cho danh mục ngành.')}
          </p>
        </div>
        <button type="button" className="btn-primary" onClick={handleNewFormula} style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
          <Plus size={16} /> Tạo công thức mới
        </button>
      </div>

      {notice && (
        <div className="card" style={{ padding: '0.65rem 1rem', borderColor: 'rgba(16,185,129,0.4)', background: 'rgba(16,185,129,0.08)', color: 'var(--success)', display: 'flex', alignItems: 'center', gap: 8 }}>
          <CheckCircle2 size={16} /> {notice}
        </div>
      )}
      {error && (
        <div className="card" role="alert" style={{ padding: '0.65rem 1rem', borderColor: 'rgba(220,38,38,0.4)', background: 'rgba(220,38,38,0.08)', color: 'var(--danger)' }}>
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
            <div className="text-muted" style={{ fontSize: '0.84rem', padding: '0.5rem 0' }}>
              {t('pricing.formula.empty', 'Chưa có công thức tính giá nào cho ngành hàng hiện tại.')}
            </div>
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
                    border: active ? '2px solid var(--primary)' : '1px solid var(--border-subtle)',
                    background: active ? 'var(--primary-soft)' : 'var(--bg-surface)',
                    color: 'var(--text-main)',
                    cursor: 'pointer',
                  }}
                >
                  <div style={{ fontWeight: 700, fontSize: '0.86rem' }}>{f.formulaName}</div>
                  <div className="text-muted" style={{ fontSize: '0.75rem', marginTop: 2 }}>
                    <code>{f.formulaCode}</code> · {f.calculationMode}
                  </div>
                  <div style={{ fontSize: '0.74rem', color: 'var(--primary)', marginTop: 4 }}>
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
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
              <h3 style={{ margin: 0, fontSize: '1rem' }}>
                {form.formulaId ? `Chỉnh sửa công thức: ${form.formulaCode}` : 'Tạo công thức mới'}
              </h3>
              <button type="submit" className="btn-primary" disabled={saving} style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                <Save size={15} /> {saving ? 'Đang lưu...' : 'Lưu công thức & Gán danh mục'}
              </button>
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: '0.75rem' }}>
              <div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 4 }}>
                  <label style={{ fontSize: '0.78rem', fontWeight: 600 }}>Mã công thức</label>
                  {!form.formulaId && (
                    <label style={{ fontSize: '0.72rem', display: 'inline-flex', alignItems: 'center', gap: 4, cursor: 'pointer', color: 'var(--primary)' }}>
                      <input
                        type="checkbox"
                        checked={manualCodeMode}
                        onChange={(e) => {
                          setManualCodeMode(e.target.checked);
                          if (!e.target.checked) setForm((prev) => ({ ...prev, formulaCode: '' }));
                        }}
                      />
                      Tự nhập mã
                    </label>
                  )}
                </div>
                {form.formulaId || manualCodeMode ? (
                  <input
                    style={inputStyle}
                    required={manualCodeMode}
                    disabled={Boolean(form.formulaId)}
                    value={form.formulaCode}
                    onChange={(e) => setForm({ ...form, formulaCode: e.target.value.toUpperCase() })}
                    placeholder="VD: CT-0001"
                  />
                ) : (
                  <input
                    style={{ ...inputStyle, background: 'var(--bg-muted)', color: 'var(--text-muted)' }}
                    disabled
                    value="Tự động tạo mã (CT-0001)"
                    readOnly
                  />
                )}
              </div>

              <div style={{ gridColumn: 'span 2' }}>
                <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>Tên công thức *</label>
                <input
                  style={inputStyle}
                  required
                  value={form.formulaName}
                  onChange={(e) => setForm({ ...form, formulaName: e.target.value })}
                  placeholder="Nhập tên công thức tính giá..."
                />
              </div>

              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>Chế độ tính (CalculationMode)</label>
                <select
                  style={inputStyle}
                  value={form.calculationMode}
                  onChange={(e) => {
                    const mode = e.target.value;
                    setForm({
                      ...form,
                      calculationMode: mode,
                      visibleFields: parseVisibleFields(null, mode).filter((k) =>
                        capabilities.allowedVisibleFields.includes(k)
                      ),
                    });
                  }}
                >
                  {allowedModes.map((m) => (
                    <option key={m.value} value={m.value}>{m.label}</option>
                  ))}
                </select>
              </div>

              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>Nhóm công thức</label>
                <input
                  style={inputStyle}
                  value={form.formulaGroupName}
                  onChange={(e) => setForm({ ...form, formulaGroupName: e.target.value })}
                  placeholder="Nhóm phân loại (tùy chọn)"
                />
              </div>

              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>ĐVT mặc định trên POS</label>
                <select
                  style={inputStyle}
                  value={form.defaultUnitCode}
                  onChange={(e) => setForm({ ...form, defaultUnitCode: e.target.value })}
                >
                  {allowedUnits.map((u) => (
                    <option key={u} value={u}>{u}</option>
                  ))}
                </select>
              </div>

              {capabilities.hasDailyPriceBoard && (
                <div>
                  <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>Liên kết Mã Bảng Giá Ngày</label>
                  <select
                    style={inputStyle}
                    value={form.defaultScheduleItemCode}
                    onChange={(e) => setForm({ ...form, defaultScheduleItemCode: e.target.value })}
                  >
                    <option value="">— Không liên kết —</option>
                    {schedules.map((s) => (
                      <option key={s.itemCode} value={s.itemCode}>
                        {s.itemCode} — {s.itemName} ({fmt(s.sellPrice)}/{s.unitCode})
                      </option>
                    ))}
                  </select>
                </div>
              )}

              {capabilities.allowedVisibleFields.includes('LaborFee') && (
                <div>
                  <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>
                    {t('pos.fee.primary.label', 'Phụ phí dịch vụ')} mặc định
                  </label>
                  <input
                    style={inputStyle}
                    type="number"
                    min="0"
                    value={form.defaultLaborFee}
                    onChange={(e) => setForm({ ...form, defaultLaborFee: Number(e.target.value) })}
                  />
                </div>
              )}

              {capabilities.allowedVisibleFields.includes('StoneFee') && (
                <div>
                  <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>
                    {t('pos.fee.secondary.label', 'Phí bổ sung')} mặc định
                  </label>
                  <input
                    style={inputStyle}
                    type="number"
                    min="0"
                    value={form.defaultStoneFee}
                    onChange={(e) => setForm({ ...form, defaultStoneFee: Number(e.target.value) })}
                  />
                </div>
              )}

              {capabilities.allowedVisibleFields.includes('PrepFee') && (
                <div>
                  <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>
                    Phí sơ chế mặc định
                  </label>
                  <input
                    style={inputStyle}
                    type="number"
                    min="0"
                    value={form.defaultPrepFee}
                    onChange={(e) => setForm({ ...form, defaultPrepFee: Number(e.target.value) })}
                  />
                </div>
              )}

              <div>
                <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>VAT mặc định (%)</label>
                <input
                  style={inputStyle}
                  type="number"
                  min="0"
                  max="30"
                  step="0.5"
                  value={form.defaultTaxRate}
                  onChange={(e) => setForm({ ...form, defaultTaxRate: Number(e.target.value) })}
                />
              </div>
            </div>

            <div>
              <label style={{ fontSize: '0.78rem', fontWeight: 600, display: 'block', marginBottom: 4 }}>Mô tả biểu thức hiển thị cho thu ngân</label>
              <input
                style={inputStyle}
                value={form.expressionText}
                onChange={(e) => setForm({ ...form, expressionText: e.target.value })}
              />
            </div>

            {/* Visible Fields Checkboxes — Filtered Strictly by Industry Capabilities */}
            <div>
              <div style={{ fontSize: '0.82rem', fontWeight: 700, marginBottom: 6 }}>
                Các cột hiển thị trên POS Grid (VisibleFieldsJson)
              </div>
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 12 }}>
                {allowedFields.map((f) => (
                  <label key={f.key} style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.82rem', cursor: 'pointer' }}>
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
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.82rem', cursor: 'pointer' }}>
                <input type="checkbox" checked={form.allowManualPriceEdit} onChange={(e) => setForm({ ...form, allowManualPriceEdit: e.target.checked })} />
                Cho phép thu ngân sửa Đơn giá trực tiếp (khi có quyền <code>pricing.prices.override</code>)
              </label>
              {capabilities.priceBoardShowsPurity && (
                <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.82rem', cursor: 'pointer' }}>
                  <input type="checkbox" checked={form.applyPurityFactor} onChange={(e) => setForm({ ...form, applyPurityFactor: e.target.checked })} />
                  Nhân hệ số hàm lượng %
                </label>
              )}
            </div>

            {/* Category Binding */}
            <div style={{ borderTop: '1px solid var(--border-subtle)', paddingTop: '0.75rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8, flexWrap: 'wrap', gap: 8 }}>
                <span style={{ fontSize: '0.86rem', fontWeight: 700, display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                  <Layers size={15} /> Gán công thức mặc định cho Danh mục ngành ({boundCategoryIds.length} đã chọn)
                </span>
                {capabilities.hasDailyPriceBoard && (
                  <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.78rem' }}>
                    <input type="checkbox" checked={applyScheduleToCategories} onChange={(e) => setApplyScheduleToCategories(e.target.checked)} />
                    Đồng bộ luôn Mã Bảng Giá Ngày xuống các danh mục đã chọn
                  </label>
                )}
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(210px, 1fr))', gap: 8 }}>
                {categories.map((c) => {
                  const checked = boundCategoryIds.includes(c.categoryId);
                  return (
                    <label
                      key={c.categoryId}
                      style={{
                        display: 'flex',
                        alignItems: 'center',
                        gap: 6,
                        padding: '0.45rem 0.65rem',
                        borderRadius: 8,
                        border: checked ? '1px solid var(--primary)' : '1px solid var(--border-subtle)',
                        background: checked ? 'var(--primary-soft)' : 'var(--bg-surface)',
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
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(140px, 1fr))', gap: 10, marginBottom: '0.75rem' }}>
              {form.calculationMode === 'GOLD_TLV_PLUS_LABOR' ? (
                <>
                  <div>
                    <label style={{ fontSize: '0.75rem', display: 'block', marginBottom: 3 }}>TLT ({sim.unitCode})</label>
                    <input style={inputStyle} type="number" step="0.01" value={sim.totalWeight} onChange={(e) => setSim({ ...sim, totalWeight: Number(e.target.value) })} />
                  </div>
                  <div>
                    <label style={{ fontSize: '0.75rem', display: 'block', marginBottom: 3 }}>TLH ({sim.unitCode})</label>
                    <input style={inputStyle} type="number" step="0.01" value={sim.stoneWeight} onChange={(e) => setSim({ ...sim, stoneWeight: Number(e.target.value) })} />
                  </div>
                </>
              ) : (
                <div>
                  <label style={{ fontSize: '0.75rem', display: 'block', marginBottom: 3 }}>{t('pos.qty.label', 'Số lượng')}</label>
                  <input style={inputStyle} type="number" step="0.01" value={sim.qty} onChange={(e) => setSim({ ...sim, qty: Number(e.target.value) })} />
                </div>
              )}

              <div>
                <label style={{ fontSize: '0.75rem', display: 'block', marginBottom: 3 }}>ĐVT bán</label>
                <select style={inputStyle} value={sim.unitCode} onChange={(e) => setSim({ ...sim, unitCode: e.target.value })}>
                  {allowedUnits.map((u) => <option key={u} value={u}>{u}</option>)}
                </select>
              </div>

              {capabilities.hasWeightFormula && (
                <div>
                  <label style={{ fontSize: '0.75rem', display: 'block', marginBottom: 3 }}>ĐVT bảng giá</label>
                  <select style={inputStyle} value={sim.scheduleUnitCode} onChange={(e) => setSim({ ...sim, scheduleUnitCode: e.target.value })}>
                    <option value="">Trùng ĐVT bán</option>
                    {allowedUnits.map((u) => <option key={u} value={u}>{u}</option>)}
                  </select>
                </div>
              )}

              <div>
                <label style={{ fontSize: '0.75rem', display: 'block', marginBottom: 3 }}>{t('pos.unitPrice.label', 'Đơn giá')}</label>
                <input style={inputStyle} type="number" value={sim.unitPrice} onChange={(e) => setSim({ ...sim, unitPrice: Number(e.target.value) })} />
              </div>

              {(capabilities.allowedVisibleFields.includes('LaborFee') || capabilities.allowedVisibleFields.includes('PrepFee')) && (
                <div>
                  <label style={{ fontSize: '0.75rem', display: 'block', marginBottom: 3 }}>{t('pos.fee.primary.label', 'Phụ phí dịch vụ')}</label>
                  <input
                    style={inputStyle}
                    type="number"
                    value={form.calculationMode === 'FRESH_WEIGHT_PLUS_PREP' ? sim.prepFee : sim.laborFee}
                    onChange={(e) =>
                      setSim({
                        ...sim,
                        ...(form.calculationMode === 'FRESH_WEIGHT_PLUS_PREP'
                          ? { prepFee: Number(e.target.value) }
                          : { laborFee: Number(e.target.value) }),
                      })
                    }
                  />
                </div>
              )}
            </div>

            <div
              style={{
                padding: '0.75rem 1rem',
                borderRadius: 10,
                background: 'var(--bg-muted)',
                border: '1px solid var(--border-subtle)',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                flexWrap: 'wrap',
                gap: 10,
              }}
            >
              <div style={{ fontSize: '0.84rem' }}>
                {simResult.validationError ? (
                  <span style={{ color: 'var(--danger)', fontWeight: 700 }}>{simResult.validationError}</span>
                ) : (
                  <>
                    {simResult.goldWeight != null && (
                      <span>TLV = <strong>{simResult.goldWeight} {sim.unitCode}</strong> · </span>
                    )}
                    Giá trị hàng: <strong>{fmt(simResult.baseMaterialAmount)}</strong> · Phụ phí: <strong>{fmt(simResult.totalFees)}</strong> · VAT: <strong>{fmt(simResult.taxAmount)}</strong>
                  </>
                )}
              </div>
              <div style={{ fontSize: '1.25rem', fontWeight: 900, color: 'var(--success)' }}>
                Thành tiền: {fmt(simResult.lineTotal)}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
