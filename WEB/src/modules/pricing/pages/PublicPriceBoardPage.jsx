import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Clock, RefreshCw, Sparkles, TrendingDown, TrendingUp } from 'lucide-react';
import { catalogService } from '../../../services/catalogService';

const fmt = (n) => Math.round(Number(n) || 0).toLocaleString('vi-VN');

const THEME_STYLES = {
  gold: {
    bg: 'linear-gradient(135deg, #1a0f00 0%, #3b1f04 45%, #1c1104 100%)',
    panelBg: 'rgba(255, 251, 235, 0.06)',
    border: 'rgba(245, 158, 11, 0.35)',
    accent: '#fbbf24',
    sellColor: '#fde68a',
    buyColor: '#86efac',
    text: '#fef3c7',
    muted: '#d6bc8b',
  },
  fresh: {
    bg: 'linear-gradient(135deg, #052e16 0%, #064e3b 50%, #022c22 100%)',
    panelBg: 'rgba(236, 253, 245, 0.07)',
    border: 'rgba(52, 211, 153, 0.35)',
    accent: '#34d399',
    sellColor: '#a7f3d0',
    buyColor: '#93c5fd',
    text: '#ecfdf5',
    muted: '#99d5be',
  },
  retail: {
    bg: 'linear-gradient(135deg, #0f172a 0%, #1e293b 55%, #0f172a 100%)',
    panelBg: 'rgba(248, 250, 252, 0.06)',
    border: 'rgba(96, 165, 250, 0.32)',
    accent: '#60a5fa',
    sellColor: '#93c5fd',
    buyColor: '#86efac',
    text: '#f8fafc',
    muted: '#94a3b8',
  },
};

/**
 * Màn hình Bảng Giá Niêm Yết công khai dành cho TV / Kiosk cửa hàng (/price-board).
 * - Không cần đăng nhập, KHÔNG sidebar quản trị, tự động làm mới mỗi 30 giây.
 * - TUYỆT ĐỐI không nhận hoặc hiển thị bất kỳ dữ liệu giá vốn / biên lợi nhuận nào (AC-P04).
 */
export default function PublicPriceBoardPage({ overrideOrgCode, overrideTheme, embedded = false }) {
  const [searchParams] = useSearchParams();
  const orgCode = overrideOrgCode || searchParams.get('org') || searchParams.get('orgCode') || 'STORE-JEWELRY';
  const branchCode = searchParams.get('branch') || searchParams.get('branchCode') || '';
  const dateParam = searchParams.get('date') || '';
  const themeParam = overrideTheme || searchParams.get('theme') || '';

  const [data, setData] = useState({ organization: null, items: [], updatedTodayCount: 0, carriedForwardCount: 0 });
  const [clock, setClock] = useState(() => new Date());
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadData = useCallback(async () => {
    try {
      const res = await catalogService.getPublicPriceBoard({
        orgCode,
        branchCode: branchCode || undefined,
        businessDate: dateParam || undefined,
      });
      setData(res);
      setError('');
    } catch (err) {
      setError(err?.message || 'Không tải được Bảng Giá Niêm Yết.');
    } finally {
      setLoading(false);
    }
  }, [orgCode, branchCode, dateParam]);

  useEffect(() => {
    loadData();
    const refreshId = setInterval(loadData, 30000);
    const clockId = setInterval(() => setClock(new Date()), 1000);
    return () => {
      clearInterval(refreshId);
      clearInterval(clockId);
    };
  }, [loadData]);

  const resolvedThemeKey = useMemo(() => {
    if (themeParam && THEME_STYLES[themeParam]) return themeParam;
    const ind = data?.organization?.primaryIndustryCode || '';
    if (ind === 'IND-JEWELRY') return 'gold';
    if (ind === 'IND-FNB') return 'fresh';
    return 'retail';
  }, [themeParam, data]);

  const palette = THEME_STYLES[resolvedThemeKey] || THEME_STYLES.gold;
  const isJewelry = (data?.organization?.primaryIndustryCode || '') === 'IND-JEWELRY' || resolvedThemeKey === 'gold';

  const groupedItems = useMemo(() => {
    const map = new Map();
    (data.items || []).forEach((it) => {
      const key = it.boardGroupName || 'BẢNG GIÁ NIÊM YẾT';
      if (!map.has(key)) map.set(key, []);
      map.get(key).push(it);
    });
    return Array.from(map.entries());
  }, [data.items]);

  return (
    <div
      style={{
        minHeight: embedded ? '100%' : '100vh',
        background: palette.bg,
        color: palette.text,
        padding: embedded ? '1.25rem' : '1.75rem 2.25rem',
        fontFamily: 'system-ui, -apple-system, Segoe UI, Roboto, sans-serif',
        display: 'flex',
        flexDirection: 'column',
        gap: '1.25rem',
      }}
    >
      {/* Header Banner */}
      <div
        style={{
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          flexWrap: 'wrap',
          gap: '1rem',
          borderBottom: `2px solid ${palette.border}`,
          paddingBottom: '1rem',
        }}
      >
        <div>
          <div style={{ fontSize: '0.88rem', letterSpacing: 1.8, textTransform: 'uppercase', color: palette.accent, fontWeight: 700 }}>
            {data?.organization?.organizationName || orgCode} {branchCode ? `· CHI NHÁNH ${branchCode}` : ''}
          </div>
          <h1 style={{ margin: '0.2rem 0 0', fontSize: embedded ? '1.75rem' : '2.3rem', fontWeight: 900, letterSpacing: 0.5 }}>
            {isJewelry ? 'BẢNG GIÁ VÀNG & TRANG SỨC HÔM NAY' : 'BẢNG GIÁ NIÊM YẾT HÔM NAY'}
          </h1>
          {data?.organization?.hotline && (
            <div style={{ fontSize: '0.88rem', color: palette.muted, marginTop: 4 }}>
              Hotline: {data.organization.hotline} · {data.organization.headquarters || ''}
            </div>
          )}
        </div>

        <div style={{ textAlign: 'right' }}>
          <div style={{ fontSize: '1.7rem', fontWeight: 800, display: 'inline-flex', alignItems: 'center', gap: 8, color: palette.accent }}>
            <Clock size={22} /> {clock.toLocaleTimeString('vi-VN')}
          </div>
          <div style={{ fontSize: '0.92rem', color: palette.muted }}>
            Ngày {clock.toLocaleDateString('vi-VN', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric' })}
          </div>
          <div style={{ fontSize: '0.78rem', color: palette.muted, marginTop: 4, display: 'inline-flex', alignItems: 'center', gap: 6 }}>
            <RefreshCw size={12} /> Tự động cập nhật 30 giây/lần · Đơn vị tính: VNĐ
          </div>
        </div>
      </div>

      {error && (
        <div
          role="alert"
          style={{
            padding: '1rem',
            borderRadius: 12,
            background: 'rgba(220, 38, 38, 0.2)',
            border: '1px solid rgba(248, 113, 113, 0.5)',
            color: '#fecaca',
          }}
        >
          {error}
        </div>
      )}

      {loading ? (
        <div style={{ textAlign: 'center', padding: '4rem 1rem', fontSize: '1.2rem', color: palette.muted }}>
          Đang tải Bảng Giá Niêm Yết...
        </div>
      ) : groupedItems.length === 0 ? (
        <div style={{ textAlign: 'center', padding: '4rem 1rem', fontSize: '1.1rem', color: palette.muted }}>
          Chưa có mặt hàng nào được công bố lên Bảng Giá TV cho cửa hàng <strong>{orgCode}</strong>.
        </div>
      ) : (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem', flex: 1 }}>
          {groupedItems.map(([groupName, items]) => (
            <div
              key={groupName}
              style={{
                background: palette.panelBg,
                border: `1px solid ${palette.border}`,
                borderRadius: 16,
                overflow: 'hidden',
              }}
            >
              <div
                style={{
                  padding: '0.7rem 1.25rem',
                  background: 'rgba(0, 0, 0, 0.25)',
                  borderBottom: `1px solid ${palette.border}`,
                  fontWeight: 800,
                  fontSize: '1.05rem',
                  letterSpacing: 1,
                  color: palette.accent,
                }}
              >
                {groupName}
              </div>

              <table style={{ width: '100%', borderCollapse: 'collapse' }}>
                <thead>
                  <tr style={{ borderBottom: `1px solid ${palette.border}`, fontSize: '0.9rem', color: palette.muted }}>
                    <th style={{ textAlign: 'left', padding: '0.85rem 1.25rem' }}>Loại hàng / Mặt hàng</th>
                    <th style={{ textAlign: 'center', padding: '0.85rem 0.75rem' }}>ĐVT</th>
                    {isJewelry && <th style={{ textAlign: 'right', padding: '0.85rem 1.25rem' }}>MUA VÀO (VNĐ)</th>}
                    <th style={{ textAlign: 'right', padding: '0.85rem 1.25rem' }}>BÁN RA (VNĐ)</th>
                    <th style={{ textAlign: 'right', padding: '0.85rem 1.25rem' }}>BIẾN ĐỘNG</th>
                  </tr>
                </thead>
                <tbody>
                  {items.map((it) => {
                    const isToday = it.priceSourceStatus === 'UPDATED_TODAY';
                    const delta = Number(it.sellDelta) || 0;
                    return (
                      <tr
                        key={it.itemCode}
                        style={{
                          borderBottom: `1px solid ${palette.border}`,
                          background: isToday ? 'rgba(251, 191, 36, 0.08)' : 'transparent',
                        }}
                      >
                        <td style={{ padding: '1rem 1.25rem' }}>
                          <div style={{ fontSize: '1.22rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap' }}>
                            <span>{it.itemName}</span>
                            {isToday && (
                              <span
                                style={{
                                  fontSize: '0.72rem',
                                  padding: '0.18rem 0.55rem',
                                  borderRadius: 999,
                                  background: palette.accent,
                                  color: '#111827',
                                  fontWeight: 800,
                                  display: 'inline-flex',
                                  alignItems: 'center',
                                  gap: 4,
                                }}
                              >
                                <Sparkles size={11} /> Đổi giá hôm nay
                              </span>
                            )}
                          </div>
                          <div style={{ fontSize: '0.82rem', color: palette.muted, marginTop: 2 }}>
                            {it.itemCode} {it.goldPurityPercent ? `· Hàm lượng ${it.goldPurityPercent}%` : ''}
                          </div>
                        </td>
                        <td style={{ textAlign: 'center', padding: '1rem 0.75rem', fontSize: '1rem', fontWeight: 700, color: palette.muted }}>
                          {it.unitCode}
                        </td>
                        {isJewelry && (
                          <td style={{ textAlign: 'right', padding: '1rem 1.25rem', fontSize: '1.45rem', fontWeight: 800, color: palette.buyColor, fontVariantNumeric: 'tabular-nums' }}>
                            {fmt(it.buyPrice)}
                          </td>
                        )}
                        <td style={{ textAlign: 'right', padding: '1rem 1.25rem', fontSize: '1.55rem', fontWeight: 900, color: palette.sellColor, fontVariantNumeric: 'tabular-nums' }}>
                          {fmt(it.sellPrice)}
                        </td>
                        <td style={{ textAlign: 'right', padding: '1rem 1.25rem', fontSize: '1rem', fontWeight: 700, whiteSpace: 'nowrap' }}>
                          {delta > 0 ? (
                            <span style={{ color: '#4ade80', display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                              <TrendingUp size={16} /> +{fmt(delta)}
                            </span>
                          ) : delta < 0 ? (
                            <span style={{ color: '#f87171', display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                              <TrendingDown size={16} /> {fmt(delta)}
                            </span>
                          ) : (
                            <span style={{ color: palette.muted }}>—</span>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          ))}
        </div>
      )}

      <div style={{ textAlign: 'center', fontSize: '0.82rem', color: palette.muted, paddingTop: 6 }}>
        Giá niêm yết có thể thay đổi theo biến động thị trường · Kính chào Quý khách!
      </div>
    </div>
  );
}
