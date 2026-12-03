import { useCallback, useEffect, useMemo, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { AlertCircle, CheckCircle, Download, FileText, MapPin, Package, Plus, RefreshCw, Search, X } from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import Pagination from '../../../components/Pagination';
import './StockList.css';

function computeStatus(available) {
  if (available <= 5) return 'Cần nhập gấp';
  if (available <= 20) return 'Sắp chạm ngưỡng';
  return 'An toàn';
}

function mapApiBalance(row, index) {
  const qtyOnHand = Number(row.qtyOnHand ?? 0);
  const qtyReserved = Number(row.qtyReserved ?? 0);
  const qtyAvailable = Number(row.qtyAvailable ?? qtyOnHand - qtyReserved);

  return {
    id: `${row.warehouseRef || 'WH'}-${row.variantRef || index}-${row.locationCode || 'LOC'}`,
    variantRef: row.variantRef || row.VariantRef || '',
    name: row.variantNameSnapshot || row.productNameSnapshot || row.skuCode || 'Sản phẩm chưa định danh',
    sku: row.skuCode || '-',
    warehouse: row.warehouseRef || '-',
    location: row.locationCode || '-',
    qtyOnHand,
    qtyReserved,
    qtyAvailable,
    unit: row.stockUnitCodeSnapshot || 'PCS',
  };
}

function StockList() {
  const navigate = useNavigate();
  const { activeOrg, activeOrgId } = useTenantAuth();

  const [rows, setRows] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [page, setPage] = useState(1);
  const [pageSize, setPageSize] = useState(20);
  const [dataSource, setDataSource] = useState('loading');
  const [searchTerm, setSearchTerm] = useState('');
  const [warehouseFilter, setWarehouseFilter] = useState('ALL');
  const [lowStockOnly, setLowStockOnly] = useState(false);
  const [sortBy, setSortBy] = useState('sku_asc');
  const [loading, setLoading] = useState(false);

  // Gán / chuyển vị trí kệ cho từng SKU
  const [allLocations, setAllLocations] = useState([]);
  const [allWarehouses, setAllWarehouses] = useState([]);
  const [moveModal, setMoveModal] = useState(null);
  const [moveFeedback, setMoveFeedback] = useState(null);
  const [movingBin, setMovingBin] = useState(false);

  const loadBinMeta = useCallback(async () => {
    try {
      const [whs, locs] = await Promise.all([
        inventoryService.getWarehouses(false),
        inventoryService.getStorageLocations('', false),
      ]);
      setAllWarehouses(Array.isArray(whs) ? whs : []);
      setAllLocations(Array.isArray(locs) ? locs : []);
    } catch {
      setAllWarehouses([]);
      setAllLocations([]);
    }
  }, []);

  useEffect(() => {
    loadBinMeta();
  }, [loadBinMeta, activeOrgId]);

  const openMoveBinModal = (item) => {
    const matchedWh = allWarehouses.find(
      (w) => (w.warehouseCode || w.WarehouseCode) === item.warehouse
    );
    const whId = matchedWh?.warehouseId || matchedWh?.WarehouseId || '';
    const whBins = allLocations.filter((l) => l.warehouseId === whId || l.warehouseCode === item.warehouse);
    const currentLoc = whBins.find((l) => l.locationCode === item.location);
    setMoveFeedback(null);
    setMoveModal({
      item,
      warehouseId: whId,
      fromLocationId: currentLoc?.locationId || null,
      targetLocationId: '',
      moveQty: item.qtyAvailable > 0 ? item.qtyAvailable : item.qtyOnHand,
      bins: whBins,
    });
  };

  const handleConfirmMoveBin = async (e) => {
    e.preventDefault();
    if (!moveModal?.warehouseId || !moveModal?.targetLocationId || !moveModal?.item?.variantRef) return;
    setMovingBin(true);
    setMoveFeedback(null);
    try {
      const res = await inventoryService.assignStockLocation({
        warehouseId: moveModal.warehouseId,
        variantRef: moveModal.item.variantRef,
        fromLocationId: moveModal.fromLocationId || null,
        targetLocationId: moveModal.targetLocationId,
        moveQty: Number(moveModal.moveQty) || undefined,
      });
      setMoveFeedback({
        type: 'success',
        text: `Đã cập nhật vị trí SKU ${moveModal.item.sku} sang kệ ${res?.targetLocationCode || ''} (${res?.movedQty ?? moveModal.moveQty} ${moveModal.item.unit}).`,
      });
      setMoveModal(null);
      await loadBalances();
    } catch (err) {
      setMoveFeedback({ type: 'error', text: err.message || 'Không thể cập nhật vị trí kệ.' });
    } finally {
      setMovingBin(false);
    }
  };

  const loadBalances = useCallback(async () => {
    setLoading(true);
    try {
      const paged = await inventoryService.getBalancesPaged({
        search: searchTerm.trim() || undefined,
        warehouseRef: warehouseFilter !== 'ALL' ? warehouseFilter : undefined,
        lowStockOnly: lowStockOnly ? 'true' : undefined,
        lowThreshold: 20,
        sortBy,
        page,
        pageSize,
      });
      const items = Array.isArray(paged?.items) ? paged.items.map(mapApiBalance) : [];
      setRows(items);
      setTotalCount(Number(paged?.totalCount ?? items.length));
      setDataSource('live');
    } catch {
      setRows([]);
      setTotalCount(0);
      setDataSource('error');
    } finally {
      setLoading(false);
    }
  }, [searchTerm, warehouseFilter, lowStockOnly, sortBy, page, pageSize]);

  useEffect(() => {
    const t = setTimeout(() => {
      loadBalances();
    }, 180);
    return () => clearTimeout(t);
  }, [loadBalances, activeOrgId]);

  const warehouses = useMemo(() => {
    const fromOrg = (activeOrg?.showrooms || []).map((s) => s.code);
    const fromRows = rows.map((r) => r.warehouse);
    return Array.from(new Set([...fromOrg, ...fromRows].filter((w) => w && w !== '-')));
  }, [activeOrg, rows]);

  const getStatusBadge = (status) => {
    if (status === 'An toàn') return <span className="badge badge-success">{status}</span>;
    if (status === 'Sắp chạm ngưỡng') return <span className="badge badge-warning">{status}</span>;
    return <span className="badge badge-error">{status}</span>;
  };

  return (
    <div className="inventory-balances">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Sổ Số dư Tồn kho Thời gian thực</h1>
          <p>
            Đối chiếu tồn thực tế (<code>OnHand</code>), tồn đang giữ chỗ (<code>Reserved</code>) và khả dụng (<code>Available</code>) — Phân trang Server-side theo <strong>{activeOrg?.organizationCode}</strong>.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${dataSource === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {dataSource === 'live' ? 'Live Inventory Paged API (:5165)' : 'Dữ liệu mẫu V3'}
          </span>
          <button type="button" className="btn-outline" onClick={loadBalances} disabled={loading}>
            <RefreshCw size={15} /> {loading ? 'Đang tải...' : 'Làm mới'}
          </button>
          <button type="button" className="btn-outline">
            <Download size={16} /> Xuất Excel
          </button>
          <button type="button" className="btn-primary" onClick={() => navigate('/admin/inventory/adjustment')}>
            <Plus size={16} /> Lập phiếu kiểm kê
          </button>
        </div>
      </div>

      {moveFeedback && (
        <div className={`alert-banner ${moveFeedback.type}`} style={{ marginBottom: '0.85rem' }}>
          {moveFeedback.type === 'success' ? <CheckCircle size={16} /> : <AlertCircle size={16} />}
          <span>{moveFeedback.text}</span>
        </div>
      )}

      <div className="stock-kpi-strip">
        <div className="card stat-card">
          <span className="stat-title">Tổng dòng vị trí lưu kho</span>
          <strong className="stat-value">{totalCount.toLocaleString('vi-VN')}</strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Tồn thực tế (trang hiện tại)</span>
          <strong className="stat-value">{rows.reduce((s, x) => s + x.qtyOnHand, 0).toLocaleString('vi-VN')}</strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Đang giữ chỗ (trang hiện tại)</span>
          <strong className="stat-value text-warning">{rows.reduce((s, x) => s + x.qtyReserved, 0).toLocaleString('vi-VN')}</strong>
        </div>
        <div className="card stat-card">
          <span className="stat-title">Chạm cảnh báo ≤ 20 (trang này)</span>
          <strong className="stat-value text-error">{rows.filter((x) => x.qtyAvailable <= 20).length}</strong>
        </div>
      </div>

      <div className="card table-filters">
        <div className="search-box">
          <Search size={17} />
          <input
            type="text"
            value={searchTerm}
            onChange={(e) => {
              setSearchTerm(e.target.value);
              setPage(1);
            }}
            placeholder="Tìm theo tên hàng hóa, mã SKU hoặc mã kệ..."
          />
        </div>
        <div className="filter-actions" style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', alignItems: 'center' }}>
          <select
            className="filter-select"
            value={warehouseFilter}
            onChange={(e) => {
              setWarehouseFilter(e.target.value);
              setPage(1);
            }}
          >
            <option value="ALL">Tất cả kho ({warehouses.length})</option>
            {warehouses.map((wh) => (
              <option key={wh} value={wh}>{wh}</option>
            ))}
          </select>

          <select
            className="filter-select"
            value={sortBy}
            onChange={(e) => {
              setSortBy(e.target.value);
              setPage(1);
            }}
          >
            <option value="sku_asc">Sắp xếp: Mã SKU (A→Z)</option>
            <option value="qty_asc">Tồn khả dụng: Thấp → Cao</option>
            <option value="qty_desc">Tồn khả dụng: Cao → Thấp</option>
            <option value="cost_desc">Giá vốn MWAC: Cao → Thấp</option>
          </select>

          <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.35rem', fontSize: '0.84rem', cursor: 'pointer' }}>
            <input
              type="checkbox"
              checked={lowStockOnly}
              onChange={(e) => {
                setLowStockOnly(e.target.checked);
                setPage(1);
              }}
            />
            Chỉ tồn thấp (≤ 20)
          </label>
        </div>
      </div>

      <div className="card table-container">
        <table className="data-table">
          <thead>
            <tr>
              <th>Sản phẩm / Biến thể</th>
              <th>Mã SKU</th>
              <th>Kho / Vị trí kệ</th>
              <th className="num-cell">Tồn thực tế</th>
              <th className="num-cell">Giữ chỗ</th>
              <th className="num-cell">Khả dụng</th>
              <th>ĐVT</th>
              <th>Trạng thái</th>
              <th>Thẻ kho</th>
            </tr>
          </thead>
          <tbody>
            {loading ? (
              <tr>
                <td colSpan={9} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                  Đang tải trang {page} dữ liệu tồn kho...
                </td>
              </tr>
            ) : rows.length === 0 ? (
              <tr>
                <td colSpan={9} style={{ textAlign: 'center', padding: '2rem' }} className="text-muted">
                  Không có dòng tồn kho nào khớp với bộ lọc hiện tại.
                </td>
              </tr>
            ) : (
              rows.map((item) => {
                const status = computeStatus(item.qtyAvailable);
                return (
                  <tr key={item.id}>
                    <td>
                      <div className="product-cell">
                        <div className="product-img-sm"><Package size={16} /></div>
                        <strong>{item.name}</strong>
                      </div>
                    </td>
                    <td><code className="sku-code">{item.sku}</code></td>
                    <td><code>{item.warehouse}</code> · <span className="text-muted">{item.location}</span></td>
                    <td className="num-cell"><span className="qty-value">{item.qtyOnHand.toLocaleString('vi-VN')}</span></td>
                    <td className="num-cell tabular text-warning">{item.qtyReserved.toLocaleString('vi-VN')}</td>
                    <td className="num-cell tabular"><strong className="text-success">{item.qtyAvailable.toLocaleString('vi-VN')}</strong></td>
                    <td><code>{item.unit}</code></td>
                    <td>{getStatusBadge(status)}</td>
                    <td>
                      <div style={{ display: 'inline-flex', gap: 4 }}>
                        <button
                          type="button"
                          className="btn-icon-sm"
                          title="Gán / Chuyển vị trí kệ trong kho"
                          onClick={() => openMoveBinModal(item)}
                        >
                          <MapPin size={14} />
                        </button>
                        <button type="button" className="btn-icon-sm" title="Xem sổ thẻ kho">
                          <FileText size={14} />
                        </button>
                      </div>
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>

        <Pagination
          page={page}
          pageSize={pageSize}
          totalCount={totalCount}
          onPageChange={setPage}
          onPageSizeChange={(next) => {
            setPageSize(next);
            setPage(1);
          }}
          itemLabel="dòng tồn kho"
        />
      </div>

      {moveModal && (
        <div className="modal-overlay" style={{ position: 'fixed', inset: 0, background: 'rgba(15,23,42,0.55)', display: 'flex', alignItems: 'center', justifyContent: 'center', zIndex: 1000, padding: 16 }}>
          <div className="card" style={{ width: '100%', maxWidth: 480, padding: 20 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
              <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
                <MapPin size={18} className="text-primary" /> Gán / Chuyển vị trí kệ lưu kho
              </h3>
              <button type="button" className="btn-icon-sm" onClick={() => setMoveModal(null)}><X size={15} /></button>
            </div>
            <div className="surface-muted" style={{ padding: '0.7rem', borderRadius: 8, marginBottom: 12, fontSize: '0.83rem' }}>
              <div><strong>{moveModal.item.name}</strong></div>
              <div className="text-muted">
                SKU: <code>{moveModal.item.sku}</code> · Kho: <code>{moveModal.item.warehouse}</code> · Vị trí hiện tại: <strong>{moveModal.item.location}</strong>
              </div>
            </div>
            <form onSubmit={handleConfirmMoveBin} style={{ display: 'grid', gap: 12 }}>
              <div className="input-field">
                <label>Chọn vị trí kệ đích trong kho {moveModal.item.warehouse} *</label>
                <select
                  required
                  value={moveModal.targetLocationId}
                  onChange={(e) => setMoveModal({ ...moveModal, targetLocationId: e.target.value })}
                >
                  <option value="">-- Chọn vị trí kệ / ngăn --</option>
                  {moveModal.bins.map((b) => (
                    <option key={b.locationId} value={b.locationId}>
                      {b.locationCode} — {b.locationName} ({b.locationType})
                    </option>
                  ))}
                </select>
                {moveModal.bins.length === 0 && (
                  <small className="text-warning">
                    Kho này chưa khai báo sơ đồ vị trí kệ. Hãy vào mục Kho hàng → Sơ đồ vị trí kệ để tạo trước.
                  </small>
                )}
              </div>
              <div className="input-field">
                <label>Số lượng chuyển sang kệ mới (Khả dụng: {moveModal.item.qtyAvailable})</label>
                <input
                  type="number"
                  min="0.001"
                  step="0.001"
                  max={moveModal.item.qtyOnHand}
                  value={moveModal.moveQty}
                  onChange={(e) => setMoveModal({ ...moveModal, moveQty: e.target.value })}
                />
              </div>
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 8 }}>
                <button type="button" className="btn-outline" onClick={() => setMoveModal(null)}>Hủy</button>
                <button type="submit" className="btn-primary" disabled={movingBin || !moveModal.targetLocationId}>
                  {movingBin ? 'Đang cập nhật...' : 'Xác nhận chuyển vị trí'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export default StockList;
