import { useCallback, useEffect, useState } from 'react';
import { AlertCircle, Banknote, CheckCircle, RefreshCw, Search, Truck } from 'lucide-react';
import { crmService } from '../../../services/crmService';
import { purchaseService } from '../../../services/purchaseService';
import Pagination from '../../../components/Pagination';
import { formatVnd } from '../../../data/multiIndustrySeed';

function DebtManagement() {
  const [tab, setTab] = useState('AR'); // AR = Phải thu KH | AP = Phải trả NCC
  const [debts, setDebts] = useState([]);
  const [apDebts, setApDebts] = useState({ items: [], totalCount: 0 });
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(10);
  const [feedback, setFeedback] = useState(null);
  const [busyId, setBusyId] = useState(null);

  const loadDebts = useCallback(async () => {
    try {
      const [arList, apPaged] = await Promise.all([
        crmService.getDebts(statusFilter).catch(() => []),
        purchaseService.getSupplierDebts(statusFilter, page, pageSize).catch(() => ({ items: [], totalCount: 0 })),
      ]);
      setDebts(Array.isArray(arList) ? arList : []);
      setApDebts({ items: apPaged?.items || [], totalCount: Number(apPaged?.totalCount || 0) });
    } catch {
      setDebts([]);
      setApDebts({ items: [], totalCount: 0 });
    }
  }, [statusFilter, page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => { loadDebts(); }, 0);
    return () => clearTimeout(t);
  }, [loadDebts]);

  const handlePayArDebt = async (debt) => {
    const debtId = debt.debtId || debt.DebtId;
    const orig = Number(debt.originalAmount ?? debt.OriginalAmount ?? 0);
    const paid = Number(debt.paidAmount ?? debt.PaidAmount ?? 0);
    const remaining = Math.max(0, orig - paid);
    if (remaining <= 0) return;

    setBusyId(debtId);
    setFeedback(null);
    try {
      await crmService.payDebt(debtId, remaining);
      setFeedback({ type: 'success', text: `Đã thu hồi công nợ phải thu ${formatVnd(remaining)} cho ${debt.customerName || debt.CustomerName || 'khách hàng'}.` });
      loadDebts();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể thu hồi công nợ.' });
    } finally {
      setBusyId(null);
    }
  };

  const handlePayApDebt = async (debt) => {
    const debtId = debt.supplierDebtId || debt.SupplierDebtId;
    const rem = Number(debt.remainingAmount ?? debt.RemainingAmount ?? 0);
    if (rem <= 0) return;

    setBusyId(debtId);
    setFeedback(null);
    try {
      await purchaseService.paySupplierDebt(debtId, rem, 'BANK_TRANSFER', `UNC-${Date.now().toString().slice(-6)}`);
      setFeedback({ type: 'success', text: `Đã thanh toán công nợ phải trả NCC ${formatVnd(rem)} cho ${debt.supplierName || debt.SupplierName}.` });
      loadDebts();
    } catch (err) {
      setFeedback({ type: 'error', text: err.message || 'Không thể thanh toán công nợ NCC.' });
    } finally {
      setBusyId(null);
    }
  };

  const filteredAr = debts.filter((d) => {
    const kw = search.trim().toLowerCase();
    if (!kw) return true;
    return `${d.customerName || d.CustomerName || ''} ${d.refOrderNo || d.RefOrderNo || ''}`.toLowerCase().includes(kw);
  });

  const filteredAp = apDebts.items.filter((d) => {
    const kw = search.trim().toLowerCase();
    if (!kw) return true;
    return `${d.supplierName || d.SupplierName || ''} ${d.poNo || d.PoNo || ''}`.toLowerCase().includes(kw);
  });

  const totalArRemaining = filteredAr.reduce((sum, d) => {
    const orig = Number(d.originalAmount ?? d.OriginalAmount ?? 0);
    const paid = Number(d.paidAmount ?? d.PaidAmount ?? 0);
    return sum + Math.max(0, orig - paid);
  }, 0);

  const totalApRemaining = filteredAp.reduce((sum, d) => sum + Number(d.remainingAmount ?? d.RemainingAmount ?? 0), 0);

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Quản lý Công nợ Phải thu (AR) & Phải trả NCC (AP)</h1>
          <p>Kết nối đồng bộ <code>crm.CustomerDebts</code> (AR tự sinh từ đơn trả chậm) và <code>pur.SupplierDebts</code> (AP tự sinh khi nhập kho PO).</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" onClick={loadDebts}><RefreshCw size={15} /> Làm mới</button>
        </div>
      </div>

      {feedback && (
        <div className={`alert-banner ${feedback.type}`}>
          {feedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{feedback.text}</span>
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">Dư nợ Phải thu Khách hàng (AR)</span>
            <span className="stat-icon"><Banknote size={18} /></span>
          </div>
          <strong className="stat-value">{formatVnd(totalArRemaining)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header">
            <span className="stat-title">Dư nợ Phải trả Nhà cung cấp (AP)</span>
            <span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><Truck size={18} /></span>
          </div>
          <strong className="stat-value">{formatVnd(totalApRemaining)}</strong>
        </div>
      </div>

      <div className="tabs-bar" style={{ marginBottom: '1rem' }}>
        <button type="button" className={`tab-btn ${tab === 'AR' ? 'active' : ''}`} onClick={() => { setTab('AR'); setPage(1); }}>
          <Banknote size={15} /> Công nợ Phải thu KH ({filteredAr.length})
        </button>
        <button type="button" className={`tab-btn ${tab === 'AP' ? 'active' : ''}`} onClick={() => { setTab('AP'); setPage(1); }}>
          <Truck size={15} /> Công nợ Phải trả NCC ({apDebts.totalCount})
        </button>
      </div>

      <div className="card table-container">
        <div className="table-header">
          <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap', alignItems: 'center' }}>
            <div className="search-box" style={{ minWidth: 260 }}>
              <Search size={15} />
              <input value={search} onChange={(e) => { setSearch(e.target.value); setPage(1); }} placeholder={tab === 'AR' ? 'Tìm khách hàng, mã đơn...' : 'Tìm nhà cung cấp, số PO...'} />
            </div>
            <select className="table-input" value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }}>
              <option value="">Tất cả trạng thái</option>
              <option value="OPEN">Chưa thanh toán (OPEN)</option>
              <option value="PARTIAL">Một phần (PARTIAL)</option>
              <option value="PAID">Đã tất toán (PAID)</option>
            </select>
          </div>
        </div>

        {tab === 'AR' ? (
          <>
            <table className="data-table">
              <thead>
                <tr>
                  <th>Khách hàng</th>
                  <th>Đơn tham chiếu</th>
                  <th>Hạn thanh toán</th>
                  <th className="num-cell">Nợ gốc</th>
                  <th className="num-cell">Đã thu</th>
                  <th className="num-cell">Còn phải thu</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {filteredAr.length === 0 ? (
                  <tr><td colSpan={8} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Không có khoản công nợ phải thu nào.</td></tr>
                ) : (
                  filteredAr.slice((page - 1) * pageSize, page * pageSize).map((d) => {
                    const debtId = d.debtId || d.DebtId;
                    const orig = Number(d.originalAmount ?? d.OriginalAmount ?? 0);
                    const paid = Number(d.paidAmount ?? d.PaidAmount ?? 0);
                    const rem = Math.max(0, orig - paid);
                    const st = d.status || d.Status;
                    return (
                      <tr key={debtId}>
                        <td><strong>{d.customerName || d.CustomerName || d.fullName || d.FullName || '-'}</strong></td>
                        <td><code>{d.refOrderNo || d.RefOrderNo || '-'}</code></td>
                        <td className="text-muted">{String(d.dueDate || d.DueDate || '').slice(0, 10) || '-'}</td>
                        <td className="num-cell tabular">{formatVnd(orig)}</td>
                        <td className="num-cell tabular">{formatVnd(paid)}</td>
                        <td className="num-cell tabular" style={{ fontWeight: 700, color: rem > 0 ? 'var(--danger)' : 'var(--success)' }}>{formatVnd(rem)}</td>
                        <td><span className={`badge ${st === 'PAID' ? 'badge-success' : st === 'PARTIAL' ? 'badge-info' : 'badge-warning'}`}>{st}</span></td>
                        <td>
                          {rem > 0 ? (
                            <button type="button" className="btn-primary btn-sm" disabled={busyId === debtId} onClick={() => handlePayArDebt(d)}>
                              Thu đủ {formatVnd(rem)}
                            </button>
                          ) : (
                            <span className="text-muted">Hoàn tất</span>
                          )}
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
            <Pagination page={page} pageSize={pageSize} totalCount={filteredAr.length} onPageChange={setPage} onPageSizeChange={(n) => { setPageSize(n); setPage(1); }} itemLabel="khoản nợ AR" />
          </>
        ) : (
          <>
            <table className="data-table">
              <thead>
                <tr>
                  <th>Nhà cung cấp</th>
                  <th>Số PO</th>
                  <th>Hạn thanh toán</th>
                  <th className="num-cell">Nợ gốc</th>
                  <th className="num-cell">Đã trả</th>
                  <th className="num-cell">Còn phải trả</th>
                  <th>Trạng thái</th>
                  <th>Thao tác</th>
                </tr>
              </thead>
              <tbody>
                {filteredAp.length === 0 ? (
                  <tr><td colSpan={8} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Không có khoản công nợ phải trả NCC nào.</td></tr>
                ) : (
                  filteredAp.map((d) => {
                    const debtId = d.supplierDebtId || d.SupplierDebtId;
                    const orig = Number(d.originalAmount ?? d.OriginalAmount ?? 0);
                    const paid = Number(d.paidAmount ?? d.PaidAmount ?? 0);
                    const rem = Number(d.remainingAmount ?? d.RemainingAmount ?? Math.max(0, orig - paid));
                    const st = d.status || d.Status;
                    return (
                      <tr key={debtId}>
                        <td><strong>{d.supplierName || d.SupplierName}</strong> <code>({d.supplierCode || d.SupplierCode})</code></td>
                        <td><code>{d.poNo || d.PoNo}</code></td>
                        <td className="text-muted">{String(d.dueDate || d.DueDate || '').slice(0, 10) || '-'}</td>
                        <td className="num-cell tabular">{formatVnd(orig)}</td>
                        <td className="num-cell tabular">{formatVnd(paid)}</td>
                        <td className="num-cell tabular" style={{ fontWeight: 700, color: rem > 0 ? 'var(--warning)' : 'var(--success)' }}>{formatVnd(rem)}</td>
                        <td><span className={`badge ${st === 'PAID' ? 'badge-success' : st === 'PARTIAL' ? 'badge-info' : 'badge-warning'}`}>{st}</span></td>
                        <td>
                          {rem > 0 ? (
                            <button type="button" className="btn-primary btn-sm" disabled={busyId === debtId} onClick={() => handlePayApDebt(d)}>
                              Chi trả {formatVnd(rem)}
                            </button>
                          ) : (
                            <span className="text-muted">Đã tất toán</span>
                          )}
                        </td>
                      </tr>
                    );
                  })
                )}
              </tbody>
            </table>
            <Pagination page={page} pageSize={pageSize} totalCount={apDebts.totalCount} onPageChange={setPage} onPageSizeChange={(n) => { setPageSize(n); setPage(1); }} itemLabel="khoản nợ AP" />
          </>
        )}
      </div>
    </div>
  );
}

export default DebtManagement;
