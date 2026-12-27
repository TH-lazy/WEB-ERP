import { useCallback, useEffect, useState } from 'react';
import { CreditCard, RefreshCw, Wallet } from 'lucide-react';
import { purchaseService } from '../../../services/purchaseService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';
import { toSafeArray } from '../../../utils/safeStorage';

function SupplierPayablesPage() {
  const { activeOrg, hasPermission } = useTenantAuth();
  const [activeTab, setActiveTab] = useState('debts');
  const [status, setStatus] = useState('');
  const [debts, setDebts] = useState({ items: [], totalCount: 0 });
  const [vendorInvoices, setVendorInvoices] = useState({ items: [], totalCount: 0 });
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [payingRow, setPayingRow] = useState(null);
  const [payAmount, setPayAmount] = useState('');
  const [paymentMethod, setPaymentMethod] = useState('BANK_TRANSFER');
  const [referenceNo, setReferenceNo] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [modalError, setModalError] = useState('');
  const [notice, setNotice] = useState(null);

  const canPay = hasPermission('purchase.ap.pay');

  const loadDebts = useCallback(async () => {
    setLoading(true);
    setLoadError('');
    try {
      const [res, invRes] = await Promise.all([
        purchaseService.getSupplierDebts(status, 1, 50),
        purchaseService.getVendorInvoices('', 1, 50).catch(() => ({ items: [], totalCount: 0 })),
      ]);
      const safeItems = toSafeArray(res?.items).filter((item) => typeof item === 'object');
      setDebts({ items: safeItems, totalCount: Number(res?.totalCount ?? safeItems.length) });
      const safeInv = toSafeArray(invRes?.items).filter((item) => typeof item === 'object');
      setVendorInvoices({ items: safeInv, totalCount: Number(invRes?.totalCount ?? safeInv.length) });
    } catch (err) {
      setLoadError(err?.message || 'Không thể tải danh sách công nợ phải trả NCC.');
    } finally {
      setLoading(false);
    }
  }, [status]);

  useEffect(() => {
    const t = setTimeout(() => { loadDebts(); }, 0);
    return () => clearTimeout(t);
  }, [loadDebts, activeOrg?.organizationId]);

  const totalRemaining = (debts.items || []).reduce((s, d) => s + Number(d?.remainingAmount ?? d?.RemainingAmount ?? 0), 0);
  const totalOriginal = (debts.items || []).reduce((s, d) => s + Number(d?.originalAmount ?? d?.OriginalAmount ?? 0), 0);

  const handleConfirmPay = async (e) => {
    e.preventDefault();
    if (!payingRow || submitting) return;
    const amt = Number(payAmount);
    if (!amt || amt <= 0) {
      setModalError('Số tiền thanh toán phải lớn hơn 0.');
      return;
    }
    setSubmitting(true);
    setModalError('');
    try {
      await purchaseService.paySupplierDebt(
        payingRow.supplierDebtId ?? payingRow.SupplierDebtId,
        amt,
        paymentMethod,
        referenceNo
      );
      setNotice({ type: 'success', text: `Đã thanh toán ${formatVnd(amt)} cho công nợ ${payingRow.poNo ?? payingRow.PoNo}.` });
      setPayingRow(null);
      setPayAmount('');
      setReferenceNo('');
      loadDebts();
    } catch (err) {
      setModalError(err?.message || 'Thanh toán công nợ NCC thất bại.');
    } finally {
      setSubmitting(false);
    }
  };

  const handleApproveVariance = async (inv) => {
    const id = inv.vendorInvoiceId ?? inv.VendorInvoiceId;
    try {
      await purchaseService.approveVendorInvoiceVariance(id, 'Phê duyệt chênh lệch 3-Way Matching bởi quản lý');
      setNotice({ type: 'success', text: `Đã phê duyệt chênh lệch cho hóa đơn ${inv.invoiceNo ?? inv.InvoiceNo} và ghi nhận AP.` });
      loadDebts();
    } catch (err) {
      setNotice({ type: 'error', text: err?.message || 'Không thể phê duyệt chênh lệch hóa đơn NCC.' });
    }
  };

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Công nợ Phải trả Nhà cung cấp (Accounts Payable — TK 331)</h1>
          <p>
            Theo dõi công nợ phát sinh tự động từ phiếu nhập kho GRN / PO và ghi nhận thanh toán cho nhà cung cấp ·{' '}
            <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <select className="table-input" value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">Tất cả trạng thái</option>
            <option value="OPEN">Chưa thanh toán (OPEN)</option>
            <option value="PARTIAL">Trả một phần (PARTIAL)</option>
            <option value="PAID">Đã tất toán (PAID)</option>
          </select>
          <button type="button" className="btn-outline" onClick={loadDebts} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {loadError && (
        <div className="card" style={{ marginBottom: '1rem', padding: '0.75rem 1rem', borderLeft: '4px solid var(--error)', color: 'var(--error)' }}>
          {loadError}
        </div>
      )}

      {notice && (
        <div
          className="card"
          style={{
            marginBottom: '1rem',
            padding: '0.75rem 1rem',
            borderLeft: `4px solid ${notice.type === 'error' ? 'var(--error)' : 'var(--success)'}`,
          }}
        >
          {notice.text}
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng số chứng từ công nợ AP</span><span className="stat-icon"><Wallet size={18} /></span></div>
          <strong className="stat-value tabular">{debts.totalCount}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng phát sinh phải trả</span><span className="stat-icon"><CreditCard size={18} /></span></div>
          <strong className="stat-value tabular">{formatVnd(totalOriginal)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Dư nợ còn phải trả NCC</span><span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><Wallet size={18} /></span></div>
          <strong className="stat-value tabular" style={{ color: totalRemaining > 0 ? 'var(--warning)' : 'var(--success)' }}>{formatVnd(totalRemaining)}</strong>
        </div>
      </div>

      <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '1rem', flexWrap: 'wrap' }}>
        <button type="button" className={activeTab === 'debts' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('debts')}>
          Công nợ Phải trả AP ({debts.totalCount})
        </button>
        <button type="button" className={activeTab === 'invoices' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('invoices')}>
          Hóa đơn NCC &amp; Đối chiếu 3 chiều ({vendorInvoices.totalCount})
        </button>
      </div>

      {activeTab === 'invoices' ? (
        <div className="card table-container">
          <table className="data-table">
            <thead>
              <tr>
                <th>Số hóa đơn NCC</th>
                <th>Ngày hóa đơn</th>
                <th className="num-cell">Tổng tiền</th>
                <th>Kết quả 3-Way Match</th>
                <th>Chi tiết chênh lệch</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {(vendorInvoices.items || []).length === 0 ? (
                <tr>
                  <td colSpan={6} className="text-muted" style={{ textAlign: 'center', padding: '2rem' }}>
                    Chưa có hóa đơn nhà cung cấp đối chiếu 3 chiều.
                  </td>
                </tr>
              ) : (
                vendorInvoices.items.map((inv) => {
                  const id = inv.vendorInvoiceId ?? inv.VendorInvoiceId;
                  const matchStatus = inv.matchStatus ?? inv.MatchStatus;
                  return (
                    <tr key={id}>
                      <td><code>{inv.invoiceNo ?? inv.InvoiceNo}</code></td>
                      <td>{String(inv.invoiceDate ?? inv.InvoiceDate ?? '').slice(0, 10)}</td>
                      <td className="num-cell tabular"><strong>{formatVnd(Number(inv.totalAmount ?? inv.TotalAmount ?? 0))}</strong></td>
                      <td>
                        <span className={`badge ${matchStatus === 'MATCHED' || matchStatus === 'VARIANCE_APPROVED' ? 'badge-success' : 'badge-warning'}`}>
                          {matchStatus}
                        </span>
                      </td>
                      <td className="text-muted">{inv.varianceSummary ?? inv.VarianceSummary ?? 'Khớp 100%'}</td>
                      <td>
                        {matchStatus === 'VARIANCE_HOLD' && canPay ? (
                          <button type="button" className="btn-primary" style={{ padding: '0.25rem 0.6rem', fontSize: '0.8rem' }} onClick={() => handleApproveVariance(inv)}>
                            Duyệt chênh lệch
                          </button>
                        ) : '—'}
                      </td>
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      ) : (
      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>Nhà cung cấp</th>
              <th>Mã PO</th>
              <th className="num-cell">Tổng nợ</th>
              <th className="num-cell">Đã trả</th>
              <th className="num-cell">Còn lại</th>
              <th>Hạn thanh toán</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {(debts.items || []).length === 0 ? (
              <tr>
                <td colSpan={8} className="text-muted" style={{ textAlign: 'center', padding: '2rem' }}>
                  {loading ? 'Đang tải dữ liệu công nợ NCC...' : 'Chưa có khoản công nợ phải trả NCC.'}
                </td>
              </tr>
            ) : (
              debts.items.map((d) => {
                const id = d.supplierDebtId ?? d.SupplierDebtId;
                const rem = Number(d.remainingAmount ?? d.RemainingAmount ?? 0);
                const st = d.status ?? d.Status;
                const due = d.dueDate ?? d.DueDate;
                return (
                  <tr key={id}>
                    <td>
                      <strong>{d.supplierName ?? d.SupplierName}</strong>
                      <small className="text-muted" style={{ display: 'block' }}><code>{d.supplierCode ?? d.SupplierCode}</code></small>
                    </td>
                    <td><code>{d.poNo ?? d.PoNo}</code></td>
                    <td className="num-cell tabular">{formatVnd(Number(d.originalAmount ?? d.OriginalAmount ?? 0))}</td>
                    <td className="num-cell tabular">{formatVnd(Number(d.paidAmount ?? d.PaidAmount ?? 0))}</td>
                    <td className="num-cell tabular"><strong style={{ color: rem > 0 ? 'var(--error)' : 'var(--success)' }}>{formatVnd(rem)}</strong></td>
                    <td className="text-muted">{due ? new Date(due).toLocaleDateString('vi-VN') : '—'}</td>
                    <td>
                      <span className={`badge ${st === 'PAID' ? 'badge-success' : st === 'PARTIAL' ? 'badge-warning' : 'badge-danger'}`}>
                        {st}
                      </span>
                    </td>
                    <td>
                      {canPay && rem > 0 ? (
                        <button
                          type="button"
                          className="btn-primary btn-sm"
                          onClick={() => {
                            setPayingRow(d);
                            setPayAmount(String(rem));
                            setModalError('');
                          }}
                        >
                          Thanh toán
                        </button>
                      ) : (
                        <span className="text-muted">—</span>
                      )}
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
      )}

      {payingRow && (
        <div className="overlay-backdrop modal-center" onClick={() => setPayingRow(null)}>
          <form className="modal-panel card" style={{ maxWidth: 440, padding: '1.25rem' }} onClick={(e) => e.stopPropagation()} onSubmit={handleConfirmPay}>
            <h3 style={{ marginBottom: '0.5rem' }}>Thanh toán Công nợ NCC</h3>
            <p className="text-muted" style={{ fontSize: '0.84rem', marginBottom: '1rem' }}>
              NCC: <strong>{payingRow.supplierName ?? payingRow.SupplierName}</strong> · PO: <code>{payingRow.poNo ?? payingRow.PoNo}</code>
            </p>
            {modalError && (
              <div className="alert alert-danger" style={{ marginBottom: '0.75rem', padding: '0.6rem 0.75rem', fontSize: '0.84rem' }}>
                {modalError}
              </div>
            )}
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
              <label>
                <span style={{ display: 'block', fontSize: '0.82rem', marginBottom: 4 }}>Số tiền thanh toán (₫)</span>
                <input type="number" className="table-input" style={{ width: '100%' }} value={payAmount} onChange={(e) => setPayAmount(e.target.value)} required />
              </label>
              <label>
                <span style={{ display: 'block', fontSize: '0.82rem', marginBottom: 4 }}>Phương thức</span>
                <select className="table-input" style={{ width: '100%' }} value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)}>
                  <option value="BANK_TRANSFER">Chuyển khoản ngân hàng (112)</option>
                  <option value="CASH">Tiền mặt tại quỹ (111)</option>
                </select>
              </label>
              <label>
                <span style={{ display: 'block', fontSize: '0.82rem', marginBottom: 4 }}>Mã chứng từ / UNC tham chiếu</span>
                <input type="text" className="table-input" style={{ width: '100%' }} value={referenceNo} onChange={(e) => setReferenceNo(e.target.value)} placeholder="VD: UNC-20261205-01" />
              </label>
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem', marginTop: '0.5rem' }}>
                <button type="button" className="btn-outline" disabled={submitting} onClick={() => { setPayingRow(null); setModalError(''); }}>Hủy</button>
                <button type="submit" className="btn-primary" disabled={submitting}>{submitting ? 'Đang xử lý...' : 'Xác nhận chi trả'}</button>
              </div>
            </div>
          </form>
        </div>
      )}
    </div>
  );
}

export default SupplierPayablesPage;
