import { useCallback, useEffect, useState } from 'react';
import { BarChart3, RefreshCw, Scale } from 'lucide-react';
import { apiRequest } from '../../../services/apiClient';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function BudgetControllingPage() {
  const [fiscalYear, setFiscalYear] = useState(new Date().getFullYear());
  const [budgetRows, setBudgetRows] = useState([]);
  const [pnlRows, setPnlRows] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [bRes, pRes] = await Promise.all([
        apiRequest(`/api/accounting/controlling/budget-vs-actual?fiscalYear=${fiscalYear}`),
        apiRequest('/api/accounting/controlling/pnl-by-cost-center?days=90'),
      ]);
      setBudgetRows(toSafeArray(bRes?.data));
      setPnlRows(toSafeArray(pRes?.data));
    } catch (err) {
      setError(err?.message || 'Không tải được dữ liệu Kiểm soát Ngân sách & Cost Center.');
    } finally {
      setLoading(false);
    }
  }, [fiscalYear]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <BarChart3 size={22} /> Kiểm soát Ngân sách &amp; Lãi/Lỗ theo Cost Center (Controlling)
          </h1>
          <p className="text-muted">So sánh Ngân sách vs Thực chi (WARN / HARD_BLOCK 50015) và P&amp;L theo Trung tâm chi phí / Dự án.</p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
          <input type="number" className="form-control" style={{ width: 96 }} value={fiscalYear} onChange={(e) => setFiscalYear(Number(e.target.value))} />
          <button type="button" className="btn-outline" onClick={loadData} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}

      <div className="card" style={{ padding: '1rem', marginBottom: '1rem', overflowX: 'auto' }}>
        <h3 style={{ marginTop: 0, display: 'flex', alignItems: 'center', gap: '0.4rem' }}><Scale size={16} /> Ngân sách vs Thực tế (Budget vs Actual — {fiscalYear})</h3>
        <table className="data-table">
          <thead>
            <tr>
              <th>Cost Center</th>
              <th>TK</th>
              <th>Tháng</th>
              <th className="num-cell">Ngân sách</th>
              <th className="num-cell">Thực chi</th>
              <th className="num-cell">Còn lại</th>
              <th className="num-cell">% Sử dụng</th>
            </tr>
          </thead>
          <tbody>
            {budgetRows.length === 0 ? (
              <tr><td colSpan={7} className="text-muted">Chưa có định mức ngân sách năm {fiscalYear}.</td></tr>
            ) : budgetRows.map((r, idx) => (
              <tr key={`${r.CostCenterCode || idx}-${r.AccountCode}-${r.PeriodMonth}`}>
                <td><strong>{r.CostCenterCode || r.costCenterCode}</strong> — {r.CostCenterName || r.costCenterName}</td>
                <td><code>{r.AccountCode || r.accountCode}</code></td>
                <td>T{r.PeriodMonth ?? r.periodMonth}</td>
                <td className="num-cell">{fmtVnd(r.BudgetAmount ?? r.budgetAmount)}</td>
                <td className="num-cell">{fmtVnd(r.ActualAmount ?? r.actualAmount)}</td>
                <td className="num-cell">{fmtVnd(r.RemainingBudget ?? r.remainingBudget)}</td>
                <td className="num-cell"><strong>{Number(r.UtilizationPercent ?? r.utilizationPercent ?? 0)}%</strong></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
        <h3 style={{ marginTop: 0 }}>Lãi/Lỗ theo Trung tâm Chi phí (P&amp;L by Cost Center — 90 ngày)</h3>
        <table className="data-table">
          <thead>
            <tr>
              <th>Mã Cost Center</th>
              <th>Tên trung tâm</th>
              <th className="num-cell">Doanh thu</th>
              <th className="num-cell">Chi phí</th>
              <th className="num-cell">Lợi nhuận thuần</th>
            </tr>
          </thead>
          <tbody>
            {pnlRows.length === 0 ? (
              <tr><td colSpan={5} className="text-muted">Chưa có phát sinh P&amp;L theo Cost Center.</td></tr>
            ) : pnlRows.map((r, idx) => (
              <tr key={r.CostCenterCode || idx}>
                <td><code>{r.CostCenterCode || r.costCenterCode}</code></td>
                <td>{r.CostCenterName || r.costCenterName}</td>
                <td className="num-cell">{fmtVnd(r.Revenue ?? r.revenue)}</td>
                <td className="num-cell">{fmtVnd(r.Expense ?? r.expense)}</td>
                <td className="num-cell"><strong>{fmtVnd(r.NetProfit ?? r.netProfit)}</strong></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default BudgetControllingPage;
