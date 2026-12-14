import { useCallback, useEffect, useState } from 'react';
import { CheckCircle2, Cpu, Plus, RefreshCw, ShieldAlert, Wrench } from 'lucide-react';
import { v17Service } from '../../../services/v17Service';

export default function RmaAssemblyPage() {
  const [tab, setTab] = useState('RMA');
  const [rmas, setRmas] = useState([]);
  const [assemblies, setAssemblies] = useState([]);
  const [rmaForm, setRmaForm] = useState({ orderNo: '', serialNo: '', skuCode: '', productName: '', customerName: '', customerPhone: '', issueSummary: '', resolutionType: 'REPAIR', estimatedCost: 0 });
  const [asmForm, setAsmForm] = useState({ warehouseRef: 'WH-PC', finishedVariantRef: '', finishedSkuCode: '', finishedProductName: '', quantityToBuild: 1, componentsJson: '[{"sku":"CPU-I7","qty":1},{"sku":"RAM-32G","qty":1}]', totalComponentCost: 15000000, laborOverheadCost: 500000, notes: '' });
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const [rRes, aRes] = await Promise.all([v17Service.getRmaTickets('', 1, 30), v17Service.getAssemblies(1, 30)]);
      setRmas(rRes?.data?.items || rRes?.data?.Items || []);
      setAssemblies(aRes?.data?.items || aRes?.data?.Items || []);
    } catch (err) {
      setError(err?.message || 'Không thể tải dữ liệu Bảo hành RMA & Lắp ráp.');
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadAll(); }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const handleSaveRma = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await v17Service.upsertRmaTicket({ ...rmaForm, estimatedCost: Number(rmaForm.estimatedCost) || 0 });
      setNotice('Đã tạo phiếu tiếp nhận bảo hành RMA.');
      setRmaForm({ orderNo: '', serialNo: '', skuCode: '', productName: '', customerName: '', customerPhone: '', issueSummary: '', resolutionType: 'REPAIR', estimatedCost: 0 });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Tạo phiếu RMA thất bại.');
    }
  };

  const handleSaveAssembly = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      const fallbackGuid = asmForm.finishedVariantRef && asmForm.finishedVariantRef.length === 36
        ? asmForm.finishedVariantRef
        : crypto.randomUUID();
      await v17Service.createAssembly({
        ...asmForm,
        finishedVariantRef: fallbackGuid,
        quantityToBuild: Number(asmForm.quantityToBuild) || 1,
        totalComponentCost: Number(asmForm.totalComponentCost) || 0,
        laborOverheadCost: Number(asmForm.laborOverheadCost) || 0,
      });
      setNotice('Đã hoàn tất lệnh Lắp ráp / Kitting và nhập kho thành phẩm.');
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Tạo lệnh lắp ráp thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            <Wrench size={22} /> Bảo hành RMA (IMEI/Serial) & Lệnh Lắp ráp / Kitting
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Khép kín vòng đời sau bán cho Mobile/PC/Điện máy (RMA sửa chữa / Swap IMEI) và lắp ráp bộ PC / chế tác sản phẩm thành phẩm.
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll}><RefreshCw size={15} /> Làm mới</button>
      </div>

      {error && <div className="alert alert-danger"><ShieldAlert size={16} /> {error}</div>}
      {notice && <div className="alert alert-success"><CheckCircle2 size={16} /> {notice}</div>}

      <div style={{ display: 'flex', gap: 8 }}>
        <button type="button" className={tab === 'RMA' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('RMA')}>
          <Wrench size={15} /> Phiếu Bảo hành RMA ({rmas.length})
        </button>
        <button type="button" className={tab === 'ASSEMBLY' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('ASSEMBLY')}>
          <Cpu size={15} /> Lệnh Lắp ráp / Kitting ({assemblies.length})
        </button>
      </div>

      {tab === 'RMA' && (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <form className="card" onSubmit={handleSaveRma} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(175px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
            <div className="input-field"><label>Số IMEI / Serial</label><input value={rmaForm.serialNo} onChange={(e) => setRmaForm({ ...rmaForm, serialNo: e.target.value })} placeholder="358912..." /></div>
            <div className="input-field"><label>Tên sản phẩm *</label><input required value={rmaForm.productName} onChange={(e) => setRmaForm({ ...rmaForm, productName: e.target.value })} placeholder="iPhone 15 Pro Max" /></div>
            <div className="input-field"><label>Khách hàng *</label><input required value={rmaForm.customerName} onChange={(e) => setRmaForm({ ...rmaForm, customerName: e.target.value })} placeholder="Nguyễn Văn A" /></div>
            <div className="input-field"><label>SĐT</label><input value={rmaForm.customerPhone} onChange={(e) => setRmaForm({ ...rmaForm, customerPhone: e.target.value })} placeholder="0901234567" /></div>
            <div className="input-field"><label>Phương án xử lý</label>
              <select value={rmaForm.resolutionType} onChange={(e) => setRmaForm({ ...rmaForm, resolutionType: e.target.value })}>
                <option value="REPAIR">Sửa chữa nội bộ</option>
                <option value="SWAP_IMEI">Đổi máy mới (Swap IMEI)</option>
                <option value="VENDOR_WARRANTY">Gửi bảo hành hãng</option>
                <option value="REFUND">Hoàn tiền</option>
              </select>
            </div>
            <div className="input-field"><label>Mô tả lỗi *</label><input required value={rmaForm.issueSummary} onChange={(e) => setRmaForm({ ...rmaForm, issueSummary: e.target.value })} placeholder="Màn hình sọc xanh" /></div>
            <button type="submit" className="btn-primary"><Plus size={15} /> Tiếp nhận RMA</button>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table">
              <thead><tr><th>Mã RMA</th><th>Sản phẩm / Serial</th><th>Khách hàng</th><th>Lỗi</th><th>Phương án</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {rmas.map((r) => (
                  <tr key={r.RmaId || r.rmaId}>
                    <td><strong>{r.RmaNo || r.rmaNo}</strong></td>
                    <td>{r.ProductName || r.productName} <div className="text-muted" style={{ fontSize: '0.78rem' }}>{r.SerialNo || r.serialNo}</div></td>
                    <td>{r.CustomerName || r.customerName} <div className="text-muted" style={{ fontSize: '0.78rem' }}>{r.CustomerPhone || r.customerPhone}</div></td>
                    <td>{r.IssueSummary || r.issueSummary}</td>
                    <td><span className="badge badge-info">{r.ResolutionType || r.resolutionType}</span></td>
                    <td><span className="badge badge-warning">{r.Status || r.status}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'ASSEMBLY' && (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <form className="card" onSubmit={handleSaveAssembly} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(175px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
            <div className="input-field"><label>Mã Kho *</label><input required value={asmForm.warehouseRef} onChange={(e) => setAsmForm({ ...asmForm, warehouseRef: e.target.value })} /></div>
            <div className="input-field"><label>SKU Thành phẩm *</label><input required value={asmForm.finishedSkuCode} onChange={(e) => setAsmForm({ ...asmForm, finishedSkuCode: e.target.value })} placeholder="PC-GAMING-RTX4070" /></div>
            <div className="input-field"><label>Tên Thành phẩm *</label><input required value={asmForm.finishedProductName} onChange={(e) => setAsmForm({ ...asmForm, finishedProductName: e.target.value })} placeholder="Bộ PC Gaming i7 + RTX 4070" /></div>
            <div className="input-field"><label>Số lượng lắp *</label><input type="number" min="1" required value={asmForm.quantityToBuild} onChange={(e) => setAsmForm({ ...asmForm, quantityToBuild: e.target.value })} /></div>
            <div className="input-field"><label>Chi phí linh kiện (₫)</label><input type="number" min="0" value={asmForm.totalComponentCost} onChange={(e) => setAsmForm({ ...asmForm, totalComponentCost: e.target.value })} /></div>
            <div className="input-field"><label>Công lắp / Chế tác (₫)</label><input type="number" min="0" value={asmForm.laborOverheadCost} onChange={(e) => setAsmForm({ ...asmForm, laborOverheadCost: e.target.value })} /></div>
            <button type="submit" className="btn-primary"><Plus size={15} /> Chốt lệnh Lắp ráp</button>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table">
              <thead><tr><th>Mã lệnh</th><th>Kho</th><th>Thành phẩm</th><th className="num-cell">SL</th><th className="num-cell">Tổng giá vốn</th><th>Trạng thái</th></tr></thead>
              <tbody>
                {assemblies.map((a) => (
                  <tr key={a.AssemblyId || a.assemblyId}>
                    <td><strong>{a.AssemblyNo || a.assemblyNo}</strong></td>
                    <td>{a.WarehouseRef || a.warehouseRef}</td>
                    <td>{a.FinishedProductName || a.finishedProductName} <div className="text-muted" style={{ fontSize: '0.78rem' }}>{a.FinishedSkuCode || a.finishedSkuCode}</div></td>
                    <td className="num-cell">{a.QuantityToBuild ?? a.quantityToBuild}</td>
                    <td className="num-cell">{(Number(a.TotalComponentCost ?? a.totalComponentCost ?? 0) + Number(a.LaborOverheadCost ?? a.laborOverheadCost ?? 0)).toLocaleString('vi-VN')} ₫</td>
                    <td><span className="badge badge-success">{a.Status || a.status}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
