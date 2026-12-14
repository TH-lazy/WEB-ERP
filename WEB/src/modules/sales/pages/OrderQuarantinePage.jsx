import { useCallback, useEffect, useState } from 'react';
import { AlertTriangle, CheckCircle2, RefreshCw, RotateCcw, ShieldAlert, ShieldCheck, XCircle } from 'lucide-react';
import { v17Service } from '../../../services/v17Service';

export default function OrderQuarantinePage() {
  const [quarantine, setQuarantine] = useState([]);
  const [deadLetters, setDeadLetters] = useState([]);
  const [tab, setTab] = useState('QUARANTINE');
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const [qRes, dRes] = await Promise.all([
        v17Service.getQuarantineOrders(1, 30),
        v17Service.getOutboxDeadLetters(50),
      ]);
      setQuarantine(qRes?.data?.items || qRes?.data?.Items || []);
      setDeadLetters(Array.isArray(dRes?.data) ? dRes.data : []);
    } catch (err) {
      setError(err?.message || 'Không thể tải hàng đợi kiểm duyệt Anti-Abuse / DLQ.');
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadAll(); }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const handleDecide = async (orderId, decision) => {
    setError('');
    setNotice('');
    try {
      await v17Service.decideQuarantineOrder(orderId, decision, decision === 'REJECTED' ? 'Xác nhận spam / Sybil IP' : 'Đã xác minh khách thật');
      setNotice(`Đã ${decision === 'APPROVED' ? 'duyệt hợp lệ' : 'từ chối & hủy'} đơn hàng.`);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Xử lý quyết định thất bại.');
    }
  };

  const handleReplay = async (id) => {
    setError('');
    setNotice('');
    try {
      await v17Service.replayOutboxDeadLetter(id);
      setNotice(`Đã đưa sự kiện Outbox #${id} trở lại hàng đợi phát hành.`);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Replay sự kiện thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            <ShieldCheck size={22} /> Kiểm duyệt Đơn nghi vấn Spam (Anti-Abuse) & Outbox DLQ
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Cô lập các đơn đặt lặp nhiều nick cùng IP/Thiết bị/SĐT (RiskScore ≥ 70) khỏi hàng đợi khách thật, đồng thời giám sát & phát lại sự kiện lỗi (DLQ Replay).
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll}><RefreshCw size={15} /> Làm mới</button>
      </div>

      {error && <div className="alert alert-danger"><ShieldAlert size={16} /> {error}</div>}
      {notice && <div className="alert alert-success"><CheckCircle2 size={16} /> {notice}</div>}

      <div style={{ display: 'flex', gap: 8 }}>
        <button type="button" className={tab === 'QUARANTINE' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('QUARANTINE')}>
          <AlertTriangle size={15} /> Hàng đợi Nghi vấn Spam ({quarantine.length})
        </button>
        <button type="button" className={tab === 'DLQ' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('DLQ')}>
          <RotateCcw size={15} /> Outbox Dead-Letter Queue ({deadLetters.length})
        </button>
      </div>

      {tab === 'QUARANTINE' && (
        <div className="card" style={{ overflowX: 'auto' }}>
          {quarantine.length === 0 ? (
            <div style={{ padding: '2rem', textAlign: 'center' }} className="text-muted">Không có đơn hàng nghi vấn spam nào trong hàng đợi.</div>
          ) : (
            <table className="data-table">
              <thead>
                <tr>
                  <th>Mã đơn</th>
                  <th>Khách hàng / SĐT</th>
                  <th className="num-cell">Giá trị</th>
                  <th className="num-cell">Risk Score</th>
                  <th>Cờ rủi ro & IP Hash</th>
                  <th>Trạng thái</th>
                  <th>Hành động</th>
                </tr>
              </thead>
              <tbody>
                {quarantine.map((o) => {
                  const id = o.OrderId || o.orderId;
                  return (
                    <tr key={id}>
                      <td><strong>{o.OrderNo || o.orderNo}</strong></td>
                      <td>
                        {o.CustomerName || o.customerName || o.CustomerRef || o.customerRef}
                        <div className="text-muted" style={{ fontSize: '0.78rem' }}>{o.CustomerPhone || o.customerPhone}</div>
                      </td>
                      <td className="num-cell">{Number(o.GrandTotal ?? o.grandTotal ?? 0).toLocaleString('vi-VN')} ₫</td>
                      <td className="num-cell"><span className="badge badge-danger">{o.RiskScore ?? o.riskScore}/100</span></td>
                      <td style={{ fontSize: '0.76rem' }}>
                        <code>{o.ClientIpHash || o.clientIpHash || 'N/A'}</code>
                        <div className="text-muted">{o.RiskFlagsJson || o.riskFlagsJson}</div>
                      </td>
                      <td><span className="badge badge-warning">{o.QuarantineStatus || o.quarantineStatus}</span></td>
                      <td style={{ display: 'flex', gap: 6 }}>
                        <button type="button" className="btn-primary btn-sm" onClick={() => handleDecide(id, 'APPROVED')}>
                          <CheckCircle2 size={14} /> Duyệt
                        </button>
                        <button type="button" className="btn-secondary btn-sm" onClick={() => handleDecide(id, 'REJECTED')}>
                          <XCircle size={14} /> Hủy Spam
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          )}
        </div>
      )}

      {tab === 'DLQ' && (
        <div className="card" style={{ overflowX: 'auto' }}>
          {deadLetters.length === 0 ? (
            <div style={{ padding: '2rem', textAlign: 'center' }} className="text-muted">Outbox khỏe mạnh — 0 sự kiện Dead-Letter.</div>
          ) : (
            <table className="data-table">
              <thead>
                <tr>
                  <th>ID</th>
                  <th>EventName</th>
                  <th>Trạng thái / Retry</th>
                  <th>Lỗi gần nhất</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {deadLetters.map((m) => {
                  const id = m.OutboxMessageId || m.outboxMessageId;
                  return (
                    <tr key={id}>
                      <td>#{id}</td>
                      <td><strong>{m.EventName || m.eventName}</strong></td>
                      <td><span className="badge badge-danger">{m.Status || m.status} ({m.RetryCount ?? m.retryCount})</span></td>
                      <td style={{ maxWidth: 360, fontSize: '0.78rem' }}>{m.LastError || m.lastError}</td>
                      <td>
                        <button type="button" className="btn-primary btn-sm" onClick={() => handleReplay(id)}>
                          <RotateCcw size={14} /> Replay
                        </button>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          )}
        </div>
      )}
    </div>
  );
}
