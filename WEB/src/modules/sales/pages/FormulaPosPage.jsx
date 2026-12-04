import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  Banknote,
  Calculator,
  CalendarClock,
  CheckCircle,
  Clock,
  CreditCard,
  Gem,
  Plus,
  Printer,
  RefreshCw,
  Scale,
  ShoppingCart,
  Sliders,
  Trash2,
} from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { orderService } from '../../../services/orderService';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

const PREP_PRESETS = [
  { label: 'Không sơ chế (0₫)', fee: 0 },
  { label: 'Cắt miếng / lát (+10.000₫)', fee: 10000 },
  { label: 'Làm sạch / rút chỉ (+15.000₫)', fee: 15000 },
  { label: 'Phi-lê & hút chân không (+25.000₫)', fee: 25000 },
];

function getIndustryFormulaProfile(industryCode, orgName) {
  if (industryCode === 'IND-JEWELRY') {
    return {
      formulaType: 'JEWELRY_GOLD_CRAFT',
      pageTitle: 'Bán Vàng Bạc & Chế Tác Theo Bảng Giá Phiên',
      pageSubtitle: `Cửa hàng ${orgName}: Tính giá theo Trọng lượng × Đơn giá vàng phiên + Tiền công + Tiền hột/đá + Tiền chế tác.`,
      defaultUnit: 'CHI',
      unitOptions: [
        { value: 'CHI', label: 'Chỉ (3.75g)' },
        { value: 'GRAM', label: 'Gram (g)' },
        { value: 'LUONG', label: 'Lượng / Cây' },
      ],
      defaultPricingMode: 'SPOT_MARKET',
      pricingModes: [
        { value: 'SPOT_MARKET', label: 'Giá vàng phiên (Mua / Bán)' },
        { value: 'FIXED', label: 'Giá niêm yết cố định' },
      ],
      itemPlaceholder: 'VD: Nhẫn Kim Cương Vàng Trắng 18K (1.85 chỉ)',
      schedCodePlaceholder: 'VD: GOLD-9999-PM',
      schedNamePlaceholder: 'VD: Vàng nhẫn 9999 phiên chiều',
      formulaCodePlaceholder: 'VD: JEW-DIAMOND-VIP',
      defaultExpression: '(Trọng lượng × Đơn giá vàng phiên) + Tiền công + Tiền hột/đá + Tiền chế tác − Chiết khấu',
      certLabel: 'Số giấy kiểm định GIA / Tem vàng',
      certPlaceholder: 'GIA-2026-...',
      requireIdCard: true,
      icon: Gem,
      defaultForm: { weight: 1.0, unitPrice: 6240000, laborFee: 450000, stoneFee: 1200000, craftFee: 350000, prepFee: 0, taxRate: 0.1 },
    };
  }
  if (industryCode === 'IND-FNB') {
    return {
      formulaType: 'FRESH_WEIGHT_PREP',
      pageTitle: 'Bán Hàng Cân Ký & Bảng Giá Chợ Theo Ngày / Khung Giờ',
      pageSubtitle: `Cửa hàng ${orgName}: Tính giá theo Trọng lượng thực cân × Đơn giá ngày/giờ + Phí sơ chế / cắt nhỏ / đóng khay.`,
      defaultUnit: 'KG',
      unitOptions: [
        { value: 'KG', label: 'Kilogram (kg)' },
        { value: 'GRAM', label: 'Gram (g)' },
        { value: 'PCS', label: 'Khay / Gói' },
      ],
      defaultPricingMode: 'DAILY_MARKET',
      pricingModes: [
        { value: 'DAILY_MARKET', label: 'Giá thực phẩm theo ngày' },
        { value: 'FLASH_MARKDOWN', label: 'Giảm giá xả hàng cuối ngày' },
        { value: 'FIXED', label: 'Giá niêm yết cố định' },
      ],
      itemPlaceholder: 'VD: Cá hồi Na Uy Fillet cắt sashimi (0.65 kg)',
      schedCodePlaceholder: 'VD: FRESH-SALMON-TODAY',
      schedNamePlaceholder: 'VD: Cá hồi Na Uy tươi giá hôm nay',
      formulaCodePlaceholder: 'VD: FNB-CUT-PREP',
      defaultExpression: '(Trọng lượng thực cân × Đơn giá ngày) + Phí sơ chế / cắt nhỏ − Chiết khấu',
      certLabel: 'Mã lô / Hạn sử dụng (FEFO)',
      certPlaceholder: 'LOT-20261127',
      requireIdCard: false,
      icon: Scale,
      defaultForm: { weight: 0.5, unitPrice: 168000, laborFee: 0, stoneFee: 0, craftFee: 0, prepFee: 15000, taxRate: 0.08 },
    };
  }
  return {
    formulaType: 'CUSTOM_WEIGHT_FEE',
    pageTitle: 'Bán Hàng Theo Bảng Giá Thời Điểm & Phụ Phí Tùy Biến',
    pageSubtitle: `Cửa hàng ${orgName}: Áp dụng bảng giá linh hoạt theo khung giờ/đợt mở bán kèm phụ phí gia công, lắp đặt hoặc dịch vụ cộng thêm.`,
    defaultUnit: 'PCS',
    unitOptions: [
      { value: 'PCS', label: 'Chiếc / Sản phẩm' },
      { value: 'SET', label: 'Bộ / Combo' },
      { value: 'BOX', label: 'Hộp / Thùng' },
      { value: 'M2', label: 'Mét vuông (m²)' },
    ],
    defaultPricingMode: 'DAILY_MARKET',
    pricingModes: [
      { value: 'DAILY_MARKET', label: 'Giá theo ngày / đợt bán' },
      { value: 'FLASH_MARKDOWN', label: 'Giá ưu đãi theo khung giờ' },
      { value: 'FIXED', label: 'Giá niêm yết cố định' },
    ],
    itemPlaceholder: `Nhập tên mặt hàng thuộc ${orgName}...`,
    schedCodePlaceholder: 'VD: PRICE-PROMO-01',
    schedNamePlaceholder: `Tên mặt hàng áp giá thời điểm (${orgName})`,
    formulaCodePlaceholder: 'VD: STD-CUSTOM-FEE',
    defaultExpression: '(Số lượng × Đơn giá theo thời điểm) + Phụ phí dịch vụ / lắp đặt − Chiết khấu',
    certLabel: 'Mã Serial / Ghi chú kỹ thuật',
    certPlaceholder: 'SN-2026-...',
    requireIdCard: false,
    icon: Calculator,
    defaultForm: { weight: 1, unitPrice: 500000, laborFee: 50000, stoneFee: 0, craftFee: 0, prepFee: 0, taxRate: 0.1 },
  };
}

function computeFormulaLocal(f) {
  const weight = Math.max(0, Number(f.weight) || 0);
  const unitPrice = Math.max(0, Number(f.unitPrice) || 0);
  const buyPrice = Math.max(0, Number(f.buyPrice) || 0);
  const purityPct = f.goldPurityPercent !== '' && f.goldPurityPercent !== null && f.goldPurityPercent !== undefined
    ? Math.max(0, Math.min(100, Number(f.goldPurityPercent) || 0))
    : null;
  const purityFactor = f.applyPurityFactor && purityPct ? purityPct / 100 : 1;

  if (f.lineType === 'BUYBACK') {
    const effBuy = Math.round(buyPrice * purityFactor);
    const gross = Math.round(weight * effBuy);
    const deduction = Math.min(Math.max(0, Number(f.discountAmount) || 0), gross);
    const net = Math.max(0, gross - deduction);
    const purityLabel = purityPct ? ` [Tuổi ${f.goldAgeLabel || `${purityPct}%`}]` : '';
    const parts = [`Thu mua ${weight} ${f.unitCode}${purityLabel} × BuyPrice ${formatVnd(effBuy)} = ${formatVnd(gross)}`];
    if (deduction > 0) parts.push(`Khấu trừ (-${formatVnd(deduction)})`);
    return {
      baseMaterial: gross,
      wastage: 0,
      totalFees: 0,
      subTotal: gross,
      effDiscount: deduction,
      taxable: net,
      taxAmount: 0,
      grandTotal: net,
      effectiveUnitPrice: effBuy,
      breakdownText: `${parts.join(' | ')} => ${formatVnd(net)}`,
    };
  }

  const effSell = Math.round(unitPrice * purityFactor);
  const wastagePct = Math.max(0, Math.min(30, Number(f.wastagePercent) || 0));
  const laborFee = Math.max(0, Number(f.laborFee) || 0);
  const stoneFee = Math.max(0, Number(f.stoneFee) || 0);
  const craftFee = Math.max(0, Number(f.craftFee) || 0);
  const prepFee = Math.max(0, Number(f.prepFee) || 0);
  const discountAmount = Math.max(0, Number(f.discountAmount) || 0);
  const taxRate = Math.max(0, Math.min(0.3, Number(f.taxRate) || 0));

  const baseMaterial = Math.round(weight * effSell);
  const wastage = Math.round(baseMaterial * (wastagePct / 100));
  const totalFees = Math.round(laborFee + stoneFee + craftFee + prepFee);
  const subTotal = baseMaterial + wastage + totalFees;
  const effDiscount = Math.min(Math.round(discountAmount), subTotal);
  const taxable = Math.max(0, subTotal - effDiscount);
  const taxAmount = Math.round(taxable * taxRate);
  const grandTotal = taxable + taxAmount;

  const purityLabel = purityPct ? ` [Tuổi ${f.goldAgeLabel || `${purityPct}%`}]` : '';
  const parts = [`${weight} ${f.unitCode}${purityLabel} × ${formatVnd(effSell)} = ${formatVnd(baseMaterial)}`];
  if (wastage > 0) parts.push(`Hao hụt ${wastagePct}% (+${formatVnd(wastage)})`);
  if (laborFee > 0) parts.push(`${f.formulaType === 'JEWELRY_GOLD_CRAFT' ? 'Công' : 'Phụ phí dịch vụ'} (+${formatVnd(laborFee)})`);
  if (stoneFee > 0) parts.push(`Hột/Đá (+${formatVnd(stoneFee)})`);
  if (craftFee > 0) parts.push(`Chế tác (+${formatVnd(craftFee)})`);
  if (prepFee > 0) parts.push(`Sơ chế/Cắt nhỏ (+${formatVnd(prepFee)})`);
  if (effDiscount > 0) parts.push(`Giảm (-${formatVnd(effDiscount)})`);
  if (taxAmount > 0) parts.push(`VAT ${(taxRate * 100).toFixed(0)}% (+${formatVnd(taxAmount)})`);

  return {
    baseMaterial,
    wastage,
    totalFees,
    subTotal,
    effDiscount,
    taxable,
    taxAmount,
    grandTotal,
    effectiveUnitPrice: effSell,
    breakdownText: `${parts.join(' | ')} => ${formatVnd(grandTotal)}`,
  };
}

function FormulaPosPage() {
  const { activeOrg, activeOrgId, adminUser } = useTenantAuth();
  const primaryInd = activeOrg?.primaryIndustryCode || 'IND-MOBILE';
  const profile = useMemo(
    () => getIndustryFormulaProfile(primaryInd, activeOrg?.organizationName || activeOrg?.organizationCode || 'Cửa hàng'),
    [primaryInd, activeOrg?.organizationName, activeOrg?.organizationCode]
  );
  const PageIcon = profile.icon;

  const [activeTab, setActiveTab] = useState('pos');
  const [schedules, setSchedules] = useState([]);
  const [formulas, setFormulas] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [catalogProducts, setCatalogProducts] = useState([]);
  const [scanCode, setScanCode] = useState('');
  const [includeHistory, setIncludeHistory] = useState(false);
  const [loading, setLoading] = useState(false);
  const [toast, setToast] = useState(null);

  const [calcForm, setCalcForm] = useState(() => ({
    formulaType: profile.formulaType,
    lineType: 'SALE', // SALE | BUYBACK
    productRef: '',
    variantRef: '',
    matchedCode: '',
    itemCode: '',
    itemName: '',
    unitCode: profile.defaultUnit,
    baseUnitCode: profile.defaultUnit,
    conversionFactor: 1,
    buyPrice: 0,
    goldPurityPercent: primaryInd === 'IND-JEWELRY' ? 99.99 : '',
    goldAgeLabel: primaryInd === 'IND-JEWELRY' ? '24K (9999)' : '',
    applyPurityFactor: false,
    wastagePercent: 0,
    discountAmount: 0,
    certOrBatch: '',
    ...profile.defaultForm,
  }));

  const [cart, setCart] = useState([]);
  const [customerName, setCustomerName] = useState('Khách lẻ tại quầy');
  const [customerPhone, setCustomerPhone] = useState('');
  const [customerIdCard, setCustomerIdCard] = useState('');
  const [paymentMethod, setPaymentMethod] = useState('CASH');
  const [tenderedAmount, setTenderedAmount] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [lastOrder, setLastOrder] = useState(null);

  const [newSched, setNewSched] = useState(() => ({
    itemCode: '',
    itemName: '',
    unitCode: profile.defaultUnit,
    buyPrice: '',
    sellPrice: '',
    pricingMode: profile.defaultPricingMode,
    effectiveFromLocal: new Date().toISOString().slice(0, 16),
    effectiveToLocal: '',
    note: '',
  }));

  const [newFormula, setNewFormula] = useState(() => ({
    formulaCode: '',
    formulaName: '',
    formulaType: profile.formulaType,
    expressionText: profile.defaultExpression,
    defaultUnitCode: profile.defaultUnit,
    defaultLaborFee: profile.defaultForm.laborFee,
    defaultStoneFee: profile.defaultForm.stoneFee,
    defaultCraftFee: profile.defaultForm.craftFee,
    defaultPrepFee: profile.defaultForm.prepFee,
    defaultWastagePct: 0,
    defaultTaxRate: profile.defaultForm.taxRate,
  }));

  const showToast = (type, text) => {
    setToast({ type, text });
    setTimeout(() => setToast(null), 5000);
  };

  const loadData = useCallback(async () => {
    setLoading(true);
    try {
      const [schedData, formData, whData, prodPaged] = await Promise.all([
        catalogService.getPriceSchedules({ industryCode: primaryInd, includeHistory }).catch(() => []),
        catalogService.getPricingFormulas({ industryCode: primaryInd, includeInactive: false }).catch(() => []),
        inventoryService.getWarehouses().catch(() => []),
        catalogService.getProductsPaged({ page: 1, pageSize: 100, industryCode: primaryInd }).catch(() => ({ items: [] })),
      ]);
      setSchedules(Array.isArray(schedData) ? schedData : []);
      setFormulas(Array.isArray(formData) ? formData : []);
      setWarehouses(Array.isArray(whData) ? whData : []);
      setCatalogProducts(Array.isArray(prodPaged?.items) ? prodPaged.items : []);
    } finally {
      setLoading(false);
    }
  }, [primaryInd, includeHistory]);

  const handleLookupCatalogItem = async () => {
    if (!scanCode.trim()) return;
    try {
      const hit = await catalogService.lookupByCode(scanCode.trim());
      if (!hit) return;
      const chosenVar = hit.variantId
        ? hit
        : (hit.variants && hit.variants.length > 0 ? { ...hit, ...hit.variants[0] } : hit);
      setCalcForm((prev) => ({
        ...prev,
        productRef: hit.productId,
        variantRef: chosenVar.variantId || '',
        matchedCode: hit.matchedCode || scanCode.trim().toUpperCase(),
        itemCode: chosenVar.skuCode || hit.productCode,
        itemName: chosenVar.variantName || hit.productName,
        unitCode: hit.baseUnitCode || prev.unitCode,
        baseUnitCode: hit.baseUnitCode || prev.unitCode,
        unitPrice: Number(chosenVar.scheduleSellPrice ?? chosenVar.currentPrice ?? prev.unitPrice),
        buyPrice: Number(chosenVar.scheduleBuyPrice ?? chosenVar.buyPrice ?? prev.buyPrice),
        goldPurityPercent: chosenVar.scheduleGoldPurityPercent ?? prev.goldPurityPercent,
      }));
      showToast('success', `Đã gắn định danh SP thật (${hit.productCode}) từ ${hit.matchedScope === 'BRANCH' ? 'mã chi nhánh' : 'mã chung'}.`);
    } catch (err) {
      showToast('error', err?.message || 'Không tra cứu được mã sản phẩm.');
    }
  };

  useEffect(() => {
    loadData();
  }, [loadData, activeOrgId]);

  const liveCalc = useMemo(() => computeFormulaLocal(calcForm), [calcForm]);

  const applyScheduleToCalculator = (sched) => {
    const matchedFormula = formulas[0];
    setCalcForm((prev) => ({
      ...prev,
      formulaType: profile.formulaType,
      itemCode: prev.itemCode || sched.itemCode,
      itemName: prev.productRef ? prev.itemName : sched.itemName,
      unitCode: sched.unitCode || profile.defaultUnit,
      unitPrice: Number(sched.sellPrice || 0),
      buyPrice: Number(sched.buyPrice || 0),
      goldPurityPercent: sched.goldPurityPercent ?? prev.goldPurityPercent,
      weight: profile.defaultForm.weight,
      laborFee: matchedFormula ? Number(matchedFormula.defaultLaborFee || 0) : profile.defaultForm.laborFee,
      stoneFee: matchedFormula ? Number(matchedFormula.defaultStoneFee || 0) : profile.defaultForm.stoneFee,
      craftFee: matchedFormula ? Number(matchedFormula.defaultCraftFee || 0) : profile.defaultForm.craftFee,
      prepFee: matchedFormula ? Number(matchedFormula.defaultPrepFee || 0) : profile.defaultForm.prepFee,
      taxRate: matchedFormula ? Number(matchedFormula.defaultTaxRate || 0) : profile.defaultForm.taxRate,
    }));
  };

  const applyFormulaTemplate = (tpl) => {
    setCalcForm((prev) => ({
      ...prev,
      formulaType: tpl.formulaType || profile.formulaType,
      unitCode: tpl.defaultUnitCode || prev.unitCode,
      laborFee: Number(tpl.defaultLaborFee || 0),
      stoneFee: Number(tpl.defaultStoneFee || 0),
      craftFee: Number(tpl.defaultCraftFee || 0),
      prepFee: Number(tpl.defaultPrepFee || 0),
      wastagePercent: Number(tpl.defaultWastagePct || 0),
      taxRate: Number(tpl.defaultTaxRate || 0),
    }));
  };

  const handleAddCalculatedLine = async () => {
    if (!calcForm.productRef || !calcForm.variantRef) {
      showToast('error', 'Vui lòng quét mã hoặc chọn đúng Sản phẩm/Biến thể danh mục (ProductRef & VariantRef) trước khi thêm vào phiếu.');
      return;
    }
    if (!calcForm.itemName.trim()) {
      showToast('error', 'Vui lòng chọn mặt hàng từ bảng giá hoặc nhập tên sản phẩm.');
      return;
    }
    if (Number(calcForm.weight) <= 0) {
      showToast('error', 'Trọng lượng / số lượng phải lớn hơn 0.');
      return;
    }

    let verified = liveCalc;
    try {
      if (calcForm.lineType === 'BUYBACK') {
        const serverBuyback = await catalogService.calculateBuybackPrice({
          itemName: calcForm.itemName.trim(),
          unitCode: calcForm.unitCode,
          weight: Number(calcForm.weight),
          buyPrice: Number(calcForm.buyPrice),
          goldPurityPercent: calcForm.goldPurityPercent !== '' ? Number(calcForm.goldPurityPercent) : null,
          goldAgeLabel: calcForm.goldAgeLabel || null,
          applyPurityFactor: Boolean(calcForm.applyPurityFactor),
          deductionAmount: Number(calcForm.discountAmount) || 0,
        });
        if (serverBuyback) {
          verified = {
            ...liveCalc,
            taxable: Number(serverBuyback.netBuybackAmount),
            taxAmount: 0,
            grandTotal: Number(serverBuyback.netBuybackAmount),
            effectiveUnitPrice: Number(serverBuyback.effectiveBuyPrice),
            breakdownText: serverBuyback.breakdownText,
          };
        }
      } else {
        const serverCalc = await catalogService.calculateFormulaPrice({
          formulaType: profile.formulaType,
          itemName: calcForm.itemName.trim(),
          unitCode: calcForm.unitCode,
          baseUnitCode: calcForm.baseUnitCode || calcForm.unitCode,
          conversionFactor: Number(calcForm.conversionFactor) || 1,
          weight: Number(calcForm.weight),
          unitPrice: Number(calcForm.unitPrice),
          goldPurityPercent: calcForm.goldPurityPercent !== '' ? Number(calcForm.goldPurityPercent) : null,
          goldAgeLabel: calcForm.goldAgeLabel || null,
          applyPurityFactor: Boolean(calcForm.applyPurityFactor),
          wastagePercent: Number(calcForm.wastagePercent) || 0,
          laborFee: Number(calcForm.laborFee) || 0,
          stoneFee: Number(calcForm.stoneFee) || 0,
          craftFee: Number(calcForm.craftFee) || 0,
          prepFee: Number(calcForm.prepFee) || 0,
          discountAmount: Number(calcForm.discountAmount) || 0,
          taxRate: Number(calcForm.taxRate) || 0,
        });
        if (serverCalc) {
          verified = {
            ...liveCalc,
            taxable: Number(serverCalc.taxableAmount),
            taxAmount: Number(serverCalc.taxAmount),
            grandTotal: Number(serverCalc.grandTotal),
            effectiveUnitPrice: Number(serverCalc.effectiveUnitPrice),
            breakdownText: serverCalc.breakdownText,
          };
        }
      }
    } catch {
      // Fallback sang liveCalc đồng nhất công thức
    }

    setCart((prev) => [
      ...prev,
      {
        lineKey: `${Date.now()}-${Math.random().toString(36).slice(2, 6)}`,
        ...calcForm,
        itemCode: calcForm.itemCode || calcForm.matchedCode,
        taxableAmount: verified.taxable,
        taxAmount: verified.taxAmount,
        grandTotal: verified.grandTotal,
        effectiveUnitPrice: verified.effectiveUnitPrice,
        breakdownText: verified.breakdownText,
      },
    ]);
    showToast(
      'success',
      `Đã thêm [${calcForm.lineType === 'BUYBACK' ? 'THU MUA' : 'BÁN'}] "${calcForm.itemName}" (${formatVnd(verified.grandTotal)}) vào phiếu.`
    );
  };

  const cartSummary = useMemo(() => {
    const saleLines = cart.filter((i) => i.lineType !== 'BUYBACK');
    const buybackLines = cart.filter((i) => i.lineType === 'BUYBACK');
    const subTotal = saleLines.reduce((s, i) => s + i.taxableAmount, 0);
    const totalTax = saleLines.reduce((s, i) => s + i.taxAmount, 0);
    const grandTotal = saleLines.reduce((s, i) => s + i.grandTotal, 0);
    const buybackTotal = buybackLines.reduce((s, i) => s + i.grandTotal, 0);
    const netSettlement = grandTotal - buybackTotal;
    const transactionType = saleLines.length > 0 && buybackLines.length > 0
      ? 'TRADE_IN'
      : (buybackLines.length > 0 ? 'BUYBACK' : 'SALE');
    return { subTotal, totalTax, grandTotal, buybackTotal, netSettlement, transactionType };
  }, [cart]);

  const handleCheckoutFormulaOrder = async () => {
    if (cart.length === 0) return;
    if (profile.requireIdCard && !customerIdCard.trim()) {
      showToast('error', 'Ngành Vàng bạc / Đá quý bắt buộc nhập Số CCCD của khách mua để in phiếu đảm bảo.');
      return;
    }

    setSubmitting(true);
    try {
      const whCode = warehouses[0]?.warehouseCode || warehouses[0]?.WarehouseCode || activeOrg?.organizationCode || 'WH-MAIN';
      const formulaNotes = cart.map((i, idx) => `#${idx + 1} [${i.lineType || 'SALE'}] ${i.itemName}: ${i.breakdownText}${i.certOrBatch ? ` [Mã: ${i.certOrBatch}]` : ''}`);

      const orderRes = await orderService.createOrder({
        organizationId: activeOrgId,
        channel: 'POS_FORMULA',
        transactionType: cartSummary.transactionType,
        warehouseRef: whCode,
        customerName: customerName.trim() || 'Khách lẻ tại quầy',
        customerPhone: customerPhone.trim() || null,
        orderDiscountAmount: 0,
        shippingFee: 0,
        notes: [
          `POS Công thức / ${cartSummary.transactionType} (${paymentMethod})`,
          customerIdCard.trim() ? `CCCD=${customerIdCard.trim()}` : null,
          ...formulaNotes,
        ].filter(Boolean).join(' | '),
        createdBy: adminUser?.username || 'formula-pos',
        lines: cart.map((item) => {
          const qtyVal = Number(item.weight);
          const convFactor = Number(item.conversionFactor) || 1;
          const isBuyback = item.lineType === 'BUYBACK';
          const perUnitAmount = qtyVal > 0 ? Math.round((item.taxableAmount / qtyVal) * 100) / 100 : item.taxableAmount;
          return {
            warehouseRef: whCode,
            lineType: isBuyback ? 'BUYBACK' : 'SALE',
            productRef: item.productRef,
            variantRef: item.variantRef,
            skuCode: item.itemCode,
            matchedCodeSnapshot: item.matchedCode || item.itemCode,
            productNameSnapshot: `${item.itemName} (${qtyVal} ${item.unitCode})`,
            unitCodeSnapshot: item.unitCode,
            baseUnitCodeSnapshot: item.baseUnitCode || item.unitCode,
            conversionFactorSnapshot: convFactor,
            baseQtySnapshot: qtyVal * convFactor,
            pricingModeSnapshot: isBuyback ? 'JEWELRY_BUYBACK' : (item.formulaType || profile.formulaType),
            pricingParametersJson: JSON.stringify({
              lineType: isBuyback ? 'BUYBACK' : 'SALE',
              formulaType: item.formulaType,
              weight: qtyVal,
              unitCode: item.unitCode,
              sellUnitPrice: Number(item.unitPrice) || 0,
              buyPrice: Number(item.buyPrice) || 0,
              effectiveUnitPrice: Number(item.effectiveUnitPrice) || 0,
              goldPurityPercent: item.goldPurityPercent !== '' ? Number(item.goldPurityPercent) : null,
              goldAgeLabel: item.goldAgeLabel || null,
              applyPurityFactor: Boolean(item.applyPurityFactor),
              laborFee: Number(item.laborFee) || 0,
              stoneFee: Number(item.stoneFee) || 0,
              craftFee: Number(item.craftFee) || 0,
              prepFee: Number(item.prepFee) || 0,
              wastagePercent: Number(item.wastagePercent) || 0,
              discountAmount: Number(item.discountAmount) || 0,
              certOrBatch: item.certOrBatch || null,
              breakdownText: item.breakdownText,
            }),
            qty: qtyVal,
            originalUnitPrice: perUnitAmount,
            unitPrice: perUnitAmount,
            unitCostSnapshot: isBuyback ? perUnitAmount : undefined,
            lineDiscount: 0,
            taxRate: isBuyback ? 0 : (Number(item.taxRate) || 0) * 100,
          };
        }),
      });

      const created = orderRes?.data;
      const netSettle = Number(created?.netSettlementAmount ?? cartSummary.netSettlement);

      if (netSettle > 0) {
        await orderService.recordPayment({
          orderId: created.orderId,
          paymentMethod,
          providerName: paymentMethod === 'CASH' ? 'POS_CASH' : paymentMethod,
          expectedAmount: netSettle,
          actualReceivedAmount: netSettle,
          tenderedAmount: paymentMethod === 'CASH' ? Math.max(netSettle, Number(tenderedAmount) || netSettle) : null,
          gatewayFee: 0,
          createdBy: adminUser?.username || 'formula-pos',
        });
      }

      setLastOrder({
        orderNo: created?.orderNo || created?.orderId,
        transactionType: cartSummary.transactionType,
        customerName: customerName.trim() || 'Khách lẻ tại quầy',
        lines: [...cart],
        grandTotal: Number(created?.grandTotal ?? cartSummary.grandTotal),
        buybackTotal: Number(created?.buybackTotal ?? cartSummary.buybackTotal),
        netSettlementAmount: netSettle,
        createdAt: new Date().toLocaleString('vi-VN'),
      });
      setCart([]);
      setTenderedAmount('');
      showToast('success', `Đã chốt phiếu ${created?.orderNo || ''} (${cartSummary.transactionType} · Chênh lệch: ${formatVnd(netSettle)})!`);
    } catch (err) {
      showToast('error', err?.message || 'Lỗi tạo đơn hàng công thức.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleSaveSchedule = async (e) => {
    e.preventDefault();
    try {
      await catalogService.upsertPriceSchedule({
        industryCode: primaryInd,
        itemCode: newSched.itemCode.trim().toUpperCase(),
        itemName: newSched.itemName.trim(),
        unitCode: newSched.unitCode,
        buyPrice: Number(newSched.buyPrice) || 0,
        sellPrice: Number(newSched.sellPrice) || 0,
        pricingMode: newSched.pricingMode,
        effectiveFromUtc: newSched.effectiveFromLocal ? new Date(newSched.effectiveFromLocal).toISOString() : undefined,
        effectiveToUtc: newSched.effectiveToLocal ? new Date(newSched.effectiveToLocal).toISOString() : null,
        note: newSched.note.trim() || null,
      });
      showToast('success', `Đã ban hành mức giá theo thời điểm cho "${newSched.itemName}".`);
      setNewSched((p) => ({ ...p, itemCode: '', itemName: '', buyPrice: '', sellPrice: '', note: '' }));
      await loadData();
    } catch (err) {
      showToast('error', err?.message || 'Không thể lưu bảng giá.');
    }
  };

  const handleSaveFormula = async (e) => {
    e.preventDefault();
    try {
      await catalogService.upsertPricingFormula({
        industryCode: primaryInd,
        formulaCode: newFormula.formulaCode.trim().toUpperCase(),
        formulaName: newFormula.formulaName.trim(),
        formulaType: profile.formulaType,
        expressionText: newFormula.expressionText.trim(),
        defaultUnitCode: newFormula.defaultUnitCode,
        defaultLaborFee: Number(newFormula.defaultLaborFee) || 0,
        defaultStoneFee: Number(newFormula.defaultStoneFee) || 0,
        defaultCraftFee: Number(newFormula.defaultCraftFee) || 0,
        defaultPrepFee: Number(newFormula.defaultPrepFee) || 0,
        defaultWastagePct: Number(newFormula.defaultWastagePct) || 0,
        defaultTaxRate: Number(newFormula.defaultTaxRate) || 0,
        isActive: true,
      });
      showToast('success', `Đã lưu mẫu công thức "${newFormula.formulaName}".`);
      setNewFormula((p) => ({ ...p, formulaCode: '', formulaName: '' }));
      await loadData();
    } catch (err) {
      showToast('error', err?.message || 'Không thể lưu công thức.');
    }
  };

  return (
    <div className="page-container">
      <div className="page-header">
        <div>
          <h1 className="page-title" style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <PageIcon size={24} /> {profile.pageTitle}
          </h1>
          <p className="page-subtitle">{profile.pageSubtitle}</p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadData} disabled={loading}>
          <RefreshCw size={15} /> Cập nhật bảng giá
        </button>
      </div>

      {toast && (
        <div
          className="card"
          style={{
            marginBottom: 14,
            padding: '10px 14px',
            borderLeft: `4px solid ${toast.type === 'error' ? '#dc2626' : '#059669'}`,
            background: toast.type === 'error' ? '#fef2f2' : '#ecfdf5',
            color: toast.type === 'error' ? '#991b1b' : '#065f46',
            display: 'flex',
            alignItems: 'center',
            gap: 8,
          }}
        >
          <CheckCircle size={16} />
          <span>{toast.text}</span>
        </div>
      )}

      <div style={{ display: 'flex', gap: 8, marginBottom: 16, flexWrap: 'wrap' }}>
        <button type="button" className={activeTab === 'pos' ? 'btn-primary' : 'btn-secondary'} onClick={() => setActiveTab('pos')}>
          <Calculator size={15} /> 1. Quầy Tính Giá & Bán Hàng
        </button>
        <button type="button" className={activeTab === 'schedules' ? 'btn-primary' : 'btn-secondary'} onClick={() => setActiveTab('schedules')}>
          <CalendarClock size={15} /> 2. Bảng Quy Định Giá Theo Thời Điểm ({schedules.length})
        </button>
        <button type="button" className={activeTab === 'formulas' ? 'btn-primary' : 'btn-secondary'} onClick={() => setActiveTab('formulas')}>
          <Sliders size={15} /> 3. Mẫu Công Thức Ngành ({formulas.length})
        </button>
      </div>

      {activeTab === 'pos' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.45fr) minmax(320px, 1fr)', gap: 16, alignItems: 'start' }}>
          <div style={{ display: 'flex', flexDirection: 'column', gap: 14 }}>
            {formulas.length > 0 && (
              <div className="card" style={{ padding: 12, display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'center' }}>
                <span className="text-muted" style={{ fontSize: 12.5, fontWeight: 600 }}>Áp nhanh công thức chuẩn của {activeOrg?.organizationCode}:</span>
                {formulas.map((f) => (
                  <button
                    key={f.formulaId}
                    type="button"
                    className="btn-secondary"
                    style={{ padding: '4px 10px', fontSize: 12 }}
                    onClick={() => applyFormulaTemplate(f)}
                  >
                    {f.formulaName}
                  </button>
                ))}
              </div>
            )}

            <div className="card" style={{ padding: 14 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
                <strong style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
                  <Clock size={15} /> Bảng giá đang hiệu lực của {activeOrg?.organizationName} (chạm để áp đơn giá)
                </strong>
                <span className="badge badge-success">{primaryInd}</span>
              </div>
              {schedules.length === 0 ? (
                <p className="text-muted" style={{ fontSize: 13 }}>
                  Chưa có bảng giá theo thời điểm cho cửa hàng này. Bạn có thể thêm ở Tab 2 hoặc nhập trực tiếp đơn giá bên dưới.
                </p>
              ) : (
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(215px, 1fr))', gap: 8 }}>
                  {schedules.filter((s) => s.isCurrentlyEffective !== false).map((s) => (
                    <button
                      key={s.priceScheduleId}
                      type="button"
                      onClick={() => applyScheduleToCalculator(s)}
                      style={{
                        textAlign: 'left',
                        padding: 10,
                        borderRadius: 8,
                        border: calcForm.itemCode === s.itemCode ? '2px solid var(--primary)' : '1px solid var(--border-highlight)',
                        background: calcForm.itemCode === s.itemCode ? 'var(--primary-soft)' : 'var(--bg-surface)',
                        color: 'var(--text-main)',
                        cursor: 'pointer',
                      }}
                    >
                      <div style={{ display: 'flex', justifyContent: 'space-between', gap: 4 }}>
                        <code style={{ fontSize: 11 }}>{s.itemCode}</code>
                        <span className={`badge ${s.pricingMode === 'FLASH_MARKDOWN' ? 'badge-warning' : 'badge-info'}`} style={{ fontSize: 10 }}>
                          {s.pricingMode === 'SPOT_MARKET' ? 'Giá phiên' : s.pricingMode === 'FLASH_MARKDOWN' ? 'Xả cuối ngày' : 'Giá ngày'}
                        </span>
                      </div>
                      <div style={{ fontWeight: 700, fontSize: 13, marginTop: 4, color: 'var(--text-main)' }}>{s.itemName}</div>
                      <div style={{ fontSize: 14, fontWeight: 700, color: 'var(--primary)', marginTop: 4 }}>
                        {formatVnd(s.sellPrice)} <span style={{ fontSize: 11, fontWeight: 500, color: 'var(--text-muted)' }}>/ {s.unitCode}</span>
                      </div>
                      {Number(s.buyPrice) > 0 && (
                        <div style={{ fontSize: 11, color: 'var(--text-muted)' }}>Mua vào: {formatVnd(s.buyPrice)}</div>
                      )}
                    </button>
                  ))}
                </div>
              )}
            </div>

            <div className="card" style={{ padding: 16 }}>
              <h3 style={{ marginTop: 0, marginBottom: 12, fontSize: 15 }}>Thông số tính giá theo công thức ({primaryInd})</h3>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(175px, 1fr))', gap: 10 }}>
                <div style={{ gridColumn: 'span 2', display: 'flex', gap: 6, alignItems: 'flex-end' }}>
                  <div style={{ flex: 1 }}>
                    <label className="form-label">Quét mã bán hàng / SKU (gắn ProductRef & VariantRef thật) *</label>
                    <input
                      type="text"
                      className="form-input"
                      style={{ width: '100%' }}
                      placeholder="VD: NT1C, SKU, Barcode..."
                      value={scanCode}
                      onChange={(e) => setScanCode(e.target.value)}
                      onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); handleLookupCatalogItem(); } }}
                    />
                  </div>
                  <button type="button" className="btn-secondary" onClick={handleLookupCatalogItem}>Tra mã</button>
                </div>
                <div>
                  <label className="form-label">Chọn nhanh sản phẩm danh mục *</label>
                  <select
                    className="form-input"
                    style={{ width: '100%' }}
                    value={calcForm.productRef}
                    onChange={(e) => {
                      const p = catalogProducts.find((x) => (x.productId || x.ProductId) === e.target.value);
                      if (!p) return;
                      setCalcForm((prev) => ({
                        ...prev,
                        productRef: p.productId || p.ProductId,
                        variantRef: p.defaultVariantId || p.DefaultVariantId || '',
                        matchedCode: p.sku || p.SKU || p.productCode || p.ProductCode,
                        itemCode: p.sku || p.SKU || p.productCode || p.ProductCode,
                        itemName: p.productName || p.ProductName,
                        unitCode: p.baseUnitCode || p.BaseUnitCode || prev.unitCode,
                        baseUnitCode: p.baseUnitCode || p.BaseUnitCode || prev.unitCode,
                        unitPrice: Number(p.minPrice ?? p.MinPrice ?? prev.unitPrice),
                        buyPrice: Number(p.buyPrice ?? p.BuyPrice ?? prev.buyPrice),
                      }));
                    }}
                  >
                    <option value="">-- Chọn mặt hàng --</option>
                    {catalogProducts.map((p) => (
                      <option key={p.productId || p.ProductId} value={p.productId || p.ProductId}>
                        {p.productCode || p.ProductCode} — {p.productName || p.ProductName}
                      </option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="form-label">Loại dòng giao dịch</label>
                  <select
                    className="form-input"
                    style={{ width: '100%' }}
                    value={calcForm.lineType}
                    onChange={(e) => setCalcForm({ ...calcForm, lineType: e.target.value })}
                  >
                    <option value="SALE">Bán ra (SellPrice)</option>
                    <option value="BUYBACK">Thu mua / Đổi vào (BuyPrice)</option>
                  </select>
                </div>
                <div style={{ gridColumn: 'span 2' }}>
                  <label className="form-label">Tên mặt hàng *</label>
                  <input
                    type="text"
                    className="form-input"
                    style={{ width: '100%' }}
                    placeholder={profile.itemPlaceholder}
                    value={calcForm.itemName}
                    onChange={(e) => setCalcForm({ ...calcForm, itemName: e.target.value })}
                  />
                </div>
                <div>
                  <label className="form-label">Đơn vị tính</label>
                  <select className="form-input" style={{ width: '100%' }} value={calcForm.unitCode} onChange={(e) => setCalcForm({ ...calcForm, unitCode: e.target.value })}>
                    {profile.unitOptions.map((u) => <option key={u.value} value={u.value}>{u.label}</option>)}
                    <option value="M">Mét (m)</option>
                  </select>
                </div>
                <div>
                  <label className="form-label">Trọng lượng / SL thực tế *</label>
                  <input type="number" step="0.01" min="0.01" className="form-input" style={{ width: '100%', fontWeight: 700 }} value={calcForm.weight} onChange={(e) => setCalcForm({ ...calcForm, weight: e.target.value })} />
                </div>
                {calcForm.lineType === 'BUYBACK' ? (
                  <div>
                    <label className="form-label">Đơn giá thu mua BuyPrice (₫/{calcForm.unitCode}) *</label>
                    <input type="number" min="0" className="form-input" style={{ width: '100%', fontWeight: 700 }} value={calcForm.buyPrice} onChange={(e) => setCalcForm({ ...calcForm, buyPrice: e.target.value })} />
                  </div>
                ) : (
                  <div>
                    <label className="form-label">Đơn giá bán thời điểm (₫/{calcForm.unitCode}) *</label>
                    <input type="number" min="0" className="form-input" style={{ width: '100%', fontWeight: 700 }} value={calcForm.unitPrice} onChange={(e) => setCalcForm({ ...calcForm, unitPrice: e.target.value })} />
                  </div>
                )}
                {profile.formulaType === 'JEWELRY_GOLD_CRAFT' && (
                  <div>
                    <label className="form-label">Tuổi vàng (%)</label>
                    <input type="number" step="0.01" min="1" max="100" className="form-input" style={{ width: '100%' }} value={calcForm.goldPurityPercent} onChange={(e) => setCalcForm({ ...calcForm, goldPurityPercent: e.target.value })} />
                  </div>
                )}
                <div>
                  <label className="form-label">Hao hụt (%)</label>
                  <input type="number" step="0.1" min="0" max="30" className="form-input" style={{ width: '100%' }} value={calcForm.wastagePercent} onChange={(e) => setCalcForm({ ...calcForm, wastagePercent: e.target.value })} />
                </div>

                {profile.formulaType === 'JEWELRY_GOLD_CRAFT' && (
                  <>
                    <div>
                      <label className="form-label">Tiền công (₫)</label>
                      <input type="number" min="0" className="form-input" style={{ width: '100%' }} value={calcForm.laborFee} onChange={(e) => setCalcForm({ ...calcForm, laborFee: e.target.value })} />
                    </div>
                    <div>
                      <label className="form-label">Tiền hột / Đá quý (₫)</label>
                      <input type="number" min="0" className="form-input" style={{ width: '100%' }} value={calcForm.stoneFee} onChange={(e) => setCalcForm({ ...calcForm, stoneFee: e.target.value })} />
                    </div>
                    <div>
                      <label className="form-label">Tiền chế tác / Kiểm định (₫)</label>
                      <input type="number" min="0" className="form-input" style={{ width: '100%' }} value={calcForm.craftFee} onChange={(e) => setCalcForm({ ...calcForm, craftFee: e.target.value })} />
                    </div>
                  </>
                )}

                {profile.formulaType === 'FRESH_WEIGHT_PREP' && (
                  <div style={{ gridColumn: 'span 2' }}>
                    <label className="form-label">Phí sơ chế / Cắt nhỏ / Đóng khay (₫)</label>
                    <input type="number" min="0" className="form-input" style={{ width: '100%', marginBottom: 6 }} value={calcForm.prepFee} onChange={(e) => setCalcForm({ ...calcForm, prepFee: e.target.value })} />
                    <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
                      {PREP_PRESETS.map((pr) => (
                        <button key={pr.label} type="button" className="btn-secondary" style={{ padding: '2px 8px', fontSize: 11 }} onClick={() => setCalcForm({ ...calcForm, prepFee: pr.fee })}>
                          {pr.label}
                        </button>
                      ))}
                    </div>
                  </div>
                )}

                {profile.formulaType === 'CUSTOM_WEIGHT_FEE' && (
                  <div>
                    <label className="form-label">Phụ phí dịch vụ / Lắp đặt (₫)</label>
                    <input type="number" min="0" className="form-input" style={{ width: '100%' }} value={calcForm.laborFee} onChange={(e) => setCalcForm({ ...calcForm, laborFee: e.target.value })} />
                  </div>
                )}

                <div>
                  <label className="form-label">Chiết khấu dòng (₫)</label>
                  <input type="number" min="0" className="form-input" style={{ width: '100%' }} value={calcForm.discountAmount} onChange={(e) => setCalcForm({ ...calcForm, discountAmount: e.target.value })} />
                </div>
                <div>
                  <label className="form-label">Thuế VAT</label>
                  <select className="form-input" style={{ width: '100%' }} value={calcForm.taxRate} onChange={(e) => setCalcForm({ ...calcForm, taxRate: Number(e.target.value) })}>
                    <option value={0}>0% (Miễn thuế)</option>
                    <option value={0.05}>5%</option>
                    <option value={0.08}>8%</option>
                    <option value={0.1}>10%</option>
                  </select>
                </div>
                <div>
                  <label className="form-label">{profile.certLabel}</label>
                  <input type="text" className="form-input" style={{ width: '100%' }} placeholder={profile.certPlaceholder} value={calcForm.certOrBatch} onChange={(e) => setCalcForm({ ...calcForm, certOrBatch: e.target.value })} />
                </div>
              </div>

              <div style={{ marginTop: 14, padding: 12, borderRadius: 8, background: '#0f172a', color: '#e2e8f0' }}>
                <div style={{ fontSize: 11.5, color: '#93c5fd', fontWeight: 600, marginBottom: 4 }}>DIỄN GIẢI CÔNG THỨC TÍNH GIÁ TRỰC TIẾP</div>
                <div style={{ fontFamily: 'var(--font-mono)', fontSize: 12.5, lineHeight: 1.5 }}>{liveCalc.breakdownText}</div>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginTop: 10 }}>
                  <div>
                    <span style={{ fontSize: 12, color: '#94a3b8' }}>Thành tiền dòng này: </span>
                    <strong style={{ fontSize: 20, color: '#34d399' }}>{formatVnd(liveCalc.grandTotal)}</strong>
                  </div>
                  <button type="button" className="btn-primary" onClick={handleAddCalculatedLine}>
                    <Plus size={16} /> Thêm vào phiếu bán
                  </button>
                </div>
              </div>
            </div>
          </div>

          <div className="card" style={{ padding: 16 }}>
            <h3 style={{ marginTop: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
              <ShoppingCart size={18} /> Phiếu bán hàng ({cart.length})
            </h3>
            {cart.length === 0 ? (
              <p className="text-muted" style={{ fontSize: 13 }}>Chưa có mặt hàng nào trong phiếu bán của {activeOrg?.organizationCode}.</p>
            ) : (
              <div style={{ display: 'flex', flexDirection: 'column', gap: 8, marginBottom: 14 }}>
                {cart.map((item) => (
                  <div key={item.lineKey} style={{ padding: 10, borderRadius: 8, border: '1px solid #e2e8f0', background: '#f8fafc' }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', gap: 6 }}>
                      <strong style={{ fontSize: 13 }}>
                        <span className={`badge ${item.lineType === 'BUYBACK' ? 'badge-warning' : 'badge-info'}`} style={{ marginRight: 6, fontSize: 10 }}>
                          {item.lineType === 'BUYBACK' ? 'THU MUA' : 'BÁN'}
                        </span>
                        {item.itemName}
                      </strong>
                      <button type="button" className="btn-secondary" style={{ padding: '2px 6px', color: '#dc2626' }} onClick={() => setCart((p) => p.filter((x) => x.lineKey !== item.lineKey))}>
                        <Trash2 size={13} />
                      </button>
                    </div>
                    <div style={{ fontSize: 11.5, color: '#475569', marginTop: 4 }}>{item.breakdownText}</div>
                    <div style={{ textAlign: 'right', fontWeight: 700, color: item.lineType === 'BUYBACK' ? '#b45309' : '#1d4ed8', marginTop: 4 }}>
                      {item.lineType === 'BUYBACK' ? `- ${formatVnd(item.grandTotal)}` : formatVnd(item.grandTotal)}
                    </div>
                  </div>
                ))}
              </div>
            )}

            <div style={{ borderTop: '1px solid #e2e8f0', paddingTop: 12, display: 'flex', flexDirection: 'column', gap: 8 }}>
              <input type="text" className="form-input" placeholder="Tên khách hàng" value={customerName} onChange={(e) => setCustomerName(e.target.value)} />
              <div style={{ display: 'grid', gridTemplateColumns: profile.requireIdCard ? '1fr 1fr' : '1fr', gap: 8 }}>
                <input type="text" className="form-input" placeholder="Số điện thoại" value={customerPhone} onChange={(e) => setCustomerPhone(e.target.value)} />
                {profile.requireIdCard && (
                  <input type="text" className="form-input" placeholder="Số CCCD người mua *" value={customerIdCard} onChange={(e) => setCustomerIdCard(e.target.value)} />
                )}
              </div>
              <div style={{ display: 'flex', gap: 6 }}>
                {[
                  { id: 'CASH', label: 'Tiền mặt', icon: Banknote },
                  { id: 'BANK_TRANSFER', label: 'Chuyển khoản', icon: CreditCard },
                  { id: 'CARD', label: 'Thẻ POS', icon: CreditCard },
                ].map((pm) => {
                  const Icon = pm.icon;
                  return (
                    <button key={pm.id} type="button" className={paymentMethod === pm.id ? 'btn-primary' : 'btn-secondary'} style={{ flex: 1, fontSize: 12 }} onClick={() => setPaymentMethod(pm.id)}>
                      <Icon size={13} /> {pm.label}
                    </button>
                  );
                })}
              </div>
              {paymentMethod === 'CASH' && (
                <input type="number" className="form-input" placeholder="Tiền khách đưa (₫)" value={tenderedAmount} onChange={(e) => setTenderedAmount(e.target.value)} />
              )}

              <div style={{ padding: 10, borderRadius: 8, background: '#f1f5f9', fontSize: 13 }}>
                <div style={{ display: 'flex', justifyContent: 'space-between' }}><span>Tạm tính bán ra trước thuế:</span><strong>{formatVnd(cartSummary.subTotal)}</strong></div>
                <div style={{ display: 'flex', justifyContent: 'space-between' }}><span>Thuế VAT:</span><strong>{formatVnd(cartSummary.totalTax)}</strong></div>
                {cartSummary.buybackTotal > 0 && (
                  <div style={{ display: 'flex', justifyContent: 'space-between', color: '#b45309' }}>
                    <span>Thu mua / Thu đổi (BuyPrice):</span><strong>- {formatVnd(cartSummary.buybackTotal)}</strong>
                  </div>
                )}
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: 16, marginTop: 4, color: cartSummary.netSettlement < 0 ? '#b45309' : '#059669' }}>
                  <strong>{cartSummary.netSettlement < 0 ? 'CỬA HÀNG CHI TRẢ KHÁCH:' : 'TỔNG THANH TOÁN:'}</strong>
                  <strong>{formatVnd(Math.abs(cartSummary.netSettlement))}</strong>
                </div>
                {paymentMethod === 'CASH' && cartSummary.netSettlement > 0 && Number(tenderedAmount) > cartSummary.netSettlement && (
                  <div style={{ display: 'flex', justifyContent: 'space-between', color: '#b45309', marginTop: 4 }}>
                    <span>Tiền thối lại khách:</span><strong>{formatVnd(Number(tenderedAmount) - cartSummary.netSettlement)}</strong>
                  </div>
                )}
              </div>

              <button type="button" className="btn-primary" style={{ width: '100%', padding: '10px 14px', fontSize: 14 }} disabled={cart.length === 0 || submitting} onClick={handleCheckoutFormulaOrder}>
                {submitting
                  ? 'Đang chốt chứng từ...'
                  : cartSummary.netSettlement < 0
                    ? `Chốt phiếu ${cartSummary.transactionType} & Chi ${formatVnd(Math.abs(cartSummary.netSettlement))}`
                    : `Chốt phiếu ${cartSummary.transactionType} & Thu ${formatVnd(cartSummary.netSettlement)}`}
              </button>
            </div>

            {lastOrder && (
              <div style={{ marginTop: 14, padding: 12, borderRadius: 8, border: '1px dashed #059669', background: '#ecfdf5' }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <strong style={{ color: '#065f46' }}>Đơn gần nhất: {lastOrder.orderNo}</strong>
                  <button type="button" className="btn-secondary" style={{ padding: '4px 8px', fontSize: 12 }} onClick={() => window.print()}>
                    <Printer size={13} /> In phiếu
                  </button>
                </div>
                <div style={{ fontSize: 12, marginTop: 4 }}>
                  KH: {lastOrder.customerName} · {lastOrder.createdAt} · Tổng: <strong>{formatVnd(lastOrder.grandTotal)}</strong>
                </div>
              </div>
            )}
          </div>
        </div>
      )}

      {activeTab === 'schedules' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.5fr) minmax(300px, 1fr)', gap: 16, alignItems: 'start' }}>
          <div className="card" style={{ padding: 14, overflowX: 'auto' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 10 }}>
              <h3 style={{ margin: 0 }}>Bảng quy định giá theo thời điểm — {activeOrg?.organizationCode}</h3>
              <label style={{ fontSize: 12.5, display: 'flex', alignItems: 'center', gap: 6 }}>
                <input type="checkbox" checked={includeHistory} onChange={(e) => setIncludeHistory(e.target.checked)} />
                Xem cả lịch sử đã hết hạn
              </label>
            </div>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Mã / Tên mặt hàng</th>
                  <th>Loại giá</th>
                  <th style={{ textAlign: 'right' }}>Mua vào</th>
                  <th style={{ textAlign: 'right' }}>Bán ra</th>
                  <th>Hiệu lực</th>
                  <th style={{ textAlign: 'right' }}>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {schedules.length === 0 ? (
                  <tr><td colSpan={6} style={{ textAlign: 'center', padding: 24 }}>Chưa có bảng giá nào cho {activeOrg?.organizationName}.</td></tr>
                ) : schedules.map((s) => (
                  <tr key={s.priceScheduleId}>
                    <td>
                      <div style={{ fontWeight: 600 }}>{s.itemName}</div>
                      <code style={{ fontSize: 11 }}>{s.itemCode} · /{s.unitCode}</code>
                    </td>
                    <td><span className="badge badge-info">{s.pricingMode}</span></td>
                    <td style={{ textAlign: 'right' }}>{formatVnd(s.buyPrice)}</td>
                    <td style={{ textAlign: 'right', fontWeight: 700, color: '#1d4ed8' }}>{formatVnd(s.sellPrice)}</td>
                    <td style={{ fontSize: 11.5 }}>
                      <div>Từ: {new Date(s.effectiveFromUtc).toLocaleString('vi-VN')}</div>
                      <div>Đến: {s.effectiveToUtc ? new Date(s.effectiveToUtc).toLocaleString('vi-VN') : 'Không giới hạn'}</div>
                    </td>
                    <td style={{ textAlign: 'right' }}>
                      {s.isActive && (
                        <button
                          type="button"
                          className="btn-secondary"
                          style={{ padding: '4px 8px', fontSize: 11.5, color: '#dc2626' }}
                          onClick={async () => {
                            await catalogService.deactivatePriceSchedule(s.priceScheduleId);
                            showToast('success', `Đã ngừng áp dụng mức giá ${s.itemName}.`);
                            loadData();
                          }}
                        >
                          Ngừng
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="card" style={{ padding: 16 }}>
            <h3 style={{ marginTop: 0 }}>Ban hành mức giá mới ({primaryInd})</h3>
            <form onSubmit={handleSaveSchedule} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <input type="text" className="form-input" required placeholder={profile.schedCodePlaceholder} value={newSched.itemCode} onChange={(e) => setNewSched({ ...newSched, itemCode: e.target.value })} />
              <input type="text" className="form-input" required placeholder={profile.schedNamePlaceholder} value={newSched.itemName} onChange={(e) => setNewSched({ ...newSched, itemName: e.target.value })} />
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
                <select className="form-input" value={newSched.unitCode} onChange={(e) => setNewSched({ ...newSched, unitCode: e.target.value })}>
                  {profile.unitOptions.map((u) => <option key={u.value} value={u.value}>{u.label}</option>)}
                </select>
                <select className="form-input" value={newSched.pricingMode} onChange={(e) => setNewSched({ ...newSched, pricingMode: e.target.value })}>
                  {profile.pricingModes.map((pm) => <option key={pm.value} value={pm.value}>{pm.label}</option>)}
                </select>
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
                <input type="number" min="0" className="form-input" placeholder="Giá mua vào (₫)" value={newSched.buyPrice} onChange={(e) => setNewSched({ ...newSched, buyPrice: e.target.value })} />
                <input type="number" min="0" required className="form-input" placeholder="Giá bán ra (₫) *" value={newSched.sellPrice} onChange={(e) => setNewSched({ ...newSched, sellPrice: e.target.value })} />
              </div>
              <div>
                <label className="form-label">Bắt đầu hiệu lực</label>
                <input type="datetime-local" className="form-input" style={{ width: '100%' }} value={newSched.effectiveFromLocal} onChange={(e) => setNewSched({ ...newSched, effectiveFromLocal: e.target.value })} />
              </div>
              <div>
                <label className="form-label">Kết thúc hiệu lực (để trống nếu vô hạn)</label>
                <input type="datetime-local" className="form-input" style={{ width: '100%' }} value={newSched.effectiveToLocal} onChange={(e) => setNewSched({ ...newSched, effectiveToLocal: e.target.value })} />
              </div>
              <input type="text" className="form-input" placeholder="Ghi chú phiên / nguồn giá..." value={newSched.note} onChange={(e) => setNewSched({ ...newSched, note: e.target.value })} />
              <button type="submit" className="btn-primary">
                <Plus size={15} /> Ban hành mức giá mới
              </button>
            </form>
          </div>
        </div>
      )}

      {activeTab === 'formulas' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1.4fr) minmax(300px, 1fr)', gap: 16, alignItems: 'start' }}>
          <div className="card" style={{ padding: 14 }}>
            <h3 style={{ marginTop: 0 }}>Mẫu Công thức Tính giá — {activeOrg?.organizationName}</h3>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Mã / Tên công thức</th>
                  <th>Biểu thức quy định</th>
                  <th>Phụ phí mặc định</th>
                </tr>
              </thead>
              <tbody>
                {formulas.length === 0 ? (
                  <tr><td colSpan={3} style={{ textAlign: 'center', padding: 24 }}>Chưa có mẫu công thức cho {activeOrg?.organizationCode}.</td></tr>
                ) : formulas.map((f) => (
                  <tr key={f.formulaId}>
                    <td>
                      <div style={{ fontWeight: 700 }}>{f.formulaName}</div>
                      <code style={{ fontSize: 11 }}>{f.formulaCode} · {f.defaultUnitCode}</code>
                    </td>
                    <td style={{ fontSize: 12.5 }}>{f.expressionText}</td>
                    <td style={{ fontSize: 12 }}>
                      {Number(f.defaultLaborFee) > 0 && <div>{profile.formulaType === 'JEWELRY_GOLD_CRAFT' ? 'Công' : 'Phụ phí'}: {formatVnd(f.defaultLaborFee)}</div>}
                      {Number(f.defaultStoneFee) > 0 && <div>Hột/Đá: {formatVnd(f.defaultStoneFee)}</div>}
                      {Number(f.defaultCraftFee) > 0 && <div>Chế tác: {formatVnd(f.defaultCraftFee)}</div>}
                      {Number(f.defaultPrepFee) > 0 && <div>Sơ chế: {formatVnd(f.defaultPrepFee)}</div>}
                      <div>VAT: {(Number(f.defaultTaxRate) * 100).toFixed(0)}%</div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <div className="card" style={{ padding: 16 }}>
            <h3 style={{ marginTop: 0 }}>Tạo / Cập nhật Mẫu Công thức ({primaryInd})</h3>
            <form onSubmit={handleSaveFormula} style={{ display: 'flex', flexDirection: 'column', gap: 10 }}>
              <input type="text" className="form-input" required placeholder={profile.formulaCodePlaceholder} value={newFormula.formulaCode} onChange={(e) => setNewFormula({ ...newFormula, formulaCode: e.target.value })} />
              <input type="text" className="form-input" required placeholder="Tên công thức" value={newFormula.formulaName} onChange={(e) => setNewFormula({ ...newFormula, formulaName: e.target.value })} />
              <textarea className="form-input" rows={2} value={newFormula.expressionText} onChange={(e) => setNewFormula({ ...newFormula, expressionText: e.target.value })} />
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 8 }}>
                {profile.formulaType === 'JEWELRY_GOLD_CRAFT' ? (
                  <>
                    <input type="number" className="form-input" placeholder="Tiền công mặc định" value={newFormula.defaultLaborFee} onChange={(e) => setNewFormula({ ...newFormula, defaultLaborFee: e.target.value })} />
                    <input type="number" className="form-input" placeholder="Tiền hột mặc định" value={newFormula.defaultStoneFee} onChange={(e) => setNewFormula({ ...newFormula, defaultStoneFee: e.target.value })} />
                    <input type="number" className="form-input" placeholder="Tiền chế tác mặc định" value={newFormula.defaultCraftFee} onChange={(e) => setNewFormula({ ...newFormula, defaultCraftFee: e.target.value })} />
                  </>
                ) : profile.formulaType === 'FRESH_WEIGHT_PREP' ? (
                  <input type="number" className="form-input" placeholder="Phí sơ chế mặc định" value={newFormula.defaultPrepFee} onChange={(e) => setNewFormula({ ...newFormula, defaultPrepFee: e.target.value })} />
                ) : (
                  <input type="number" className="form-input" placeholder="Phụ phí dịch vụ mặc định" value={newFormula.defaultLaborFee} onChange={(e) => setNewFormula({ ...newFormula, defaultLaborFee: e.target.value })} />
                )}
              </div>
              <button type="submit" className="btn-primary">
                <Plus size={15} /> Lưu mẫu công thức
              </button>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export default FormulaPosPage;
