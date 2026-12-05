import { useCallback, useEffect, useId, useMemo, useRef, useState } from 'react';
import {
  Building2,
  CreditCard,
  Crown,
  MapPin,
  Phone,
  QrCode,
  Search,
  User,
  UserPlus,
  X,
} from 'lucide-react';
import { crmService } from '../../services/crmService';
import { isLikelyCccdQrString, parseVietnameseCccdQr } from '../../utils/cccdQrParser';
import { useIndustryTerminology } from '../../context/TerminologyContext';
import CccdQrScannerModal from './CccdQrScannerModal';

const FILTER_CHIPS = [
  { id: 'ALL', label: 'Tất cả' },
  { id: 'INDIVIDUAL', label: 'Cá nhân' },
  { id: 'BUSINESS', label: 'Doanh nghiệp' },
  { id: 'VIP', label: 'VIP' },
];

const TIER_COLORS = {
  DIAMOND: { bg: 'rgba(14, 165, 233, 0.16)', color: '#0369a1' },
  PLATINUM: { bg: 'rgba(124, 58, 237, 0.16)', color: '#6d28d9' },
  GOLD: { bg: 'rgba(245, 158, 11, 0.18)', color: '#b45309' },
  SILVER: { bg: 'rgba(100, 116, 139, 0.16)', color: '#475569' },
  BRONZE: { bg: 'rgba(180, 83, 9, 0.14)', color: '#92400e' },
};

const INPUT_STYLE = {
  width: '100%',
  padding: '0.42rem 0.65rem',
  borderRadius: 8,
  border: '1px solid var(--border-subtle)',
  background: 'var(--bg-input)',
  color: 'var(--text-main)',
  fontSize: '0.84rem',
};

function getInitials(name) {
  const parts = String(name || 'KH').trim().split(/\s+/);
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0] || ''}${parts[parts.length - 1][0] || ''}`.toUpperCase();
}

function getField(obj, camel, pascal, fallback = '') {
  if (!obj) return fallback;
  const val = obj[camel] ?? obj[pascal];
  return val !== undefined && val !== null ? val : fallback;
}

/**
 * Unified Rich Multi-Column Customer Combobox (ERP-SPEC-003 · IMP-UX-005).
 * Dùng chung cho cả CreateOrder (POS tiêu chuẩn) và FormulaPosPage (POS công thức).
 * - Focus mở ngay popover gồm Khách lẻ + Top 8 khách hàng.
 * - Debounce 250ms tìm kiếm server + chip lọc Tất cả / Cá nhân / Doanh nghiệp / VIP.
 * - Điều hướng bàn phím đầy đủ (ArrowUp / ArrowDown / Enter / Escape) + ARIA combobox/listbox.
 * - Nhận diện chuỗi QR CCCD từ máy quét 2D USB + nút Quét Camera + Tạo nhanh KH tự sinh mã KH-000001.
 */
export default function CustomerCombobox({
  selectedCustomer = null,
  onSelectCustomer,
  onNotification,
  compact = false,
}) {
  const { t } = useIndustryTerminology();
  const listboxId = useId();
  const containerRef = useRef(null);
  const inputRef = useRef(null);
  const reqSeqRef = useRef(0);

  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [chip, setChip] = useState('ALL');
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(false);
  const [highlightIndex, setHighlightIndex] = useState(0);
  const [showQrModal, setShowQrModal] = useState(false);

  // Quick-create state (Auto-Code KH-000001 default)
  const [showQuickCreate, setShowQuickCreate] = useState(false);
  const [manualCode, setManualCode] = useState(false);
  const [creating, setCreating] = useState(false);
  const [createError, setCreateError] = useState('');
  const [quickForm, setQuickForm] = useState({
    customerCode: '',
    fullName: '',
    phone: '',
    customerType: 'INDIVIDUAL',
    companyName: '',
    taxCode: '',
    identityNo: '',
    oldIdentityNo: '',
    dateOfBirth: '',
    gender: '',
    permanentAddress: '',
    identityIssuedDate: '',
    addressLine: '',
  });

  const fetchCustomers = useCallback(async (searchText, activeChip) => {
    const seq = ++reqSeqRef.current;
    setLoading(true);
    try {
      const customerType =
        activeChip === 'INDIVIDUAL' || activeChip === 'BUSINESS' ? activeChip : '';
      const paged = await crmService.getCustomers(searchText.trim(), 1, 12, '', customerType);
      if (seq !== reqSeqRef.current) return;
      const list = Array.isArray(paged?.items) ? paged.items : Array.isArray(paged) ? paged : [];
      setItems(list);
    } catch {
      if (seq === reqSeqRef.current) setItems([]);
    } finally {
      if (seq === reqSeqRef.current) setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (!open) return undefined;
    const timer = setTimeout(() => {
      fetchCustomers(query, chip);
    }, query.trim() ? 250 : 0);
    return () => clearTimeout(timer);
  }, [open, query, chip, fetchCustomers]);

  // Close popover on outside click
  useEffect(() => {
    const onDocMouseDown = (e) => {
      if (containerRef.current && !containerRef.current.contains(e.target)) {
        setOpen(false);
      }
    };
    document.addEventListener('mousedown', onDocMouseDown);
    return () => document.removeEventListener('mousedown', onDocMouseDown);
  }, []);

  const filteredItems = useMemo(() => {
    let list = items;
    if (chip === 'VIP') {
      list = list.filter((c) => {
        const tier = String(getField(c, 'loyaltyTier', 'LoyaltyTier', '')).toUpperCase();
        return tier === 'GOLD' || tier === 'PLATINUM' || tier === 'DIAMOND';
      });
    }
    return list.slice(0, 8);
  }, [items, chip]);

  // Option index 0 = Walk-in (Khách lẻ), 1..N = filteredItems
  const totalOptions = 1 + filteredItems.length;

  useEffect(() => {
    setHighlightIndex(0);
  }, [filteredItems.length, query, chip]);

  const handleSelectOption = useCallback(
    (customerObj) => {
      onSelectCustomer?.(customerObj);
      setOpen(false);
      setQuery('');
      setShowQuickCreate(false);
    },
    [onSelectCustomer]
  );

  const handleCccdParsed = useCallback(
    async (parsed) => {
      setShowQrModal(false);
      if (!parsed?.identityNo) return;
      try {
        const existing = await crmService.lookupCustomerByIdentity(parsed.identityNo, '');
        if (existing) {
          handleSelectOption(existing);
          onNotification?.(
            `Đã khớp hồ sơ khách hàng ${getField(existing, 'fullName', 'FullName')} (CCCD ${parsed.identityNo}).`
          );
          return;
        }
      } catch {
        // Fallback to quick create prefilled with CCCD
      }

      setOpen(true);
      setShowQuickCreate(true);
      setManualCode(false);
      setCreateError('');
      setQuickForm({
        customerCode: '',
        fullName: parsed.fullName || '',
        phone: '',
        customerType: 'INDIVIDUAL',
        companyName: '',
        taxCode: '',
        identityNo: parsed.identityNo || '',
        oldIdentityNo: parsed.oldIdentityNo || '',
        dateOfBirth: parsed.dateOfBirth || '',
        gender: parsed.gender || '',
        permanentAddress: parsed.permanentAddress || '',
        identityIssuedDate: parsed.identityIssuedDate || '',
        addressLine: parsed.permanentAddress || '',
      });
      onNotification?.(`Đã đọc CCCD ${parsed.identityNo} (${parsed.fullName}). Bấm Lưu để tạo hồ sơ tự sinh mã.`);
    },
    [handleSelectOption, onNotification]
  );

  const handleInputChange = (e) => {
    const val = e.target.value;
    if (isLikelyCccdQrString(val)) {
      const parsed = parseVietnameseCccdQr(val);
      if (parsed?.ok && parsed.data) {
        setQuery('');
        handleCccdParsed(parsed.data);
        return;
      }
    }
    setQuery(val);
    if (!open) setOpen(true);
  };

  const handleKeyDown = (e) => {
    if (!open && (e.key === 'ArrowDown' || e.key === 'Enter')) {
      setOpen(true);
      return;
    }
    if (!open) return;

    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setHighlightIndex((prev) => (prev + 1) % totalOptions);
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setHighlightIndex((prev) => (prev - 1 + totalOptions) % totalOptions);
    } else if (e.key === 'Enter') {
      e.preventDefault();
      if (highlightIndex === 0) {
        handleSelectOption(null);
      } else {
        const picked = filteredItems[highlightIndex - 1];
        if (picked) handleSelectOption(picked);
      }
    } else if (e.key === 'Escape') {
      e.preventDefault();
      setOpen(false);
    }
  };

  const handleQuickCreateSubmit = async (e) => {
    e.preventDefault();
    if (!quickForm.fullName.trim()) {
      setCreateError('Vui lòng nhập Họ tên khách hàng.');
      return;
    }
    setCreating(true);
    setCreateError('');
    try {
      const res = await crmService.createCustomer({
        customerCode: manualCode ? quickForm.customerCode.trim().toUpperCase() : '',
        fullName: quickForm.fullName.trim(),
        phone: quickForm.phone.trim() || null,
        customerType: quickForm.customerType || 'INDIVIDUAL',
        companyName: quickForm.companyName.trim() || null,
        taxCode: quickForm.taxCode.trim() || null,
        identityNo: quickForm.identityNo.trim() || null,
        oldIdentityNo: quickForm.oldIdentityNo.trim() || null,
        dateOfBirth: quickForm.dateOfBirth || null,
        gender: quickForm.gender || null,
        permanentAddress: quickForm.permanentAddress.trim() || null,
        identityIssuedDate: quickForm.identityIssuedDate || null,
        addressLine: quickForm.addressLine.trim() || quickForm.permanentAddress.trim() || null,
      });
      const created = res?.data || res;

      const genCode = created?.customerCode || quickForm.customerCode || '';
      const newObj = {
        customerId: created?.customerId || created,
        customerCode: genCode,
        fullName: quickForm.fullName.trim(),
        phone: quickForm.phone.trim(),
        customerType: quickForm.customerType,
        companyName: quickForm.companyName.trim(),
        taxCode: quickForm.taxCode.trim(),
        identityNo: quickForm.identityNo.trim(),
        permanentAddress: quickForm.permanentAddress.trim(),
        addressLine: quickForm.addressLine.trim() || quickForm.permanentAddress.trim(),
        loyaltyTier: 'BRONZE',
        pointBalance: 0,
      };
      handleSelectOption(newObj);
      onNotification?.(`Đã tạo khách hàng mới ${newObj.fullName}${genCode ? ` (${genCode})` : ''}!`);
    } catch (err) {
      setCreateError(err?.message || 'Không thể tạo khách hàng mới.');
    } finally {
      setCreating(false);
    }
  };

  const selectedName = getField(selectedCustomer, 'fullName', 'FullName', '');
  const selectedCode = getField(selectedCustomer, 'customerCode', 'CustomerCode', '');
  const selectedPhone = getField(selectedCustomer, 'phone', 'Phone', '');
  const selectedTier = String(getField(selectedCustomer, 'loyaltyTier', 'LoyaltyTier', '')).toUpperCase();
  const selectedIdNo = getField(selectedCustomer, 'identityNo', 'IdentityNo', '');
  const selectedPoints = Number(getField(selectedCustomer, 'pointBalance', 'PointBalance', 0)) || 0;

  return (
    <div ref={containerRef} style={{ position: 'relative', width: '100%' }}>
      {/* Active Selected Chip OR Search Combobox */}
      {selectedCustomer ? (
        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'space-between',
            gap: 10,
            padding: compact ? '0.45rem 0.65rem' : '0.55rem 0.75rem',
            borderRadius: 10,
            border: '1px solid var(--primary-border)',
            background: 'var(--primary-soft)',
          }}
        >
          <div style={{ display: 'flex', alignItems: 'center', gap: 10, minWidth: 0 }}>
            <div
              style={{
                width: 34,
                height: 34,
                borderRadius: '50%',
                background: 'var(--primary)',
                color: 'var(--primary-fg)',
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                fontWeight: 800,
                fontSize: '0.78rem',
                flexShrink: 0,
              }}
            >
              {getInitials(selectedName)}
            </div>
            <div style={{ minWidth: 0 }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
                <strong style={{ fontSize: '0.88rem', color: 'var(--text-main)' }}>{selectedName}</strong>
                {selectedCode && (
                  <code style={{ fontSize: '0.72rem', padding: '0.08rem 0.35rem', borderRadius: 4, background: 'var(--bg-surface)', border: '1px solid var(--border-subtle)' }}>
                    {selectedCode}
                  </code>
                )}
                {selectedTier && (
                  <span
                    style={{
                      fontSize: '0.68rem',
                      fontWeight: 700,
                      padding: '0.08rem 0.4rem',
                      borderRadius: 999,
                      background: TIER_COLORS[selectedTier]?.bg || 'var(--bg-muted)',
                      color: TIER_COLORS[selectedTier]?.color || 'var(--text-secondary)',
                    }}
                  >
                    {selectedTier}
                  </span>
                )}
              </div>
              <div style={{ fontSize: '0.75rem', color: 'var(--text-secondary)', display: 'flex', gap: 10, flexWrap: 'wrap', marginTop: 2 }}>
                {selectedPhone && <span>SĐT: {selectedPhone}</span>}
                {selectedIdNo && <span>CCCD: {selectedIdNo}</span>}
                {selectedPoints > 0 && <span>Điểm: {selectedPoints.toLocaleString('vi-VN')}</span>}
              </div>
            </div>
          </div>
          <div style={{ display: 'flex', gap: 4, flexShrink: 0 }}>
            <button
              type="button"
              className="btn-secondary"
              onClick={() => {
                setOpen(true);
                setTimeout(() => inputRef.current?.focus(), 0);
              }}
              style={{ fontSize: '0.76rem', padding: '0.28rem 0.55rem' }}
            >
              Đổi KH
            </button>
            <button
              type="button"
              className="btn-secondary"
              onClick={() => handleSelectOption(null)}
              title="Chuyển về Khách lẻ"
              aria-label="Xóa khách hàng đã chọn"
              style={{ padding: '0.28rem 0.45rem' }}
            >
              <X size={14} />
            </button>
          </div>
        </div>
      ) : (
        <div style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
          <div style={{ position: 'relative', flex: 1 }}>
            <Search
              size={15}
              style={{
                position: 'absolute',
                left: 10,
                top: '50%',
                transform: 'translateY(-50%)',
                color: 'var(--text-muted)',
                pointerEvents: 'none',
              }}
            />
            <input
              ref={inputRef}
              type="text"
              role="combobox"
              aria-expanded={open}
              aria-controls={listboxId}
              aria-autocomplete="list"
              value={query}
              onFocus={() => setOpen(true)}
              onChange={handleInputChange}
              onKeyDown={handleKeyDown}
              placeholder={t('pos.customer.placeholder', 'Tìm khách hàng theo SĐT, tên, mã KH, MST hoặc quét CCCD...')}
              style={{ ...INPUT_STYLE, paddingLeft: 32 }}
            />
          </div>
          <button
            type="button"
            className="btn-secondary"
            onClick={() => setShowQrModal(true)}
            title="Quét QR CCCD gắn chip"
            style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.8rem', whiteSpace: 'nowrap' }}
          >
            <QrCode size={15} /> {compact ? '' : 'CCCD'}
          </button>
          <button
            type="button"
            className="btn-secondary"
            onClick={() => {
              setOpen(true);
              setShowQuickCreate((v) => !v);
              setCreateError('');
            }}
            title={t('crm.customer.quickCreate', 'Tạo nhanh khách hàng')}
            style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.8rem', whiteSpace: 'nowrap' }}
          >
            <UserPlus size={15} /> {compact ? '' : 'Tạo KH'}
          </button>
        </div>
      )}

      {/* Rich Multi-Column Popover */}
      {open && (
        <div
          style={{
            position: 'absolute',
            top: 'calc(100% + 6px)',
            left: 0,
            right: 0,
            zIndex: 950,
            background: 'var(--bg-surface)',
            border: '1px solid var(--border-subtle)',
            borderRadius: 12,
            boxShadow: '0 16px 36px rgba(15, 23, 42, 0.18)',
            overflow: 'hidden',
          }}
        >
          {/* Re-search input when changing selected customer */}
          {selectedCustomer && (
            <div style={{ padding: '0.55rem 0.65rem', borderBottom: '1px solid var(--border-subtle)', background: 'var(--bg-muted)' }}>
              <input
                ref={inputRef}
                type="text"
                role="combobox"
                aria-expanded={open}
                aria-controls={listboxId}
                value={query}
                onChange={handleInputChange}
                onKeyDown={handleKeyDown}
                placeholder={t('pos.customer.placeholder', 'Nhập SĐT, tên, mã KH, MST hoặc quét CCCD...')}
                style={INPUT_STYLE}
              />
            </div>
          )}

          {showQuickCreate ? (
            <form onSubmit={handleQuickCreateSubmit} style={{ padding: '0.85rem', display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                <strong style={{ fontSize: '0.88rem', display: 'inline-flex', alignItems: 'center', gap: 6 }}>
                  <UserPlus size={15} color="var(--primary)" /> {t('crm.customer.quickCreate', 'Tạo nhanh khách hàng (Tự sinh mã)')}
                </strong>
                <button type="button" className="btn-secondary" onClick={() => setShowQuickCreate(false)} style={{ padding: '0.2rem 0.45rem', fontSize: '0.75rem' }}>
                  Quay lại danh sách
                </button>
              </div>

              {createError && (
                <div style={{ fontSize: '0.78rem', color: 'var(--danger)', background: 'rgba(220,38,38,0.08)', padding: '0.4rem 0.6rem', borderRadius: 6 }}>
                  {createError}
                </div>
              )}

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))', gap: 8 }}>
                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.72rem', marginBottom: 2 }}>
                    <span>Mã KH</span>
                    <label style={{ cursor: 'pointer', color: 'var(--primary)', display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                      <input type="checkbox" checked={manualCode} onChange={(e) => setManualCode(e.target.checked)} /> Tự nhập
                    </label>
                  </div>
                  {manualCode ? (
                    <input style={INPUT_STYLE} placeholder="VD: KH-000001" value={quickForm.customerCode} onChange={(e) => setQuickForm({ ...quickForm, customerCode: e.target.value })} />
                  ) : (
                    <input style={{ ...INPUT_STYLE, background: 'var(--bg-muted)', color: 'var(--text-muted)' }} disabled readOnly value="Tự sinh (KH-000001)" />
                  )}
                </div>
                <div>
                  <label style={{ fontSize: '0.72rem', display: 'block', marginBottom: 2 }}>Họ tên / Đơn vị *</label>
                  <input style={INPUT_STYLE} required placeholder="Nguyễn Văn A" value={quickForm.fullName} onChange={(e) => setQuickForm({ ...quickForm, fullName: e.target.value })} />
                </div>
                <div>
                  <label style={{ fontSize: '0.72rem', display: 'block', marginBottom: 2 }}>Số điện thoại</label>
                  <input style={INPUT_STYLE} placeholder="0901234567" value={quickForm.phone} onChange={(e) => setQuickForm({ ...quickForm, phone: e.target.value })} />
                </div>
                <div>
                  <label style={{ fontSize: '0.72rem', display: 'block', marginBottom: 2 }}>Phân loại</label>
                  <select style={INPUT_STYLE} value={quickForm.customerType} onChange={(e) => setQuickForm({ ...quickForm, customerType: e.target.value })}>
                    <option value="INDIVIDUAL">Cá nhân</option>
                    <option value="BUSINESS">Doanh nghiệp</option>
                  </select>
                </div>
                <div>
                  <label style={{ fontSize: '0.72rem', display: 'block', marginBottom: 2 }}>Số CCCD / CMND</label>
                  <input style={INPUT_STYLE} placeholder="12 chữ số CCCD" value={quickForm.identityNo} onChange={(e) => setQuickForm({ ...quickForm, identityNo: e.target.value })} />
                </div>
                {quickForm.customerType === 'BUSINESS' && (
                  <div>
                    <label style={{ fontSize: '0.72rem', display: 'block', marginBottom: 2 }}>Mã số thuế (MST)</label>
                    <input style={INPUT_STYLE} placeholder="0301234567" value={quickForm.taxCode} onChange={(e) => setQuickForm({ ...quickForm, taxCode: e.target.value })} />
                  </div>
                )}
              </div>

              <div>
                <label style={{ fontSize: '0.72rem', display: 'block', marginBottom: 2 }}>Địa chỉ</label>
                <input style={INPUT_STYLE} placeholder="Địa chỉ liên hệ / giao hàng" value={quickForm.addressLine} onChange={(e) => setQuickForm({ ...quickForm, addressLine: e.target.value })} />
              </div>

              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 6 }}>
                <button type="button" className="btn-secondary" onClick={() => setShowQuickCreate(false)}>Hủy</button>
                <button type="submit" className="btn-primary" disabled={creating}>
                  {creating ? 'Đang tạo...' : 'Lưu & Chọn khách hàng'}
                </button>
              </div>
            </form>
          ) : (
            <>
              {/* Filter Chips */}
              <div
                style={{
                  display: 'flex',
                  gap: 6,
                  padding: '0.5rem 0.65rem',
                  borderBottom: '1px solid var(--border-subtle)',
                  background: 'var(--bg-muted)',
                  flexWrap: 'wrap',
                  alignItems: 'center',
                }}
              >
                {FILTER_CHIPS.map((fc) => {
                  const active = chip === fc.id;
                  return (
                    <button
                      key={fc.id}
                      type="button"
                      onClick={() => setChip(fc.id)}
                      style={{
                        border: active ? '1px solid var(--primary)' : '1px solid var(--border-subtle)',
                        background: active ? 'var(--primary)' : 'var(--bg-surface)',
                        color: active ? 'var(--primary-fg)' : 'var(--text-secondary)',
                        borderRadius: 999,
                        padding: '0.2rem 0.65rem',
                        fontSize: '0.74rem',
                        fontWeight: 700,
                        cursor: 'pointer',
                      }}
                    >
                      {fc.label}
                    </button>
                  );
                })}
                {loading && (
                  <span style={{ marginLeft: 'auto', fontSize: '0.73rem', color: 'var(--text-muted)' }}>
                    Đang tìm...
                  </span>
                )}
              </div>

              {/* Listbox Options */}
              <div
                id={listboxId}
                role="listbox"
                style={{ maxHeight: 320, overflowY: 'auto' }}
              >
                {/* Option 0: Walk-in Customer */}
                <button
                  type="button"
                  role="option"
                  aria-selected={!selectedCustomer}
                  onMouseEnter={() => setHighlightIndex(0)}
                  onClick={() => handleSelectOption(null)}
                  style={{
                    width: '100%',
                    textAlign: 'left',
                    border: 'none',
                    borderBottom: '1px solid var(--border-subtle)',
                    padding: '0.6rem 0.75rem',
                    background: highlightIndex === 0 ? 'var(--primary-soft)' : 'var(--bg-surface)',
                    color: 'var(--text-main)',
                    cursor: 'pointer',
                    display: 'flex',
                    alignItems: 'center',
                    gap: 10,
                  }}
                >
                  <div
                    style={{
                      width: 32,
                      height: 32,
                      borderRadius: '50%',
                      background: 'var(--bg-muted)',
                      display: 'flex',
                      alignItems: 'center',
                      justifyContent: 'center',
                      color: 'var(--text-secondary)',
                    }}
                  >
                    <User size={16} />
                  </div>
                  <div>
                    <div style={{ fontWeight: 700, fontSize: '0.85rem' }}>
                      {t('pos.customer.walkIn', 'Khách lẻ (Vãng lai)')}
                    </div>
                    <div style={{ fontSize: '0.73rem', color: 'var(--text-muted)' }}>
                      Bán nhanh không cần lưu thông tin hồ sơ
                    </div>
                  </div>
                </button>

                {/* Top 8 Matched Customers */}
                {filteredItems.length === 0 && !loading ? (
                  <div style={{ padding: '1.1rem', textAlign: 'center', fontSize: '0.82rem', color: 'var(--text-muted)' }}>
                    Không tìm thấy khách hàng phù hợp{query ? ` với "${query}"` : ''}.
                  </div>
                ) : (
                  filteredItems.map((c, idx) => {
                    const optionIdx = idx + 1;
                    const isHighlighted = highlightIndex === optionIdx;
                    const cid = getField(c, 'customerId', 'CustomerId');
                    const name = getField(c, 'fullName', 'FullName', 'Khách hàng');
                    const code = getField(c, 'customerCode', 'CustomerCode', '');
                    const phone = getField(c, 'phone', 'Phone', '');
                    const idNo = getField(c, 'identityNo', 'IdentityNo', '');
                    const taxCode = getField(c, 'taxCode', 'TaxCode', '');
                    const companyName = getField(c, 'companyName', 'CompanyName', '');
                    const addr = getField(c, 'addressLine', 'AddressLine', '') || getField(c, 'permanentAddress', 'PermanentAddress', '');
                    const tier = String(getField(c, 'loyaltyTier', 'LoyaltyTier', 'BRONZE')).toUpperCase();
                    const pts = Number(getField(c, 'pointBalance', 'PointBalance', 0)) || 0;
                    const isBiz = String(getField(c, 'customerType', 'CustomerType', '')).toUpperCase() === 'BUSINESS';

                    return (
                      <button
                        key={cid || idx}
                        type="button"
                        role="option"
                        aria-selected={getField(selectedCustomer, 'customerId', 'CustomerId') === cid}
                        onMouseEnter={() => setHighlightIndex(optionIdx)}
                        onClick={() => handleSelectOption(c)}
                        style={{
                          width: '100%',
                          textAlign: 'left',
                          border: 'none',
                          borderBottom: '1px solid var(--border-subtle)',
                          padding: '0.6rem 0.75rem',
                          background: isHighlighted ? 'var(--primary-soft)' : 'var(--bg-surface)',
                          color: 'var(--text-main)',
                          cursor: 'pointer',
                          display: 'flex',
                          alignItems: 'flex-start',
                          gap: 10,
                        }}
                      >
                        <div
                          style={{
                            width: 34,
                            height: 34,
                            borderRadius: '50%',
                            background: isBiz ? 'rgba(14,165,233,0.16)' : 'var(--bg-muted)',
                            color: isBiz ? '#0284c7' : 'var(--primary)',
                            display: 'flex',
                            alignItems: 'center',
                            justifyContent: 'center',
                            fontWeight: 800,
                            fontSize: '0.76rem',
                            flexShrink: 0,
                            marginTop: 2,
                          }}
                        >
                          {isBiz ? <Building2 size={16} /> : getInitials(name)}
                        </div>
                        <div style={{ flex: 1, minWidth: 0 }}>
                          {/* Row 1: Name, Code, Tier, Points */}
                          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
                            <div style={{ display: 'flex', alignItems: 'center', gap: 6, flexWrap: 'wrap' }}>
                              <strong style={{ fontSize: '0.86rem' }}>{name}</strong>
                              {code && (
                                <code style={{ fontSize: '0.7rem', padding: '0.05rem 0.35rem', borderRadius: 4, background: 'var(--bg-muted)', color: 'var(--text-secondary)' }}>
                                  {code}
                                </code>
                              )}
                              <span
                                style={{
                                  fontSize: '0.68rem',
                                  fontWeight: 700,
                                  padding: '0.06rem 0.4rem',
                                  borderRadius: 999,
                                  background: TIER_COLORS[tier]?.bg || 'var(--bg-muted)',
                                  color: TIER_COLORS[tier]?.color || 'var(--text-secondary)',
                                  display: 'inline-flex',
                                  alignItems: 'center',
                                  gap: 3,
                                }}
                              >
                                {(tier === 'GOLD' || tier === 'PLATINUM' || tier === 'DIAMOND') && <Crown size={10} />}
                                {tier}
                              </span>
                            </div>
                            {pts > 0 && (
                              <span style={{ fontSize: '0.72rem', fontWeight: 700, color: 'var(--primary)' }}>
                                {pts.toLocaleString('vi-VN')} điểm
                              </span>
                            )}
                          </div>

                          {/* Row 2: Phone, CCCD, TaxCode, Address */}
                          <div style={{ display: 'flex', gap: 10, flexWrap: 'wrap', fontSize: '0.74rem', color: 'var(--text-secondary)', marginTop: 3 }}>
                            {phone && (
                              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                                <Phone size={11} /> {phone}
                              </span>
                            )}
                            {idNo && (
                              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                                <CreditCard size={11} /> CCCD: {idNo}
                              </span>
                            )}
                            {(taxCode || companyName) && (
                              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}>
                                <Building2 size={11} /> {companyName || `MST ${taxCode}`}
                              </span>
                            )}
                            {addr && (
                              <span style={{ display: 'inline-flex', alignItems: 'center', gap: 3, maxWidth: 260, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                                <MapPin size={11} /> {addr}
                              </span>
                            )}
                          </div>
                        </div>
                      </button>
                    );
                  })
                )}
              </div>

              {/* Sticky Footer Actions */}
              <div
                style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'center',
                  gap: 8,
                  padding: '0.5rem 0.65rem',
                  borderTop: '1px solid var(--border-subtle)',
                  background: 'var(--bg-muted)',
                }}
              >
                <button
                  type="button"
                  className="btn-secondary"
                  onClick={() => setShowQrModal(true)}
                  style={{ fontSize: '0.78rem', padding: '0.32rem 0.65rem', display: 'inline-flex', alignItems: 'center', gap: 5 }}
                >
                  <QrCode size={14} /> Quét QR CCCD
                </button>
                <button
                  type="button"
                  className="btn-primary"
                  onClick={() => {
                    setShowQuickCreate(true);
                    setCreateError('');
                    if (query.trim() && !/^\d+$/.test(query.trim())) {
                      setQuickForm((prev) => ({ ...prev, fullName: query.trim() }));
                    } else if (/^\d{8,11}$/.test(query.trim())) {
                      setQuickForm((prev) => ({ ...prev, phone: query.trim() }));
                    }
                  }}
                  style={{ fontSize: '0.78rem', padding: '0.32rem 0.7rem', display: 'inline-flex', alignItems: 'center', gap: 5 }}
                >
                  <UserPlus size={14} /> + Tạo nhanh KH (Tự sinh mã)
                </button>
              </div>
            </>
          )}
        </div>
      )}

      <CccdQrScannerModal
        isOpen={showQrModal}
        onClose={() => setShowQrModal(false)}
        onParsed={handleCccdParsed}
      />
    </div>
  );
}
