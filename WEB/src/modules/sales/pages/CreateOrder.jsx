import { useCallback, useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  Banknote,
  Barcode,
  CheckCircle,
  CreditCard,
  Minus,
  Package,
  Plus,
  Search,
  ShieldCheck,
  ShoppingCart,
  Trash2,
  User,
  UserPlus,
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
  const [crmCustomers, setCrmCustomers] = useState([]);
  const [customerGroups, setCustomerGroups] = useState([]);
  const [customerSearch, setCustomerSearch] = useState('');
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
  const [paymentMethod, setPaymentMethod] = useState('CASH');
  const [tenderedAmount, setTenderedAmount] = useState('');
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

      const policyEntry = (Array.isArray(effectiveSettings) ? effectiveSettings : []).find(
        (s) => String(s.settingKey ?? s.SettingKey ?? '').toLowerCase() === 'pricing.belowcostpolicy'
      );
      if (policyEntry) {
        const val = String(policyEntry.value ?? policyEntry.Value ?? policyEntry.effectiveValue ?? 'ALLOW_WITH_WARNING').toUpperCase();
        setBelowCostPolicy(val);
      }

      const prodList = Array.isArray(prodsPaged?.items) ? prodsPaged.items : [];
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

  const filteredCrmCustomers = useMemo(() => {
    const kw = customerSearch.trim().toLowerCase();
    if (!kw) return crmCustomers.slice(0, 6);
    return crmCustomers
      .filter(
        (c) =>
          (c.fullName || '').toLowerCase().includes(kw) ||
          (c.phone || '').toLowerCase().includes(kw) ||
          (c.customerCode || '').toLowerCase().includes(kw) ||
          (c.identityNo || '').toLowerCase().includes(kw)
      )
      .slice(0, 6);
  }, [crmCustomers, customerSearch]);

  const addProductToCart = (p) => {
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
    if (p.isSellable === false || p.IsSellable === false) {
      setResultMsg({
        type: 'error',
        text: `Mặt hàng "${p.variantName || p.productName || sku}" hiện đang tạm ngưng bán tại chi nhánh này.`,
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
        if (prev[idx].qty + 1 > availableInChosen) {
          setResultMsg({
            type: 'error',
            text: `Kho ${chosenWarehouse} chỉ còn ${availableInChosen} sản phẩm cho SKU ${sku}.`,
          });
          return prev;
        }
        const copy = [...prev];
        copy[idx] = { ...copy[idx], qty: copy[idx].qty + 1 };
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
          warehouseRef: chosenWarehouse,
          availableQty: availableInChosen,
          taxRate: Number(p.defaultVatRate ?? p.DefaultVatRate ?? 10),
          price,
          minSellingPrice: null,
          estimatedCost: null,
          isBelowFloorPrice: false,
          priceSource: 'ORG_DEFAULT',
          qty: 1,
          serialOrCert: '',
          warrantyMonths: WARRANTY_META[indCode]?.defaultMonths ?? 12,
        },
      ];
    });
    setResultMsg(null);

    // DEF-V7-002: Gọi server-side /api/pricing/resolve-price để lấy giá hiệu lực, giá sàn & cờ cảnh báo Margin Guard (ẩn giá vốn với Cashier theo BR-06)
    catalogService
      .resolveEffectivePrice({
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
    try {
      const hit = await catalogService.lookupByCode(scannedCode);
      if (!hit) return;

      if (hit.requiresVariantSelection || hit.resolutionStatus === 'REQUIRES_VARIANT_SELECTION') {
        setVariantChoiceModal(hit);
        setResultMsg({
          type: 'info',
          text: `Mã "${scannedCode}" khớp sản phẩm "${hit.productName}" có ${hit.variants?.length || 0} biến thể — vui lòng chọn đúng biến thể.`,
        });
        return;
      }

      addProductToCart(hit);
      setSearch('');
      setResultMsg({
        type: 'success',
        text: `Đã quét mã [${hit.matchedScope === 'BRANCH' ? 'MÃ CHI NHÁNH' : 'MÃ CHUNG'}]: ${hit.variantName || hit.productName || hit.skuCode}`,
      });
    } catch (err) {
      // Tuyệt đối không fallback ngầm khi mã bị xung đột (ERR_AMBIGUOUS_CODE) hoặc lỗi phạm vi (403)
      if (err?.errorCode === 'ERR_AMBIGUOUS_CODE' || err?.status === 403) {
        setResultMsg({ type: 'error', text: err.message });
        return;
      }
      setResultMsg({ type: 'error', text: err?.message || `Không tìm thấy sản phẩm với mã "${scannedCode}".` });
    }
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
    setCustomerSearch('');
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

  const subtotal = cart.reduce((acc, item) => acc + item.price * item.qty, 0);
  const effectiveDiscount = Math.min(Math.max(0, Number(orderDiscount) || 0), subtotal);
  const tax = cart.reduce((acc, item) => {
    const lineGross = item.price * item.qty;
    const allocDisc = subtotal > 0 ? (effectiveDiscount * lineGross) / subtotal : 0;
    return acc + Math.max(0, lineGross - allocDisc) * (item.taxRate / 100);
  }, 0);
  const grandTotal = Math.round(subtotal - effectiveDiscount + tax);
  const changeAmount =
    paymentMethod === 'CASH' && Number(tenderedAmount) >= grandTotal
      ? Number(tenderedAmount) - grandTotal
      : 0;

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
          originalUnitPrice: item.price,
          unitPrice: item.price,
          lineDiscount: 0,
          taxRate: item.taxRate,
        })),
      });

      const created = orderRes?.data;
      const orderGrandTotal = Number(created?.grandTotal ?? grandTotal);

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

      const chg = payRes?.data?.changeAmount;
      const autoIssueWarn = payRes?.data?.autoIssueWarning;
      setResultMsg({
        type: autoIssueWarn ? 'warning' : 'success',
        text: `Hoàn tất đơn ${created.orderNo} (Kho ${cart[0].warehouseRef}) · Khách: ${customerName.trim()} · Tổng thu ${formatVnd(orderGrandTotal)}${chg ? ` · Tiền thối: ${formatVnd(chg)}` : ''}${autoIssueWarn ? ` · Cảnh báo xuất kho tự động: ${autoIssueWarn}` : ''}.`,
      });
      setCart([]);
      setPromoCode('');
      setOrderDiscount(0);
      setBelowCostReason('');
      setTenderedAmount('');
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
      {/* Left Catalog & Barcode Scanner */}
      <div className="pos-main">
        <div className="card pos-header">
          <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap', alignItems: 'center' }}>
            <div className="pos-search-bar" style={{ flex: 1, minWidth: 240 }}>
              {isFeatureEnabled('feature.pos_barcode') ? <Barcode size={19} className="text-primary" /> : <Search size={18} className="text-muted" />}
              <input
                type="text"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                onKeyDown={handleBarcodeEnter}
                placeholder="Quét mã vạch EAN-13 / nhập SKU nhấn Enter, hoặc gõ tên sản phẩm..."
              />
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
          <div className={`alert-banner ${resultMsg.type}`}>
            {resultMsg.type === 'success' ? <CheckCircle size={17} /> : <AlertCircle size={17} />}
            <span>{resultMsg.text}</span>
          </div>
        )}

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
              <div style={{ display: 'flex', gap: '0.35rem' }}>
                <div className="with-icon" style={{ flex: 1 }}>
                  <Search size={14} />
                  <input
                    type="text"
                    className="table-input"
                    value={customerSearch}
                    onChange={(e) => setCustomerSearch(e.target.value)}
                    placeholder="Tìm KH cũ theo tên, SĐT, CCCD..."
                  />
                </div>
                <button
                  type="button"
                  className="btn-outline btn-sm"
                  title="Tạo nhanh khách hàng vào CRM"
                  onClick={() => setShowQuickCreateCust((v) => !v)}
                >
                  <UserPlus size={14} />
                </button>
              </div>

              {customerSearch.trim() && (
                <div className="surface-muted" style={{ padding: '0.35rem', display: 'grid', gap: '0.25rem', maxHeight: 140, overflowY: 'auto' }}>
                  {filteredCrmCustomers.length === 0 ? (
                    <small className="text-muted" style={{ padding: '0.25rem' }}>Không tìm thấy KH — bấm nút + để lưu mới vào CRM.</small>
                  ) : (
                    filteredCrmCustomers.map((c) => (
                      <button
                        key={c.customerId}
                        type="button"
                        className="btn-outline btn-sm"
                        style={{ justifyContent: 'space-between', textAlign: 'left', fontSize: '0.78rem' }}
                        onClick={() => selectCrmCustomer(c)}
                      >
                        <span><strong>{c.fullName}</strong> ({c.phone || c.customerCode})</span>
                        <span className="badge badge-primary">{c.groupName}</span>
                      </button>
                    ))
                  )}
                </div>
              )}

              {selectedCustomer && (
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', fontSize: '0.76rem' }}>
                  <span className="badge badge-success">
                    CRM: {selectedCustomer.customerCode} · {selectedCustomer.groupName} ({selectedCustomer.pointBalance} điểm)
                  </span>
                  <button type="button" className="btn-text" style={{ fontSize: '0.74rem', padding: 0 }} onClick={() => setSelectedCustomer(null)}>
                    Đổi KH
                  </button>
                </div>
              )}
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
                    <strong className="tabular">{formatVnd(item.price * item.qty)}</strong>
                    <button
                      type="button"
                      className="btn-icon-sm text-error"
                      style={{ width: 26, height: 26 }}
                      onClick={() => setCart((prev) => prev.filter((x) => x.variantRef !== item.variantRef))}
                    >
                      <Trash2 size={13} />
                    </button>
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

          <div className="pos-methods">
            <button
              type="button"
              className={`pos-method-btn ${paymentMethod === 'CASH' ? 'active' : ''}`}
              onClick={() => setPaymentMethod('CASH')}
            >
              <Banknote size={16} /> Tiền mặt
            </button>
            <button
              type="button"
              className={`pos-method-btn ${paymentMethod === 'VIETQR' ? 'active' : ''}`}
              onClick={() => setPaymentMethod('VIETQR')}
            >
              <CreditCard size={16} /> VietQR / Thẻ
            </button>
          </div>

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
    </div>
  );
}

export default CreateOrder;
