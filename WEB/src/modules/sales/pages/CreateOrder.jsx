import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  AlertCircle,
  Banknote,
  Barcode,
  CheckCircle,
  CreditCard,
  LayoutGrid,
  Minus,
  Monitor,
  Package,
  Plus,
  Printer,
  QrCode,
  Search,
  ShieldCheck,
  ShoppingCart,
  Split,
  Table2,
  Trash2,
  User,
  UserPlus,
  Volume2,
  VolumeX,
  Warehouse,
} from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { inventoryService } from '../../../services/inventoryService';
import { orderService } from '../../../services/orderService';
import { crmService } from '../../../services/crmService';
import { settingsService } from '../../../services/settingsService';
import { useAppearance } from '../../../context/AppearanceContext';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { parseScaleEan13 } from '../../../utils/scaleBarcodeParser';
import { getIndustryCapabilities } from '../../../config/industryCapabilities';
import { playScanErrorBuzz, playScanSuccessBeep, speakPaymentConfirmed } from '../../../utils/posAudioFeedback';
import CccdQrScannerModal from '../../../components/pos/CccdQrScannerModal';
import HoldOrderTabs from '../../../components/pos/HoldOrderTabs';
import VietQrPaymentBox from '../../../components/pos/VietQrPaymentBox';
import ReceiptPrintModal from '../../../components/pos/ReceiptPrintModal';
import CustomerCombobox from '../../../components/pos/CustomerCombobox';
import { POS_DISPLAY_CHANNEL_NAME } from './CustomerDisplayPage';
import './POS.css';

const WARRANTY_INDUSTRIES = new Set(['IND-MOBILE', 'IND-PC', 'IND-APPLIANCE', 'IND-JEWELRY']);

const WARRANTY_META = {
  'IND-MOBILE': { label: 'Điện thoại / Máy tính bảng', serialLabel: 'Số IMEI / Serial *', defaultMonths: 12, requireIdCard: false },
  'IND-PC': { label: 'Laptop / PC / Linh kiện', serialLabel: 'Serial Number (S/N) *', defaultMonths: 24, requireIdCard: false },
  'IND-APPLIANCE': { label: 'Điện máy / Điện lạnh', serialLabel: 'Số máy (Serial) *', defaultMonths: 24, requireIdCard: false, requireAddress: true },
  'IND-JEWELRY': { label: 'Vàng bạc / Đá quý', serialLabel: 'Số giấy kiểm định GIA / Mã tem vàng *', defaultMonths: 0, requireIdCard: true },
};

function CreateOrder() {
  const { isFeatureEnabled } = useAppearance();
  const { activeOrg, activeOrgId, adminUser, hasPermission } = useTenantAuth();
  const canViewCost = hasPermission('pricing.cost.view');
  const canOverrideBelowCost = hasPermission('pricing.below_cost.override');
  const canOverridePrice = hasPermission('pricing.prices.override') || hasPermission('pricing.prices.manage');
  const holdStorageKey = `erp_pos_hold_orders_${activeOrgId || 'default'}_retail`;
  const searchInputRef = useRef(null);
  const displayChannelRef = useRef(null);

  const orgIndustries = useMemo(
    () => [
      { code: 'ALL', label: `Tất cả (${(activeOrg?.industries || []).length} ngành)` },
      ...(activeOrg?.industries || []).map((i) => ({ code: i.industryCode, label: i.industryName })),
    ],
    [activeOrg]
  );

  const [products, setProducts] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [selectedWarehouseCode, setSelectedWarehouseCode] = useState('');
  const [stockByVariant, setStockByVariant] = useState({});
  const [stockBySku, setStockBySku] = useState({});
  const [selectedIndustry, setSelectedIndustry] = useState('ALL');
  const [search, setSearch] = useState('');

  // Chế độ khách hàng: GUEST (khách lẻ) | NAMED (khách hàng đích danh từ CRM / bảo hành)
  const [customerMode, setCustomerMode] = useState('GUEST');
  const [, setCrmCustomers] = useState([]);
  const [customerGroups, setCustomerGroups] = useState([]);
  const [selectedCustomer, setSelectedCustomer] = useState(null);
  const [showQuickCreateCust, setShowQuickCreateCust] = useState(false);
  const [creatingCust, setCreatingCust] = useState(false);

  const [customerName, setCustomerName] = useState('Khách lẻ tại quầy');
  const [customerPhone, setCustomerPhone] = useState('');
  const [customerEmail, setCustomerEmail] = useState('');
  const [customerIdentityNo, setCustomerIdentityNo] = useState('');
  const [customerAddress, setCustomerAddress] = useState('');
  const [customerGroupId, setCustomerGroupId] = useState('');

  const [promoCode, setPromoCode] = useState('');
  const [orderDiscount, setOrderDiscount] = useState(0);
  const [belowCostPolicy, setBelowCostPolicy] = useState('ALLOW_WITH_WARNING');
  const [belowCostReason, setBelowCostReason] = useState('');
  const [paymentMethod, setPaymentMethod] = useState('CASH'); // CASH | VIETQR | CARD | SPLIT
  const [splitSecondMethod, setSplitSecondMethod] = useState('VIETQR');
  const [splitFirstAmount, setSplitFirstAmount] = useState('');
  const [tenderedAmount, setTenderedAmount] = useState('');
  const [viewMode, setViewMode] = useState('TILE'); // TILE | GRID
  const [showCccdModal, setShowCccdModal] = useState(false);
  const [receiptData, setReceiptData] = useState(null);
  const [posSettings, setPosSettings] = useState({
    scalePrefix: '20',
    scalePluLength: 5,
    scaleWeightDivisor: 1000,
    enableAudio: true,
    bankBin: '970436',
    bankAccountNo: '',
    bankAccountName: '',
  });
  const [heldOrders, setHeldOrders] = useState(() => {
    try {
      const raw = localStorage.getItem(`erp_pos_hold_orders_${activeOrgId || 'default'}_retail`);
      return raw ? JSON.parse(raw) : [];
    } catch {
      return [];
    }
  });
  const [cart, setCart] = useState([]);
  const [variantChoiceModal, setVariantChoiceModal] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const [resultMsg, setResultMsg] = useState(null);

  const loadPosData = useCallback(async () => {
    try {
      const [prodsPaged, balances, whList, custPaged, grpList, effectiveSettings] = await Promise.all([
        catalogService.getProductsPaged({ page: 1, pageSize: 100 }),
        inventoryService.getAllBalances().catch(() => []),
        inventoryService.getWarehouses().catch(() => []),
        crmService.getCustomers('', 1, 100).catch(() => ({ items: [] })),
        crmService.getCustomerGroups(false).catch(() => []),
        settingsService.getEffective().catch(() => []),
      ]);

      const settingMap = {};
      (Array.isArray(effectiveSettings) ? effectiveSettings : []).forEach((s) => {
        const k = String(s.settingKey ?? s.SettingKey ?? '').toLowerCase();
        const v = s.value ?? s.Value ?? s.effectiveValue ?? '';
        if (k) settingMap[k] = String(v);
      });
      if (settingMap['pricing.belowcostpolicy']) {
        setBelowCostPolicy(settingMap['pricing.belowcostpolicy'].toUpperCase());
      }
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

      const rawList = Array.isArray(prodsPaged?.items) ? prodsPaged.items : [];
      const prodList = rawList.filter((p) => {
        const role = String(p.itemRole || p.ItemRole || 'FINISHED_GOOD').toUpperCase();
        return role !== 'RAW_MATERIAL' && role !== 'PACKAGING' && (p.allowRetailPos ?? p.AllowRetailPos ?? true);
      });
      setProducts(prodList);

      const normWh = (Array.isArray(whList) ? whList : []).map((w) => ({
        warehouseId: w.warehouseId || w.WarehouseId,
        warehouseCode: w.warehouseCode || w.WarehouseCode,
        warehouseName: w.warehouseName || w.WarehouseName,
      }));
      setWarehouses(normWh);

      // Lập map tồn kho thật theo từng (VariantRef -> danh sách kho có tồn) & (SKU -> tổng tồn + kho tốt nhất)
      const byVar = {};
      const bySku = {};
      (balances || []).forEach((b) => {
        const whRef = b.warehouseRef || b.WarehouseRef || '';
        const varRef = (b.variantRef || b.VariantRef || '').toLowerCase();
        const sku = (b.skuCode || b.SkuCode || '').toUpperCase();
        const avail = Number(b.qtyAvailable ?? b.QtyAvailable ?? 0);

        if (varRef) {
          if (!byVar[varRef]) byVar[varRef] = { total: 0, warehouses: {} };
          byVar[varRef].total += avail;
          byVar[varRef].warehouses[whRef] = (byVar[varRef].warehouses[whRef] || 0) + avail;
        }
        if (sku) {
          if (!bySku[sku]) bySku[sku] = { total: 0, warehouses: {} };
          bySku[sku].total += avail;
          bySku[sku].warehouses[whRef] = (bySku[sku].warehouses[whRef] || 0) + avail;
        }
      });
      setStockByVariant(byVar);
      setStockBySku(bySku);

      if (normWh.length > 0) {
        setSelectedWarehouseCode((prev) =>
          normWh.some((w) => w.warehouseCode === prev) ? prev : normWh[0].warehouseCode
        );
      } else if (balances?.length > 0) {
        setSelectedWarehouseCode(balances[0].warehouseRef || balances[0].WarehouseRef || '');
      }

      const normCusts = (custPaged?.items || []).map((c) => ({
        customerId: c.customerId || c.CustomerId,
        customerCode: c.customerCode || c.CustomerCode,
        fullName: c.fullName || c.FullName,
        phone: c.phone || c.Phone || '',
        email: c.email || c.Email || '',
        identityNo: c.identityNo || c.IdentityNo || '',
        addressLine: c.addressLine || c.AddressLine || '',
        groupId: c.groupId || c.GroupId || '',
        groupName: c.groupName || c.GroupName || 'Khách lẻ',
        discountPercent: Number(c.discountPercent ?? c.DiscountPercent ?? 0),
        pointBalance: Number(c.pointBalance ?? c.PointBalance ?? 0),
      }));
      setCrmCustomers(normCusts);

      const normGrps = (Array.isArray(grpList) ? grpList : []).map((g) => ({
        groupId: g.groupId || g.GroupId,
        groupCode: g.groupCode || g.GroupCode,
        groupName: g.groupName || g.GroupName,
      }));
      setCustomerGroups(normGrps);
      if (normGrps.length > 0) {
        setCustomerGroupId((prev) => prev || normGrps[0].groupId);
      }
    } catch {
      // keep existing state
    }
  }, []);

  useEffect(() => {
    loadPosData();
  }, [loadPosData, activeOrgId]);

  useEffect(() => {
    try {
      localStorage.setItem(holdStorageKey, JSON.stringify(heldOrders));
    } catch {
      // ignore quota
    }
  }, [holdStorageKey, heldOrders]);

  useEffect(() => {
    if (typeof BroadcastChannel === 'undefined') return undefined;
    const ch = new BroadcastChannel(POS_DISPLAY_CHANNEL_NAME);
    displayChannelRef.current = ch;
    return () => {
      ch.close();
      displayChannelRef.current = null;
    };
  }, []);

  // Xác định đơn hàng có thuộc nhóm ngành yêu cầu thông tin khách mua + bảo hành/đổi trả chuẩn không
  const activeWarrantyIndustries = useMemo(() => {
    const set = new Set();
    if (activeOrg?.primaryIndustryCode && WARRANTY_INDUSTRIES.has(activeOrg.primaryIndustryCode)) {
      set.add(activeOrg.primaryIndustryCode);
    }
    cart.forEach((item) => {
      if (item.industryCode && WARRANTY_INDUSTRIES.has(item.industryCode)) {
        set.add(item.industryCode);
      }
    });
    return Array.from(set);
  }, [activeOrg?.primaryIndustryCode, cart]);

  const requiresStrictBuyerInfo = activeWarrantyIndustries.length > 0;
  const requiresIdCard = activeWarrantyIndustries.includes('IND-JEWELRY');
  const requiresAddress = activeWarrantyIndustries.includes('IND-APPLIANCE');

  const getProductStockInfo = useCallback(
    (p) => {
      const varRef = (p.defaultVariantId || p.DefaultVariantId || p.variantId || p.VariantId || '').toLowerCase();
      const sku = (p.sku || p.SKU || p.productCode || p.ProductCode || '').toUpperCase();
      const entry = (varRef && stockByVariant[varRef]) || (sku && stockBySku[sku]) || null;

      if (!entry) {
        return { qtyAtSelected: 0, totalQty: 0, bestWarehouse: selectedWarehouseCode || warehouses[0]?.warehouseCode || '' };
      }

      const whEntries = Object.entries(entry.warehouses).sort((a, b) => b[1] - a[1]);
      const qtyAtSelected = selectedWarehouseCode ? (entry.warehouses[selectedWarehouseCode] ?? 0) : entry.total;
      const bestWh = qtyAtSelected > 0 ? selectedWarehouseCode : (whEntries[0]?.[0] || selectedWarehouseCode || '');
      return {
        qtyAtSelected,
        totalQty: entry.total,
        bestWarehouse: bestWh,
        bestWarehouseQty: bestWh ? (entry.warehouses[bestWh] ?? 0) : 0,
      };
    },
    [stockByVariant, stockBySku, selectedWarehouseCode, warehouses]
  );

  const filteredProducts = useMemo(() => {
    const kw = search.trim().toLowerCase();
    return products.filter((p) => {
      const indCode = p.industryCode || p.IndustryCode || '';
      const name = (p.productName || p.ProductName || '').toLowerCase();
      const sku = (p.sku || p.SKU || p.productCode || p.ProductCode || '').toLowerCase();
      const barcode = (p.barcode || p.Barcode || '').toLowerCase();
      const matchInd = selectedIndustry === 'ALL' || indCode === selectedIndustry;
      const matchKw = !kw || name.includes(kw) || sku.includes(kw) || barcode.includes(kw);
      return matchInd && matchKw;
    });
  }, [products, selectedIndustry, search]);

  const addProductToCart = (p, forcedQty = 1) => {
    const productId = p.productId || p.ProductId;
    const sku = p.skuCode || p.SkuCode || p.sku || p.SKU || p.productCode || p.ProductCode;
    const variantRef = p.variantId || p.VariantId || p.defaultVariantId || p.DefaultVariantId || '';
    if (!productId || !variantRef) {
      setResultMsg({
        type: 'error',
        text: `Không thể thêm "${p.productName || p.ProductName || sku}" do thiếu định danh biến thể (VariantRef). Hãy chọn biến thể cụ thể.`,
      });
      return;
    }
    const lifecycle = String(p.lifecycleStatus || p.LifecycleStatus || 'ACTIVE').toUpperCase();
    const statusReason = p.statusReason || p.StatusReason || '';
    if (lifecycle !== 'ACTIVE' || p.isSellable === false || p.IsSellable === false) {
      const reasonMap = {
        INCOMING_HOLD: 'Hàng mới nhập / đang giữ chờ mở bán (INCOMING_HOLD). Cần duyệt mở bán (ACTIVE) trong Danh mục sản phẩm trước khi lập hóa đơn.',
        DRAFT: 'Sản phẩm đang ở trạng thái Nháp (DRAFT), chưa được phép giao dịch.',
        SUSPENDED: 'Sản phẩm đang bị tạm ngưng kinh doanh (SUSPENDED).',
        DISCONTINUED: 'Sản phẩm đã ngừng kinh doanh vĩnh viễn (DISCONTINUED).',
      };
      const detail = reasonMap[lifecycle] || 'Sản phẩm hiện đang tạm ngưng bán tại chi nhánh này.';
      setResultMsg({
        type: 'error',
        text: `Không thể thêm "${p.variantName || p.productName || sku}": ${detail}${statusReason ? ` (Lý do: ${statusReason})` : ''}`,
      });
      return;
    }
    const price = Number(p.currentPrice ?? p.CurrentPrice ?? p.minPrice ?? p.MinPrice ?? 0);
    const name = p.variantName || p.VariantName || p.productName || p.ProductName;
    const indCode = p.industryCode || p.IndustryCode || activeOrg?.primaryIndustryCode || '';
    const stockInfo = getProductStockInfo(p);

    if (stockInfo.totalQty <= 0) {
      setResultMsg({
        type: 'error',
        text: `Sản phẩm "${name}" (${sku}) hiện đã hết tồn kho khả dụng (0) trong các kho của ${activeOrg?.organizationCode || 'cửa hàng'}. Hãy lập Phiếu Nhập kho (GRN) trước.`,
      });
      return;
    }

    const chosenWarehouse = p.branchWarehouseRef || stockInfo.bestWarehouse || selectedWarehouseCode || warehouses[0]?.warehouseCode;
    const availableInChosen = stockInfo.bestWarehouseQty || stockInfo.totalQty;
    const baseUnit = p.baseUnitCode || p.BaseUnitCode || 'PCS';
    const matchedCode = p.matchedCode || sku;
    const matchedScope = p.matchedScope || 'ORGANIZATION';
    const pricingMode = p.pricingMode || 'FIXED';

    setCart((prev) => {
      const idx = prev.findIndex((x) => x.variantRef === variantRef);
      if (idx >= 0) {
        const nextQty = Number((prev[idx].qty + forcedQty).toFixed(3));
        if (nextQty > availableInChosen) {
          setResultMsg({
            type: 'error',
            text: `Kho ${chosenWarehouse} chỉ còn ${availableInChosen} sản phẩm cho SKU ${sku}.`,
          });
          return prev;
        }
        const copy = [...prev];
        copy[idx] = { ...copy[idx], qty: nextQty };
        return copy;
      }
      return [
        ...prev,
        {
          productRef: productId,
          variantRef,
          skuCode: sku,
          matchedCode,
          matchedScope,
          pricingMode,
          name,
          industryCode: indCode,
          unitCode: baseUnit,
          baseUnitCode: baseUnit,
          conversionFactor: 1,
          allowedUnits: [{ unitCode: baseUnit, factorToBase: 1 }],
          unitPriceMap: {},
          baseUnitPrice: price,
          warehouseRef: chosenWarehouse,
          availableQty: availableInChosen,
          taxRate: Number(p.defaultVatRate ?? p.DefaultVatRate ?? 10),
          originalPrice: price,
          price,
          lineDiscount: 0,
          minSellingPrice: null,
          estimatedCost: null,
          isBelowFloorPrice: false,
          priceSource: 'ORG_DEFAULT',
          qty: forcedQty,
          serialOrCert: '',
          warrantyMonths: WARRANTY_META[indCode]?.defaultMonths ?? 12,
        },
      ];
    });
    playScanSuccessBeep(posSettings.enableAudio);
    setResultMsg(null);

    // DEF-V7-002 + V8.0: Gọi đúng catalogService.resolvePrice để lấy giá hiệu lực, giá sàn & cờ Margin Guard
    if (productId) {
      catalogService.getAllowedUnits(productId, { organizationId: activeOrgId }).then((uInfo) => {
        const list = Array.isArray(uInfo?.allowedUnits) ? uInfo.allowedUnits : [];
        if (list.length === 0) return;
        const priceMap = {};
        (Array.isArray(uInfo?.unitPrices) ? uInfo.unitPrices : []).forEach((up) => {
          const c = String(up.unitCode || up.UnitCode || '').toUpperCase();
          if (c) priceMap[c] = Number(up.sellingPrice ?? up.SellingPrice ?? 0);
        });
        setCart((prev) =>
          prev.map((item) =>
            item.variantRef === variantRef ? { ...item, allowedUnits: list, unitPriceMap: priceMap } : item
          )
        );
      }).catch(() => {});
    }

    catalogService
      .resolvePrice({
        variantId: variantRef,
        branchCode: chosenWarehouse || null,
        channel: 'POS',
        customerGroupCode: selectedCustomer?.groupCode || null,
      })
      .then((resolved) => {
        if (!resolved) return;
        const effPrice = Number(resolved.effectivePrice ?? resolved.EffectivePrice ?? 0);
        const minP = resolved.minSellingPrice ?? resolved.MinSellingPrice ?? null;
        const serverCost = canViewCost
          ? Number(resolved.nextFifoCost ?? resolved.NextFifoCost ?? resolved.latestCost ?? resolved.LatestCost ?? resolved.avgCost ?? resolved.AvgCost ?? 0)
          : null;
        const belowFlag = Boolean(resolved.isBelowFloorPrice ?? resolved.IsBelowFloorPrice ?? false);
        const src = resolved.priceSource ?? resolved.PriceSource ?? 'ORG_DEFAULT';

        setCart((prev) =>
          prev.map((item) =>
            item.variantRef === variantRef
              ? {
                  ...item,
                  price: effPrice > 0 ? effPrice : item.price,
                  minSellingPrice: minP !== null && minP !== undefined ? Number(minP) : item.minSellingPrice,
                  estimatedCost: serverCost && serverCost > 0 ? serverCost : item.estimatedCost,
                  isBelowFloorPrice: belowFlag,
                  priceSource: src,
                }
              : item
          )
        );
      })
      .catch(() => {
        /* Fallback giá niêm yết hiện tại nếu ProductService resolve-price không khả dụng */
      });
  };

  const handleBarcodeEnter = async (e) => {
    if (e.key !== 'Enter' || !search.trim()) return;
    e.preventDefault();
    const scannedCode = search.trim();
    const scaleParsed = parseScaleEan13(scannedCode, {
      prefix: posSettings.scalePrefix,
      pluLength: posSettings.scalePluLength,
      weightDivisor: posSettings.scaleWeightDivisor,
    });
    const lookupCodes = scaleParsed.isScaleBarcode
      ? [scaleParsed.pluCode, scaleParsed.pluTrimmed, scannedCode]
      : [scannedCode];

    let hit = null;
    let lastErr = null;
    for (const code of lookupCodes) {
      try {
        hit = await catalogService.lookupByCode(code);
        if (hit) break;
      } catch (err) {
        lastErr = err;
        if (err?.errorCode === 'ERR_AMBIGUOUS_CODE' || err?.status === 403) break;
      }
    }

    if (!hit) {
      playScanErrorBuzz(posSettings.enableAudio);
      setResultMsg({ type: 'error', text: lastErr?.message || `Không tìm thấy sản phẩm với mã "${scannedCode}".` });
      return;
    }

    if (hit.requiresVariantSelection || hit.resolutionStatus === 'REQUIRES_VARIANT_SELECTION') {
      setVariantChoiceModal(hit);
      setResultMsg({
        type: 'info',
        text: `Mã "${scannedCode}" khớp sản phẩm "${hit.productName}" có ${hit.variants?.length || 0} biến thể — vui lòng chọn đúng biến thể.`,
      });
      return;
    }

    addProductToCart(hit, scaleParsed.isScaleBarcode ? scaleParsed.weight : 1);
    setSearch('');
    setResultMsg({
      type: 'success',
      text: `Đã quét mã [${hit.matchedScope === 'BRANCH' ? 'MÃ CHI NHÁNH' : 'MÃ CHUNG'}]: ${hit.variantName || hit.productName || hit.skuCode}${scaleParsed.isScaleBarcode ? ` (Tem cân: ${scaleParsed.weight} ${scaleParsed.unitCode})` : ''}`,
    });
  };

  const updateQty = (variantRef, delta) => {
    setCart((prev) =>
      prev
        .map((item) => {
          if (item.variantRef !== variantRef) return item;
          const nextQty = item.qty + delta;
          if (delta > 0 && item.availableQty && nextQty > item.availableQty) {
            setResultMsg({ type: 'error', text: `Vượt quá tồn kho khả dụng (${item.availableQty}) tại kho ${item.warehouseRef}.` });
            return item;
          }
          return { ...item, qty: nextQty };
        })
        .filter((item) => item.qty > 0)
    );
  };

  const updateCartField = (variantRef, field, value) => {
    setCart((prev) => prev.map((item) => (item.variantRef === variantRef ? { ...item, [field]: value } : item)));
  };

  const selectCrmCustomer = (c) => {
    setSelectedCustomer(c);
    setCustomerMode('NAMED');
    setCustomerName(c.fullName);
    setCustomerPhone(c.phone || '');
    setCustomerEmail(c.email || '');
    setCustomerIdentityNo(c.identityNo || '');
    setCustomerAddress(c.addressLine || '');
    setShowQuickCreateCust(false);
  };

  const switchToGuest = () => {
    setCustomerMode('GUEST');
    setSelectedCustomer(null);
    setCustomerName('Khách lẻ tại quầy');
    setCustomerPhone('');
    setCustomerEmail('');
    setCustomerIdentityNo('');
    setCustomerAddress('');
    setShowQuickCreateCust(false);
  };

  const handleQuickCreateCustomer = async () => {
    if (!customerName.trim() || !customerPhone.trim()) {
      setResultMsg({ type: 'error', text: 'Nhập tối thiểu Họ tên và Số điện thoại để tạo nhanh hồ sơ khách hàng CRM.' });
      return;
    }
    setCreatingCust(true);
    setResultMsg(null);
    try {
      const code = `KH-${String(Date.now()).slice(-5)}`;
      const res = await crmService.createCustomer({
        customerCode: code,
        fullName: customerName.trim(),
        phone: customerPhone.trim(),
        email: customerEmail.trim() || null,
        identityNo: customerIdentityNo.trim() || null,
        addressLine: customerAddress.trim() || null,
        groupId: customerGroupId || null,
        customerType: 'INDIVIDUAL',
      });
      const newCust = {
        customerId: res?.data?.customerId || code,
        customerCode: code,
        fullName: customerName.trim(),
        phone: customerPhone.trim(),
        email: customerEmail.trim(),
        identityNo: customerIdentityNo.trim(),
        addressLine: customerAddress.trim(),
        groupName: customerGroups.find((g) => g.groupId === customerGroupId)?.groupName || 'Khách lẻ',
        pointBalance: 0,
      };
      setCrmCustomers((prev) => [newCust, ...prev]);
      setSelectedCustomer(newCust);
      setCustomerMode('NAMED');
      setShowQuickCreateCust(false);
      setResultMsg({ type: 'success', text: `Đã lưu khách hàng mới ${code} — ${newCust.fullName} vào CRM.` });
    } catch (err) {
      setResultMsg({ type: 'error', text: err.message || 'Không thể tạo nhanh khách hàng trên CrmService.' });
    } finally {
      setCreatingCust(false);
    }
  };

  const subtotal = cart.reduce((acc, item) => acc + Math.max(0, item.price * item.qty - (Number(item.lineDiscount) || 0)), 0);
  const lineDiscountTotal = cart.reduce((acc, item) => acc + (Number(item.lineDiscount) || 0), 0);
  const effectiveDiscount = Math.min(Math.max(0, Number(orderDiscount) || 0), subtotal);
  const tax = cart.reduce((acc, item) => {
    const lineGross = Math.max(0, item.price * item.qty - (Number(item.lineDiscount) || 0));
    const allocDisc = subtotal > 0 ? (effectiveDiscount * lineGross) / subtotal : 0;
    return acc + Math.max(0, lineGross - allocDisc) * (item.taxRate / 100);
  }, 0);
  const grandTotal = Math.round(subtotal - effectiveDiscount + tax);
  const changeAmount =
    paymentMethod === 'CASH' && Number(tenderedAmount) >= grandTotal
      ? Number(tenderedAmount) - grandTotal
      : 0;
  const vietQrAmount =
    grandTotal <= 0
      ? 0
      : paymentMethod === 'VIETQR'
        ? grandTotal
        : paymentMethod === 'SPLIT' && splitSecondMethod === 'VIETQR'
          ? Math.max(0, grandTotal - (Number(splitFirstAmount) || 0))
          : 0;

  // Broadcast live cart to Dual-purpose Customer Display (B3 — 0 cost fields!)
  useEffect(() => {
    if (!displayChannelRef.current) return;
    const orgCode = activeOrg?.organizationCode || 'ORG-MAIN';
    const organizationId = activeOrg?.organizationId || '';
    const industryCode = activeOrg?.primaryIndustryCode || '';
    if (cart.length === 0) {
      displayChannelRef.current.postMessage({ type: 'IDLE', orgCode, organizationId, industryCode });
      return;
    }
    displayChannelRef.current.postMessage({
      type: vietQrAmount > 0 ? 'PAYMENT_QR' : 'CART_UPDATE',
      orgCode,
      organizationId,
      industryCode,
      orgName: activeOrg?.organizationName || orgCode,
      customerName: customerName || 'Khách lẻ',
      items: cart.map((i) => ({
        id: i.variantRef,
        name: i.name,
        qty: i.qty,
        unitCode: i.unitCode,
        unitPrice: i.price,
        lineType: 'SALE',
        lineTotal: Math.max(0, i.price * i.qty - (Number(i.lineDiscount) || 0)),
      })),
      subTotal: subtotal,
      discountTotal: effectiveDiscount + lineDiscountTotal,
      taxAmount: Math.round(tax),
      buybackTotal: 0,
      netSettlementAmount: grandTotal,
      vietQr:
        vietQrAmount > 0 && posSettings.bankAccountNo
          ? {
              bankBin: posSettings.bankBin,
              bankAccountNo: posSettings.bankAccountNo,
              bankAccountName: posSettings.bankAccountName,
              amount: vietQrAmount,
              addInfo: `POS ${orgCode}`,
            }
          : null,
    });
  }, [cart, subtotal, effectiveDiscount, lineDiscountTotal, tax, grandTotal, vietQrAmount, activeOrg, customerName, posSettings]);

  const handleHoldCurrent = useCallback(() => {
    if (cart.length === 0 || heldOrders.length >= 5) return;
    const entry = {
      id: `hold-${Date.now()}`,
      label: `${customerName || 'Khách lẻ'} (${cart.length} món)`,
      itemCount: cart.length,
      cart,
      customerName,
      customerPhone,
      customerIdentityNo,
      selectedCustomer,
      orderDiscount,
    };
    setHeldOrders((prev) => [...prev, entry]);
    setCart([]);
    setOrderDiscount(0);
    setResultMsg({ type: 'success', text: `Đã lưu tạm đơn: ${entry.label}` });
  }, [cart, heldOrders.length, customerName, customerPhone, customerIdentityNo, selectedCustomer, orderDiscount]);

  const handleRestoreHold = (holdId) => {
    const target = heldOrders.find((h) => h.id === holdId);
    if (!target) return;
    setCart(target.cart || []);
    setCustomerName(target.customerName || 'Khách lẻ tại quầy');
    setCustomerPhone(target.customerPhone || '');
    setCustomerIdentityNo(target.customerIdentityNo || '');
    setSelectedCustomer(target.selectedCustomer || null);
    setOrderDiscount(target.orderDiscount || 0);
    setHeldOrders((prev) => prev.filter((h) => h.id !== holdId));
  };

  // DEF-V7-002: Đánh giá cảnh báo Margin Guard trên giỏ hàng POS (tôn trọng BR-06: không lộ giá vốn thô cho Cashier)
  const marginGuardAlerts = useMemo(() => {
    const alerts = [];
    cart.forEach((item) => {
      const lineGross = item.price * item.qty;
      const allocDisc = subtotal > 0 ? (effectiveDiscount * lineGross) / subtotal : 0;
      const netUnitPrice = item.qty > 0 ? (lineGross - allocDisc) / item.qty : item.price;
      const belowMin = item.minSellingPrice != null && item.minSellingPrice > 0 && netUnitPrice < item.minSellingPrice;
      const belowCost = canViewCost && item.estimatedCost != null && item.estimatedCost > 0 && netUnitPrice < item.estimatedCost;
      if (belowMin || belowCost || item.isBelowFloorPrice) {
        alerts.push({
          skuCode: item.skuCode,
          name: item.name,
          netUnitPrice,
          minSellingPrice: item.minSellingPrice,
          estimatedCost: canViewCost ? item.estimatedCost : null,
        });
      }
    });
    return alerts;
  }, [cart, subtotal, effectiveDiscount, canViewCost]);

  const hasMarginViolation = marginGuardAlerts.length > 0;
  const requiresApprovalReason = hasMarginViolation && belowCostPolicy === 'REQUIRE_MANAGER_APPROVAL';
  const isBlockedByPolicy = hasMarginViolation && belowCostPolicy === 'BLOCK';

  const handleCheckout = async () => {
    if (cart.length === 0) {
      setResultMsg({ type: 'error', text: 'Vui lòng chọn ít nhất 1 mặt hàng trước khi thu tiền.' });
      return;
    }

    // Kiểm tra bắt buộc thông tin khách mua + IMEI/Serial/Kiểm định với 4 ngành giá trị cao
    if (requiresStrictBuyerInfo || customerMode === 'NAMED') {
      const cleanName = customerName.trim();
      const cleanPhone = customerPhone.replace(/\s+/g, '');
      if (!cleanName || cleanName.toLowerCase().includes('khách lẻ')) {
        setResultMsg({
          type: 'error',
          text: 'Ngành hàng bảo hành/đổi trả (Điện thoại, Laptop/PC, Điện máy, Vàng bạc) hoặc bán khách đích danh bắt buộc nhập Họ tên thật của người mua.',
        });
        return;
      }
      if (!/^0\d{8,10}$/.test(cleanPhone)) {
        setResultMsg({
          type: 'error',
          text: 'Vui lòng nhập Số điện thoại khách mua hợp lệ (9–11 chữ số, bắt đầu bằng 0) để kích hoạt bảo hành & tra cứu đổi trả.',
        });
        return;
      }
      if (requiresIdCard && !customerIdentityNo.trim()) {
        setResultMsg({
          type: 'error',
          text: 'Ngành Vàng bạc / Đá quý bắt buộc nhập Số CCCD / CMND của người mua theo quy định hóa đơn & thu đổi.',
        });
        return;
      }
      if (requiresAddress && !customerAddress.trim()) {
        setResultMsg({
          type: 'error',
          text: 'Ngành Điện máy / Điện lạnh cần Địa chỉ lắp đặt & bảo hành tại nhà của khách hàng.',
        });
        return;
      }
      const missingSerialItem = cart.find(
        (item) => WARRANTY_INDUSTRIES.has(item.industryCode) && !item.serialOrCert.trim()
      );
      if (missingSerialItem) {
        setResultMsg({
          type: 'error',
          text: `Vui lòng nhập ${WARRANTY_META[missingSerialItem.industryCode]?.serialLabel || 'IMEI/Serial'} cho "${missingSerialItem.name}" để kích hoạt bảo hành điện tử.`,
        });
        return;
      }
    }

    if (isBlockedByPolicy) {
      setResultMsg({
        type: 'error',
        text: `Chính sách tổ chức (BLOCK) đang chặn bán dưới giá sàn/giá vốn cho ${marginGuardAlerts.map((a) => a.skuCode).join(', ')}. Vui lòng điều chỉnh giá hoặc giảm chiết khấu.`,
      });
      return;
    }

    if (requiresApprovalReason && (!canOverrideBelowCost || !belowCostReason.trim())) {
      setResultMsg({
        type: 'error',
        text: canOverrideBelowCost
          ? 'Đơn hàng có sản phẩm dưới giá sàn/giá vốn — vui lòng nhập Lý do duyệt bán dưới giá vốn trước khi thanh toán.'
          : 'Đơn hàng có sản phẩm dưới giá sàn quy định — yêu cầu Quản lý có quyền duyệt ngoại lệ (pricing.below_cost.override).',
      });
      return;
    }

    setSubmitting(true);
    setResultMsg(null);
    try {
      const warrantyEntries = cart
        .filter((item) => item.serialOrCert?.trim())
        .map((item) => `${item.skuCode}: ${item.serialOrCert.trim()} (BH ${item.warrantyMonths > 0 ? `${item.warrantyMonths}T` : 'Trọn đời/Thu đổi'})`);

      const buyerMetaParts = [
        `POS (${paymentMethod})`,
        customerMode === 'NAMED' || requiresStrictBuyerInfo ? 'Khách đích danh' : 'Khách lẻ',
        selectedCustomer?.customerCode ? `MãKH=${selectedCustomer.customerCode}` : null,
        customerIdentityNo.trim() ? `CCCD/MST=${customerIdentityNo.trim()}` : null,
        customerEmail.trim() ? `Email=${customerEmail.trim()}` : null,
        warrantyEntries.length > 0 ? `Bảo hành/IMEI=[${warrantyEntries.join('; ')}]` : null,
      ].filter(Boolean);

      const orderRes = await orderService.createOrder({
        organizationId: activeOrgId,
        channel: 'POS',
        warehouseRef: cart[0].warehouseRef,
        customerRef: selectedCustomer?.customerCode || selectedCustomer?.customerId || null,
        customerName: customerName.trim() || 'Khách lẻ',
        customerPhone: customerPhone.trim() || null,
        shippingAddress: customerAddress.trim() || null,
        promotionCode: promoCode.trim() || null,
        orderDiscountAmount: effectiveDiscount,
        shippingFee: 0,
        belowCostReason: belowCostReason.trim() || null,
        notes: buyerMetaParts.join(' | '),
        createdBy: adminUser?.username || 'cashier-pos',
        lines: cart.map((item) => ({
          warehouseRef: item.warehouseRef,
          lineType: 'SALE',
          productRef: item.productRef,
          variantRef: item.variantRef,
          skuCode: item.skuCode,
          matchedCodeSnapshot: item.matchedCode || item.skuCode,
          productNameSnapshot: item.name,
          unitCodeSnapshot: item.unitCode,
          baseUnitCodeSnapshot: item.baseUnitCode || item.unitCode,
          conversionFactorSnapshot: Number(item.conversionFactor || 1),
          baseQtySnapshot: Number(item.qty) * Number(item.conversionFactor || 1),
          pricingModeSnapshot: item.pricingMode || 'FIXED',
          pricingParametersJson: JSON.stringify({
            pricingMode: item.pricingMode || 'FIXED',
            matchedCode: item.matchedCode || item.skuCode,
            matchedScope: item.matchedScope || 'ORGANIZATION',
            unitCode: item.unitCode,
            baseUnitCode: item.baseUnitCode || item.unitCode,
            conversionFactor: Number(item.conversionFactor || 1),
            unitPrice: item.price,
            serialNo: item.serialOrCert?.trim() || null,
          }),
          qty: item.qty,
          originalUnitPrice: item.originalPrice ?? item.price,
          unitPrice: item.price,
          lineDiscount: Math.max(0, Number(item.lineDiscount) || 0),
          taxRate: item.taxRate,
        })),
      });

      const created = orderRes?.data;
      if (!created?.orderId) {
        throw new Error(orderRes?.message || 'Máy chủ không trả về mã đơn hàng (orderId) hợp lệ.');
      }
      const orderGrandTotal = Number(created?.grandTotal ?? grandTotal);

      let chg = 0;
      let autoIssueWarn = '';
      const recordedPayments = [];

      if (paymentMethod === 'SPLIT') {
        const leg1 = Math.round(Number(splitFirstAmount) || 0);
        const leg2 = Math.max(0, orderGrandTotal - leg1);
        if (leg1 <= 0 || leg2 <= 0) {
          throw new Error(`Đơn ${created.orderNo} đã tạo nhưng Split Payment cần số tiền Đợt 1 lớn hơn 0 và nhỏ hơn tổng đơn. Vui lòng hoàn tất thu tiền tại Danh sách đơn hàng.`);
        }
        await orderService.recordPayment({
          orderId: created.orderId,
          paymentMethod: 'CASH',
          providerName: 'POS_CASH',
          expectedAmount: leg1,
          actualReceivedAmount: leg1,
          tenderedAmount: leg1,
          gatewayFee: 0,
          createdBy: adminUser?.username || 'cashier-pos',
        });
        try {
          const pay2 = await orderService.recordPayment({
            orderId: created.orderId,
            paymentMethod: splitSecondMethod,
            providerName: splitSecondMethod,
            expectedAmount: leg2,
            actualReceivedAmount: leg2,
            gatewayFee: 0,
            createdBy: adminUser?.username || 'cashier-pos',
          });
          autoIssueWarn = pay2?.data?.autoIssueWarning || '';
        } catch (leg2Err) {
          setCart([]);
          throw new Error(
            `Đơn ${created.orderNo} đã tạo và thu Đợt 1 (${formatVnd(leg1)} tiền mặt), nhưng Đợt 2 (${splitSecondMethod} ${formatVnd(leg2)}) thất bại: ${leg2Err?.message || 'Lỗi kết nối'}. Giỏ hàng đã được dọn để tránh tạo trùng đơn — vui lòng thu nốt phần còn lại tại Danh sách đơn hàng.`
          );
        }
        recordedPayments.push({ method: 'CASH', amount: leg1 }, { method: splitSecondMethod, amount: leg2 });
      } else {
        const payRes = await orderService.recordPayment({
          orderId: created.orderId,
          paymentMethod,
          providerName: paymentMethod === 'CASH' ? 'POS_CASH' : paymentMethod,
          expectedAmount: orderGrandTotal,
          actualReceivedAmount: orderGrandTotal,
          tenderedAmount: paymentMethod === 'CASH' ? Math.max(orderGrandTotal, Number(tenderedAmount) || orderGrandTotal) : null,
          gatewayFee: 0,
          createdBy: adminUser?.username || 'cashier-pos',
        });
        chg = Number(payRes?.data?.changeAmount || 0);
        autoIssueWarn = payRes?.data?.autoIssueWarning || '';
        recordedPayments.push({ method: paymentMethod, amount: orderGrandTotal });
      }

      playScanSuccessBeep(posSettings.enableAudio);
      speakPaymentConfirmed(orderGrandTotal, false);
      displayChannelRef.current?.postMessage({
        type: 'ORDER_COMPLETED',
        orgCode: activeOrg?.organizationCode || 'ORG-MAIN',
        organizationId: activeOrg?.organizationId || '',
        industryCode: activeOrg?.primaryIndustryCode || '',
        orderNo: created?.orderNo,
        netSettlementAmount: orderGrandTotal,
      });

      setReceiptData({
        orgName: activeOrg?.organizationName || 'ERP ELITE STORE',
        orgAddress: activeOrg?.headquarters || '',
        orgHotline: activeOrg?.hotline || '',
        orderNo: created?.orderNo,
        createdAt: new Date().toLocaleString('vi-VN'),
        cashier: adminUser?.fullName || adminUser?.username || 'Thu ngân',
        customer: selectedCustomer || { fullName: customerName, phone: customerPhone, identityNo: customerIdentityNo, addressLine: customerAddress },
        lines: cart.map((i) => ({
          id: i.variantRef,
          lineType: 'SALE',
          productName: i.name,
          qty: i.qty,
          unitCode: i.unitCode,
          unitPrice: i.price,
          lineTotal: Math.max(0, i.price * i.qty - (Number(i.lineDiscount) || 0)),
        })),
        subTotal: subtotal,
        discountTotal: effectiveDiscount + lineDiscountTotal,
        taxAmount: Math.round(tax),
        grandTotal: orderGrandTotal,
        buybackTotal: 0,
        netSettlementAmount: orderGrandTotal,
        payments: recordedPayments,
        changeAmount: chg,
      });

      setResultMsg({
        type: autoIssueWarn ? 'warning' : 'success',
        text: `Hoàn tất đơn ${created.orderNo} (Kho ${cart[0].warehouseRef}) · Khách: ${customerName.trim()} · Tổng thu ${formatVnd(orderGrandTotal)}${chg ? ` · Tiền thối: ${formatVnd(chg)}` : ''}${autoIssueWarn ? ` · Cảnh báo xuất kho tự động: ${autoIssueWarn}` : ''}.`,
      });
      setCart([]);
      setPromoCode('');
      setOrderDiscount(0);
      setBelowCostReason('');
      setTenderedAmount('');
      setSplitFirstAmount('');
      await loadPosData();
    } catch (err) {
      setResultMsg({
        type: 'error',
        text: err.message || 'Không kết nối được API Gateway (:5100) / OrderService (:5103).',
      });
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="pos-container">
      <h1 className="sr-only">Bán hàng tại quầy (POS) — {activeOrg?.organizationName || 'ERP ELITE'}</h1>
      {/* Left Catalog & Barcode Scanner */}
      <div className="pos-main">
        <div className="card pos-header">
          <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap', alignItems: 'center' }}>
            <div className="pos-search-bar" style={{ flex: 1, minWidth: 240 }}>
              {isFeatureEnabled('feature.pos_barcode') ? <Barcode size={19} className="text-primary" /> : <Search size={18} className="text-muted" />}
              <input
                ref={searchInputRef}
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                onKeyDown={handleBarcodeEnter}
                placeholder={
                  getIndustryCapabilities(activeOrg?.primaryIndustryCode).hasScaleBarcode
                    ? 'Quét mã vạch / Tem cân EAN-13 (20...) / SKU nhấn Enter...'
                    : 'Quét mã vạch / Serial / SKU hoặc nhập tên sản phẩm...'
                }
              />
            </div>
            <div style={{ display: 'flex', gap: 6, alignItems: 'center', flexWrap: 'wrap' }}>
              <button
                type="button"
                className={viewMode === 'TILE' ? 'btn-primary btn-sm' : 'btn-outline btn-sm'}
                onClick={() => setViewMode('TILE')}
                title="Chế độ ô sản phẩm (Tile)"
              >
                <LayoutGrid size={14} /> Tile
              </button>
              <button
                type="button"
                className={viewMode === 'GRID' ? 'btn-primary btn-sm' : 'btn-outline btn-sm'}
                onClick={() => setViewMode('GRID')}
                title="Chế độ bảng dòng (Grid)"
              >
                <Table2 size={14} /> Grid
              </button>
              <button
                type="button"
                className="btn-outline btn-sm"
                onClick={() => setPosSettings((p) => ({ ...p, enableAudio: !p.enableAudio }))}
                title="Bật/tắt âm thanh quét"
              >
                {posSettings.enableAudio ? <Volume2 size={14} /> : <VolumeX size={14} />}
              </button>
              <a
                href={`/customer-display?org=${encodeURIComponent(activeOrg?.organizationCode || 'ORG-MAIN')}`}
                target="_blank"
                rel="noopener noreferrer"
                className="btn-outline btn-sm"
                style={{ textDecoration: 'none', display: 'inline-flex', alignItems: 'center', gap: 4 }}
              >
                <Monitor size={14} /> Màn hình Phụ ↗
              </a>
            </div>
            <div className="with-icon" style={{ minWidth: 210 }}>
              <Warehouse size={15} className="text-primary" />
              <select
                className="filter-select"
                value={selectedWarehouseCode}
                onChange={(e) => setSelectedWarehouseCode(e.target.value)}
                title="Kho xuất hàng POS"
              >
                {warehouses.length === 0 ? (
                  <option value="">Đang tải kho...</option>
                ) : (
                  warehouses.map((w) => (
                    <option key={w.warehouseCode} value={w.warehouseCode}>
                      {w.warehouseCode} — {w.warehouseName}
                    </option>
                  ))
                )}
              </select>
            </div>
          </div>

          <div className="pos-category-strip">
            {orgIndustries.map((ind) => (
              <button
                key={ind.code}
                type="button"
                className={`pos-cat-chip ${selectedIndustry === ind.code ? 'active' : ''}`}
                onClick={() => setSelectedIndustry(ind.code)}
              >
                {ind.label}
              </button>
            ))}
          </div>
        </div>

        {resultMsg && (
          <div className={`alert-banner ${resultMsg.type}`} style={{ justifyContent: 'space-between' }}>
            <span style={{ display: 'inline-flex', alignItems: 'center', gap: 6 }}>
              {resultMsg.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
              <span>{resultMsg.text}</span>
            </span>
            {receiptData && (
              <button type="button" className="btn-outline btn-sm" onClick={() => setReceiptData({ ...receiptData })}>
                <Printer size={14} /> In bill K80
              </button>
            )}
          </div>
        )}

        <HoldOrderTabs
          heldOrders={heldOrders}
          onHoldCurrent={handleHoldCurrent}
          onRestoreHold={handleRestoreHold}
          onDeleteHold={(id) => setHeldOrders((prev) => prev.filter((h) => h.id !== id))}
          canHoldCurrent={cart.length > 0}
        />

        {variantChoiceModal && (
          <div className="card" style={{ padding: 14, marginBottom: 12, border: '2px solid var(--primary)' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 8 }}>
              <strong>Chọn biến thể cho &ldquo;{variantChoiceModal.productName}&rdquo; (Mã: {variantChoiceModal.matchedCode})</strong>
              <button type="button" className="btn-secondary" onClick={() => setVariantChoiceModal(null)}>Đóng</button>
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(220px, 1fr))', gap: 8 }}>
              {(variantChoiceModal.variants || []).map((v) => (
                <button
                  key={v.variantId}
                  type="button"
                  className="btn-secondary"
                  disabled={!v.isSellable}
                  style={{ textAlign: 'left', padding: 10, display: 'flex', flexDirection: 'column', gap: 4 }}
                  onClick={() => {
                    addProductToCart({
                      ...variantChoiceModal,
                      variantId: v.variantId,
                      variantCode: v.variantCode,
                      variantName: v.variantName,
                      skuCode: v.skuCode,
                      barcode: v.barcode,
                      currentPrice: v.currentPrice,
                      isSellable: v.isSellable,
                      pricingMode: v.pricingMode,
                      branchWarehouseRef: v.branchWarehouseRef,
                    });
                    setVariantChoiceModal(null);
                    setSearch('');
                  }}
                >
                  <strong style={{ fontSize: 13 }}>{v.variantName}</strong>
                  <span style={{ fontSize: 11.5, color: 'var(--text-muted)' }}>{v.skuCode} · {formatVnd(v.currentPrice)}</span>
                  {!v.isSellable && <span className="badge badge-danger">Tạm ngưng bán</span>}
                </button>
              ))}
            </div>
          </div>
        )}

        {viewMode === 'GRID' ? (
          <div className="card table-container">
            <table className="data-table">
              <thead>
                <tr>
                  <th>Sản phẩm</th>
                  <th>SKU</th>
                  <th className="num-cell">Giá bán</th>
                  <th className="num-cell">Tồn kho</th>
                  <th>Thêm</th>
                </tr>
              </thead>
              <tbody>
                {filteredProducts.map((p) => {
                  const id = p.productId || p.ProductId;
                  const name = p.productName || p.ProductName;
                  const sku = (p.sku || p.SKU || p.productCode || p.ProductCode || '').toUpperCase();
                  const price = Number(p.minPrice ?? p.MinPrice ?? 0);
                  const stockInfo = getProductStockInfo(p);
                  const stock = stockInfo.qtyAtSelected > 0 ? stockInfo.qtyAtSelected : stockInfo.totalQty;
                  return (
                    <tr key={id}>
                      <td><strong>{name}</strong></td>
                      <td><code>{sku}</code></td>
                      <td className="num-cell tabular">{formatVnd(price)}</td>
                      <td className="num-cell tabular">{stock}</td>
                      <td>
                        <button type="button" className="btn-primary btn-sm" disabled={stock <= 0} onClick={() => addProductToCart(p)}>
                          <Plus size={13} /> Chọn
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        ) : (
        <div className="pos-product-grid">
          {filteredProducts.map((p) => {
            const id = p.productId || p.ProductId;
            const name = p.productName || p.ProductName;
            const sku = (p.sku || p.SKU || p.productCode || p.ProductCode || '').toUpperCase();
            const price = Number(p.minPrice ?? p.MinPrice ?? 0);
            const stockInfo = getProductStockInfo(p);
            const stock = stockInfo.qtyAtSelected > 0 ? stockInfo.qtyAtSelected : stockInfo.totalQty;
            const img = p.primaryImageUrl || p.PrimaryImageUrl;

            return (
              <button
                key={id}
                type="button"
                className="pos-product-tile"
                onClick={() => addProductToCart(p)}
                disabled={stock <= 0}
                style={stock <= 0 ? { opacity: 0.55 } : undefined}
              >
                <div className="pos-tile-stage">
                  {img ? <img src={img} alt={name} loading="lazy" /> : <Package size={28} />}
                </div>
                <div className="pos-tile-name">{name}</div>
                <small className="mono text-muted" style={{ fontSize: '0.7rem' }}>
                  {sku} · {p.baseUnitCode || p.BaseUnitCode || 'PCS'}
                </small>
                <div className="pos-tile-foot">
                  <span className="pos-tile-price">{formatVnd(price)}</span>
                  <span
                    className={`badge ${stock > 5 ? 'badge-success' : stock > 0 ? 'badge-warning' : 'badge-error'}`}
                    style={{ fontSize: '0.68rem', padding: '0.1rem 0.42rem' }}
                    title={stockInfo.bestWarehouse ? `Kho: ${stockInfo.bestWarehouse}` : 'Hết hàng'}
                  >
                    {stock > 0 ? `Tồn ${stock} (${stockInfo.bestWarehouse || 'Kho'})` : 'Hết hàng'}
                  </span>
                </div>
              </button>
            );
          })}
        </div>
        )}
      </div>

      {/* Right Receipt & Payment Panel */}
      <aside className="pos-sidebar">
        {/* Customer Mode Switcher */}
        <div style={{ display: 'grid', gap: '0.55rem', paddingBottom: '0.65rem', borderBottom: '1px solid var(--border-subtle)' }}>
          <div style={{ display: 'flex', gap: '0.4rem' }}>
            <button
              type="button"
              className={`btn-sm ${customerMode === 'GUEST' && !requiresStrictBuyerInfo ? 'btn-primary' : 'btn-outline'}`}
              style={{ flex: 1, justifyContent: 'center' }}
              disabled={requiresStrictBuyerInfo}
              title={requiresStrictBuyerInfo ? 'Ngành này yêu cầu thông tin khách mua đích danh để bảo hành/đổi trả' : 'Bán nhanh khách vãng lai'}
              onClick={switchToGuest}
            >
              Khách lẻ
            </button>
            <button
              type="button"
              className={`btn-sm ${customerMode === 'NAMED' || requiresStrictBuyerInfo ? 'btn-primary' : 'btn-outline'}`}
              style={{ flex: 1, justifyContent: 'center' }}
              onClick={() => {
                setCustomerMode('NAMED');
                if (customerName === 'Khách lẻ tại quầy') setCustomerName('');
              }}
            >
              <User size={13} /> Khách đích danh
            </button>
          </div>

          {requiresStrictBuyerInfo && (
            <div className="badge badge-warning" style={{ fontSize: '0.74rem', padding: '0.35rem 0.55rem', display: 'flex', gap: 6, alignItems: 'center', whiteSpace: 'normal', lineHeight: 1.35 }}>
              <ShieldCheck size={15} style={{ flexShrink: 0 }} />
              <span>
                Bắt buộc thông tin khách mua &amp; IMEI/Serial/Kiểm định để kích hoạt <strong>Bảo hành &amp; Đổi trả</strong>.
              </span>
            </div>
          )}

          {(customerMode === 'NAMED' || requiresStrictBuyerInfo) && (
            <div style={{ display: 'grid', gap: '0.45rem' }}>
              <CustomerCombobox
                selectedCustomer={selectedCustomer}
                onSelectCustomer={(c) => {
                  if (!c) {
                    setSelectedCustomer(null);
                    return;
                  }
                  selectCrmCustomer({
                    customerId: c.customerId || c.CustomerId,
                    customerCode: c.customerCode || c.CustomerCode || '',
                    fullName: c.fullName || c.FullName || '',
                    phone: c.phone || c.Phone || '',
                    email: c.email || c.Email || '',
                    identityNo: c.identityNo || c.IdentityNo || '',
                    addressLine: c.addressLine || c.AddressLine || c.permanentAddress || c.PermanentAddress || '',
                    groupName: c.groupName || c.GroupName || 'Khách hàng',
                    pointBalance: Number(c.pointBalance ?? c.PointBalance ?? 0),
                  });
                }}
                onNotification={(msg) => setResultMsg({ type: 'success', text: msg })}
                compact
              />
            </div>
          )}

          <div className="pos-customer-row">
            <div className="with-icon">
              <User size={15} />
              <input
                type="text"
                className="table-input"
                value={customerName}
                onChange={(e) => setCustomerName(e.target.value)}
                placeholder={requiresStrictBuyerInfo ? 'Họ tên người mua *' : 'Tên khách mua...'}
              />
            </div>
            <input
              type="text"
              className="table-input mono"
              value={customerPhone}
              onChange={(e) => setCustomerPhone(e.target.value)}
              placeholder={requiresStrictBuyerInfo ? 'SĐT (10 số) *' : 'SĐT'}
            />
          </div>

          {(customerMode === 'NAMED' || requiresStrictBuyerInfo || showQuickCreateCust) && (
            <div style={{ display: 'grid', gap: '0.4rem' }}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.4rem' }}>
                <input
                  type="text"
                  className="table-input mono"
                  value={customerIdentityNo}
                  onChange={(e) => setCustomerIdentityNo(e.target.value)}
                  placeholder={requiresIdCard ? 'CCCD/CMND *' : 'CCCD / MST (VAT)'}
                />
                <input
                  type="email"
                  className="table-input"
                  value={customerEmail}
                  onChange={(e) => setCustomerEmail(e.target.value)}
                  placeholder="Email nhận phiếu BH"
                />
              </div>
              <input
                type="text"
                className="table-input"
                value={customerAddress}
                onChange={(e) => setCustomerAddress(e.target.value)}
                placeholder={requiresAddress ? 'Địa chỉ giao hàng & lắp đặt bảo hành *' : 'Địa chỉ khách hàng'}
              />
              {showQuickCreateCust && (
                <div style={{ display: 'flex', gap: '0.4rem', alignItems: 'center' }}>
                  <select className="table-input" style={{ flex: 1 }} value={customerGroupId} onChange={(e) => setCustomerGroupId(e.target.value)}>
                    {customerGroups.map((g) => (
                      <option key={g.groupId} value={g.groupId}>{g.groupName}</option>
                    ))}
                  </select>
                  <button type="button" className="btn-primary btn-sm" disabled={creatingCust} onClick={handleQuickCreateCustomer}>
                    {creatingCust ? 'Đang lưu...' : 'Lưu vào CRM'}
                  </button>
                </div>
              )}
            </div>
          )}
        </div>

        <div className="pos-cart-list">
          {cart.length > 0 ? (
            cart.map((item) => {
              const needsSerial = WARRANTY_INDUSTRIES.has(item.industryCode);
              return (
                <div key={item.variantRef} className="pos-cart-item">
                  <div className="pos-item-head">
                    <span>
                      {item.name}{' '}
                      <small className="text-muted mono">[{item.warehouseRef}]</small>
                    </span>
                    <span className="tabular text-muted">{formatVnd(item.price)}</span>
                  </div>
                  <div className="pos-item-controls">
                    <div className="pos-qty-box">
                      <button type="button" onClick={() => updateQty(item.variantRef, -1)} aria-label="Giảm">
                        <Minus size={13} />
                      </button>
                      <span>{item.qty}</span>
                      <button type="button" onClick={() => updateQty(item.variantRef, 1)} aria-label="Tăng">
                        <Plus size={13} />
                      </button>
                    </div>
                    {Array.isArray(item.allowedUnits) && item.allowedUnits.length > 1 ? (
                      <select
                        value={item.unitCode}
                        onChange={(e) => {
                          const nextUnit = e.target.value;
                          const uMeta = item.allowedUnits.find((x) => x.unitCode === nextUnit);
                          const nextFactor = Number(uMeta?.factorToBase || 1);
                          const explicit = item.unitPriceMap?.[nextUnit];
                          const nextPrice = explicit > 0 ? explicit : Math.round((item.baseUnitPrice || item.price) * nextFactor);
                          setCart((prev) =>
                            prev.map((x) =>
                              x.variantRef === item.variantRef
                                ? { ...x, unitCode: nextUnit, conversionFactor: nextFactor, price: nextPrice }
                                : x
                            )
                          );
                        }}
                        style={{ fontSize: '0.75rem', padding: '0.18rem 0.35rem', borderRadius: 6 }}
                      >
                        {item.allowedUnits.map((u) => (
                          <option key={u.unitCode} value={u.unitCode}>{u.unitCode}</option>
                        ))}
                      </select>
                    ) : (
                      <span className="text-muted" style={{ fontSize: '0.75rem' }}>{item.unitCode}</span>
                    )}
                    <strong className="tabular">{formatVnd(Math.max(0, item.price * item.qty - (Number(item.lineDiscount) || 0)))}</strong>
                    <button
                      type="button"
                      className="btn-icon-sm text-error"
                      style={{ width: 26, height: 26 }}
                      onClick={() => setCart((prev) => prev.filter((x) => x.variantRef !== item.variantRef))}
                    >
                      <Trash2 size={13} />
                    </button>
                  </div>
                  <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.35rem', marginTop: '0.35rem' }}>
                    <input
                      type="number"
                      min="0"
                      disabled={!canOverridePrice}
                      className="table-input tabular"
                      style={{ fontSize: '0.74rem', padding: '0.25rem 0.4rem' }}
                      value={item.price}
                      onChange={(e) => updateCartField(item.variantRef, 'price', Math.max(0, Number(e.target.value)))}
                      title={canOverridePrice ? 'Sửa đơn giá bán trực tiếp (pricing.prices.override)' : 'Khóa đơn giá theo phân quyền'}
                      placeholder="Đơn giá"
                    />
                    <input
                      type="number"
                      min="0"
                      className="table-input tabular"
                      style={{ fontSize: '0.74rem', padding: '0.25rem 0.4rem' }}
                      value={item.lineDiscount || 0}
                      onChange={(e) => updateCartField(item.variantRef, 'lineDiscount', Math.max(0, Number(e.target.value)))}
                      placeholder="CK dòng (₫)"
                      title="Chiết khấu riêng dòng này"
                    />
                  </div>
                  {needsSerial && (
                    <div style={{ display: 'grid', gridTemplateColumns: '1fr 92px', gap: '0.35rem', marginTop: '0.4rem' }}>
                      <input
                        type="text"
                        className="table-input mono"
                        style={{ fontSize: '0.75rem', padding: '0.3rem 0.45rem' }}
                        value={item.serialOrCert}
                        onChange={(e) => updateCartField(item.variantRef, 'serialOrCert', e.target.value)}
                        placeholder={WARRANTY_META[item.industryCode]?.serialLabel || 'IMEI / Serial *'}
                      />
                      <select
                        className="table-input"
                        style={{ fontSize: '0.74rem', padding: '0.3rem 0.35rem' }}
                        value={item.warrantyMonths}
                        onChange={(e) => updateCartField(item.variantRef, 'warrantyMonths', Number(e.target.value))}
                      >
                        <option value={12}>BH 12T</option>
                        <option value={24}>BH 24T</option>
                        <option value={36}>BH 36T</option>
                        <option value={0}>Trọn đời</option>
                      </select>
                    </div>
                  )}
                </div>
              );
            })
          ) : (
            <div className="pos-empty-cart">
              <ShoppingCart size={36} />
              <p>Chạm vào sản phẩm hoặc quét mã vạch</p>
            </div>
          )}
        </div>

        <div className="pos-summary">
          <div className="pos-promo-row">
            <input
              type="text"
              className="table-input"
              value={promoCode}
              onChange={(e) => setPromoCode(e.target.value)}
              placeholder="Mã ưu đãi (VD: ELITE200K)"
            />
            <input
              type="number"
              min="0"
              className="table-input tabular"
              value={orderDiscount}
              onChange={(e) => setOrderDiscount(e.target.value)}
              placeholder="Giảm ₫"
            />
          </div>

          {hasMarginViolation && (
            <div
              className="surface-muted"
              style={{
                padding: '0.55rem 0.65rem',
                borderRadius: 8,
                borderLeft: `3px solid ${isBlockedByPolicy ? 'var(--error)' : 'var(--warning)'}`,
                fontSize: '0.78rem',
                display: 'grid',
                gap: '0.35rem',
              }}
            >
              <strong style={{ color: isBlockedByPolicy ? 'var(--error)' : 'var(--warning)' }}>
                {isBlockedByPolicy
                  ? 'Chặn bán dưới giá sàn (Chính sách: BLOCK)'
                  : requiresApprovalReason
                    ? 'Cần quản lý duyệt bán dưới giá sàn (REQUIRE_MANAGER_APPROVAL)'
                    : 'Cảnh báo Margin Guard: Giá sau chiết khấu thấp hơn giá sàn quy định'}
              </strong>
              {marginGuardAlerts.map((a) => (
                <div key={a.skuCode} className="text-muted">
                  • <code>{a.skuCode}</code>: Giá sau giảm <strong>{formatVnd(Math.round(a.netUnitPrice))}</strong>
                  {a.minSellingPrice ? ` < Giá sàn ${formatVnd(a.minSellingPrice)}` : ''}
                  {canViewCost && a.estimatedCost ? ` · Giá vốn ước tính ${formatVnd(a.estimatedCost)}` : ''}
                </div>
              ))}
              {canOverrideBelowCost && (
                <input
                  type="text"
                  className="table-input"
                  value={belowCostReason}
                  onChange={(e) => setBelowCostReason(e.target.value)}
                  placeholder="Nhập lý do duyệt bán dưới giá sàn/giá vốn..."
                />
              )}
            </div>
          )}

          <div style={{ display: 'grid', gap: '0.35rem' }}>
            <div className="summary-row" style={{ fontSize: '0.84rem' }}>
              <span>Tạm tính ({cart.reduce((s, i) => s + i.qty, 0)} món)</span>
              <span>{formatVnd(subtotal)}</span>
            </div>
            {effectiveDiscount > 0 && (
              <div className="summary-row" style={{ fontSize: '0.84rem' }}>
                <span>Chiết khấu (Proration)</span>
                <span className="text-success">-{formatVnd(effectiveDiscount)}</span>
              </div>
            )}
            <div className="summary-row" style={{ fontSize: '0.84rem' }}>
              <span>Thuế GTGT</span>
              <span>{formatVnd(Math.round(tax))}</span>
            </div>
            <div className="summary-row grand-total" style={{ fontSize: '1.15rem', paddingTop: '0.5rem' }}>
              <span>Khách phải trả</span>
              <span className="text-primary">{formatVnd(grandTotal)}</span>
            </div>
          </div>

          <div className="pos-methods" style={{ gridTemplateColumns: 'repeat(3, 1fr)' }}>
            <button
              type="button"
              className={`pos-method-btn ${paymentMethod === 'CASH' ? 'active' : ''}`}
              onClick={() => setPaymentMethod('CASH')}
            >
              <Banknote size={15} /> Tiền mặt
            </button>
            <button
              type="button"
              className={`pos-method-btn ${paymentMethod === 'VIETQR' ? 'active' : ''}`}
              onClick={() => setPaymentMethod('VIETQR')}
            >
              <CreditCard size={15} /> VietQR
            </button>
            <button
              type="button"
              className={`pos-method-btn ${paymentMethod === 'SPLIT' ? 'active' : ''}`}
              onClick={() => setPaymentMethod('SPLIT')}
            >
              <Split size={15} /> Split
            </button>
          </div>

          {paymentMethod === 'SPLIT' && grandTotal > 0 && (
            <div style={{ display: 'grid', gap: '0.4rem', padding: '0.5rem', borderRadius: 8, background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)' }}>
              <input
                type="number"
                min="0"
                max={grandTotal}
                className="table-input tabular"
                value={splitFirstAmount}
                onChange={(e) => setSplitFirstAmount(e.target.value)}
                placeholder="Đợt 1 (Tiền mặt)..."
              />
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: '0.78rem' }}>
                <span>Đợt 2 ({formatVnd(Math.max(0, grandTotal - (Number(splitFirstAmount) || 0)))}):</span>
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
              addInfo={`POS ${activeOrg?.organizationCode || 'STORE'}`}
              size={165}
              compact
            />
          )}

          {paymentMethod === 'CASH' && grandTotal > 0 && (
            <div style={{ display: 'grid', gap: '0.4rem' }}>
              <input
                type="number"
                className="table-input tabular"
                value={tenderedAmount}
                onChange={(e) => setTenderedAmount(e.target.value)}
                placeholder={`Tiền khách đưa (≥ ${grandTotal.toLocaleString('vi-VN')} ₫)`}
              />
              <div className="pos-cash-pills">
                <button type="button" className="badge badge-neutral" onClick={() => setTenderedAmount(String(grandTotal))}>
                  Đúng tiền
                </button>
                <button type="button" className="badge badge-neutral" onClick={() => setTenderedAmount(String(Math.ceil(grandTotal / 100000) * 100000))}>
                  Tròn trăm
                </button>
                <button type="button" className="badge badge-neutral" onClick={() => setTenderedAmount(String(grandTotal + 200000))}>
                  +200K
                </button>
                <button type="button" className="badge badge-neutral" onClick={() => setTenderedAmount(String(grandTotal + 500000))}>
                  +500K
                </button>
              </div>
              {changeAmount > 0 && (
                <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.86rem' }}>
                  <span className="text-muted">Tiền thối lại:</span>
                  <strong className="text-success tabular">{formatVnd(changeAmount)}</strong>
                </div>
              )}
            </div>
          )}

          <button type="button" className="pos-pay-btn" disabled={submitting} onClick={handleCheckout}>
            <CheckCircle size={18} /> {submitting ? 'Đang hạch toán Saga...' : 'Thu tiền & Xuất hóa đơn'}
          </button>
        </div>
      </aside>

      <CccdQrScannerModal
        isOpen={showCccdModal}
        onClose={() => setShowCccdModal(false)}
        audioEnabled={posSettings.enableAudio}
        onParsed={async (cccd) => {
          setCustomerMode('NAMED');
          try {
            const existing = await crmService.lookupCustomerByIdentity(cccd.identityNo, '');
            if (existing) {
              selectCrmCustomer({
                customerId: existing.customerId || existing.CustomerId,
                customerCode: existing.customerCode || existing.CustomerCode,
                fullName: existing.fullName || existing.FullName,
                phone: existing.phone || existing.Phone || '',
                email: existing.email || existing.Email || '',
                identityNo: existing.identityNo || existing.IdentityNo || cccd.identityNo,
                addressLine: existing.permanentAddress || existing.PermanentAddress || existing.addressLine || existing.AddressLine || '',
                groupName: existing.groupName || existing.GroupName || 'Khách lẻ',
                pointBalance: Number(existing.pointBalance ?? existing.PointBalance ?? 0),
              });
              setResultMsg({ type: 'success', text: `Đã tìm thấy khách hàng cũ khớp CCCD ${cccd.identityNo} — tự động gán vào đơn!` });
              return;
            }
          } catch {
            // Fall through to prefill
          }
          setCustomerName(cccd.fullName || '');
          setCustomerIdentityNo(cccd.identityNo || '');
          setCustomerAddress(cccd.permanentAddress || '');
          setShowQuickCreateCust(true);
          setResultMsg({ type: 'success', text: `Đã quét CCCD ${cccd.identityNo} (${cccd.fullName}). Bổ sung SĐT để lưu nhanh CRM.` });
        }}
      />

      <ReceiptPrintModal
        isOpen={Boolean(receiptData)}
        onClose={() => setReceiptData(null)}
        receiptData={receiptData}
        industryCode={activeOrg?.primaryIndustryCode}
      />
    </div>
  );
}

export default CreateOrder;
