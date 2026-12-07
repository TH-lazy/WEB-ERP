import { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  AlertTriangle,
  BadgeDollarSign,
  BarChart3,
  Package,
  Percent,
  RefreshCw,
  ShoppingBag,
  TrendingDown,
  TrendingUp,
  Wallet,
} from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { orderService } from '../../../services/orderService';
import { accountingService } from '../../../services/accountingService';
import { catalogService } from '../../../services/catalogService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { ORG_CATALOG_SEED } from '../../../data/organizationsConfig';
import { SEED_ORDERS, formatVnd } from '../../../data/multiIndustrySeed';
import KpiMetricCard from '../../../components/charts/KpiMetricCard';
import RevenueProfitTrendChart from '../../../components/charts/RevenueProfitTrendChart';
import ChannelMixDonutChart from '../../../components/charts/ChannelMixDonutChart';
import InventoryValuationChart from '../../../components/charts/InventoryValuationChart';
import './GeneralDashboard.css';

function computeDateRange(presetDays) {
  const to = new Date();
  const from = new Date(to);
  if (presetDays === 1) {
    from.setHours(0, 0, 0, 0);
  } else {
    from.setDate(from.getDate() - presetDays);
  }
  return { fromDate: from.toISOString(), toDate: to.toISOString() };
}

function calcDeltaPct(curr, prev) {
  const p = Number(prev || 0);
  const c = Number(curr || 0);
  if (p === 0) return c > 0 ? 100 : null;
  return ((c - p) / Math.abs(p)) * 100;
}

function GeneralDashboard() {
  const navigate = useNavigate();
  const { activeOrg, activeOrgId, hasPermission } = useTenantAuth();

  const [daysPreset, setDaysPreset] = useState(30);
  const [warehouseRef, setWarehouseRef] = useState('');
  const [channel, setChannel] = useState('');
  const [skuTab, setSkuTab] = useState('profit'); // profit | loss

  const [warehouses, setWarehouses] = useState([]);
  const [salesOverview, setSalesOverview] = useState(null);
  const [invSummary, setInvSummary] = useState(null);
  const [recentOrders, setRecentOrders] = useState([]);
  const [pnlSummary, setPnlSummary] = useState(null);
  const [lossSkuCount, setLossSkuCount] = useState(0);
  const [apiMode, setApiMode] = useState('checking');
  const [accountingAvailable, setAccountingAvailable] = useState(true);
  const [loadWarnings, setLoadWarnings] = useState([]);
  const [loading, setLoading] = useState(false);
  const [lastUpdated, setLastUpdated] = useState(null);

  const canViewCost = hasPermission('pricing.cost.view');

  const loadDashboard = useCallback(async () => {
    setLoading(true);
    setLoadWarnings([]);
    try {
      const { fromDate, toDate } = computeDateRange(daysPreset);
      const [salesRes, invRes, ordersRes, whRes, accRes, priceRes] = await Promise.allSettled([
        orderService.getDashboardOverview({ fromDate, toDate, warehouseRef, channel }),
        inventoryService.getDashboardSummary({ warehouseRef, lowThreshold: 10 }),
        orderService.getOrdersPaged({ page: 1, pageSize: 8, channel }),
        inventoryService.getWarehouses(false),
        accountingService.getIncomeStatement({ days: daysPreset }),
        catalogService.getPricingMatrix({ marginStatus: 'LOSS', page: 1, pageSize: 1 }),
      ]);

      const warnings = [];
      let liveCount = 0;
      const allowSeedFallback = Boolean(import.meta.env.DEV);

      if (salesRes.status === 'fulfilled' && salesRes.value) {
        const sv = salesRes.value;
        setSalesOverview({
          ...sv,
          trend: Array.isArray(sv.trend) ? sv.trend.filter(Boolean) : [],
          byChannel: Array.isArray(sv.byChannel) ? sv.byChannel.filter(Boolean) : [],
          topProfitSkus: Array.isArray(sv.topProfitSkus) ? sv.topProfitSkus.filter(Boolean) : [],
          lossOrLowMarginSkus: Array.isArray(sv.lossOrLowMarginSkus) ? sv.lossOrLowMarginSkus.filter(Boolean) : [],
        });
        liveCount++;
      } else {
        warnings.push(`Doanh thu (OrderService): ${salesRes.reason?.message || 'Không phản hồi'}`);
        if (allowSeedFallback) {
          const rev = SEED_ORDERS.reduce((s, o) => s + Number(o.grandTotal || 0), 0);
          const cogs = Math.round(rev * 0.78);
          setSalesOverview({
            kpi: {
              netRevenue: rev,
              netCogs: cogs,
              grossProfit: rev - cogs,
              grossMarginPct: rev > 0 ? ((rev - cogs) / rev) * 100 : 0,
              validOrders: SEED_ORDERS.length,
              aov: SEED_ORDERS.length > 0 ? rev / SEED_ORDERS.length : 0,
              lossOrderCount: 0,
              exactCogsLineCount: SEED_ORDERS.length,
              totalSalesLineCount: SEED_ORDERS.length,
              prevNetRevenue: Math.round(rev * 0.9),
              prevGrossProfit: Math.round((rev - cogs) * 0.88),
              prevValidOrders: Math.max(1, SEED_ORDERS.length - 1),
            },
            trend: [
              { bucketDate: new Date(Date.now() - 3 * 86400000).toISOString(), netRevenue: Math.round(rev * 0.25), netCogs: Math.round(cogs * 0.25), grossProfit: Math.round((rev - cogs) * 0.25), orderCount: 1 },
              { bucketDate: new Date(Date.now() - 2 * 86400000).toISOString(), netRevenue: Math.round(rev * 0.35), netCogs: Math.round(cogs * 0.35), grossProfit: Math.round((rev - cogs) * 0.35), orderCount: 2 },
              { bucketDate: new Date().toISOString(), netRevenue: Math.round(rev * 0.4), netCogs: Math.round(cogs * 0.4), grossProfit: Math.round((rev - cogs) * 0.4), orderCount: 2 },
            ],
            byChannel: [
              { channel: 'POS', orderCount: Math.ceil(SEED_ORDERS.length / 2), netRevenue: Math.round(rev * 0.65), grossProfit: Math.round((rev - cogs) * 0.65) },
              { channel: 'WEB', orderCount: Math.floor(SEED_ORDERS.length / 2), netRevenue: Math.round(rev * 0.35), grossProfit: Math.round((rev - cogs) * 0.35) },
            ],
            topProfitSkus: [],
            lossOrLowMarginSkus: [],
          });
        } else {
          setSalesOverview({ kpi: {}, trend: [], byChannel: [], topProfitSkus: [], lossOrLowMarginSkus: [] });
        }
      }

      if (invRes.status === 'fulfilled' && invRes.value) {
        const iv = invRes.value;
        setInvSummary({
          ...iv,
          byWarehouse: Array.isArray(iv.byWarehouse) ? iv.byWarehouse.filter(Boolean) : [],
          lowStockItems: Array.isArray(iv.lowStockItems) ? iv.lowStockItems.filter(Boolean) : [],
        });
        liveCount++;
      } else {
        warnings.push(`Tồn kho (InventoryService): ${invRes.reason?.message || 'Không phản hồi'}`);
        if (allowSeedFallback) {
          const orgProds = ORG_CATALOG_SEED.filter((sp) => sp.organizationId === activeOrgId);
          const lowItems = orgProds
            .filter((sp) => (sp.variants?.[0]?.stock ?? 15) <= 10)
            .map((sp) => ({
              skuCode: sp.sku,
              productName: sp.productName,
              warehouseRef: sp.warehouseRef,
              qtyAvailable: sp.variants?.[0]?.stock ?? 5,
            }));
          setInvSummary({
            kpi: {
              totalSkus: orgProds.length,
              totalQtyOnHand: orgProds.reduce((s, p) => s + (p.variants?.[0]?.stock ?? 15), 0),
              totalInventoryValue: orgProds.reduce((s, p) => s + (p.variants?.[0]?.stock ?? 15) * (p.variants?.[0]?.price ?? 0) * 0.7, 0),
              lowStockCount: lowItems.length,
            },
            byWarehouse: [],
            lowStockItems: lowItems,
          });
        } else {
          setInvSummary({ kpi: {}, byWarehouse: [], lowStockItems: [] });
        }
      }

      if (ordersRes.status === 'fulfilled' && Array.isArray(ordersRes.value?.items)) {
        setRecentOrders(ordersRes.value.items.filter(Boolean));
      } else {
        setRecentOrders(allowSeedFallback ? SEED_ORDERS : []);
      }

      if (whRes.status === 'fulfilled' && Array.isArray(whRes.value)) {
        setWarehouses(whRes.value.filter(Boolean));
      } else {
        setWarehouses([]);
      }

      if (accRes.status === 'fulfilled' && accRes.value?.data) {
        setPnlSummary(accRes.value.data);
        setAccountingAvailable(true);
      } else {
        setPnlSummary(null);
        setAccountingAvailable(false);
      }

      if (priceRes.status === 'fulfilled' && priceRes.value?.summary) {
        setLossSkuCount(Number(priceRes.value.summary.lossSkuCount ?? priceRes.value.summary.LossSkuCount ?? 0));
      } else {
        setLossSkuCount(0);
      }

      setLoadWarnings(warnings);
      setApiMode(liveCount === 2 ? 'live' : (liveCount > 0 ? 'partial' : 'mock'));
      setLastUpdated(new Date());
    } catch (err) {
      setLoadWarnings([`Lỗi tổng hợp Dashboard: ${err?.message || 'Không xác định'}`]);
    } finally {
      setLoading(false);
    }
  }, [activeOrgId, daysPreset, warehouseRef, channel]);

  useEffect(() => {
    const t = setTimeout(() => { loadDashboard(); }, 0);
    return () => clearTimeout(t);
  }, [loadDashboard]);

  const sKpi = salesOverview?.kpi || {};
  const iKpi = invSummary?.kpi || {};

  const netRevenue = Number(sKpi.netRevenue ?? sKpi.NetRevenue ?? 0);
  const prevNetRevenue = Number(sKpi.prevNetRevenue ?? sKpi.PrevNetRevenue ?? 0);
  const netCogs = Number(sKpi.netCogs ?? sKpi.NetCogs ?? sKpi.exactCogs ?? sKpi.ExactCogs ?? 0);
  const grossProfit = Number(sKpi.grossProfit ?? sKpi.GrossProfit ?? (netRevenue - netCogs));
  const prevGrossProfit = Number(sKpi.prevGrossProfit ?? sKpi.PrevGrossProfit ?? 0);
  const grossMarginPct = Number(sKpi.grossMarginPct ?? sKpi.GrossMarginPct ?? (netRevenue > 0 ? (grossProfit / netRevenue) * 100 : 0));
  const validOrders = Number(sKpi.validOrders ?? sKpi.ValidOrders ?? 0);
  const prevValidOrders = Number(sKpi.prevValidOrders ?? sKpi.PrevValidOrders ?? 0);
  const aov = Number(sKpi.aov ?? sKpi.Aov ?? 0);
  const lossOrderCount = Number(sKpi.lossOrderCount ?? sKpi.LossOrderCount ?? 0);
  const exactLines = Number(sKpi.exactCogsLineCount ?? sKpi.ExactCogsLineCount ?? 0);
  const totalLines = Number(sKpi.totalSalesLineCount ?? sKpi.TotalSalesLineCount ?? 0);

  const totalInvValue = Number(iKpi.totalInventoryValue ?? iKpi.TotalInventoryValue ?? 0);
  const totalQtyOnHand = Number(iKpi.totalQtyOnHand ?? iKpi.TotalQtyOnHand ?? 0);
  const lowStockCount = Number(iKpi.lowStockCount ?? iKpi.LowStockCount ?? 0);
  const alertTotal = lowStockCount + lossSkuCount;

  const revSpark = useMemo(
    () => (salesOverview?.trend || []).slice(-7).map((t) => ({ v: Number(t.netRevenue ?? t.NetRevenue ?? 0) })),
    [salesOverview]
  );
  const gpSpark = useMemo(
    () => (salesOverview?.trend || []).slice(-7).map((t) => ({ v: Number(t.grossProfit ?? t.GrossProfit ?? 0) })),
    [salesOverview]
  );

  const activeSkuList = skuTab === 'profit'
    ? (salesOverview?.topProfitSkus || [])
    : (salesOverview?.lossOrLowMarginSkus || []);

  const isLoss = grossProfit < 0;

  return (
    <div className="dashboard exec-dashboard">
      {/* Header & Top Filter Bar */}
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Điều hành Tổng quan (Executive BI) — {activeOrg?.organizationName}</h1>
          <p>
            Tổng hợp 100% Server-Side · Mã tổ chức <code>{activeOrg?.organizationCode}</code>
            {lastUpdated ? ` · Cập nhật lúc ${lastUpdated.toLocaleTimeString('vi-VN')}` : ''}
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live'
              ? 'Live Server-Side BI'
              : apiMode === 'partial'
                ? 'Live Một Phần (Có Dịch Vụ Lỗi)'
                : `Offline / Dữ liệu mẫu ${activeOrg?.organizationCode}`}
          </span>
          <Link to="/admin/orders/create" className="btn-primary btn-sm">Mở Quầy POS</Link>
          <Link to="/admin/inventory/receipt" className="btn-outline btn-sm">Nhập GRN</Link>
          <Link to="/admin/pricing/management" className="btn-outline btn-sm">Quản lý Giá</Link>
        </div>
      </div>

      {loadWarnings.length > 0 && (
        <div className="card" style={{ marginBottom: '1rem', padding: '0.75rem 1rem', borderLeft: '4px solid var(--warning)', fontSize: '0.86rem' }}>
          <strong>Cảnh báo nguồn dữ liệu BI:</strong> {loadWarnings.join(' · ')}
        </div>
      )}

      <div className="card exec-filter-bar">
        <div className="exec-preset-group" role="group" aria-label="Khoảng thời gian thống kê">
          {[
            { d: 1, label: 'Hôm nay' },
            { d: 7, label: '7 ngày' },
            { d: 30, label: '30 ngày' },
            { d: 90, label: '90 ngày' },
          ].map((p) => (
            <button
              key={p.d}
              type="button"
              className={`btn-sm ${daysPreset === p.d ? 'btn-primary' : 'btn-outline'}`}
              onClick={() => setDaysPreset(p.d)}
            >
              {p.label}
            </button>
          ))}
        </div>

        <div className="exec-filter-selects">
          <select className="table-input" value={warehouseRef} onChange={(e) => setWarehouseRef(e.target.value)} aria-label="Lọc theo kho">
            <option value="">Tất cả kho</option>
            {warehouses.map((w) => {
              const code = w.warehouseCode ?? w.WarehouseCode;
              return <option key={code} value={code}>{code} — {w.warehouseName ?? w.WarehouseName}</option>;
            })}
          </select>
          <select className="table-input" value={channel} onChange={(e) => setChannel(e.target.value)} aria-label="Lọc theo kênh bán">
            <option value="">Tất cả kênh bán</option>
            <option value="POS">POS tại quầy</option>
            <option value="WEB">Storefront WEB</option>
            <option value="FORMULA">Bán theo công thức</option>
            <option value="B2B">B2B / Sỉ</option>
          </select>
          <button type="button" className="btn-outline btn-sm" onClick={loadDashboard} disabled={loading}>
            <RefreshCw size={14} /> Làm mới
          </button>
        </div>
      </div>

      {/* Tầng 1: 6 Thẻ KPI Cốt lõi (có so sánh kỳ trước & Sparkline) */}
      <div className="exec-kpi-grid">
        <KpiMetricCard
          title="Doanh thu thuần (trừ VAT & trả hàng)"
          value={formatVnd(netRevenue)}
          subtext={`Kỳ trước: ${formatVnd(prevNetRevenue)}`}
          deltaPct={calcDeltaPct(netRevenue, prevNetRevenue)}
          sparklineData={revSpark}
          icon={<TrendingUp size={19} />}
          tone="primary"
        />
        <KpiMetricCard
          title="Giá vốn thực xuất (Exact COGS)"
          value={formatVnd(netCogs)}
          subtext={`${exactLines}/${totalLines} dòng Exact COGS`}
          icon={<BarChart3 size={19} />}
          tone="warning"
        />
        <KpiMetricCard
          title={`${isLoss ? 'Lỗ gộp thực tế' : 'Lợi nhuận gộp'} (Biên ${grossMarginPct.toFixed(1)}%)`}
          value={isLoss ? `-${formatVnd(Math.abs(grossProfit))}` : formatVnd(grossProfit)}
          subtext={lossOrderCount > 0 ? `${lossOrderCount} đơn bán dưới giá vốn` : `Kỳ trước: ${formatVnd(prevGrossProfit)}`}
          deltaPct={calcDeltaPct(grossProfit, prevGrossProfit)}
          sparklineData={gpSpark}
          negativeValue={isLoss}
          icon={isLoss ? <TrendingDown size={19} /> : <Percent size={19} />}
          tone={isLoss ? 'danger' : 'success'}
        />
        <KpiMetricCard
          title="Đơn hàng hợp lệ & AOV"
          value={validOrders.toLocaleString('vi-VN')}
          subtext={`AOV TB: ${formatVnd(aov)}`}
          deltaPct={calcDeltaPct(validOrders, prevValidOrders)}
          icon={<ShoppingBag size={19} />}
          tone="info"
        />
        <KpiMetricCard
          title="Giá trị Tồn kho hiện hành"
          value={formatVnd(totalInvValue)}
          subtext={`${totalQtyOnHand.toLocaleString('vi-VN')} ĐV · ${Number(iKpi.totalSkus ?? iKpi.TotalSkus ?? 0)} SKU`}
          icon={<Package size={19} />}
          tone="primary"
          onClick={() => navigate('/admin/pricing/cost-layers')}
        />
        <KpiMetricCard
          title="Cảnh báo vận hành cần xử lý"
          value={String(alertTotal)}
          subtext={`${lowStockCount} tồn thấp · ${lossSkuCount} SKU bán lỗ`}
          icon={<AlertTriangle size={19} />}
          tone={lossSkuCount > 0 ? 'danger' : 'warning'}
          negativeValue={lossSkuCount > 0}
          onClick={() => navigate(lossSkuCount > 0 ? '/admin/pricing/management' : '/admin/inventory/stock')}
        />
      </div>

      {/* Tầng 2: Biểu đồ Xu hướng Doanh thu - Giá vốn - Lợi nhuận (8:4) */}
      <div className="exec-tier2-grid">
        <RevenueProfitTrendChart data={salesOverview?.trend || []} loading={loading} />
        <ChannelMixDonutChart data={salesOverview?.byChannel || []} loading={loading} />
      </div>

      {/* Tầng 3: Top SKU Sinh lời / Bán lỗ & Phân bổ Giá trị Tồn kho (6:6) */}
      <div className="exec-tier3-grid">
        <div className="card">
          <div className="card-header">
            <div>
              <h3>Phân tích Lời/Lỗ theo Sản phẩm (SKU)</h3>
              <small className="text-muted">Phát hiện ngay SKU biên cao & SKU đang bán lỗ</small>
            </div>
            <div style={{ display: 'flex', gap: '0.35rem' }}>
              <button
                type="button"
                className={`btn-sm ${skuTab === 'profit' ? 'btn-primary' : 'btn-outline'}`}
                onClick={() => setSkuTab('profit')}
              >
                Top sinh lời
              </button>
              <button
                type="button"
                className={`btn-sm ${skuTab === 'loss' ? 'btn-primary' : 'btn-outline'}`}
                onClick={() => setSkuTab('loss')}
              >
                Cảnh báo lỗ & biên thấp
              </button>
            </div>
          </div>

          {activeSkuList.length === 0 ? (
            <div className="empty-state" style={{ padding: '1.75rem' }}>
              {skuTab === 'loss'
                ? 'Tuyệt vời! Không có SKU nào đang bán lỗ hoặc biên lợi nhuận thấp trong kỳ.'
                : 'Chưa có dữ liệu bán hàng theo SKU trong kỳ đã chọn.'}
            </div>
          ) : (
            <div style={{ overflowX: 'auto' }}>
              <table className="data-table">
                <thead>
                  <tr>
                    <th>SKU / Sản phẩm</th>
                    <th className="num-cell">SL</th>
                    {canViewCost && <th className="num-cell">Giá vốn TB</th>}
                    <th className="num-cell">Lãi / Lỗ</th>
                    <th>Thao tác</th>
                  </tr>
                </thead>
                <tbody>
                  {activeSkuList.slice(0, 6).map((sk) => {
                    const sku = sk.skuCode ?? sk.SkuCode;
                    const gp = Number(sk.grossProfit ?? sk.GrossProfit ?? 0);
                    const pct = Number(sk.grossMarginPct ?? sk.GrossMarginPct ?? 0);
                    const neg = gp < 0;
                    return (
                      <tr key={sk.variantRef ?? sk.VariantRef ?? sku}>
                        <td>
                          <strong style={{ display: 'block', fontSize: '0.84rem' }}>{sk.productName ?? sk.ProductName}</strong>
                          <small className="text-muted"><code>{sku}</code></small>
                        </td>
                        <td className="num-cell tabular">{Number(sk.qtySold ?? sk.QtySold ?? 0).toLocaleString('vi-VN')}</td>
                        {canViewCost && <td className="num-cell tabular">{formatVnd(Number(sk.avgUnitCost ?? sk.AvgUnitCost ?? 0))}</td>}
                        <td className="num-cell tabular" style={{ color: neg ? 'var(--error)' : 'var(--success)', fontWeight: 700 }}>
                          {neg ? `-${formatVnd(Math.abs(gp))}` : formatVnd(gp)}
                          <small style={{ display: 'block', fontWeight: 500 }}>({pct.toFixed(1)}%)</small>
                        </td>
                        <td>
                          <Link to={`/admin/pricing/management?sku=${encodeURIComponent(sku || '')}`} className="btn-outline btn-sm">
                            <BadgeDollarSign size={13} /> Giá
                          </Link>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: '1.1rem' }}>
          <InventoryValuationChart warehouses={invSummary?.byWarehouse || []} loading={loading} />

          <div className="card">
            <div className="card-header">
              <h3>Cảnh báo Tồn kho thấp (≤ 10)</h3>
              <span className="badge badge-warning">{lowStockCount} SKU</span>
            </div>
            <div className="alert-list">
              {(invSummary?.lowStockItems || []).length === 0 ? (
                <p className="text-muted" style={{ fontSize: '0.85rem' }}>Tất cả mặt hàng đều vượt ngưỡng tồn kho an toàn.</p>
              ) : (
                (invSummary.lowStockItems || []).slice(0, 4).map((item, idx) => (
                  <div key={`${item.skuCode || item.SkuCode}-${idx}`} className="alert-item">
                    <div>
                      <strong style={{ fontSize: '0.85rem', display: 'block' }}>
                        {item.productName || item.ProductName || item.skuCode}
                      </strong>
                      <span className="text-muted" style={{ fontSize: '0.78rem' }}>
                        Kho {item.warehouseRef || item.WarehouseRef} · Khả dụng:{' '}
                        <strong className="text-error tabular">{Number(item.qtyAvailable ?? item.QtyAvailable ?? 0)}</strong>
                      </span>
                    </div>
                    <Link to="/admin/inventory/receipt" className="btn-primary btn-sm">Nhập GRN</Link>
                  </div>
                ))
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Tầng 4: Đơn hàng gần đây & Tóm tắt Sức khỏe Tài chính (GL P&L) */}
      <div className="dashboard-grid" style={{ marginTop: '1.1rem' }}>
        <div className="card">
          <div className="card-header">
            <h3>Đơn bán hàng gần đây</h3>
            <Link to="/admin/orders/list" className="btn-text">Xem toàn bộ</Link>
          </div>
          <div className="recent-list">
            {recentOrders.slice(0, 6).map((o) => {
              const id = o.orderId || o.OrderId;
              const no = o.orderNo || o.OrderNo;
              const cus = o.customerName || o.CustomerName || 'Khách lẻ';
              const wh = o.warehouseRef || o.WarehouseRef || 'HCM-MAIN';
              const total = Number(o.grandTotal ?? o.GrandTotal ?? 0);
              const status = o.orderStatus || o.OrderStatus;
              return (
                <div key={id} className="recent-item">
                  <div className="item-info">
                    <div className="item-icon"><ShoppingBag size={17} /></div>
                    <div className="item-details">
                      <p className="item-name">{no} — {cus}</p>
                      <p className="item-meta">Kho: {wh} · Kênh: {o.channel || o.Channel || 'POS'} · {status}</p>
                    </div>
                  </div>
                  <span className="badge badge-success tabular">{formatVnd(total)}</span>
                </div>
              );
            })}
          </div>
        </div>

        <div className="card">
          <div className="card-header">
            <h3>Sức khỏe Tài chính (Sổ cái GL & P&L)</h3>
            <Link to="/admin/accounting/ledger" className="btn-text">Mở Sổ cái</Link>
          </div>
          {!accountingAvailable || !pnlSummary ? (
            <div className="empty-state" style={{ padding: '1.5rem' }}>
              <Wallet size={22} style={{ marginBottom: 6, opacity: 0.6 }} />
              <p className="text-muted" style={{ fontSize: '0.84rem', margin: 0 }}>
                AccountingService chưa kết nối hoặc chưa có bút toán P&L — các biểu đồ Doanh thu & Kho vẫn hoạt động bình thường.
              </p>
            </div>
          ) : (
            <div className="exec-fin-list">
              <div className="exec-fin-row">
                <span>Doanh thu thuần GL (511 − 521)</span>
                <strong className="tabular">{formatVnd(Number(pnlSummary.netRevenue ?? pnlSummary.NetRevenue ?? 0))}</strong>
              </div>
              <div className="exec-fin-row">
                <span>Giá vốn hàng bán GL (TK 632)</span>
                <strong className="tabular">{formatVnd(Number(pnlSummary.cogs ?? pnlSummary.Cogs ?? 0))}</strong>
              </div>
              <div className="exec-fin-row">
                <span>Chi phí vận hành (641 + 642)</span>
                <strong className="tabular">
                  {formatVnd(
                    Number(pnlSummary.sellingExpense ?? pnlSummary.SellingExpense ?? 0) +
                    Number(pnlSummary.adminExpense ?? pnlSummary.AdminExpense ?? 0)
                  )}
                </strong>
              </div>
              <div className="exec-fin-row exec-fin-row--total">
                <span>Lợi nhuận thuần P&L</span>
                <strong
                  className="tabular"
                  style={{
                    color: Number(pnlSummary.netProfit ?? pnlSummary.NetProfit ?? 0) < 0 ? 'var(--error)' : 'var(--success)',
                  }}
                >
                  {Number(pnlSummary.netProfit ?? pnlSummary.NetProfit ?? 0) < 0
                    ? `-${formatVnd(Math.abs(Number(pnlSummary.netProfit ?? pnlSummary.NetProfit ?? 0)))}`
                    : formatVnd(Number(pnlSummary.netProfit ?? pnlSummary.NetProfit ?? 0))}
                </strong>
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

export default GeneralDashboard;
