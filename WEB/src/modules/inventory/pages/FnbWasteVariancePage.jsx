import { useCallback, useEffect, useState } from 'react';
import {
  AlertTriangle,
  BarChart3,
  CheckCircle2,
  ClipboardCheck,
  Plus,
  RefreshCw,
  ShieldAlert,
  Trash2,
} from 'lucide-react';
import { fnbService } from '../../../services/fnbService';
import { inventoryService } from '../../../services/inventoryService';

const WASTE_REASONS = [
  { code: 'WASTE_EXPIRED', label: 'Hết hạn sử dụng (Expired)' },
  { code: 'WASTE_SPOILED', label: 'Hư hỏng / Biến chất bảo quản' },
  { code: 'WASTE_SPILLAGE', label: 'Đổ vỡ / Rò rỉ quầy Bar & Bếp' },
  { code: 'WASTE_REMAKE', label: 'Pha sai / Làm lại món cho khách' },
  { code: 'WASTE_TASTING', label: 'Thử nếm / R&D công thức mới' },
  { code: 'STAFF_MEAL', label: 'Xuất dùng nội bộ / Nhân viên' },
];

const fmtMoney = (v) => `${Math.round(Number(v) || 0).toLocaleString('vi-VN')} đ`;

export default function FnbWasteVariancePage() {
  const [tab, setTab] = useState('VARIANCE'); // VARIANCE | WASTE | STOCKTAKE
  const [warehouses, setWarehouses] = useState([]);
  const [warehouseCode, setWarehouseCode] = useState('');
  const [varianceRows, setVarianceRows] = useState([]);
  const [wasteDocs, setWasteDocs] = useState([]);
  const [stocktakes, setStocktakes] = useState([]);
  const [stockItems, setStockItems] = useState([]);
  const [activeSession, setActiveSession] = useState(null); // { header, lines }
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  const [wasteForm, setWasteForm] = useState({
    warehouseCode: 'HCM-MAIN',
    reasonCode: 'WASTE_SPILLAGE',
    notes: '',
    lines: [{ variantRef: '', skuCode: '', productName: '', unitCode: 'GRAM', wasteQty: 50, lineNotes: '' }],
  });

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [whList, varRows, wDocs, stkList, balList] = await Promise.all([
        inventoryService.getWarehouses().catch(() => []),
        fnbService.getIngredientVarianceReport({ warehouseCode }).catch(() => []),
        fnbService.getWasteDocuments().catch(() => []),
        fnbService.getStocktakes().catch(() => []),
        inventoryService.getBalances?.().catch(() => []) || Promise.resolve([]),
      ]);
      setWarehouses(Array.isArray(whList) ? whList : []);
      if (Array.isArray(whList) && whList.length > 0 && !wasteForm.warehouseCode) {
        const firstCode = whList[0].warehouseCode || whList[0].WarehouseCode;
        setWasteForm((prev) => ({ ...prev, warehouseCode: firstCode }));
      }
      setVarianceRows(Array.isArray(varRows) ? varRows : []);
      setWasteDocs(Array.isArray(wDocs) ? wDocs : []);
      setStocktakes(Array.isArray(stkList) ? stkList : []);
      setStockItems(Array.isArray(balList) ? balList : balList?.items || []);
    } catch (err) {
      setError(err?.message || 'Không thể tải dữ liệu Xuất-Nhập-Tồn-Hao hụt.');
    } finally {
      setLoading(false);
    }
  }, [warehouseCode, wasteForm.warehouseCode]);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const handleSubmitWaste = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await fnbService.createWasteDocument({
        ...wasteForm,
        lines: wasteForm.lines.map((l) => ({ ...l, wasteQty: Number(l.wasteQty) || 0 })),
      });
      setNotice('Đã ghi nhận phiếu Hủy hàng / Hao hụt và trừ tồn kho thành công!');
      setWasteForm((prev) => ({
        ...prev,
        notes: '',
        lines: [{ variantRef: '', skuCode: '', productName: '', unitCode: 'GRAM', wasteQty: 50, lineNotes: '' }],
      }));
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lập phiếu hủy/hao hụt thất bại.');
    }
  };

  const handleStartStocktake = async () => {
    const wh = warehouseCode || warehouses[0]?.warehouseCode || warehouses[0]?.WarehouseCode || 'HCM-MAIN';
    setError('');
    setNotice('');
    try {
      const res = await fnbService.createStocktakeSession({ warehouseCode: wh, notes: 'Kiểm kê định kỳ nguyên vật liệu F&B' });
      const data = res?.data || res;
      setActiveSession({
        header: data.header,
        lines: (data.lines || []).map((l) => ({ ...l, countedQty: l.CountedQty ?? l.SystemQty ?? 0 })),
      });
      setNotice('Đã chụp tồn sổ sách cho phiên kiểm kê mới. Hãy nhập số lượng đếm thực tế và bấm Chốt sổ.');
    } catch (err) {
      setError(err?.message || 'Không thể khởi tạo phiên kiểm kê.');
    }
  };

  const handlePostStocktake = async () => {
    if (!activeSession?.header) return;
    const headerId = activeSession.header.StocktakeHeaderId || activeSession.header.stocktakeHeaderId;
    setError('');
    setNotice('');
    try {
      await fnbService.postStocktakeCounts(headerId, {
        approveAndPost: true,
        lines: activeSession.lines.map((l) => ({
          stocktakeLineId: l.StocktakeLineId || l.stocktakeLineId,
          countedQty: Number(l.countedQty) || 0,
          notes: l.notes || null,
        })),
      });
      setNotice('Đã chốt sổ kiểm kê đa dòng và cập nhật báo cáo chênh lệch hao hụt!');
      setActiveSession(null);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Chốt sổ kiểm kê thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}>
        <div>
          <h1 style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', margin: 0 }}>
            <BarChart3 size={24} /> Xuất – Nhập – Tồn – Hao Hụt &amp; Kiểm Kê F&amp;B
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Đối soát tồn lý thuyết (sau Backflush BOM &amp; Phiếu Hủy) so với tồn đếm thực tế để phát hiện thất thoát ẩn từng gram/ml.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem' }}>
          <select className="form-input" value={warehouseCode} onChange={(e) => setWarehouseCode(e.target.value)}>
            <option value="">Tất cả kho</option>
            {warehouses.map((w) => {
              const code = w.warehouseCode || w.WarehouseCode;
              return <option key={code} value={code}>{w.warehouseName || w.WarehouseName || code}</option>;
            })}
          </select>
          <button type="button" className="btn-secondary" onClick={loadAll} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      {error && <div className="alert alert-danger" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><ShieldAlert size={16} />{error}</div>}
      {notice && <div className="alert alert-success" style={{ display: 'flex', alignItems: 'center', gap: 6 }}><CheckCircle2 size={16} />{notice}</div>}

      <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
        <button type="button" className={tab === 'VARIANCE' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('VARIANCE')}>
          <BarChart3 size={15} /> Báo cáo Hao hụt (Variance)
        </button>
        <button type="button" className={tab === 'WASTE' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('WASTE')}>
          <AlertTriangle size={15} /> Phiếu Hủy / Hao hụt ({wasteDocs.length})
        </button>
        <button type="button" className={tab === 'STOCKTAKE' ? 'btn-primary' : 'btn-secondary'} onClick={() => setTab('STOCKTAKE')}>
          <ClipboardCheck size={15} /> Kiểm kê Đa dòng ({stocktakes.length})
        </button>
      </div>

      {tab === 'VARIANCE' && (
        <div className="card" style={{ overflowX: 'auto' }}>
          <table className="data-table" style={{ width: '100%', fontVariantNumeric: 'tabular-nums' }}>
            <thead>
              <tr>
                <th>Nguyên vật liệu / SKU</th>
                <th>Kho</th>
                <th style={{ textAlign: 'right' }}>Nhập kho</th>
                <th style={{ textAlign: 'right' }}>Xuất định mức (BOM)</th>
                <th style={{ textAlign: 'right' }}>Hủy ghi nhận</th>
                <th style={{ textAlign: 'right' }}>Tồn lý thuyết</th>
                <th style={{ textAlign: 'right' }}>Tồn thực tế</th>
                <th style={{ textAlign: 'right' }}>Hao hụt ẩn (%)</th>
                <th style={{ textAlign: 'right' }}>Giá trị chênh lệch</th>
              </tr>
            </thead>
            <tbody>
              {varianceRows.map((r, idx) => {
                const pct = Number(r.HiddenVariancePct ?? 0);
                const isHighLoss = pct < -3;
                return (
                  <tr key={`${r.VariantRef}-${idx}`}>
                    <td>
                      <strong>{r.ProductName || r.SkuCode}</strong>
                      <div className="text-muted" style={{ fontSize: '0.76rem' }}><code>{r.SkuCode}</code> · ĐVT: {r.BaseUnitCode}</div>
                    </td>
                    <td><code>{r.WarehouseCode}</code></td>
                    <td style={{ textAlign: 'right' }}>{Number(r.InboundQty || 0).toLocaleString('vi-VN')}</td>
                    <td style={{ textAlign: 'right', color: '#1d4ed8', fontWeight: 600 }}>{Number(r.BomConsumedQty || 0).toLocaleString('vi-VN')}</td>
                    <td style={{ textAlign: 'right', color: '#d97706' }}>{Number(r.WasteQty || 0).toLocaleString('vi-VN')}</td>
                    <td style={{ textAlign: 'right' }}>{Number(r.TheoreticalEndingQty || 0).toLocaleString('vi-VN')}</td>
                    <td style={{ textAlign: 'right', fontWeight: 700 }}>{Number(r.ActualEndingQty || 0).toLocaleString('vi-VN')}</td>
                    <td style={{ textAlign: 'right', fontWeight: 700, color: isHighLoss ? '#dc2626' : 'inherit' }}>
                      {Number(r.HiddenVarianceQty || 0).toLocaleString('vi-VN')} ({pct}%)
                    </td>
                    <td style={{ textAlign: 'right', fontWeight: 700, color: Number(r.HiddenVarianceValue || 0) < 0 ? '#dc2626' : '#16a34a' }}>
                      {fmtMoney(r.HiddenVarianceValue || 0)}
                    </td>
                  </tr>
                );
              })}
              {varianceRows.length === 0 && (
                <tr><td colSpan={9} style={{ textAlign: 'center', padding: '1.5rem' }}>Chưa có dữ liệu biến động nguyên vật liệu trong kỳ.</td></tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      {tab === 'WASTE' && (
        <div style={{ display: 'grid', gridTemplateColumns: 'minmax(360px, 440px) 1fr', gap: '1rem', alignItems: 'start' }}>
          <form className="card" onSubmit={handleSubmitWaste} style={{ padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
            <h3 style={{ margin: 0 }}>Lập Phiếu Hủy Hàng / Hao Hụt</h3>
            <div>
              <label className="form-label">Kho phát sinh</label>
              <select className="form-input" value={wasteForm.warehouseCode} onChange={(e) => setWasteForm({ ...wasteForm, warehouseCode: e.target.value })}>
                {warehouses.map((w) => {
                  const code = w.warehouseCode || w.WarehouseCode;
                  return <option key={code} value={code}>{w.warehouseName || code}</option>;
                })}
              </select>
            </div>
            <div>
              <label className="form-label">Lý do hao hụt chuẩn *</label>
              <select className="form-input" value={wasteForm.reasonCode} onChange={(e) => setWasteForm({ ...wasteForm, reasonCode: e.target.value })}>
                {WASTE_REASONS.map((r) => <option key={r.code} value={r.code}>{r.label}</option>)}
              </select>
            </div>
            {wasteForm.lines.map((line, idx) => (
              <div key={idx} className="card" style={{ padding: '0.6rem', background: 'var(--bg-input)', display: 'grid', gridTemplateColumns: '1fr 90px 70px 30px', gap: '0.4rem', alignItems: 'end' }}>
                <div>
                  <label className="form-label" style={{ fontSize: '0.74rem' }}>Nguyên liệu</label>
                  <select className="form-input" required value={line.variantRef}
                    onChange={(e) => {
                      const picked = stockItems.find((s) => (s.variantRef || s.VariantRef) === e.target.value);
                      const next = [...wasteForm.lines];
                      next[idx] = {
                        ...next[idx],
                        variantRef: e.target.value,
                        skuCode: picked?.skuCodeSnapshot || picked?.SKUCodeSnapshot || '',
                        productName: picked?.productNameSnapshot || picked?.ProductNameSnapshot || '',
                        unitCode: picked?.baseUnitCodeSnapshot || picked?.BaseUnitCodeSnapshot || 'GRAM',
                      };
                      setWasteForm({ ...wasteForm, lines: next });
                    }}>
                    <option value="">— Chọn tồn kho —</option>
                    {stockItems.map((s) => {
                      const id = s.variantRef || s.VariantRef;
                      return <option key={id} value={id}>{s.skuCodeSnapshot || s.SKUCodeSnapshot} — {s.productNameSnapshot || s.ProductNameSnapshot} (Tồn: {s.qtyOnHand ?? s.QtyOnHand})</option>;
                    })}
                  </select>
                </div>
                <div>
                  <label className="form-label" style={{ fontSize: '0.74rem' }}>SL Hủy</label>
                  <input type="number" step="0.1" min="0.01" className="form-input" value={line.wasteQty}
                    onChange={(e) => {
                      const next = [...wasteForm.lines];
                      next[idx] = { ...next[idx], wasteQty: e.target.value };
                      setWasteForm({ ...wasteForm, lines: next });
                    }} />
                </div>
                <div>
                  <label className="form-label" style={{ fontSize: '0.74rem' }}>ĐVT</label>
                  <input className="form-input" value={line.unitCode} readOnly />
                </div>
                <button type="button" className="btn-secondary" style={{ padding: '0.3rem' }} disabled={wasteForm.lines.length <= 1}
                  onClick={() => setWasteForm({ ...wasteForm, lines: wasteForm.lines.filter((_, i) => i !== idx) })}>
                  <Trash2 size={13} />
                </button>
              </div>
            ))}
            <div>
              <label className="form-label">Ghi chú nguyên nhân</label>
              <input className="form-input" value={wasteForm.notes} onChange={(e) => setWasteForm({ ...wasteForm, notes: e.target.value })} placeholder="VD: Đổ bình sữa tươi 1L trong ca sáng" />
            </div>
            <div style={{ display: 'flex', justifyContent: 'space-between' }}>
              <button type="button" className="btn-secondary" onClick={() => setWasteForm({ ...wasteForm, lines: [...wasteForm.lines, { variantRef: '', skuCode: '', productName: '', unitCode: 'GRAM', wasteQty: 10, lineNotes: '' }] })}>
                <Plus size={14} /> Thêm dòng
              </button>
              <button type="submit" className="btn-primary">Ghi nhận Hủy &amp; Trừ kho</button>
            </div>
          </form>

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Số phiếu</th>
                  <th>Kho</th>
                  <th>Lý do</th>
                  <th style={{ textAlign: 'right' }}>Giá trị thiệt hại</th>
                  <th>Người lập</th>
                </tr>
              </thead>
              <tbody>
                {wasteDocs.map((w) => (
                  <tr key={w.WasteDocId || w.wasteDocId}>
                    <td><strong>{w.WasteDocNo || w.wasteDocNo}</strong></td>
                    <td><code>{w.WarehouseCode}</code></td>
                    <td><span className="badge badge-warning">{w.ReasonName || w.ReasonCode}</span></td>
                    <td style={{ textAlign: 'right', color: '#dc2626', fontWeight: 700 }}>{fmtMoney(w.TotalCostValue || 0)}</td>
                    <td>{w.CreatedBy}</td>
                  </tr>
                ))}
                {wasteDocs.length === 0 && <tr><td colSpan={5} style={{ textAlign: 'center', padding: '1.2rem' }}>Chưa có phiếu hủy hàng nào.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {tab === 'STOCKTAKE' && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="card" style={{ padding: '0.85rem 1rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <div>
              <strong>Kiểm kê Đa dòng (Multi-Line Stocktake)</strong>
              <div className="text-muted" style={{ fontSize: '0.8rem' }}>Chụp toàn bộ tồn sổ sách tại thời điểm khóa sổ, nhập số đếm thực tế và tự động tính chênh lệch thất thoát.</div>
            </div>
            <button type="button" className="btn-primary" onClick={handleStartStocktake}>
              <Plus size={15} /> Tạo Phiên Kiểm kê mới
            </button>
          </div>

          {activeSession && (
            <div className="card" style={{ padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <h3 style={{ margin: 0 }}>Đang kiểm kê: {activeSession.header?.StocktakeCode}</h3>
                <button type="button" className="btn-primary" onClick={handlePostStocktake}>Chốt sổ &amp; Cân bằng kho</button>
              </div>
              <table className="data-table" style={{ width: '100%' }}>
                <thead>
                  <tr>
                    <th>SKU / Tên nguyên liệu</th>
                    <th>ĐVT</th>
                    <th style={{ textAlign: 'right' }}>Tồn sổ sách</th>
                    <th style={{ textAlign: 'right' }}>Tồn đếm thực tế</th>
                    <th style={{ textAlign: 'right' }}>Chênh lệch</th>
                  </tr>
                </thead>
                <tbody>
                  {activeSession.lines.map((l, idx) => {
                    const sysQty = Number(l.SystemQty ?? l.systemQty ?? 0);
                    const cntQty = Number(l.countedQty ?? 0);
                    const diff = Number((cntQty - sysQty).toFixed(3));
                    return (
                      <tr key={l.StocktakeLineId || idx}>
                        <td><strong>{l.ProductNameSnapshot || l.SKUCodeSnapshot}</strong></td>
                        <td>{l.StockUnitCodeSnapshot}</td>
                        <td style={{ textAlign: 'right' }}>{sysQty}</td>
                        <td style={{ textAlign: 'right' }}>
                          <input
                            type="number"
                            step="0.1"
                            className="form-input"
                            style={{ width: 110, textAlign: 'right' }}
                            value={l.countedQty}
                            onChange={(e) => {
                              const next = [...activeSession.lines];
                              next[idx] = { ...next[idx], countedQty: e.target.value };
                              setActiveSession({ ...activeSession, lines: next });
                            }}
                          />
                        </td>
                        <td style={{ textAlign: 'right', fontWeight: 700, color: diff < 0 ? '#dc2626' : diff > 0 ? '#16a34a' : 'inherit' }}>
                          {diff > 0 ? `+${diff}` : diff}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}

          <div className="card" style={{ overflowX: 'auto' }}>
            <table className="data-table" style={{ width: '100%' }}>
              <thead>
                <tr>
                  <th>Mã biên bản</th>
                  <th>Kho</th>
                  <th>Số mặt hàng</th>
                  <th>Mặt hàng lệch</th>
                  <th style={{ textAlign: 'right' }}>Giá trị chênh lệch</th>
                  <th>Trạng thái</th>
                </tr>
              </thead>
              <tbody>
                {stocktakes.map((s) => (
                  <tr key={s.StocktakeHeaderId}>
                    <td><strong>{s.StocktakeCode}</strong></td>
                    <td><code>{s.WarehouseCode}</code></td>
                    <td>{s.ItemCount}</td>
                    <td>{s.VarianceItemCount}</td>
                    <td style={{ textAlign: 'right', fontWeight: 700, color: Number(s.TotalVarianceValue || 0) < 0 ? '#dc2626' : '#16a34a' }}>
                      {fmtMoney(s.TotalVarianceValue || 0)}
                    </td>
                    <td><span className={`badge ${s.Status === 'POSTED' ? 'badge-success' : 'badge-warning'}`}>{s.Status}</span></td>
                  </tr>
                ))}
                {stocktakes.length === 0 && <tr><td colSpan={6} style={{ textAlign: 'center', padding: '1.2rem' }}>Chưa có phiên kiểm kê đa dòng nào.</td></tr>}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
