import { Cell, Pie, PieChart, ResponsiveContainer, Tooltip } from 'recharts';
import { formatVnd } from '../../data/multiIndustrySeed';

const CHANNEL_COLORS = ['var(--chart-revenue)', 'var(--chart-profit)', 'var(--chart-cogs)', 'var(--chart-accent-2)', 'var(--chart-accent-3)'];

function ChannelMixDonutChart({ data = [], loading = false }) {
  const normalized = (data || []).map((c, idx) => ({
    channel: c.channel ?? c.Channel ?? 'WEB',
    orderCount: Number(c.orderCount ?? c.OrderCount ?? 0),
    netRevenue: Number(c.netRevenue ?? c.NetRevenue ?? c.revenue ?? c.Revenue ?? 0),
    grossProfit: Number(c.grossProfit ?? c.GrossProfit ?? 0),
    color: CHANNEL_COLORS[idx % CHANNEL_COLORS.length],
  }));

  const totalRev = normalized.reduce((s, x) => s + Math.max(0, x.netRevenue), 0);

  return (
    <div className="card exec-chart-card">
      <div className="card-header">
        <div>
          <h3>Cơ cấu theo Kênh bán</h3>
          <small className="text-muted">Tỷ trọng doanh thu thuần & lãi gộp</small>
        </div>
      </div>

      {loading ? (
        <div className="exec-chart-skeleton" aria-busy="true">Đang tải cơ cấu kênh...</div>
      ) : normalized.length === 0 ? (
        <div className="empty-state" style={{ padding: '2rem' }}>Chưa có doanh thu theo kênh.</div>
      ) : (
        <div className="exec-donut-wrap">
          <div style={{ width: '100%', height: 185 }}>
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie
                  data={normalized}
                  dataKey="netRevenue"
                  nameKey="channel"
                  cx="50%"
                  cy="50%"
                  innerRadius={52}
                  outerRadius={78}
                  paddingAngle={2}
                >
                  {normalized.map((entry) => (
                    <Cell key={entry.channel} fill={entry.color} />
                  ))}
                </Pie>
                <Tooltip
                  contentStyle={{
                    background: 'var(--chart-tooltip-bg)',
                    border: '1px solid var(--chart-tooltip-border)',
                    borderRadius: 10,
                    fontSize: '0.82rem',
                  }}
                  formatter={(val) => [formatVnd(Number(val || 0)), 'Doanh thu thuần']}
                />
              </PieChart>
            </ResponsiveContainer>
          </div>

          <div className="exec-channel-legend">
            {normalized.map((item) => {
              const pct = totalRev > 0 ? ((item.netRevenue / totalRev) * 100).toFixed(1) : '0.0';
              return (
                <div key={item.channel} className="exec-channel-row">
                  <span style={{ display: 'inline-flex', alignItems: 'center', gap: '0.45rem' }}>
                    <span style={{ width: 10, height: 10, borderRadius: 99, background: item.color, display: 'inline-block' }} />
                    <strong>{item.channel}</strong>
                    <small className="text-muted">({item.orderCount} đơn)</small>
                  </span>
                  <span className="tabular" style={{ textAlign: 'right' }}>
                    <strong>{pct}%</strong>
                    <small className="text-muted" style={{ display: 'block' }}>{formatVnd(item.netRevenue)}</small>
                  </span>
                </div>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}

export default ChannelMixDonutChart;
