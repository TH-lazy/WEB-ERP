import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  ArrowRightLeft,
  Award,
  Barcode,
  CheckCircle2,
  ClipboardList,
  CreditCard,
  FileCheck2,
  Maximize2,
  Minimize2,
  Plus,
  Printer,
  RefreshCw,
  Scale,
  Search,
  ShieldAlert,
  Tv,
  X,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { catalogService } from '../../../services/catalogService';
import { crmService } from '../../../services/crmService';
import { inventoryService } from '../../../services/inventoryService';
import { orderService } from '../../../services/orderService';
import { generateMessageId } from '../../../services/apiClient';
import {
  ROUNDING_MODES,
  TRADING_GRID_PROFILES,
  computeBuybackRow,
  computeSaleRow,
  computeTradingSettlement,
  createEmptyBuybackRow,
  createEmptySaleRow,
  formatGridNumber,
  resolveDefaultProfileByIndustry,
} from '../../../utils/tradingGridEngine';
import HighDensityEditableGrid from '../../../components/pos/HighDensityEditableGrid';
import CustomerCombobox from '../../../components/pos/CustomerCombobox';
import ReceiptPrintModal from '../../../components/pos/ReceiptPrintModal';
import './TradingGridPosPage.css';

function buildPreviewOrderNo() {
  const d = new Date();
  const yy = String(d.getFullYear()).slice(-2);
  const mm = String(d.getMonth() + 1).padStart(2, '0');
  const dd = String(d.getDate()).padStart(2, '0');
  return `${yy}-${mm}-${dd}-DRAFT`;
}

export default function TradingGridPosPage() {
  const { activeOrg, adminUser } = useTenantAuth();
  const defaultProfile = useMemo(
    () => resolveDefaultProfileByIndustry(activeOrg?.primaryIndustryCode),
    [activeOrg?.primaryIndustryCode]
  );

  const [profileCode, setProfileCode] = useState(defaultProfile);
  useEffect(() => {
    setProfileCode(defaultProfile);
  }, [defaultProfile]);

  const profile = TRADING_GRID_PROFILES[profileCode] || TRADING_GRID_PROFILES.WHOLESALE_B2B;

  const [isFullscreen, setIsFullscreen] = useState(false);
  const [warehouses, setWarehouses] = useState([]);
  const [warehouseRef, setWarehouseRef] = useState('HCM-MAIN');
  const [roundingMode, setRoundingMode] = useState('KEEP');
  const [orderNo, setOrderNo] = useState(buildPreviewOrderNo);
  const [eInvoiceCode, setEInvoiceCode] = useState('');
  const [eInvoiceNo, setEInvoiceNo] = useState('');
  const [preOrderNo, setPreOrderNo] = useState('');
  const [salespersonName, setSalespersonName] = useState(adminUser?.displayName || adminUser?.username || 'Thu ngân');
  const [orderNotes, setOrderNotes] = useState('');
  const [docStatus, setDocStatus] = useState('DRAFT'); // DRAFT | COMPLETED
  const [idempotencyKey, setIdempotencyKey] = useState(() => generateMessageId());

  // Customer & CRM trading summary
  const [selectedCustomer, setSelectedCustomer] = useState(null);
  const [crmSummary, setCrmSummary] = useState({ previousDebt: 0, availableLoyaltyPoints: 0, pointToVndRate: 1000 });

  // Quick product lookup bar (F2)
  const scanInputRef = useRef(null);
  const [scanKeyword, setScanKeyword] = useState('');
  const [scanHits, setScanHits] = useState([]);
  const [searching, setSearching] = useState(false);
  const [scheduleMap, setScheduleMap] = useState({});

  // Dual Grids state
  const [saleRows, setSaleRows] = useState(() => [createEmptySaleRow(defaultProfile)]);
  const [buybackRows, setBuybackRows] = useState([]);

  // Settlement fields
  const [prepaidApplied, setPrepaidApplied] = useState(0);
  const [extraMaterial, setExtraMaterial] = useState(0);
  const [extraLabor, setExtraLabor] = useState(0);
  const [orderDiscountPct, setOrderDiscountPct] = useState(0);
  const [orderDiscountAmount, setOrderDiscountAmount] = useState(0);
  const [loyaltyPointsRedeemed, setLoyaltyPointsRedeemed] = useState(0);
  const [cardAmount, setCardAmount] = useState(0);
  const [cashAmount, setCashAmount] = useState(0);
  const [autoFillCash, setAutoFillCash] = useState(true);

  // Operational UI state
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [savedOrder, setSavedOrder] = useState(null);
  const [showRecentDrawer, setShowRecentDrawer] = useState(false);
  const [recentOrders, setRecentOrders] = useState([]);
  const [printOrderData, setPrintOrderData] = useState(null);

  // Load warehouses & daily price board on org change
  useEffect(() => {
    let alive = true;
    inventoryService
      .getWarehouses()
      .then((list) => {
        if (!alive || !Array.isArray(list) || list.length === 0) return;
        setWarehouses(list);
        const def = list.find((w) => w.isDefaultWarehouse || w.IsDefaultWarehouse) || list[0];
        const code = def?.warehouseCode || def?.WarehouseCode;
        if (code) setWarehouseRef(code);
      })
      .catch(() => {});

    catalogService
      .getDailyPriceBoard?.()
      ?.then((res) => {
        if (!alive) return;
        const items = Array.isArray(res) ? res : res?.items || res?.data || [];
        const map = {};
        items.forEach((it) => {
          const code = it.itemCode || it.ItemCode;
          if (code) map[code] = it;
        });
        setScheduleMap(map);
      })
      .catch(() => {});

    return () => {
      alive = false;
    };
  }, [activeOrg?.organizationId]);

  // Load CRM trading summary (PreviousDebt + LoyaltyPoints) when customer changes
  useEffect(() => {
    const custId = selectedCustomer?.customerId || selectedCustomer?.CustomerId;
    if (!custId) {
      setCrmSummary({ previousDebt: 0, availableLoyaltyPoints: 0, pointToVndRate: 1000 });
      setLoyaltyPointsRedeemed(0);
      return;
    }
    let alive = true;
    crmService
      .getCustomerTradingSummary(custId)
      .then((data) => {
        if (!alive || !data) return;
        setCrmSummary({
          previousDebt: Number(data.PreviousDebt ?? data.previousDebt ?? 0),
          availableLoyaltyPoints: Number(data.AvailableLoyaltyPoints ?? data.availableLoyaltyPoints ?? 0),
          pointToVndRate: Number(data.PointToVndRate ?? data.pointToVndRate ?? 1000),
        });
      })
      .catch(() => {});
    return () => {
      alive = false;
    };
  }, [selectedCustomer]);

  // Recompute all rows whenever profile or rounding mode changes
  const computedSaleRows = useMemo(
    () => saleRows.map((r) => computeSaleRow(r, profileCode, roundingMode)),
    [saleRows, profileCode, roundingMode]
  );

  const computedBuybackRows = useMemo(
    () => buybackRows.map((r) => computeBuybackRow(r, profileCode, roundingMode)),
    [buybackRows, profileCode, roundingMode]
  );

  const totalGoldPlusStoneWeight = useMemo(
    () =>
      computedSaleRows.reduce(
        (acc, r) => acc + (Number(r.effectiveWeight) || 0) + (Number(r.stoneWeight) || 0),
        0
      ),
    [computedSaleRows]
  );

  const settlement = useMemo(
    () =>
      computeTradingSettlement({
        saleRows: computedSaleRows,
        buybackRows: computedBuybackRows,
        roundingMode,
        prepaidAppliedAmount: prepaidApplied,
        extraMaterialAmount: extraMaterial,
        extraLaborAmount: extraLabor,
        orderDiscountPct,
        orderDiscountAmount,
        loyaltyPointsRedeemed,
        loyaltyPointToVndRate: crmSummary.pointToVndRate,
        cardAmount,
        cashAmount: autoFillCash ? Math.max(0, Math.abs(
          (computedSaleRows.reduce((s, r) => s + r.lineTotal, 0) -
            computedBuybackRows.reduce((s, r) => s + r.lineTotal, 0) -
            prepaidApplied +
            extraMaterial +
            extraLabor -
            orderDiscountAmount -
            loyaltyPointsRedeemed * crmSummary.pointToVndRate)
        ) - cardAmount) : cashAmount,
      }),
    [
      computedSaleRows,
      computedBuybackRows,
      roundingMode,
      prepaidApplied,
      extraMaterial,
      extraLabor,
      orderDiscountPct,
      orderDiscountAmount,
      loyaltyPointsRedeemed,
      crmSummary.pointToVndRate,
      cardAmount,
      cashAmount,
      autoFillCash,
    ]
  );

  const effectiveCashAmount = useMemo(() => {
    if (!autoFillCash) return cashAmount;
    return Math.max(0, Math.abs(settlement.netSettlement) - Math.max(0, Number(cardAmount) || 0));
  }, [autoFillCash, cashAmount, settlement.netSettlement, cardAmount]);

  const effectiveSettlement = useMemo(
    () =>
      computeTradingSettlement({
        saleRows: computedSaleRows,
        buybackRows: computedBuybackRows,
        roundingMode,
        prepaidAppliedAmount: prepaidApplied,
        extraMaterialAmount: extraMaterial,
        extraLaborAmount: extraLabor,
        orderDiscountPct,
        orderDiscountAmount,
        loyaltyPointsRedeemed,
        loyaltyPointToVndRate: crmSummary.pointToVndRate,
        cardAmount,
        cashAmount: effectiveCashAmount,
      }),
    [
      computedSaleRows,
      computedBuybackRows,
      roundingMode,
      prepaidApplied,
      extraMaterial,
      extraLabor,
      orderDiscountPct,
      orderDiscountAmount,
      loyaltyPointsRedeemed,
      crmSummary.pointToVndRate,
      cardAmount,
      effectiveCashAmount,
    ]
  );

  // Handlers for Grid 1 (Sale) & Grid 2 (Buyback)
  const handleSaleCellChange = useCallback((rowId, field, value) => {
    setSaleRows((prev) => prev.map((r) => (r.id === rowId ? { ...r, [field]: value } : r)));
  }, []);

  const handleBuybackCellChange = useCallback((rowId, field, value) => {
    setBuybackRows((prev) => prev.map((r) => (r.id === rowId ? { ...r, [field]: value } : r)));
  }, []);

  const handleAddSaleRow = useCallback(() => {
    setSaleRows((prev) => [...prev, createEmptySaleRow(profileCode)]);
  }, [profileCode]);

  const handleAddBuybackRow = useCallback(() => {
    setBuybackRows((prev) => [...prev, createEmptyBuybackRow()]);
  }, []);

  const handleDeleteSaleRow = useCallback((rowId) => {
    setSaleRows((prev) => prev.filter((r) => r.id !== rowId));
  }, []);

  const handleDeleteBuybackRow = useCallback((rowId) => {
    setBuybackRows((prev) => prev.filter((r) => r.id !== rowId));
  }, []);

  // Product lookup from Catalog API
  const handleSearchCatalog = async (e) => {
    if (e) e.preventDefault();
    if (!scanKeyword.trim()) return;
    setSearching(true);
    try {
      const res = await catalogService.getProductsPaged({ search: scanKeyword.trim(), page: 1, pageSize: 10 });
      const hits = Array.isArray(res) ? res : res?.items || res?.data || [];
      setScanHits(hits.slice(0, 8));
      if (hits.length === 1) {
        addCatalogHitToSaleGrid(hits[0]);
        setScanKeyword('');
        setScanHits([]);
      }
    } catch {
      setScanHits([]);
    } finally {
      setSearching(false);
    }
  };

  const addCatalogHitToSaleGrid = (hit) => {
    const sched = hit.priceScheduleItemCode ? scheduleMap[hit.priceScheduleItemCode] : null;
    const sellPrice = Number(hit.scheduleSellPrice ?? sched?.sellPrice ?? hit.currentPrice ?? 0);
    const newRow = {
      ...createEmptySaleRow(profileCode),
      productRef: hit.productId || hit.ProductId || null,
      variantRef: hit.variantId || hit.VariantId || hit.defaultVariantId || null,
      skuCode: hit.skuCode || hit.productCode || '',
      productName: hit.variantName || hit.productName || '',
      itemGroupName: hit.categoryName || '',
      materialTypeName: hit.priceScheduleItemCode || hit.brandName || '',
      unitCode: hit.baseUnitCode || 'PCS',
      unitPrice: sellPrice,
      netWeight: profileCode === 'GOLD_TRADING' ? 1 : 0,
      qty: 1,
    };
    setSaleRows((prev) => {
      // Replace single blank starter row if untouched
      if (prev.length === 1 && !prev[0].skuCode && !prev[0].productName && Number(prev[0].unitPrice) === 0) {
        return [newRow];
      }
      return [...prev, newRow];
    });
  };

  const handleResetNewOrder = useCallback(() => {
    setOrderNo(buildPreviewOrderNo());
    setEInvoiceCode('');
    setEInvoiceNo('');
    setPreOrderNo('');
    setOrderNotes('');
    setDocStatus('DRAFT');
    setIdempotencyKey(generateMessageId());
    setSaleRows([createEmptySaleRow(profileCode)]);
    setBuybackRows([]);
    setPrepaidApplied(0);
    setExtraMaterial(0);
    setExtraLabor(0);
    setOrderDiscountPct(0);
    setOrderDiscountAmount(0);
    setLoyaltyPointsRedeemed(0);
    setCardAmount(0);
    setCashAmount(0);
    setAutoFillCash(true);
    setSavedOrder(null);
    setError('');
    setNotice('');
  }, [profileCode]);

  const handleLoadRecent = useCallback(async () => {
    setShowRecentDrawer(true);
    try {
      const list = await orderService.getRecentTradingOrders(50);
      setRecentOrders(Array.isArray(list) ? list : []);
    } catch {
      setRecentOrders([]);
    }
  }, []);

  const handleSettle = useCallback(async () => {
    setError('');
    setNotice('');

    const validSales = computedSaleRows.filter(
      (r) => r.skuCode?.trim() || r.productName?.trim() || Number(r.lineTotal) > 0
    );
    const validBuybacks = computedBuybackRows.filter(
      (r) => r.materialTypeName?.trim() || r.productName?.trim() || Number(r.lineTotal) > 0
    );

    if (validSales.length === 0 && validBuybacks.length === 0) {
      setError('Vui lòng nhập ít nhất 1 dòng Hàng mới hoặc Hàng cũ / Thu đổi trước khi quyết toán.');
      return;
    }

    const isPayout = effectiveSettlement.isPayout;
    const direction = isPayout ? 'OUTBOUND' : 'INBOUND';
    const payments = [];
    if (Number(cardAmount) > 0) {
      payments.push({
        paymentMethod: isPayout ? 'BANK_TRANSFER_OUT' : 'CARD',
        paymentDirection: direction,
        amount: Number(cardAmount),
      });
    }
    if (Number(effectiveCashAmount) > 0) {
      payments.push({
        paymentMethod: isPayout ? 'CASH_PAYOUT' : 'CASH',
        paymentDirection: direction,
        amount: Number(effectiveCashAmount),
        tenderedAmount: Number(effectiveCashAmount),
      });
    }

    setSubmitting(true);
    try {
      const res = await orderService.settleTradingOrder({
        idempotencyKey,
        tradingProfileCode: profileCode,
        warehouseRef,
        customerId: selectedCustomer?.customerId || selectedCustomer?.CustomerId || null,
        customerRef: selectedCustomer?.customerCode || selectedCustomer?.CustomerCode || null,
        customerName: selectedCustomer?.fullName || selectedCustomer?.FullName || 'Khách lẻ tại quầy',
        customerPhone: selectedCustomer?.phone || selectedCustomer?.Phone || null,
        salespersonUserId: adminUser?.userId || null,
        salespersonName,
        preOrderNoSnapshot: preOrderNo || null,
        roundingMode,
        prepaidAppliedAmount: Number(prepaidApplied) || 0,
        previousDebtSnapshot: crmSummary.previousDebt,
        extraMaterialAmount: Number(extraMaterial) || 0,
        extraLaborAmount: Number(extraLabor) || 0,
        orderDiscountPct: Number(orderDiscountPct) || 0,
        orderDiscountAmount: Number(orderDiscountAmount) || 0,
        loyaltyPointsRedeemed: Number(loyaltyPointsRedeemed) || 0,
        loyaltyPointToVndRate: crmSummary.pointToVndRate,
        notes: orderNotes || null,
        saleLines: validSales,
        buybackLines: validBuybacks,
        payments,
      });

      const ord = res?.data?.order || res?.order || null;
      const newOrderNo = ord?.OrderNo || ord?.orderNo || orderNo;
      setOrderNo(newOrderNo);
      setDocStatus('COMPLETED');
      setSavedOrder(ord);
      setNotice(`Đã quyết toán thành công phiếu ${newOrderNo}!`);
    } catch (err) {
      setError(err?.message || 'Quyết toán phiếu giao dịch thất bại.');
    } finally {
      setSubmitting(false);
    }
  }, [
    computedSaleRows,
    computedBuybackRows,
    effectiveSettlement.isPayout,
    cardAmount,
    effectiveCashAmount,
    idempotencyKey,
    profileCode,
    warehouseRef,
    selectedCustomer,
    adminUser?.userId,
    salespersonName,
    preOrderNo,
    roundingMode,
    prepaidApplied,
    crmSummary.previousDebt,
    crmSummary.pointToVndRate,
    extraMaterial,
    extraLabor,
    orderDiscountPct,
    orderDiscountAmount,
    loyaltyPointsRedeemed,
    orderNotes,
    orderNo,
  ]);

  const handleIssueEInvoice = async () => {
    const ordId = savedOrder?.OrderId || savedOrder?.orderId;
    if (!ordId) {
      setError('Vui lòng bấm Thanh toán (F9) lưu phiếu trước khi Xuất HĐĐT.');
      return;
    }
    setError('');
    try {
      const res = await orderService.issueInvoice(ordId, {
        buyerName: selectedCustomer?.fullName || 'Khách lẻ',
        buyerTaxCode: selectedCustomer?.taxCode || '',
      });
      const inv = res?.data || res;
      setEInvoiceNo(inv?.invoiceNo || inv?.InvoiceNo || 'Đã phát hành');
      setEInvoiceCode(inv?.invoiceSeries || inv?.InvoiceSeries || '1C26TYY');
      setNotice('Đã xuất Hóa đơn điện tử (HĐĐT) thành công!');
    } catch (err) {
      setError(err?.message || 'Xuất HĐĐT thất bại.');
    }
  };

  const handleOpenPrint = (docKind) => {
    setPrintOrderData({
      orderId: savedOrder?.OrderId || savedOrder?.orderId || idempotencyKey,
      orderNo,
      documentKind: docKind,
      customerName: selectedCustomer?.fullName || 'Khách lẻ tại quầy',
      customerPhone: selectedCustomer?.phone || '',
      grandTotal: effectiveSettlement.saleTotal,
      buybackTotal: effectiveSettlement.buybackTotal,
      netSettlementAmount: effectiveSettlement.netSettlement,
      paidAmount: effectiveSettlement.totalPaid,
      lines: [
        ...computedSaleRows.map((r) => ({ ...r, productNameSnapshot: r.productName || r.skuCode })),
        ...computedBuybackRows.map((r) => ({ ...r, productNameSnapshot: `[THU ĐỔI] ${r.materialTypeName || r.productName}` })),
      ],
    });
  };

  // Global keyboard shortcuts (F1, F2, F4, F9, F10)
  useEffect(() => {
    const onKey = (e) => {
      if (e.key === 'F1') {
        e.preventDefault();
        handleResetNewOrder();
      } else if (e.key === 'F2') {
        e.preventDefault();
        scanInputRef.current?.focus();
      } else if (e.key === 'F4') {
        e.preventDefault();
        handleAddBuybackRow();
      } else if (e.key === 'F9') {
        e.preventDefault();
        handleSettle();
      } else if (e.key === 'F10') {
        e.preventDefault();
        handleLoadRecent();
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [handleResetNewOrder, handleAddBuybackRow, handleSettle, handleLoadRecent]);

  return (
    <div className={`tg-workspace ${isFullscreen ? 'tg-workspace--fullscreen' : ''}`}>
      <h1 className="sr-only">Giao dịch Mua bán Dạng lưới (Trading Grid POS) — {activeOrg?.organizationName || 'ERP ELITE'}</h1>
      {/* 1. TOP COMMAND RIBBON */}
      <div className="tg-ribbon">
        <div className="tg-ribbon__group">
          <button type="button" className="tg-ribbon-btn tg-ribbon-btn--primary" onClick={handleResetNewOrder}>
            <Plus size={14} /> Phiếu mới (F1)
          </button>
          <button type="button" className="tg-ribbon-btn" onClick={handleAddBuybackRow}>
            <ArrowRightLeft size={14} /> Nhập Thu đổi (F4)
          </button>
          <button type="button" className="tg-ribbon-btn" onClick={handleLoadRecent}>
            <ClipboardList size={14} /> Tra cứu GD (F10)
          </button>
          <a href="/price-board" target="_blank" rel="noreferrer" className="tg-ribbon-btn" style={{ textDecoration: 'none' }}>
            <Tv size={14} /> Bảng giá Live
          </a>
        </div>

        <div className="tg-ribbon__group">
          <div className="tg-field">
            <label htmlFor="tg-profile-select">Profile lưới:</label>
            <select
              id="tg-profile-select"
              className="tg-input-sm"
              value={profileCode}
              onChange={(e) => setProfileCode(e.target.value)}
            >
              {Object.values(TRADING_GRID_PROFILES).map((p) => (
                <option key={p.code} value={p.code}>{p.label}</option>
              ))}
            </select>
          </div>
          <div className="tg-field">
            <label htmlFor="tg-wh-select">Kho/Quầy:</label>
            <select
              id="tg-wh-select"
              className="tg-input-sm"
              value={warehouseRef}
              onChange={(e) => setWarehouseRef(e.target.value)}
            >
              {warehouses.length === 0 ? (
                <option value={warehouseRef}>{warehouseRef}</option>
              ) : (
                warehouses.map((w) => {
                  const code = w.warehouseCode || w.WarehouseCode;
                  return <option key={code} value={code}>{w.warehouseName || w.WarehouseName || code}</option>;
                })
              )}
            </select>
          </div>
          <button type="button" className="tg-ribbon-btn" onClick={() => setIsFullscreen((v) => !v)}>
            {isFullscreen ? <><Minimize2 size={14} /> Thu gọn</> : <><Maximize2 size={14} /> Toàn màn hình</>}
          </button>
        </div>
      </div>

      {error && (
        <div className="alert alert-danger" role="alert" style={{ padding: '0.45rem 0.75rem', display: 'flex', alignItems: 'center', gap: 6 }}>
          <ShieldAlert size={16} /> <span>{error}</span>
        </div>
      )}
      {notice && (
        <div className="alert alert-success" role="status" style={{ padding: '0.45rem 0.75rem', display: 'flex', alignItems: 'center', gap: 6 }}>
          <CheckCircle2 size={16} /> <span>{notice}</span>
        </div>
      )}

      {/* 2. HIGH-DENSITY 2-ROW DOCUMENT HEADER */}
      <div className="tg-doc-header">
        <div className="tg-doc-row">
          <div className="tg-field">
            <label>Ngày:</label>
            <span className="tg-input-sm">{new Date().toLocaleDateString('vi-VN')}</span>
          </div>
          <div className="tg-field">
            <label>Số HĐ:</label>
            <span className="tg-input-sm tg-order-no">{orderNo}</span>
          </div>
          <div className="tg-field">
            <label>Mã HĐĐT:</label>
            <input className="tg-input-sm" style={{ width: 100 }} value={eInvoiceCode} onChange={(e) => setEInvoiceCode(e.target.value)} placeholder="1C26TYY" />
          </div>
          <div className="tg-field">
            <label>Số HĐĐT:</label>
            <input className="tg-input-sm" style={{ width: 95 }} value={eInvoiceNo} onChange={(e) => setEInvoiceNo(e.target.value)} placeholder="Tự cấp" />
          </div>
          <div className="tg-field" style={{ flex: '1 1 260px' }}>
            <label>Khách hàng:</label>
            <div style={{ flex: 1, minWidth: 210 }}>
              <CustomerCombobox value={selectedCustomer} onChange={setSelectedCustomer} />
            </div>
          </div>
        </div>

        <div className="tg-doc-row">
          <div className="tg-field">
            <label>NV bán:</label>
            <input className="tg-input-sm" style={{ width: 145 }} value={salespersonName} onChange={(e) => setSalespersonName(e.target.value)} />
          </div>
          <div className="tg-field">
            <label>Mã HĐ đặt hàng:</label>
            <input className="tg-input-sm" style={{ width: 115 }} value={preOrderNo} onChange={(e) => setPreOrderNo(e.target.value)} placeholder="Không có" />
          </div>
          {profile.showWeightHeader && (
            <div className="tg-field">
              <label>Tổng TL + Hột:</label>
              <span className="tg-input-sm" style={{ fontWeight: 700 }}>{formatGridNumber(totalGoldPlusStoneWeight, 2)}</span>
            </div>
          )}
          <div className="tg-field">
            <label>Làm tròn:</label>
            <select className="tg-input-sm" value={roundingMode} onChange={(e) => setRoundingMode(e.target.value)}>
              {ROUNDING_MODES.map((m) => <option key={m.value} value={m.value}>{m.label}</option>)}
            </select>
          </div>
          <div className="tg-field">
            <label>Tình trạng:</label>
            <span className={`badge ${docStatus === 'COMPLETED' ? 'badge-success' : 'badge-warning'}`}>
              {docStatus === 'COMPLETED' ? 'Hoàn tất' : 'Đang lập phiếu'}
            </span>
          </div>
          <div className="tg-field" style={{ marginLeft: 'auto' }}>
            <form onSubmit={handleSearchCatalog} style={{ display: 'flex', gap: 4 }}>
              <div style={{ position: 'relative' }}>
                <Barcode size={14} style={{ position: 'absolute', left: 7, top: '50%', transform: 'translateY(-50%)', opacity: 0.6 }} />
                <input
                  ref={scanInputRef}
                  className="tg-input-sm"
                  style={{ paddingLeft: 25, width: 210 }}
                  placeholder="Quét mã / tìm hàng (F2)..."
                  value={scanKeyword}
                  onChange={(e) => setScanKeyword(e.target.value)}
                />
              </div>
              <button type="submit" className="tg-ribbon-btn" disabled={searching}>
                <Search size={13} /> Tìm
              </button>
            </form>
          </div>
        </div>

        {scanHits.length > 0 && (
          <div className="tg-scan-results">
            {scanHits.map((hit, i) => (
              <button
                key={hit.variantId || hit.productId || i}
                type="button"
                className="tg-scan-chip"
                onClick={() => {
                  addCatalogHitToSaleGrid(hit);
                  setScanHits([]);
                  setScanKeyword('');
                }}
              >
                <strong>{hit.skuCode || hit.productCode}</strong> · {hit.variantName || hit.productName} ({formatGridNumber(hit.currentPrice || 0)}đ)
              </button>
            ))}
          </div>
        )}
      </div>

      {/* 3. TOP GRID — HÀNG MỚI / BÁN RA */}
      <HighDensityEditableGrid
        gridId="tg-sale-grid"
        title={profile.saleTitle}
        badgeText={`${computedSaleRows.length} dòng · Enter chuyển ô · ↑↓ đổi dòng`}
        columns={profile.saleColumns}
        rows={computedSaleRows}
        onChangeCell={handleSaleCellChange}
        onAddRow={handleAddSaleRow}
        onDeleteRow={handleDeleteSaleRow}
        emptyPlaceholder="Click vào đây để thêm dòng hàng bán mới (hoặc nhấn Enter ở cột cuối)..."
        accentTone="sale"
        minHeight={185}
      />

      {/* 4. BOTTOM SPLIT — LEFT: BUYBACK GRID | RIGHT: 2-WAY SETTLEMENT PANEL */}
      <div className="tg-bottom-split">
        <HighDensityEditableGrid
          gridId="tg-buyback-grid"
          title={profile.buybackTitle}
          badgeText={`${computedBuybackRows.length} dòng thu đổi`}
          columns={profile.buybackColumns}
          rows={computedBuybackRows}
          onChangeCell={handleBuybackCellChange}
          onAddRow={handleAddBuybackRow}
          onDeleteRow={handleDeleteBuybackRow}
          emptyPlaceholder={profile.buybackPlaceholder}
          accentTone="buyback"
          minHeight={165}
        />

        {/* RIGHT: SETTLEMENT & MULTI-PAYMENT PANEL */}
        <section className="tg-settlement" aria-label="Bảng quyết toán thanh toán">
          <div className={`tg-net-banner ${effectiveSettlement.isPayout ? 'tg-net-banner--payout' : ''}`}>
            <span className="tg-net-banner__label">
              {effectiveSettlement.isPayout ? 'Phải chi khách:' : 'Phải thu:'}
            </span>
            <span className="tg-net-banner__amount">
              {formatGridNumber(Math.abs(effectiveSettlement.netSettlement))}
            </span>
          </div>

          <div className="tg-settle-grid">
            <div className="tg-settle-row">
              <label>{profile.newAmountLabel}</label>
              <input className="tg-settle-val tg-settle-val--readonly" readOnly value={formatGridNumber(effectiveSettlement.saleTotal)} />
            </div>
            <div className="tg-settle-row">
              <label>{profile.oldAmountLabel}</label>
              <input className="tg-settle-val tg-settle-val--readonly" readOnly value={formatGridNumber(effectiveSettlement.buybackTotal)} />
            </div>

            <div className="tg-settle-row">
              <label>Còn lại</label>
              <input className="tg-settle-val tg-settle-val--readonly" readOnly value={formatGridNumber(effectiveSettlement.remainder)} />
            </div>
            <div className="tg-settle-row">
              <label>Nợ cũ (CRM)</label>
              <input className="tg-settle-val tg-settle-val--readonly" readOnly value={formatGridNumber(crmSummary.previousDebt)} />
            </div>

            <div className="tg-settle-row">
              <label>Tiền trả trước</label>
              <input type="number" className="tg-settle-val" value={prepaidApplied} onChange={(e) => setPrepaidApplied(Number(e.target.value) || 0)} />
            </div>
            <div className="tg-settle-row">
              <label>{profile.extraLaborLabel}</label>
              <input type="number" className="tg-settle-val" value={extraLabor} onChange={(e) => setExtraLabor(Number(e.target.value) || 0)} />
            </div>

            <div className="tg-settle-row">
              <label>{profile.extraMaterialLabel}</label>
              <input type="number" className="tg-settle-val" value={extraMaterial} onChange={(e) => setExtraMaterial(Number(e.target.value) || 0)} />
            </div>
            <div className="tg-settle-row">
              <label>Tiền bớt</label>
              <input type="number" className="tg-settle-val" value={orderDiscountAmount} onChange={(e) => setOrderDiscountAmount(Number(e.target.value) || 0)} />
            </div>

            <div className="tg-settle-row">
              <label>% Giảm giá</label>
              <input type="number" step="0.5" min="0" max="100" className="tg-settle-val" value={orderDiscountPct} onChange={(e) => setOrderDiscountPct(Number(e.target.value) || 0)} />
            </div>
            <div className="tg-settle-row">
              <label style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                <Award size={12} /> Đổi điểm ({crmSummary.availableLoyaltyPoints})
              </label>
              <input
                type="number"
                min="0"
                max={crmSummary.availableLoyaltyPoints}
                className="tg-settle-val"
                value={loyaltyPointsRedeemed}
                onChange={(e) => setLoyaltyPointsRedeemed(Math.min(crmSummary.availableLoyaltyPoints, Math.max(0, Number(e.target.value) || 0)))}
              />
            </div>

            <div className="tg-settle-row">
              <label>Tổng tiền KM</label>
              <input className="tg-settle-val tg-settle-val--readonly" readOnly value={formatGridNumber(effectiveSettlement.totalPromoDiscount)} />
            </div>
            <div className="tg-settle-row">
              <label>Tiền nợ (Ghi AR)</label>
              <input
                className={`tg-settle-val ${effectiveSettlement.debtCreated > 0 ? 'tg-settle-val--debt' : 'tg-settle-val--readonly'}`}
                readOnly
                value={formatGridNumber(effectiveSettlement.debtCreated)}
              />
            </div>

            <div className="tg-settle-row">
              <label>Thanh toán thẻ / CK</label>
              <input
                type="number"
                min="0"
                className="tg-settle-val"
                value={cardAmount}
                onChange={(e) => setCardAmount(Math.max(0, Number(e.target.value) || 0))}
              />
            </div>
            <div className="tg-settle-row">
              <label>Thanh toán tiền mặt</label>
              <input
                type="number"
                min="0"
                className="tg-settle-val"
                value={effectiveCashAmount}
                onChange={(e) => {
                  setAutoFillCash(false);
                  setCashAmount(Math.max(0, Number(e.target.value) || 0));
                }}
              />
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: '0.76rem', paddingTop: '0.2rem' }}>
            <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, cursor: 'pointer' }}>
              <input type="checkbox" checked={autoFillCash} onChange={(e) => setAutoFillCash(e.target.checked)} />
              Tự động cân bằng tiền mặt (TT hết)
            </label>
            <strong>Khách trả: {formatGridNumber(effectiveSettlement.totalPaid)} đ</strong>
          </div>
        </section>
      </div>

      {/* 5. BOTTOM ACTION BAR */}
      <div className="tg-action-bar">
        <div className="tg-ribbon__group">
          <button type="button" className="tg-ribbon-btn" onClick={handleResetNewOrder}>
            <Plus size={14} /> Thêm (F1)
          </button>
          <button type="button" className="tg-ribbon-btn tg-ribbon-btn--primary" onClick={handleSettle} disabled={submitting}>
            <CreditCard size={14} /> {submitting ? 'Đang quyết toán...' : 'Thanh toán & Lưu (F9)'}
          </button>
          <button
            type="button"
            className="tg-ribbon-btn"
            onClick={() => {
              setAutoFillCash(true);
              setCardAmount(0);
            }}
          >
            <Scale size={14} /> TT hết tiền mặt
          </button>
          <button type="button" className="tg-ribbon-btn" onClick={handleLoadRecent}>
            <ClipboardList size={14} /> Danh sách (F10)
          </button>
        </div>

        <div className="tg-ribbon__group">
          <button type="button" className="tg-ribbon-btn" onClick={handleIssueEInvoice} disabled={!savedOrder}>
            <FileCheck2 size={14} /> Xuất HĐĐT
          </button>
          <button type="button" className="tg-ribbon-btn" onClick={() => handleOpenPrint('PACKING_LIST')}>
            <Printer size={14} /> In DS Hàng
          </button>
          <button type="button" className="tg-ribbon-btn" onClick={() => handleOpenPrint('RECEIPT')}>
            <Printer size={14} /> In Phiếu thu
          </button>
          <button type="button" className="tg-ribbon-btn" onClick={() => handleOpenPrint('BUYBACK_STATEMENT')}>
            <Printer size={14} /> In Bảng kê
          </button>
          <button type="button" className="tg-ribbon-btn" onClick={() => handleOpenPrint('SALES_ORDER')}>
            <Printer size={14} /> In HĐ
          </button>
        </div>
      </div>

      {/* 6. STATUS BAR */}
      <div className="tg-status-bar">
        <span>NV: <strong>{salespersonName}</strong> · Doanh nghiệp: <strong>{activeOrg?.organizationName}</strong></span>
        <span>Kho xuất: <code>{warehouseRef}</code> · Profile: <code>{profileCode}</code> · Phím tắt: F1 Mới · F2 Quét · F4 Thu đổi · F9 Thanh toán · F10 DS</span>
      </div>

      {/* DRAWER F10: DANH SÁCH GIAO DỊCH GẦN ĐÂY */}
      {showRecentDrawer && (
        <div className="modal-overlay" role="dialog" aria-modal="true">
          <div className="modal-content card" style={{ maxWidth: 920, width: '95%', maxHeight: '85vh', overflowY: 'auto', padding: '1rem' }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
              <h3 style={{ margin: 0 }}>Danh sách Giao dịch Quầy Lưới Gần Đây</h3>
              <div style={{ display: 'flex', gap: '0.4rem' }}>
                <button type="button" className="tg-ribbon-btn" onClick={handleLoadRecent}><RefreshCw size={13} /> Tải lại</button>
                <button type="button" className="tg-ribbon-btn" onClick={() => setShowRecentDrawer(false)}><X size={14} /> Đóng</button>
              </div>
            </div>
            <table className="data-table" style={{ width: '100%', fontSize: '0.82rem' }}>
              <thead>
                <tr>
                  <th>Số HĐ</th>
                  <th>Loại GD</th>
                  <th>Khách hàng</th>
                  <th style={{ textAlign: 'right' }}>Hàng mới</th>
                  <th style={{ textAlign: 'right' }}>Thu đổi</th>
                  <th style={{ textAlign: 'right' }}>Phải thu/chi</th>
                  <th style={{ textAlign: 'right' }}>Ghi nợ AR</th>
                  <th>HĐĐT</th>
                </tr>
              </thead>
              <tbody>
                {recentOrders.map((o) => (
                  <tr key={o.OrderId || o.orderId}>
                    <td><strong>{o.OrderNo || o.orderNo}</strong></td>
                    <td><span className="badge">{o.TransactionType || o.transactionType}</span></td>
                    <td>{o.CustomerName || o.customerName || 'Khách lẻ'}</td>
                    <td style={{ textAlign: 'right' }}>{formatGridNumber(o.SubTotal ?? o.subTotal ?? 0)}</td>
                    <td style={{ textAlign: 'right' }}>{formatGridNumber(o.BuybackTotal ?? o.buybackTotal ?? 0)}</td>
                    <td style={{ textAlign: 'right', fontWeight: 700 }}>{formatGridNumber(o.NetSettlementAmount ?? o.netSettlementAmount ?? 0)}</td>
                    <td style={{ textAlign: 'right', color: '#dc2626' }}>{formatGridNumber(o.DebtCreatedAmount ?? o.debtCreatedAmount ?? 0)}</td>
                    <td>{o.InvoiceNo || o.invoiceNo || '—'}</td>
                  </tr>
                ))}
                {recentOrders.length === 0 && (
                  <tr><td colSpan={8} style={{ textAlign: 'center', padding: '1.2rem' }}>Chưa có giao dịch dạng lưới nào.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* PRINT MODAL (tái sử dụng 100% PrintService V11) */}
      {printOrderData && (
        <ReceiptPrintModal
          order={printOrderData}
          onClose={() => setPrintOrderData(null)}
        />
      )}
    </div>
  );
}
