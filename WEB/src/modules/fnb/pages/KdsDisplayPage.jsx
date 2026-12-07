import { useCallback, useEffect, useMemo, useState } from 'react';
import { CheckCircle2, Clock, Flame, Play, RefreshCw, ShieldAlert } from 'lucide-react';
import { fnbService } from '../../../services/fnbService';

const STATIONS = [
  { code: '', label: 'Tất cả Trạm' },
  { code: 'BAR', label: 'Quầy Bar / Pha chế' },
  { code: 'HOT_KITCHEN', label: 'Bếp Nóng' },
  { code: 'COLD_KITCHEN', label: 'Bếp Lạnh' },
  { code: 'PASTRY', label: 'Bánh / Tráng miệng' },
];

export default function KdsDisplayPage() {
  const [station, setStation] = useState('');
  const [tickets, setTickets] = useState([]);
  const [items, setItems] = useState([]);
  const [autoRefresh, setAutoRefresh] = useState(true);
  const [error, setError] = useState('');

  const loadTickets = useCallback(async () => {
    try {
      const data = await fnbService.getKdsTickets(station);
      setTickets(data.tickets || []);
      setItems(data.items || []);
      setError('');
    } catch (err) {
      setError(err?.message || 'Không thể tải hàng chờ KDS.');
    }
  }, [station]);

  useEffect(() => {
    let alive = true;
    const init = setTimeout(() => {
      if (alive) loadTickets();
    }, 0);
    return () => {
      alive = false;
      clearTimeout(init);
    };
  }, [loadTickets]);

  useEffect(() => {
    if (!autoRefresh) return undefined;
    const pollIfVisible = () => {
      if (typeof document === 'undefined' || !document.hidden) {
        loadTickets();
      }
    };
    const t = setInterval(pollIfVisible, 5000);
    const onVisibilityChange = () => {
      if (typeof document !== 'undefined' && !document.hidden) {
        loadTickets();
      }
    };
    document.addEventListener('visibilitychange', onVisibilityChange);
    return () => {
      clearInterval(t);
      document.removeEventListener('visibilitychange', onVisibilityChange);
    };
  }, [autoRefresh, loadTickets]);

  const itemsByTicket = useMemo(() => {
    const map = new Map();
    items.forEach((it) => {
      const tid = it.TicketId || it.ticketId;
      if (!map.has(tid)) map.set(tid, []);
      map.get(tid).push(it);
    });
    return map;
  }, [items]);

  const handleAdvance = async (ticketId, nextStatus) => {
    try {
      await fnbService.updateKdsTicketStatus(ticketId, nextStatus);
      await loadTickets();
    } catch (err) {
      setError(err?.message || 'Cập nhật trạng thái KDS thất bại.');
    }
  };

  return (
    <div style={{ minHeight: 'calc(100vh - 80px)', background: '#0f172a', color: '#f8fafc', padding: '1rem', borderRadius: 12, display: 'flex', flexDirection: 'column', gap: '0.9rem' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8, color: '#ffffff', fontSize: '1.35rem' }}>
            <Flame size={24} color="#f97316" /> KDS — Màn Hình Điều Phối Bếp &amp; Quầy Bar
          </h1>
          <div style={{ fontSize: '0.82rem', color: '#94a3b8' }}>
            Tự động làm mới mỗi 5 giây · SLA cảnh báo vàng &ge; 10 phút · SLA cảnh báo đỏ &ge; 20 phút
          </div>
        </div>
        <div style={{ display: 'flex', gap: '0.45rem', alignItems: 'center', flexWrap: 'wrap' }}>
          {STATIONS.map((s) => (
            <button
              key={s.code}
              type="button"
              onClick={() => setStation(s.code)}
              style={{
                padding: '0.4rem 0.75rem',
                borderRadius: 6,
                border: '1px solid #334155',
                background: station === s.code ? '#2563eb' : '#1e293b',
                color: '#ffffff',
                fontWeight: 600,
                cursor: 'pointer',
              }}
            >
              {s.label}
            </button>
          ))}
          <label style={{ fontSize: '0.8rem', display: 'inline-flex', alignItems: 'center', gap: 5, marginLeft: 6 }}>
            <input type="checkbox" checked={autoRefresh} onChange={(e) => setAutoRefresh(e.target.checked)} /> Auto 5s
          </label>
          <button
            type="button"
            onClick={loadTickets}
            style={{ padding: '0.4rem 0.7rem', borderRadius: 6, border: '1px solid #334155', background: '#1e293b', color: '#ffffff', cursor: 'pointer' }}
          >
            <RefreshCw size={14} />
          </button>
        </div>
      </div>

      {error && (
        <div style={{ padding: '0.6rem 0.85rem', borderRadius: 8, background: '#7f1d1d', color: '#fecaca', display: 'flex', alignItems: 'center', gap: 6 }}>
          <ShieldAlert size={16} /> {error}
        </div>
      )}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(290px, 1fr))', gap: '0.85rem' }}>
        {tickets.map((t) => {
          const tid = t.TicketId || t.ticketId;
          const elapsed = Number(t.ElapsedMinutes ?? 0);
          const slaColor = elapsed >= 20 ? '#dc2626' : elapsed >= 10 ? '#d97706' : '#16a34a';
          const ticketItems = itemsByTicket.get(tid) || [];
          const st = t.TicketStatus || 'QUEUED';

          return (
            <div key={tid} style={{ background: '#1e293b', border: `2px solid ${slaColor}`, borderRadius: 10, overflow: 'hidden', display: 'flex', flexDirection: 'column' }}>
              <div style={{ background: slaColor, padding: '0.5rem 0.75rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', color: '#ffffff' }}>
                <div>
                  <strong style={{ fontSize: '1rem' }}>{t.TableNameSnapshot || t.Channel}</strong>
                  <div style={{ fontSize: '0.74rem', opacity: 0.92 }}>Đợt #{t.RoundNo} · {t.PrepStationCode} · {t.OrderNo}</div>
                </div>
                <div style={{ display: 'inline-flex', alignItems: 'center', gap: 4, fontWeight: 800, fontSize: '0.95rem' }}>
                  <Clock size={15} /> {elapsed}p
                </div>
              </div>

              <div style={{ padding: '0.75rem', flex: 1, display: 'flex', flexDirection: 'column', gap: '0.45rem' }}>
                {ticketItems.map((it) => (
                  <div key={it.TicketItemId} style={{ borderBottom: '1px dashed #334155', paddingBottom: '0.4rem' }}>
                    <div style={{ fontSize: '0.95rem', fontWeight: 700 }}>
                      <span style={{ color: '#fbbf24', marginRight: 6 }}>{it.Qty}×</span>
                      {it.ProductName}
                    </div>
                    {it.ModifiersText && <div style={{ fontSize: '0.8rem', color: '#93c5fd' }}>+ {it.ModifiersText}</div>}
                    {it.LineNotes && <div style={{ fontSize: '0.8rem', color: '#fda4af', fontWeight: 600 }}>★ {it.LineNotes}</div>}
                  </div>
                ))}
              </div>

              <div style={{ padding: '0.6rem 0.75rem', background: '#0f172a', display: 'flex', gap: '0.45rem' }}>
                {st === 'QUEUED' && (
                  <button
                    type="button"
                    onClick={() => handleAdvance(tid, 'IN_PROGRESS')}
                    style={{ flex: 1, padding: '0.5rem', borderRadius: 6, border: 'none', background: '#2563eb', color: '#ffffff', fontWeight: 700, cursor: 'pointer', display: 'inline-flex', justifyContent: 'center', alignItems: 'center', gap: 5 }}
                  >
                    <Play size={15} /> Bắt đầu làm
                  </button>
                )}
                {st === 'IN_PROGRESS' && (
                  <button
                    type="button"
                    onClick={() => handleAdvance(tid, 'READY')}
                    style={{ flex: 1, padding: '0.5rem', borderRadius: 6, border: 'none', background: '#16a34a', color: '#ffffff', fontWeight: 700, cursor: 'pointer', display: 'inline-flex', justifyContent: 'center', alignItems: 'center', gap: 5 }}
                  >
                    <CheckCircle2 size={15} /> Xong món (Ready)
                  </button>
                )}
                {st === 'READY' && (
                  <button
                    type="button"
                    onClick={() => handleAdvance(tid, 'BUMPED')}
                    style={{ flex: 1, padding: '0.5rem', borderRadius: 6, border: 'none', background: '#7c3aed', color: '#ffffff', fontWeight: 700, cursor: 'pointer' }}
                  >
                    Đã ra bàn (Bump)
                  </button>
                )}
              </div>
            </div>
          );
        })}

        {tickets.length === 0 && (
          <div style={{ gridColumn: '1 / -1', textAlign: 'center', padding: '4rem 1rem', color: '#94a3b8' }}>
            Hiện không có phiếu chờ chế biến nào trên KDS.
          </div>
        )}
      </div>
    </div>
  );
}
