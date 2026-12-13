import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertCircle,
  Banknote,
  Barcode,
  CheckCircle2,
  CreditCard,
  ExternalLink,
  Monitor,
  Plus,
  Printer,
  RefreshCw,
  Scale,
  SlidersHorizontal,
  Split,
  Trash2,
  Tv,
  Volume2,
  VolumeX,
  Warehouse,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { useIndustryCapabilities, useIndustryTerminology } from '../../../context/TerminologyContext';
import { catalogService } from '../../../services/catalogService';
import { inventoryService } from '../../../services/inventoryService';
import { orderService } from '../../../services/orderService';
import { settingsService } from '../../../services/settingsService';
import {
  buildOrderLinePayloadAmounts,
  calculateFormulaLine,
  normalizeTaxRatePercent,
  parseVisibleFields,
} from '../../../utils/formulaCalcEngine';
import { parseScaleEan13 } from '../../../utils/scaleBarcodeParser';
import { playScanErrorBuzz, playScanSuccessBeep, speakPaymentConfirmed } from '../../../utils/posAudioFeedback';
import CustomerCombobox from '../../../components/pos/CustomerCombobox';
import HoldOrderTabs from '../../../components/pos/HoldOrderTabs';
import VietQrPaymentBox from '../../../components/pos/VietQrPaymentBox';
import ReceiptPrintModal from '../../../components/pos/ReceiptPrintModal';
import { POS_DISPLAY_CHANNEL_NAME } from './CustomerDisplayPage';

const fmt = (n) => `${Math.round(Number(n) || 0).toLocaleString('vi-VN')}đ`;

const CELL_INPUT_STYLE = {
  padding: '0.3rem 0.45rem',
  borderRadius: 6,
  border: '1px solid var(--border-subtle)',
  background: 'var(--bg-input)',
  color: 'var(--text-main)',
  fontSize: '0.82rem',
};

function buildInitialRow(hit, scheduleMap, lineType = 'SALE', forcedQty = null, fallbackUnitCode = 'PCS') {
  const calcMode = hit.effectiveCalculationMode || (hit.pricingMode === 'JEWELRY_GOLD_CRAFT' ? 'GOLD_TLV_PLUS_LABOR' : hit.pricingMode === 'FRESH_WEIGHT_PREP' ? 'FRESH_WEIGHT_PLUS_PREP' : 'FIXED_UNIT_PRICE');
  const visibleFields = parseVisibleFields(hit.visibleFieldsJson, calcMode);
  const schedItem = hit.priceScheduleItemCode ? scheduleMap[hit.priceScheduleItemCode] : null;
  const baseUnitCode = hit.baseUnitCode || fallbackUnitCode || 'PCS';
  const unitCode = calcMode === 'FIXED_UNIT_PRICE'
    ? baseUnitCode
    : (hit.formulaDefaultUnitCode || hit.scheduleUnitCode || baseUnitCode);
  const scheduleUnitCode = hit.scheduleUnitCode || schedItem?.unitCode || '';
  const unitPrice =
    lineType === 'BUYBACK'
      ? Number(hit.scheduleBuyPrice ?? schedItem?.buyPrice ?? hit.buyPrice ?? hit.currentPrice ?? 0)
      : Number(hit.scheduleSellPrice ?? schedItem?.sellPrice ?? hit.currentPrice ?? 0);

  const initialQty = forcedQty != null ? forcedQty : 1;

  return {
    id: `${Date.now()}-${Math.random().toString(36).slice(2, 7)}`,
    lineType, // SALE | BUYBACK
    productRef: hit.productId || hit.ProductId,
    variantRef: hit.variantId || hit.VariantId || hit.defaultVariantId || hit.DefaultVariantId,
    skuCode: hit.skuCode || hit.SkuCode || hit.productCode || hit.ProductCode || '',
    matchedCode: hit.matchedCode || hit.skuCode || hit.productCode || '',
    productName: hit.variantName || hit.productName || hit.ProductName || '',
    calculationMode: calcMode,
    formulaCode: hit.effectiveFormulaCode || '',
    formulaName: hit.effectiveFormulaName || '',
    visibleFields,
    allowManualPriceEdit: hit.allowManualPriceEdit !== false,
    scheduleItemCode: hit.priceScheduleItemCode || '',
    schedulePriceSourceStatus: hit.schedulePriceSourceStatus || schedItem?.priceSourceStatus || null,
    scheduleUnitCode,
    unitCode,
    baseUnitCode,
    conversionFactor: 1,
    allowedUnits: [{ unitCode, factorToBase: 1, isBaseUnit: unitCode === baseUnitCode }],
    unitPriceMap: {},
    baseUnitPrice: unitPrice,
    totalWeight: calcMode === 'GOLD_TLV_PLUS_LABOR' ? initialQty : null,
    stoneWeight: calcMode === 'GOLD_TLV_PLUS_LABOR' ? 0 : null,
    qty: initialQty,
    unitPrice,
    goldPurityPercent: hit.scheduleGoldPurityPercent ?? hit.formulaDefaultGoldPurityPercent ?? schedItem?.goldPurityPercent ?? null,
    applyPurityFactor: Boolean(hit.formulaApplyPurityFactor),
    wastagePercent: Number(hit.formulaDefaultWastagePct || 0),
    laborFee: lineType === 'BUYBACK' ? 0 : Number(hit.formulaDefaultLaborFee || 0),
    stoneFee: lineType === 'BUYBACK' ? 0 : Number(hit.formulaDefaultStoneFee || 0),
    craftFee: lineType === 'BUYBACK' ? 0 : Number(hit.formulaDefaultCraftFee || 0),
    prepFee: lineType === 'BUYBACK' ? 0 : Number(hit.formulaDefaultPrepFee || 0),
    deductionAmount: 0,
    lineDiscount: 0,
    taxRate: lineType === 'BUYBACK' ? 0 : normalizeTaxRatePercent(hit.formulaDefaultTaxRate ?? hit.defaultVatRate ?? 10),
  };
}

/**
 * Màn hình Bán hàng Công thức / Vàng bạc / Cân ký — 100% Grid-First POS (ERP-SPEC-002 / IMP-UX-003).
 * - Đã tách quản trị Bảng Giá Ngày -> /admin/pricing/daily-schedules & Công thức -> /admin/pricing/formulas.
 * - Hỗ trợ TLT / TLH / TLV, ĐVT vàng (LY/PHAN/CHI/LUONG/GRAM), Scale EAN-13 (B1), VietQR (B2),
 *   Customer Display BroadcastChannel (B3), Audio/TTS (B4), Hold Orders, Split Payment, CCCD QR & In K80/A5.
 */
export default function FormulaPosPage() {
  const { activeOrg, activeOrgId, adminUser, hasPermission } = useTenantAuth();
  const canOverridePrice = hasPermission('pricing.prices.override') || hasPermission('pricing.prices.manage');

  const industryCode = activeOrg?.primaryIndustryCode || '';
  const orgCode = activeOrg?.organizationCode || '';
  const capabilities = useIndustryCapabilities(industryCode);
  const { t } = useIndustryTerminology();
  const showBuybackCol = capabilities.hasGoldBuyback;
  const showFeeCol =
    capabilities.allowedVisibleFields.includes('LaborFee') ||
    capabilities.allowedVisibleFields.includes('StoneFee') ||
    capabilities.allowedVisibleFields.includes('PrepFee');
  const holdStorageKey = `erp_pos_hold_orders_${activeOrgId || 'default'}_formula`;

  const scanInputRef = useRef(null);
  const displayChannelRef = useRef(null);

  const [scanText, setScanText] = useState('');
  const [newRowType, setNewRowType] = useState('SALE'); // SALE | BUYBACK
  const [products, setProducts] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [selectedWarehouse, setSelectedWarehouse] = useState('');
  const [dailyBoard, setDailyBoard] = useState([]);
  const [posSettings, setPosSettings] = useState({
    scalePrefix: '20',
    scalePluLength: 5,
    scaleWeightDivisor: 1000,
    enableAudio: true,
    enableTts: false,
    bankBin: '970436',
    bankAccountNo: '',
    bankAccountName: '',
  });

  const [rows, setRows] = useState([]);
  const [selectedCustomer, setSelectedCustomer] = useState(null);
  const [orderDiscount, setOrderDiscount] = useState(0);
  const [paymentMethod, setPaymentMethod] = useState('CASH'); // CASH | VIETQR | CARD | SPLIT
  const [payoutMethod, setPayoutMethod] = useState('CASH_PAYOUT'); // CASH_PAYOUT | BANK_TRANSFER_OUT
  const [splitSecondMethod, setSplitSecondMethod] = useState('VIETQR');
  const [splitFirstAmount, setSplitFirstAmount] = useState('');
  const [tenderedAmount, setTenderedAmount] = useState('');
  const [variantPicker, setVariantPicker] = useState(null);
  const [heldOrders, setHeldOrders] = useState(() => {
    try {
      const raw = localStorage.getItem(holdStorageKey);
      return raw ? JSON.parse(raw) : [];
    } catch {
      return [];
    }
  });

  const [submitting, setSubmitting] = useState(false);
  const [feedback, setFeedback] = useState(null);
  const [receiptData, setReceiptData] = useState(null);

  // Persist held orders
  useEffect(() => {
    try {
      localStorage.setItem(holdStorageKey, JSON.stringify(heldOrders));
    } catch {
      // ignore quota
    }
  }, [holdStorageKey, heldOrders]);

  // Setup BroadcastChannel for Dual-purpose Customer Display (B3)
  useEffect(() => {
    if (typeof BroadcastChannel === 'undefined') return undefined;
    const ch = new BroadcastChannel(POS_DISPLAY_CHANNEL_NAME);
    displayChannelRef.current = ch;
    return () => {
      ch.close();
      displayChannelRef.current = null;
    };
  }, []);

  const loadPosBootstrap = useCallback(async () => {
    try {
      const [prodRes, whList, boardRes, effSettings] = await Promise.all([
        catalogService.getProductsPaged({ page: 1, pageSize: 80, inventoryTrackingType: 'WEIGHT_FORMULA' }),
        inventoryService.getWarehouses().catch(() => []),
        catalogService.getDailyPriceBoard({}).catch(() => ({ items: [] })),
        settingsService.getEffective().catch(() => []),
      ]);
      setProducts(prodRes?.items || []);
      const normWh = (Array.isArray(whList) ? whList : []).map((w) => ({
        warehouseCode: w.warehouseCode || w.WarehouseCode,
        warehouseName: w.warehouseName || w.WarehouseName,
      }));
      setWarehouses(normWh);
      if (normWh.length > 0) {
        setSelectedWarehouse((prev) => (normWh.some((w) => w.warehouseCode === prev) ? prev : normWh[0].warehouseCode));
      }
      setDailyBoard(boardRes?.items || []);

      const settingMap = {};
      (Array.isArray(effSettings) ? effSettings : []).forEach((s) => {
        const k = String(s.settingKey ?? s.SettingKey ?? '').toLowerCase();
        const v = s.value ?? s.Value ?? s.effectiveValue ?? '';
        if (k) settingMap[k] = String(v);
      });
      setPosSettings((prev) => ({
        ...prev,
        scalePrefix: settingMap['pos.scalebarcodeprefix'] || prev.scalePrefix,
        scalePluLength: Number(settingMap['pos.scaleplulength'] || prev.scalePluLength),
        scaleWeightDivisor: Number(settingMap['pos.scaleweightdivisor'] || prev.scaleWeightDivisor),
        enableAudio: settingMap['pos.enableaudiofeedback'] !== 'false',
        bankBin: settingMap['payment.bankbin'] || prev.bankBin,
        bankAccountNo: settingMap['payment.bankaccountno'] || '',
        bankAccountName: settingMap['payment.bankaccountname'] || '',
      }));
    } catch {
      // keep existing state
    }
  }, []);

  useEffect(() => {
    loadPosBootstrap();
  }, [loadPosBootstrap, activeOrgId]);

  const scheduleMap = useMemo(() => {
    const m = {};
    dailyBoard.forEach((it) => {
      if (it.itemCode) m[it.itemCode.toUpperCase()] = it;
    });
    return m;
  }, [dailyBoard]);

  // Compute every row reactively via client formulaCalcEngine (matches backend 1-1)
  const computedRows = useMemo(() => {
    return rows.map((r) => {
      const calc = calculateFormulaLine(r);
      return { ...r, calc };
    });
  }, [rows]);

  const summary = useMemo(() => {
    let saleSubTotal = 0;
    let saleDiscount = 0;
    let saleTax = 0;
    let saleGrandTotal = 0;
    let buybackTotal = 0;
    let hasErrors = false;

    computedRows.forEach((r) => {
      if (r.calc.validationError) hasErrors = true;
      if (r.lineType === 'BUYBACK') {
        buybackTotal += r.calc.lineTotal;
      } else {
        saleSubTotal += r.calc.subTotalBeforeDiscount;
        saleDiscount += r.calc.discountAmount;
        saleTax += r.calc.taxAmount;
        saleGrandTotal += r.calc.lineTotal;
      }
    });

    const effOrderDiscount = Math.min(Math.max(0, Number(orderDiscount) || 0), saleGrandTotal);
    const netSale = Math.max(0, saleGrandTotal - effOrderDiscount);
    const netSettlement = netSale - buybackTotal;
    const transactionType =
      saleGrandTotal > 0 && buybackTotal > 0
        ? 'TRADE_IN'
        : buybackTotal > 0
          ? 'BUYBACK'
          : 'SALE';

    return {
      saleSubTotal,
      saleDiscount: saleDiscount + effOrderDiscount,
      saleTax,
      saleGrandTotal: netSale,
      buybackTotal,
      netSettlement,
      transactionType,
      hasErrors,
    };
  }, [computedRows, orderDiscount]);

  // Broadcast live cart updates to Customer Display (B3 — strictly sanitized, 0 cost fields!)
  useEffect(() => {
    if (!displayChannelRef.current) return;
    if (computedRows.length === 0) {
      displayChannelRef.current.postMessage({
        type: 'IDLE',
        orgCode,
        organizationId: activeOrgId || '',
        industryCode,
      });
      return;
    }
    const qrAmount =
      paymentMethod === 'VIETQR'
        ? summary.netSettlement
        : paymentMethod === 'SPLIT' && splitSecondMethod === 'VIETQR'
          ? Math.max(0, summary.netSettlement - (Number(splitFirstAmount) || 0))
          : 0;

    displayChannelRef.current.postMessage({
      type: qrAmount > 0 ? 'PAYMENT_QR' : 'CART_UPDATE',
      orgCode,
      organizationId: activeOrgId || '',
      industryCode,
      orgName: activeOrg?.organizationName || orgCode,
      customerName: selectedCustomer?.fullName || selectedCustomer?.FullName || 'Khách lẻ',
      items: computedRows.map((r) => ({
        id: r.id,
        name: r.productName,
        qty: r.calc.effectiveWeight,
        unitCode: r.unitCode,
        unitPrice: r.unitPrice,
        lineType: r.lineType,
        lineTotal: r.calc.lineTotal,
      })),
      subTotal: summary.saleSubTotal,
      discountTotal: summary.saleDiscount,
      taxAmount: summary.saleTax,
      buybackTotal: summary.buybackTotal,
      netSettlementAmount: summary.netSettlement,
      vietQr:
        qrAmount > 0 && posSettings.bankAccountNo
          ? {
              bankBin: posSettings.bankBin,
              bankAccountNo: posSettings.bankAccountNo,
              bankAccountName: posSettings.bankAccountName,
              amount: qrAmount,
              addInfo: `POS ${orgCode}`,
            }
          : null,
    });
  }, [computedRows, summary, orgCode, activeOrgId, industryCode, activeOrg?.organizationName, selectedCustomer, paymentMethod, splitSecondMethod, splitFirstAmount, posSettings]);

  const addHitToGrid = useCallback(
    (hit, forcedQty = null) => {
      const lifeStatus = String(hit.lifecycleStatus || 'ACTIVE').toUpperCase();
      if (lifeStatus !== 'ACTIVE' || hit.isSellable === false) {
        playScanErrorBuzz(posSettings.enableAudio);
        const statusMsg =
          lifeStatus === 'INCOMING_HOLD'
            ? 'đang tạm giữ nhập kho (INCOMING_HOLD)'
            : lifeStatus === 'DRAFT'
              ? 'đang ở trạng thái Bản nháp (DRAFT)'
              : lifeStatus === 'SUSPENDED'
                ? 'đang tạm ngưng bán (SUSPENDED)'
                : 'chưa được mở bán';
        setFeedback({
          type: 'error',
          text: `Không thể thêm "${hit.productName}" vì sản phẩm ${statusMsg}.${hit.statusReason ? ` Lý do: ${hit.statusReason}` : ''}`,
        });
        return;
      }
      const row = buildInitialRow(hit, scheduleMap, capabilities.hasGoldBuyback ? newRowType : 'SALE', forcedQty, capabilities.defaultUnitCode);
      if (!row.productRef || !row.variantRef) {
        playScanErrorBuzz(posSettings.enableAudio);
        setFeedback({ type: 'error', text: `Không thể thêm "${hit.productName}" vì thiếu biến thể hoạt động.` });
        return;
      }
      setRows((prev) => [...prev, row]);
      if (row.productRef) {
        catalogService.getAllowedUnits(row.productRef, { organizationId: activeOrgId }).then((uInfo) => {
          const list = Array.isArray(uInfo?.allowedUnits) ? uInfo.allowedUnits : [];
          if (list.length === 0) return;
          const priceMap = {};
          (Array.isArray(uInfo?.unitPrices) ? uInfo.unitPrices : []).forEach((up) => {
            const c = String(up.unitCode || up.UnitCode || '').toUpperCase();
            if (c) priceMap[c] = Number(up.sellingPrice ?? up.SellingPrice ?? 0);
          });
          setRows((prev) =>
            prev.map((item) => {
              if (item.id !== row.id) return item;
              const matched = list.find((x) => x.unitCode === item.unitCode) || list[0];
              return {
                ...item,
                allowedUnits: list,
                unitPriceMap: priceMap,
                conversionFactor: Number(matched?.factorToBase || 1),
              };
            })
          );
        }).catch(() => {});
      }
      playScanSuccessBeep(posSettings.enableAudio);
      setFeedback({
        type: 'success',
        text: `Đã thêm [${row.lineType === 'BUYBACK' ? 'THU ĐỔI' : 'BÁN'}] ${row.productName}${forcedQty != null ? ` · ${forcedQty} ${row.unitCode}` : ''}.`,
      });
    },
    [scheduleMap, newRowType, posSettings.enableAudio, capabilities.hasGoldBuyback, capabilities.defaultUnitCode, activeOrgId]
  );

  const handleScanOrSearch = async (e) => {
    e?.preventDefault();
    const raw = scanText.trim();
    if (!raw) return;

    // Benchmark B1: Kiểm tra mã vạch cân điện tử EAN-13 trước
    const scaleParsed = parseScaleEan13(raw, {
      prefix: posSettings.scalePrefix,
      pluLength: posSettings.scalePluLength,
      weightDivisor: posSettings.scaleWeightDivisor,
    });

    const lookupCandidates = scaleParsed.isScaleBarcode
      ? [scaleParsed.pluCode, scaleParsed.pluTrimmed, raw]
      : [raw];

    let foundHit = null;
    let lastError = null;
    for (const code of lookupCandidates) {
      try {
        const hit = await catalogService.lookupByCode(code);
        if (hit) {
          foundHit = hit;
          break;
        }
      } catch (err) {
        lastError = err;
        if (err?.errorCode === 'ERR_AMBIGUOUS_CODE' || err?.status === 403) break;
      }
    }

    if (!foundHit) {
      playScanErrorBuzz(posSettings.enableAudio);
      setFeedback({ type: 'error', text: lastError?.message || `Không tìm thấy sản phẩm với mã "${raw}".` });
      return;
    }

    if (foundHit.requiresVariantSelection || foundHit.resolutionStatus === 'REQUIRES_VARIANT_SELECTION') {
      setVariantPicker({ hit: foundHit, forcedQty: scaleParsed.isScaleBarcode ? scaleParsed.weight : null });
      return;
    }

    addHitToGrid(foundHit, scaleParsed.isScaleBarcode ? scaleParsed.weight : null);
    setScanText('');
  };

  const updateRow = (id, patch) => {
    setRows((prev) => prev.map((r) => (r.id === id ? { ...r, ...patch } : r)));
  };

  const handleScheduleChange = (rowId, schedCode) => {
    const s = scheduleMap[schedCode];
    setRows((prev) =>
      prev.map((r) => {
        if (r.id !== rowId) return r;
        if (!s) return { ...r, scheduleItemCode: '' };
        return {
          ...r,
          scheduleItemCode: s.itemCode,
          scheduleUnitCode: s.unitCode,
          schedulePriceSourceStatus: s.priceSourceStatus,
          unitPrice: r.lineType === 'BUYBACK' ? Number(s.buyPrice || 0) : Number(s.sellPrice || 0),
          goldPurityPercent: s.goldPurityPercent ?? r.goldPurityPercent,
        };
      })
    );
  };

  const handleHoldCurrent = useCallback(() => {
    if (rows.length === 0 || heldOrders.length >= 5) return;
    const holdEntry = {
      id: `hold-${Date.now()}`,
      createdAt: new Date().toLocaleTimeString('vi-VN'),
      label: `${selectedCustomer?.fullName || selectedCustomer?.FullName || 'Khách lẻ'} (${rows.length} dòng)`,
      itemCount: rows.length,
      rows,
      selectedCustomer,
      orderDiscount,
    };
    setHeldOrders((prev) => [...prev, holdEntry]);
    setRows([]);
    setSelectedCustomer(null);
    setOrderDiscount(0);
    setFeedback({ type: 'success', text: `Đã lưu tạm đơn hàng (${holdEntry.label}).` });
  }, [rows, heldOrders.length, selectedCustomer, orderDiscount]);

  const handleRestoreHold = (holdId) => {
    const target = heldOrders.find((h) => h.id === holdId);
    if (!target) return;
    setRows(target.rows || []);
    setSelectedCustomer(target.selectedCustomer || null);
    setOrderDiscount(target.orderDiscount || 0);
    setHeldOrders((prev) => prev.filter((h) => h.id !== holdId));
    setFeedback({ type: 'success', text: `Đã khôi phục đơn treo: ${target.label}.` });
  };

  const handleCheckout = useCallback(async () => {
    if (computedRows.length === 0) {
      setFeedback({ type: 'error', text: 'Vui lòng quét hoặc thêm ít nhất 1 mặt hàng vào lưới POS.' });
      return;
    }
    if (summary.hasErrors) {
      setFeedback({ type: 'error', text: 'Có dòng hàng bị lỗi nhập liệu (VD: TLH > TLT). Hãy sửa trước khi thanh toán.' });
      return;
    }

    const absSettlement = Math.abs(summary.netSettlement);
    const isStorePays = summary.netSettlement < 0;

    if (!isStorePays && paymentMethod === 'SPLIT') {
      const p1 = Number(splitFirstAmount) || 0;
      if (p1 <= 0 || p1 >= absSettlement) {
        setFeedback({ type: 'error', text: 'Thanh toán hỗn hợp (Split Payment) cần nhập số tiền đợt 1 lớn hơn 0 và nhỏ hơn tổng cần thu.' });
        return;
      }
    }

    setSubmitting(true);
    setFeedback(null);
    try {
      const custName = selectedCustomer?.fullName || selectedCustomer?.FullName || 'Khách lẻ';
      const custPhone = selectedCustomer?.phone || selectedCustomer?.Phone || null;
      const custIdNo = selectedCustomer?.identityNo || selectedCustomer?.IdentityNo || null;
      const custAddr =
        selectedCustomer?.permanentAddress ||
        selectedCustomer?.PermanentAddress ||
        selectedCustomer?.addressLine ||
        selectedCustomer?.AddressLine ||
        null;

      const orderRes = await orderService.createOrder({
        organizationId: activeOrgId,
        channel: 'POS_FORMULA',
        transactionType: summary.transactionType,
        warehouseRef: selectedWarehouse || warehouses[0]?.warehouseCode || 'HCM-MAIN',
        customerRef: selectedCustomer?.customerCode || selectedCustomer?.CustomerCode || null,
        customerName: custName,
        customerPhone: custPhone,
        shippingAddress: custAddr,
        orderDiscountAmount: Math.max(0, Number(orderDiscount) || 0),
        shippingFee: 0,
        notes: [
          `POS_FORMULA (${summary.transactionType})`,
          custIdNo ? `CCCD=${custIdNo}` : null,
        ]
          .filter(Boolean)
          .join(' | '),
        createdBy: adminUser?.username || 'cashier-pos',
        lines: computedRows.map((r) => {
          // DEF-V8-002 & DEF-V8-004: Dùng subTotalBeforeDiscount/qty làm unitPrice (tránh Double-Discount) & chuẩn hóa VAT % [0..30]
          const lineAmounts = buildOrderLinePayloadAmounts(r.calc, r.unitPrice, r.taxRate, r.lineType);
          return {
            warehouseRef: selectedWarehouse || warehouses[0]?.warehouseCode || 'HCM-MAIN',
            lineType: r.lineType,
            productRef: r.productRef,
            variantRef: r.variantRef,
            skuCode: r.skuCode,
            matchedCodeSnapshot: r.matchedCode || r.skuCode,
            productNameSnapshot: r.productName,
            unitCodeSnapshot: r.unitCode,
            baseUnitCodeSnapshot: r.baseUnitCode || r.unitCode,
            conversionFactorSnapshot: Number(r.conversionFactor || 1),
            baseQtySnapshot: Number(((r.calc.effectiveWeight || r.qty) * Number(r.conversionFactor || 1)).toFixed(6)),
            pricingModeSnapshot: r.calculationMode,
            pricingParametersJson: JSON.stringify({
              calculationMode: r.calculationMode,
              formulaCode: r.formulaCode,
              scheduleItemCode: r.scheduleItemCode,
              scheduleUnitCode: r.scheduleUnitCode,
              totalWeight: r.calc.totalWeight,
              stoneWeight: r.calc.stoneWeight,
              goldWeight: r.calc.goldWeight,
              goldPurityPercent: r.goldPurityPercent,
              laborFee: r.laborFee,
              stoneFee: r.stoneFee,
              craftFee: r.craftFee,
              prepFee: r.prepFee,
            }),
            qty: lineAmounts.qty,
            originalUnitPrice: r.unitPrice,
            unitPrice: lineAmounts.unitPrice,
            lineDiscount: lineAmounts.lineDiscount,
            taxRate: lineAmounts.taxRate,
          };
        }),
      });

      const created = orderRes?.data;
      if (!created?.orderId) {
        throw new Error(orderRes?.message || 'Máy chủ không trả về mã đơn hàng (orderId) hợp lệ.');
      }
      const recordedPayments = [];
      let changeAmt = 0;
      let autoIssueWarn = '';

      if (absSettlement > 0) {
        if (isStorePays) {
          const payRes = await orderService.recordPayment({
            orderId: created.orderId,
            paymentMethod: payoutMethod,
            paymentDirection: 'OUTBOUND',
            providerName: payoutMethod,
            expectedAmount: absSettlement,
            actualReceivedAmount: absSettlement,
            createdBy: adminUser?.username || 'cashier-pos',
          });
          recordedPayments.push({ method: payoutMethod, amount: absSettlement });
          autoIssueWarn = payRes?.data?.autoIssueWarning || '';
        } else if (paymentMethod === 'SPLIT') {
          const leg1 = Math.round(Number(splitFirstAmount) || 0);
          const leg2 = Math.max(0, absSettlement - leg1);
          if (leg1 <= 0 || leg2 <= 0) {
            throw new Error(`Đơn ${created.orderNo} đã tạo nhưng Split Payment cần Đợt 1 > 0 và < tổng thanh toán.`);
          }
          await orderService.recordPayment({
            orderId: created.orderId,
            paymentMethod: 'CASH',
            paymentDirection: 'INBOUND',
            providerName: 'POS_CASH',
            expectedAmount: leg1,
            actualReceivedAmount: leg1,
            tenderedAmount: leg1,
            createdBy: adminUser?.username || 'cashier-pos',
          });
          try {
            const pay2 = await orderService.recordPayment({
              orderId: created.orderId,
              paymentMethod: splitSecondMethod,
              paymentDirection: 'INBOUND',
              providerName: splitSecondMethod,
              expectedAmount: leg2,
              actualReceivedAmount: leg2,
              createdBy: adminUser?.username || 'cashier-pos',
            });
            autoIssueWarn = pay2?.data?.autoIssueWarning || '';
          } catch (leg2Err) {
            setRows([]);
            throw new Error(
              `Đơn ${created.orderNo} đã tạo và thu Đợt 1 (${leg1.toLocaleString('vi-VN')} ₫), nhưng Đợt 2 (${splitSecondMethod} ${leg2.toLocaleString('vi-VN')} ₫) thất bại: ${leg2Err?.message || 'Lỗi kết nối'}. Vui lòng thu nốt phần còn lại tại Danh sách đơn hàng để tránh tạo trùng đơn.`
            );
          }
          recordedPayments.push({ method: 'CASH', amount: leg1 }, { method: splitSecondMethod, amount: leg2 });
        } else {
          const payRes = await orderService.recordPayment({
            orderId: created.orderId,
            paymentMethod,
            paymentDirection: 'INBOUND',
            providerName: paymentMethod === 'CASH' ? 'POS_CASH' : paymentMethod,
            expectedAmount: absSettlement,
            actualReceivedAmount: absSettlement,
            tenderedAmount: paymentMethod === 'CASH' ? Math.max(absSettlement, Number(tenderedAmount) || absSettlement) : null,
            createdBy: adminUser?.username || 'cashier-pos',
          });
          changeAmt = Number(payRes?.data?.changeAmount || 0);
          autoIssueWarn = payRes?.data?.autoIssueWarning || '';
          recordedPayments.push({ method: paymentMethod, amount: absSettlement });
        }
      }

      playScanSuccessBeep(posSettings.enableAudio);
      speakPaymentConfirmed(absSettlement, posSettings.enableTts);

      displayChannelRef.current?.postMessage({
        type: 'ORDER_COMPLETED',
        orgCode,
        organizationId: activeOrgId || '',
        industryCode,
        orderNo: created?.orderNo,
        netSettlementAmount: summary.netSettlement,
      });

      setReceiptData({
        orgName: activeOrg?.organizationName || orgCode,
        orgAddress: activeOrg?.headquarters || '',
        orgHotline: activeOrg?.hotline || '',
        orderNo: created?.orderNo,
        createdAt: new Date().toLocaleString('vi-VN'),
        cashier: adminUser?.fullName || adminUser?.username || 'Thu ngân',
        customer: selectedCustomer,
        lines: computedRows.map((r) => ({
          id: r.id,
          lineType: r.lineType,
          productName: r.productName,
          totalWeight: r.calc.totalWeight,
          stoneWeight: r.calc.stoneWeight,
          goldWeight: r.calc.goldWeight,
          qty: r.calc.effectiveWeight,
          unitCode: r.unitCode,
          unitPrice: r.unitPrice,
          goldPurityPercent: r.goldPurityPercent,
          laborFee: r.laborFee,
          stoneFee: r.stoneFee,
          craftFee: r.craftFee,
          prepFee: r.prepFee,
          lineTotal: r.calc.lineTotal,
        })),
        subTotal: summary.saleSubTotal,
        discountTotal: summary.saleDiscount,
        taxAmount: summary.saleTax,
        grandTotal: summary.saleGrandTotal,
        buybackTotal: summary.buybackTotal,
        netSettlementAmount: summary.netSettlement,
        payments: recordedPayments,
        changeAmount: changeAmt,
      });

      setFeedback({
        type: autoIssueWarn ? 'warning' : 'success',
        text: `Hoàn tất phiếu ${created?.orderNo} (${summary.transactionType}) · ${isStorePays ? 'Cửa hàng chi trả' : 'Đã thu'} ${fmt(absSettlement)}${autoIssueWarn ? ` · Lưu ý kho: ${autoIssueWarn}` : ' · Đã tự động xuất kho POS_FORMULA!'}`,
      });
      setRows([]);
      setOrderDiscount(0);
      setTenderedAmount('');
      setSplitFirstAmount('');
    } catch (err) {
      playScanErrorBuzz(posSettings.enableAudio);
      setFeedback({ type: 'error', text: err?.message || 'Thanh toán thất bại.' });
    } finally {
      setSubmitting(false);
    }
  }, [
    computedRows,
    summary,
    paymentMethod,
    payoutMethod,
    splitFirstAmount,
    splitSecondMethod,
    tenderedAmount,
    selectedCustomer,
    activeOrgId,
    selectedWarehouse,
    warehouses,
    orderDiscount,
    adminUser,
    posSettings.enableAudio,
    posSettings.enableTts,
    orgCode,
    industryCode,
    activeOrg,
  ]);

  // Keyboard Shortcuts: F2 Focus Scan, F8 Hold, F9 Pay
  useEffect(() => {
    const onKeyDown = (e) => {
      if (e.key === 'F2') {
        e.preventDefault();
        scanInputRef.current?.focus();
      } else if (e.key === 'F8') {
        e.preventDefault();
        handleHoldCurrent();
      } else if (e.key === 'F9') {
        e.preventDefault();
        if (!submitting && computedRows.length > 0) handleCheckout();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, [handleHoldCurrent, handleCheckout, submitting, computedRows.length]);

  const filteredQuickProducts = useMemo(() => {
    const kw = scanText.trim().toLowerCase();
    const mapped = products
      .map((p) => {
        const id = p?.productId || p?.ProductId || p?.id || '';
        const name = String(p?.productName || p?.ProductName || p?.name || p?.variantName || '').trim();
        const code = String(
          p?.productCode || p?.ProductCode || p?.defaultSku || p?.DefaultSku || p?.skuCode || p?.SkuCode || p?.sku || p?.SKU || ''
        ).trim();
        const barcode = String(p?.barcode || p?.Barcode || '').trim();
        return { raw: p, id, name, code, barcode };
      })
      .filter((x) => x.name || x.code);
    if (!kw) return mapped.slice(0, 8);
    return mapped
      .filter((x) => `${x.code} ${x.name} ${x.barcode}`.toLowerCase().includes(kw))
      .slice(0, 8);
  }, [products, scanText]);

  const vietQrAmount =
    summary.netSettlement <= 0
      ? 0
      : paymentMethod === 'VIETQR'
        ? summary.netSettlement
        : paymentMethod === 'SPLIT' && splitSecondMethod === 'VIETQR'
          ? Math.max(0, summary.netSettlement - (Number(splitFirstAmount) || 0))
          : 0;

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
      {/* Top Compact Toolbar */}
      <div
        className="card"
        style={{
          padding: '0.75rem 1rem',
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          flexWrap: 'wrap',
          gap: 8,
        }}
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
          <h1 style={{ margin: 0, fontSize: '1.15rem', display: 'inline-flex', alignItems: 'center', gap: 7 }}>
            <Scale size={20} /> {t('pos.title', 'Bán hàng tại quầy (POS Grid)')}
          </h1>
          <div style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            <Warehouse size={15} />
            <select
              value={selectedWarehouse}
              onChange={(e) => setSelectedWarehouse(e.target.value)}
              style={{ fontSize: '0.82rem', padding: '0.3rem 0.5rem' }}
            >
              {warehouses.map((w) => (
                <option key={w.warehouseCode} value={w.warehouseCode}>
                  {w.warehouseCode} — {w.warehouseName}
                </option>
              ))}
            </select>
          </div>
        </div>

        <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', alignItems: 'center' }}>
          <button
            type="button"
            className="btn-secondary"
            style={{ fontSize: '0.78rem', padding: '0.32rem 0.55rem', display: 'inline-flex', alignItems: 'center', gap: 4 }}
            onClick={() => setPosSettings((p) => ({ ...p, enableAudio: !p.enableAudio }))}
            title="Bật/tắt âm thanh quét mã vạch"
          >
            {posSettings.enableAudio ? <Volume2 size={14} /> : <VolumeX size={14} />} Âm thanh
          </button>
          <a
            href={`/customer-display?org=${encodeURIComponent(orgCode)}`}
            target="_blank"
            rel="noopener noreferrer"
            className="btn-secondary"
            style={{ fontSize: '0.78rem', padding: '0.32rem 0.6rem', display: 'inline-flex', alignItems: 'center', gap: 5, textDecoration: 'none' }}
          >
            <Monitor size={14} /> Mở Màn hình Phụ ↗
          </a>
          <Link
            to="/admin/pricing/daily-schedules"
            className="btn-secondary"
            style={{ fontSize: '0.78rem', padding: '0.32rem 0.6rem', display: 'inline-flex', alignItems: 'center', gap: 5, textDecoration: 'none' }}
          >
            <Tv size={14} /> Bảng Giá Ngày
          </Link>
          <Link
            to="/admin/pricing/formulas"
            className="btn-secondary"
            style={{ fontSize: '0.78rem', padding: '0.32rem 0.6rem', display: 'inline-flex', alignItems: 'center', gap: 5, textDecoration: 'none' }}
          >
            <SlidersHorizontal size={14} /> Công thức
          </Link>
          <a
            href={`/price-board?org=${encodeURIComponent(orgCode)}`}
            target="_blank"
            rel="noopener noreferrer"
            className="btn-secondary"
            style={{ fontSize: '0.78rem', padding: '0.32rem 0.6rem', display: 'inline-flex', alignItems: 'center', gap: 5, textDecoration: 'none' }}
          >
            <ExternalLink size={14} /> TV Board
          </a>
        </div>
      </div>

      {/* Hold Orders Bar */}
      <HoldOrderTabs
        heldOrders={heldOrders}
        onHoldCurrent={handleHoldCurrent}
        onRestoreHold={handleRestoreHold}
        onDeleteHold={(id) => setHeldOrders((prev) => prev.filter((h) => h.id !== id))}
        canHoldCurrent={rows.length > 0}
      />

      {feedback && (
        <div
          className="card"
          role={feedback.type === 'error' ? 'alert' : 'status'}
          style={{
            padding: '0.6rem 0.9rem',
            borderColor: feedback.type === 'error' ? 'rgba(220,38,38,0.4)' : 'rgba(16,185,129,0.4)',
            background: feedback.type === 'error' ? 'rgba(220,38,38,0.08)' : 'rgba(16,185,129,0.08)',
            color: feedback.type === 'error' ? '#b91c1c' : '#047857',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 8,
            fontSize: '0.84rem',
          }}
        >
          <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
            {feedback.type === 'error' ? <AlertCircle size={16} /> : <CheckCircle2 size={16} />}
            {feedback.text}
          </span>
          {receiptData && (
            <button type="button" className="btn-secondary" style={{ fontSize: '0.78rem', padding: '0.25rem 0.6rem' }} onClick={() => setReceiptData({ ...receiptData })}>
              <Printer size={14} /> In lại phiếu
            </button>
          )}
        </div>
      )}

      {/* Main Split Workspace: Left = Grid-First POS (flex 1), Right = Checkout Sidebar (380px) */}
      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 1fr) 375px', gap: '0.9rem', alignItems: 'start' }}>
        {/* LEFT: Scan Bar + Quick Picks + Dynamic Inline Editable Grid */}
        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem', minWidth: 0 }}>
          <div className="card" style={{ padding: '0.75rem 0.9rem', display: 'flex', flexDirection: 'column', gap: 8 }}>
            <form onSubmit={handleScanOrSearch} style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
              {showBuybackCol && (
                <div style={{ display: 'inline-flex', borderRadius: 8, overflow: 'hidden', border: '1px solid var(--border-subtle)' }}>
                  <button
                    type="button"
                    onClick={() => setNewRowType('SALE')}
                    style={{
                      border: 'none',
                      padding: '0.4rem 0.7rem',
                      fontSize: '0.8rem',
                      fontWeight: 700,
                      cursor: 'pointer',
                      background: newRowType === 'SALE' ? 'var(--primary)' : 'transparent',
                      color: newRowType === 'SALE' ? 'var(--primary-fg)' : 'inherit',
                    }}
                  >
                    + Bán ra
                  </button>
                  <button
                    type="button"
                    onClick={() => setNewRowType('BUYBACK')}
                    style={{
                      border: 'none',
                      padding: '0.4rem 0.7rem',
                      fontSize: '0.8rem',
                      fontWeight: 700,
                      cursor: 'pointer',
                      background: newRowType === 'BUYBACK' ? '#d97706' : 'transparent',
                      color: newRowType === 'BUYBACK' ? '#fff' : 'inherit',
                    }}
                  >
                    + Thu đổi
                  </button>
                </div>
              )}

              <div style={{ flex: 1, minWidth: 220, display: 'flex', alignItems: 'center', gap: 6 }}>
                <Barcode size={18} />
                <input
                  ref={scanInputRef}
                  type="text"
                  value={scanText}
                  onChange={(e) => setScanText(e.target.value)}
                  placeholder={t('pos.search.placeholder', 'Quét mã vạch, nhập mã SKU hoặc tên sản phẩm [F2]...')}
                  style={{ ...CELL_INPUT_STYLE, flex: 1, padding: '0.45rem 0.65rem' }}
                  data-testid="formula-pos-scan-input"
                />
              </div>
              <button type="submit" className="btn-primary" style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                <Plus size={15} /> Thêm dòng
              </button>
              <button type="button" className="btn-secondary" onClick={loadPosBootstrap} title="Làm mới bảng giá & sản phẩm">
                <RefreshCw size={15} />
              </button>
            </form>

            {/* Quick pick chips from catalog */}
            <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap', alignItems: 'center' }}>
              <span className="text-muted" style={{ fontSize: '0.75rem' }}>Chọn nhanh:</span>
              {filteredQuickProducts.map((item, idx) => {
                const label = item.name && item.code
                  ? `${item.name} (${item.code})`
                  : item.name || item.code;
                const lookupKey = item.code || item.name;
                return (
                  <button
                    key={item.id || `${lookupKey}-${idx}`}
                    type="button"
                    className="btn-secondary"
                    style={{ fontSize: '0.75rem', padding: '0.22rem 0.55rem' }}
                    onClick={async () => {
                      try {
                        const hit = await catalogService.lookupByCode(lookupKey);
                        if (hit?.requiresVariantSelection) {
                          setVariantPicker({ hit, forcedQty: null });
                        } else if (hit) {
                          addHitToGrid(hit, null);
                        }
                      } catch (err) {
                        setFeedback({ type: 'error', text: err?.message || 'Không tra cứu được sản phẩm.' });
                      }
                    }}
                  >
                    {label}
                  </button>
                );
              })}
            </div>
          </div>

          {variantPicker && (
            <div className="card" style={{ padding: '0.85rem', border: '2px solid var(--primary, #2563eb)' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: 8 }}>
                <strong>Chọn biến thể cho &ldquo;{variantPicker.hit.productName}&rdquo;</strong>
                <button type="button" className="btn-secondary" onClick={() => setVariantPicker(null)}>Đóng</button>
              </div>
              <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
                {(variantPicker.hit.variants || []).map((v) => (
                  <button
                    key={v.variantId}
                    type="button"
                    className="btn-secondary"
                    onClick={() => {
                      addHitToGrid({ ...variantPicker.hit, ...v, variantId: v.variantId }, variantPicker.forcedQty);
                      setVariantPicker(null);
                      setScanText('');
                    }}
                  >
                    {v.variantName} ({v.skuCode}) — {fmt(v.scheduleSellPrice ?? v.currentPrice)}
                  </button>
                ))}
              </div>
            </div>
          )}

          {/* Grid-First Inline Editable POS Table */}
          <div className="card" style={{ padding: 0, overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%', borderCollapse: 'collapse', fontSize: '0.82rem' }}>
              <thead>
                <tr>
                  <th style={{ minWidth: 195 }}>{t('pos.item.label', 'Sản phẩm / Dịch vụ')}</th>
                  {showBuybackCol && <th style={{ width: 92 }}>Loại</th>}
                  <th style={{ minWidth: capabilities.hasWeightFormula ? 175 : 105 }}>{t('pos.qty.label', 'Số lượng')}</th>
                  <th style={{ width: 82 }}>{t('pos.unit.label', 'ĐVT')}</th>
                  <th style={{ width: 120, textAlign: 'right' }}>{t('pos.unitPrice.label', 'Đơn giá')}</th>
                  {showFeeCol && <th style={{ minWidth: 135 }}>{t('pos.fee.primary.label', 'Phụ phí')}</th>}
                  <th style={{ width: 95, textAlign: 'right' }}>{t('pos.discount.label', 'Giảm giá')}</th>
                  <th style={{ width: 125, textAlign: 'right' }}>{t('pos.lineTotal.label', 'Thành tiền')}</th>
                  <th style={{ width: 38 }} />
                </tr>
              </thead>
              <tbody>
                {computedRows.length === 0 ? (
                  <tr>
                    <td colSpan={7 + (showBuybackCol ? 1 : 0) + (showFeeCol ? 1 : 0)} style={{ textAlign: 'center', padding: '3rem 1rem' }} className="text-muted">
                      {t('pos.scan.hint', 'Quét mã vạch (F2) hoặc bấm vào sản phẩm chọn nhanh phía trên để bắt đầu bán hàng.')}
                    </td>
                  </tr>
                ) : (
                  computedRows.map((r) => {
                    const isGoldTlv = r.calculationMode === 'GOLD_TLV_PLUS_LABOR';
                    const isFresh = r.calculationMode === 'FRESH_WEIGHT_PLUS_PREP';
                    const isBuyback = r.lineType === 'BUYBACK';
                    const priceEditable = r.allowManualPriceEdit && canOverridePrice;

                    return (
                      <tr
                        key={r.id}
                        style={{
                          background: isBuyback ? 'rgba(245, 158, 11, 0.08)' : r.calc.validationError ? 'rgba(220, 38, 38, 0.06)' : undefined,
                        }}
                      >
                        <td>
                          <div style={{ fontWeight: 700 }}>{r.productName}</div>
                          <div className="text-muted" style={{ fontSize: '0.72rem' }}>
                            <code>{r.skuCode}</code>
                            {r.formulaCode ? ` · ${r.formulaCode}` : ''}
                            {r.schedulePriceSourceStatus && (
                              <span
                                style={{
                                  marginLeft: 4,
                                  color: r.schedulePriceSourceStatus === 'UPDATED_TODAY' ? '#059669' : '#b45309',
                                  fontWeight: 600,
                                }}
                              >
                                ({r.schedulePriceSourceStatus === 'UPDATED_TODAY' ? 'Giá hôm nay' : 'Kế thừa'})
                              </span>
                            )}
                          </div>
                          {dailyBoard.length > 0 && (
                            <select
                              value={r.scheduleItemCode}
                              onChange={(e) => handleScheduleChange(r.id, e.target.value)}
                              style={{ marginTop: 4, fontSize: '0.73rem', width: '100%', padding: '0.18rem 0.35rem' }}
                              title="Chọn mã bảng giá ngày áp dụng cho dòng này"
                            >
                              <option value="">— Giá sản phẩm —</option>
                              {dailyBoard.map((s) => (
                                <option key={s.itemCode} value={s.itemCode}>
                                  {s.itemCode}: {fmt(isBuyback ? s.buyPrice : s.sellPrice)}/{s.unitCode}
                                </option>
                              ))}
                            </select>
                          )}
                        </td>

                        {showBuybackCol && (
                          <td>
                            <select
                              value={r.lineType}
                              onChange={(e) => {
                                const nextType = e.target.value;
                                const s = scheduleMap[r.scheduleItemCode];
                                updateRow(r.id, {
                                  lineType: nextType,
                                  unitPrice: s ? Number(nextType === 'BUYBACK' ? s.buyPrice : s.sellPrice) : r.unitPrice,
                                  taxRate: nextType === 'BUYBACK' ? 0 : 10,
                                });
                              }}
                              style={{ ...CELL_INPUT_STYLE, fontSize: '0.76rem', fontWeight: 700, color: isBuyback ? '#b45309' : 'var(--success)' }}
                            >
                              <option value="SALE">Bán ra</option>
                              <option value="BUYBACK">Thu đổi</option>
                            </select>
                          </td>
                        )}

                        <td>
                          {isGoldTlv ? (
                            <div style={{ display: 'flex', flexDirection: 'column', gap: 4 }}>
                              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 4 }}>
                                <label style={{ fontSize: '0.7rem' }}>
                                  TLT
                                  <input
                                    type="number"
                                    step="0.001"
                                    min="0"
                                    value={r.totalWeight ?? ''}
                                    onChange={(e) => updateRow(r.id, { totalWeight: Number(e.target.value) })}
                                    style={{ ...CELL_INPUT_STYLE, width: '100%', padding: '0.2rem 0.3rem', fontSize: '0.78rem' }}
                                  />
                                </label>
                                <label style={{ fontSize: '0.7rem' }}>
                                  TLH
                                  <input
                                    type="number"
                                    step="0.001"
                                    min="0"
                                    value={r.stoneWeight ?? 0}
                                    onChange={(e) => updateRow(r.id, { stoneWeight: Number(e.target.value) })}
                                    style={{ ...CELL_INPUT_STYLE, width: '100%', padding: '0.2rem 0.3rem', fontSize: '0.78rem' }}
                                  />
                                </label>
                              </div>
                              <div style={{ fontSize: '0.75rem', fontWeight: 700, color: r.calc.validationError ? 'var(--danger)' : 'var(--primary)' }}>
                                {r.calc.validationError || `TLV = ${r.calc.goldWeight} ${r.unitCode}`}
                              </div>
                            </div>
                          ) : (
                            <input
                              type="number"
                              step={capabilities.hasWeightFormula ? '0.001' : '1'}
                              min={capabilities.hasWeightFormula ? '0.001' : '1'}
                              value={r.qty}
                              onChange={(e) => updateRow(r.id, { qty: Number(e.target.value) })}
                              style={{ ...CELL_INPUT_STYLE, width: 90, textAlign: 'right', fontWeight: 700 }}
                            />
                          )}
                        </td>

                        <td>
                          <select
                            value={r.unitCode}
                            onChange={(e) => {
                              const nextUnit = e.target.value;
                              const uMeta = (r.allowedUnits || []).find((x) => x.unitCode === nextUnit);
                              const nextFactor = Number(uMeta?.factorToBase || 1);
                              const explicitPrice = r.unitPriceMap?.[nextUnit];
                              const nextPrice =
                                explicitPrice > 0
                                  ? explicitPrice
                                  : r.calculationMode === 'FIXED_UNIT_PRICE'
                                    ? Math.round((r.baseUnitPrice || r.unitPrice) * nextFactor)
                                    : r.unitPrice;
                              updateRow(r.id, { unitCode: nextUnit, conversionFactor: nextFactor, unitPrice: nextPrice });
                            }}
                            style={{ ...CELL_INPUT_STYLE, fontSize: '0.78rem', width: 78 }}
                          >
                            {(Array.isArray(r.allowedUnits) && r.allowedUnits.length > 0
                              ? r.allowedUnits.map((u) => u.unitCode)
                              : [r.unitCode || r.baseUnitCode || 'PCS']
                            ).map((u) => (
                              <option key={u} value={u}>{u}</option>
                            ))}
                          </select>
                        </td>

                        <td style={{ textAlign: 'right' }}>
                          <input
                            type="number"
                            min="0"
                            disabled={!priceEditable}
                            value={r.unitPrice}
                            onChange={(e) => updateRow(r.id, { unitPrice: Number(e.target.value) })}
                            title={priceEditable ? 'Có thể sửa đơn giá (pricing.prices.override)' : 'Khóa đơn giá theo phân quyền'}
                            style={{ ...CELL_INPUT_STYLE, width: 112, textAlign: 'right', fontWeight: 700 }}
                          />
                          {r.scheduleUnitCode && r.scheduleUnitCode !== r.unitCode && (
                            <div className="text-muted" style={{ fontSize: '0.68rem' }}>
                              Giá/{r.scheduleUnitCode}
                            </div>
                          )}
                        </td>

                        {showFeeCol && (
                          <td>
                            {isBuyback ? (
                              <label style={{ fontSize: '0.7rem', display: 'block' }}>
                                Khấu trừ kiểm định
                                <input
                                  type="number"
                                  min="0"
                                  value={r.deductionAmount}
                                  onChange={(e) => updateRow(r.id, { deductionAmount: Number(e.target.value) })}
                                  style={{ ...CELL_INPUT_STYLE, width: '100%', padding: '0.2rem 0.35rem', textAlign: 'right' }}
                                />
                              </label>
                            ) : isFresh ? (
                              <label style={{ fontSize: '0.7rem', display: 'block' }}>
                                {t('pos.fee.primary.label', 'Phí sơ chế')}
                                <input
                                  type="number"
                                  min="0"
                                  value={r.prepFee}
                                  onChange={(e) => updateRow(r.id, { prepFee: Number(e.target.value) })}
                                  style={{ ...CELL_INPUT_STYLE, width: '100%', padding: '0.2rem 0.35rem', textAlign: 'right' }}
                                />
                              </label>
                            ) : capabilities.allowedVisibleFields.includes('StoneFee') ? (
                              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 4 }}>
                                <label style={{ fontSize: '0.68rem' }}>
                                  {t('pos.fee.primary.label', 'Phụ phí')}
                                  <input
                                    type="number"
                                    min="0"
                                    value={r.laborFee}
                                    onChange={(e) => updateRow(r.id, { laborFee: Number(e.target.value) })}
                                    style={{ ...CELL_INPUT_STYLE, width: '100%', padding: '0.18rem 0.25rem', textAlign: 'right' }}
                                  />
                                </label>
                                <label style={{ fontSize: '0.68rem' }}>
                                  {t('pos.fee.secondary.label', 'Phí bổ sung')}
                                  <input
                                    type="number"
                                    min="0"
                                    value={r.stoneFee}
                                    onChange={(e) => updateRow(r.id, { stoneFee: Number(e.target.value) })}
                                    style={{ ...CELL_INPUT_STYLE, width: '100%', padding: '0.18rem 0.25rem', textAlign: 'right' }}
                                  />
                                </label>
                              </div>
                            ) : (
                              <input
                                type="number"
                                min="0"
                                value={r.laborFee}
                                onChange={(e) => updateRow(r.id, { laborFee: Number(e.target.value) })}
                                placeholder={t('pos.fee.primary.label', 'Phụ phí')}
                                style={{ ...CELL_INPUT_STYLE, width: 110, textAlign: 'right' }}
                              />
                            )}
                          </td>
                        )}

                        <td style={{ textAlign: 'right' }}>
                          {!isBuyback && (
                            <input
                              type="number"
                              min="0"
                              value={r.lineDiscount}
                              onChange={(e) => updateRow(r.id, { lineDiscount: Number(e.target.value) })}
                              style={{ ...CELL_INPUT_STYLE, width: 86, textAlign: 'right' }}
                            />
                          )}
                        </td>

                        <td style={{ textAlign: 'right', fontWeight: 800, color: isBuyback ? '#b45309' : '#059669', whiteSpace: 'nowrap' }}>
                          {isBuyback ? `-${fmt(r.calc.lineTotal)}` : fmt(r.calc.lineTotal)}
                        </td>

                        <td>
                          <button
                            type="button"
                            className="btn-secondary"
                            style={{ padding: '0.22rem 0.35rem', color: '#dc2626' }}
                            onClick={() => setRows((prev) => prev.filter((x) => x.id !== r.id))}
                            aria-label="Xóa dòng"
                          >
                            <Trash2 size={14} />
                          </button>
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
          </div>
        </div>

        {/* RIGHT: Unified Checkout Sidebar */}
        <aside className="card" style={{ padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
          <CustomerCombobox
            selectedCustomer={selectedCustomer}
            onSelectCustomer={setSelectedCustomer}
            onNotification={(msg) => setFeedback({ type: 'success', text: msg })}
            compact
          />

          <div style={{ borderTop: '1px solid var(--border-subtle)', paddingTop: '0.75rem', display: 'flex', flexDirection: 'column', gap: 5, fontSize: '0.84rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <span className="text-muted">Tổng hàng bán ({computedRows.filter((r) => r.lineType !== 'BUYBACK').length} dòng):</span>
              <strong>{fmt(summary.saleSubTotal)}</strong>
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
              <span className="text-muted">Giảm giá đơn hàng:</span>
              <input
                type="number"
                min="0"
                value={orderDiscount}
                onChange={(e) => setOrderDiscount(Number(e.target.value))}
                style={{ ...CELL_INPUT_STYLE, width: 120, textAlign: 'right' }}
              />
            </div>
            {summary.saleTax > 0 && (
              <div style={{ display: 'flex', justifyContent: 'space-between' }}>
                <span className="text-muted">Thuế VAT:</span>
                <span>{fmt(summary.saleTax)}</span>
              </div>
            )}
            {summary.buybackTotal > 0 && (
              <div style={{ display: 'flex', justifyContent: 'space-between', color: '#b45309', fontWeight: 700 }}>
                <span>Trừ thu đổi cũ:</span>
                <span>-{fmt(summary.buybackTotal)}</span>
              </div>
            )}
            <div
              style={{
                borderTop: '2px solid var(--border-subtle)',
                paddingTop: '0.55rem',
                marginTop: '0.25rem',
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'baseline',
              }}
            >
              <strong style={{ fontSize: '0.92rem' }}>
                {summary.netSettlement < 0 ? 'CỬA HÀNG CHI TRẢ KHÁCH' : 'KHÁCH THANH TOÁN'}
              </strong>
              <span style={{ fontSize: '1.35rem', fontWeight: 900, color: summary.netSettlement < 0 ? '#d97706' : '#2563eb' }}>
                {fmt(Math.abs(summary.netSettlement))}
              </span>
            </div>
          </div>

          {/* Payment Method */}
          {summary.netSettlement < 0 ? (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
              <div style={{ fontSize: '0.8rem', fontWeight: 700, color: '#b45309' }}>Hình thức chi trả khách (OUTBOUND):</div>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
                <button
                  type="button"
                  className={payoutMethod === 'CASH_PAYOUT' ? 'btn-primary' : 'btn-secondary'}
                  onClick={() => setPayoutMethod('CASH_PAYOUT')}
                  style={{ fontSize: '0.78rem' }}
                >
                  Chi tiền mặt
                </button>
                <button
                  type="button"
                  className={payoutMethod === 'BANK_TRANSFER_OUT' ? 'btn-primary' : 'btn-secondary'}
                  onClick={() => setPayoutMethod('BANK_TRANSFER_OUT')}
                  style={{ fontSize: '0.78rem' }}
                >
                  Chuyển khoản trả
                </button>
              </div>
            </div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', gap: 8 }}>
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: 6 }}>
                {[
                  { id: 'CASH', label: 'Tiền mặt', icon: Banknote },
                  { id: 'VIETQR', label: 'VietQR', icon: CreditCard },
                  { id: 'CARD', label: 'Thẻ / POS', icon: CreditCard },
                  { id: 'SPLIT', label: 'Hỗn hợp (Split)', icon: Split },
                ].map((m) => {
                  const Icon = m.icon;
                  return (
                    <button
                      key={m.id}
                      type="button"
                      className={paymentMethod === m.id ? 'btn-primary' : 'btn-secondary'}
                      onClick={() => setPaymentMethod(m.id)}
                      style={{ fontSize: '0.78rem', display: 'inline-flex', alignItems: 'center', justifyContent: 'center', gap: 5 }}
                    >
                      <Icon size={14} /> {m.label}
                    </button>
                  );
                })}
              </div>

              {paymentMethod === 'CASH' && summary.netSettlement > 0 && (
                <div>
                  <input
                    type="number"
                    min="0"
                    placeholder={`Tiền khách đưa (>= ${Math.round(summary.netSettlement).toLocaleString('vi-VN')})`}
                    value={tenderedAmount}
                    onChange={(e) => setTenderedAmount(e.target.value)}
                    style={{ width: '100%' }}
                  />
                  {Number(tenderedAmount) > summary.netSettlement && (
                    <div style={{ fontSize: '0.8rem', color: '#059669', marginTop: 4, fontWeight: 700 }}>
                      Tiền thối lại: {fmt(Number(tenderedAmount) - summary.netSettlement)}
                    </div>
                  )}
                </div>
              )}

              {paymentMethod === 'SPLIT' && summary.netSettlement > 0 && (
                <div style={{ display: 'flex', flexDirection: 'column', gap: 6, padding: '0.55rem', borderRadius: 8, background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)' }}>
                  <label style={{ fontSize: '0.76rem' }}>
                    Đợt 1 (Tiền mặt):
                    <input
                      type="number"
                      min="0"
                      max={summary.netSettlement}
                      value={splitFirstAmount}
                      onChange={(e) => setSplitFirstAmount(e.target.value)}
                      placeholder="VD: 5000000"
                      style={{ width: '100%', marginTop: 2 }}
                    />
                  </label>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: '0.78rem' }}>
                    <span>Đợt 2 còn lại ({fmt(Math.max(0, summary.netSettlement - (Number(splitFirstAmount) || 0)))}):</span>
                    <select value={splitSecondMethod} onChange={(e) => setSplitSecondMethod(e.target.value)}>
                      <option value="VIETQR">VietQR</option>
                      <option value="CARD">Thẻ</option>
                    </select>
                  </div>
                </div>
              )}

              {vietQrAmount > 0 && (
                <VietQrPaymentBox
                  bankBin={posSettings.bankBin}
                  bankAccountNo={posSettings.bankAccountNo}
                  bankAccountName={posSettings.bankAccountName}
                  amount={vietQrAmount}
                  addInfo={`POS ${orgCode}`}
                  size={170}
                  compact
                />
              )}
            </div>
          )}

          <button
            type="button"
            className="btn-primary"
            disabled={submitting || computedRows.length === 0 || summary.hasErrors}
            onClick={handleCheckout}
            style={{ width: '100%', padding: '0.75rem', fontSize: '0.96rem', fontWeight: 800 }}
            data-testid="formula-pos-checkout-btn"
          >
            {submitting
              ? 'Đang hạch toán & xuất kho...'
              : summary.netSettlement < 0
                ? `Xác nhận Chi trả khách (F9) · ${fmt(Math.abs(summary.netSettlement))}`
                : `Thu tiền & Xuất kho (F9) · ${fmt(summary.netSettlement)}`}
          </button>
        </aside>
      </div>

      <ReceiptPrintModal
        isOpen={Boolean(receiptData)}
        onClose={() => setReceiptData(null)}
        receiptData={receiptData}
        industryCode={industryCode}
      />
    </div>
  );
}
