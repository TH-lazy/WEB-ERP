import { useCallback, useEffect, useState } from 'react';
import { AlertTriangle, BarChart3, DollarSign, Percent, RefreshCw, TrendingDown, TrendingUp } from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

function SalesReport() {
  const { activeOrg } = useTenantAuth();
  const [days, setDays] = useState(30);
  const [report, setReport] = useState({ summary: null, byChannel: [] });
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState('');

  const loadReport = useCallback(async () => {
    setLoading(true);
    setLoadError('');
    try {
      const data = await orderService.getSalesReport(days);
      setReport({
        summary: data?.summary || null,
        byChannel: Array.isArray(data?.byChannel) ? data.byChannel.filter(Boolean) : [],
      });
    } catch (err) {
      setLoadError(err?.message || 'Không thể tải báo cáo doanh thu từ OrderService.');
    } finally {
      setLoading(false);
    }
  }, [days]);

  useEffect(() => {
    const t = setTimeout(() => { loadReport(); }, 0);
    return () => clearTimeout(t);
  }, [loadReport, activeOrg?.organizationId]);

  const s = report.summary || {};
  const grossRev = Number(s.grossRevenue ?? s.GrossRevenue ?? 0);
  const netRev = Number(s.netRevenue ?? s.NetRevenue ?? grossRev);
  const salesReturns = Number(s.salesReturnsAmount ?? s.SalesReturnsAmount ?? 0);
  const cashCollected = Number(s.cashCollected ?? s.CashCollected ?? 0);
  const netCogs = Number(s.netCogs ?? s.NetCogs ?? s.exactCogs ?? s.ExactCogs ?? 0);
  const exactLineCount = Number(s.exactCogsLineCount ?? s.ExactCogsLineCount ?? 0);
  const missingCostCount = Number(s.missingCostLineCount ?? s.MissingCostLineCount ?? 0);
  // V7.0 (BR-03): Hiển thị trung thực Lợi nhuận gộp kể cả khi BÁN LỖ (số âm) — tuyệt đối không dùng Math.max(0, ...)
  const grossProfit = Number(s.grossProfit ?? s.GrossProfit ?? (netRev - netCogs));
  const isLoss = grossProfit < 0;
  const marginPct = Number(
    s.grossMarginPct ?? s.GrossMarginPct ?? (netRev > 0 ? ((grossProfit / netRev) * 100) : 0)
  ).toFixed(2);

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Báo cáo Doanh thu Thuần & Lời/Lỗ (Net Revenue & Gross Margin)</h1>
          <p>
            Số liệu trực tiếp từ <code>ord.usp_Report_SalesAndCogs</code> (đã loại VAT, trừ trả hàng & phản ánh trung thực giao dịch lỗ) ·{' '}
            <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <select className="table-input" value={days} onChange={(e) => setDays(Number(e.target.value))}>
            <option value={7}>7 ngày gần nhất</option>
            <option value={30}>30 ngày gần nhất</option>
            <option value={90}>90 ngày gần nhất</option>
            <option value={365}>365 ngày</option>
          </select>
          <button type="button" className="btn-outline" disabled={loading} onClick={loadReport}><RefreshCw size={15} /> {loading ? 'Đang tải...' : 'Làm mới'}</button>
        </div>
      </div>

      {loadError && (
        <div className="card" style={{ marginBottom: '1rem', padding: '0.75rem 1rem', borderLeft: '4px solid var(--error)', color: 'var(--error)' }}>
          {loadError}
        </div>
      )}

      {isLoss && (
        <div className="card" style={{ marginBottom: '1rem', borderLeft: '4px solid var(--error)', background: 'var(--error-soft)', padding: '0.85rem 1rem', display: 'flex', alignItems: 'center', gap: '0.65rem' }}>
          <AlertTriangle size={18} style={{ color: 'var(--error)', flexShrink: 0 }} />
          <div>
            <strong style={{ color: 'var(--error)' }}>Cảnh báo Lợi nhuận gộp âm trong kỳ ({formatVnd(grossProfit)})</strong>
            <div className="text-muted" style={{ fontSize: '0.82rem' }}>
              Tổng giá vốn thực xuất đang cao hơn doanh thu thuần. Vui lòng kiểm tra màn hình <strong>Quản lý Giá & Biên lợi nhuận</strong> để rà soát SKU bán dưới giá vốn.
            </div>
          </div>
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">Doanh thu thuần ({s.validOrders ?? s.ValidOrders ?? 0} đơn)</span>
            <span className="stat-icon"><DollarSign size={18} /></span>
          </div>
          <strong className="stat-value tabular">{formatVnd(netRev)}</strong>
          <small className="text-muted">Tổng TT gồm VAT: {formatVnd(grossRev)} · Trả hàng: {formatVnd(salesReturns)}</small>
        </div>
        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">Thực thu tiền về (Cash Collected)</span>
            <span className="stat-icon"><TrendingUp size={18} /></span>
          </div>
          <strong className="stat-value tabular">{formatVnd(cashCollected)}</strong>
          <small className="text-muted">VAT đầu ra: {formatVnd(Number(s.totalVat ?? s.TotalVat ?? 0))}</small>
        </div>
        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">Giá vốn thuần (Net COGS)</span>
            <span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><BarChart3 size={18} /></span>
          </div>
          <strong className="stat-value tabular">{formatVnd(netCogs)}</strong>
          <small className="text-muted">{exactLineCount} dòng Exact COGS{missingCostCount > 0 ? ` · ${missingCostCount} dòng thiếu giá vốn` : ''}</small>
        </div>
        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">{isLoss ? 'Lỗ gộp thực tế' : 'Lãi gộp thực tế'} (Margin {marginPct}%)</span>
            <span
              className="stat-icon"
              style={{
                background: isLoss ? 'var(--error-soft)' : 'var(--success-soft)',
                color: isLoss ? 'var(--error)' : 'var(--success)',
              }}
            >
              {isLoss ? <TrendingDown size={18} /> : <Percent size={18} />}
            </span>
          </div>
          <strong className="stat-value tabular" style={{ color: isLoss ? 'var(--error)' : 'var(--success)' }}>
            {grossProfit < 0 ? `-${formatVnd(Math.abs(grossProfit))}` : formatVnd(grossProfit)}
          </strong>
          <small className="text-muted">Công thức chuẩn: Doanh thu thuần − Giá vốn thuần</small>
        </div>
      </div>

      <div className="card table-container">
        <div className="table-header"><h3>Phân tích Doanh thu thuần & Lời/Lỗ theo Kênh bán hàng</h3></div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Kênh bán hàng</th>
              <th className="num-cell">Số đơn hợp lệ</th>
              <th className="num-cell">Doanh thu thuần</th>
              <th className="num-cell">Giá vốn (COGS)</th>
              <th className="num-cell">Lãi / Lỗ gộp</th>
              <th className="num-cell">Đã thanh toán</th>
            </tr>
          </thead>
          <tbody>
            {report.byChannel.length === 0 ? (
              <tr><td colSpan={6} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có đơn hàng trong khoảng thời gian đã chọn.</td></tr>
            ) : (
              report.byChannel.map((c, idx) => {
                const chNetRev = Number(c.netRevenue ?? c.NetRevenue ?? c.revenue ?? c.Revenue ?? 0);
                const chCogs = Number(c.totalCogs ?? c.TotalCogs ?? 0);
                const chGp = Number(c.grossProfit ?? c.GrossProfit ?? (chNetRev - chCogs));
                const chLoss = chGp < 0;
                return (
                  <tr key={c.channel || c.Channel || idx}>
                    <td><span className="badge badge-primary">{c.channel || c.Channel}</span></td>
                    <td className="num-cell tabular">{c.orderCount ?? c.OrderCount ?? 0}</td>
                    <td className="num-cell tabular"><strong>{formatVnd(chNetRev)}</strong></td>
                    <td className="num-cell tabular">{formatVnd(chCogs)}</td>
                    <td className="num-cell tabular" style={{ color: chLoss ? 'var(--error)' : 'var(--success)', fontWeight: 700 }}>
                      {chLoss ? `-${formatVnd(Math.abs(chGp))}` : formatVnd(chGp)}
                    </td>
                    <td className="num-cell tabular">{formatVnd(c.paid ?? c.Paid ?? 0)}</td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default SalesReport;
