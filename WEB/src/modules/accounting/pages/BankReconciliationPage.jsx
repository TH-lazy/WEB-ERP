import { useCallback, useEffect, useState } from 'react';
import { Landmark, RefreshCw, Scale } from 'lucide-react';
import { apiRequest } from '../../../services/apiClient';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function BankReconciliationPage() {
  const [statements, setStatements] = useState([]);
  const [consolidatedBs, setConsolidatedBs] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [sRes, cRes] = await Promise.all([
        apiRequest('/api/accounting/bank-reconciliation/statements'),
        apiRequest('/api/accounting/consolidation/balance-sheet'),
      ]);
      setStatements(toSafeArray(sRes?.data));
      setConsolidatedBs(toSafeArray(cRes?.data));
    } catch (err) {
      setError(err?.message || 'Không tải được dữ liệu Đối soát Ngân hàng & Hợp nhất Tập đoàn.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Landmark size={22} /> Đối soát Sổ phụ Ngân hàng (TK 112) &amp; Hợp nhất Tập đoàn
          </h1>
          <p className="text-muted">Đối chiếu tự động sao kê ngân hàng (±3 ngày + mã tham chiếu) và Bảng Cân đối Kế toán Hợp nhất (loại trừ 131/331 &amp; 511/632).</p>
        </div>
        <button type="button" className="btn-outline" onClick={loadData} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}

      <div className="card" style={{ padding: '1rem', marginBottom: '1rem', overflowX: 'auto' }}>
        <h3 style={{ marginTop: 0 }}>Lịch sử Đối soát Sổ phụ Ngân hàng (TK 112)</h3>
        <table className="data-table">
          <thead>
            <tr>
              <th>Ngân hàng</th>
              <th>Số tài khoản</th>
              <th>Ngày sao kê</th>
              <th className="num-cell">Tổng dòng</th>
              <th className="num-cell">Khớp tự động</th>
              <th className="num-cell">Chưa khớp (Suspense)</th>
            </tr>
          </thead>
          <tbody>
            {statements.length === 0 ? (
              <tr><td colSpan={6} className="text-muted">Chưa có tệp sao kê ngân hàng nào được nhập.</td></tr>
            ) : statements.map((s) => (
              <tr key={s.StatementId || s.statementId}>
                <td><strong>{s.BankName || s.bankName}</strong></td>
                <td><code>{s.BankAccountNo || s.bankAccountNo}</code></td>
                <td>{String(s.StatementDate || s.statementDate || '').slice(0, 10)}</td>
                <td className="num-cell">{s.TotalLines ?? s.totalLines}</td>
                <td className="num-cell" style={{ color: 'var(--success)' }}>{s.MatchedLines ?? s.matchedLines}</td>
                <td className="num-cell" style={{ color: 'var(--warning)' }}>{s.SuspenseLines ?? s.suspenseLines}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
        <h3 style={{ marginTop: 0, display: 'flex', alignItems: 'center', gap: '0.4rem' }}><Scale size={16} /> Bảng Cân đối Kế toán Hợp nhất (Consolidated Balance Sheet)</h3>
        <table className="data-table">
          <thead>
            <tr>
              <th>Nhóm</th>
              <th>Mã TK</th>
              <th>Tên tài khoản</th>
              <th className="num-cell">Số dư hợp nhất</th>
            </tr>
          </thead>
          <tbody>
            {consolidatedBs.length === 0 ? (
              <tr><td colSpan={4} className="text-muted">Chưa có dữ liệu hợp nhất.</td></tr>
            ) : consolidatedBs.map((row, idx) => (
              <tr key={`${row.AccountCode || idx}`}>
                <td><span className="badge badge-info">{row.AccountType || row.accountType}</span></td>
                <td><code>{row.AccountCode || row.accountCode}</code></td>
                <td>{row.AccountName || row.accountName}</td>
                <td className="num-cell"><strong>{fmtVnd(row.ConsolidatedBalance ?? row.consolidatedBalance)}</strong></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default BankReconciliationPage;
