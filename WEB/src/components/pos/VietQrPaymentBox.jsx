import { useMemo, useState } from 'react';
import { QrCode, AlertCircle } from 'lucide-react';

/**
 * Hộp hiển thị mã VietQR động (Benchmark B2, ERP-SPEC-002 §11.2, AC-P10).
 * Đọc Payment.BankBin, Payment.BankAccountNo, Payment.BankAccountName từ SettingsService.
 * Khi chưa cấu hình hoặc offline -> fallback text rõ ràng, không bao giờ chặn thu tiền.
 */
export default function VietQrPaymentBox({
  bankBin = '970436',
  bankAccountNo = '',
  bankAccountName = '',
  amount = 0,
  addInfo = '',
  size = 200,
  compact = false,
  emptyHint = '',
}) {
  const [imgError, setImgError] = useState(false);

  const cleanBin = String(bankBin || '').trim();
  const cleanAcc = String(bankAccountNo || '').trim();
  const cleanName = String(bankAccountName || '').trim();
  const safeAmount = Math.max(0, Math.round(Number(amount) || 0));

  const qrUrl = useMemo(() => {
    if (!cleanBin || !cleanAcc || safeAmount <= 0) return '';
    const params = new URLSearchParams();
    params.set('amount', String(safeAmount));
    if (addInfo) params.set('addInfo', String(addInfo).slice(0, 60));
    if (cleanName) params.set('accountName', cleanName);
    return `https://img.vietqr.io/image/${encodeURIComponent(cleanBin)}-${encodeURIComponent(cleanAcc)}-compact2.png?${params.toString()}`;
  }, [cleanBin, cleanAcc, cleanName, safeAmount, addInfo]);

  if (!cleanAcc) {
    return (
      <div
        style={{
          padding: compact ? '0.6rem' : '0.8rem',
          borderRadius: 10,
          border: '1px dashed var(--border-subtle)',
          background: 'var(--bg-muted)',
          fontSize: '0.8rem',
          display: 'flex',
          alignItems: 'flex-start',
          gap: 8,
        }}
      >
        <AlertCircle size={16} style={{ color: '#d97706', flexShrink: 0, marginTop: 2 }} />
        <div>
          <strong>Chưa cấu hình tài khoản ngân hàng VietQR</strong>
          <div className="text-muted" style={{ fontSize: '0.75rem', marginTop: 2 }}>
            {emptyHint || (
              <>
                Vào <em>Hệ thống → Cài đặt (Payment.BankBin / BankAccountNo / BankAccountName)</em> để kích hoạt mã VietQR động. Bạn vẫn có thể xác nhận chuyển khoản thủ công.
              </>
            )}
          </div>
        </div>
      </div>
    );
  }

  return (
    <div
      style={{
        padding: compact ? '0.6rem' : '0.85rem',
        borderRadius: 12,
        border: '1px solid rgba(37, 99, 235, 0.25)',
        background: '#ffffff',
        color: '#0f172a',
        textAlign: 'center',
      }}
    >
      <div style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontWeight: 700, fontSize: '0.82rem', marginBottom: 6 }}>
        <QrCode size={15} color="#2563eb" /> Quét mã VietQR chuyển khoản nhanh
      </div>
      {qrUrl && !imgError ? (
        <div style={{ display: 'flex', justifyContent: 'center', margin: '0.25rem 0' }}>
          <img
            src={qrUrl}
            alt={`VietQR ${cleanAcc}`}
            width={size}
            height={size}
            style={{ objectFit: 'contain', borderRadius: 8, maxWidth: '100%', height: 'auto' }}
            onError={() => setImgError(true)}
          />
        </div>
      ) : (
        <div style={{ padding: '0.6rem', fontSize: '0.78rem', color: '#64748b' }}>
          Không tải được ảnh VietQR (ngoại tuyến) — vui lòng chuyển khoản theo thông tin bên dưới.
        </div>
      )}
      <div style={{ fontSize: '0.78rem', lineHeight: 1.45, marginTop: 4 }}>
        <div><strong>STK:</strong> {cleanAcc} (BIN {cleanBin})</div>
        {cleanName && <div><strong>Chủ TK:</strong> {cleanName}</div>}
        <div>
          <strong>Số tiền:</strong>{' '}
          <span style={{ color: '#2563eb', fontWeight: 800 }}>{safeAmount.toLocaleString('vi-VN')} đ</span>
        </div>
        {addInfo && <div style={{ fontSize: '0.74rem', color: '#475569' }}>ND: {addInfo}</div>}
      </div>
    </div>
  );
}
