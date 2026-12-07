import { useEffect, useMemo, useState } from 'react';
import { useParams } from 'react-router-dom';
import { CheckCircle2, Minus, Plus, Send, ShieldAlert, ShoppingBag, UtensilsCrossed } from 'lucide-react';
import { fnbService } from '../../../services/fnbService';
import { catalogService } from '../../../services/catalogService';

const fmtMoney = (v) => `${Math.round(Number(v) || 0).toLocaleString('vi-VN')} đ`;

function resolveCatalogPrice(item) {
  const candidates = [item?.currentPrice, item?.CurrentPrice, item?.sellingPrice, item?.SellingPrice, item?.basePrice, item?.BasePrice];
  for (const c of candidates) {
    const num = Number(c);
    if (Number.isFinite(num) && num > 0) return num;
  }
  return 0;
}

export default function QrTableMenuPage() {
  const { qrToken } = useParams();
  const [tableInfo, setTableInfo] = useState(null);
  const [menu, setMenu] = useState([]);
  const [cart, setCart] = useState([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState('');
  const [submittedRound, setSubmittedRound] = useState(null);

  useEffect(() => {
    let alive = true;
    (async () => {
      setLoading(true);
      setError('');
      try {
        const tbl = await fnbService.resolveQrTable(qrToken);
        if (!alive) return;
        setTableInfo(tbl);
        const orgId = tbl?.OrganizationId || tbl?.organizationId;
        if (orgId) {
          // DEF-V15-009: Tuyệt đối KHÔNG ghi đè erp_elite_active_org_id trong localStorage; truyền organizationId trực tiếp qua query API
          const prodRes = await catalogService.getProductsPaged({ organizationId: orgId, page: 1, pageSize: 100 });
          if (!alive) return;
          const items = prodRes?.items || prodRes?.data?.items || (Array.isArray(prodRes) ? prodRes : []);
          setMenu(items.filter((m) => resolveCatalogPrice(m) > 0));
        }
      } catch (err) {
        if (alive) setError(err?.message || 'Mã QR bàn không hợp lệ hoặc đã hết hạn.');
      } finally {
        if (alive) setLoading(false);
      }
    })();
    return () => {
      alive = false;
    };
  }, [qrToken]);

  const tableStatus = String(tableInfo?.TableStatus || tableInfo?.tableStatus || 'AVAILABLE').toUpperCase();
  const canSubmitOrder = tableStatus === 'OCCUPIED' && Boolean(tableInfo?.ActiveOrderId || tableInfo?.activeOrderId);

  const filteredMenu = useMemo(() => {
    const kw = search.trim().toLowerCase();
    if (!kw) return menu;
    return menu.filter((m) => `${m.productName || ''} ${m.categoryName || ''}`.toLowerCase().includes(kw));
  }, [menu, search]);

  const addItem = (item) => {
    const price = resolveCatalogPrice(item);
    if (price <= 0) return;
    const vid = item.defaultVariantId || item.DefaultVariantId || item.variantId || item.productId;
    const pid = item.productId || item.ProductId || vid;
    const stationCode = (item.prepStationCode || item.PrepStationCode || 'BAR').toUpperCase();
    setCart((prev) => {
      const idx = prev.findIndex((c) => c.variantRef === vid);
      if (idx >= 0) return prev.map((c, i) => (i === idx ? { ...c, qty: c.qty + 1 } : c));
      return [
        ...prev,
        {
          productRef: pid,
          variantRef: vid,
          skuCode: item.sku || item.productCode || 'QR-ITEM',
          productName: item.productName || item.ProductName || 'Món ăn / Đồ uống',
          unitCode: item.baseUnitCode || 'CUP',
          qty: 1,
          unitPrice: price,
          lineNotes: '',
          prepStationCode: stationCode,
        },
      ];
    });
  };

  const updateQty = (variantRef, delta) => {
    setCart((prev) =>
      prev
        .map((c) => (c.variantRef === variantRef ? { ...c, qty: c.qty + delta } : c))
        .filter((c) => c.qty > 0)
    );
  };

  const totalAmount = useMemo(() => cart.reduce((s, c) => s + c.qty * c.unitPrice, 0), [cart]);
  const totalCount = useMemo(() => cart.reduce((s, c) => s + c.qty, 0), [cart]);

  const handleSubmitOrder = async () => {
    if (cart.length === 0 || !canSubmitOrder) return;
    setSubmitting(true);
    setError('');
    try {
      const res = await fnbService.submitQrTableOrder(qrToken, { lines: cart });
      setSubmittedRound(res?.data || { RoundNo: 1 });
      setCart([]);
    } catch (err) {
      setError(err?.message || 'Gửi gọi món thất bại. Vui lòng thử lại hoặc báo nhân viên.');
    } finally {
      setSubmitting(false);
    }
  };

  if (loading) {
    return <div className="card" style={{ maxWidth: 480, margin: '2rem auto', padding: '2rem', textAlign: 'center' }}>Đang tải thực đơn bàn...</div>;
  }

  if (!tableInfo) {
    return (
      <div className="card" style={{ maxWidth: 480, margin: '2rem auto', padding: '2rem', textAlign: 'center' }}>
        <ShieldAlert size={36} color="#dc2626" style={{ marginBottom: 8 }} />
        <h2>Không tìm thấy bàn</h2>
        <p className="text-muted">{error || 'Mã QR không hợp lệ.'}</p>
      </div>
    );
  }

  return (
    <div style={{ maxWidth: 640, margin: '0 auto', padding: '0.85rem 0.85rem 6rem', display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
      <header className="card" style={{ padding: '0.9rem 1rem', background: 'linear-gradient(135deg, #0f172a, #1e3a8a)', color: '#ffffff' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
          <div>
            <div style={{ fontSize: '0.78rem', opacity: 0.85 }}>GỌI MÓN TỰ ĐỘNG TẠI BÀN (QR MENU)</div>
            <h1 style={{ margin: '0.15rem 0 0', fontSize: '1.25rem', display: 'flex', alignItems: 'center', gap: 6, color: '#ffffff' }}>
              <UtensilsCrossed size={20} /> {tableInfo.TableName} — {tableInfo.ZoneName}
            </h1>
          </div>
          <span className="badge" style={{ background: canSubmitOrder ? '#22c55e' : '#f59e0b', color: '#ffffff', fontWeight: 700 }}>
            {canSubmitOrder ? 'Đang phục vụ' : tableStatus === 'BILL_PRINTED' ? 'Đã tạm tính' : 'Chờ mở bàn'}
          </span>
        </div>
      </header>

      {!canSubmitOrder && (
        <div className="alert alert-warning" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <ShieldAlert size={18} />
          <div>
            <strong>Bàn chưa sẵn sàng nhận gọi món qua QR ({tableStatus}).</strong>
            <div style={{ fontSize: '0.82rem' }}>
              Quý khách vẫn có thể xem thực đơn bên dưới; vui lòng báo nhân viên mở bàn để gửi món xuống Bếp/Bar.
            </div>
          </div>
        </div>
      )}

      {error && <div className="alert alert-danger">{error}</div>}
      {submittedRound && (
        <div className="alert alert-success" style={{ display: 'flex', alignItems: 'center', gap: 8 }}>
          <CheckCircle2 size={20} />
          <div>
            <strong>Đã gửi món xuống Bếp/Bar thành công (Đợt #{submittedRound.RoundNo || 1})!</strong>
            <div style={{ fontSize: '0.82rem' }}>Quý khách có thể tiếp tục chọn thêm món bất kỳ lúc nào.</div>
          </div>
        </div>
      )}

      <input
        className="form-input"
        placeholder="Tìm nhanh đồ uống, món ăn..."
        value={search}
        onChange={(e) => setSearch(e.target.value)}
      />

      {/* Menu Grid */}
      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(170px, 1fr))', gap: '0.65rem' }}>
        {filteredMenu.map((item) => {
          const vid = item.defaultVariantId || item.DefaultVariantId || item.variantId || item.productId;
          const inCart = cart.find((c) => c.variantRef === vid);
          const price = resolveCatalogPrice(item);
          return (
            <div key={vid} className="card" style={{ padding: '0.75rem', display: 'flex', flexDirection: 'column', justifyContent: 'space-between', gap: '0.5rem' }}>
              <div>
                <div style={{ fontWeight: 700, fontSize: '0.9rem' }}>{item.productName || item.ProductName}</div>
                <div style={{ fontWeight: 800, color: '#b91c1c', marginTop: 4 }}>{fmtMoney(price)}</div>
              </div>
              {inCart ? (
                <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 6 }}>
                  <button type="button" className="btn-secondary" style={{ padding: '0.25rem 0.45rem' }} onClick={() => updateQty(vid, -1)}>
                    <Minus size={14} />
                  </button>
                  <strong>{inCart.qty}</strong>
                  <button type="button" className="btn-primary" style={{ padding: '0.25rem 0.45rem' }} onClick={() => updateQty(vid, 1)}>
                    <Plus size={14} />
                  </button>
                </div>
              ) : (
                <button type="button" className="btn-primary" disabled={!canSubmitOrder} style={{ padding: '0.35rem', fontSize: '0.82rem' }} onClick={() => addItem(item)}>
                  <Plus size={14} /> Chọn món
                </button>
              )}
            </div>
          );
        })}
        {filteredMenu.length === 0 && (
          <div className="text-muted" style={{ gridColumn: '1 / -1', textAlign: 'center', padding: '2rem' }}>
            Không tìm thấy món phù hợp có giá niêm yết.
          </div>
        )}
      </div>

      {/* Cart Notes Preview */}
      {cart.length > 0 && (
        <div className="card" style={{ padding: '0.85rem', display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
          <strong style={{ display: 'flex', alignItems: 'center', gap: 6 }}>
            <ShoppingBag size={16} /> Ghi chú cho Bếp / Quầy Bar:
          </strong>
          {cart.map((c, idx) => (
            <div key={c.variantRef} style={{ display: 'flex', gap: '0.45rem', alignItems: 'center' }}>
              <span style={{ minWidth: 130, fontSize: '0.82rem', fontWeight: 600 }}>{c.qty}× {c.productName}</span>
              <input
                className="form-input"
                style={{ flex: 1, fontSize: '0.8rem', padding: '0.25rem 0.45rem' }}
                placeholder="VD: Ít đường, ít đá..."
                value={c.lineNotes}
                onChange={(e) => {
                  const next = [...cart];
                  next[idx] = { ...next[idx], lineNotes: e.target.value };
                  setCart(next);
                }}
              />
            </div>
          ))}
        </div>
      )}

      {/* Sticky Checkout Bar */}
      {cart.length > 0 && (
        <div
          style={{
            position: 'fixed',
            bottom: 0,
            left: 0,
            right: 0,
            background: '#0f172a',
            color: '#ffffff',
            padding: '0.75rem 1rem',
            display: 'flex',
            justifyContent: 'center',
            zIndex: 50,
          }}
        >
          <div style={{ maxWidth: 620, width: '100%', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              <div style={{ fontSize: '0.76rem', opacity: 0.8 }}>{totalCount} món đã chọn (giá đối chiếu máy chủ)</div>
              <div style={{ fontSize: '1.1rem', fontWeight: 800 }}>{fmtMoney(totalAmount)}</div>
            </div>
            <button type="button" className="btn-primary" disabled={submitting || !canSubmitOrder} onClick={handleSubmitOrder} style={{ padding: '0.55rem 1.15rem', fontWeight: 700 }}>
              <Send size={15} /> {submitting ? 'Đang gửi...' : 'Gửi gọi món ngay'}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
