import { useCallback, useEffect, useState } from 'react';
import { BarChart3, DollarSign, Percent, RefreshCw, TrendingUp } from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

function SalesReport() {
  const { activeOrg } = useTenantAuth();
  const [days, setDays] = useState(30);
  const [report, setReport] = useState({ summary: null, byChannel: [] });

  const loadReport = useCallback(async () => {
    try {
      const data = await orderService.getSalesReport(days);
      setReport({ summary: data?.summary || null, byChannel: Array.isArray(data?.byChannel) ? data.byChannel : [] });
    } catch {
      setReport({ summary: null, byChannel: [] });
    }
  }, [days]);

  useEffect(() => {
    const t = setTimeout(() => { loadReport(); }, 0);
    return () => clearTimeout(t);
  }, [loadReport, activeOrg.organizationId]);

  const s = report.summary || {};
  const grossRev = Number(s.grossRevenue ?? s.GrossRevenue ?? 0);
  const cashCollected = Number(s.cashCollected ?? s.CashCollected ?? 0);
  const cogs = Number(s.exactCogs ?? s.ExactCogs ?? s.estimatedCogs ?? s.EstimatedCogs ?? 0);
  const exactLineCount = Number(s.exactCogsLineCount ?? s.ExactCogsLineCount ?? 0);
  const grossProfit = Math.max(0, grossRev - cogs);
  const marginPct = grossRev > 0 ? ((grossProfit / grossRev) * 100).toFixed(1) : '0.0';

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Báo cáo Doanh thu & Lãi gộp (Sales & Gross Margin)</h1>
          <p>Số liệu trực tiếp từ <code>ord.usp_Report_SalesAndCogs</code> cô lập theo <strong>{activeOrg?.organizationCode}</strong>.</p>
        </div>
        <div className="header-buttons">
          <select className="table-input" value={days} onChange={(e) => setDays(Number(e.target.value))}>
            <option value={7}>7 ngày gần nhất</option>
            <option value={30}>30 ngày gần nhất</option>
            <option value={90}>90 ngày gần nhất</option>
            <option value={365}>365 ngày</option>
          </select>
          <button type="button" className="btn-outline" onClick={loadReport}><RefreshCw size={15} /> Làm mới</button>
        </div>
      </div>

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Doanh thu hợp lệ ({s.validOrders ?? s.ValidOrders ?? 0} đơn)</span><span className="stat-icon"><DollarSign size={18} /></span></div>
          <strong className="stat-value">{formatVnd(grossRev)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Thực thu tiền về (Cash Collected)</span><span className="stat-icon"><TrendingUp size={18} /></span></div>
          <strong className="stat-value">{formatVnd(cashCollected)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Giá vốn hàng bán (COGS · {exactLineCount} dòng Exact)</span><span className="stat-icon"><BarChart3 size={18} /></span></div>
          <strong className="stat-value">{formatVnd(cogs)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Lãi gộp (Gross Margin {marginPct}%)</span><span className="stat-icon" style={{ background: 'var(--success-soft)', color: 'var(--success)' }}><Percent size={18} /></span></div>
          <strong className="stat-value">{formatVnd(grossProfit)}</strong>
        </div>
      </div>

      <div className="card table-container">
        <div className="table-header"><h3>Phân tích Doanh thu theo Kênh bán hàng (POS / Web / Omnichannel)</h3></div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Kênh bán hàng</th>
              <th className="num-cell">Số đơn hợp lệ</th>
              <th className="num-cell">Tổng doanh thu</th>
              <th className="num-cell">Đã thanh toán</th>
            </tr>
          </thead>
          <tbody>
            {report.byChannel.length === 0 ? (
              <tr><td colSpan={4} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có đơn hàng trong khoảng thời gian đã chọn.</td></tr>
            ) : (
              report.byChannel.map((c, idx) => (
                <tr key={c.channel || c.Channel || idx}>
                  <td><span className="badge badge-primary">{c.channel || c.Channel}</span></td>
                  <td className="num-cell tabular">{c.orderCount ?? c.OrderCount ?? 0}</td>
                  <td className="num-cell tabular"><strong>{formatVnd(c.revenue ?? c.Revenue ?? 0)}</strong></td>
                  <td className="num-cell tabular">{formatVnd(c.paid ?? c.Paid ?? 0)}</td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default SalesReport;
