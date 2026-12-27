import { useEffect, useState } from 'react';
import { CloudOff, CloudUpload, PackageSearch, QrCode, Smartphone, Trash2, Wifi, WifiOff } from 'lucide-react';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { catalogService } from '../../../services/catalogService';
import { inventoryService } from '../../../services/inventoryService';
import { safeStorageGetJson, safeStorageSet } from '../../../utils/safeStorage';
import { syncHandheldQueue } from './handheldSyncQueue';

const OFFLINE_QUEUE_KEY = 'erp_elite_handheld_offline_queue_v1';

function readQueue() {
  const parsed = safeStorageGetJson(OFFLINE_QUEUE_KEY, []);
  if (!Array.isArray(parsed)) return [];
  return parsed.filter((item) => item && typeof item === 'object' && typeof item.sku === 'string');
}

function HandheldScannerPage() {
  const { activeOrg } = useTenantAuth();
  const [online, setOnline] = useState(() => (typeof navigator !== 'undefined' ? navigator.onLine : true));
  const [scanInput, setScanInput] = useState('');
  const [scannedProduct, setScannedProduct] = useState(null);
  const [countedQty, setCountedQty] = useState(1);
  const [note, setNote] = useState('');
  const [warehouses, setWarehouses] = useState([]);
  const [selectedWarehouseId, setSelectedWarehouseId] = useState('');
  const [queue, setQueue] = useState(readQueue);
  const [statusMsg, setStatusMsg] = useState('');
  const [syncing, setSyncing] = useState(false);

  useEffect(() => {
    let active = true;
    inventoryService.getWarehouses()
      .then((list) => {
        if (!active || !Array.isArray(list)) return;
        setWarehouses(list);
        if (list.length > 0 && !selectedWarehouseId) {
          setSelectedWarehouseId(list[0].warehouseId || list[0].WarehouseId || '');
        }
      })
      .catch(() => {});
    return () => { active = false; };
  }, [selectedWarehouseId]);

  useEffect(() => {
    const onOnline = () => setOnline(true);
    const onOffline = () => setOnline(false);
    window.addEventListener('online', onOnline);
    window.addEventListener('offline', onOffline);
    try {
      if (typeof navigator !== 'undefined' && 'serviceWorker' in navigator && navigator.serviceWorker) {
        navigator.serviceWorker.register('/sw.js').catch((err) => {
          console.warn('[Handheld] Service Worker registration failed:', err?.message || err);
        });
      }
    } catch (err) {
      console.warn('[Handheld] Service Worker unavailable:', err?.message || err);
    }
    return () => {
      window.removeEventListener('online', onOnline);
      window.removeEventListener('offline', onOffline);
    };
  }, []);

  const persistQueue = (next) => {
    const safeNext = Array.isArray(next) ? next : [];
    setQueue(safeNext);
    const ok = safeStorageSet(OFFLINE_QUEUE_KEY, JSON.stringify(safeNext));
    if (!ok) {
      setStatusMsg('Cảnh báo: Bộ nhớ trình duyệt (localStorage) đầy hoặc bị chặn — dữ liệu chỉ lưu tạm trên RAM.');
    }
    return ok;
  };

  const handleLookup = async (e) => {
    e.preventDefault();
    const code = scanInput.trim();
    if (!code) return;
    setStatusMsg('');
    setScannedProduct(null);
    if (!online) {
      setScannedProduct({ sku: code, productName: `Mã quét Offline (${code})`, price: 0, offline: true });
      setStatusMsg('Đang ở chế độ Offline — bạn vẫn có thể ghi nhận vào hàng đợi cục bộ để đồng bộ sau.');
      return;
    }
    try {
      const res = await catalogService.getProductsPaged({
        organizationId: activeOrg?.organizationId,
        search: code,
        page: 1,
        pageSize: 1,
      });
      const rawItems = res?.items || res?.data?.items || (Array.isArray(res) ? res : []);
      const items = Array.isArray(rawItems) ? rawItems.filter((it) => it && typeof it === 'object') : [];
      if (items.length > 0) {
        const p = items[0];
        setScannedProduct({
          sku: p.sku || p.productCode || code,
          productName: p.productName || p.name || code,
          price: Number(p.price || p.unitPrice || p.minPrice || 0),
          variantId: p.defaultVariantId || p.variantId || p.productId,
        });
      } else {
        setScannedProduct({ sku: code, productName: `SKU / IMEI: ${code}`, price: 0 });
        setStatusMsg('Không thấy trong danh mục online — cho phép ghi nhận mã quét vào hàng đợi kiểm kê.');
      }
    } catch (err) {
      setScannedProduct({ sku: code, productName: `Mã quét dự phòng (${code})`, price: 0, offline: true });
      const reason = err?.status ? `HTTP ${err.status}: ${err.message}` : (err?.message || 'Mất kết nối API');
      setStatusMsg(`Tra cứu trực tuyến gặp lỗi (${reason}) — đã chuyển sang chế độ lưu đệm Offline-First.`);
    }
  };

  const handleEnqueue = () => {
    const sku = scannedProduct?.sku || scanInput.trim();
    if (!sku) return;
    const matchedWh = warehouses.find((w) => (w.warehouseId || w.WarehouseId) === selectedWarehouseId);
    const idempotencyKey = typeof crypto !== 'undefined' && crypto.randomUUID
      ? crypto.randomUUID()
      : `${Date.now().toString(16).padStart(8, '0')}-0000-4000-8000-${Math.random().toString(16).slice(2, 14).padEnd(12, '0')}`;
    const item = {
      clientMutationId: `HH-${Date.now()}`,
      idempotencyKey,
      organizationId: activeOrg?.organizationId,
      warehouseId: selectedWarehouseId || null,
      warehouseRef: matchedWh?.warehouseCode || matchedWh?.WarehouseCode || 'HCM-MAIN',
      variantId: scannedProduct?.variantId || null,
      sku,
      productName: scannedProduct?.productName || sku,
      countedQty: Number(countedQty || 1),
      note: note.trim() || 'Kiểm đếm Handheld PWA',
      capturedAt: new Date().toISOString(),
      synced: false,
    };
    const saved = persistQueue([item, ...queue]);
    setScanInput('');
    setScannedProduct(null);
    setCountedQty(1);
    setNote('');
    if (saved) {
      setStatusMsg(`Đã lưu phiếu quét ${sku} (SL: ${item.countedQty}) vào hàng đợi cục bộ.`);
    }
  };

  const handleSyncAll = async () => {
    const pending = queue.filter((q) => !q.synced);
    if (pending.length === 0 || syncing) return;
    setSyncing(true);
    setStatusMsg('');
    try {
      const { queue: updated, syncedCount, lastError } = await syncHandheldQueue(
        queue,
        (payload) => inventoryService.submitHandheldCounts(payload)
      );
      persistQueue(updated);
      setStatusMsg(
        syncedCount > 0
          ? `Đã đồng bộ thành công ${syncedCount} phiếu từ hàng đợi Offline lên máy chủ kho (POST idempotent).${lastError ? ` (Dừng sớm do: ${lastError})` : ''}`
          : `Chưa thể đồng bộ (${lastError || 'máy chủ không phản hồi'}). Toàn bộ phiếu chưa đồng bộ vẫn được giữ an toàn trên thiết bị.`
      );
    } finally {
      setSyncing(false);
    }
  };

  const pendingCount = queue.filter((q) => !q.synced).length;

  return (
    <div className="page-container" style={{ maxWidth: 680, margin: '0 auto' }}>
      <div className="card" style={{ padding: '1rem', marginBottom: '1rem', display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
        <div>
          <h2 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: '0.45rem', fontSize: '1.15rem' }}>
            <Smartphone size={20} /> ERP Handheld PWA (Offline-First)
          </h2>
          <small className="text-muted">Quét Barcode / SKU / IMEI kiểm kê tại kệ &amp; bán hàng không gián đoạn khi mất mạng</small>
        </div>
        <span className={`badge ${online ? 'badge-success' : 'badge-warning'}`} style={{ display: 'inline-flex', alignItems: 'center', gap: '0.3rem' }}>
          {online ? <Wifi size={14} /> : <WifiOff size={14} />}
          {online ? 'Online' : 'Offline Mode'}
        </span>
      </div>

      {statusMsg && <div className="alert alert-info" style={{ marginBottom: '0.85rem' }}>{statusMsg}</div>}

      <div className="card" style={{ padding: '1rem', marginBottom: '1rem' }}>
        {warehouses.length > 0 && (
          <div style={{ marginBottom: '0.65rem' }}>
            <label style={{ fontSize: '0.82rem', fontWeight: 600, display: 'block', marginBottom: '0.25rem' }}>Kho kiểm kê</label>
            <select className="form-control" value={selectedWarehouseId} onChange={(e) => setSelectedWarehouseId(e.target.value)}>
              {warehouses.map((w) => {
                const wid = w.warehouseId || w.WarehouseId;
                const code = w.warehouseCode || w.WarehouseCode;
                const name = w.warehouseName || w.WarehouseName || code;
                return <option key={wid} value={wid}>{code} — {name}</option>;
              })}
            </select>
          </div>
        )}
        <form onSubmit={handleLookup} style={{ display: 'flex', gap: '0.5rem', marginBottom: '0.85rem' }}>
          <input
            className="form-control"
            value={scanInput}
            onChange={(e) => setScanInput(e.target.value)}
            placeholder="Quét hoặc nhập mã Barcode / SKU / IMEI..."
            autoFocus
          />
          <button type="submit" className="btn-primary" style={{ whiteSpace: 'nowrap' }}>
            <QrCode size={16} /> Tra cứu
          </button>
        </form>

        {scannedProduct && (
          <div style={{ padding: '0.85rem', borderRadius: 10, border: '1px solid var(--border-color, #cbd5e1)', marginBottom: '0.75rem' }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', fontWeight: 700, marginBottom: '0.35rem' }}>
              <PackageSearch size={17} /> {scannedProduct.productName}
            </div>
            <div className="text-muted" style={{ fontSize: '0.85rem', marginBottom: '0.65rem' }}>
              Mã: <code>{scannedProduct.sku}</code>
              {scannedProduct.price > 0 && ` · Giá niêm yết: ${Number(scannedProduct.price).toLocaleString('vi-VN')} ₫`}
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: '120px 1fr', gap: '0.5rem', marginBottom: '0.65rem' }}>
              <input className="form-control" type="number" min="1" value={countedQty} onChange={(e) => setCountedQty(e.target.value)} />
              <input className="form-control" placeholder="Ghi chú kệ / lô / tình trạng" value={note} onChange={(e) => setNote(e.target.value)} />
            </div>
            <button type="button" className="btn-primary" style={{ width: '100%' }} onClick={handleEnqueue}>
              Lưu vào hàng đợi Handheld ({online ? 'Sẵn sàng đồng bộ' : 'Lưu Offline'})
            </button>
          </div>
        )}
      </div>

      <div className="card" style={{ padding: '1rem' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.75rem' }}>
          <strong>Hàng đợi thiết bị ({pendingCount} chờ đồng bộ / {queue.length} tổng)</strong>
          <div style={{ display: 'flex', gap: '0.4rem' }}>
            <button type="button" className="btn-primary btn-sm" disabled={syncing || pendingCount === 0} onClick={handleSyncAll}>
              <CloudUpload size={14} /> {syncing ? 'Đang đồng bộ...' : 'Đồng bộ ngay'}
            </button>
            <button type="button" className="btn-outline btn-sm" disabled={queue.length === 0} onClick={() => persistQueue([])}>
              <Trash2 size={14} /> Xóa
            </button>
          </div>
        </div>

        {queue.length === 0 ? (
          <div className="text-muted" style={{ textAlign: 'center', padding: '1rem' }}>
            <CloudOff size={18} style={{ verticalAlign: 'middle' }} /> Hàng đợi trống — hãy quét mã sản phẩm phía trên.
          </div>
        ) : (
          queue.map((item) => (
            <div key={item.clientMutationId} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', padding: '0.55rem 0', borderBottom: '1px solid var(--border-color, #e2e8f0)' }}>
              <div>
                <strong>{item.sku}</strong> — {item.productName} (SL: <strong>{item.countedQty}</strong>)
                <div className="text-muted" style={{ fontSize: '0.78rem' }}>{item.note} · {item.clientMutationId}</div>
              </div>
              <span className={`badge ${item.synced ? 'badge-success' : 'badge-warning'}`}>
                {item.synced ? 'Đã đồng bộ' : 'Chờ mạng'}
              </span>
            </div>
          ))
        )}
      </div>
    </div>
  );
}

export default HandheldScannerPage;
