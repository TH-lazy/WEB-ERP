import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { formatVnd } from '../../data/multiIndustrySeed';

function shortMoney(v) {
  const num = Number(v || 0);
  if (Math.abs(num) >= 1_000_000_000) return `${(num / 1_000_000_000).toFixed(1)}tỷ`;
  if (Math.abs(num) >= 1_000_000) return `${(num / 1_000_000).toFixed(1)}tr`;
  if (Math.abs(num) >= 1_000) return `${(num / 1_000).toFixed(0)}k`;
  return String(num);
}

function InventoryValuationChart({ warehouses = [], loading = false }) {
  const normalized = (warehouses || []).map((w) => ({
    warehouseRef: w.warehouseRef ?? w.WarehouseRef ?? 'WH',
    warehouseName: w.warehouseName ?? w.WarehouseName ?? w.warehouseRef ?? 'Kho',
    totalValue: Number(w.totalValue ?? w.TotalValue ?? 0),
    totalQty: Number(w.totalQty ?? w.TotalQty ?? 0),
    lowStockCount: Number(w.lowStockCount ?? w.LowStockCount ?? 0),
  }));

  return (
    <div className="card exec-chart-card">
      <div className="card-header">
        <div>
          <h3>Phân bổ Giá trị Tồn kho theo Kho</h3>
          <small className="text-muted">Tính theo giá vốn thực tế trên toàn bộ SKU của từng kho</small>
        </div>
      </div>

      {loading ? (
        <div className="exec-chart-skeleton" aria-busy="true">Đang tính giá trị tồn kho theo kho...</div>
      ) : normalized.length === 0 ? (
        <div className="empty-state" style={{ padding: '1.75rem' }}>Chưa có dữ liệu tồn kho theo kho.</div>
      ) : (
        <div style={{ width: '100%', height: Math.max(180, normalized.length * 46 + 40) }}>
          <ResponsiveContainer width="100%" height="100%">
            <BarChart data={normalized} layout="vertical" margin={{ top: 4, right: 20, left: 8, bottom: 4 }}>
              <CartesianGrid strokeDasharray="3 3" stroke="var(--chart-grid)" horizontal={false} />
              <XAxis type="number" tickFormatter={shortMoney} tick={{ fontSize: 12, fill: 'var(--text-muted)' }} />
              <YAxis type="category" dataKey="warehouseRef" width={92} tick={{ fontSize: 12, fill: 'var(--text-secondary)' }} />
              <Tooltip
                contentStyle={{
                  background: 'var(--chart-tooltip-bg)',
                  border: '1px solid var(--chart-tooltip-border)',
                  borderRadius: 10,
                  fontSize: '0.82rem',
                }}
                formatter={(val) => [formatVnd(Number(val || 0)), 'Giá trị tồn']}
              />
              <Bar dataKey="totalValue" name="Giá trị tồn kho" fill="var(--chart-accent-3)" radius={[0, 5, 5, 0]} maxBarSize={24} />
            </BarChart>
          </ResponsiveContainer>
        </div>
      )}
    </div>
  );
}

export default InventoryValuationChart;
