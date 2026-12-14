import { useCallback, useEffect, useState } from 'react';
import { CheckCircle2, Plus, RefreshCw, ShieldAlert, Tag } from 'lucide-react';
import { v17Service } from '../../../services/v17Service';

const INITIAL_PROMO = {
  promoCode: '',
  promoName: '',
  discountType: 'PERCENT',
  discountValue: 10,
  maxDiscountCap: 500000,
  minOrderAmount: 0,
  maxTotalUses: 1000,
  maxUsesPerCustomer: 3,
  applicableChannel: 'ALL',
  isActive: true,
};

export default function PromotionsManagementPage() {
  const [promos, setPromos] = useState([]);
  const [form, setForm] = useState(INITIAL_PROMO);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const loadAll = useCallback(async () => {
    setError('');
    try {
      const res = await v17Service.getPromotions(true);
      setPromos(Array.isArray(res?.data) ? res.data : []);
    } catch (err) {
      setError(err?.message || 'Không thể tải danh sách khuyến mãi.');
    }
  }, []);

  useEffect(() => {
    const t = setTimeout(() => { loadAll(); }, 0);
    return () => clearTimeout(t);
  }, [loadAll]);

  const handleSave = async (e) => {
    e.preventDefault();
    setError('');
    setNotice('');
    try {
      await v17Service.upsertPromotion({
        ...form,
        promoCode: form.promoCode.trim().toUpperCase(),
        discountValue: Number(form.discountValue) || 0,
        maxDiscountCap: form.maxDiscountCap ? Number(form.maxDiscountCap) : null,
        minOrderAmount: Number(form.minOrderAmount) || 0,
        maxTotalUses: form.maxTotalUses ? Number(form.maxTotalUses) : null,
        maxUsesPerCustomer: Number(form.maxUsesPerCustomer) || 5,
      });
      setNotice(`Đã lưu chương trình khuyến mãi ${form.promoCode.toUpperCase()} trên Server Promotion Engine.`);
      setForm(INITIAL_PROMO);
      await loadAll();
    } catch (err) {
      setError(err?.message || 'Lưu chương trình khuyến mãi thất bại.');
    }
  };

  return (
    <div className="page-container" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
      <div className="page-header" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
        <div>
          <h1 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
            <Tag size={22} /> Quản trị Khuyến mãi & Mã giảm giá (Server Promotion Engine)
          </h1>
          <p className="text-muted" style={{ margin: '0.25rem 0 0' }}>
            Xác thực & tính toán giảm giá 100% tại máy chủ (chống sửa giá/voucher phía trình duyệt), hỗ trợ trần giảm tối đa và giới hạn lượt dùng mỗi khách.
          </p>
        </div>
        <button type="button" className="btn-secondary" onClick={loadAll}><RefreshCw size={15} /> Làm mới</button>
      </div>

      {error && <div className="alert alert-danger"><ShieldAlert size={16} /> {error}</div>}
      {notice && <div className="alert alert-success"><CheckCircle2 size={16} /> {notice}</div>}

      <form className="card" onSubmit={handleSave} style={{ padding: '1rem', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(170px, 1fr))', gap: '0.75rem', alignItems: 'end' }}>
        <div className="input-field">
          <label>Mã Voucher *</label>
          <input required value={form.promoCode} onChange={(e) => setForm({ ...form, promoCode: e.target.value.toUpperCase() })} placeholder="SUMMER15" />
        </div>
        <div className="input-field">
          <label>Tên chương trình *</label>
          <input required value={form.promoName} onChange={(e) => setForm({ ...form, promoName: e.target.value })} placeholder="Giảm 15% mùa hè" />
        </div>
        <div className="input-field">
          <label>Loại giảm</label>
          <select value={form.discountType} onChange={(e) => setForm({ ...form, discountType: e.target.value })}>
            <option value="PERCENT">Phần trăm (%)</option>
            <option value="FIXED_AMOUNT">Số tiền cố định (₫)</option>
            <option value="FREE_SHIPPING">Miễn phí vận chuyển</option>
          </select>
        </div>
        <div className="input-field">
          <label>Giá trị giảm *</label>
          <input type="number" min="0" required value={form.discountValue} onChange={(e) => setForm({ ...form, discountValue: e.target.value })} />
        </div>
        <div className="input-field">
          <label>Giảm tối đa (₫)</label>
          <input type="number" min="0" value={form.maxDiscountCap} onChange={(e) => setForm({ ...form, maxDiscountCap: e.target.value })} />
        </div>
        <div className="input-field">
          <label>Đơn tối thiểu (₫)</label>
          <input type="number" min="0" value={form.minOrderAmount} onChange={(e) => setForm({ ...form, minOrderAmount: e.target.value })} />
        </div>
        <div className="input-field">
          <label>Kênh áp dụng</label>
          <select value={form.applicableChannel} onChange={(e) => setForm({ ...form, applicableChannel: e.target.value })}>
            <option value="ALL">Tất cả (WEB & POS)</option>
            <option value="WEB">Chỉ Storefront WEB</option>
            <option value="POS">Chỉ Quầy POS</option>
          </select>
        </div>
        <button type="submit" className="btn-primary"><Plus size={15} /> Lưu mã giảm giá</button>
      </form>

      <div className="card" style={{ overflowX: 'auto' }}>
        <table className="data-table">
          <thead>
            <tr>
              <th>Mã</th>
              <th>Chương trình</th>
              <th>Loại & Giá trị</th>
              <th className="num-cell">Đơn tối thiểu</th>
              <th>Kênh</th>
              <th>Đã dùng / Giới hạn</th>
              <th>Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            {promos.map((p) => (
              <tr key={p.PromotionId || p.promotionId}>
                <td><strong><code>{p.PromoCode || p.promoCode}</code></strong></td>
                <td>{p.PromoName || p.promoName}</td>
                <td>
                  <span className="badge badge-info">{p.DiscountType || p.discountType}</span>{' '}
                  <strong>{Number(p.DiscountValue ?? p.discountValue ?? 0).toLocaleString('vi-VN')}</strong>
                </td>
                <td className="num-cell">{Number(p.MinOrderAmount ?? p.minOrderAmount ?? 0).toLocaleString('vi-VN')} ₫</td>
                <td>{p.ApplicableChannel || p.applicableChannel}</td>
                <td>{p.UsedCount ?? p.usedCount ?? 0} / {p.MaxTotalUses ?? p.maxTotalUses ?? '∞'}</td>
                <td>{(p.IsActive ?? p.isActive) ? <span className="badge badge-success">Đang chạy</span> : <span className="badge badge-secondary">Tắt</span>}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
