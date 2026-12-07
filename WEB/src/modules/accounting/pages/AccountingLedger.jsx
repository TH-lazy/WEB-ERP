import { useCallback, useEffect, useMemo, useState } from 'react';
import { BookOpen, Calculator, CheckCircle2, Plus, RefreshCw, Scale, Trash2, TrendingUp } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { accountingService } from '../../../services/accountingService';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function AccountingLedger() {
  const { activeOrg, adminUser } = useTenantAuth();
  const [activeTab, setActiveTab] = useState('journals'); // journals | trial | pnl
  const [days, setDays] = useState(90);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [accounts, setAccounts] = useState([]);
  const [journals, setJournals] = useState([]);
  const [trialBalance, setTrialBalance] = useState([]);
  const [pnl, setPnl] = useState(null);

  const [showModal, setShowModal] = useState(false);
  const [description, setDescription] = useState('');
  const [referenceNo, setReferenceNo] = useState('');
  const [lines, setLines] = useState([
    { accountCode: '641', debitAmount: 1000000, creditAmount: 0, lineNote: 'Chi phí bán hàng' },
    { accountCode: '111', debitAmount: 0, creditAmount: 1000000, lineNote: 'Chi tiền mặt tại quỹ' },
  ]);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const orgId = activeOrg?.organizationId;
      const [accRes, jRes, tbRes, pnlRes] = await Promise.all([
        accountingService.getAccounts(),
        accountingService.getJournals({ organizationId: orgId, page: 1, pageSize: 30 }),
        accountingService.getTrialBalance({ organizationId: orgId, days }),
        accountingService.getIncomeStatement({ organizationId: orgId, days }),
      ]);
      setAccounts(toSafeArray(accRes?.data ?? accRes));
      const jData = jRes?.data || jRes || {};
      setJournals(toSafeArray(jData?.items));
      setTrialBalance(toSafeArray(tbRes?.data ?? tbRes));
      setPnl(pnlRes?.data || pnlRes || null);
    } catch (err) {
      setError(err?.message || 'Không tải được dữ liệu Sổ cái Kế toán (AccountingService :5108).');
    } finally {
      setLoading(false);
    }
  }, [activeOrg?.organizationId, days]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const totals = useMemo(() => {
    const sumDebit = lines.reduce((s, l) => s + Number(l.debitAmount || 0), 0);
    const sumCredit = lines.reduce((s, l) => s + Number(l.creditAmount || 0), 0);
    return { sumDebit, sumCredit, balanced: sumDebit > 0 && sumDebit === sumCredit };
  }, [lines]);

  const handlePostJournal = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await accountingService.postJournal({
        organizationId: activeOrg?.organizationId,
        sourceType: 'MANUAL',
        referenceNo: referenceNo.trim() || null,
        description: description.trim(),
        createdBy: adminUser?.username || 'ketoan',
        lines: lines.map((l) => ({
          accountCode: l.accountCode,
          debitAmount: Number(l.debitAmount || 0),
          creditAmount: Number(l.creditAmount || 0),
          lineNote: l.lineNote || '',
        })),
      });
      setShowModal(false);
      setDescription('');
      setReferenceNo('');
      setNotice('Đã ghi sổ cái bút toán kép (Nợ = Có) thành công.');
      loadData();
    } catch (err) {
      setError(err?.message || 'Lỗi ghi sổ bút toán kép.');
    }
  };

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <BookOpen size={22} /> Sổ cái Kế toán Tổng hợp (General Ledger — TT200)
          </h1>
          <p className="text-muted">
            Bút toán kép bất biến (Tổng Nợ = Tổng Có), tự động hạch toán từ sự kiện đơn hàng, Cân đối phát sinh & Báo cáo P&amp;L.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
          <select className="form-control" value={days} onChange={(e) => setDays(Number(e.target.value))} style={{ width: 'auto' }}>
            <option value={30}>30 ngày gần nhất</option>
            <option value={90}>90 ngày gần nhất</option>
            <option value={365}>365 ngày</option>
          </select>
          <button type="button" className="btn-outline" onClick={loadData} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
          <button type="button" className="btn-primary" onClick={() => setShowModal(true)}>
            <Plus size={15} /> Ghi bút toán kép
          </button>
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      {/* KPI Strip từ P&L */}
      {pnl && (
        <div className="stats-grid" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(210px, 1fr))', gap: '1rem', marginBottom: '1.25rem' }}>
          <div className="card" style={{ padding: '1rem' }}>
            <div className="text-muted" style={{ fontSize: '0.82rem' }}>Doanh thu thuần (TK 511 - 521)</div>
            <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.25rem' }}>{fmtVnd(pnl.NetRevenue ?? pnl.netRevenue)}</div>
          </div>
          <div className="card" style={{ padding: '1rem' }}>
            <div className="text-muted" style={{ fontSize: '0.82rem' }}>Giá vốn hàng bán (TK 632)</div>
            <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.25rem', color: 'var(--warning, #d97706)' }}>{fmtVnd(pnl.CostOfGoodsSold ?? pnl.costOfGoodsSold)}</div>
          </div>
          <div className="card" style={{ padding: '1rem' }}>
            <div className="text-muted" style={{ fontSize: '0.82rem' }}>Lợi nhuận gộp ({pnl.GrossMarginPercent ?? pnl.grossMarginPercent ?? 0}%)</div>
            <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.25rem', color: 'var(--primary, #0d7377)' }}>{fmtVnd(pnl.GrossProfit ?? pnl.grossProfit)}</div>
          </div>
          <div className="card" style={{ padding: '1rem' }}>
            <div className="text-muted" style={{ fontSize: '0.82rem' }}>Lợi nhuận thuần P&amp;L ({pnl.NetMarginPercent ?? pnl.netMarginPercent ?? 0}%)</div>
            <div style={{ fontSize: '1.35rem', fontWeight: 700, marginTop: '0.25rem', color: Number(pnl.NetProfit ?? pnl.netProfit ?? 0) >= 0 ? 'var(--success, #16a34a)' : 'var(--danger, #dc2626)' }}>
              {fmtVnd(pnl.NetProfit ?? pnl.netProfit)}
            </div>
          </div>
        </div>
      )}

      {/* Tabs */}
      <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '1rem', flexWrap: 'wrap' }}>
        <button type="button" className={activeTab === 'journals' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('journals')}>
          <BookOpen size={15} /> Sổ Nhật ký chung ({journals.length})
        </button>
        <button type="button" className={activeTab === 'trial' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('trial')}>
          <Scale size={15} /> Bảng Cân đối Phát sinh ({trialBalance.length} TK)
        </button>
        <button type="button" className={activeTab === 'pnl' ? 'btn-primary' : 'btn-outline'} onClick={() => setActiveTab('pnl')}>
          <TrendingUp size={15} /> Báo cáo Kết quả Kinh doanh (P&amp;L)
        </button>
      </div>

      {activeTab === 'journals' && (
        <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
          {journals.length === 0 ? (
            <p className="text-muted">Chưa có bút toán nào cho cửa hàng hiện tại.</p>
          ) : (
            journals.map((je) => (
              <div key={je.journalEntryId} style={{ border: '1px solid var(--border-color, #e2e8f0)', borderRadius: 10, padding: '0.85rem', marginBottom: '0.85rem' }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.5rem', marginBottom: '0.5rem' }}>
                  <div>
                    <strong>{je.entryNo}</strong>{' '}
                    <span className="badge badge-primary">{je.sourceType}</span>{' '}
                    {je.referenceNo && <span className="badge badge-secondary">Ref: {je.referenceNo}</span>}
                    <div style={{ marginTop: '0.2rem', fontSize: '0.9rem' }}>{je.description}</div>
                  </div>
                  <div style={{ textAlign: 'right', fontSize: '0.85rem' }}>
                    <div>Ngày: <strong>{String(je.entryDate || '').slice(0, 10)}</strong> · Người lập: {je.createdBy}</div>
                    <div style={{ color: 'var(--success, #16a34a)', fontWeight: 600 }}>
                      <CheckCircle2 size={13} style={{ verticalAlign: 'middle' }} /> Cân đối Nợ/Có: {fmtVnd(je.totalDebit)}
                    </div>
                  </div>
                </div>
                <table className="data-table" style={{ width: '100%' }}>
                  <thead>
                    <tr>
                      <th style={{ width: 90 }}>Mã TK</th>
                      <th>Tên Tài khoản</th>
                      <th>Diễn giải dòng</th>
                      <th style={{ textAlign: 'right', width: 150 }}>Phát sinh Nợ</th>
                      <th style={{ textAlign: 'right', width: 150 }}>Phát sinh Có</th>
                    </tr>
                  </thead>
                  <tbody>
                    {toSafeArray(je?.lines).map((ln) => (
                      <tr key={ln.JournalLineId || ln.journalLineId}>
                        <td><code>{ln.AccountCode ?? ln.accountCode}</code></td>
                        <td>{ln.AccountName ?? ln.accountName}</td>
                        <td>{ln.LineNote ?? ln.lineNote}</td>
                        <td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>{Number(ln.DebitAmount ?? ln.debitAmount) > 0 ? fmtVnd(ln.DebitAmount ?? ln.debitAmount) : '—'}</td>
                        <td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>{Number(ln.CreditAmount ?? ln.creditAmount) > 0 ? fmtVnd(ln.CreditAmount ?? ln.creditAmount) : '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            ))
          )}
        </div>
      )}

      {activeTab === 'trial' && (
        <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
          <table className="data-table" style={{ width: '100%' }}>
            <thead>
              <tr>
                <th>Mã TK</th>
                <th>Tên Tài khoản (TT200)</th>
                <th>Nhóm</th>
                <th>Bên chuẩn</th>
                <th style={{ textAlign: 'right' }}>Tổng Phát sinh Nợ</th>
                <th style={{ textAlign: 'right' }}>Tổng Phát sinh Có</th>
                <th style={{ textAlign: 'right' }}>Số dư cuối kỳ</th>
              </tr>
            </thead>
            <tbody>
              {trialBalance.map((row) => (
                <tr key={row.AccountCode ?? row.accountCode}>
                  <td><strong><code>{row.AccountCode ?? row.accountCode}</code></strong></td>
                  <td>{row.AccountName ?? row.accountName}</td>
                  <td><span className="badge badge-secondary">{row.AccountType ?? row.accountType}</span></td>
                  <td>{row.NormalSide ?? row.normalSide}</td>
                  <td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>{fmtVnd(row.TotalDebit ?? row.totalDebit)}</td>
                  <td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>{fmtVnd(row.TotalCredit ?? row.totalCredit)}</td>
                  <td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)', fontWeight: 700 }}>{fmtVnd(row.EndingBalance ?? row.endingBalance)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {activeTab === 'pnl' && pnl && (
        <div className="card" style={{ padding: '1.25rem', maxWidth: 760 }}>
          <h3 style={{ display: 'flex', alignItems: 'center', gap: '0.45rem', marginBottom: '0.85rem' }}>
            <Calculator size={18} /> Báo cáo Kết quả Hoạt động Kinh doanh (P&amp;L — {days} ngày)
          </h3>
          <table className="data-table" style={{ width: '100%' }}>
            <tbody>
              <tr><td>1. Doanh thu bán hàng &amp; cung cấp dịch vụ (TK 511)</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>{fmtVnd(pnl.GrossRevenue ?? pnl.grossRevenue)}</td></tr>
              <tr><td>2. Các khoản giảm trừ doanh thu / Hàng bán bị trả lại (TK 521)</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)', color: '#dc2626' }}>- {fmtVnd(pnl.SalesReturnsDeductions ?? pnl.salesReturnsDeductions)}</td></tr>
              <tr style={{ fontWeight: 700 }}><td>3. Doanh thu thuần về bán hàng (1 - 2)</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>{fmtVnd(pnl.NetRevenue ?? pnl.netRevenue)}</td></tr>
              <tr><td>4. Giá vốn hàng bán thực tế — Exact COGS (TK 632)</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)', color: '#d97706' }}>- {fmtVnd(pnl.CostOfGoodsSold ?? pnl.costOfGoodsSold)}</td></tr>
              <tr style={{ fontWeight: 700 }}><td>5. Lợi nhuận gộp (3 - 4) — Biên {pnl.GrossMarginPercent ?? pnl.grossMarginPercent ?? 0}%</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)', color: '#0d7377' }}>{fmtVnd(pnl.GrossProfit ?? pnl.grossProfit)}</td></tr>
              <tr><td>6. Chi phí bán hàng (TK 641)</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>- {fmtVnd(pnl.SellingExpenses ?? pnl.sellingExpenses)}</td></tr>
              <tr><td>7. Chi phí quản lý doanh nghiệp (TK 642)</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)' }}>- {fmtVnd(pnl.AdminExpenses ?? pnl.adminExpenses)}</td></tr>
              <tr style={{ fontWeight: 800, fontSize: '1.05rem' }}><td>8. Lợi nhuận thuần trước thuế (5 - 6 - 7)</td><td style={{ textAlign: 'right', fontFamily: 'var(--font-mono)', color: '#16a34a' }}>{fmtVnd(pnl.NetProfit ?? pnl.netProfit)}</td></tr>
            </tbody>
          </table>
        </div>
      )}

      {showModal && (
        <div className="overlay-backdrop modal-center" onClick={() => setShowModal(false)}>
          <div className="card" style={{ width: 'min(760px, 95vw)', maxHeight: '90vh', overflowY: 'auto', padding: '1.25rem' }} onClick={(e) => e.stopPropagation()}>
            <h3 style={{ marginBottom: '0.75rem' }}>Ghi sổ Bút toán Kép (Double-Entry Journal)</h3>
            <form onSubmit={handlePostJournal}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 2fr', gap: '0.75rem', marginBottom: '0.75rem' }}>
                <div>
                  <label className="form-label">Số chứng từ gốc</label>
                  <input className="form-control" value={referenceNo} onChange={(e) => setReferenceNo(e.target.value)} placeholder="VD: PC-2026-009" />
                </div>
                <div>
                  <label className="form-label">Diễn giải chung *</label>
                  <input className="form-control" required value={description} onChange={(e) => setDescription(e.target.value)} placeholder="VD: Thanh toán tiền điện cửa hàng tháng 11" />
                </div>
              </div>

              <div style={{ marginBottom: '0.75rem' }}>
                {lines.map((ln, idx) => (
                  <div key={idx} style={{ display: 'grid', gridTemplateColumns: '170px 1fr 130px 130px 36px', gap: '0.5rem', marginBottom: '0.45rem', alignItems: 'center' }}>
                    <select
                      className="form-control"
                      value={ln.accountCode}
                      onChange={(e) => setLines((prev) => prev.map((it, i) => (i === idx ? { ...it, accountCode: e.target.value } : it)))}
                    >
                      {accounts.map((a) => (
                        <option key={a.AccountCode ?? a.accountCode} value={a.AccountCode ?? a.accountCode}>
                          {a.AccountCode ?? a.accountCode} - {a.AccountName ?? a.accountName}
                        </option>
                      ))}
                    </select>
                    <input
                      className="form-control"
                      placeholder="Ghi chú dòng"
                      value={ln.lineNote}
                      onChange={(e) => setLines((prev) => prev.map((it, i) => (i === idx ? { ...it, lineNote: e.target.value } : it)))}
                    />
                    <input
                      className="form-control"
                      type="number"
                      min="0"
                      placeholder="Nợ (Debit)"
                      value={ln.debitAmount}
                      onChange={(e) => setLines((prev) => prev.map((it, i) => (i === idx ? { ...it, debitAmount: Number(e.target.value) } : it)))}
                    />
                    <input
                      className="form-control"
                      type="number"
                      min="0"
                      placeholder="Có (Credit)"
                      value={ln.creditAmount}
                      onChange={(e) => setLines((prev) => prev.map((it, i) => (i === idx ? { ...it, creditAmount: Number(e.target.value) } : it)))}
                    />
                    <button
                      type="button"
                      className="btn-outline btn-sm"
                      disabled={lines.length <= 2}
                      onClick={() => setLines((prev) => prev.filter((_, i) => i !== idx))}
                    >
                      <Trash2 size={14} />
                    </button>
                  </div>
                ))}
                <button
                  type="button"
                  className="btn-outline btn-sm"
                  onClick={() => setLines((prev) => [...prev, { accountCode: '111', debitAmount: 0, creditAmount: 0, lineNote: '' }])}
                >
                  <Plus size={14} /> Thêm dòng định khoản
                </button>
              </div>

              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', padding: '0.65rem', borderRadius: 8, background: totals.balanced ? 'rgba(22,163,74,0.1)' : 'rgba(220,38,38,0.1)', marginBottom: '1rem' }}>
                <span>Tổng Nợ: <strong>{fmtVnd(totals.sumDebit)}</strong> · Tổng Có: <strong>{fmtVnd(totals.sumCredit)}</strong></span>
                <strong style={{ color: totals.balanced ? '#16a34a' : '#dc2626' }}>
                  {totals.balanced ? 'Cân đối hợp lệ' : 'Chưa cân đối Nợ = Có'}
                </strong>
              </div>

              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.5rem' }}>
                <button type="button" className="btn-outline" onClick={() => setShowModal(false)}>Hủy</button>
                <button type="submit" className="btn-primary" disabled={!totals.balanced}>Ghi sổ cái (POSTED)</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export default AccountingLedger;
