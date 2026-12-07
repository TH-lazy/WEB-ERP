import { useCallback, useEffect, useState } from 'react';
import { AlertTriangle, Clock, Package, RefreshCw, TrendingUp } from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { formatVnd } from '../../../data/multiIndustrySeed';

function InventoryReport() {
  const { activeOrg } = useTenantAuth();
  const [valuation, setValuation] = useState({ warehouses: [], topSkus: [] });
  const [fefoLots, setFefoLots] = useState([]);
  const [loading, setLoading] = useState(false);
  const [loadError, setLoadError] = useState('');

  const loadReport = useCallback(async () => {
    setLoading(true);
    setLoadError('');
    try {
      const [valRes, lotsRes] = await Promise.allSettled([
        inventoryService.getValuationReport(),
        inventoryService.getFefoLots('', 3650),
      ]);
      const errors = [];
      if (valRes.status === 'fulfilled') {
        const val = valRes.value;
        setValuation({
          warehouses: Array.isArray(val?.warehouses) ? val.warehouses.filter(Boolean) : [],
          topSkus: Array.isArray(val?.topSkus) ? val.topSkus.filter(Boolean) : [],
        });
      } else {
        errors.push(`Định giá tồn kho: ${valRes.reason?.message || 'Lỗi kết nối'}`);
      }
      if (lotsRes.status === 'fulfilled') {
        setFefoLots(Array.isArray(lotsRes.value) ? lotsRes.value.filter(Boolean) : []);
      } else {
        errors.push(`Sổ lô FEFO: ${lotsRes.reason?.message || 'Lỗi kết nối'}`);
      }
      if (errors.length > 0) setLoadError(errors.join(' · '));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadReport(); }, 0);
    return () => clearTimeout(t);
  }, [loadReport, activeOrg?.organizationId]);

  const totalValue = valuation.warehouses.reduce((s, w) => s + Number(w.totalInventoryValue ?? w.TotalInventoryValue ?? 0), 0);
  const totalQty = valuation.warehouses.reduce((s, w) => s + Number(w.totalQtyOnHand ?? w.TotalQtyOnHand ?? 0), 0);
  const lowSkuCount = valuation.warehouses.reduce((s, w) => s + Number(w.lowStockSkuCount ?? w.LowStockSkuCount ?? 0), 0);

  return (
    <div className="page-container">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Báo cáo Định giá Tồn kho (MWAC) & Theo dõi Lô FEFO</h1>
          <p>Dữ liệu trực tiếp từ <code>inv.usp_Report_InventoryValuation</code> và <code>inv.usp_Lot_GetFefoCandidates</code> của <strong>{activeOrg?.organizationCode}</strong>.</p>
        </div>
        <div className="header-buttons">
          <button type="button" className="btn-outline" disabled={loading} onClick={loadReport}><RefreshCw size={15} /> {loading ? 'Đang tải...' : 'Làm mới'}</button>
        </div>
      </div>

      {loadError && (
        <div className="card" style={{ marginBottom: '1rem', padding: '0.75rem 1rem', borderLeft: '4px solid var(--error)', color: 'var(--error)' }}>
          Không thể tải đầy đủ báo cáo tồn kho: {loadError}
        </div>
      )}

      <div className="stats-grid">
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng giá trị tồn kho (MWAC)</span><span className="stat-icon"><TrendingUp size={18} /></span></div>
          <strong className="stat-value">{formatVnd(totalValue)}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">Tổng số lượng thực tồn</span><span className="stat-icon"><Package size={18} /></span></div>
          <strong className="stat-value">{totalQty.toLocaleString('vi-VN')}</strong>
        </div>
        <div className="card stat-card">
          <div className="stat-header"><span className="stat-title">SKU tồn thấp (≤ 10)</span><span className="stat-icon" style={{ background: 'var(--warning-soft)', color: 'var(--warning)' }}><AlertTriangle size={18} /></span></div>
          <strong className="stat-value">{lowSkuCount} SKU</strong>
        </div>
      </div>

      <div className="card table-container" style={{ marginBottom: '1.25rem' }}>
        <div className="table-header"><h3>Định giá Tồn kho theo từng Kho vật lý</h3></div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Kho hàng</th>
              <th className="num-cell">Số SKU</th>
              <th className="num-cell">Thực tồn</th>
              <th className="num-cell">Đang giữ chỗ</th>
              <th className="num-cell">Đang chuyển kho</th>
              <th className="num-cell">Giá trị tồn (₫)</th>
            </tr>
          </thead>
          <tbody>
            {valuation.warehouses.map((w, idx) => (
              <tr key={w.warehouseId || w.WarehouseId || idx}>
                <td><strong>{w.warehouseName || w.WarehouseName}</strong> <code>({w.warehouseCode || w.WarehouseCode})</code></td>
                <td className="num-cell tabular">{w.skuCount ?? w.SkuCount ?? 0}</td>
                <td className="num-cell tabular">{Number(w.totalQtyOnHand ?? w.TotalQtyOnHand ?? 0).toLocaleString('vi-VN')}</td>
                <td className="num-cell tabular">{Number(w.totalQtyReserved ?? w.TotalQtyReserved ?? 0).toLocaleString('vi-VN')}</td>
                <td className="num-cell tabular">{Number(w.totalQtyInTransit ?? w.TotalQtyInTransit ?? 0).toLocaleString('vi-VN')}</td>
                <td className="num-cell tabular"><strong>{formatVnd(w.totalInventoryValue ?? w.TotalInventoryValue ?? 0)}</strong></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="card table-container" style={{ marginBottom: '1.25rem' }}>
        <div className="table-header"><h3><Clock size={16} /> Sổ Lô hàng & Hạn sử dụng ưu tiên xuất FEFO ({fefoLots.length} lô)</h3></div>
        <table className="data-table">
          <thead>
            <tr>
              <th>Số Lô (Lot)</th>
              <th>Sản phẩm</th>
              <th>Kho</th>
              <th>Ngày hết hạn (HSD)</th>
              <th className="num-cell">Còn lại (Ngày)</th>
              <th className="num-cell">Tồn lô</th>
            </tr>
          </thead>
          <tbody>
            {fefoLots.length === 0 ? (
              <tr><td colSpan={6} className="text-muted" style={{ textAlign: 'center', padding: '1.25rem' }}>Cửa hàng này không có lô hàng theo dõi hạn sử dụng FEFO.</td></tr>
            ) : (
              fefoLots.map((l) => {
                const daysLeft = Number(l.daysRemaining ?? l.DaysRemaining ?? 0);
                return (
                  <tr key={l.lotId || l.LotId}>
                    <td><code>{l.lotNumber || l.LotNumber}</code></td>
                    <td><strong>{l.productName || l.ProductName}</strong> <span className="text-muted">({l.skuCode || l.SkuCode})</span></td>
                    <td><code>{l.warehouseCode || l.WarehouseCode}</code></td>
                    <td>{String(l.expiryDate || l.ExpiryDate || '').slice(0, 10)}</td>
                    <td className="num-cell tabular">
                      <span className={`badge ${daysLeft <= 60 ? 'badge-warning' : 'badge-success'}`}>{daysLeft} ngày</span>
                    </td>
                    <td className="num-cell tabular"><strong>{l.qtyOnHand ?? l.QtyOnHand}</strong></td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      <div className="card table-container">
        <div className="table-header"><h3>Top 20 SKU có Giá trị Tồn kho cao nhất</h3></div>
        <table className="data-table">
          <thead>
            <tr>
              <th>SKU</th>
              <th>Sản phẩm</th>
              <th>Kho</th>
              <th className="num-cell">Thực tồn</th>
              <th className="num-cell">Giá vốn MWAC</th>
              <th className="num-cell">Tổng giá trị</th>
            </tr>
          </thead>
          <tbody>
            {valuation.topSkus.map((sku, idx) => (
              <tr key={`${sku.skuCode || sku.SkuCode}-${idx}`}>
                <td><code>{sku.skuCode || sku.SkuCode}</code></td>
                <td><strong>{sku.productName || sku.ProductName}</strong></td>
                <td><code>{sku.warehouseCode || sku.WarehouseCode}</code></td>
                <td className="num-cell tabular">{sku.qtyOnHand ?? sku.QtyOnHand}</td>
                <td className="num-cell tabular">{formatVnd(sku.avgCost ?? sku.AvgCost ?? 0)}</td>
                <td className="num-cell tabular"><strong>{formatVnd(sku.stockValue ?? sku.StockValue ?? 0)}</strong></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export default InventoryReport;
