import { useCallback, useEffect, useState } from 'react';
import { Layers, RefreshCw, Search } from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

function CostLayersPage() {
  const { activeOrg } = useTenantAuth();
  const [search, setSearch] = useState('');
  const [warehouseRef, setWarehouseRef] = useState('');
  const [onlyOpen, setOnlyOpen] = useState(true);
  const [warehouses, setWarehouses] = useState([]);
  const [data, setData] = useState({ items: [], totalCount: 0, page: 1 });
  const [loading, setLoading] = useState(false);

  const loadLayers = useCallback(async () => {
    setLoading(true);
    try {
      const [res, whs] = await Promise.all([
        inventoryService.getCostLayers({ search, warehouseRef, onlyOpen, page: 1, pageSize: 50 }),
        inventoryService.getWarehouses(false).catch(() => []),
      ]);
      setData(res || { items: [], totalCount: 0, page: 1 });
      setWarehouses(Array.isArray(whs) ? whs : []);
    } catch {
      setData({ items: [], totalCount: 0, page: 1 });
    } finally {
      setLoading(false);
    }
  }, [search, warehouseRef, onlyOpen]);

  useEffect(() => {
    const t = setTimeout(() => { loadLayers(); }, 0);
    return () => clearTimeout(t);
  }, [loadLayers, activeOrg?.organizationId]);

  const totalRemainingValue = (data.items || []).reduce(
    (sum, r) => sum + Number(r.remainingValue ?? r.RemainingValue ?? 0),
    0
  );

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Lịch sử Giá vốn & Lớp Lô nhập (Cost Layers — FIFO / FEFO / Serial)</h1>
          <p>
            Truy vết minh bạch từng đợt nhập kho (VD: Lần A giá 10tr vs Lần B giá 12tr), số lượng tồn còn lại và chi phí mua hàng phân bổ (Landed Cost) ·{' '}
            <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <span className="badge badge-primary tabular">
            <Layers size={13} /> Giá trị lớp hiển thị: {formatVnd(totalRemainingValue)}
          </span>
          <button type="button" className="btn-outline" onClick={loadLayers} disabled={loading}>
            <RefreshCw size={15} /> Làm mới
          </button>
        </div>
      </div>

      <div className="card" style={{ marginBottom: '1rem', padding: '0.85rem 1rem', display: 'flex', flexWrap: 'wrap', gap: '0.6rem', alignItems: 'center' }}>
        <div style={{ position: 'relative' }}>
          <Search size={14} style={{ position: 'absolute', left: 10, top: 10, color: 'var(--text-muted)' }} />
          <input
            type="text"
            className="table-input"
            style={{ paddingLeft: 30, minWidth: 240 }}
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Tìm Mã phiếu GRN / SKU / Lot / Serial..."
          />
        </div>
        <select className="table-input" value={warehouseRef} onChange={(e) => setWarehouseRef(e.target.value)}>
          <option value="">Tất cả kho</option>
          {warehouses.map((w) => {
            const code = w.warehouseCode ?? w.WarehouseCode;
            return <option key={code} value={code}>{code} — {w.warehouseName ?? w.WarehouseName}</option>;
          })}
        </select>
        <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', fontSize: '0.84rem', cursor: 'pointer' }}>
          <input type="checkbox" checked={onlyOpen} onChange={(e) => setOnlyOpen(e.target.checked)} />
          Chỉ hiển thị lớp còn tồn (RemainingQty &gt; 0)
        </label>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>Chứng từ nhập</th>
              <th>Kho</th>
              <th>SKU / Sản phẩm</th>
              <th>Nguồn / Lô / Serial</th>
              <th className="num-cell">SL nhập</th>
              <th className="num-cell">SL còn lại</th>
              <th className="num-cell">Giá gốc + Landed</th>
              <th className="num-cell">Giá trị còn lại</th>
              <th>Ngày nhập</th>
            </tr>
          </thead>
          <tbody>
            {(data.items || []).length === 0 ? (
              <tr>
                <td colSpan={9} className="text-muted" style={{ textAlign: 'center', padding: '2rem' }}>
                  {loading ? 'Đang tải danh sách lớp giá vốn...' : 'Chưa có lớp giá vốn khớp bộ lọc.'}
                </td>
              </tr>
            ) : (
              data.items.map((row) => {
                const id = row.costLayerId ?? row.CostLayerId;
                const rem = Number(row.remainingQty ?? row.RemainingQty ?? 0);
                const init = Number(row.initialQty ?? row.InitialQty ?? 0);
                const eff = Number(row.effectiveUnitCost ?? row.EffectiveUnitCost ?? 0);
                const landed = Number(row.landedCostPerUnit ?? row.LandedCostPerUnit ?? 0);
                const remVal = Number(row.remainingValue ?? row.RemainingValue ?? 0);
                const lot = row.lotNumber ?? row.LotNumber;
                const serial = row.serialNo ?? row.SerialNo;
                const recAt = row.receivedAtUtc ?? row.ReceivedAtUtc;
                return (
                  <tr key={id}>
                    <td><code>{row.sourceDocumentNo ?? row.SourceDocumentNo}</code></td>
                    <td><span className="badge badge-neutral">{row.warehouseRef ?? row.WarehouseRef}</span></td>
                    <td>
                      <strong style={{ display: 'block', fontSize: '0.85rem' }}>{row.productName ?? row.ProductName}</strong>
                      <small className="text-muted"><code>{row.skuCode ?? row.SkuCode}</code></small>
                    </td>
                    <td>
                      <span className="badge badge-primary">{row.sourceType ?? row.SourceType}</span>
                      {(lot || serial) && (
                        <small className="text-muted" style={{ display: 'block', marginTop: 2 }}>
                          {lot ? `Lot: ${lot}` : ''}{serial ? ` · SN: ${serial}` : ''}
                        </small>
                      )}
                    </td>
                    <td className="num-cell tabular">{init.toLocaleString('vi-VN')}</td>
                    <td className="num-cell tabular">
                      <strong style={{ color: rem > 0 ? 'var(--primary)' : 'var(--text-muted)' }}>
                        {rem.toLocaleString('vi-VN')}
                      </strong>
                    </td>
                    <td className="num-cell tabular">
                      <strong>{formatVnd(eff)}</strong>
                      {landed > 0 && <small className="text-muted" style={{ display: 'block' }}>+{formatVnd(landed)} phí</small>}
                    </td>
                    <td className="num-cell tabular"><strong>{formatVnd(remVal)}</strong></td>
                    <td className="text-muted" style={{ fontSize: '0.8rem' }}>
                      {recAt ? new Date(recAt).toLocaleDateString('vi-VN') : '—'}
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default CostLayersPage;
