/**
 * ERP ELITE V13.0 — Multi-Industry Dual-Grid Trading Engine
 * Đồng bộ 1-1 công thức với OrderService/Services/TradingGridDomainEngine.cs
 */

export const ROUNDING_MODES = [
  { value: 'KEEP', label: 'Giữ nguyên' },
  { value: 'ROUND_1000', label: 'Làm tròn 1,000' },
  { value: 'FLOOR_1000', label: 'Làm tròn xuống 1,000' },
  { value: 'CEIL_1000', label: 'Làm tròn lên 1,000' },
];

export function resolveDefaultProfileByIndustry(industryCode) {
  if (industryCode === 'IND-JEWELRY') return 'GOLD_TRADING';
  if (industryCode === 'IND-MOBILE' || industryCode === 'IND-PC' || industryCode === 'IND-APPLIANCE') {
    return 'TECH_TRADE_IN';
  }
  return 'WHOLESALE_B2B';
}

export const TRADING_GRID_PROFILES = {
  GOLD_TRADING: {
    code: 'GOLD_TRADING',
    label: 'Vàng bạc & Đá quý (Đủ cột chuyên sâu)',
    saleTitle: 'Hàng mới / Bán ra',
    buybackTitle: 'Danh sách vàng cũ / Thu đổi',
    buybackPlaceholder: 'Click vào đây (hoặc nhấn F4) để nhập vàng cũ / thu đổi...',
    newAmountLabel: 'Tiền vàng mới',
    oldAmountLabel: 'Tiền vàng cũ',
    extraMaterialLabel: 'Tiền vàng thêm',
    extraLaborLabel: 'Tiền công thêm',
    showWeightHeader: true,
    saleColumns: [
      { key: 'skuCode', label: 'Mã hàng', type: 'text', width: 105, align: 'left', editable: true },
      { key: 'productName', label: 'Tên hàng', type: 'text', width: 165, align: 'left', editable: true },
      { key: 'certificateNo', label: 'Chứng từ', type: 'text', width: 92, align: 'left', editable: true },
      { key: 'itemGroupName', label: 'Nhóm hàng', type: 'text', width: 110, align: 'left', editable: true },
      { key: 'materialTypeName', label: 'Loại vàng', type: 'text', width: 100, align: 'left', editable: true },
      { key: 'modelCode', label: 'Mã kiểu', type: 'text', width: 78, align: 'left', editable: true },
      { key: 'stoneWeight', label: 'Hột', type: 'number', step: '0.01', width: 78, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'netWeight', label: 'Vàng', type: 'number', step: '0.01', width: 84, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'laborFee', label: 'Công', type: 'number', step: '1000', width: 88, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'stoneFee', label: 'Tiền hột', type: 'number', step: '1000', width: 84, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'craftFee', label: 'Tiền tạo mẫu', type: 'number', step: '1000', width: 92, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'lineDiscount', label: 'Tiền bớt', type: 'number', step: '1000', width: 82, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'qty', label: 'Số lượng', type: 'number', step: '1', width: 64, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'sizeAdjustWeight', label: 'Thêm/cắt Ni', type: 'number', step: '0.01', width: 82, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'stoneSizeAdjust', label: 'Ni hột', type: 'number', step: '0.01', width: 72, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'effectiveWeight', label: 'Vàng thực', type: 'computed', width: 88, align: 'right', editable: false, sum: true, decimals: 2 },
      { key: 'unitPrice', label: 'Giá bán', type: 'number', step: '10', width: 94, align: 'right', editable: true, decimals: 0 },
      { key: 'lineTotal', label: 'Thành tiền', type: 'computed', width: 112, align: 'right', editable: false, sum: true, decimals: 0, emphasis: true },
      { key: 'lineNotes', label: 'Ghi chú', type: 'text', width: 120, align: 'left', editable: true },
    ],
    buybackColumns: [
      { key: 'materialTypeName', label: 'Loại để', type: 'text', width: 115, align: 'left', editable: true },
      { key: 'grossWeight', label: 'Tổng TL', type: 'number', step: '0.01', width: 78, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'stoneWeight', label: 'TL hột', type: 'number', step: '0.01', width: 72, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'netWeight', label: 'TL vàng', type: 'computed', width: 78, align: 'right', editable: false, sum: true, decimals: 2 },
      { key: 'valueRetentionPct', label: 'Giá trị %', type: 'number', step: '1', width: 74, align: 'right', editable: true, decimals: 1 },
      { key: 'purityPercent', label: 'Tuổi', type: 'number', step: '0.1', width: 68, align: 'right', editable: true, decimals: 1 },
      { key: 'buybackDeduction', label: 'Trừ lại', type: 'number', step: '1000', width: 84, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'unitPrice', label: 'Giá mua', type: 'number', step: '10', width: 90, align: 'right', editable: true, decimals: 0 },
      { key: 'lineTotal', label: 'Thành tiền', type: 'computed', width: 108, align: 'right', editable: false, sum: true, decimals: 0, emphasis: true },
      { key: 'lineNotes', label: 'Ghi chú', type: 'text', width: 115, align: 'left', editable: true },
    ],
  },

  TECH_TRADE_IN: {
    code: 'TECH_TRADE_IN',
    label: 'Công nghệ — Thu cũ Đổi mới (IMEI/Serial)',
    saleTitle: 'Thiết bị bán mới',
    buybackTitle: 'Danh sách máy thu cũ / Định giá',
    buybackPlaceholder: 'Click vào đây (hoặc nhấn F4) để nhập thiết bị thu cũ...',
    newAmountLabel: 'Tiền hàng mới',
    oldAmountLabel: 'Tiền máy cũ',
    extraMaterialLabel: 'Phụ thu thêm',
    extraLaborLabel: 'Phí cài đặt / BH',
    showWeightHeader: false,
    saleColumns: [
      { key: 'skuCode', label: 'Mã hàng', type: 'text', width: 115, align: 'left', editable: true },
      { key: 'productName', label: 'Tên thiết bị', type: 'text', width: 210, align: 'left', editable: true },
      { key: 'certificateNo', label: 'IMEI / Serial', type: 'text', width: 135, align: 'left', editable: true },
      { key: 'itemGroupName', label: 'Nhóm hàng', type: 'text', width: 115, align: 'left', editable: true },
      { key: 'qty', label: 'SL', type: 'number', step: '1', width: 65, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'unitPrice', label: 'Đơn giá', type: 'number', step: '10000', width: 115, align: 'right', editable: true, decimals: 0 },
      { key: 'laborFee', label: 'Phí DV', type: 'number', step: '10000', width: 95, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'lineDiscount', label: 'Tiền bớt', type: 'number', step: '10000', width: 95, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'taxRate', label: 'VAT %', type: 'number', step: '1', width: 70, align: 'right', editable: true, decimals: 0 },
      { key: 'lineTotal', label: 'Thành tiền', type: 'computed', width: 125, align: 'right', editable: false, sum: true, decimals: 0, emphasis: true },
      { key: 'lineNotes', label: 'Ghi chú', type: 'text', width: 140, align: 'left', editable: true },
    ],
    buybackColumns: [
      { key: 'productName', label: 'Tên máy thu cũ', type: 'text', width: 170, align: 'left', editable: true },
      { key: 'certificateNo', label: 'IMEI / Serial cũ', type: 'text', width: 130, align: 'left', editable: true },
      { key: 'materialTypeName', label: 'Tình trạng (A/B/C)', type: 'text', width: 110, align: 'left', editable: true },
      { key: 'qty', label: 'SL', type: 'number', step: '1', width: 58, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'valueRetentionPct', label: 'Tỷ lệ %', type: 'number', step: '1', width: 72, align: 'right', editable: true, decimals: 0 },
      { key: 'buybackDeduction', label: 'Trừ lỗi', type: 'number', step: '10000', width: 95, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'unitPrice', label: 'Giá định giá', type: 'number', step: '10000', width: 110, align: 'right', editable: true, decimals: 0 },
      { key: 'lineTotal', label: 'Thành tiền', type: 'computed', width: 115, align: 'right', editable: false, sum: true, decimals: 0, emphasis: true },
      { key: 'lineNotes', label: 'Ghi chú', type: 'text', width: 120, align: 'left', editable: true },
    ],
  },

  WHOLESALE_B2B: {
    code: 'WHOLESALE_B2B',
    label: 'Bán sỉ / Phân phối đa ngành (B2B)',
    saleTitle: 'Danh sách hàng xuất bán',
    buybackTitle: 'Hàng trả lại / Bù trừ trên phiếu',
    buybackPlaceholder: 'Click vào đây (hoặc nhấn F4) để nhập hàng trả/đổi bù trừ...',
    newAmountLabel: 'Tiền hàng xuất',
    oldAmountLabel: 'Tiền hàng trả',
    extraMaterialLabel: 'Phụ phí vận chuyển',
    extraLaborLabel: 'Phí bốc xếp / khác',
    showWeightHeader: false,
    saleColumns: [
      { key: 'skuCode', label: 'Mã hàng', type: 'text', width: 115, align: 'left', editable: true },
      { key: 'productName', label: 'Tên hàng hóa', type: 'text', width: 220, align: 'left', editable: true },
      { key: 'unitCode', label: 'ĐVT', type: 'text', width: 72, align: 'left', editable: true },
      { key: 'qty', label: 'Số lượng', type: 'number', step: '1', width: 82, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'unitPrice', label: 'Đơn giá sỉ', type: 'number', step: '1000', width: 115, align: 'right', editable: true, decimals: 0 },
      { key: 'lineDiscount', label: 'Chiết khấu', type: 'number', step: '1000', width: 100, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'taxRate', label: 'VAT %', type: 'number', step: '1', width: 72, align: 'right', editable: true, decimals: 0 },
      { key: 'lineTotal', label: 'Thành tiền', type: 'computed', width: 130, align: 'right', editable: false, sum: true, decimals: 0, emphasis: true },
      { key: 'lineNotes', label: 'Ghi chú', type: 'text', width: 150, align: 'left', editable: true },
    ],
    buybackColumns: [
      { key: 'skuCode', label: 'Mã hàng trả', type: 'text', width: 110, align: 'left', editable: true },
      { key: 'productName', label: 'Tên hàng trả', type: 'text', width: 185, align: 'left', editable: true },
      { key: 'qty', label: 'SL', type: 'number', step: '1', width: 65, align: 'right', editable: true, sum: true, decimals: 2 },
      { key: 'valueRetentionPct', label: 'Giá trị %', type: 'number', step: '1', width: 75, align: 'right', editable: true, decimals: 0 },
      { key: 'buybackDeduction', label: 'Khấu trừ', type: 'number', step: '1000', width: 95, align: 'right', editable: true, sum: true, decimals: 0 },
      { key: 'unitPrice', label: 'Đơn giá', type: 'number', step: '1000', width: 105, align: 'right', editable: true, decimals: 0 },
      { key: 'lineTotal', label: 'Thành tiền', type: 'computed', width: 115, align: 'right', editable: false, sum: true, decimals: 0, emphasis: true },
      { key: 'lineNotes', label: 'Lý do', type: 'text', width: 130, align: 'left', editable: true },
    ],
  },
};

export function createEmptySaleRow(profileCode = 'WHOLESALE_B2B') {
  return {
    id: `s-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
    lineType: 'SALE',
    productRef: null,
    variantRef: null,
    skuCode: '',
    productName: '',
    unitCode: 'PCS',
    certificateNo: '',
    itemGroupName: '',
    materialTypeName: '',
    modelCode: '',
    qty: 1,
    grossWeight: 0,
    stoneWeight: 0,
    netWeight: 0,
    sizeAdjustWeight: 0,
    stoneSizeAdjust: 0,
    effectiveWeight: 0,
    laborFee: 0,
    stoneFee: 0,
    craftFee: 0,
    lineDiscount: 0,
    unitPrice: 0,
    taxRate: profileCode === 'GOLD_TRADING' ? 0 : 10,
    lineTotal: 0,
    lineNotes: '',
  };
}

export function createEmptyBuybackRow() {
  return {
    id: `b-${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
    lineType: 'BUYBACK',
    productRef: null,
    variantRef: null,
    skuCode: '',
    productName: '',
    unitCode: 'PCS',
    certificateNo: '',
    materialTypeName: '',
    qty: 1,
    grossWeight: 0,
    stoneWeight: 0,
    netWeight: 0,
    valueRetentionPct: 100,
    purityPercent: 100,
    applyPurityFactor: false,
    buybackDeduction: 0,
    unitPrice: 0,
    lineTotal: 0,
    lineNotes: '',
  };
}

export function applyRounding(amount, roundingMode = 'KEEP') {
  const num = Number(amount) || 0;
  switch (roundingMode) {
    case 'ROUND_1000':
      return Math.round(num / 1000) * 1000;
    case 'FLOOR_1000':
      return Math.floor(num / 1000) * 1000;
    case 'CEIL_1000':
      return Math.ceil(num / 1000) * 1000;
    default:
      return Math.round(num);
  }
}

export function computeSaleRow(row, profileCode, roundingMode = 'KEEP') {
  const qty = Math.max(1, Number(row.qty) || 1);
  const unitPrice = Number(row.unitPrice) || 0;
  const laborFee = Number(row.laborFee) || 0;
  const stoneFee = Number(row.stoneFee) || 0;
  const craftFee = Number(row.craftFee) || 0;
  const lineDiscount = Number(row.lineDiscount) || 0;
  const taxRate = Math.max(0, Number(row.taxRate) || 0);

  let netWeight = Number(row.netWeight) || 0;
  let effectiveWeight = netWeight;
  let preTax = 0;

  if (profileCode === 'GOLD_TRADING') {
    const sizeAdj = Number(row.sizeAdjustWeight) || 0;
    effectiveWeight = Math.max(0, Number((netWeight + sizeAdj).toFixed(4)));
    const raw = effectiveWeight * unitPrice + laborFee + stoneFee + craftFee - lineDiscount;
    preTax = Math.max(0, raw * (qty > 1 ? qty : 1));
  } else {
    const raw = qty * unitPrice + laborFee + stoneFee + craftFee - lineDiscount;
    preTax = Math.max(0, raw);
  }

  const taxAmount = taxRate > 0 ? Math.round((preTax * taxRate) / 100) : 0;
  const lineTotal = applyRounding(preTax + taxAmount, roundingMode);

  return {
    ...row,
    netWeight,
    effectiveWeight,
    taxAmount,
    lineTotal,
  };
}

export function computeBuybackRow(row, profileCode, roundingMode = 'KEEP') {
  const qty = Math.max(1, Number(row.qty) || 1);
  const unitPrice = Number(row.unitPrice) || 0;
  const retention = Math.max(0, Number(row.valueRetentionPct ?? 100));
  const deduction = Math.max(0, Number(row.buybackDeduction) || 0);

  let netWeight = Number(row.netWeight) || 0;
  let raw = 0;

  if (profileCode === 'GOLD_TRADING') {
    const gross = Number(row.grossWeight) || 0;
    const stone = Number(row.stoneWeight) || 0;
    netWeight = gross > 0 ? Math.max(0, Number((gross - stone).toFixed(4))) : netWeight;
    const purityFactor = row.applyPurityFactor && Number(row.purityPercent) > 0 ? Number(row.purityPercent) / 100 : 1;
    raw = netWeight * unitPrice * (retention / 100) * purityFactor - deduction;
  } else {
    raw = qty * unitPrice * (retention / 100) - deduction;
  }

  return {
    ...row,
    netWeight,
    lineTotal: applyRounding(Math.max(0, raw), roundingMode),
  };
}

export function computeTradingSettlement({
  saleRows = [],
  buybackRows = [],
  roundingMode = 'KEEP',
  prepaidAppliedAmount = 0,
  extraMaterialAmount = 0,
  extraLaborAmount = 0,
  orderDiscountPct = 0,
  orderDiscountAmount = 0,
  loyaltyPointsRedeemed = 0,
  loyaltyPointToVndRate = 1000,
  cardAmount = 0,
  cashAmount = 0,
}) {
  const saleTotal = saleRows.reduce((s, r) => s + (Number(r.lineTotal) || 0), 0);
  const buybackTotal = buybackRows.reduce((s, r) => s + (Number(r.lineTotal) || 0), 0);
  const remainder = saleTotal - buybackTotal;
  const pctDiscount =
    Number(orderDiscountPct) > 0 && remainder > 0
      ? Math.round((remainder * Number(orderDiscountPct)) / 100)
      : 0;
  const loyaltyDiscount =
    Math.max(0, Number(loyaltyPointsRedeemed) || 0) * (Number(loyaltyPointToVndRate) || 1000);
  const totalPromoDiscount = pctDiscount + Math.max(0, Number(orderDiscountAmount) || 0) + loyaltyDiscount;

  const netRaw =
    remainder -
    Math.max(0, Number(prepaidAppliedAmount) || 0) +
    (Number(extraMaterialAmount) || 0) +
    (Number(extraLaborAmount) || 0) -
    totalPromoDiscount;

  const netSettlement = applyRounding(netRaw, roundingMode);
  const totalPaid = Math.max(0, Number(cardAmount) || 0) + Math.max(0, Number(cashAmount) || 0);
  const debtCreated = netSettlement > 0 && totalPaid < netSettlement ? netSettlement - totalPaid : 0;

  return {
    saleTotal,
    buybackTotal,
    remainder,
    pctDiscount,
    loyaltyDiscount,
    totalPromoDiscount,
    netSettlement,
    totalPaid,
    debtCreated,
    isPayout: netSettlement < 0,
  };
}

export function computeColumnSums(rows, columns) {
  const sums = {};
  columns.forEach((col) => {
    if (col.sum) {
      sums[col.key] = rows.reduce((acc, r) => acc + (Number(r[col.key]) || 0), 0);
    }
  });
  return sums;
}

export function formatGridNumber(val, decimals = 0) {
  const num = Number(val) || 0;
  return num.toLocaleString('vi-VN', {
    minimumFractionDigits: decimals,
    maximumFractionDigits: decimals,
  });
}
