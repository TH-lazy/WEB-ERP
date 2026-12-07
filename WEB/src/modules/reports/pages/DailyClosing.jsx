import { useCallback, useEffect, useState } from 'react';
import { Banknote, Calendar, CheckCircle, Printer, RefreshCw, RotateCcw } from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

function DailyClosing() {
  const { activeOrg } = useTenantAuth();
  const [date, setDate] = useState(new Date().toISOString().slice(0, 10));
  const [report, setReport] = useState({ byMethod: [], refunds: { refundCount: 0, totalRefunded: 0 } });
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [closedMsg, setClosedMsg] = useState('');

  const loadReport = useCallback(async () => {
    setLoading(true);
    setLoadError('');
    try {
      const data = await orderService.getDailyClosing(date);
      setReport({
        byMethod: Array.isArray(data?.byMethod) ? data.byMethod.filter(Boolean) : [],
        refunds: data?.refunds || { refundCount: 0, totalRefunded: 0 },
      });
    } catch (err) {
      setLoadError(err?.message || 'Không thể tải dữ liệu chốt ca từ OrderService.');
    } finally {
      setLoading(false);
    }
  }, [date]);

  useEffect(() => {
    const t = setTimeout(() => { loadReport(); }, 0);
    return () => clearTimeout(t);
  }, [loadReport, activeOrg?.organizationId]);

  const totalCollected = report.byMethod.reduce((s, r) => s + Number(r.netCollected ?? r.NetCollected ?? 0), 0);
  const totalRefunded = Number(report.refunds?.totalRefunded ?? report.refunds?.TotalRefunded ?? 0);
  const netDrawer = totalCollected - totalRefunded;

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Kết ca & Chốt sổ Doanh thu Ngày (Daily Closing)</h1>
          <p>Tổng hợp thực thu trực tiếp từ <code>ord.Payments</code> và hoàn tiền <code>ord.PaymentRefunds</code> của <strong>{activeOrg?.organizationCode}</strong>.</p>
        </div>
        <div className="header-buttons">
          <div className="with-icon">
            <Calendar size={15} />
            <input type="date" className="table-input" value={date} onChange={(e) => setDate(e.target.value)} />
          </div>
          <button type="button" className="btn-outline" disabled={loading} onClick={loadReport}><RefreshCw size={15} /> {loading ? 'Đang nạp...' : 'Nạp lại'}</button>
          <button type="button" className="btn-secondary" disabled={loading || Boolean(loadError)} onClick={() => window.print()}><Printer size={15} /> In biên bản</button>
          <button type="button" className="btn-primary" disabled={loading || Boolean(loadError)} onClick={() => setClosedMsg(`Đã xác nhận chốt ca ngày ${date} với thực thu ròng ${formatVnd(netDrawer)}.`)}>
            <CheckCircle size={15} /> Xác nhận Chốt ca
          </button>
        </div>
      </div>

      {loadError && (
        <div className="card" style={{ marginBottom: '1rem', padding: '0.75rem 1rem', borderLeft: '4px solid var(--error)', color: 'var(--error)' }}>
          {loadError} — Chức năng xác nhận chốt ca đã tạm khóa để tránh chốt sai số liệu 0 ₫.
        </div>
      )}

      {closedMsg && (
        <div className="alert-banner success"><CheckCircle size={16} /> <span>{closedMsg}</span></div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng thu trong ngày</span><span className="stat-icon"><Banknote size={18} /></span></div>
          <strong className="stat-value">{formatVnd(totalCollected)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng hoàn tiền (Refunds)</span><span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><RotateCcw size={18} /></span></div>
          <strong className="stat-value">{formatVnd(totalRefunded)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Thực thu ròng nộp quỹ</span><span className="stat-icon" style={{ background: 'var(--success-soft)', color: 'var(--success)' }}><CheckCircle size={18} /></span></div>
          <strong className="stat-value">{formatVnd(netDrawer)}</strong>
        </div>
      </div>

      <div className="card table-container">
        <div className="table-header"><h3>Bảng kê chi tiết theo Phương thức Thanh toán ({date})</h3></div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Phương thức thanh toán</th>
              <th className="num-cell">Số giao dịch</th>
              <th className="num-cell">Tổng khách đưa</th>
              <th className="num-cell">Tiền thối lại</th>
              <th className="num-cell">Thực thu ròng</th>
            </tr>
          </thead>
          <tbody>
            {report.byMethod.length === 0 ? (
              <tr><td colSpan={5} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa phát sinh giao dịch thanh toán nào trong ngày {date}.</td></tr>
            ) : (
              report.byMethod.map((r, idx) => (
                <tr key={r.paymentMethod || r.PaymentMethod || idx}>
                  <td><strong>{r.paymentMethod || r.PaymentMethod}</strong></td>
                  <td className="num-cell tabular">{r.txnCount ?? r.TxnCount ?? 0}</td>
                  <td className="num-cell tabular">{formatVnd(r.totalReceived ?? r.TotalReceived ?? 0)}</td>
                  <td className="num-cell tabular">{formatVnd(r.totalChange ?? r.TotalChange ?? 0)}</td>
                  <td className="num-cell tabular"><strong>{formatVnd(r.netCollected ?? r.NetCollected ?? 0)}</strong></td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default DailyClosing;
