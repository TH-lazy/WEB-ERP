import { ArrowDownRight, ArrowUpRight } from 'lucide-react';
import { Line, LineChart, ResponsiveContainer } from 'recharts';

function KpiMetricCard({
  title,
  value,
  subtext,
  icon,
  tone = 'primary',
  deltaPct = null,
  sparklineData = [],
  negativeValue = false,
  onClick,
}) {
  const toneStyles = {
    primary: { bg: 'var(--primary-soft)', fg: 'var(--primary)' },
    success: { bg: 'var(--success-soft)', fg: 'var(--success)' },
    info: { bg: 'var(--info-soft)', fg: 'var(--info)' },
    warning: { bg: 'var(--warning-soft)', fg: 'var(--warning)' },
    danger: { bg: 'var(--error-soft)', fg: 'var(--error)' },
  }[tone] || { bg: 'var(--primary-soft)', fg: 'var(--primary)' };

  const hasDelta = deltaPct !== null && deltaPct !== undefined && !Number.isNaN(Number(deltaPct));
  const deltaNum = hasDelta ? Number(deltaPct) : 0;
  const isDeltaPos = deltaNum >= 0;

  return (
    <div
      className="card stat-card exec-kpi-card"
      onClick={onClick}
      style={onClick ? { cursor: 'pointer' } : undefined}
    >
      <div className="stat-header">
        <div className="stat-icon" style={{ background: toneStyles.bg, color: toneStyles.fg }}>
          {icon}
        </div>
        {hasDelta ? (
          <div className={`stat-change ${isDeltaPos ? 'positive' : 'negative'}`}>
            {isDeltaPos ? <ArrowUpRight size={14} /> : <ArrowDownRight size={14} />}
            <span className="tabular">{isDeltaPos ? '+' : ''}{deltaNum.toFixed(1)}%</span>
          </div>
        ) : (
          <div className="stat-change positive">
            <span>{subtext}</span>
          </div>
        )}
      </div>

      <div className="exec-kpi-body">
        <div>
          <h3 className="stat-value tabular" style={negativeValue ? { color: 'var(--error)' } : undefined}>
            {value}
          </h3>
          <p className="stat-title">{title}</p>
          {hasDelta && subtext && <small className="text-muted">{subtext}</small>}
        </div>

        {Array.isArray(sparklineData) && sparklineData.length >= 2 && (
          <div className="exec-kpi-spark" aria-hidden="true">
            <ResponsiveContainer width="100%" height={36}>
              <LineChart data={sparklineData}>
                <Line
                  type="monotone"
                  dataKey="v"
                  stroke={negativeValue ? 'var(--chart-loss)' : toneStyles.fg}
                  strokeWidth={2}
                  dot={false}
                  isAnimationActive={false}
                />
              </LineChart>
            </ResponsiveContainer>
          </div>
        )}
      </div>
    </div>
  );
}

export default KpiMetricCard;
