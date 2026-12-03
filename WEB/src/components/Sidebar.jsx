/* eslint-disable react-refresh/only-export-components */
import { memo, useState } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import {
  ArrowDownCircle,
  ArrowRightLeft,
  ArrowUpCircle,
  BarChart3,
  BookOpen,
  Building2,
  ChevronDown,
  ChevronRight,
  ClipboardList,
  CreditCard,
  Crown,
  FileBarChart,
  GitPullRequest,
  Home,
  Layers,
  LayoutDashboard,
  LayoutTemplate,
  LogOut,
  Package,
  PanelLeftClose,
  PanelLeftOpen,
  Receipt,
  Scale,
  Settings,
  ShieldCheck,
  ShoppingCart,
  Smartphone,
  Star,
  Truck,
  Users,
  X,
} from 'lucide-react';
import { useTenantAuth } from '../context/TenantAuthContext';
import { useAppearance } from '../context/AppearanceContext';
import './Sidebar.css';

const defaultOpenGroups = {
  PURCHASE: true,
  MANAGE: true,
  REPORT: true,
  SALES: true,
};

// 4 Nhóm quyền Quản trị chuẩn theo kiến trúc phân luồng (Dùng chung cho Sidebar, Breadcrumb & Ctrl+K)
export const ADMIN_MENU_GROUPS = [
  {
    id: 'PURCHASE',
    title: '1. Nhập hàng',
    shortTitle: 'Nhập hàng',
    icon: Truck,
    items: [
      { label: 'Nhà cung cấp', path: '/admin/purchase/suppliers', icon: Truck },
      { label: 'Đơn mua hàng (PO)', path: '/admin/purchase/orders', icon: ClipboardList },
      { label: 'Nhập kho (GRN)', path: '/admin/inventory/receipt', icon: ArrowDownCircle },
    ],
  },
  {
    id: 'MANAGE',
    title: '2. Quản lý',
    shortTitle: 'Quản lý',
    icon: Package,
    items: [
      { label: 'Danh mục sản phẩm', path: '/admin/master/products', icon: Package, permission: 'product.products.view' },
      { label: 'Quản lý danh mục ngành', path: '/admin/master/categories', icon: Layers, permission: 'product.products.view' },
      { label: 'Quản lý hiển thị Storefront', path: '/admin/master/storefront-display', icon: LayoutTemplate, permission: 'product.products.view' },
      { label: 'Kho hàng', path: '/admin/master/warehouses', icon: Home, permission: 'inventory.stock.view' },
      { label: 'Danh sách tồn kho', path: '/admin/inventory/stock', icon: ClipboardList, permission: 'inventory.stock.view' },
      { label: 'Xuất kho (Issue)', path: '/admin/inventory/issue', icon: ArrowUpCircle, permission: 'inventory.stock.issue' },
      { label: 'Giao hàng (DO)', path: '/admin/inventory/delivery-order', icon: Truck, permission: 'inventory.stock.issue' },
      { label: 'Điều chuyển kho', path: '/admin/inventory/transfer', icon: ArrowRightLeft, permission: 'inventory.stock.transfer' },
      { label: 'Kiểm kê kho', path: '/admin/inventory/adjustment', icon: ShieldCheck, permission: 'inventory.stock.adjust' },
      { label: 'Người dùng & Phạm vi', path: '/admin/system/users', icon: Users, permission: 'identity.users.manage' },
      { label: 'Vai trò & Ma trận quyền', path: '/admin/system/roles', icon: ShieldCheck, permission: 'identity.roles.manage' },
      { label: 'Thiết lập & Tính năng', path: '/admin/system/settings', icon: Settings, permission: 'settings.system.view' },
      { label: 'Nhật ký phân quyền', path: '/admin/system/audit-logs', icon: ClipboardList, permission: 'identity.audit.view' },
      { label: 'Phê duyệt & Kho Tài liệu', path: '/admin/platform/workflows', icon: GitPullRequest },
      { label: 'Gói thuê bao SaaS', path: '/admin/system/subscription', icon: Crown },
      { label: 'Bảo mật, Phiên & MFA', path: '/admin/system/security', icon: ShieldCheck },
      { label: 'Handheld PWA (Quét mã)', path: '/admin/handheld', icon: Smartphone },
    ],
  },
  {
    id: 'REPORT',
    title: '3. Báo cáo',
    shortTitle: 'Báo cáo',
    icon: BarChart3,
    items: [
      { label: 'Tổng quan ERP', path: '/admin/dashboard', icon: LayoutDashboard },
      { label: 'Chứng từ kho', path: '/admin/inventory/dashboard', icon: LayoutDashboard },
      { label: 'Báo cáo doanh thu', path: '/admin/reports/sales', icon: BarChart3 },
      { label: 'Báo cáo tồn kho', path: '/admin/reports/inventory', icon: FileBarChart },
      { label: 'Kết ca ngày', path: '/admin/reports/closing', icon: ShieldCheck },
      { label: 'Sổ cái Kế toán (GL & P&L)', path: '/admin/accounting/ledger', icon: BookOpen },
    ],
  },
  {
    id: 'SALES',
    title: '4. Bán hàng',
    shortTitle: 'Bán hàng',
    icon: ShoppingCart,
    items: [
      { label: 'Bán hàng tại quầy (POS)', path: '/admin/orders/create', icon: ShoppingCart },
      { label: 'Bán hàng công thức / Cân ký', path: '/admin/orders/formula-pos', icon: Scale },
      { label: 'Danh sách đơn hàng', path: '/admin/orders/list', icon: ClipboardList },
      { label: 'Hóa đơn GTGT', path: '/admin/orders/invoices', icon: Receipt },
      { label: 'Trả hàng & Hoàn tiền', path: '/admin/orders/returns', icon: ArrowRightLeft },
      { label: 'Khách hàng (CRM)', path: '/admin/crm/list', icon: Users },
      { label: 'Điểm thưởng Loyalty', path: '/admin/crm/loyalty', icon: Star },
      { label: 'Công nợ phải thu', path: '/admin/crm/debt', icon: CreditCard },
    ],
  },
];

function Sidebar({ mobileOpen = false, onCloseMobile }) {
  const navigate = useNavigate();
  const { activeOrg, adminUser, hasAdminGroup, hasPermission, logoutAdmin } = useTenantAuth();
  const { preferences, updatePreference } = useAppearance();
  const [openGroups, setOpenGroups] = useState(defaultOpenGroups);

  const collapsed = preferences.sidebarCollapsed;

  const primaryInd = activeOrg?.primaryIndustryCode || '';
  const formulaPosLabel = primaryInd === 'IND-JEWELRY'
    ? 'Bán Vàng & Chế tác (Giá phiên)'
    : primaryInd === 'IND-FNB'
      ? 'Bán Cân ký & Giá chợ theo ngày'
      : 'Bán hàng Theo giá thời điểm';

  const visibleGroups = ADMIN_MENU_GROUPS
    .filter((group) => hasAdminGroup(group.id))
    .map((group) => ({
      ...group,
      items: group.items
        .filter((item) => !item.permission || hasPermission(item.permission))
        .map((item) => (item.path === '/admin/orders/formula-pos' ? { ...item, label: formulaPosLabel } : item)),
    }))
    .filter((group) => group.items.length > 0);

  const toggleGroup = (groupId) => {
    if (collapsed) {
      updatePreference({ sidebarCollapsed: false }, { syncRemote: false });
      setOpenGroups((current) => ({ ...current, [groupId]: true }));
      return;
    }
    setOpenGroups((current) => ({
      ...current,
      [groupId]: !current[groupId],
    }));
  };

  const handleLogout = () => {
    logoutAdmin();
    navigate('/admin/login', { replace: true });
  };

  const initials = (adminUser?.displayName || adminUser?.username || 'AD')
    .split(/\s+/)
    .map((part) => part[0])
    .join('')
    .slice(0, 2)
    .toUpperCase();

  return (
    <aside className={`sidebar ${collapsed ? 'sidebar-collapsed' : 'sidebar-expanded'} ${mobileOpen ? 'mobile-open' : ''}`}>
      <div className="sidebar-brand">
        <div className="brand-logo">
          <Package size={20} />
        </div>
        {!collapsed && (
          <div className="brand-copy">
            <h2>ERP ELITE</h2>
            <small>Backoffice Workspace</small>
          </div>
        )}
        <button
          type="button"
          className="sidebar-collapse-btn hide-mobile"
          onClick={() => updatePreference({ sidebarCollapsed: !collapsed }, { syncRemote: false })}
          title={collapsed ? 'Mở rộng thanh điều hướng' : 'Thu gọn thanh điều hướng'}
        >
          {collapsed ? <PanelLeftOpen size={16} /> : <PanelLeftClose size={16} />}
        </button>
        {mobileOpen && (
          <button type="button" className="sidebar-collapse-btn show-mobile" onClick={onCloseMobile} aria-label="Đóng menu">
            <X size={17} />
          </button>
        )}
      </div>

      {/* Tenant Isolation Scope Card */}
      {!collapsed && (
        <div className="sidebar-org-box">
          <div className="sidebar-org-code">
            <Building2 size={13} />
            <span>{activeOrg?.organizationCode || 'ORG'}</span>
          </div>
          <div className="sidebar-org-name">{activeOrg?.organizationName}</div>
          <div className="sidebar-org-meta">
            Cô lập dữ liệu · {(activeOrg?.industries || []).length} ngành hàng
          </div>
        </div>
      )}

      <nav className="sidebar-nav" aria-label="Điều hướng Quản trị ERP">
        {visibleGroups.map((group) => {
          const GroupIcon = group.icon;
          const isOpen = collapsed ? true : Boolean(openGroups[group.id]);

          return (
            <div key={group.id} className={`nav-group ${isOpen ? 'open' : ''}`}>
              {!collapsed && (
                <button
                  type="button"
                  className="group-header"
                  onClick={() => toggleGroup(group.id)}
                  aria-expanded={isOpen}
                >
                  <span className="group-icon">
                    <GroupIcon size={16} />
                  </span>
                  <span className="group-title">{group.title}</span>
                  <span className="group-arrow">
                    {isOpen ? <ChevronDown size={14} /> : <ChevronRight size={14} />}
                  </span>
                </button>
              )}

              <div className="group-items">
                {group.items.map((item) => {
                  const ItemIcon = item.icon;
                  return (
                    <NavLink
                      key={item.path}
                      to={item.path}
                      title={collapsed ? `${group.shortTitle}: ${item.label}` : undefined}
                      onClick={onCloseMobile}
                      className={({ isActive }) => `sub-link ${isActive ? 'active' : ''}`}
                    >
                      <span className="sub-icon">
                        <ItemIcon size={16} />
                      </span>
                      {!collapsed && <span className="sub-text">{item.label}</span>}
                    </NavLink>
                  );
                })}
              </div>
            </div>
          );
        })}
      </nav>

      <div className="sidebar-footer">
        <div className="user-mini-profile">
          <div className="user-avatar-sm" title={adminUser?.displayName || adminUser?.username}>
            {initials}
          </div>
          {!collapsed && (
            <div className="user-meta">
              <p className="user-name">{adminUser?.displayName || adminUser?.username || 'Quản trị viên'}</p>
              <p className="user-status">{(adminUser?.roles || ['STAFF']).join(', ')}</p>
            </div>
          )}
          {!collapsed && (
            <button
              type="button"
              className="sidebar-logout-btn"
              title="Đăng xuất Quản trị"
              onClick={handleLogout}
            >
              <LogOut size={15} />
            </button>
          )}
        </div>
      </div>
    </aside>
  );
}

export default memo(Sidebar);
