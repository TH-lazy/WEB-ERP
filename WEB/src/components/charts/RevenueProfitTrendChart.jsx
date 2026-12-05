import { useState } from 'react';
import {
  Bar,
  CartesianGrid,
  ComposedChart,
  Legend,
  Line,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { Table2, TrendingUp } from 'lucide-react';
import { formatVnd } from '../../data/multiIndustrySeed';

function shortMoney(v) {
  const num = Number(v || 0);
  const abs = Math.abs(num);
  if (abs >= 1_000_000_000) return `${(num / 1_000_000_000).toFixed(1)}tỷ`;
  if (abs >= 1_000_000) return `${(num / 1_000_000).toFixed(1)}tr`;
  if (abs >= 1_000) return `${(num / 1_000).toFixed(0)}k`;
  return String(num);
}

function RevenueProfitTrendChart({ data = [], loading = false }) {
  const [tableMode, setTableMode] = useState(false);
  const [showCogs, setShowCogs] = useState(true);
  const [showProfit, setShowProfit] = useState(true);

  const normalized = (data || []).map((row) => {
    const rawDate = row.bucketDate ?? row.BucketDate ?? '';
    const label = rawDate ? new Date(rawDate).toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' }) : '';
    const netRevenue = Number(row.netRevenue ?? row.NetRevenue ?? 0);
    const netCogs = Number(row.netCogs ?? row.NetCogs ?? 0);
    const grossProfit = Number(row.grossProfit ?? row.GrossProfit ?? (netRevenue - netCogs));
    const marginPct = Number(row.grossMarginPct ?? row.GrossMarginPct ?? (netRevenue > 0 ? (grossProfit / netRevenue) * 100 : 0));
    return { label, rawDate, netRevenue, netCogs, grossProfit, marginPct, orderCount: Number(row.orderCount ?? row.OrderCount ?? 0) };
  });

  return (
    <div className="card exec-chart-card">
      <div className="card-header">
        <div>
          <h3>Xu hướng Doanh thu thuần, Giá vốn (COGS) & Lợi nhuận gộp</h3>
          <small className="text-muted">Số liệu tổng hợp Server-Side theo ngày (hiển thị cả giao dịch bán lỗ)</small>
        </div>
        <div className="exec-chart-controls">
          <label className="exec-toggle-chip">
            <input type="checkbox" checked={showCogs} onChange={(e) => setShowCogs(e.target.checked)} />
            Giá vốn
          </label>
          <label className="exec-toggle-chip">
            <input type="checkbox" checked={showProfit} onChange={(e) => setShowProfit(e.target.checked)} />
            Lãi/Lỗ gộp
          </label>
          <button type="button" className="btn-outline btn-sm" onClick={() => setTableMode((v) => !v)}>
            {tableMode ? <><TrendingUp size={13} /> Biểu đồ</> : <><Table2 size={13} /> Bảng số</>}
          </button>
        </div>
      </div>

      {loading ? (
        <div className="exec-chart-skeleton" aria-busy="true">Đang tổng hợp biểu đồ doanh thu & biên lợi nhuận...</div>
      ) : normalized.length === 0 ? (
        <div className="empty-state" style={{ padding: '2.25rem' }}>
          Chưa có giao dịch hợp lệ trong khoảng thời gian đã chọn.
        </div>
      ) : tableMode ? (
        <div style={{ maxHeight: 290, overflowY: 'auto' }}>
          <table className="data-table">
            <thead>
              <tr>
                <th>Ngày</th>
                <th className="num-cell">Số đơn</th>
                <th className="num-cell">Doanh thu thuần</th>
                <th className="num-cell">Giá vốn (COGS)</th>
                <th className="num-cell">Lãi/Lỗ gộp</th>
                <th className="num-cell">Biên %</th>
              </tr>
            </thead>
            <tbody>
              {normalized.map((r, i) => (
                <tr key={r.rawDate || i}>
                  <td>{r.label}</td>
                  <td className="num-cell tabular">{r.orderCount}</td>
                  <td className="num-cell tabular">{formatVnd(r.netRevenue)}</td>
                  <td className="num-cell tabular">{formatVnd(r.netCogs)}</td>
                  <td className="num-cell tabular" style={{ color: r.grossProfit < 0 ? 'var(--error)' : 'var(--success)', fontWeight: 700 }}>
                    {r.grossProfit < 0 ? `-${formatVnd(Math.abs(r.grossProfit))}` : formatVnd(r.grossProfit)}
                  </td>
                  <td className="num-cell tabular">{r.marginPct.toFixed(1)}%</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        <div style={{ width: '100%', height: 290 }}>
          <ResponsiveContainer width="100%" height="100%">
            <ComposedChart data={normalized} margin={{ top: 10, right: 16, left: 4, bottom: 0 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="var(--chart-grid)" vertical={false} />
              <XAxis dataKey="label" tick={{ fontSize: 12, fill: 'var(--text-muted)' }} />
              <YAxis tickFormatter={shortMoney} tick={{ fontSize: 12, fill: 'var(--text-muted)' }} width={58} />
              <Tooltip
                contentStyle={{
                  background: 'var(--chart-tooltip-bg)',
                  border: '1px solid var(--chart-tooltip-border)',
                  borderRadius: 10,
                  fontSize: '0.82rem',
                }}
                formatter={(val, name) => {
                  const num = Number(val || 0);
                  const txt = num < 0 ? `-${formatVnd(Math.abs(num))}` : formatVnd(num);
                  return [txt, name];
                }}
              />
              <Legend wrapperStyle={{ fontSize: '0.8rem' }} />
              <Bar dataKey="netRevenue" name="Doanh thu thuần" fill="var(--chart-revenue)" radius={[4, 4, 0, 0]} maxBarSize={28} />
              {showCogs && <Bar dataKey="netCogs" name="Giá vốn (COGS)" fill="var(--chart-cogs)" radius={[4, 4, 0, 0]} maxBarSize={28} />}
              {showProfit && (
                <Line
                  type="monotone"
                  dataKey="grossProfit"
                  name="Lợi nhuận gộp"
                  stroke="var(--chart-profit)"
                  strokeWidth={2.5}
                  dot={{ r: 3 }}
                  activeDot={{ r: 5 }}
                />
              )}
            </ComposedChart>
          </ResponsiveContainer>
        </div>
      )}
    </div>
  );
}

export default RevenueProfitTrendChart;
