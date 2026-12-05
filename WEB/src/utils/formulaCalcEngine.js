/**
 * Client-side Formula Pricing Engine (khớp 1-1 với ERP.BuildingBlocks.Pricing.FormulaPricingEngine.cs).
 * Hỗ trợ tính tức thì trên POS Grid không cần gọi API cho mỗi phím bấm.
 *
 * Quy đổi đơn vị vàng Việt Nam chuẩn:
 * 1 LUONG (Lượng/Cây) = 10 CHI = 100 PHAN = 1000 LY = 37.5 GRAM; 1 KG = 1000 GRAM.
 */

export const WEIGHT_UNIT_TO_GRAM = {
  LUONG: 37.5,
  CAY: 37.5,
  CHI: 3.75,
  PHAN: 0.375,
  LY: 0.0375,
  GRAM: 1,
  G: 1,
  KG: 1000,
};

export function roundAwayFromZero(value, decimals = 0) {
  const num = Number(value) || 0;
  const factor = 10 ** decimals;
  const scaled = num * factor;
  const rounded = scaled >= 0 ? Math.floor(scaled + 0.5 + 1e-12) : Math.ceil(scaled - 0.5 - 1e-12);
  return rounded / factor;
}

export function convertGoldWeight(weight, fromUnit, toUnit) {
  const w = Number(weight) || 0;
  if (!fromUnit || !toUnit) return w;
  const f = String(fromUnit).trim().toUpperCase();
  const t = String(toUnit).trim().toUpperCase();
  if (f === t) return w;
  const fromG = WEIGHT_UNIT_TO_GRAM[f];
  const toG = WEIGHT_UNIT_TO_GRAM[t];
  if (fromG && toG) {
    return (w * fromG) / toG;
  }
  return w;
}

export function parseVisibleFields(visibleFieldsJson, calculationMode = 'FIXED_UNIT_PRICE') {
  if (visibleFieldsJson) {
    try {
      const parsed = typeof visibleFieldsJson === 'string' ? JSON.parse(visibleFieldsJson) : visibleFieldsJson;
      if (Array.isArray(parsed) && parsed.length > 0) return parsed;
    } catch {
      // Fallback below
    }
  }
  switch (String(calculationMode || '').toUpperCase()) {
    case 'GOLD_TLV_PLUS_LABOR':
      return ['TLT', 'TLH', 'TLV', 'UnitCode', 'UnitPrice', 'LaborFee', 'StoneFee', 'CraftFee', 'LineDiscount'];
    case 'GOLD_GRAM_QTY_PRICE':
      return ['Qty', 'UnitCode', 'UnitPrice', 'LaborFee', 'LineDiscount'];
    case 'FRESH_WEIGHT_PLUS_PREP':
      return ['Qty', 'UnitCode', 'UnitPrice', 'PrepFee', 'LineDiscount'];
    case 'LENGTH_AREA_PLUS_FEE':
      return ['Qty', 'UnitCode', 'UnitPrice', 'LaborFee', 'LineDiscount'];
    default:
      return ['Qty', 'UnitCode', 'UnitPrice', 'LineDiscount'];
  }
}

export function normalizeTaxRatePercent(rawTaxRate) {
  const num = Number(rawTaxRate);
  if (!Number.isFinite(num) || num <= 0) return 0;
  // OBS-V8-001: Align legacy decimal VAT detection threshold to <= 0.30 so 1% VAT remains 1%
  if (num <= 0.3) return Number(roundAwayFromZero(num * 100, 3));
  return Math.min(30, num);
}

/**
 * DEF-V8-002 & DEF-V8-004: Tạo payload dòng hàng gửi sang OrderService sao cho:
 *   qty * unitPrice - lineDiscount == calc.taxableAmount (KHÔNG trừ chiết khấu dòng 2 lần!)
 *   và taxRate luôn ở đơn vị % [0..30] khớp chuẩn OrderService.
 */
export function buildOrderLinePayloadAmounts(calc, fallbackUnitPrice = 0, rawTaxRate = 0, lineType = 'SALE') {
  const qty = calc.effectiveWeight > 0 ? calc.effectiveWeight : 1;
  const grossForUnit = calc.subTotalBeforeDiscount;
  const unitPrice =
    calc.effectiveWeight > 0
      ? Math.round((grossForUnit / calc.effectiveWeight) * 100) / 100
      : Number(fallbackUnitPrice) || 0;
  const lineDiscount = calc.discountAmount || 0;
  const taxRate = String(lineType || 'SALE').toUpperCase() === 'BUYBACK' ? 0 : normalizeTaxRatePercent(rawTaxRate);

  return {
    qty,
    unitPrice,
    lineDiscount,
    taxRate,
  };
}

export function calculateFormulaLine(line) {
  const mode = String(line.calculationMode || 'FIXED_UNIT_PRICE').toUpperCase();
  const lineType = String(line.lineType || 'SALE').toUpperCase();
  const unitCode = String(line.unitCode || 'PCS').toUpperCase();
  const scheduleUnitCode = line.scheduleUnitCode ? String(line.scheduleUnitCode).toUpperCase() : '';
  const unitPrice = Math.max(0, Number(line.unitPrice) || 0);
  const goldPurityPercent = line.goldPurityPercent != null && line.goldPurityPercent !== '' ? Number(line.goldPurityPercent) : null;
  const applyPurityFactor = Boolean(line.applyPurityFactor);
  const wastagePct = Math.max(0, Number(line.wastagePercent) || 0);
  const laborFee = lineType === 'BUYBACK' ? 0 : Math.max(0, Number(line.laborFee) || 0);
  const stoneFee = lineType === 'BUYBACK' ? 0 : Math.max(0, Number(line.stoneFee) || 0);
  const craftFee = lineType === 'BUYBACK' ? 0 : Math.max(0, Number(line.craftFee) || 0);
  const prepFee = lineType === 'BUYBACK' ? 0 : Math.max(0, Number(line.prepFee) || 0);
  const deductionAmount = lineType === 'BUYBACK' ? Math.max(0, Number(line.deductionAmount) || 0) : 0;
  const lineDiscount = lineType === 'BUYBACK' ? 0 : Math.max(0, Number(line.lineDiscount) || 0);

  let effectiveWeight = Math.max(0, Number(line.qty) || 0);
  let tlt = line.totalWeight != null && line.totalWeight !== '' ? Math.max(0, Number(line.totalWeight) || 0) : null;
  let tlh = line.stoneWeight != null && line.stoneWeight !== '' ? Math.max(0, Number(line.stoneWeight) || 0) : 0;
  let tlv = null;
  let validationError = '';

  if (mode === 'GOLD_TLV_PLUS_LABOR') {
    if (tlt === null) tlt = effectiveWeight;
    if (tlh > tlt) {
      validationError = 'TLH không được lớn hơn TLT';
      tlv = 0;
    } else {
      tlv = Number(roundAwayFromZero(tlt - tlh, 6));
    }
    effectiveWeight = tlv;
  }

  const purityFactor = applyPurityFactor && goldPurityPercent > 0 ? goldPurityPercent / 100 : 1;
  const effectiveUnitPrice = roundAwayFromZero(unitPrice * purityFactor, 2);
  const pricingWeight = scheduleUnitCode ? convertGoldWeight(effectiveWeight, unitCode, scheduleUnitCode) : effectiveWeight;
  const baseMaterialAmount = roundAwayFromZero(pricingWeight * effectiveUnitPrice, 0);

  if (lineType === 'BUYBACK') {
    const effDed = Math.min(roundAwayFromZero(deductionAmount, 0), baseMaterialAmount);
    const netBuyback = Math.max(0, baseMaterialAmount - effDed);
    return {
      calculationMode: mode,
      totalWeight: tlt,
      stoneWeight: mode === 'GOLD_TLV_PLUS_LABOR' ? tlh : null,
      goldWeight: tlv,
      effectiveWeight,
      effectiveUnitPrice,
      baseMaterialAmount,
      wastageAmount: 0,
      totalFees: 0,
      subTotalBeforeDiscount: baseMaterialAmount,
      discountAmount: effDed,
      taxableAmount: netBuyback,
      taxAmount: 0,
      lineTotal: netBuyback,
      validationError,
    };
  }

  const wastageAmount = roundAwayFromZero(baseMaterialAmount * (wastagePct / 100), 0);
  const totalFees = roundAwayFromZero(laborFee + stoneFee + craftFee + prepFee, 0);
  const subTotalBeforeDiscount = baseMaterialAmount + wastageAmount + totalFees;
  const effDiscount = Math.min(roundAwayFromZero(lineDiscount, 0), subTotalBeforeDiscount);
  const taxableAmount = Math.max(0, subTotalBeforeDiscount - effDiscount);
  const taxRatePercent = lineType === 'BUYBACK' ? 0 : normalizeTaxRatePercent(line.taxRate);
  const taxRateDecimal = taxRatePercent / 100;
  const taxAmount = roundAwayFromZero(taxableAmount * taxRateDecimal, 0);
  const lineTotal = taxableAmount + taxAmount;

  return {
    calculationMode: mode,
    totalWeight: tlt,
    stoneWeight: mode === 'GOLD_TLV_PLUS_LABOR' ? tlh : null,
    goldWeight: tlv,
    effectiveWeight,
    effectiveUnitPrice,
    baseMaterialAmount,
    wastageAmount,
    totalFees,
    subTotalBeforeDiscount,
    discountAmount: effDiscount,
    taxableAmount,
    taxAmount,
    lineTotal,
    validationError,
  };
}
