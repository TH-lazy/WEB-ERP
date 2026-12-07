import { useCallback, useEffect, useMemo, useState } from 'react';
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
  RefreshCw,
  Send,
  ShieldAlert,
  Split,
  Trash2,
  Users,
  UtensilsCrossed,
} from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { fnbService } from '../../../services/fnbService';
import { catalogService } from '../../../services/catalogService';
import { orderService } from '../../../services/orderService';

const fmtMoney = (v) => `${Math.round(Number(v) || 0).toLocaleString('vi-VN')} đ`;

const STATUS_META = {
  AVAILABLE: { label: 'Bàn trống', bg: 'rgba(22, 163, 74, 0.1)', border: '#16a34a', color: '#15803d' },
  OCCUPIED: { label: 'Đang phục vụ', bg: 'rgba(234, 88, 12, 0.12)', border: '#ea580c', color: '#c2410c' },
  BILL_PRINTED: { label: 'Đã tạm tính', bg: 'rgba(124, 58, 237, 0.12)', border: '#7c3aed', color: '#6d28d9' },
  RESERVED: { label: 'Đặt trước', bg: 'rgba(37, 99, 235, 0.1)', border: '#2563eb', color: '#1d4ed8' },
  CLEANING: { label: 'Đang dọn', bg: 'rgba(148, 163, 184, 0.15)', border: '#64748b', color: '#475569' },
};

export default function FnbFloorPosPage() {
  const { activeOrg } = useTenantAuth();
  const [zones, setZones] = useState([]);
  const [tables, setTables] = useState([]);
  const [activeZoneId, setActiveZoneId] = useState('ALL');
  const [selectedTableId, setSelectedTableId] = useState(null);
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

  // Quick Zone/Table creation
  const [showSetupModal, setShowSetupModal] = useState(false);
  const [newZone, setNewZone] = useState({ zoneCode: '', zoneName: '' });
  const [newTable, setNewTable] = useState({ zoneId: '', tableCode: '', tableName: '', seatCapacity: 4 });

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const loadFloor = useCallback(async () => {
    setLoading(true);
    try {
      const [floor, prodRes] = await Promise.all([
        fnbService.getFloorStatus(),
        catalogService.getProductsPaged({ page: 1, pageSize: 120 }).catch(() => ({ items: [] })),
      ]);
      setZones(floor.zones || []);
      setTables(floor.tables || []);
      const items = prodRes?.items || prodRes?.data?.items || (Array.isArray(prodRes) ? prodRes : []);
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

  // Load Active Order detail whenever selected table has ActiveOrderId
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
    const orderId = selectedTable?.ActiveOrderId || selectedTable?.activeOrderId;
    loadActiveOrder(orderId);
  }, [selectedTable, loadActiveOrder]);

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

  const handleOpenTable = async () => {
    if (!selectedTable) return;
    setError('');
    setNotice('');
    try {
      const res = await fnbService.openTableTab(selectedTable.TableId || selectedTable.tableId, { guestCount: 2 });
      setNotice(`Đã mở bàn ${selectedTable.TableName} (${res?.data?.OrderNo || ''}).`);
      await loadFloor();
      const newOrdId = res?.data?.OrderId || res?.data?.orderId;
      if (newOrdId) await loadActiveOrder(newOrdId);
    } catch (err) {
      setError(err?.message || 'Không thể mở bàn.');
    }
  };

  const addMenuToDraft = (item) => {
    const variantId = item.defaultVariantId || item.DefaultVariantId || item.variantId || item.productId;
    const productId = item.productId || item.ProductId || variantId;
    const price = Number(item.currentPrice ?? item.sellingPrice ?? item.basePrice ?? 35000);
    setDraftRound((prev) => {
      const idx = prev.findIndex((x) => x.variantRef === variantId && !x.lineNotes);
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
          unitPrice: price,
          lineNotes: '',
          prepStationCode: selectedStation,
        },
      ];
    });
  };

  const handleSendRound = async () => {
    const orderId = selectedTable?.ActiveOrderId || selectedTable?.activeOrderId;
    if (!orderId || draftRound.length === 0) return;
    setError('');
    setNotice('');
    try {
      const res = await fnbService.addOrderRound(orderId, { branchCode: 'HQ', lines: draftRound });
      setDraftRound([]);
      setNotice(`Đã gửi đợt #${res?.data?.RoundNo || ''} xuống Bếp/Bar (KDS) thành công!`);
      await loadFloor();
      await loadActiveOrder(orderId);
    } catch (err) {
      setError(err?.message || 'Gửi đợt gọi món thất bại.');
    }
  };

  const handleVoidLine = async (lineId) => {
    const orderId = selectedTable?.ActiveOrderId || selectedTable?.activeOrderId;
    if (!orderId) return;
    const reason = window.prompt('Nhập lý do hủy món (bắt buộc để kiểm soát hao hụt):', 'Khách đổi ý');
    if (!reason) return;
    try {
      await fnbService.voidOrderLine(orderId, lineId, reason);
      setNotice('Đã hủy món và ghi nhận lịch sử kiểm toán.');
      await loadFloor();
      await loadActiveOrder(orderId);
    } catch (err) {
      setError(err?.message || 'Hủy món thất bại.');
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
      setTargetTableId('');
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'Thao tác chuyển/gộp bàn thất bại.');
    }
  };

  const handleSplitBill = async () => {
    const orderId = selectedTable?.ActiveOrderId || selectedTable?.activeOrderId;
    if (!orderId || splitLineIds.length === 0) {
      setError('Hãy tick chọn ít nhất 1 món để tách bill phụ.');
      return;
    }
    try {
      const res = await fnbService.splitBill(orderId, splitLineIds);
      setNotice(`Đã tách sang Bill phụ ${res?.data?.SplitOrderNo || ''} (${fmtMoney(res?.data?.SplitGrandTotal || 0)}).`);
      await loadFloor();
      await loadActiveOrder(orderId);
    } catch (err) {
      setError(err?.message || 'Tách bill thất bại.');
    }
  };

  const handlePreCheck = async () => {
    const orderId = selectedTable?.ActiveOrderId || selectedTable?.activeOrderId;
    if (!orderId) return;
    try {
      await fnbService.preCheckBill(orderId);
      setNotice('Đã chuyển bàn sang trạng thái Đã in Tạm tính (BILL_PRINTED).');
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'In tạm tính thất bại.');
    }
  };

  const handleCheckout = async () => {
    const orderId = selectedTable?.ActiveOrderId || selectedTable?.activeOrderId;
    if (!orderId) return;
    const finalPay = Math.max(0, activeGrandTotal - (Number(discountAmount) || 0));
    try {
      const res = await fnbService.checkoutTableOrder(orderId, {
        warehouseCode: 'HCM-MAIN',
        paymentMethod,
        paidAmount: finalPay,
        discountAmount: Number(discountAmount) || 0,
      });
      setNotice(`Thanh toán xong ${fmtMoney(finalPay)} · Trừ kho BOM: ${res?.data?.backflushStatus || 'OK'}. Bàn đã giải phóng!`);
      setDiscountAmount(0);
      setActiveOrderDetail(null);
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'Thanh toán bàn thất bại.');
    }
  };

  const handleCreateZone = async (e) => {
    e.preventDefault();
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
    try {
      await fnbService.upsertTable({ ...newTable, branchCode: 'HQ', seatCapacity: Number(newTable.seatCapacity) || 4 });
      setNewTable({ ...newTable, tableCode: '', tableName: '' });
      setNotice('Đã thêm bàn và sinh QR Token tự động.');
      await loadFloor();
    } catch (err) {
      setError(err?.message || 'Thêm bàn thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', margin: 0 }}>
            <UtensilsCrossed size={24} /> POS Nhà Hàng / Cafe — Sơ Đồ Bàn &amp; Gọi Món
          </h1>
          <p className="text-muted" style={{ margin: '0.2rem 0 0' }}>
            Quản lý Đơn mở (OpenTab), Gọi món nhiều đợt đẩy KDS, Chuyển/Gộp/Tách Bill, QR Menu tại bàn &amp; Backflush tự động trừ kho NVL.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.45rem' }}>
          <button type="button" className="btn-secondary" onClick={() => setShowSetupModal(true)}>
            <Plus size={15} /> Khu vực / Bàn
          </button>
          <a href="/admin/fnb/kds" className="btn-secondary" style={{ textDecoration: 'none', display: 'inline-flex', alignItems: 'center', gap: 5 }}>
            Mở KDS Bếp/Bar <ExternalLink size={14} />
          </a>
          <button type="button" className="btn-secondary" onClick={loadFloor} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><ShieldAlert size={16} />{error}</div>}
      {notice && <div className="alert alert-success" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><CheckCircle2 size={16} />{notice}</div>}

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
              return (
                <button
                  key={id}
                  type="button"
                  onClick={() => setSelectedTableId(id)}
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
          {!selectedTable ? (
            <div className="text-muted" style={{ textAlign: 'center', padding: '3rem 1rem' }}>
              Chạm vào một bàn bên sơ đồ trái để mở bàn, gọi món hoặc thanh toán.
            </div>
          ) : (
            <>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem', borderBottom: '1px solid var(--border-subtle)', paddingBottom: '0.5rem' }}>
                <div>
                  <h3 style={{ margin: 0 }}>{selectedTable.TableName} ({selectedTable.ZoneName})</h3>
                  <div className="text-muted" style={{ fontSize: '0.78rem' }}>
                    Link QR gọi món tại bàn:{' '}
                    <a href={`/s/${activeOrg?.slug || 'freshmart-fnb'}/qr/${selectedTable.QrToken}`} target="_blank" rel="noreferrer">
                      <QrCode size={12} /> /s/{activeOrg?.slug || 'freshmart-fnb'}/qr/{selectedTable.QrToken}
                    </a>
                  </div>
                </div>
                {!(selectedTable.ActiveOrderId || selectedTable.activeOrderId) && (
                  <button type="button" className="btn-primary" onClick={handleOpenTable}>
                    <Plus size={15} /> Mở bàn phục vụ
                  </button>
                )}
              </div>

              {(selectedTable.ActiveOrderId || selectedTable.activeOrderId) && (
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
                    {filteredMenu.map((m) => (
                      <button
                        key={m.productId || m.ProductId}
                        type="button"
                        className="btn-secondary"
                        style={{ fontSize: '0.76rem', padding: '0.28rem 0.55rem' }}
                        onClick={() => addMenuToDraft(m)}
                      >
                        + {m.productName || m.ProductName} ({fmtMoney(m.currentPrice ?? m.sellingPrice ?? 35000)})
                      </button>
                    ))}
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
                        <div key={idx} style={{ display: 'flex', gap: '0.4rem', alignItems: 'center', marginBottom: '0.3rem', fontSize: '0.8rem' }}>
                          <strong style={{ minWidth: 140 }}>{d.productName} × {d.qty}</strong>
                          <input
                            className="form-input"
                            style={{ flex: 1, padding: '0.2rem 0.4rem', fontSize: '0.78rem' }}
                            placeholder="Ghi chú (ít đường, không đá, thêm trân châu...)"
                            value={d.lineNotes}
                            onChange={(e) => {
                              const next = [...draftRound];
                              next[idx] = { ...next[idx], lineNotes: e.target.value };
                              setDraftRound(next);
                            }}
                          />
                          <button type="button" className="btn-secondary" style={{ padding: '0.2rem' }} onClick={() => setDraftRound(draftRound.filter((_, i) => i !== idx))}>
                            <Trash2 size={13} />
                          </button>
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
                          return (
                            <tr key={lid}>
                              <td>
                                <input
                                  type="checkbox"
                                  checked={checked}
                                  onChange={() =>
                                    setSplitLineIds((prev) => (checked ? prev.filter((x) => x !== lid) : [...prev, lid]))
                                  }
                                />
                              </td>
                              <td>
                                <strong>{l.ProductNameSnapshot || l.productNameSnapshot}</strong>
                                {(l.LineNotes || l.lineNotes) && <div className="text-muted" style={{ fontSize: '0.72rem' }}>Ghi chú: {l.LineNotes || l.lineNotes}</div>}
                              </td>
                              <td><span className="badge">R{l.RoundNo ?? 1} · {l.KitchenStatus || 'SENT'}</span></td>
                              <td style={{ textAlign: 'right' }}>{l.Qty ?? l.qty}</td>
                              <td style={{ textAlign: 'right', fontWeight: 700 }}>{fmtMoney(l.LineTotal ?? l.lineTotal ?? 0)}</td>
                              <td>
                                <button type="button" className="btn-secondary" style={{ padding: '0.18rem 0.35rem' }} onClick={() => handleVoidLine(lid)} title="Hủy món có lý do">
                                  <Trash2 size={12} />
                                </button>
                              </td>
                            </tr>
                          );
                        })}
                        {activeLines.length === 0 && (
                          <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1rem' }}>Chưa có món nào trên bàn.</td></tr>
                        )}
                      </tbody>
                    </table>
                  </div>

                  {/* Table Operations: Transfer, Merge, Split, Pre-Check */}
                  <div style={{ display: 'flex', gap: '0.4rem', flexWrap: 'wrap', alignItems: 'center', borderTop: '1px solid var(--border-subtle)', paddingTop: '0.5rem' }}>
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
                    <button type="button" className="btn-secondary" style={{ fontSize: '0.78rem' }} onClick={handlePreCheck}>
                      <Printer size={13} /> In Tạm tính
                    </button>
                  </div>

                  {/* Checkout & Close Table */}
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
                      <button type="button" className="btn-primary" onClick={handleCheckout}>
                        <CreditCard size={15} /> Thanh toán &amp; Đóng bàn
                      </button>
                    </div>
                  </div>
                </>
              )}
            </>
          )}
        </div>
      </div>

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
              <input type="number" min="1" className="form-input" placeholder="Số ghế" value={newTable.seatCapacity} onChange={(e) => setNewTable({ ...newTable, seatCapacity: e.target.value })} />
              <button type="submit" className="btn-primary" style={{ gridColumn: '1 / -1' }}>Thêm Bàn &amp; Sinh QR</button>
            </form>
            <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
              <button type="button" className="btn-secondary" onClick={() => setShowSetupModal(false)}>Đóng</button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
