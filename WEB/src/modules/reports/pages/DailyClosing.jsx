import { useCallback, useEffect, useState } from 'react';
import { Banknote, Calendar, CheckCircle, Lock, Plus, Printer, RefreshCw, RotateCcw, Unlock } from 'lucide-react';
import { orderService } from '../../../services/orderService';
import { v17Service } from '../../../services/v17Service';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

function DailyClosing() {
  const { activeOrg } = useTenantAuth();
  const [date, setDate] = useState(new Date().toISOString().slice(0, 10));
  const [report, setReport] = useState({ byMethod: [], refunds: { refundCount: 0, totalRefunded: 0 } });
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState('');
  const [closedMsg, setClosedMsg] = useState('');

  // V17.0: Vòng đời Ca làm việc & Két tiền POS (Mở ca / Thu-Chi két / Đếm tiền mù / Chốt lệch)
  const [currentShift, setCurrentShift] = useState(null);
  const [shiftMovements, setShiftMovements] = useState([]);
  const [shiftHistory, setShiftHistory] = useState([]);
  const [openingCash, setOpeningCash] = useState(2000000);
  const [registerCode, setRegisterCode] = useState('POS-01');
  const [countedCash, setCountedCash] = useState('');
  const [movForm, setMovForm] = useState({ movementType: 'PAY_OUT', amount: 100000, reason: '' });

  const loadReport = useCallback(async () => {
    setLoading(true);
    setLoadError('');
    try {
      const [data, curShiftRes, histRes] = await Promise.all([
        orderService.getDailyClosing(date),
        v17Service.getCurrentPosShift(false).catch(() => null),
        v17Service.getPosShiftHistory(1, 10).catch(() => null),
      ]);
      setReport({
        byMethod: Array.isArray(data?.byMethod) ? data.byMethod.filter(Boolean) : [],
        refunds: data?.refunds || { refundCount: 0, totalRefunded: 0 },
      });
      setCurrentShift(curShiftRes?.data?.shift || null);
      setShiftMovements(Array.isArray(curShiftRes?.data?.movements) ? curShiftRes.data.movements : []);
      setShiftHistory(histRes?.data?.items || histRes?.data?.Items || []);
    } catch (err) {
      setLoadError(err?.message || 'Không thể tải dữ liệu chốt ca từ OrderService.');
    } finally {
      setLoading(false);
    }
  }, [date]);

  const handleOpenShift = async () => {
    setLoadError('');
    try {
      await v17Service.openPosShift({
        branchCode: activeOrg?.defaultBranchCode || 'HQ',
        registerCode: registerCode || 'POS-01',
        openingCash: Number(openingCash) || 0,
        openingNote: `Mở ca ngày ${date}`,
      });
      setClosedMsg('Đã mở ca làm việc POS & chốt quỹ đầu két thành công.');
      await loadReport();
    } catch (err) {
      setLoadError(err?.message || 'Mở ca thất bại.');
    }
  };

  const handleAddMovement = async (e) => {
    e.preventDefault();
    const sid = currentShift?.ShiftId || currentShift?.shiftId;
    if (!sid) return;
    try {
      await v17Service.addPosShiftCashMovement(sid, { ...movForm, amount: Number(movForm.amount) || 0 });
      setClosedMsg('Đã ghi nhận giao dịch thu/chi két tiền trong ca.');
      setMovForm({ movementType: 'PAY_OUT', amount: 100000, reason: '' });
      await loadReport();
    } catch (err) {
      setLoadError(err?.message || 'Ghi nhận thu/chi két thất bại.');
    }
  };

  const handleCloseShift = async () => {
    const sid = currentShift?.ShiftId || currentShift?.shiftId;
    if (!sid || countedCash === '') return;
    try {
      const res = await v17Service.closePosShift(sid, { countedCash: Number(countedCash) || 0, closingNote: `Chốt ca đếm tiền mù ngày ${date}` });
      const v = Number(res?.data?.VarianceAmount ?? res?.data?.varianceAmount ?? 0);
      setClosedMsg(`Đã chốt ca POS! Chênh lệch két thực tế: ${v === 0 ? 'Khớp 100% (0 ₫)' : formatVnd(v)}.`);
      setCountedCash('');
      await loadReport();
    } catch (err) {
      setLoadError(err?.message || 'Chốt ca POS thất bại.');
    }
  };

  useEffect(() => {
    const t = setTimeout(() => { loadReport(); }, 0);
    return () => clearTimeout(t);
  }, [loadReport, activeOrg?.organizationId]);

  const totalCollected = report.byMethod.reduce((s, r) => s + Number(r.netCollected ?? r.NetCollected ?? 0), 0);
  const totalRefunded = Number(report.refunds?.totalRefunded ?? report.refunds?.TotalRefunded ?? 0);
  const netDrawer = totalCollected - totalRefunded;

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Kết ca & Chốt sổ Doanh thu Ngày (Daily Closing)</h1>
          <p>Tổng hợp thực thu trực tiếp từ <code>ord.Payments</code> và hoàn tiền <code>ord.PaymentRefunds</code> của <strong>{activeOrg?.organizationCode}</strong>.</p>
        </div>
        <div className="header-buttons">
          <div className="with-icon">
            <Calendar size={15} />
            <input type="date" className="table-input" value={date} onChange={(e) => setDate(e.target.value)} />
          </div>
          <button type="button" className="btn-outline" disabled={loading} onClick={loadReport}><RefreshCw size={15} /> {loading ? 'Đang nạp...' : 'Nạp lại'}</button>
          <button type="button" className="btn-secondary" disabled={loading || Boolean(loadError)} onClick={() => window.print()}><Printer size={15} /> In biên bản</button>
          <button type="button" className="btn-primary" disabled={loading || Boolean(loadError)} onClick={() => setClosedMsg(`Đã xác nhận chốt ca ngày ${date} với thực thu ròng ${formatVnd(netDrawer)}.`)}>
            <CheckCircle size={15} /> Xác nhận Chốt ca
          </button>
        </div>
      </div>

      {loadError && (
        <div className="card" style={{ marginBottom: '1rem', padding: '0.75rem 1rem', borderLeft: '4px solid var(--error)', color: 'var(--error)' }}>
          {loadError} — Chức năng xác nhận chốt ca đã tạm khóa để tránh chốt sai số liệu 0 ₫.
        </div>
      )}

      {closedMsg && (
        <div className="alert-banner success"><CheckCircle size={16} /> <span>{closedMsg}</span></div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng thu trong ngày</span><span className="stat-icon"><Banknote size={18} /></span></div>
          <strong className="stat-value">{formatVnd(totalCollected)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng hoàn tiền (Refunds)</span><span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><RotateCcw size={18} /></span></div>
          <strong className="stat-value">{formatVnd(totalRefunded)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Thực thu ròng nộp quỹ</span><span className="stat-icon" style={{ background: 'var(--success-soft)', color: 'var(--success)' }}><CheckCircle size={18} /></span></div>
          <strong className="stat-value">{formatVnd(netDrawer)}</strong>
        </div>
      </div>

      <div className="card table-container">
        <div className="table-header"><h3>Bảng kê chi tiết theo Phương thức Thanh toán ({date})</h3></div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Phương thức thanh toán</th>
              <th className="num-cell">Số giao dịch</th>
              <th className="num-cell">Tổng khách đưa</th>
              <th className="num-cell">Tiền thối lại</th>
              <th className="num-cell">Thực thu ròng</th>
            </tr>
          </thead>
          <tbody>
            {report.byMethod.length === 0 ? (
              <tr><td colSpan={5} className="text-muted" style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa phát sinh giao dịch thanh toán nào trong ngày {date}.</td></tr>
            ) : (
              report.byMethod.map((r, idx) => (
                <tr key={r.paymentMethod || r.PaymentMethod || idx}>
                  <td><strong>{r.paymentMethod || r.PaymentMethod}</strong></td>
                  <td className="num-cell tabular">{r.txnCount ?? r.TxnCount ?? 0}</td>
                  <td className="num-cell tabular">{formatVnd(r.totalReceived ?? r.TotalReceived ?? 0)}</td>
                  <td className="num-cell tabular">{formatVnd(r.totalChange ?? r.TotalChange ?? 0)}</td>
                  <td className="num-cell tabular"><strong>{formatVnd(r.netCollected ?? r.NetCollected ?? 0)}</strong></td>
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {/* V17.0: Vòng đời Ca làm việc & Két tiền POS (Blind Cash Count) */}
      <div className="card" style={{ marginTop: '1rem', padding: '1.15rem', display: 'grid', gap: '0.9rem' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
          <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            {currentShift ? <Unlock size={18} className="text-success" /> : <Lock size={18} className="text-muted" />}
            Quản lý Ca làm việc & Két tiền Thu ngân (POS Shift &amp; Blind Cash Count)
          </h3>
          {currentShift && <span className="badge badge-success">CA ĐANG MỞ — {currentShift.CashierUsername || currentShift.cashierUsername} ({currentShift.RegisterCode || currentShift.registerCode})</span>}
        </div>

        {!currentShift ? (
          <div style={{ display: 'flex', gap: 10, alignItems: 'flex-end', flexWrap: 'wrap' }}>
            <div className="input-field" style={{ maxWidth: 180 }}>
              <label>Mã quầy POS</label>
              <input value={registerCode} onChange={(e) => setRegisterCode(e.target.value)} placeholder="POS-01" />
            </div>
            <div className="input-field" style={{ maxWidth: 240 }}>
              <label>Tiền mặt đầu ca trong két (₫)</label>
              <input type="number" min="0" value={openingCash} onChange={(e) => setOpeningCash(e.target.value)} />
            </div>
            <button type="button" className="btn-primary" onClick={handleOpenShift}>
              <Unlock size={15} /> Mở Ca Làm Việc Mới
            </button>
          </div>
        ) : (
          <div style={{ display: 'grid', gap: '0.9rem' }}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: 10 }}>
              <div className="card" style={{ padding: '0.75rem' }}><div className="text-muted" style={{ fontSize: '0.78rem' }}>Tiền đầu ca</div><strong>{formatVnd(currentShift.OpeningCash ?? currentShift.openingCash)}</strong></div>
              <div className="card" style={{ padding: '0.75rem' }}><div className="text-muted" style={{ fontSize: '0.78rem' }}>Số đơn POS trong ca</div><strong>{currentShift.OrderCount ?? currentShift.orderCount ?? 0}</strong></div>
              <div className="card" style={{ padding: '0.75rem' }}><div className="text-muted" style={{ fontSize: '0.78rem' }}>Thu/Chi két (Pay-In / Out)</div><strong>+{formatVnd(currentShift.TotalPayIn ?? currentShift.totalPayIn)} / -{formatVnd(currentShift.TotalPayOut ?? currentShift.totalPayOut)}</strong></div>
              <div className="card" style={{ padding: '0.75rem' }}><div className="text-muted" style={{ fontSize: '0.78rem' }}>Chế độ Kiểm đếm mù (Blind Count)</div><strong className="text-muted">Ẩn số dự kiến đến khi chốt ca</strong></div>
            </div>

            <form onSubmit={handleAddMovement} style={{ display: 'grid', gridTemplateColumns: '150px 160px 1fr auto', gap: 8, alignItems: 'end' }}>
              <div className="input-field"><label>Loại giao dịch két</label>
                <select value={movForm.movementType} onChange={(e) => setMovForm({ ...movForm, movementType: e.target.value })}>
                  <option value="PAY_OUT">Chi két (Pay-Out)</option>
                  <option value="PAY_IN">Nộp thêm quỹ (Pay-In)</option>
                </select>
              </div>
              <div className="input-field"><label>Số tiền (₫)</label><input type="number" min="1" required value={movForm.amount} onChange={(e) => setMovForm({ ...movForm, amount: e.target.value })} /></div>
              <div className="input-field"><label>Lý do thu/chi két *</label><input required value={movForm.reason} onChange={(e) => setMovForm({ ...movForm, reason: e.target.value })} placeholder="VD: Trả tiền ship nhanh / Đổi tiền lẻ" /></div>
              <button type="submit" className="btn-secondary"><Plus size={14} /> Ghi két</button>
            </form>

            <div style={{ display: 'flex', gap: 10, alignItems: 'flex-end', flexWrap: 'wrap', borderTop: '1px solid var(--border-color)', paddingTop: '0.75rem' }}>
              <div className="input-field" style={{ maxWidth: 260 }}>
                <label>Tiền mặt kiểm đếm thực tế cuối ca (Blind Count) *</label>
                <input type="number" min="0" value={countedCash} onChange={(e) => setCountedCash(e.target.value)} placeholder="Nhập số tiền đếm được..." />
              </div>
              <button type="button" className="btn-primary" disabled={countedCash === ''} onClick={handleCloseShift}>
                <Lock size={15} /> Chốt Ca &amp; Tính Lệch Két
              </button>
              {shiftMovements.length > 0 && <span className="text-muted" style={{ fontSize: '0.8rem' }}>Đã ghi {shiftMovements.length} lượt thu/chi két trong ca này.</span>}
            </div>
          </div>
        )}

        {shiftHistory.length > 0 && (
          <div style={{ overflowX: 'auto' }}>
            <table className="data-table">
              <thead><tr><th>Thu ngân</th><th>Trạng thái</th><th className="num-cell">Đầu ca</th><th className="num-cell">Dự kiến</th><th className="num-cell">Thực đếm</th><th className="num-cell">Chênh lệch</th></tr></thead>
              <tbody>
                {shiftHistory.map((sh) => {
                  const isClosed = (sh.Status || sh.status) === 'CLOSED';
                  const v = Number(sh.VarianceAmount ?? sh.varianceAmount ?? 0);
                  return (
                    <tr key={sh.ShiftId || sh.shiftId}>
                      <td><strong>{sh.CashierUsername || sh.cashierUsername}</strong> <span className="text-muted" style={{ fontSize: '0.75rem' }}>({sh.RegisterCode || sh.registerCode || 'POS-01'})</span></td>
                      <td><span className={`badge ${isClosed ? 'badge-secondary' : 'badge-success'}`}>{sh.Status || sh.status}</span></td>
                      <td className="num-cell">{formatVnd(sh.OpeningCash ?? sh.openingCash)}</td>
                      <td className="num-cell">{isClosed ? formatVnd(sh.ExpectedCash ?? sh.expectedCash) : 'Ẩn (Ca mở)'}</td>
                      <td className="num-cell">{isClosed && (sh.CountedCash != null || sh.countedCash != null) ? formatVnd(sh.CountedCash ?? sh.countedCash) : '—'}</td>
                      <td className="num-cell" style={{ color: v === 0 ? 'var(--success)' : 'var(--danger)' }}>{isClosed && (sh.VarianceAmount != null || sh.varianceAmount != null) ? formatVnd(v) : '—'}</td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

export default DailyClosing;
