import { useCallback, useEffect, useState } from 'react';
import { Calculator, Landmark, Plus, RefreshCw } from 'lucide-react';
import { accountingService } from '../../../services/accountingService';
import { toSafeArray } from '../../../utils/safeStorage';

const fmtVnd = (v) => `${Number(v || 0).toLocaleString('vi-VN')} ₫`;

function FixedAssetsPage() {
  const [assets, setAssets] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [form, setForm] = useState({
    assetCode: '',
    assetName: '',
    assetCategory: 'EQUIPMENT',
    acquisitionCost: 36000000,
    salvageValue: 0,
    usefulLifeMonths: 36,
    depreciationMethod: 'STRAIGHT_LINE',
    expenseAccountCode: '642',
  });
  const [period, setPeriod] = useState({ periodYear: new Date().getFullYear(), periodMonth: new Date().getMonth() + 1 });

  const loadAssets = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await accountingService.getFixedAssets();
      setAssets(toSafeArray(res?.data));
    } catch (err) {
      setError(err?.message || 'Không tải được sổ Tài sản cố định.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAssets();
  }, [loadAssets]);

  const handleRegister = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await accountingService.registerFixedAsset({
        ...form,
        acquisitionCost: Number(form.acquisitionCost),
        salvageValue: Number(form.salvageValue),
        usefulLifeMonths: Number(form.usefulLifeMonths),
      });
      setNotice(`Đã ghi tăng TSCĐ ${form.assetCode}.`);
      setForm((prev) => ({ ...prev, assetCode: '', assetName: '' }));
      loadAssets();
    } catch (err) {
      setError(err?.message || 'Không thể ghi tăng tài sản cố định.');
    }
  };

  const handleRunDepreciation = async () => {
    setError('');
    setNotice('');
    try {
      await accountingService.runMonthlyDepreciation({
        periodYear: Number(period.periodYear),
        periodMonth: Number(period.periodMonth),
      });
      setNotice(`Đã trích khấu hao tự động kỳ ${period.periodMonth}/${period.periodYear} (Nợ 641/642/627 · Có 214).`);
      loadAssets();
    } catch (err) {
      setError(err?.message || 'Không thể chạy khấu hao tháng.');
    }
  };

  return (
    <div className="page-container">
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Landmark size={22} /> Sổ Tài sản Cố định &amp; Khấu hao (TK 211 / 214)
          </h1>
          <p className="text-muted">Quản lý nguyên giá, giá trị còn lại, chạy khấu hao hàng tháng và thanh lý TSCĐ.</p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
          <input type="number" className="form-control" style={{ width: 90 }} value={period.periodYear} onChange={(e) => setPeriod({ ...period, periodYear: e.target.value })} />
          <input type="number" min="1" max="12" className="form-control" style={{ width: 70 }} value={period.periodMonth} onChange={(e) => setPeriod({ ...period, periodMonth: e.target.value })} />
          <button type="button" className="btn-primary" onClick={handleRunDepreciation}>
            <Calculator size={15} /> Chạy khấu hao tháng
          </button>
          <button type="button" className="btn-outline" onClick={loadAssets} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ marginBottom: '1rem' }}>{error}</div>}
      {notice && <div className="alert alert-success" style={{ marginBottom: '1rem' }}>{notice}</div>}

      <form className="card" onSubmit={handleRegister} style={{ padding: '1rem', marginBottom: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: '0.6rem', alignItems: 'end' }}>
        <div className="input-field"><label>Mã TSCĐ *</label><input required value={form.assetCode} onChange={(e) => setForm({ ...form, assetCode: e.target.value })} placeholder="FA-2026-001" /></div>
        <div className="input-field"><label>Tên tài sản *</label><input required value={form.assetName} onChange={(e) => setForm({ ...form, assetName: e.target.value })} placeholder="Máy chủ ERP / Xe giao hàng" /></div>
        <div className="input-field"><label>Nguyên giá (VND)</label><input type="number" value={form.acquisitionCost} onChange={(e) => setForm({ ...form, acquisitionCost: e.target.value })} /></div>
        <div className="input-field"><label>Giá trị thu hồi</label><input type="number" value={form.salvageValue} onChange={(e) => setForm({ ...form, salvageValue: e.target.value })} /></div>
        <div className="input-field"><label>Số tháng KH</label><input type="number" min="1" value={form.usefulLifeMonths} onChange={(e) => setForm({ ...form, usefulLifeMonths: e.target.value })} /></div>
        <div className="input-field">
          <label>Phương pháp</label>
          <select value={form.depreciationMethod} onChange={(e) => setForm({ ...form, depreciationMethod: e.target.value })}>
            <option value="STRAIGHT_LINE">Đường thẳng (Straight-Line)</option>
            <option value="DECLINING_BALANCE">Số dư giảm dần</option>
          </select>
        </div>
        <div className="input-field">
          <label>TK Chi phí</label>
          <select value={form.expenseAccountCode} onChange={(e) => setForm({ ...form, expenseAccountCode: e.target.value })}>
            <option value="642">642 - Quản lý DN</option>
            <option value="641">641 - Bán hàng</option>
            <option value="627">627 - Sản xuất chung</option>
          </select>
        </div>
        <button type="submit" className="btn-primary"><Plus size={15} /> Ghi tăng TSCĐ</button>
      </form>

      <div className="card" style={{ padding: '1rem', overflowX: 'auto' }}>
        <table className="data-table">
          <thead>
            <tr>
              <th>Mã TS</th>
              <th>Tên tài sản</th>
              <th>Phương pháp</th>
              <th className="num-cell">Nguyên giá (211)</th>
              <th className="num-cell">Hao mòn lũy kế (214)</th>
              <th className="num-cell">Giá trị còn lại</th>
              <th>Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            {assets.length === 0 ? (
              <tr><td colSpan={7} className="text-muted">Chưa có tài sản cố định nào được ghi tăng.</td></tr>
            ) : assets.map((a) => (
              <tr key={a.AssetId || a.assetId}>
                <td><code>{a.AssetCode || a.assetCode}</code></td>
                <td><strong>{a.AssetName || a.assetName}</strong></td>
                <td>{a.DepreciationMethod || a.depreciationMethod}</td>
                <td className="num-cell">{fmtVnd(a.AcquisitionCost ?? a.acquisitionCost)}</td>
                <td className="num-cell">{fmtVnd(a.AccumulatedDepreciation ?? a.accumulatedDepreciation)}</td>
                <td className="num-cell"><strong>{fmtVnd(a.NetBookValue ?? a.netBookValue)}</strong></td>
                <td><span className="badge badge-info">{a.Status || a.status}</span></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default FixedAssetsPage;
