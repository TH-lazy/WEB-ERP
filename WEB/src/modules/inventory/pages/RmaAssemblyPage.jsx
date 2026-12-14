import { useCallback, useEffect, useMemo, useState } from 'react';
import { CheckCircle2, Cpu, Plus, RefreshCw, ShieldAlert, Trash2, Wrench } from 'lucide-react';
import { v17Service } from '../../../services/v17Service';
import { inventoryService } from '../../../services/inventoryService';

export default function RmaAssemblyPage() {
  const [tab, setTab] = useState('RMA');
  const [rmas, setRmas] = useState([]);
  const [assemblies, setAssemblies] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [balances, setBalances] = useState([]);
  const [rmaForm, setRmaForm] = useState({
    orderNo: '',
    serialNo: '',
    skuCode: '',
    productName: '',
    customerName: '',
    customerPhone: '',
    issueSummary: '',
    resolutionType: 'REPAIR',
    estimatedCost: 0,
  });
  const [asmForm, setAsmForm] = useState({
    warehouseRef: '',
    finishedVariantRef: '',
    finishedSkuCode: '',
    finishedProductName: '',
    quantityToBuild: 1,
    laborOverheadCost: 0,
    notes: '',
  });
  const [components, setComponents] = useState([{ variantRef: '', skuCode: '', qty: 1 }]);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const [rRes, aRes, whList, balList] = await Promise.all([
        v17Service.getRmaTickets('', 1, 30),
        v17Service.getAssemblies(1, 30),
        inventoryService.getWarehouses().catch(() => []),
        inventoryService.getAllBalances().catch(() => []),
      ]);
      setRmas(rRes?.data?.items || rRes?.data?.Items || []);
      setAssemblies(aRes?.data?.items || aRes?.data?.Items || []);
      const safeWh = Array.isArray(whList) ? whList : [];
      const safeBal = Array.isArray(balList) ? balList : [];
      setWarehouses(safeWh);
      setBalances(safeBal);
      setAsmForm((prev) => {
        if (prev.warehouseRef || safeWh.length === 0) return prev;
        const firstWh = safeWh[0]?.warehouseCode || safeWh[0]?.WarehouseCode || '';
        return { ...prev, warehouseRef: firstWh };
      });
    } catch (err) {
      setError(err?.message || 'Không thể tải dữ liệu Bảo hành RMA & Lắp ráp.');
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadAll(); }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const warehouseSkus = useMemo(() => {
    const seen = new Map();
    for (const b of balances) {
      const wh = b.warehouseRef || b.WarehouseRef || b.warehouseCode || b.WarehouseCode || '';
      if (asmForm.warehouseRef && wh && wh.toUpperCase() !== asmForm.warehouseRef.toUpperCase()) continue;
      const vRef = b.variantRef || b.VariantRef;
      const sku = b.skuCodeSnapshot || b.SKUCodeSnapshot || b.skuCode || b.SkuCode || '';
      const name = b.productNameSnapshot || b.ProductNameSnapshot || b.productName || b.ProductName || sku;
      const avail = Number(b.qtyAvailable ?? b.QtyAvailable ?? (Number(b.qtyOnHand ?? b.QtyOnHand ?? 0) - Number(b.qtyReserved ?? b.QtyReserved ?? 0)));
      const avgCost = Number(b.avgCost ?? b.AvgCost ?? 0);
      if (vRef && !seen.has(vRef)) {
        seen.set(vRef, { variantRef: vRef, skuCode: sku, productName: name, qtyAvailable: avail, avgCost });
      }
    }
    return Array.from(seen.values());
  }, [balances, asmForm.warehouseRef]);

  const estimatedComponentCost = useMemo(() => {
    const qtyBuild = Number(asmForm.quantityToBuild) || 1;
    return components.reduce((sum, c) => {
      const found = warehouseSkus.find((s) => s.variantRef === c.variantRef);
      return sum + (found ? found.avgCost * (Number(c.qty) || 0) * qtyBuild : 0);
    }, 0);
  }, [components, warehouseSkus, asmForm.quantityToBuild]);

  const handleSaveRma = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await v17Service.upsertRmaTicket({ ...rmaForm, estimatedCost: Number(rmaForm.estimatedCost) || 0 });
      setNotice('Đã tạo phiếu tiếp nhận bảo hành RMA.');
      setRmaForm({
        orderNo: '',
        serialNo: '',
        skuCode: '',
        productName: '',
        customerName: '',
        customerPhone: '',
        issueSummary: '',
        resolutionType: 'REPAIR',
        estimatedCost: 0,
      });
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Tạo phiếu RMA thất bại.');
    }
  };

  const handleSelectFinishedSku = (variantRef) => {
    const found = warehouseSkus.find((s) => s.variantRef === variantRef);
    setAsmForm((prev) => ({
      ...prev,
      finishedVariantRef: variantRef,
      finishedSkuCode: found?.skuCode || '',
      finishedProductName: found?.productName || '',
    }));
  };

  const handleComponentChange = (idx, patch) => {
    setComponents((prev) => prev.map((c, i) => (i === idx ? { ...c, ...patch } : c)));
  };

  const handleSaveAssembly = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    if (!asmForm.warehouseRef) {
      setError('Vui lòng chọn Kho lắp ráp hợp lệ.');
      return;
    }
    if (!asmForm.finishedVariantRef) {
      setError('Vui lòng chọn SKU thành phẩm thật từ danh mục tồn kho.');
      return;
    }
    const validComponents = components
      .filter((c) => c.variantRef && Number(c.qty) > 0)
      .map((c) => ({ variantRef: c.variantRef, skuCode: c.skuCode, qty: Number(c.qty) }));
    if (validComponents.length === 0) {
      setError('Vui lòng chọn ít nhất 1 linh kiện cấu thành để xuất trừ kho.');
      return;
    }

    try {
      await v17Service.createAssembly({
        warehouseRef: asmForm.warehouseRef,
        finishedVariantRef: asmForm.finishedVariantRef,
        finishedSkuCode: asmForm.finishedSkuCode,
        finishedProductName: asmForm.finishedProductName,
        quantityToBuild: Number(asmForm.quantityToBuild) || 1,
        components: validComponents,
        componentsJson: JSON.stringify(validComponents),
        totalComponentCost: Math.round(estimatedComponentCost),
        laborOverheadCost: Number(asmForm.laborOverheadCost) || 0,
        notes: asmForm.notes,
      });
      setNotice('Đã xuất kho linh kiện, chốt lệnh Lắp ráp / Kitting và nhập kho thành phẩm thành công.');
      setComponents([{ variantRef: '', skuCode: '', qty: 1 }]);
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
            <Wrench size={22} /> Bảo hành RMA (Serial) &amp; Lệnh Lắp ráp / Kitting
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Quản lý tiếp nhận bảo hành/đổi trả RMA và lắp ráp thành phẩm có xuất trừ tồn kho linh kiện thực tế.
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
            <div className="input-field"><label>Số Serial / Mã định danh</label><input value={rmaForm.serialNo} onChange={(e) => setRmaForm({ ...rmaForm, serialNo: e.target.value })} placeholder="SN-2026-0001" /></div>
            <div className="input-field"><label>Tên sản phẩm *</label><input required value={rmaForm.productName} onChange={(e) => setRmaForm({ ...rmaForm, productName: e.target.value })} placeholder="Nhập tên sản phẩm cần bảo hành" /></div>
            <div className="input-field"><label>Khách hàng *</label><input required value={rmaForm.customerName} onChange={(e) => setRmaForm({ ...rmaForm, customerName: e.target.value })} placeholder="Nguyễn Văn A" /></div>
            <div className="input-field"><label>SĐT</label><input value={rmaForm.customerPhone} onChange={(e) => setRmaForm({ ...rmaForm, customerPhone: e.target.value })} placeholder="0901234567" /></div>
            <div className="input-field"><label>Phương án xử lý</label>
              <select value={rmaForm.resolutionType} onChange={(e) => setRmaForm({ ...rmaForm, resolutionType: e.target.value })}>
                <option value="REPAIR">Sửa chữa nội bộ</option>
                <option value="SWAP_IMEI">Đổi sản phẩm mới (Swap)</option>
                <option value="VENDOR_WARRANTY">Gửi bảo hành hãng</option>
                <option value="REFUND">Hoàn tiền</option>
              </select>
            </div>
            <div className="input-field"><label>Mô tả lỗi *</label><input required value={rmaForm.issueSummary} onChange={(e) => setRmaForm({ ...rmaForm, issueSummary: e.target.value })} placeholder="Mô tả tình trạng lỗi tiếp nhận" /></div>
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
          <form className="card" onSubmit={handleSaveAssembly} style={{ padding: '1rem', display: 'grid', gap: '0.9rem' }}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(190px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
              <div className="input-field">
                <label>Kho lắp ráp *</label>
                <select required value={asmForm.warehouseRef} onChange={(e) => setAsmForm({ ...asmForm, warehouseRef: e.target.value, finishedVariantRef: '', finishedSkuCode: '', finishedProductName: '' })}>
                  <option value="">-- Chọn kho của doanh nghiệp --</option>
                  {warehouses.map((w) => {
                    const code = w.warehouseCode || w.WarehouseCode;
                    const name = w.warehouseName || w.WarehouseName || code;
                    return <option key={code} value={code}>{code} — {name}</option>;
                  })}
                </select>
              </div>
              <div className="input-field">
                <label>SKU Thành phẩm *</label>
                <select required value={asmForm.finishedVariantRef} onChange={(e) => handleSelectFinishedSku(e.target.value)}>
                  <option value="">-- Chọn SKU thành phẩm trong kho --</option>
                  {warehouseSkus.map((s) => (
                    <option key={s.variantRef} value={s.variantRef}>{s.skuCode} — {s.productName}</option>
                  ))}
                </select>
              </div>
              <div className="input-field"><label>Số lượng lắp *</label><input type="number" min="1" required value={asmForm.quantityToBuild} onChange={(e) => setAsmForm({ ...asmForm, quantityToBuild: e.target.value })} /></div>
              <div className="input-field"><label>Công lắp / Chế tác (₫)</label><input type="number" min="0" value={asmForm.laborOverheadCost} onChange={(e) => setAsmForm({ ...asmForm, laborOverheadCost: e.target.value })} /></div>
              <div className="input-field"><label>Giá vốn linh kiện (tự tính từ AvgCost)</label><input readOnly value={`${Math.round(estimatedComponentCost).toLocaleString('vi-VN')} ₫`} /></div>
            </div>

            <div style={{ display: 'grid', gap: '0.5rem', borderTop: '1px solid var(--border-color)', paddingTop: '0.75rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <strong>Định mức Linh kiện / Vật tư xuất trừ kho (mỗi 1 thành phẩm)</strong>
                <button type="button" className="btn-secondary" onClick={() => setComponents((prev) => [...prev, { variantRef: '', skuCode: '', qty: 1 }])}>
                  <Plus size={14} /> Thêm linh kiện
                </button>
              </div>
              {components.map((c, idx) => (
                <div key={idx} style={{ display: 'grid', gridTemplateColumns: '1fr 140px auto', gap: 8, alignItems: 'center' }}>
                  <select
                    required
                    value={c.variantRef}
                    onChange={(e) => {
                      const found = warehouseSkus.find((s) => s.variantRef === e.target.value);
                      handleComponentChange(idx, { variantRef: e.target.value, skuCode: found?.skuCode || '' });
                    }}
                  >
                    <option value="">-- Chọn linh kiện có tồn kho --</option>
                    {warehouseSkus.map((s) => (
                      <option key={s.variantRef} value={s.variantRef}>
                        {s.skuCode} — {s.productName} (Khả dụng: {s.qtyAvailable} · Giá vốn: {s.avgCost.toLocaleString('vi-VN')}₫)
                      </option>
                    ))}
                  </select>
                  <input
                    type="number"
                    min="0.001"
                    step="any"
                    required
                    value={c.qty}
                    onChange={(e) => handleComponentChange(idx, { qty: e.target.value })}
                    placeholder="SL / bộ"
                  />
                  {components.length > 1 && (
                    <button type="button" className="btn-outline" onClick={() => setComponents((prev) => prev.filter((_, i) => i !== idx))}>
                      <Trash2 size={14} />
                    </button>
                  )}
                </div>
              ))}
            </div>

            <div>
              <button type="submit" className="btn-primary"><Plus size={15} /> Xuất linh kiện &amp; Chốt lệnh Lắp ráp</button>
            </div>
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
