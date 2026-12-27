import { useCallback, useEffect, useState } from 'react';
import { Calculator, Lock, RefreshCw, Users } from 'lucide-react';
import { apiRequest } from '../../../services/apiClient';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function PayrollManagementPage() {
  const [runs, setRuns] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [period, setPeriod] = useState({ periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1, wageRegion: 1, sampleBaseSalary: 20000000, dependentCount: 0 });

  const loadRuns = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await apiRequest('/api/hrm/payroll/runs');
      setRuns(toSafeArray(res?.data));
    } catch (err) {
      setError(err?.message || 'Không tải được danh sách kỳ tính lương.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadRuns();
  }, [loadRuns]);

  const handleGenerate = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await apiRequest('/api/hrm/payroll/runs/generate', {
        method: 'POST',
        body: {
          periodYear: Number(period.periodYear),
          periodMonth: Number(period.periodMonth),
          wageRegion: Number(period.wageRegion),
          employees: [{ baseSalary: Number(period.sampleBaseSalary), dependentCount: Number(period.dependentCount), overtimePay: 0 }],
        },
      });
      setNotice(`Đã tính bảng lương tháng ${period.periodMonth}/${period.periodYear}, vùng ${period.wageRegion}.`);
      loadRuns();
    } catch (err) {
      setError(err?.message || 'Không thể tính bảng lương.');
    }
  };

  const handleLock = async (runId) => {
    setError('');
    setNotice('');
    try {
      await apiRequest(`/api/hrm/payroll/runs/${runId}/lock`, { method: 'POST' });
      setNotice('Đã chốt kỳ lương và phát sự kiện hạch toán Sổ cái 334 / 338 / 3335.');
      loadRuns();
    } catch (err) {
      setError(err?.message || 'Không thể chốt kỳ lương.');
    }
  };

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Users size={22} /> Quản trị Lương &amp; Bảo hiểm Việt Nam (BHXH · PIT · GL 334/338)
          </h1>
          <p className="text-muted">Tính lương theo kỳ hiệu lực: biểu thuế 7 bậc năm 2025, 5 bậc năm 2026; trần bảo hiểm theo kỳ và vùng.</p>
        </div>
        <button type="button" className="btn-outline" onClick={loadRuns} disabled={loading}>
          <RefreshCw size={15} /> Làm mới
        </button>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      <form className="card" onSubmit={handleGenerate} style={{ padding: '1rem', marginBottom: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))', gap: '0.6rem', alignItems: 'end' }}>
        <div className="input-field"><label>Năm</label><input type="number" value={period.periodYear} onChange={(e) => setPeriod({ ...period, periodYear: e.target.value })} /></div>
        <div className="input-field"><label>Tháng</label><input type="number" min="1" max="12" value={period.periodMonth} onChange={(e) => setPeriod({ ...period, periodMonth: e.target.value })} /></div>
        <div className="input-field"><label>Vùng lương tối thiểu</label><select value={period.wageRegion} onChange={(e) => setPeriod({ ...period, wageRegion: Number(e.target.value) })}>{[1, 2, 3, 4].map((region) => <option key={region} value={region}>Vùng {region}</option>)}</select></div>
        <div className="input-field"><label>Tổng lương Gross mẫu (VND)</label><input type="number" value={period.sampleBaseSalary} onChange={(e) => setPeriod({ ...period, sampleBaseSalary: e.target.value })} /></div>
        <div className="input-field"><label>Người phụ thuộc</label><input type="number" min="0" value={period.dependentCount} onChange={(e) => setPeriod({ ...period, dependentCount: e.target.value })} /></div>
        <button type="submit" className="btn-primary"><Calculator size={15} /> Tính bảng lương</button>
      </form>

      <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
        <table className="data-table">
          <thead>
            <tr>
              <th>Kỳ lương</th>
              <th className="num-cell">Tổng Gross</th>
              <th className="num-cell">BH NV (10.5%)</th>
              <th className="num-cell">BH DN (21.5%)</th>
              <th className="num-cell">Thuế TNCN (3335)</th>
              <th className="num-cell">Thực lĩnh Net (334)</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            {runs.length === 0 ? (
              <tr><td colSpan={8} className="text-muted">Chưa có kỳ lương nào.</td></tr>
            ) : runs.map((r) => {
              const id = r.PayrollRunId || r.payrollRunId;
              const st = r.Status || r.status;
              return (
                <tr key={id}>
                  <td><strong>Tháng {r.PeriodMonth ?? r.periodMonth}/{r.PeriodYear ?? r.periodYear}</strong></td>
                  <td className="num-cell">{fmtVnd(r.TotalGrossSalary ?? r.totalGrossSalary)}</td>
                  <td className="num-cell">{fmtVnd(r.TotalEmpInsurance ?? r.totalEmpInsurance)}</td>
                  <td className="num-cell">{fmtVnd(r.TotalErInsurance ?? r.totalErInsurance)}</td>
                  <td className="num-cell">{fmtVnd(r.TotalPitTax ?? r.totalPitTax)}</td>
                  <td className="num-cell"><strong>{fmtVnd(r.TotalNetSalary ?? r.totalNetSalary)}</strong></td>
                  <td><span className={`badge ${st === 'LOCKED' ? 'badge-success' : 'badge-warning'}`}>{st}</span></td>
                  <td>
                    {st === 'DRAFT' ? (
                      <button type="button" className="btn-primary" style={{ padding: '0.2rem 0.6rem', fontSize: '0.8rem' }} onClick={() => handleLock(id)}>
                        <Lock size={13} /> Chốt &amp; Đẩy GL
                      </button>
                    ) : 'Đã chốt'}
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default PayrollManagementPage;
