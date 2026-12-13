import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowRightLeft,
  CheckCircle2,
  Clock,
  CreditCard,
  ExternalLink,
  GitMerge,
  Plus,
  Printer,
  QrCode,
  Receipt,
  RefreshCw,
  Send,
  ShieldAlert,
  SlidersHorizontal,
  Split,
  Trash2,
  Users,
  UtensilsCrossed,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { fnbService } from '../../../services/fnbService';
import { catalogService } from '../../../services/catalogService';
import { orderService } from '../../../services/orderService';
import { inventoryService } from '../../../services/inventoryService';

const fmtMoney = (v) => `${Math.round(Number(v) || 0).toLocaleString('vi-VN')} đ`;

const STATUS_META = {
  AVAILABLE: { label: 'Bàn trống', bg: 'rgba(22, 163, 74, 0.1)', border: '#16a34a', color: '#15803d' },
  OCCUPIED: { label: 'Đang phục vụ', bg: 'rgba(234, 88, 12, 0.12)', border: '#ea580c', color: '#c2410c' },
  BILL_PRINTED: { label: 'Đã tạm tính', bg: 'rgba(124, 58, 237, 0.12)', border: '#7c3aed', color: '#6d28d9' },
  RESERVED: { label: 'Đặt trước', bg: 'rgba(37, 99, 235, 0.1)', border: '#2563eb', color: '#1d4ed8' },
  CLEANING: { label: 'Đang dọn', bg: 'rgba(148, 163, 184, 0.15)', border: '#64748b', color: '#475569' },
};

const VOID_REASON_PRESETS = [
  'Khách đổi món',
  'Khách đợi lâu hủy món',
  'Nhập nhầm số lượng',
  'Bếp báo hết nguyên liệu',
];

function resolveItemPrice(item) {
  const candidates = [item?.currentPrice, item?.CurrentPrice, item?.sellingPrice, item?.SellingPrice, item?.basePrice, item?.BasePrice];
  for (const c of candidates) {
    const num = Number(c);
    if (Number.isFinite(num) && num > 0) return num;
  }
  return 0;
}

function buildQrMenuUrl(activeOrg, qrToken) {
  const slug = activeOrg?.slug || 'freshmart-fnb';
  const path = `/s/${slug}/qr/${qrToken}`;
  if (typeof window === 'undefined') return path;
  const portNum = Number(window.location.port);
  const isAdminPort = portNum >= 6001 && portNum <= 6099;
  if (isAdminPort && activeOrg?.storefrontPort) {
    return `${window.location.protocol}//${window.location.hostname}:${activeOrg.storefrontPort}${path}`;
  }
  return path;
}

export default function FnbFloorPosPage() {
  const { activeOrg } = useTenantAuth();
  const [zones, setZones] = useState([]);
  const [tables, setTables] = useState([]);
  const [openSplitBills, setOpenSplitBills] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [warehouseCode, setWarehouseCode] = useState('');
  const [modifierGroups, setModifierGroups] = useState([]);
  const [modifierOptions, setModifierOptions] = useState([]);

  const [activeZoneId, setActiveZoneId] = useState('ALL');
  const [selectedTableId, setSelectedTableId] = useState(null);
  // Active bill can be the main table ActiveOrderId OR any open split bill (SPL-*)
  const [selectedSplitOrderId, setSelectedSplitOrderId] = useState(null);
  const [activeOrderDetail, setActiveOrderDetail] = useState(null);
  const [menuItems, setMenuItems] = useState([]);
  const [menuSearch, setMenuSearch] = useState('');

  // Draft round cart before sending to Kitchen/Bar
  const [draftRound, setDraftRound] = useState([]);
  const [selectedStation, setSelectedStation] = useState('BAR');
  const [splitLineIds, setSplitLineIds] = useState([]);
  const [targetTableId, setTargetTableId] = useState('');
  const [paymentMethod, setPaymentMethod] = useState('CASH');
  const [discountAmount, setDiscountAmount] = useState(0);
  const [submittingCheckout, setSubmittingCheckout] = useState(false);

  // Modals: Setup Zone/Table, Void Reason, Modifier Picker
  const [showSetupModal, setShowSetupModal] = useState(false);
  const [newZone, setNewZone] = useState({ zoneCode: '', zoneName: '' });
  const [newTable, setNewTable] = useState({ zoneId: '', tableCode: '', tableName: '', seatCapacity: 4 });
  const [voidTargetLine, setVoidTargetLine] = useState(null);
  const [voidReasonInput, setVoidReasonInput] = useState('');
  const [modifierDraftIdx, setModifierDraftIdx] = useState(null);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const loadFloor = useCallback(async () => {
    setLoading(true);
    try {
      const [floor, prodRes, whList, modRes] = await Promise.all([
        fnbService.getFloorStatus(),
        catalogService.getProductsPaged({ page: 1, pageSize: 120 }).catch(() => ({ items: [] })),
        inventoryService.getWarehouses().catch(() => []),
        fnbService.getModifierGroups().catch(() => ({ groups: [], options: [] })),
      ]);
      setZones(floor.zones || []);
      setTables(floor.tables || []);
      setOpenSplitBills(floor.openSplitBills || []);

      const whRows = Array.isArray(whList) ? whList : [];
      setWarehouses(whRows);
      setWarehouseCode((prev) => {
        if (prev && whRows.some((w) => (w.warehouseCode || w.WarehouseCode) === prev)) return prev;
        const firstCode = whRows[0]?.warehouseCode || whRows[0]?.WarehouseCode || '';
        return firstCode;
      });

      setModifierGroups(modRes?.groups || []);
      setModifierOptions(modRes?.options || []);

      const rawItems = prodRes?.items || prodRes?.data?.items || (Array.isArray(prodRes) ? prodRes : []);
      const items = rawItems.filter((it) => {
        const role = String(it.itemRole || it.ItemRole || 'FINISHED_GOOD').toUpperCase();
        return role !== 'RAW_MATERIAL' && role !== 'PACKAGING' && (it.allowRetailPos ?? it.AllowRetailPos ?? true);
      });
      setMenuItems(items);
    } catch (err) {
      setError(err?.message || 'Không thể tải sơ đồ bàn F&B.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadFloor();
  }, [loadFloor]);

  const selectedTable = useMemo(
    () => tables.find((t) => (t.TableId || t.tableId) === selectedTableId) || null,
    [tables, selectedTableId]
  );

  const tableSplitBills = useMemo(() => {
    if (!selectedTableId) return [];
    return openSplitBills.filter((sp) => (sp.TableId || sp.tableId) === selectedTableId);
  }, [openSplitBills, selectedTableId]);

  const currentWorkingOrderId = selectedSplitOrderId || selectedTable?.ActiveOrderId || selectedTable?.activeOrderId || null;
  const isViewingSplitBill = Boolean(selectedSplitOrderId);

  const loadActiveOrder = useCallback(async (orderId) => {
    if (!orderId) {
      setActiveOrderDetail(null);
      return;
    }
    try {
      const detail = await orderService.getOrderById(orderId);
      setActiveOrderDetail(detail);
      setSplitLineIds([]);
    } catch {
      setActiveOrderDetail(null);
    }
  }, []);

  useEffect(() => {
    loadActiveOrder(currentWorkingOrderId);
  }, [currentWorkingOrderId, loadActiveOrder]);

  const filteredTables = useMemo(() => {
    if (activeZoneId === 'ALL') return tables;
    return tables.filter((t) => (t.ZoneId || t.zoneId) === activeZoneId);
  }, [tables, activeZoneId]);

  const filteredMenu = useMemo(() => {
    const kw = menuSearch.trim().toLowerCase();
    if (!kw) return menuItems.slice(0, 24);
    return menuItems
      .filter((m) => `${m.productName || ''} ${m.sku || ''} ${m.productCode || ''}`.toLowerCase().includes(kw))
      .slice(0, 24);
  }, [menuItems, menuSearch]);

  const activeLines = useMemo(() => {
    const raw = activeOrderDetail?.lines || activeOrderDetail?.Lines || [];
    return raw.filter((l) => (l.KitchenStatus || l.kitchenStatus) !== 'VOIDED');
  }, [activeOrderDetail]);

  const activeGrandTotal = useMemo(
    () => activeLines.reduce((s, l) => s + Number(l.LineTotal ?? l.lineTotal ?? 0), 0),
    [activeLines]
  );

  const handleSelectTable = (tableId) => {
    setSelectedTableId(tableId);
    setSelectedSplitOrderId(null);
    setDraftRound([]);
    setSplitLineIds([]);
  };

  const handleOpenTable = async () => {
    if (!selectedTable) return;
    setError('');
    setNotice('');
    try {
      const res = await fnbService.openTableTab(selectedTable.TableId || selectedTable.tableId, {
        warehouseRef: warehouseCode || undefined,
        guestCount: 2,
      });
      setNotice(`Đã mở bàn ${selectedTable.TableName} (${res?.data?.OrderNo || ''}).`);
      await loadFloor();
      const newOrdId = res?.data?.OrderId || res?.data?.orderId;
      if (newOrdId) await loadActiveOrder(newOrdId);
    } catch (err) {
      setError(err?.message || 'Không thể mở bàn.');
    }
  };

  const addMenuToDraft = (item) => {
    const price = resolveItemPrice(item);
    if (price <= 0) {
      setError(`Món "${item.productName || item.ProductName}" chưa được cấu hình giá bán hợp lệ (> 0). Vui lòng thiết lập giá trước khi gọi món.`);
      return;
    }
    setError('');
    const variantId = item.defaultVariantId || item.DefaultVariantId || item.variantId || item.productId;
    const productId = item.productId || item.ProductId || variantId;
    const stationCode = (item.prepStationCode || item.PrepStationCode || selectedStation || 'BAR').toUpperCase();

    setDraftRound((prev) => {
      const idx = prev.findIndex((x) => x.variantRef === variantId && !x.lineNotes && (!x.modifiers || x.modifiers.length === 0));
      if (idx >= 0) {
        return prev.map((x, i) => (i === idx ? { ...x, qty: x.qty + 1 } : x));
      }
      return [
        ...prev,
        {
          productRef: productId,
          variantRef: variantId,
          skuCode: item.sku || item.productCode || 'MENU',
          productName: item.productName || item.ProductName || 'Món F&B',
          unitCode: item.baseUnitCode || 'CUP',
          qty: 1,
          basePrice: price,
          unitPrice: price,
          modifiers: [],
          modifiersJson: null,
          modifiersText: '',
          lineNotes: '',
          prepStationCode: stationCode,
        },
      ];
    });
  };

  const toggleDraftModifier = (draftIdx, opt) => {
    setDraftRound((prev) =>
      prev.map((row, i) => {
        if (i !== draftIdx) return row;
        const optCode = opt.OptionCode || opt.optionCode;
        const exists = (row.modifiers || []).some((m) => m.optionCode === optCode);
        const nextMods = exists
          ? (row.modifiers || []).filter((m) => m.optionCode !== optCode)
          : [
              ...(row.modifiers || []),
              {
                optionCode: optCode,
                optionName: opt.OptionName || opt.optionName || optCode,
                extraPrice: Number(opt.ExtraPrice ?? opt.extraPrice ?? 0),
                ingredientAction: opt.IngredientAction || opt.ingredientAction || 'NONE',
                targetIngredientVariantId: opt.TargetIngredientVariantId || opt.targetIngredientVariantId || null,
                ingredientVariantId: opt.IngredientVariantId || opt.ingredientVariantId || null,
                ingredientQty: Number(opt.IngredientQty ?? opt.ingredientQty ?? 0),
                ingredientUnitCode: opt.IngredientUnitCode || opt.ingredientUnitCode || 'GRAM',
              },
            ];
        const extraSum = nextMods.reduce((s, m) => s + (Number(m.extraPrice) || 0), 0);
        return {
          ...row,
          modifiers: nextMods,
          modifiersJson: nextMods.length > 0 ? JSON.stringify(nextMods) : null,
          modifiersText: nextMods.map((m) => m.optionName).join(', '),
          unitPrice: (row.basePrice ?? row.unitPrice) + extraSum,
        };
      })
    );
  };

  const handleSendRound = async () => {
    if (!currentWorkingOrderId || draftRound.length === 0) return;
    setError('');
    setNotice('');
    try {
      const payloadLines = draftRound.map((d) => ({
        productRef: d.productRef,
        variantRef: d.variantRef,
        skuCode: d.skuCode,
        productName: d.productName,
        unitCode: d.unitCode,
        qty: d.qty,
        unitPrice: d.unitPrice,
        modifiers: d.modifiers,
        modifiersJson: d.modifiersJson,
        modifiersText: d.modifiersText,
        lineNotes: d.lineNotes,
        prepStationCode: d.prepStationCode,
      }));
      const res = await fnbService.addOrderRound(currentWorkingOrderId, {
        branchCode: selectedTable?.BranchCode || 'HQ',
        lines: payloadLines,
      });
      setDraftRound([]);
      setNotice(`Đã gửi đợt #${res?.data?.RoundNo || ''} xuống Bếp/Bar (KDS) thành công!`);
      await loadFloor();
      await loadActiveOrder(currentWorkingOrderId);
    } catch (err) {
      setError(err?.message || 'Gửi đợt gọi món thất bại.');
    }
  };

  const handleConfirmVoidLine = async (e) => {
    e.preventDefault();
    if (!currentWorkingOrderId || !voidTargetLine) return;
    const reason = voidReasonInput.trim();
    if (reason.length < 2) {
      setError('Vui lòng nhập lý do hủy món (tối thiểu 2 ký tự).');
      return;
    }
    setError('');
    try {
      await fnbService.voidOrderLine(currentWorkingOrderId, voidTargetLine.id, reason);
      setVoidTargetLine(null);
      setVoidReasonInput('');
      setNotice('Đã hủy món và ghi nhận lịch sử kiểm toán.');
      await loadFloor();
      await loadActiveOrder(currentWorkingOrderId);
    } catch (err) {
      setError(err?.message || 'Hủy món thất bại (kiểm tra quyền hủy món order.orders.cancel).');
    }
  };

  const handleTransferOrMerge = async (mode) => {
    if (!selectedTable || !targetTableId) {
      setError('Vui lòng chọn bàn đích trước khi chuyển/gộp.');
      return;
    }
    setError('');
    try {
      const srcId = selectedTable.TableId || selectedTable.tableId;
      if (mode === 'TRANSFER') {
        await fnbService.transferTable(srcId, targetTableId);
        setNotice('Đã chuyển bàn thành công!');
      } else {
        await fnbService.mergeTables(srcId, targetTableId);
        setNotice('Đã gộp bàn thành công!');
      }
      setSelectedTableId(targetTableId);
      setSelectedSplitOrderId(null);
      setTargetTableId('');
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'Thao tác chuyển/gộp bàn thất bại.');
    }
  };

  const handleSplitBill = async () => {
    if (!currentWorkingOrderId || splitLineIds.length === 0) {
      setError('Hãy tick chọn ít nhất 1 món để tách bill phụ.');
      return;
    }
    setError('');
    try {
      const res = await fnbService.splitBill(currentWorkingOrderId, splitLineIds);
      const splitId = res?.data?.SplitOrderId || res?.data?.splitOrderId;
      setNotice(`Đã tách sang Bill phụ ${res?.data?.SplitOrderNo || ''} (${fmtMoney(res?.data?.SplitGrandTotal || 0)}).`);
      await loadFloor();
      if (splitId) {
        setSelectedSplitOrderId(splitId);
      } else {
        await loadActiveOrder(currentWorkingOrderId);
      }
    } catch (err) {
      setError(err?.message || 'Tách bill thất bại.');
    }
  };

  const handlePreCheck = async () => {
    if (!currentWorkingOrderId) return;
    setError('');
    try {
      await fnbService.preCheckBill(currentWorkingOrderId);
      setNotice('Đã ghi nhận in hóa đơn Tạm tính (BILL_PRINTED).');
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'In tạm tính thất bại.');
    }
  };

  const handleCheckout = async () => {
    if (!currentWorkingOrderId || submittingCheckout) return;
    const finalPay = Math.max(0, activeGrandTotal - (Number(discountAmount) || 0));
    setSubmittingCheckout(true);
    setError('');
    try {
      const res = await fnbService.checkoutTableOrder(currentWorkingOrderId, {
        warehouseCode: warehouseCode || undefined,
        paymentMethod,
        paidAmount: finalPay,
        discountAmount: Number(discountAmount) || 0,
      });
      setNotice(
        `Thanh toán xong ${fmtMoney(finalPay)} (${res?.data?.orderNo || ''}) · Kho: ${res?.data?.warehouseCode || warehouseCode || 'AUTO'} · BOM: ${res?.data?.backflushStatus || 'OK'}.`
      );
      setDiscountAmount(0);
      setSelectedSplitOrderId(null);
      setActiveOrderDetail(null);
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'Thanh toán bàn thất bại.');
    } finally {
      setSubmittingCheckout(false);
    }
  };

  const handleCreateZone = async (e) => {
    e.preventDefault();
    setError('');
    try {
      await fnbService.upsertZone({ ...newZone, branchCode: 'HQ' });
      setNewZone({ zoneCode: '', zoneName: '' });
      setNotice('Đã thêm khu vực mới.');
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'Thêm khu vực thất bại.');
    }
  };

  const handleCreateTable = async (e) => {
    e.preventDefault();
    setError('');
    try {
      await fnbService.upsertTable({ ...newTable, branchCode: 'HQ', seatCapacity: Number(newTable.seatCapacity) || 4 });
      setNewTable({ ...newTable, tableCode: '', tableName: '' });
      setNotice('Đã thêm bàn và sinh QR Token 128-bit tự động.');
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'Thêm bàn thất bại.');
    }
  };

  const qrMenuHref = selectedTable ? buildQrMenuUrl(activeOrg, selectedTable.QrToken) : '#';

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', margin: 0 }}>
            <UtensilsCrossed size={24} /> POS Nhà Hàng / Cafe — Sơ Đồ Bàn &amp; Gọi Món
          </h1>
          <p className="text-muted" style={{ margin: '0.2rem 0 0' }}>
            Quản lý Đơn mở (OpenTab), Gọi món nhiều đợt đẩy KDS, Topping/Modifier, Chuyển/Gộp/Tách Bill, QR Menu &amp; BOM Backflush.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.45rem', alignItems: 'center', flexWrap: 'wrap' }}>
          {warehouses.length > 0 && (
            <select
              className="form-input"
              style={{ width: 175 }}
              aria-label="Kho trừ nguyên liệu BOM"
              value={warehouseCode}
              onChange={(e) => setWarehouseCode(e.target.value)}
            >
              {warehouses.map((w) => {
                const code = w.warehouseCode || w.WarehouseCode;
                const name = w.warehouseName || w.WarehouseName || code;
                return (
                  <option key={code} value={code}>
                    Kho: {code} ({name})
                  </option>
                );
              })}
            </select>
          )}
          <button type="button" className="btn-secondary" onClick={() => setShowSetupModal(true)}>
            <Plus size={15} /> Khu vực / Bàn
          </button>
          <Link to="/admin/fnb/kds" className="btn-secondary" style={{ textDecoration: 'none', display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            Mở KDS Bếp/Bar <ExternalLink size={14} />
          </Link>
          <button type="button" className="btn-secondary" onClick={loadFloor} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><ShieldAlert size={16} />{error}</div>}
      {notice && <div className="alert alert-success" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><CheckCircle2 size={16} />{notice}</div>}

      {/* Global Open Split Bills bar so cashier NEVER loses sight of SPL-* orders */}
      {openSplitBills.length > 0 && (
        <div className="card" style={{ padding: '0.65rem 0.9rem', display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap', borderColor: '#7c3aed', background: 'rgba(124, 58, 237, 0.06)' }}>
          <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.84rem', color: '#6d28d9' }}>
            <Receipt size={15} /> Bill tách đang chờ thanh toán ({openSplitBills.length}):
          </strong>
          {openSplitBills.map((sp) => {
            const spId = sp.OrderId || sp.orderId;
            const isActive = selectedSplitOrderId === spId;
            return (
              <button
                key={spId}
                type="button"
                className={isActive ? 'btn-primary' : 'btn-secondary'}
                style={{ fontSize: '0.78rem', padding: '0.28rem 0.6rem' }}
                onClick={() => {
                  if (sp.TableId) setSelectedTableId(sp.TableId);
                  setSelectedSplitOrderId(spId);
                }}
              >
                {sp.OrderNo} · {sp.TableNameSnapshot} ({fmtMoney(sp.GrandTotal)})
              </button>
            );
          })}
        </div>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(360px, 1.05fr) minmax(420px, 1.25fr)', gap: '1rem', alignItems: 'start' }}>
        {/* LEFT: FLOOR PLAN */}
        <div className="card" style={{ padding: '0.9rem', display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
          <div style={{ display: 'flex', gap: '0.4rem', flexWrap: 'wrap' }}>
            <button type="button" className={activeZoneId === 'ALL' ? 'btn-primary' : 'btn-secondary'} onClick={() => setActiveZoneId('ALL')}>
              Tất cả ({tables.length})
            </button>
            {zones.map((z) => {
              const id = z.ZoneId || z.zoneId;
              return (
                <button key={id} type="button" className={activeZoneId === id ? 'btn-primary' : 'btn-secondary'} onClick={() => setActiveZoneId(id)}>
                  {z.ZoneName || z.zoneName}
                </button>
              );
            })}
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(150px, 1fr))', gap: '0.65rem' }}>
            {filteredTables.map((t) => {
              const id = t.TableId || t.tableId;
              const st = t.TableStatus || 'AVAILABLE';
              const meta = STATUS_META[st] || STATUS_META.AVAILABLE;
              const isSelected = id === selectedTableId;
              const splitCount = Number(t.OpenSplitBillCount || 0);
              return (
                <button
                  key={id}
                  type="button"
                  onClick={() => handleSelectTable(id)}
                  style={{
                    textAlign: 'left',
                    padding: '0.7rem',
                    borderRadius: 10,
                    background: meta.bg,
                    border: `${isSelected ? 3 : 1.5}px solid ${isSelected ? '#2563eb' : meta.border}`,
                    cursor: 'pointer',
                    display: 'flex',
                    flexDirection: 'column',
                    gap: '0.28rem',
                    color: 'var(--text-main)',
                  }}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                    <strong style={{ fontSize: '0.95rem' }}>{t.TableName}</strong>
                    <span style={{ fontSize: '0.72rem', fontWeight: 700, color: meta.color }}>{meta.label}</span>
                  </div>
                  <div className="text-muted" style={{ fontSize: '0.74rem', display: 'flex', alignItems: 'center', gap: 6 }}>
                    <Users size={12} /> {t.SeatCapacity} ghế
                    {t.SeatedMinutes != null && <><Clock size={12} /> {t.SeatedMinutes}p</>}
                  </div>
                  {Number(t.GrandTotal || 0) > 0 && (
                    <div style={{ fontWeight: 800, fontSize: '0.88rem', color: '#b91c1c', fontVariantNumeric: 'tabular-nums' }}>
                      {fmtMoney(t.GrandTotal)}
                    </div>
                  )}
                  {splitCount > 0 && (
                    <span className="badge" style={{ fontSize: '0.68rem', alignSelf: 'flex-start' }}>
                      +{splitCount} bill tách
                    </span>
                  )}
                </button>
              );
            })}
            {filteredTables.length === 0 && (
              <div className="text-muted" style={{ gridColumn: '1 / -1', textAlign: 'center', padding: '1.5rem' }}>
                Chưa có bàn nào. Bấm &ldquo;+ Khu vực / Bàn&rdquo; để thiết lập sơ đồ quán.
              </div>
            )}
          </div>
        </div>

        {/* RIGHT: SELECTED TABLE OPEN TAB & ORDERING */}
        <div className="card" style={{ padding: '0.95rem', display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
          {!selectedTable && !isViewingSplitBill ? (
            <div className="text-muted" style={{ textAlign: 'center', padding: '3rem 1rem' }}>
              Chạm vào một bàn bên sơ đồ trái (hoặc một Bill tách đang mở) để mở bàn, gọi món hoặc thanh toán.
            </div>
          ) : (
            <>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem', borderBottom: '1px solid var(--border-subtle)', paddingBottom: '0.5rem' }}>
                <div>
                  <h3 style={{ margin: 0 }}>
                    {selectedTable ? `${selectedTable.TableName} (${selectedTable.ZoneName})` : 'Bill phụ đang mở'}
                    {isViewingSplitBill && <span className="badge" style={{ marginLeft: 8, background: '#7c3aed', color: '#fff' }}>Đang xem Bill tách</span>}
                  </h3>
                  {selectedTable && (
                    <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                      Link QR gọi món tại bàn:{' '}
                      <a href={qrMenuHref} target="_blank" rel="noreferrer">
                        <QrCode size={12} /> {qrMenuHref}
                      </a>
                    </div>
                  )}
                </div>
                {selectedTable && !(selectedTable.ActiveOrderId || selectedTable.activeOrderId) && !isViewingSplitBill && (
                  <button type="button" className="btn-primary" onClick={handleOpenTable}>
                    <Plus size={15} /> Mở bàn phục vụ
                  </button>
                )}
              </div>

              {/* Bill Switcher between Main Table Order & Split Bills for this table */}
              {selectedTable && (tableSplitBills.length > 0 || isViewingSplitBill) && (
                <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                  {(selectedTable.ActiveOrderId || selectedTable.activeOrderId) && (
                    <button
                      type="button"
                      className={!isViewingSplitBill ? 'btn-primary' : 'btn-secondary'}
                      style={{ fontSize: '0.78rem', padding: '0.28rem 0.6rem' }}
                      onClick={() => setSelectedSplitOrderId(null)}
                    >
                      Bill chính ({selectedTable.OrderNo || 'OPEN_TAB'})
                    </button>
                  )}
                  {tableSplitBills.map((sp) => {
                    const spId = sp.OrderId || sp.orderId;
                    return (
                      <button
                        key={spId}
                        type="button"
                        className={selectedSplitOrderId === spId ? 'btn-primary' : 'btn-secondary'}
                        style={{ fontSize: '0.78rem', padding: '0.28rem 0.6rem' }}
                        onClick={() => setSelectedSplitOrderId(spId)}
                      >
                        {sp.OrderNo} ({fmtMoney(sp.GrandTotal)})
                      </button>
                    );
                  })}
                </div>
              )}

              {currentWorkingOrderId && (
                <>
                  {/* Quick Menu Picker */}
                  <div style={{ display: 'flex', gap: '0.4rem', alignItems: 'center' }}>
                    <input
                      className="form-input"
                      style={{ flex: 1 }}
                      placeholder="Tìm món để gọi thêm đợt mới..."
                      value={menuSearch}
                      onChange={(e) => setMenuSearch(e.target.value)}
                    />
                    <select className="form-input" style={{ width: 140 }} value={selectedStation} onChange={(e) => setSelectedStation(e.target.value)}>
                      <option value="BAR">Quầy Bar</option>
                      <option value="HOT_KITCHEN">Bếp Nóng</option>
                      <option value="COLD_KITCHEN">Bếp Lạnh</option>
                      <option value="PASTRY">Bánh / Tráng miệng</option>
                    </select>
                  </div>

                  <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap', maxHeight: 115, overflowY: 'auto' }}>
                    {filteredMenu.map((m) => {
                      const itemPrice = resolveItemPrice(m);
                      return (
                        <button
                          key={m.productId || m.ProductId}
                          type="button"
                          className="btn-secondary"
                          disabled={itemPrice <= 0}
                          style={{ fontSize: '0.76rem', padding: '0.28rem 0.55rem', opacity: itemPrice > 0 ? 1 : 0.55 }}
                          onClick={() => addMenuToDraft(m)}
                        >
                          + {m.productName || m.ProductName} ({itemPrice > 0 ? fmtMoney(itemPrice) : 'Chưa có giá'})
                        </button>
                      );
                    })}
                  </div>

                  {/* Draft Round awaiting Send to Kitchen */}
                  {draftRound.length > 0 && (
                    <div className="card" style={{ padding: '0.65rem', background: 'rgba(37, 99, 235, 0.06)', borderColor: '#2563eb' }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.4rem' }}>
                        <strong style={{ fontSize: '0.82rem' }}>Món chờ gửi Bếp/Bar ({draftRound.length}):</strong>
                        <button type="button" className="btn-primary" style={{ padding: '0.3rem 0.7rem', fontSize: '0.8rem' }} onClick={handleSendRound}>
                          <Send size={13} /> Báo Bếp / Bar ngay
                        </button>
                      </div>
                      {draftRound.map((d, idx) => (
                        <div key={idx} style={{ display: 'flex', flexDirection: 'column', gap: '0.25rem', marginBottom: '0.4rem', fontSize: '0.8rem', borderBottom: '1px dashed var(--border-subtle)', paddingBottom: '0.3rem' }}>
                          <div style={{ display: 'flex', gap: '0.4rem', alignItems: 'center' }}>
                            <strong style={{ minWidth: 145 }}>{d.productName} × {d.qty} ({fmtMoney(d.unitPrice)})</strong>
                            <input
                              className="form-input"
                              style={{ flex: 1, padding: '0.2rem 0.4rem', fontSize: '0.78rem' }}
                              placeholder="Ghi chú bếp (ít đường, không đá...)"
                              value={d.lineNotes}
                              onChange={(e) => {
                                const next = [...draftRound];
                                next[idx] = { ...next[idx], lineNotes: e.target.value };
                                setDraftRound(next);
                              }}
                            />
                            {modifierOptions.length > 0 && (
                              <button
                                type="button"
                                className="btn-secondary"
                                style={{ padding: '0.2rem 0.45rem', fontSize: '0.74rem' }}
                                onClick={() => setModifierDraftIdx(modifierDraftIdx === idx ? null : idx)}
                                title="Chọn Topping / Size / Đường đá"
                              >
                                <SlidersHorizontal size={12} /> Topping
                              </button>
                            )}
                            <button type="button" className="btn-secondary" style={{ padding: '0.2rem' }} onClick={() => setDraftRound(draftRound.filter((_, i) => i !== idx))}>
                              <Trash2 size={13} />
                            </button>
                          </div>
                          {d.modifiersText && (
                            <div style={{ fontSize: '0.74rem', color: '#2563eb', fontWeight: 600 }}>+ {d.modifiersText}</div>
                          )}
                          {modifierDraftIdx === idx && modifierOptions.length > 0 && (
                            <div style={{ display: 'flex', gap: '0.3rem', flexWrap: 'wrap', padding: '0.35rem', borderRadius: 6, background: 'var(--bg-card)' }}>
                              {modifierOptions.map((opt) => {
                                const code = opt.OptionCode || opt.optionCode;
                                const active = (d.modifiers || []).some((m) => m.optionCode === code);
                                const extra = Number(opt.ExtraPrice ?? opt.extraPrice ?? 0);
                                return (
                                  <button
                                    key={code}
                                    type="button"
                                    className={active ? 'btn-primary' : 'btn-secondary'}
                                    style={{ fontSize: '0.72rem', padding: '0.18rem 0.45rem' }}
                                    onClick={() => toggleDraftModifier(idx, opt)}
                                  >
                                    {opt.OptionName || opt.optionName}{extra > 0 ? ` (+${fmtMoney(extra)})` : ''}
                                  </button>
                                );
                              })}
                            </div>
                          )}
                        </div>
                      ))}
                    </div>
                  )}

                  {/* Active Order Lines */}
                  <div style={{ maxHeight: 200, overflowY: 'auto' }}>
                    <table className="data-table" style={{ width: '100%', fontSize: '0.8rem' }}>
                      <thead>
                        <tr>
                          <th style={{ width: 28 }}>Tách</th>
                          <th>Món đã gọi</th>
                          <th>Đợt / Trạng thái</th>
                          <th style={{ textAlign: 'right' }}>SL</th>
                          <th style={{ textAlign: 'right' }}>Thành tiền</th>
                          <th />
                        </tr>
                      </thead>
                      <tbody>
                        {activeLines.map((l) => {
                          const lid = l.OrderLineId || l.orderLineId;
                          const checked = splitLineIds.includes(lid);
                          const prodName = l.ProductNameSnapshot || l.productNameSnapshot;
                          return (
                            <tr key={lid}>
                              <td>
                                <input
                                  type="checkbox"
                                  checked={checked}
                                  disabled={isViewingSplitBill}
                                  onChange={() =>
                                    setSplitLineIds((prev) => (checked ? prev.filter((x) => x !== lid) : [...prev, lid]))
                                  }
                                />
                              </td>
                              <td>
                                <strong>{prodName}</strong>
                                {(l.LineNotes || l.lineNotes) && <div className="text-muted" style={{ fontSize: '0.72rem' }}>Ghi chú: {l.LineNotes || l.lineNotes}</div>}
                              </td>
                              <td><span className="badge">R{l.RoundNo ?? 1} · {l.KitchenStatus || 'SENT'}</span></td>
                              <td style={{ textAlign: 'right' }}>{l.Qty ?? l.qty}</td>
                              <td style={{ textAlign: 'right', fontWeight: 700 }}>{fmtMoney(l.LineTotal ?? l.lineTotal ?? 0)}</td>
                              <td>
                                <button
                                  type="button"
                                  className="btn-secondary"
                                  style={{ padding: '0.18rem 0.35rem' }}
                                  onClick={() => {
                                    setVoidTargetLine({ id: lid, name: prodName });
                                    setVoidReasonInput('');
                                  }}
                                  title="Hủy món có lý do"
                                >
                                  <Trash2 size={12} />
                                </button>
                              </td>
                            </tr>
                          );
                        })}
                        {activeLines.length === 0 && (
                          <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1rem' }}>Chưa có món nào trên hóa đơn này.</td></tr>
                        )}
                      </tbody>
                    </table>
                  </div>

                  {/* Table Operations: Transfer, Merge, Split, Pre-Check */}
                  <div style={{ display: 'flex', gap: '0.4rem', flexWrap: 'wrap', alignItems: 'center', borderTop: '1px solid var(--border-subtle)', paddingTop: '0.5rem' }}>
                    {!isViewingSplitBill && selectedTable && (
                      <>
                        <select className="form-input" style={{ width: 155, fontSize: '0.8rem' }} value={targetTableId} onChange={(e) => setTargetTableId(e.target.value)}>
                          <option value="">— Chọn bàn đích —</option>
                          {tables.filter((t) => (t.TableId || t.tableId) !== selectedTableId).map((t) => (
                            <option key={t.TableId} value={t.TableId}>{t.TableName} ({t.TableStatus})</option>
                          ))}
                        </select>
                        <button type="button" className="btn-secondary" style={{ fontSize: '0.78rem' }} onClick={() => handleTransferOrMerge('TRANSFER')}>
                          <ArrowRightLeft size={13} /> Chuyển bàn
                        </button>
                        <button type="button" className="btn-secondary" style={{ fontSize: '0.78rem' }} onClick={() => handleTransferOrMerge('MERGE')}>
                          <GitMerge size={13} /> Gộp bàn
                        </button>
                        <button type="button" className="btn-secondary" style={{ fontSize: '0.78rem' }} onClick={handleSplitBill} disabled={splitLineIds.length === 0}>
                          <Split size={13} /> Tách Bill ({splitLineIds.length})
                        </button>
                      </>
                    )}
                    <button type="button" className="btn-secondary" style={{ fontSize: '0.78rem' }} onClick={handlePreCheck}>
                      <Printer size={13} /> In Tạm tính
                    </button>
                  </div>

                  {/* Checkout & Close Table / Split Bill */}
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem', padding: '0.65rem', borderRadius: 8, background: 'var(--bg-input)' }}>
                    <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
                      <select className="form-input" style={{ width: 120 }} value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}>
                        <option value="CASH">Tiền mặt</option>
                        <option value="VIETQR">VietQR / CK</option>
                        <option value="CARD">Thẻ</option>
                      </select>
                      <input
                        type="number"
                        step="1000"
                        min="0"
                        className="form-input"
                        style={{ width: 115 }}
                        placeholder="Giảm giá"
                        value={discountAmount}
                        onChange={(e) => setDiscountAmount(e.target.value)}
                      />
                    </div>
                    <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
                      <div style={{ textAlign: 'right' }}>
                        <div className="text-muted" style={{ fontSize: '0.72rem' }}>Phải thanh toán</div>
                        <div style={{ fontSize: '1.2rem', fontWeight: 900, color: '#b91c1c' }}>
                          {fmtMoney(Math.max(0, activeGrandTotal - (Number(discountAmount) || 0)))}
                        </div>
                      </div>
                      <button type="button" className="btn-primary" disabled={submittingCheckout} onClick={handleCheckout}>
                        <CreditCard size={15} /> {submittingCheckout ? 'Đang xử lý...' : isViewingSplitBill ? 'Thanh toán Bill tách' : 'Thanh toán & Đóng bàn'}
                      </button>
                    </div>
                  </div>
                </>
              )}
            </>
          )}
        </div>
      </div>

      {/* Modal: Void Line Reason (replaces window.prompt) */}
      {voidTargetLine && (
        <div className="modal-overlay" role="dialog" aria-modal="true" aria-label="Xác nhận hủy món">
          <div className="modal-content card" style={{ maxWidth: 460, width: '95%', padding: '1.1rem', display: 'flex', flexDirection: 'column', gap: '0.8rem' }}>
            <h3 style={{ margin: 0 }}>Hủy món: {voidTargetLine.name}</h3>
            <p className="text-muted" style={{ margin: 0, fontSize: '0.84rem' }}>
              Bắt buộc nhập lý do duyệt hủy món để lưu vết kiểm toán &amp; cập nhật phiếu bếp KDS.
            </p>
            <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
              {VOID_REASON_PRESETS.map((preset) => (
                <button
                  key={preset}
                  type="button"
                  className={voidReasonInput === preset ? 'btn-primary' : 'btn-secondary'}
                  style={{ fontSize: '0.76rem', padding: '0.25rem 0.5rem' }}
                  onClick={() => setVoidReasonInput(preset)}
                >
                  {preset}
                </button>
              ))}
            </div>
            <form onSubmit={handleConfirmVoidLine} style={{ display: 'flex', flexDirection: 'column', gap: '0.7rem' }}>
              <input
                className="form-input"
                required
                minLength={2}
                maxLength={300}
                placeholder="Nhập lý do hủy món..."
                value={voidReasonInput}
                onChange={(e) => setVoidReasonInput(e.target.value)}
              />
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
                <button type="button" className="btn-secondary" onClick={() => setVoidTargetLine(null)}>Đóng</button>
                <button type="submit" className="btn-primary">Xác nhận hủy món</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Modal: Setup Zones & Tables */}
      {showSetupModal && (
        <div className="modal-overlay" role="dialog" aria-modal="true">
          <div className="modal-content card" style={{ maxWidth: 560, width: '95%', padding: '1.1rem', display: 'flex', flexDirection: 'column', gap: '1rem' }}>
            <h3 style={{ margin: 0 }}>Thiết lập Khu vực &amp; Sơ đồ Bàn</h3>
            <form onSubmit={handleCreateZone} style={{ display: 'grid', gridTemplateColumns: '1fr 1.5fr auto', gap: '0.5rem' }}>
              <input className="form-input" required placeholder="Mã KV (VIP)" value={newZone.zoneCode} onChange={(e) => setNewZone({ ...newZone, zoneCode: e.target.value.toUpperCase() })} />
              <input className="form-input" required placeholder="Tên khu vực (Phòng VIP)" value={newZone.zoneName} onChange={(e) => setNewZone({ ...newZone, zoneName: e.target.value })} />
              <button type="submit" className="btn-primary">Thêm KV</button>
            </form>
            <form onSubmit={handleCreateTable} style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.5rem' }}>
              <select className="form-input" required value={newTable.zoneId} onChange={(e) => setNewTable({ ...newTable, zoneId: e.target.value })}>
                <option value="">— Chọn khu vực —</option>
                {zones.map((z) => <option key={z.ZoneId} value={z.ZoneId}>{z.ZoneName}</option>)}
              </select>
              <input className="form-input" required placeholder="Mã bàn (T09)" value={newTable.tableCode} onChange={(e) => setNewTable({ ...newTable, tableCode: e.target.value.toUpperCase() })} />
              <input className="form-input" required placeholder="Tên bàn (Bàn 09)" value={newTable.tableName} onChange={(e) => setNewTable({ ...newTable, tableName: e.target.value })} />
              <input type="number" min="1" max="100" className="form-input" placeholder="Số ghế" value={newTable.seatCapacity} onChange={(e) => setNewTable({ ...newTable, seatCapacity: e.target.value })} />
              <button type="submit" className="btn-primary" style={{ gridColumn: '1 / -1' }}>Thêm Bàn &amp; Sinh QR</button>
            </form>
            <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
              <button type="button" className="btn-secondary" onClick={() => setShowSetupModal(false)}>Đóng</button>
            </div>
          </div>
        </div>
      )}

      {/* Hidden usage indicator for modifierGroups count if configured */}
      {modifierGroups.length > 0 && <span style={{ display: 'none' }}>{modifierGroups.length}</span>}
    </div>
  );
}
