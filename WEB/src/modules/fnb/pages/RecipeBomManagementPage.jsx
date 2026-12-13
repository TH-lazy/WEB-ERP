import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Calculator,
  CheckCircle2,
  ChefHat,
  Coffee,
  Layers,
  Plus,
  RefreshCw,
  ShieldAlert,
  Trash2,
} from 'lucide-react';
import { fnbService } from '../../../services/fnbService';
import { catalogService } from '../../../services/catalogService';

const CHANNEL_SCOPES = [
  { value: 'ALL', label: 'Mọi kênh (Tại quán + Mang đi)' },
  { value: 'DINE_IN', label: 'Chỉ phục vụ tại bàn (DINE_IN)' },
  { value: 'TAKEAWAY_DELIVERY', label: 'Chỉ Mang đi / Giao hàng (Bao bì)' },
];

const MODIFIER_ACTIONS = [
  { value: 'NONE', label: 'Không ảnh hưởng kho (VD: Ít đá / 50% đường)' },
  { value: 'ADD', label: 'Cộng thêm NVL (VD: +30g Trân châu)' },
  { value: 'MULTIPLY_RECIPE', label: 'Nhân hệ số toàn công thức (VD: Size L = 1.35x)' },
  { value: 'REPLACE_INGREDIENT', label: 'Thay thế NVL (VD: Đổi sữa tươi -> Sữa yến mạch)' },
];

const fmtMoney = (v) => `${Math.round(Number(v) || 0).toLocaleString('vi-VN')} đ`;

export default function RecipeBomManagementPage() {
  const [tab, setTab] = useState('RECIPES'); // RECIPES | SIMULATOR | MODIFIERS
  const [recipes, setRecipes] = useState([]);
  const [products, setProducts] = useState([]);
  const [modGroups, setModGroups] = useState([]);
  const [modOptions, setModOptions] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  // Recipe Builder Form
  const [recipeForm, setRecipeForm] = useState({
    productVariantId: '',
    recipeCode: '',
    recipeName: '',
    yieldQty: 1,
    yieldUnitCode: 'CUP',
    expectedWastePct: 0,
    notes: '',
    lines: [
      {
        ingredientVariantId: '',
        qtyPerYield: 20,
        unitCode: 'GRAM',
        baseConversionFactor: 1,
        wastagePct: 5,
        isPackaging: false,
        consumeChannelScope: 'ALL',
        unitCostEstimate: 250,
      },
    ],
  });

  // Yield Simulator (Nhập 1 KG cà phê -> pha được n ly -> giá vốn & biên lợi nhuận)
  const [sim, setSim] = useState({
    ingredientName: 'Cà phê hạt Arabica rang mộc',
    purchaseQty: 1,
    purchaseUnit: 'KG',
    conversionFactor: 1000,
    baseUnit: 'GRAM',
    purchaseUnitCost: 250000,
    qtyPerCup: 20,
    wastagePct: 5,
    sellingPricePerCup: 35000,
    otherPackagingCostPerCup: 2500,
  });

  // Modifier Forms
  const [groupForm, setGroupForm] = useState({ groupCode: '', groupName: '', selectionMode: 'SINGLE', isRequired: false, maxSelect: 1 });
  const [optForm, setOptForm] = useState({
    modifierGroupId: '',
    optionCode: '',
    optionName: '',
    extraPrice: 0,
    ingredientAction: 'NONE',
    ingredientVariantId: '',
    ingredientQty: 30,
    ingredientUnitCode: 'GRAM',
  });

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [recList, prodRes, modRes] = await Promise.all([
        fnbService.getRecipes(true).catch(() => []),
        catalogService.getProductsPaged({ page: 1, pageSize: 200 }).catch(() => ({ items: [] })),
        fnbService.getModifierGroups().catch(() => ({ groups: [], options: [] })),
      ]);
      setRecipes(Array.isArray(recList) ? recList : []);
      const items = prodRes?.items || prodRes?.data?.items || (Array.isArray(prodRes) ? prodRes : []);
      setProducts(items);
      setModGroups(modRes?.groups || []);
      setModOptions(modRes?.options || []);
    } catch (err) {
      setError(err?.message || 'Không thể tải dữ liệu BOM & Định mức F&B.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const variantChoices = useMemo(
    () =>
      products
        .map((p) => ({
          variantId: p.defaultVariantId || p.DefaultVariantId || p.variantId || p.productId,
          label: `${p.sku || p.productCode || ''} — ${p.productName || p.ProductName || ''}`,
        }))
        .filter((x) => Boolean(x.variantId)),
    [products]
  );

  const estimatedRecipeCost = useMemo(() => {
    const yieldQty = Math.max(0.0001, Number(recipeForm.yieldQty) || 1);
    const sum = recipeForm.lines.reduce((acc, l) => {
      const net = (Number(l.qtyPerYield) || 0) / yieldQty * (Number(l.baseConversionFactor) || 1) * (1 + (Number(l.wastagePct) || 0) / 100);
      return acc + net * (Number(l.unitCostEstimate) || 0);
    }, 0);
    return Math.round(sum * (1 + (Number(recipeForm.expectedWastePct) || 0) / 100));
  }, [recipeForm]);

  const simResult = useMemo(() => {
    const totalStock = (Number(sim.purchaseQty) || 0) * (Number(sim.conversionFactor) || 1);
    const baseUnitCost = (Number(sim.purchaseUnitCost) || 0) / Math.max(1, Number(sim.conversionFactor) || 1);
    const netPerCup = (Number(sim.qtyPerCup) || 0) * (1 + (Number(sim.wastagePct) || 0) / 100);
    const maxCups = netPerCup > 0 ? Math.floor(totalStock / netPerCup) : 0;
    const leftover = Math.max(0, Number((totalStock - maxCups * netPerCup).toFixed(2)));
    const ingredientCostPerCup = Math.round(netPerCup * baseUnitCost);
    const totalCostPerCup = ingredientCostPerCup + (Number(sim.otherPackagingCostPerCup) || 0);
    const revenueTotal = maxCups * (Number(sim.sellingPricePerCup) || 0);
    const grossProfitPerCup = (Number(sim.sellingPricePerCup) || 0) - totalCostPerCup;
    const marginPct = sim.sellingPricePerCup > 0 ? ((grossProfitPerCup / sim.sellingPricePerCup) * 100).toFixed(1) : '0.0';
    return { totalStock, baseUnitCost, netPerCup, maxCups, leftover, ingredientCostPerCup, totalCostPerCup, revenueTotal, grossProfitPerCup, marginPct };
  }, [sim]);

  const handleSaveRecipe = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await fnbService.upsertRecipe({
        ...recipeForm,
        yieldQty: Number(recipeForm.yieldQty) || 1,
        expectedWastePct: Number(recipeForm.expectedWastePct) || 0,
        lines: recipeForm.lines.map((l, idx) => ({
          ...l,
          lineOrder: idx + 1,
          qtyPerYield: Number(l.qtyPerYield) || 0,
          baseConversionFactor: Number(l.baseConversionFactor) || 1,
          wastagePct: Number(l.wastagePct) || 0,
          unitCostEstimate: Number(l.unitCostEstimate) || 0,
        })),
      });
      setNotice('Đã lưu công thức pha chế (BOM) và cập nhật giá vốn định mức thành công!');
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lưu công thức thất bại.');
    }
  };

  const handleSaveGroup = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await fnbService.upsertModifierGroup({ ...groupForm, maxSelect: Number(groupForm.maxSelect) || 1 });
      setNotice('Đã lưu nhóm tùy chọn / Topping.');
      setGroupForm({ groupCode: '', groupName: '', selectionMode: 'SINGLE', isRequired: false, maxSelect: 1 });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lưu nhóm Topping thất bại.');
    }
  };

  const handleSaveOption = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await fnbService.upsertModifierOption({
        ...optForm,
        extraPrice: Number(optForm.extraPrice) || 0,
        ingredientVariantId: optForm.ingredientVariantId || null,
        ingredientQty: optForm.ingredientAction === 'NONE' ? null : Number(optForm.ingredientQty) || 0,
      });
      setNotice('Đã lưu tùy chọn Topping gắn định mức kho thành công.');
      setOptForm({ ...optForm, optionCode: '', optionName: '', extraPrice: 0 });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lưu tùy chọn thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', margin: 0 }}>
            <ChefHat size={24} /> Định Mức Pha Chế (BOM / Recipe) &amp; Topping F&amp;B
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Thiết lập công thức định lượng nguyên vật liệu, hao hụt pha chế, bao bì theo kênh bán và Topping trừ kho tự động (Backflush).
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><ShieldAlert size={16} />{error}</div>}
      {notice && <div className="alert alert-success" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><CheckCircle2 size={16} />{notice}</div>}

      <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
        <button type="button" className={tab === 'RECIPES' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('RECIPES')}>
          <Coffee size={15} /> Công thức BOM ({recipes.length})
        </button>
        <button type="button" className={tab === 'SIMULATOR' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('SIMULATOR')}>
          <Calculator size={15} /> Mô phỏng Hiệu suất (1 KG → n Ly)
        </button>
        <button type="button" className={tab === 'MODIFIERS' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('MODIFIERS')}>
          <Layers size={15} /> Nhóm Tùy chọn &amp; Topping ({modGroups.length})
        </button>
      </div>

      {tab === 'RECIPES' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(420px, 1.1fr) 1fr', gap: '1rem', alignItems: 'start' }}>
          <form className="card" onSubmit={handleSaveRecipe} style={{ padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.7rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <h3 style={{ margin: 0 }}>Thiết lập Công thức Định mức (BOM)</h3>
              <span className="badge badge-primary">Giá vốn ước tính: {fmtMoney(estimatedRecipeCost)} / {recipeForm.yieldUnitCode}</span>
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.6rem' }}>
              <div style={{ gridColumn: '1 / -1' }}>
                <label className="form-label">Món bán / Bán thành phẩm đầu ra *</label>
                <select className="form-input" required value={recipeForm.productVariantId}
                  onChange={(e) => setRecipeForm({ ...recipeForm, productVariantId: e.target.value })}>
                  <option value="">— Chọn SKU món cần gắn công thức —</option>
                  {variantChoices.map((v) => <option key={v.variantId} value={v.variantId}>{v.label}</option>)}
                </select>
              </div>
              <div>
                <label className="form-label">Mã công thức *</label>
                <input className="form-input" required placeholder="VD: BOM-CFSD-M" value={recipeForm.recipeCode}
                  onChange={(e) => setRecipeForm({ ...recipeForm, recipeCode: e.target.value.toUpperCase() })} />
              </div>
              <div>
                <label className="form-label">Tên công thức *</label>
                <input className="form-input" required placeholder="VD: Cà phê sữa đá Size M" value={recipeForm.recipeName}
                  onChange={(e) => setRecipeForm({ ...recipeForm, recipeName: e.target.value })} />
              </div>
              <div>
                <label className="form-label">Sản lượng đầu ra (Yield) &amp; ĐVT</label>
                <div style={{ display: 'flex', gap: 6 }}>
                  <input type="number" step="0.01" min="0.01" className="form-input" style={{ width: 90 }} value={recipeForm.yieldQty}
                    onChange={(e) => setRecipeForm({ ...recipeForm, yieldQty: e.target.value })} />
                  <input className="form-input" value={recipeForm.yieldUnitCode}
                    onChange={(e) => setRecipeForm({ ...recipeForm, yieldUnitCode: e.target.value.toUpperCase() })} />
                </div>
              </div>
              <div>
                <label className="form-label">Hao hụt chung công thức (%)</label>
                <input type="number" step="0.5" min="0" max="50" className="form-input" value={recipeForm.expectedWastePct}
                  onChange={(e) => setRecipeForm({ ...recipeForm, expectedWastePct: e.target.value })} />
              </div>
            </div>

            <div style={{ fontWeight: 700, fontSize: '0.84rem', marginTop: '0.25rem' }}>Danh sách Nguyên vật liệu &amp; Bao bì đầu vào:</div>
            {recipeForm.lines.map((line, idx) => (
              <div key={idx} className="card" style={{ padding: '0.65rem', background: 'var(--bg-input)', display: 'grid', gridTemplateColumns: '1fr 90px 78px 75px 95px 32px', gap: '0.4rem', alignItems: 'end' }}>
                <div style={{ gridColumn: '1 / -1', display: 'grid', gridTemplateColumns: '1.3fr 1fr', gap: '0.4rem' }}>
                  <div>
                    <label className="form-label" style={{ fontSize: '0.74rem' }}>Nguyên vật liệu #{idx + 1}</label>
                    <select className="form-input" required value={line.ingredientVariantId}
                      onChange={(e) => {
                        const next = [...recipeForm.lines];
                        next[idx] = { ...next[idx], ingredientVariantId: e.target.value };
                        setRecipeForm({ ...recipeForm, lines: next });
                      }}>
                      <option value="">— Chọn NVL —</option>
                      {variantChoices.map((v) => <option key={v.variantId} value={v.variantId}>{v.label}</option>)}
                    </select>
                  </div>
                  <div>
                    <label className="form-label" style={{ fontSize: '0.74rem' }}>Kênh áp dụng</label>
                    <select className="form-input" value={line.consumeChannelScope}
                      onChange={(e) => {
                        const next = [...recipeForm.lines];
                        next[idx] = { ...next[idx], consumeChannelScope: e.target.value, isPackaging: e.target.value === 'TAKEAWAY_DELIVERY' };
                        setRecipeForm({ ...recipeForm, lines: next });
                      }}>
                      {CHANNEL_SCOPES.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
                    </select>
                  </div>
                </div>
                <div>
                  <label className="form-label" style={{ fontSize: '0.74rem' }}>Định lượng</label>
                  <input type="number" step="0.1" min="0.01" className="form-input" value={line.qtyPerYield}
                    onChange={(e) => {
                      const next = [...recipeForm.lines];
                      next[idx] = { ...next[idx], qtyPerYield: e.target.value };
                      setRecipeForm({ ...recipeForm, lines: next });
                    }} />
                </div>
                <div>
                  <label className="form-label" style={{ fontSize: '0.74rem' }}>ĐVT</label>
                  <input className="form-input" value={line.unitCode}
                    onChange={(e) => {
                      const next = [...recipeForm.lines];
                      next[idx] = { ...next[idx], unitCode: e.target.value.toUpperCase() };
                      setRecipeForm({ ...recipeForm, lines: next });
                    }} />
                </div>
                <div>
                  <label className="form-label" style={{ fontSize: '0.74rem' }}>Hao hụt %</label>
                  <input type="number" step="0.5" min="0" className="form-input" value={line.wastagePct}
                    onChange={(e) => {
                      const next = [...recipeForm.lines];
                      next[idx] = { ...next[idx], wastagePct: e.target.value };
                      setRecipeForm({ ...recipeForm, lines: next });
                    }} />
                </div>
                <div>
                  <label className="form-label" style={{ fontSize: '0.74rem' }}>Giá vốn/ĐVT</label>
                  <input type="number" step="10" min="0" className="form-input" value={line.unitCostEstimate}
                    onChange={(e) => {
                      const next = [...recipeForm.lines];
                      next[idx] = { ...next[idx], unitCostEstimate: e.target.value };
                      setRecipeForm({ ...recipeForm, lines: next });
                    }} />
                </div>
                <button
                  type="button"
                  className="btn-secondary"
                  style={{ padding: '0.35rem' }}
                  onClick={() => setRecipeForm({ ...recipeForm, lines: recipeForm.lines.filter((_, i) => i !== idx) })}
                  disabled={recipeForm.lines.length <= 1}
                >
                  <Trash2 size={14} />
                </button>
              </div>
            ))}

            <div style={{ display: 'flex', justifyContent: 'space-between', marginTop: '0.25rem' }}>
              <button
                type="button"
                className="btn-secondary"
                onClick={() =>
                  setRecipeForm({
                    ...recipeForm,
                    lines: [
                      ...recipeForm.lines,
                      { ingredientVariantId: '', qtyPerYield: 10, unitCode: 'GRAM', baseConversionFactor: 1, wastagePct: 0, isPackaging: false, consumeChannelScope: 'ALL', unitCostEstimate: 0 },
                    ],
                  })
                }
              >
                <Plus size={14} /> Thêm nguyên liệu
              </button>
              <button type="submit" className="btn-primary">Lưu Công thức BOM</button>
            </div>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Công thức</th>
                  <th>Sản lượng</th>
                  <th>Số NVL</th>
                  <th style={{ textAlign: 'right' }}>Giá vốn chuẩn</th>
                  <th>Phiên bản</th>
                </tr>
              </thead>
              <tbody>
                {recipes.map((r) => (
                  <tr key={r.RecipeId || r.recipeId}>
                    <td>
                      <strong>{r.RecipeName || r.recipeName}</strong>
                      <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                        <code>{r.RecipeCode || r.recipeCode}</code> · SKU: <code>{r.VariantSku || r.variantSku}</code>
                      </div>
                    </td>
                    <td>{r.YieldQty ?? 1} {r.YieldUnitCode || 'CUP'}</td>
                    <td>{r.IngredientCount ?? 0} NVL</td>
                    <td style={{ textAlign: 'right', fontWeight: 700 }}>{fmtMoney(r.StandardCostCached ?? 0)}</td>
                    <td><span className="badge">v{r.VersionNo ?? 1}</span></td>
                  </tr>
                ))}
                {recipes.length === 0 && (
                  <tr><td colSpan={5} style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có công thức BOM nào. Hãy khai báo ở biểu mẫu bên trái.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'SIMULATOR' && (
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '1rem', alignItems: 'start' }}>
          <div className="card" style={{ padding: '1.1rem', display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.75rem' }}>
            <h3 style={{ gridColumn: '1 / -1', margin: 0 }}>Thông số Nhập Nguyên Liệu &amp; Định Mức Pha Chế</h3>
            <div style={{ gridColumn: '1 / -1' }}>
              <label className="form-label">Tên nguyên liệu chính</label>
              <input className="form-input" value={sim.ingredientName} onChange={(e) => setSim({ ...sim, ingredientName: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Số lượng nhập (ĐVT mua)</label>
              <input type="number" step="0.1" className="form-input" value={sim.purchaseQty} onChange={(e) => setSim({ ...sim, purchaseQty: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Hệ số quy đổi ({sim.purchaseUnit} → {sim.baseUnit})</label>
              <input type="number" className="form-input" value={sim.conversionFactor} onChange={(e) => setSim({ ...sim, conversionFactor: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Giá nhập / 1 {sim.purchaseUnit} (VNĐ)</label>
              <input type="number" step="1000" className="form-input" value={sim.purchaseUnitCost} onChange={(e) => setSim({ ...sim, purchaseUnitCost: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Định mức 1 ly ({sim.baseUnit})</label>
              <input type="number" step="1" className="form-input" value={sim.qtyPerCup} onChange={(e) => setSim({ ...sim, qtyPerCup: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Hao hụt xay / chiết xuất (%)</label>
              <input type="number" step="0.5" className="form-input" value={sim.wastagePct} onChange={(e) => setSim({ ...sim, wastagePct: e.target.value })} />
            </div>
            <div>
              <label className="form-label">Chi phí bao bì/sữa/đá khác mỗi ly</label>
              <input type="number" step="500" className="form-input" value={sim.otherPackagingCostPerCup} onChange={(e) => setSim({ ...sim, otherPackagingCostPerCup: e.target.value })} />
            </div>
            <div style={{ gridColumn: '1 / -1' }}>
              <label className="form-label">Giá bán dự kiến mỗi ly (VNĐ)</label>
              <input type="number" step="1000" className="form-input" value={sim.sellingPricePerCup} onChange={(e) => setSim({ ...sim, sellingPricePerCup: e.target.value })} />
            </div>
          </div>

          <div className="card" style={{ padding: '1.1rem', display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
            <h3 style={{ margin: 0 }}>Kết quả Quy đổi &amp; Dự toán Lợi nhuận</h3>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.65rem' }}>
              <div className="card" style={{ padding: '0.8rem', background: 'var(--bg-input)' }}>
                <div className="text-muted" style={{ fontSize: '0.78rem' }}>Tồn kho quy đổi ĐVT cơ sở</div>
                <div style={{ fontSize: '1.35rem', fontWeight: 800 }}>{simResult.totalStock.toLocaleString('vi-VN')} {sim.baseUnit}</div>
                <div className="text-muted" style={{ fontSize: '0.76rem' }}>Đơn giá vốn: {simResult.baseUnitCost.toLocaleString('vi-VN')} đ/{sim.baseUnit}</div>
              </div>
              <div className="card" style={{ padding: '0.8rem', background: 'rgba(22, 163, 74, 0.1)' }}>
                <div className="text-muted" style={{ fontSize: '0.78rem' }}>Số ly pha chế tối đa (sau hao hụt)</div>
                <div style={{ fontSize: '1.45rem', fontWeight: 900, color: '#15803d' }}>{simResult.maxCups} ly</div>
                <div className="text-muted" style={{ fontSize: '0.76rem' }}>Tiêu hao/ly: {simResult.netPerCup} {sim.baseUnit} · Dư: {simResult.leftover} {sim.baseUnit}</div>
              </div>
              <div className="card" style={{ padding: '0.8rem', background: 'var(--bg-input)' }}>
                <div className="text-muted" style={{ fontSize: '0.78rem' }}>Tổng Giá vốn / 1 ly</div>
                <div style={{ fontSize: '1.25rem', fontWeight: 800 }}>{fmtMoney(simResult.totalCostPerCup)}</div>
                <div className="text-muted" style={{ fontSize: '0.76rem' }}>Riêng {sim.ingredientName}: {fmtMoney(simResult.ingredientCostPerCup)}</div>
              </div>
              <div className="card" style={{ padding: '0.8rem', background: 'rgba(37, 99, 235, 0.08)' }}>
                <div className="text-muted" style={{ fontSize: '0.78rem' }}>Lợi nhuận gộp / 1 ly</div>
                <div style={{ fontSize: '1.25rem', fontWeight: 800, color: '#1d4ed8' }}>{fmtMoney(simResult.grossProfitPerCup)} ({simResult.marginPct}%)</div>
                <div className="text-muted" style={{ fontSize: '0.76rem' }}>Doanh thu dự kiến mẻ: {fmtMoney(simResult.revenueTotal)}</div>
              </div>
            </div>
          </div>
        </div>
      )}

      {tab === 'MODIFIERS' && (
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '1rem', alignItems: 'start' }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
            <form className="card" onSubmit={handleSaveGroup} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.6rem' }}>
              <h3 style={{ gridColumn: '1 / -1', margin: 0 }}>1. Tạo Nhóm Tùy chọn (Size / Đường / Đá / Topping)</h3>
              <div>
                <label className="form-label">Mã nhóm *</label>
                <input className="form-input" required placeholder="TOPPING" value={groupForm.groupCode} onChange={(e) => setGroupForm({ ...groupForm, groupCode: e.target.value.toUpperCase() })} />
              </div>
              <div>
                <label className="form-label">Tên nhóm *</label>
                <input className="form-input" required placeholder="Topping thêm" value={groupForm.groupName} onChange={(e) => setGroupForm({ ...groupForm, groupName: e.target.value })} />
              </div>
              <div>
                <label className="form-label">Kiểu chọn</label>
                <select className="form-input" value={groupForm.selectionMode} onChange={(e) => setGroupForm({ ...groupForm, selectionMode: e.target.value })}>
                  <option value="SINGLE">Chọn 1 (SINGLE)</option>
                  <option value="MULTI">Chọn nhiều (MULTI)</option>
                </select>
              </div>
              <div>
                <label className="form-label">Tối đa chọn</label>
                <input type="number" min="1" className="form-input" value={groupForm.maxSelect} onChange={(e) => setGroupForm({ ...groupForm, maxSelect: e.target.value })} />
              </div>
              <button type="submit" className="btn-primary" style={{ gridColumn: '1 / -1' }}><Plus size={14} /> Lưu Nhóm</button>
            </form>

            <form className="card" onSubmit={handleSaveOption} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.6rem' }}>
              <h3 style={{ gridColumn: '1 / -1', margin: 0 }}>2. Thêm Tùy chọn Gắn Định mức Kho</h3>
              <div style={{ gridColumn: '1 / -1' }}>
                <label className="form-label">Thuộc nhóm *</label>
                <select className="form-input" required value={optForm.modifierGroupId} onChange={(e) => setOptForm({ ...optForm, modifierGroupId: e.target.value })}>
                  <option value="">— Chọn nhóm tùy chọn —</option>
                  {modGroups.map((g) => <option key={g.ModifierGroupId || g.modifierGroupId} value={g.ModifierGroupId || g.modifierGroupId}>{g.GroupName || g.groupName}</option>)}
                </select>
              </div>
              <div>
                <label className="form-label">Mã tùy chọn *</label>
                <input className="form-input" required placeholder="BOBA_BLACK" value={optForm.optionCode} onChange={(e) => setOptForm({ ...optForm, optionCode: e.target.value.toUpperCase() })} />
              </div>
              <div>
                <label className="form-label">Tên tùy chọn *</label>
                <input className="form-input" required placeholder="Trân châu đen (+30g)" value={optForm.optionName} onChange={(e) => setOptForm({ ...optForm, optionName: e.target.value })} />
              </div>
              <div>
                <label className="form-label">Phụ thu giá bán (VNĐ)</label>
                <input type="number" step="1000" className="form-input" value={optForm.extraPrice} onChange={(e) => setOptForm({ ...optForm, extraPrice: e.target.value })} />
              </div>
              <div>
                <label className="form-label">Tác động trừ kho</label>
                <select className="form-input" value={optForm.ingredientAction} onChange={(e) => setOptForm({ ...optForm, ingredientAction: e.target.value })}>
                  {MODIFIER_ACTIONS.map((a) => <option key={a.value} value={a.value}>{a.label}</option>)}
                </select>
              </div>
              {optForm.ingredientAction !== 'NONE' && (
                <>
                  <div style={{ gridColumn: '1 / -1' }}>
                    <label className="form-label">Nguyên liệu kho tương ứng</label>
                    <select className="form-input" value={optForm.ingredientVariantId} onChange={(e) => setOptForm({ ...optForm, ingredientVariantId: e.target.value })}>
                      <option value="">— Chọn nguyên liệu —</option>
                      {variantChoices.map((v) => <option key={v.variantId} value={v.variantId}>{v.label}</option>)}
                    </select>
                  </div>
                  <div>
                    <label className="form-label">Định lượng / Hệ số</label>
                    <input type="number" step="0.05" className="form-input" value={optForm.ingredientQty} onChange={(e) => setOptForm({ ...optForm, ingredientQty: e.target.value })} />
                  </div>
                  <div>
                    <label className="form-label">ĐVT</label>
                    <input className="form-input" value={optForm.ingredientUnitCode} onChange={(e) => setOptForm({ ...optForm, ingredientUnitCode: e.target.value.toUpperCase() })} />
                  </div>
                </>
              )}
              <button type="submit" className="btn-primary" style={{ gridColumn: '1 / -1' }}><Plus size={14} /> Lưu Tùy chọn</button>
            </form>
          </div>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Nhóm</th>
                  <th>Tùy chọn</th>
                  <th style={{ textAlign: 'right' }}>Giá thêm</th>
                  <th>Tác động kho</th>
                </tr>
              </thead>
              <tbody>
                {modOptions.map((o) => (
                  <tr key={o.ModifierOptionId || o.modifierOptionId}>
                    <td><span className="badge">{o.GroupName || o.groupName}</span></td>
                    <td><strong>{o.OptionName || o.optionName}</strong> <code>{o.OptionCode || o.optionCode}</code></td>
                    <td style={{ textAlign: 'right' }}>{fmtMoney(o.ExtraPrice ?? 0)}</td>
                    <td><code>{o.IngredientAction}</code> {o.IngredientQty ? `(${o.IngredientQty} ${o.IngredientUnitCode || ''})` : ''}</td>
                  </tr>
                ))}
                {modOptions.length === 0 && (
                  <tr><td colSpan={4} style={{ textAlign: 'center', padding: '1.2rem' }}>Chưa có tùy chọn Topping nào.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
