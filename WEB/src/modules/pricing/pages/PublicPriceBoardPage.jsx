import { useCallback, useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Clock, Package, RefreshCw, Sparkles, TrendingDown, TrendingUp } from 'lucide-react';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { getIndustryCapabilities } from '../../../config/industryCapabilities';
import { useIndustryTerminology } from '../../../context/TerminologyContext';
import './PublicPriceBoard.css';

const fmt = (n) => Math.round(Number(n) || 0).toLocaleString('vi-VN');

/**
 * Màn hình Bảng Giá Niêm Yết / Storefront Showcase công khai dành cho TV & Màn hình phụ (/price-board).
 * - Không cần đăng nhập, KHÔNG sidebar quản trị, tự động làm mới mỗi 30 giây.
 * - TUYỆT ĐỐI 0 dữ liệu giá vốn / biên lợi nhuận (AC-P04).
 * - Tự động chuyển sang Storefront Showcase (sản phẩm nổi bật) cho các ngành không dùng bảng giá ngày (VD: PC, Mobile, Fashion).
 */
export default function PublicPriceBoardPage({ overrideOrgCode, overrideTheme, embedded = false }) {
  const [searchParams] = useSearchParams();
  const { activeOrg } = useTenantAuth();

  const orgCode = overrideOrgCode || searchParams.get('org') || searchParams.get('orgCode') || activeOrg?.organizationCode || '';
  const branchCode = searchParams.get('branch') || searchParams.get('branchCode') || '';
  const dateParam = searchParams.get('date') || '';
  const themeParam = overrideTheme || searchParams.get('theme') || '';

  const [data, setData] = useState({ organization: null, items: [], updatedTodayCount: 0, carriedForwardCount: 0 });
  const [showcaseItems, setShowcaseItems] = useState([]);
  const [clock, setClock] = useState(() => new Date());
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  // DEF-V9-002: Cô lập hoàn toàn ngữ cảnh tổ chức theo ?org= (không mượn activeOrg trong localStorage khi khác orgCode)
  const isDifferentOrg = Boolean(
    orgCode &&
    activeOrg?.organizationCode &&
    orgCode.trim().toUpperCase() !== String(activeOrg.organizationCode).trim().toUpperCase()
  );
  const resolvedIndustry =
    data?.organization?.primaryIndustryCode ||
    (isDifferentOrg ? '' : activeOrg?.primaryIndustryCode || '');
  const resolvedOrgId =
    data?.organization?.organizationId ||
    (isDifferentOrg ? '' : activeOrg?.organizationId || '');

  const { t } = useIndustryTerminology(resolvedIndustry, resolvedOrgId);
  const capabilities = useMemo(() => getIndustryCapabilities(resolvedIndustry), [resolvedIndustry]);

  const loadData = useCallback(async () => {
    if (!orgCode) {
      setLoading(false);
      setError('Vui lòng chọn cửa hàng hoặc truyền tham số ?org=<MA_CUA_HANG> để hiển thị Bảng giá.');
      return;
    }
    try {
      const res = await catalogService.getPublicPriceBoard({
        orgCode,
        branchCode: branchCode || undefined,
        businessDate: dateParam || undefined,
      });
      setData(res);
      setError('');

      const ind = res?.organization?.primaryIndustryCode || (isDifferentOrg ? '' : activeOrg?.primaryIndustryCode || '');
      const caps = getIndustryCapabilities(ind);
      if (!caps.hasDailyPriceBoard || !res?.items || res.items.length === 0) {
        const orgId = res?.organization?.organizationId || (isDifferentOrg ? '' : activeOrg?.organizationId || '');
        if (orgId) {
          const paged = await catalogService
            .getProductsPaged({
              organizationId: orgId,
              forStorefront: true,
              page: 1,
              pageSize: 8,
              sortBy: 'newest',
            })
            .catch(() => ({ items: [] }));
          setShowcaseItems(Array.isArray(paged?.items) ? paged.items : []);
        }
      } else {
        setShowcaseItems([]);
      }
    } catch (err) {
      setError(err?.message || 'Không tải được dữ liệu hiển thị cửa hàng.');
    } finally {
      setLoading(false);
    }
  }, [orgCode, branchCode, dateParam, isDifferentOrg, activeOrg?.organizationId, activeOrg?.primaryIndustryCode]);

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
    if (themeParam && ['gold', 'fresh', 'retail'].includes(themeParam)) return themeParam;
    return capabilities.priceBoardTheme || 'retail';
  }, [themeParam, capabilities]);

  const groupedItems = useMemo(() => {
    const map = new Map();
    (data.items || []).forEach((it) => {
      const key = it.boardGroupName || t('pricing.board.title', 'BẢNG GIÁ NIÊM YẾT');
      if (!map.has(key)) map.set(key, []);
      map.get(key).push(it);
    });
    return Array.from(map.entries());
  }, [data.items, t]);

  const showShowcaseMode = !loading && groupedItems.length === 0 && (!capabilities.hasDailyPriceBoard || showcaseItems.length > 0);
  const headingTitle = showShowcaseMode
    ? t('display.idle.title', 'SẢN PHẨM NỔI BẬT & ƯU ĐÃI HÔM NAY')
    : t('pricing.board.title', 'BẢNG GIÁ NIÊM YẾT HÔM NAY');

  return (
    <div className={`public-board-root theme-${resolvedThemeKey}${embedded ? ' is-embedded' : ''}`}>
      {/* Header Banner */}
      <div className="public-board-header">
        <div>
          <div className="public-board-org">
            {data?.organization?.organizationName || activeOrg?.organizationName || orgCode || 'ERP ELITE'}
            {branchCode ? ` · CHI NHÁNH ${branchCode}` : ''}
          </div>
          <h1 className="public-board-title">{headingTitle}</h1>
          {(data?.organization?.hotline || activeOrg?.hotline) && (
            <div className="public-board-muted" style={{ fontSize: '0.9rem', marginTop: 4 }}>
              Hotline: {data?.organization?.hotline || activeOrg?.hotline}
              {(data?.organization?.headquarters || activeOrg?.headquarters)
                ? ` · ${data?.organization?.headquarters || activeOrg?.headquarters}`
                : ''}
            </div>
          )}
        </div>

        <div style={{ textAlign: 'right' }}>
          <div className="public-board-clock">
            <Clock size={22} /> {clock.toLocaleTimeString('vi-VN')}
          </div>
          <div className="public-board-muted" style={{ fontSize: '0.92rem' }}>
            Ngày {clock.toLocaleDateString('vi-VN', { weekday: 'long', day: '2-digit', month: '2-digit', year: 'numeric' })}
          </div>
          <div className="public-board-muted" style={{ fontSize: '0.78rem', marginTop: 4, display: 'inline-flex', alignItems: 'center', gap: 6 }}>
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
            background: 'rgba(220, 38, 38, 0.22)',
            border: '1px solid rgba(248, 113, 113, 0.55)',
            color: '#fee2e2',
          }}
        >
          {error}
        </div>
      )}

      {loading ? (
        <div className="public-board-muted" style={{ textAlign: 'center', padding: '4rem 1rem', fontSize: '1.2rem' }}>
          Đang tải dữ liệu hiển thị cửa hàng...
        </div>
      ) : showShowcaseMode ? (
        showcaseItems.length > 0 ? (
          <div className="public-board-showcase-grid">
            {showcaseItems.map((p) => {
              const price = Number(p.minPrice ?? p.MinPrice ?? 0);
              const isComingSoon =
                String(p.storefrontVisibility || p.StorefrontVisibility || '').toUpperCase() === 'COMING_SOON' ||
                String(p.lifecycleStatus || p.LifecycleStatus || '').toUpperCase() === 'INCOMING_HOLD';
              return (
                <div key={p.productId || p.ProductId} className="public-board-showcase-card">
                  <div className="public-board-showcase-thumb">
                    {p.primaryImageUrl || p.PrimaryImageUrl ? (
                      <img src={p.primaryImageUrl || p.PrimaryImageUrl} alt={p.productName || p.ProductName} />
                    ) : (
                      <Package size={42} style={{ opacity: 0.5 }} />
                    )}
                  </div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 6 }}>
                    <span className="public-board-muted" style={{ fontSize: '0.76rem', fontWeight: 700 }}>
                      {p.productCode || p.ProductCode}
                    </span>
                    {isComingSoon && (
                      <span
                        style={{
                          fontSize: '0.7rem',
                          fontWeight: 800,
                          padding: '0.15rem 0.5rem',
                          borderRadius: 999,
                          background: '#f59e0b',
                          color: '#111827',
                        }}
                      >
                        {t('storefront.comingSoon.badge', 'Sắp ra mắt')}
                      </span>
                    )}
                  </div>
                  <div style={{ fontSize: '1.05rem', fontWeight: 800, lineHeight: 1.35, color: '#ffffff' }}>
                    {p.productName || p.ProductName}
                  </div>
                  <div className="public-board-showcase-price" style={{ marginTop: 'auto' }}>
                    {price > 0 ? `${fmt(price)}đ` : 'Liên hệ tại quầy'}
                  </div>
                </div>
              );
            })}
          </div>
        ) : (
          <div className="public-board-muted" style={{ textAlign: 'center', padding: '4rem 1rem', fontSize: '1.15rem' }}>
            {t('display.idle.subtitle', 'Kính chào Quý khách! Nhân viên quầy sẵn sàng phục vụ.')}
          </div>
        )
      ) : (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem', flex: 1 }}>
          {groupedItems.map(([groupName, items]) => (
            <div key={groupName} className="public-board-panel">
              <div className="public-board-group-header">{groupName}</div>
              <table className="public-board-table">
                <thead>
                  <tr>
                    <th style={{ textAlign: 'left' }}>{t('pos.item.label', 'Mặt hàng')}</th>
                    <th style={{ textAlign: 'center' }}>{t('pos.unit.label', 'ĐVT')}</th>
                    {capabilities.priceBoardShowsBuyPrice && (
                      <th style={{ textAlign: 'right' }}>{t('pricing.board.buyPrice', 'MUA VÀO')} (VNĐ)</th>
                    )}
                    <th style={{ textAlign: 'right' }}>{t('pricing.board.sellPrice', 'BÁN RA')} (VNĐ)</th>
                    <th style={{ textAlign: 'right' }}>BIẾN ĐỘNG</th>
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
                          background: isToday ? 'rgba(251, 191, 36, 0.1)' : 'transparent',
                        }}
                      >
                        <td>
                          <div style={{ fontSize: '1.22rem', fontWeight: 800, display: 'flex', alignItems: 'center', gap: 10, flexWrap: 'wrap', color: '#ffffff' }}>
                            <span>{it.itemName}</span>
                            {isToday && (
                              <span
                                style={{
                                  fontSize: '0.72rem',
                                  padding: '0.18rem 0.55rem',
                                  borderRadius: 999,
                                  background: 'var(--pb-accent)',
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
                          <div className="public-board-muted" style={{ fontSize: '0.82rem', marginTop: 2 }}>
                            {it.itemCode}
                            {capabilities.priceBoardShowsPurity && it.goldPurityPercent ? ` · Hàm lượng ${it.goldPurityPercent}%` : ''}
                          </div>
                        </td>
                        <td className="public-board-muted" style={{ textAlign: 'center', fontSize: '1rem', fontWeight: 700 }}>
                          {it.unitCode}
                        </td>
                        {capabilities.priceBoardShowsBuyPrice && (
                          <td style={{ textAlign: 'right', fontSize: '1.45rem', fontWeight: 800, color: 'var(--pb-buy)', fontVariantNumeric: 'tabular-nums' }}>
                            {fmt(it.buyPrice)}
                          </td>
                        )}
                        <td style={{ textAlign: 'right', fontSize: '1.55rem', fontWeight: 900, color: 'var(--pb-sell)', fontVariantNumeric: 'tabular-nums' }}>
                          {fmt(it.sellPrice)}
                        </td>
                        <td style={{ textAlign: 'right', fontSize: '1rem', fontWeight: 700, whiteSpace: 'nowrap' }}>
                          {delta > 0 ? (
                            <span style={{ color: '#4ade80', display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                              <TrendingUp size={16} /> +{fmt(delta)}
                            </span>
                          ) : delta < 0 ? (
                            <span style={{ color: '#f87171', display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                              <TrendingDown size={16} /> {fmt(delta)}
                            </span>
                          ) : (
                            <span className="public-board-muted">—</span>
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

      <div className="public-board-muted" style={{ textAlign: 'center', fontSize: '0.84rem', paddingTop: 6 }}>
        {t('receipt.footer.note', 'Giá niêm yết công khai, minh bạch · Kính chào Quý khách!')}
      </div>
    </div>
  );
}
