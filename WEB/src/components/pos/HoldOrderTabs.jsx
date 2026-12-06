import { Clock, PauseCircle, Trash2 } from 'lucide-react';

/**
 * Thanh quản lý tối đa 5 đơn treo (Hold Orders) lưu tại localStorage (IMP-UX-003).
 */
export default function HoldOrderTabs({
  heldOrders = [],
  onHoldCurrent,
  onRestoreHold,
  onDeleteHold,
  canHoldCurrent = false,
  maxHolds = 5,
}) {
  return (
    <div
      style={{
        display: 'flex',
        alignItems: 'center',
        gap: 6,
        flexWrap: 'wrap',
        padding: '0.45rem 0.65rem',
        borderRadius: 10,
        background: 'var(--surface-2, #f8fafc)',
        border: '1px solid var(--border, #e2e8f0)',
      }}
    >
      <button
        type="button"
        className="btn-secondary"
        disabled={!canHoldCurrent || heldOrders.length >= maxHolds}
        onClick={onHoldCurrent}
        title="Lưu tạm đơn hiện tại (F8)"
        style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.78rem', padding: '0.32rem 0.65rem' }}
      >
        <PauseCircle size={14} /> Lưu tạm (F8) [{heldOrders.length}/{maxHolds}]
      </button>

      {heldOrders.length === 0 ? (
        <span className="text-muted" style={{ fontSize: '0.77rem' }}>
          Chưa có đơn treo — nhấn F8 để tạm giữ đơn khi khách đổi ý.
        </span>
      ) : (
        heldOrders.map((h, idx) => (
          <div
            key={h.id}
            style={{
              display: 'inline-flex',
              alignItems: 'center',
              gap: 4,
              borderRadius: 8,
              border: '1px solid rgba(37, 99, 235, 0.3)',
              background: 'var(--surface, #fff)',
              padding: '0.2rem 0.45rem',
              fontSize: '0.77rem',
            }}
          >
            <button
              type="button"
              onClick={() => onRestoreHold?.(h.id)}
              style={{
                border: 'none',
                background: 'transparent',
                cursor: 'pointer',
                display: 'inline-flex',
                alignItems: 'center',
                gap: 4,
                padding: '0.1rem 0.25rem',
                fontWeight: 600,
                color: 'var(--primary, #2563eb)',
              }}
              title="Khôi phục đơn treo này"
            >
              <Clock size={12} />
              Đơn #{idx + 1} · {h.label || `${h.itemCount || 0} dòng`}
            </button>
            <button
              type="button"
              onClick={() => onDeleteHold?.(h.id)}
              style={{
                border: 'none',
                background: 'transparent',
                cursor: 'pointer',
                color: '#dc2626',
                padding: 2,
                display: 'inline-flex',
              }}
              title="Xóa đơn treo"
              aria-label={`Xóa đơn treo ${idx + 1}`}
            >
              <Trash2 size={12} />
            </button>
          </div>
        ))
      )}
    </div>
  );
}
