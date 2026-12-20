import { useCallback, useEffect, useState } from 'react';
import { ArrowDownCircle, CheckCircle2, MessageSquare, Package, RefreshCw, ShieldAlert } from 'lucide-react';
import { v17Service } from '../../../services/v17Service';
import { catalogService } from '../../../services/catalogService';

export default function QuickStockInPage() {
  const [products, setProducts] = useState([]);
  const [inquiries, setInquiries] = useState([]);
  const [form, setForm] = useState({ variantRef: '', productRef: '', skuCode: '', productName: '', qty: 10, unitCost: 0, note: '' });
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const [prodRes, inqRes] = await Promise.all([
        catalogService.getProductsPaged({ page: 1, pageSize: 50 }),
        v17Service.getInquiries('', 1, 30),
      ]);
      const items = prodRes?.items || [];
      setProducts(items);
      if (items.length > 0) {
        const first = items[0];
        setForm((prev) =>
          prev.variantRef
            ? prev
            : {
                ...prev,
                variantRef: first.defaultVariantId || first.DefaultVariantId || first.productId || first.ProductId,
                productRef: first.productId || first.ProductId,
                skuCode: first.sku || first.SKU || first.productCode || 'SKU-01',
                productName: first.productName || first.ProductName || '',
              }
        );
      }
      setInquiries(inqRes?.data?.items || inqRes?.data?.Items || []);
    } catch (err) {
      setError(err?.message || 'Không thể tải sản phẩm hoặc yêu cầu báo giá.');
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadAll(); }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const handleSelectProduct = (productId) => {
    const found = products.find((p) => (p.productId || p.ProductId) === productId);
    if (!found) return;
    setForm((prev) => ({
      ...prev,
      productRef: found.productId || found.ProductId,
      variantRef: found.defaultVariantId || found.DefaultVariantId || found.productId || found.ProductId,
      skuCode: found.sku || found.SKU || found.productCode || 'SKU',
      productName: found.productName || found.ProductName || '',
    }));
  };

  const handleQuickStockIn = async (e) => {
    e.preventDefault();
    setSaving(true);
    setError('');
    setNotice('');
    try {
      const res = await v17Service.quickStockIn({
        variantRef: form.variantRef,
        productRef: form.productRef || form.variantRef,
        skuCode: form.skuCode,
        productName: form.productName,
        qty: Number(form.qty),
        unitCost: Number(form.unitCost) || 0,
        note: form.note || 'Nhập hàng nhanh lên Storefront (Lite Mode)',
      });
      const d = res?.data || {};
      setNotice(`Đã nhập nhanh +${form.qty} "${form.productName}" vào kho ${d.WarehouseCode || d.warehouseCode || 'mặc định'} (Tồn mới: ${d.QtyOnHand ?? d.qtyOnHand ?? form.qty}).`);
    } catch (err) {
      setError(err?.message || 'Nhập hàng nhanh thất bại.');
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            <ArrowDownCircle size={22} /> Nhập hàng Nhanh 1 Bước & Hộp thư Báo giá (Gói Cơ Bản)
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Thiết kế riêng cho gói Cơ Bản (Lite Catalog & Showcase): nhập hàng 1 bước để hiện "Còn hàng" trên Storefront ngay lập tức, không cần quy trình PO/GRN/Kế toán phức tạp.
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll}><RefreshCw size={15} /> Làm mới</button>
      </div>

      {error && <div className="alert alert-danger"><ShieldAlert size={16} /> {error}</div>}
      {notice && <div className="alert alert-success"><CheckCircle2 size={16} /> {notice}</div>}

      <div style={{ display: 'grid', gridTemplateColumns: 'minmax(320px, 440px) minmax(0, 1fr)', gap: '1rem', alignItems: 'start' }}>
        <form className="card" onSubmit={handleQuickStockIn} style={{ padding: '1.15rem', display: 'grid', gap: '0.8rem' }}>
          <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 6 }}><Package size={18} /> Nhập nhanh tồn kho lên Storefront</h3>
          <div className="input-field">
            <label>Chọn sản phẩm</label>
            <select value={form.productRef} onChange={(e) => handleSelectProduct(e.target.value)}>
              {products.map((p) => (
                <option key={p.productId || p.ProductId} value={p.productId || p.ProductId}>
                  {p.sku || p.SKU || p.productCode} — {p.productName || p.ProductName}
                </option>
              ))}
            </select>
          </div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 10 }}>
            <div className="input-field">
              <label>Số lượng nhập *</label>
              <input type="number" min="1" step="1" required value={form.qty} onChange={(e) => setForm({ ...form, qty: e.target.value })} />
            </div>
            <div className="input-field">
              <label>Giá vốn nhập (tùy chọn)</label>
              <input type="number" min="0" value={form.unitCost} onChange={(e) => setForm({ ...form, unitCost: e.target.value })} />
            </div>
          </div>
          <div className="input-field">
            <label>Ghi chú lô nhập</label>
            <input value={form.note} onChange={(e) => setForm({ ...form, note: e.target.value })} placeholder="VD: Nhập lô mới trưng bày đầu tuần" />
          </div>
          <button type="submit" className="btn-primary" disabled={saving || !form.variantRef}>
            <ArrowDownCircle size={16} /> {saving ? 'Đang cập nhật...' : 'Nhập kho & Hiển thị ngay'}
          </button>
        </form>

        <div className="card" style={{ padding: '1.15rem', overflowX: 'auto' }}>
          <h3 style={{ margin: '0 0 0.75rem', display: 'flex', alignItems: 'center', gap: 6 }}>
            <MessageSquare size={18} /> Yêu cầu Báo giá / Liên hệ từ Storefront Showcase ({inquiries.length})
          </h3>
          {inquiries.length === 0 ? (
            <p className="text-muted">Chưa có yêu cầu báo giá nào từ khách hàng Storefront.</p>
          ) : (
            <table className="data-table">
              <thead>
                <tr>
                  <th>Khách hàng</th>
                  <th>Sản phẩm quan tâm</th>
                  <th className="num-cell">SL</th>
                  <th>Lời nhắn</th>
                  <th>Trạng thái</th>
                </tr>
              </thead>
              <tbody>
                {inquiries.map((q) => (
                  <tr key={q.InquiryId || q.inquiryId}>
                    <td>
                      <strong>{q.CustomerName || q.customerName}</strong>
                      <div className="text-muted" style={{ fontSize: '0.78rem' }}>{q.CustomerPhone || q.customerPhone}</div>
                    </td>
                    <td>{q.ProductName || q.productName || 'Tư vấn chung'}</td>
                    <td className="num-cell">{q.RequestedQty ?? q.requestedQty}</td>
                    <td>{q.Message || q.message}</td>
                    <td><span className="badge badge-info">{q.Status || q.status}</span></td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
        </div>
      </div>
    </div>
  );
}
