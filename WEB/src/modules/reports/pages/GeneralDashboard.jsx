import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowUpRight,
  Layers,
  Package,
  ShoppingBag,
  TrendingUp,
} from 'lucide-react';
import { inventoryService } from '../../../services/inventoryService';
import { catalogService } from '../../../services/catalogService';
import { orderService } from '../../../services/orderService';
import { useTenantAuth } from '../../../context/TenantAuthContext';
import { ORG_CATALOG_SEED } from '../../../data/organizationsConfig';
import { SEED_ORDERS, formatVnd } from '../../../data/multiIndustrySeed';
import './GeneralDashboard.css';

function StatCard({ title, value, subtext, icon, tone = 'primary' }) {
  const toneMap = {
    primary: { bg: 'var(--primary-soft)', fg: 'var(--primary)' },
    success: { bg: 'var(--success-soft)', fg: 'var(--success)' },
    info: { bg: 'var(--info-soft)', fg: 'var(--info)' },
    warning: { bg: 'var(--warning-soft)', fg: 'var(--warning)' },
  }[tone];

  return (
    <div className="card stat-card">
      <div className="stat-header">
        <div className="stat-icon" style={{ background: toneMap.bg, color: toneMap.fg }}>
          {icon}
        </div>
        <div className="stat-change positive">
          <ArrowUpRight size={14} />
          {subtext}
        </div>
      </div>
      <div>
        <h3 className="stat-value">{value}</h3>
        <p className="stat-title">{title}</p>
      </div>
    </div>
  );
}

function GeneralDashboard() {
  const { activeOrg, activeOrgId } = useTenantAuth();
  const [balances, setBalances] = useState([]);
  const [productsCount, setProductsCount] = useState(0);
  const [orders, setOrders] = useState([]);
  const [ordersTotal, setOrdersTotal] = useState(0);
  const [balancesTotal, setBalancesTotal] = useState(0);
  const [apiMode, setApiMode] = useState('checking');

  useEffect(() => {
    let active = true;
    (async () => {
      try {
        const [bPaged, pPaged, oPaged] = await Promise.all([
          inventoryService.getBalancesPaged({ page: 1, pageSize: 50 }),
          catalogService.getProductsPaged({ page: 1, pageSize: 10 }),
          orderService.getOrdersPaged({ page: 1, pageSize: 20 }),
        ]);
        if (!active) return;
        const bItems = Array.isArray(bPaged?.items) ? bPaged.items : [];
        const oItems = Array.isArray(oPaged?.items) ? oPaged.items : [];
        setBalances(bItems);
        setBalancesTotal(Number(bPaged?.totalCount ?? bItems.length));
        setProductsCount(Number(pPaged?.totalCount ?? (pPaged?.items?.length || 0)));
        setOrders(oItems);
        setOrdersTotal(Number(oPaged?.totalCount ?? oItems.length));
        setApiMode('live');
      } catch {
        if (!active) return;
        const orgProds = ORG_CATALOG_SEED.filter((sp) => sp.organizationId === activeOrgId);
        setBalances(
          orgProds.map((sp) => ({
            skuCode: sp.sku,
            productNameSnapshot: sp.productName,
            warehouseRef: sp.warehouseRef,
            qtyOnHand: sp.variants?.[0]?.stock ?? 15,
            qtyReserved: 0,
            qtyAvailable: sp.variants?.[0]?.stock ?? 15,
          }))
        );
        setBalancesTotal(orgProds.length);
        setProductsCount(orgProds.length);
        setOrders(SEED_ORDERS);
        setOrdersTotal(SEED_ORDERS.length);
        setApiMode('mock');
      }
    })();
    return () => {
      active = false;
    };
  }, [activeOrgId]);

  const totalStock = balances.reduce((sum, b) => sum + Number(b.qtyOnHand ?? b.QtyOnHand ?? 0), 0);
  const totalRevenue = orders
    .filter((o) => (o.orderStatus || o.OrderStatus) !== 'CANCELLED')
    .reduce((sum, o) => sum + Number(o.grandTotal ?? o.GrandTotal ?? 0), 0);
  const lowStockItems = balances.filter((b) => Number(b.qtyAvailable ?? b.QtyAvailable ?? 0) <= 10);

  return (
    <div className="dashboard">
      <div className="page-header-actions">
        <div className="header-title">
          <h1>Điều hành Tổng quan — {activeOrg?.organizationName}</h1>
          <p>
            Mã định danh <code>{activeOrg?.organizationCode}</code> · {(activeOrg?.industries || []).length} ngành kinh doanh · Dữ liệu cô lập theo <code>OrganizationId</code>.
          </p>
        </div>
        <div className="header-buttons">
          <span className={`badge ${apiMode === 'live' ? 'badge-success' : 'badge-warning'}`}>
            {apiMode === 'live' ? 'Live Microservices' : `Dữ liệu mẫu ${activeOrg?.organizationCode}`}
          </span>
          <Link to="/admin/orders/create" className="btn-primary btn-sm">
            Mở Quầy POS
          </Link>
        </div>
      </div>

      <div className="stats-grid">
        <StatCard
          title="Tổng tồn kho thực tế"
          value={totalStock.toLocaleString('vi-VN')}
          subtext={`${balancesTotal.toLocaleString('vi-VN')} dòng kho`}
          icon={<Package size={20} />}
          tone="primary"
        />
        <StatCard
          title={`Danh mục đang hiển thị`}
          value={productsCount.toLocaleString('vi-VN')}
          subtext={`${(activeOrg?.industries || []).length} ngành`}
          icon={<Layers size={20} />}
          tone="success"
        />
        <StatCard
          title="Doanh thu đơn hàng hợp lệ"
          value={formatVnd(totalRevenue)}
          subtext={`${ordersTotal.toLocaleString('vi-VN')} chứng từ`}
          icon={<TrendingUp size={20} />}
          tone="info"
        />
        <StatCard
          title="Mặt hàng chạm ngưỡng cảnh báo (≤ 10)"
          value={lowStockItems.length.toString()}
          subtext="Cần bổ sung PO"
          icon={<AlertTriangle size={20} />}
          tone="warning"
        />
      </div>

      <div className="dashboard-grid">
        <div className="card">
          <div className="card-header">
            <h3>Đơn bán hàng gần đây</h3>
            <Link to="/admin/orders/list" className="btn-text">Xem toàn bộ</Link>
          </div>
          <div className="recent-list">
            {orders.slice(0, 6).map((o) => {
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
                      <p className="item-meta">Kho xuất: {wh} · Trạng thái: {status}</p>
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
            <h3>Cảnh báo tồn kho thấp</h3>
            <span className="badge badge-warning">{lowStockItems.length} SKU</span>
          </div>
          <div className="alert-list">
            {lowStockItems.length === 0 ? (
              <p className="text-muted" style={{ fontSize: '0.86rem' }}>Tất cả mặt hàng đều vượt ngưỡng tồn kho an toàn.</p>
            ) : (
              lowStockItems.slice(0, 5).map((item, idx) => (
                <div key={`${item.skuCode || item.SkuCode}-${idx}`} className="alert-item">
                  <div>
                    <strong style={{ fontSize: '0.86rem', display: 'block' }}>
                      {item.productNameSnapshot || item.ProductNameSnapshot || item.skuCode}
                    </strong>
                    <span className="text-muted" style={{ fontSize: '0.78rem' }}>
                      Kho {item.warehouseRef || item.WarehouseRef} · Khả dụng:{' '}
                      <strong className="text-error tabular">{Number(item.qtyAvailable ?? item.QtyAvailable ?? 0)}</strong>
                    </span>
                  </div>
                  <Link to="/admin/inventory/receipt" className="btn-primary btn-sm">
                    Nhập GRN
                  </Link>
                </div>
              ))
            )}
          </div>
        </div>
      </div>
    </div>
  );
}

export default GeneralDashboard;
