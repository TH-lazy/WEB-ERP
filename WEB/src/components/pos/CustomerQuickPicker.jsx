import { useState } from 'react';
import { Building2, CheckCircle2, QrCode, Search, UserCheck, UserPlus, X } from 'lucide-react';
import { crmService } from '../../services/crmService';
import { isLikelyCccdQrString, parseVietnameseCccdQr } from '../../utils/cccdQrParser';
import CccdQrScannerModal from './CccdQrScannerModal';

const EMPTY_FORM = {
  customerCode: '',
  fullName: '',
  phone: '',
  identityNo: '',
  oldIdentityNo: '',
  dateOfBirth: '',
  gender: '',
  permanentAddress: '',
  addressLine: '',
  identityIssuedDate: '',
  identityIssuedPlace: 'Cục Cảnh sát QLHC về TTXH',
  email: '',
  customerType: 'INDIVIDUAL',
  companyName: '',
  taxCode: '',
  invoiceEmail: '',
};

/**
 * Component dùng chung chọn / tạo nhanh khách hàng kèm Quét QR CCCD & Chống trùng lặp (IMP-UX-004).
 * Dùng chung cho CreateOrder.jsx, FormulaPosPage.jsx, và tích hợp với CustomerList.jsx.
 */
export default function CustomerQuickPicker({
  selectedCustomer,
  onSelectCustomer,
  audioEnabled = true,
  requireIdentityHint = false,
}) {
  const [searchText, setSearchText] = useState('');
  const [results, setResults] = useState([]);
  const [searching, setSearching] = useState(false);
  const [showQrModal, setShowQrModal] = useState(false);
  const [showCreateForm, setShowCreateForm] = useState(false);
  const [showCompanyFields, setShowCompanyFields] = useState(false);
  const [form, setForm] = useState(EMPTY_FORM);
  const [saving, setSaving] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');

  const handleParsedCccd = async (cccdData) => {
    setError('');
    setNotice('');
    try {
      const existing = await crmService.lookupCustomerByIdentity(cccdData.identityNo, '');
      if (existing) {
        onSelectCustomer?.(existing);
        setShowCreateForm(false);
        setNotice(`Đã tìm thấy hồ sơ khách hàng cũ (${existing.customerCode || existing.CustomerCode}) khớp CCCD ${cccdData.identityNo} — Tự động gán vào đơn!`);
        return;
      }
    } catch {
      // Fall through to quick create prefilled
    }

    const autoCode = `KH-${String(cccdData.identityNo).slice(-6)}`;
    setForm({
      ...EMPTY_FORM,
      customerCode: autoCode,
      fullName: cccdData.fullName || '',
      identityNo: cccdData.identityNo || '',
      oldIdentityNo: cccdData.oldIdentityNo || '',
      dateOfBirth: cccdData.dateOfBirth || '',
      gender: cccdData.gender || '',
      permanentAddress: cccdData.permanentAddress || '',
      addressLine: cccdData.addressLine || cccdData.permanentAddress || '',
      identityIssuedDate: cccdData.identityIssuedDate || '',
      identityIssuedPlace: cccdData.identityIssuedPlace || 'Cục Cảnh sát QLHC về TTXH',
    });
    setShowCreateForm(true);
    setNotice(`Đã quét CCCD ${cccdData.identityNo} (${cccdData.fullName}). Bổ sung SĐT (nếu có) rồi bấm Lưu nhanh!`);
  };

  const handleSearch = async (e) => {
    e?.preventDefault();
    const q = searchText.trim();
    if (!q) {
      setResults([]);
      return;
    }

    // Tự động nhận diện chuỗi quét từ máy quét 2D USB dán thẳng vào ô tìm kiếm!
    if (isLikelyCccdQrString(q)) {
      const parsed = parseVietnameseCccdQr(q);
      if (parsed.ok) {
        setSearchText('');
        await handleParsedCccd(parsed.data);
        return;
      }
    }

    setSearching(true);
    setError('');
    try {
      const paged = await crmService.getCustomers(q, 1, 8);
      setResults(paged?.items || []);
    } catch (err) {
      setError(err?.message || 'Không tìm được khách hàng.');
    } finally {
      setSearching(false);
    }
  };

  const handleQuickCreate = async (e) => {
    e.preventDefault();
    if (!form.fullName.trim()) {
      setError('Họ tên khách hàng không được để trống.');
      return;
    }
    setSaving(true);
    setError('');
    try {
      const code =
        form.customerCode.trim() ||
        `KH-${(form.identityNo || form.phone || String(Date.now())).slice(-6).toUpperCase()}`;
      const payload = {
        customerCode: code,
        fullName: form.fullName.trim(),
        phone: form.phone.trim() || null,
        email: form.email.trim() || null,
        identityNo: form.identityNo.trim() || null,
        oldIdentityNo: form.oldIdentityNo.trim() || null,
        dateOfBirth: form.dateOfBirth || null,
        gender: form.gender || null,
        permanentAddress: form.permanentAddress.trim() || null,
        addressLine: form.addressLine.trim() || form.permanentAddress.trim() || null,
        identityIssuedDate: form.identityIssuedDate || null,
        identityIssuedPlace: form.identityIssuedPlace.trim() || null,
        customerType: showCompanyFields && form.companyName.trim() ? 'BUSINESS' : 'INDIVIDUAL',
        companyName: showCompanyFields ? form.companyName.trim() || null : null,
        taxCode: showCompanyFields ? form.taxCode.trim() || null : null,
        invoiceEmail: showCompanyFields ? form.invoiceEmail.trim() || null : null,
      };
      const res = await crmService.createCustomer(payload);
      const created = {
        customerId: res?.data?.customerId || res?.customerId,
        ...payload,
      };
      onSelectCustomer?.(created);
      setShowCreateForm(false);
      setNotice(`Đã tạo & chọn khách hàng ${created.fullName} (${created.customerCode}).`);
    } catch (err) {
      setError(err?.message || 'Không tạo được hồ sơ khách hàng.');
    } finally {
      setSaving(false);
    }
  };

  const selectedName = selectedCustomer?.fullName || selectedCustomer?.FullName || '';
  const selectedCode = selectedCustomer?.customerCode || selectedCustomer?.CustomerCode || '';
  const selectedPhone = selectedCustomer?.phone || selectedCustomer?.Phone || '';
  const selectedIdNo = selectedCustomer?.identityNo || selectedCustomer?.IdentityNo || '';
  const selectedAddr =
    selectedCustomer?.permanentAddress ||
    selectedCustomer?.PermanentAddress ||
    selectedCustomer?.addressLine ||
    selectedCustomer?.AddressLine ||
    '';

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.55rem' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
        <span style={{ fontSize: '0.82rem', fontWeight: 700, display: 'inline-flex', alignItems: 'center', gap: 5 }}>
          <UserCheck size={15} /> Khách hàng
        </span>
        <div style={{ display: 'flex', gap: 6 }}>
          <button
            type="button"
            className="btn-secondary"
            style={{ fontSize: '0.78rem', padding: '0.3rem 0.6rem', display: 'inline-flex', alignItems: 'center', gap: 5 }}
            onClick={() => setShowQrModal(true)}
            data-testid="btn-scan-cccd-qr"
          >
            <QrCode size={14} /> Quét QR CCCD
          </button>
          <button
            type="button"
            className="btn-secondary"
            style={{ fontSize: '0.78rem', padding: '0.3rem 0.6rem', display: 'inline-flex', alignItems: 'center', gap: 5 }}
            onClick={() => {
              setShowCreateForm((prev) => !prev);
              setError('');
            }}
          >
            <UserPlus size={14} /> Tạo nhanh
          </button>
        </div>
      </div>

      {selectedCustomer ? (
        <div
          style={{
            padding: '0.6rem 0.75rem',
            borderRadius: 10,
            border: '1px solid rgba(37, 99, 235, 0.35)',
            background: 'rgba(37, 99, 235, 0.06)',
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'flex-start',
            gap: 8,
          }}
        >
          <div style={{ fontSize: '0.82rem', lineHeight: 1.45 }}>
            <div style={{ fontWeight: 700 }}>
              {selectedName} {selectedCode ? <span className="text-muted">({selectedCode})</span> : null}
            </div>
            <div className="text-muted" style={{ fontSize: '0.77rem' }}>
              {selectedPhone ? `SĐT: ${selectedPhone}` : 'Chưa có SĐT'}
              {selectedIdNo ? ` · CCCD: ${selectedIdNo}` : ''}
            </div>
            {selectedAddr && (
              <div className="text-muted" style={{ fontSize: '0.75rem' }}>
                Đ/c: {selectedAddr}
              </div>
            )}
          </div>
          <button
            type="button"
            className="btn-secondary"
            style={{ padding: '0.2rem 0.45rem', fontSize: '0.75rem' }}
            onClick={() => onSelectCustomer?.(null)}
            title="Chuyển về Khách lẻ"
          >
            <X size={13} />
          </button>
        </div>
      ) : (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 6 }}>
          <form onSubmit={handleSearch} style={{ display: 'flex', gap: 6 }}>
            <input
              type="text"
              value={searchText}
              onChange={(e) => setSearchText(e.target.value)}
              placeholder="Khách lẻ — Tìm SĐT / CCCD / Tên hoặc quét 2D CCCD..."
              style={{ flex: 1, fontSize: '0.83rem' }}
            />
            <button type="submit" className="btn-secondary" disabled={searching} style={{ padding: '0.35rem 0.65rem' }}>
              <Search size={14} />
            </button>
          </form>
          {requireIdentityHint && (
            <div style={{ fontSize: '0.75rem', color: '#b45309' }}>
              Gợi ý ngành Vàng/Thu mua: Quét QR CCCD để điền nhanh định danh lên Giấy đảm bảo.
            </div>
          )}
          {results.length > 0 && (
            <div
              style={{
                border: '1px solid var(--border, #e2e8f0)',
                borderRadius: 8,
                maxHeight: 165,
                overflowY: 'auto',
                background: 'var(--surface, #fff)',
              }}
            >
              {results.map((c) => {
                const cid = c.customerId || c.CustomerId;
                return (
                  <button
                    key={cid}
                    type="button"
                    onClick={() => {
                      onSelectCustomer?.(c);
                      setResults([]);
                      setSearchText('');
                    }}
                    style={{
                      width: '100%',
                      textAlign: 'left',
                      padding: '0.45rem 0.65rem',
                      border: 'none',
                      borderBottom: '1px solid var(--border, #f1f5f9)',
                      background: 'transparent',
                      cursor: 'pointer',
                      fontSize: '0.8rem',
                    }}
                  >
                    <strong>{c.fullName || c.FullName}</strong>{' '}
                    <span className="text-muted">({c.customerCode || c.CustomerCode})</span>
                    <div className="text-muted" style={{ fontSize: '0.74rem' }}>
                      {c.phone || c.Phone || '—'} {c.identityNo || c.IdentityNo ? `· CCCD: ${c.identityNo || c.IdentityNo}` : ''}
                    </div>
                  </button>
                );
              })}
            </div>
          )}
        </div>
      )}

      {notice && (
        <div style={{ fontSize: '0.78rem', color: '#059669', display: 'flex', alignItems: 'center', gap: 5 }}>
          <CheckCircle2 size={14} style={{ flexShrink: 0 }} />
          <span>{notice}</span>
        </div>
      )}
      {error && (
        <div role="alert" style={{ fontSize: '0.78rem', color: '#dc2626' }}>
          {error}
        </div>
      )}

      {showCreateForm && (
        <form
          onSubmit={handleQuickCreate}
          style={{
            padding: '0.75rem',
            borderRadius: 10,
            border: '1px solid var(--border, #cbd5e1)',
            background: 'var(--surface-2, #f8fafc)',
            display: 'flex',
            flexDirection: 'column',
            gap: '0.5rem',
          }}
        >
          <div style={{ fontWeight: 700, fontSize: '0.83rem' }}>Tạo nhanh hồ sơ khách hàng</div>
          <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
            <input
              type="text"
              required
              placeholder="Họ và tên *"
              value={form.fullName}
              onChange={(e) => setForm({ ...form, fullName: e.target.value })}
            />
            <input
              type="text"
              placeholder="Số điện thoại"
              value={form.phone}
              onChange={(e) => setForm({ ...form, phone: e.target.value })}
            />
            <input
              type="text"
              placeholder="Số CCCD/CMND (12 số)"
              value={form.identityNo}
              onChange={(e) => setForm({ ...form, identityNo: e.target.value })}
            />
            <input
              type="date"
              title="Ngày sinh"
              value={form.dateOfBirth}
              onChange={(e) => setForm({ ...form, dateOfBirth: e.target.value })}
            />
            <select value={form.gender} onChange={(e) => setForm({ ...form, gender: e.target.value })}>
              <option value="">Giới tính...</option>
              <option value="MALE">Nam</option>
              <option value="FEMALE">Nữ</option>
              <option value="OTHER">Khác</option>
            </select>
            <input
              type="date"
              title="Ngày cấp CCCD"
              value={form.identityIssuedDate}
              onChange={(e) => setForm({ ...form, identityIssuedDate: e.target.value })}
            />
          </div>
          <input
            type="text"
            placeholder="Nơi thường trú / Địa chỉ"
            value={form.permanentAddress}
            onChange={(e) => setForm({ ...form, permanentAddress: e.target.value, addressLine: e.target.value })}
          />

          <label style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.78rem', cursor: 'pointer' }}>
            <input
              type="checkbox"
              checked={showCompanyFields}
              onChange={(e) => setShowCompanyFields(e.target.checked)}
            />
            <Building2 size={14} /> Xuất hóa đơn công ty (VAT)
          </label>

          {showCompanyFields && (
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 6 }}>
              <input
                type="text"
                placeholder="Tên công ty"
                value={form.companyName}
                onChange={(e) => setForm({ ...form, companyName: e.target.value })}
              />
              <input
                type="text"
                placeholder="Mã số thuế (10/13 số)"
                value={form.taxCode}
                onChange={(e) => setForm({ ...form, taxCode: e.target.value })}
              />
              <input
                type="email"
                placeholder="Email nhận hóa đơn VAT"
                style={{ gridColumn: '1 / -1' }}
                value={form.invoiceEmail}
                onChange={(e) => setForm({ ...form, invoiceEmail: e.target.value })}
              />
            </div>
          )}

          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 6 }}>
            <button type="button" className="btn-secondary" onClick={() => setShowCreateForm(false)}>
              Hủy
            </button>
            <button type="submit" className="btn-primary" disabled={saving}>
              {saving ? 'Đang lưu...' : 'Lưu & Gán vào đơn'}
            </button>
          </div>
        </form>
      )}

      <CccdQrScannerModal
        isOpen={showQrModal}
        onClose={() => setShowQrModal(false)}
        onParsed={handleParsedCccd}
        audioEnabled={audioEnabled}
      />
    </div>
  );
}
