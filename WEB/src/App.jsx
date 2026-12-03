import { Suspense, lazy } from 'react';
import { BrowserRouter as Router, Link, Navigate, Route, Routes } from 'react-router-dom';
import { TenantAuthProvider, useTenantAuth } from './context/TenantAuthContext';
import { AppearanceProvider } from './context/AppearanceContext';
import { AdminRoute, CustomerRoute } from './components/RouteGuards';
import StorefrontLayout from './components/StorefrontLayout';
import Layout from './components/Layout';
import AppearanceDrawer from './components/AppearanceDrawer';

import HomePage from './modules/shop/pages/HomePage';

import './styles/global.css';

// Storefront (Khách hàng)
const ProductListingPage = lazy(() => import('./modules/shop/pages/ProductListingPage'));
const ProductDetailPage = lazy(() => import('./modules/shop/pages/ProductDetailPage'));
const CartPage = lazy(() => import('./modules/shop/pages/CartPage'));
const CheckoutPage = lazy(() => import('./modules/shop/pages/CheckoutPage'));
const CustomerPortalPage = lazy(() => import('./modules/shop/pages/CustomerPortalPage'));
const CustomerLoginPage = lazy(() => import('./modules/shop/pages/CustomerLoginPage'));

// Admin Backoffice — 4 Nhóm quyền: PURCHASE / MANAGE / REPORT / SALES
const InventoryDashboard = lazy(() => import('./modules/inventory/pages/InventoryDashboard'));
const StockList = lazy(() => import('./modules/inventory/pages/StockList'));
const GoodsReceipt = lazy(() => import('./modules/inventory/pages/GoodsReceipt'));
const PurchaseOrder = lazy(() => import('./modules/inventory/pages/PurchaseOrder'));
const StockIssue = lazy(() => import('./modules/inventory/pages/StockIssue'));
const DeliveryOrder = lazy(() => import('./modules/inventory/pages/DeliveryOrder'));
const StockAdjustment = lazy(() => import('./modules/inventory/pages/StockAdjustment'));
const StockTransfer = lazy(() => import('./modules/inventory/pages/StockTransfer'));
const OrderList = lazy(() => import('./modules/sales/pages/OrderList'));
const CreateOrder = lazy(() => import('./modules/sales/pages/CreateOrder'));
const InvoicePage = lazy(() => import('./modules/sales/pages/InvoicePage'));
const ReturnRefund = lazy(() => import('./modules/sales/pages/ReturnRefund'));
const CustomerList = lazy(() => import('./modules/crm/pages/CustomerList'));
const DebtManagement = lazy(() => import('./modules/crm/pages/DebtManagement'));
const LoyaltyPoints = lazy(() => import('./modules/crm/pages/LoyaltyPoints'));
const ProductManagement = lazy(() => import('./modules/masterdata/pages/ProductManagement'));
const CategoryManagement = lazy(() => import('./modules/masterdata/pages/CategoryManagement'));
const StorefrontDisplayManagement = lazy(() => import('./modules/masterdata/pages/StorefrontDisplayManagement'));
const WarehouseMgmt = lazy(() => import('./modules/masterdata/pages/WarehouseMgmt'));
const SupplierMgmt = lazy(() => import('./modules/masterdata/pages/SupplierMgmt'));
const FormulaPosPage = lazy(() => import('./modules/sales/pages/FormulaPosPage'));
const GeneralDashboard = lazy(() => import('./modules/reports/pages/GeneralDashboard'));
const SalesReport = lazy(() => import('./modules/reports/pages/SalesReport'));
const InventoryReport = lazy(() => import('./modules/reports/pages/InventoryReport'));
const DailyClosing = lazy(() => import('./modules/reports/pages/DailyClosing'));
const RolePermission = lazy(() => import('./modules/system/pages/RolePermission'));
const UserManagement = lazy(() => import('./modules/system/pages/UserManagement'));
const AuditLogsPage = lazy(() => import('./modules/system/pages/AuditLogsPage'));
const Settings = lazy(() => import('./modules/system/pages/Settings'));
const LoginPage = lazy(() => import('./modules/system/pages/LoginPage'));
const AccountingLedger = lazy(() => import('./modules/accounting/pages/AccountingLedger'));
const WorkflowFilesPage = lazy(() => import('./modules/platform/pages/WorkflowFilesPage'));
const SubscriptionPage = lazy(() => import('./modules/platform/pages/SubscriptionPage'));
const HandheldScannerPage = lazy(() => import('./modules/handheld/pages/HandheldScannerPage'));
const SecurityCenterPage = lazy(() => import('./modules/system/pages/SecurityCenterPage'));

const adminRoutes = [
  // 1. Nhập hàng (PURCHASE)
  { path: 'purchase/suppliers', group: 'PURCHASE', element: <SupplierMgmt /> },
  { path: 'purchase/orders', group: 'PURCHASE', element: <PurchaseOrder /> },
  { path: 'inventory/receipt', group: 'PURCHASE', element: <GoodsReceipt /> },

  // 2. Quản lý (MANAGE) — bao gồm Quản trị & Thiết lập lọc theo permission thực tế
  { path: 'master/products', group: 'MANAGE', element: <ProductManagement /> },
  { path: 'master/categories', group: 'MANAGE', permission: 'product.products.view', element: <CategoryManagement /> },
  { path: 'master/storefront-display', group: 'MANAGE', permission: 'product.products.view', element: <StorefrontDisplayManagement /> },
  { path: 'master/warehouses', group: 'MANAGE', element: <WarehouseMgmt /> },
  { path: 'inventory/stock', group: 'MANAGE', element: <StockList /> },
  { path: 'inventory/issue', group: 'MANAGE', element: <StockIssue /> },
  { path: 'inventory/delivery-order', group: 'MANAGE', element: <DeliveryOrder /> },
  { path: 'inventory/transfer', group: 'MANAGE', element: <StockTransfer /> },
  { path: 'inventory/adjustment', group: 'MANAGE', element: <StockAdjustment /> },
  { path: 'system/users', group: 'MANAGE', permission: 'identity.users.manage', element: <UserManagement /> },
  { path: 'system/roles', group: 'MANAGE', permission: 'identity.roles.manage', element: <RolePermission /> },
  { path: 'system/settings', group: 'MANAGE', permission: 'settings.system.view', element: <Settings /> },
  { path: 'system/audit-logs', group: 'MANAGE', permission: 'identity.audit.view', element: <AuditLogsPage /> },
  { path: 'platform/workflows', group: 'MANAGE', element: <WorkflowFilesPage /> },
  { path: 'system/subscription', group: 'MANAGE', element: <SubscriptionPage /> },
  { path: 'system/security', group: 'MANAGE', element: <SecurityCenterPage /> },
  { path: 'handheld', group: 'MANAGE', element: <HandheldScannerPage /> },

  // 3. Báo cáo (REPORT)
  { path: 'dashboard', group: 'REPORT', element: <GeneralDashboard /> },
  { path: 'inventory/dashboard', group: 'REPORT', element: <InventoryDashboard /> },
  { path: 'reports/sales', group: 'REPORT', element: <SalesReport /> },
  { path: 'reports/inventory', group: 'REPORT', element: <InventoryReport /> },
  { path: 'reports/closing', group: 'REPORT', element: <DailyClosing /> },
  { path: 'accounting/ledger', group: 'REPORT', element: <AccountingLedger /> },

  // 4. Bán hàng (SALES)
  { path: 'orders/create', group: 'SALES', element: <CreateOrder /> },
  { path: 'orders/formula-pos', group: 'SALES', element: <FormulaPosPage /> },
  { path: 'orders/list', group: 'SALES', element: <OrderList /> },
  { path: 'orders/invoices', group: 'SALES', element: <InvoicePage /> },
  { path: 'orders/returns', group: 'SALES', element: <ReturnRefund /> },
  { path: 'crm/list', group: 'SALES', element: <CustomerList /> },
  { path: 'crm/loyalty', group: 'SALES', element: <LoyaltyPoints /> },
  { path: 'crm/debt', group: 'SALES', element: <DebtManagement /> },
];

function RouteFallback() {
  return (
    <div className="route-loader card" role="status" aria-live="polite" style={{ margin: '2rem auto', maxWidth: 420 }}>
      <div className="route-loader__spinner" aria-hidden="true" />
      <div>
        <h3 style={{ fontSize: '1rem', marginBottom: '0.15rem' }}>Đang tải phân hệ</h3>
        <p className="text-muted" style={{ fontSize: '0.84rem' }}>Vui lòng chờ trong giây lát...</p>
      </div>
    </div>
  );
}

function AdminShell() {
  return (
    <AdminRoute>
      <Layout>
        <Suspense fallback={<RouteFallback />}>
          <Routes>
            <Route index element={<Navigate to="/admin/dashboard" replace />} />
            {adminRoutes.map(({ path, group, permission, element }) => (
              <Route
                key={path}
                path={path}
                element={<AdminRoute requiredGroup={group} requiredPermission={permission}>{element}</AdminRoute>}
              />
            ))}
            <Route
              path="*"
              element={(
                <div className="card empty-state" style={{ maxWidth: 520, margin: '2rem auto' }}>
                  <h2>404 — Trang quản trị không tồn tại</h2>
                  <p className="text-muted">Đường dẫn bạn vừa mở không nằm trong danh mục phân hệ quản trị.</p>
                  <Link to="/admin/dashboard" className="btn-primary">
                    Về Tổng quan Quản trị
                  </Link>
                </div>
              )}
            />
          </Routes>
        </Suspense>
      </Layout>
    </AdminRoute>
  );
}

function StorefrontShell() {
  return (
    <StorefrontLayout>
      <Suspense fallback={<RouteFallback />}>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/products" element={<ProductListingPage />} />
          <Route path="/products/:productId" element={<ProductDetailPage />} />
          <Route path="/account/login" element={<CustomerLoginPage />} />

          {/* Các tuyến bắt buộc Khách hàng đăng nhập */}
          <Route path="/cart" element={<CustomerRoute><CartPage /></CustomerRoute>} />
          <Route path="/checkout" element={<CustomerRoute><CheckoutPage /></CustomerRoute>} />
          <Route path="/account" element={<CustomerRoute><CustomerPortalPage /></CustomerRoute>} />

          {/* Redirect tương thích đường dẫn cũ */}
          <Route path="/shop/home" element={<Navigate to="/" replace />} />
          <Route path="/shop/products" element={<Navigate to="/products" replace />} />
          <Route path="/shop/cart" element={<Navigate to="/cart" replace />} />
          <Route path="/shop/checkout" element={<Navigate to="/checkout" replace />} />
          <Route path="/login" element={<Navigate to="/admin/login" replace />} />
          <Route path="/reports/dashboard" element={<Navigate to="/admin/dashboard" replace />} />
          <Route path="/orders/list" element={<Navigate to="/admin/orders/list" replace />} />
          <Route path="/orders/create" element={<Navigate to="/admin/orders/create" replace />} />
          <Route path="/inventory/stock" element={<Navigate to="/admin/inventory/stock" replace />} />
          <Route path="/inventory/receipt" element={<Navigate to="/admin/inventory/receipt" replace />} />
          <Route path="/master/products" element={<Navigate to="/admin/master/products" replace />} />

          <Route
            path="*"
            element={(
              <div className="card empty-state" style={{ maxWidth: 520, margin: '2.5rem auto' }}>
                <h2>404 — Không tìm thấy trang</h2>
                <p className="text-muted">Trang sản phẩm hoặc liên kết bạn truy cập hiện không tồn tại.</p>
                <Link to="/" className="btn-primary">
                  Quay về Trang chủ mua sắm
                </Link>
              </div>
            )}
          />
        </Routes>
      </Suspense>
    </StorefrontLayout>
  );
}

function AppRouter() {
  const { portalMode } = useTenantAuth();

  if (portalMode === 'STOREFRONT') {
    return (
      <Suspense fallback={<RouteFallback />}>
        <Routes>
          <Route path="/admin/*" element={<Navigate to="/" replace />} />
          <Route path="/*" element={<StorefrontShell />} />
        </Routes>
      </Suspense>
    );
  }

  if (portalMode === 'ADMIN') {
    return (
      <Suspense fallback={<RouteFallback />}>
        <Routes>
          <Route path="/admin/login" element={<LoginPage />} />
          <Route path="/login" element={<Navigate to="/admin/login" replace />} />
          <Route path="/admin/*" element={<AdminShell />} />
          <Route path="*" element={<Navigate to="/admin/dashboard" replace />} />
        </Routes>
      </Suspense>
    );
  }

  // Dev Hub (:5173): hỗ trợ song song Storefront & Admin để lập trình và kiểm thử nhanh
  return (
    <Suspense fallback={<RouteFallback />}>
      <Routes>
        <Route path="/admin/login" element={<LoginPage />} />
        <Route path="/admin/*" element={<AdminShell />} />
        <Route path="/*" element={<StorefrontShell />} />
      </Routes>
    </Suspense>
  );
}

function App() {
  return (
    <TenantAuthProvider>
      <AppearanceProvider>
        <Router>
          <AppearanceDrawer />
          <AppRouter />
        </Router>
      </AppearanceProvider>
    </TenantAuthProvider>
  );
}

export default App;
