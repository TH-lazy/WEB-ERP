import { useCallback, useEffect, useState } from 'react';
import { Landmark, Plus, RefreshCw, Scale, Upload } from 'lucide-react';
import { apiRequest } from '../../../services/apiClient';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function BankReconciliationPage() {
  const [statements, setStatements] = useState([]);
  const [consolidatedBs, setConsolidatedBs] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [importForm, setImportForm] = useState({
    bankName: 'Vietcombank',
    bankAccountNo: '0011001932418',
    statementDate: new Date().toISOString().slice(0, 10),
    fileName: 'sao-ke-tk112.csv',
  });
  const [lines, setLines] = useState([
    { transactionDate: new Date().toISOString().slice(0, 10), amount: '', referenceText: '' },
  ]);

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

  const addLine = () => {
    setLines((prev) => [...prev, { transactionDate: importForm.statementDate, amount: '', referenceText: '' }]);
  };

  const updateLine = (idx, field, value) => {
    setLines((prev) => prev.map((row, i) => (i === idx ? { ...row, [field]: value } : row)));
  };

  const handleImportAndAutoMatch = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    const validLines = lines
      .filter((l) => Number(l.amount) !== 0 && l.referenceText.trim().length > 0)
      .map((l) => ({
        transactionDate: l.transactionDate,
        amount: Number(l.amount),
        referenceText: l.referenceText.trim(),
      }));
    if (validLines.length === 0) {
      setError('Vui lòng nhập ít nhất 1 dòng giao dịch sao kê hợp lệ (số tiền != 0 và nội dung tham chiếu).');
      return;
    }

    try {
      const res = await apiRequest('/api/accounting/bank-reconciliation/import-match', {
        method: 'POST',
        body: {
          bankName: importForm.bankName.trim(),
          bankAccountNo: importForm.bankAccountNo.trim(),
          statementDate: importForm.statementDate,
          fileName: importForm.fileName.trim() || null,
          lines: validLines,
        },
      });
      const matched = res?.data?.matchedCount ?? 0;
      const suspense = res?.data?.suspenseCount ?? 0;
      setNotice(`Đã nhập sao kê & chạy AutoMatch phía server: ${matched} dòng khớp TK 112, ${suspense} dòng chờ đối soát (Suspense).`);
      setLines([{ transactionDate: importForm.statementDate, amount: '', referenceText: '' }]);
      loadData();
    } catch (err) {
      setError(err?.message || 'Không thể nhập sao kê và đối soát tự động.');
    }
  };

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Landmark size={22} /> Đối soát Sổ phụ Ngân hàng (TK 112) &amp; Hợp nhất Tập đoàn
          </h1>
          <p className="text-muted">Nhập sao kê ngân hàng, đối chiếu tự động server-side (±3 ngày + mã tham chiếu) với bút toán TK 112 và xem Bảng Cân đối Hợp nhất.</p>
        </div>
        <button type="button" className="btn-outline" onClick={loadData} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      <form className="card" onSubmit={handleImportAndAutoMatch} style={{ padding: '1rem', marginBottom: '1rem' }}>
        <h3 style={{ marginTop: 0, display: 'flex', alignItems: 'center', gap: '0.4rem' }}>
          <Upload size={16} /> Nhập Sao kê &amp; Chạy Đối soát Tự động (Server AutoMatch TK 112)
        </h3>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: '0.6rem', marginBottom: '0.75rem' }}>
          <div className="input-field"><label>Ngân hàng *</label><input required value={importForm.bankName} onChange={(e) => setImportForm({ ...importForm, bankName: e.target.value })} /></div>
          <div className="input-field"><label>Số tài khoản *</label><input required value={importForm.bankAccountNo} onChange={(e) => setImportForm({ ...importForm, bankAccountNo: e.target.value })} /></div>
          <div className="input-field"><label>Ngày sao kê *</label><input type="date" required value={importForm.statementDate} onChange={(e) => setImportForm({ ...importForm, statementDate: e.target.value })} /></div>
          <div className="input-field"><label>Tên tệp</label><input value={importForm.fileName} onChange={(e) => setImportForm({ ...importForm, fileName: e.target.value })} /></div>
        </div>

        {lines.map((line, idx) => (
          <div key={idx} style={{ display: 'grid', gridTemplateColumns: '150px 180px 1fr', gap: '0.5rem', marginBottom: '0.45rem' }}>
            <input className="form-control" type="date" value={line.transactionDate} onChange={(e) => updateLine(idx, 'transactionDate', e.target.value)} />
            <input className="form-control" type="number" placeholder="Số tiền (+/- VNĐ)" value={line.amount} onChange={(e) => updateLine(idx, 'amount', e.target.value)} />
            <input className="form-control" placeholder="Nội dung chuyển khoản / Mã đơn hàng / Số chứng từ..." value={line.referenceText} onChange={(e) => updateLine(idx, 'referenceText', e.target.value)} />
          </div>
        ))}

        <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.6rem' }}>
          <button type="button" className="btn-outline btn-sm" onClick={addLine}><Plus size={14} /> Thêm dòng sao kê</button>
          <button type="submit" className="btn-primary btn-sm"><Upload size={14} /> Nhập &amp; Đối soát tự động</button>
        </div>
      </form>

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
