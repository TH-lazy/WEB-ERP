import { Suspense, lazy, useEffect, useState } from 'react';
import { BrowserRouter as Router, Link, Navigate, Route, Routes, useParams } from 'react-router-dom';
import { TenantAuthProvider, useTenantAuth } from './context/TenantAuthContext';
import { SuperAdminAuthProvider } from './context/SuperAdminAuthContext';
import { AppearanceProvider } from './context/AppearanceContext';
import { TerminologyProvider } from './context/TerminologyContext';
import { AdminRoute, CustomerRoute } from './components/RouteGuards';
import StorefrontLayout from './components/StorefrontLayout';
import Layout from './components/Layout';
import AppearanceDrawer from './components/AppearanceDrawer';
import ErrorBoundary from './components/ErrorBoundary';
import { ADMIN_ROUTE_DEFINITIONS } from './config/adminNavigation';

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
const TradingGridPosPage = lazy(() => import('./modules/sales/pages/TradingGridPosPage'));
const GeneralDashboard = lazy(() => import('./modules/reports/pages/GeneralDashboard'));
const SalesReport = lazy(() => import('./modules/reports/pages/SalesReport'));
const InventoryReport = lazy(() => import('./modules/reports/pages/InventoryReport'));
const DailyClosing = lazy(() => import('./modules/reports/pages/DailyClosing'));
const RolePermission = lazy(() => import('./modules/system/pages/RolePermission'));
const UserManagement = lazy(() => import('./modules/system/pages/UserManagement'));
const AuditLogsPage = lazy(() => import('./modules/system/pages/AuditLogsPage'));
const Settings = lazy(() => import('./modules/system/pages/Settings'));
const TerminologyManagementPage = lazy(() => import('./modules/system/pages/TerminologyManagementPage'));
const LoginPage = lazy(() => import('./modules/system/pages/LoginPage'));
const AccountingLedger = lazy(() => import('./modules/accounting/pages/AccountingLedger'));
const WorkflowFilesPage = lazy(() => import('./modules/platform/pages/WorkflowFilesPage'));
const SubscriptionPage = lazy(() => import('./modules/platform/pages/SubscriptionPage'));
const SuperAdminShell = lazy(() => import('./modules/platform/pages/SuperAdminShell'));
const DepartmentManagementPage = lazy(() => import('./modules/system/pages/DepartmentManagementPage'));
const HandheldScannerPage = lazy(() => import('./modules/handheld/pages/HandheldScannerPage'));
const SecurityCenterPage = lazy(() => import('./modules/system/pages/SecurityCenterPage'));
const PricingManagementPage = lazy(() => import('./modules/pricing/pages/PricingManagementPage'));
const CostLayersPage = lazy(() => import('./modules/pricing/pages/CostLayersPage'));
const DailyPriceSchedulePage = lazy(() => import('./modules/pricing/pages/DailyPriceSchedulePage'));
const FormulaManagementPage = lazy(() => import('./modules/pricing/pages/FormulaManagementPage'));
const PublicPriceBoardPage = lazy(() => import('./modules/pricing/pages/PublicPriceBoardPage'));
const CustomerDisplayPage = lazy(() => import('./modules/sales/pages/CustomerDisplayPage'));
const SupplierPayablesPage = lazy(() => import('./modules/purchase/pages/SupplierPayablesPage'));
const PrintCenterPage = lazy(() => import('./modules/print/pages/PrintCenterPage'));
const RecipeBomManagementPage = lazy(() => import('./modules/fnb/pages/RecipeBomManagementPage'));
const FnbWasteVariancePage = lazy(() => import('./modules/inventory/pages/FnbWasteVariancePage'));
const FnbFloorPosPage = lazy(() => import('./modules/fnb/pages/FnbFloorPosPage'));
const KdsDisplayPage = lazy(() => import('./modules/fnb/pages/KdsDisplayPage'));
const QrTableMenuPage = lazy(() => import('./modules/shop/pages/QrTableMenuPage'));
const QuickStockInPage = lazy(() => import('./modules/masterdata/pages/QuickStockInPage'));
const PromotionsManagementPage = lazy(() => import('./modules/sales/pages/PromotionsManagementPage'));
const OrderQuarantinePage = lazy(() => import('./modules/sales/pages/OrderQuarantinePage'));
const RmaAssemblyPage = lazy(() => import('./modules/inventory/pages/RmaAssemblyPage'));
const StaffShiftsAttendancePage = lazy(() => import('./modules/system/pages/StaffShiftsAttendancePage'));
const FixedAssetsPage = lazy(() => import('./modules/accounting/pages/FixedAssetsPage'));
const ManufacturingWorkOrdersPage = lazy(() => import('./modules/inventory/pages/ManufacturingWorkOrdersPage'));
const PayrollManagementPage = lazy(() => import('./modules/system/pages/PayrollManagementPage'));
const BudgetControllingPage = lazy(() => import('./modules/accounting/pages/BudgetControllingPage'));
const BankReconciliationPage = lazy(() => import('./modules/accounting/pages/BankReconciliationPage'));

// Ánh xạ 1-1 component với Single Source of Truth (ADMIN_ROUTE_DEFINITIONS -> 0 RBAC Drift!)
const ROUTE_COMPONENT_MAP = {
  dashboard: <GeneralDashboard />,
  'orders/create': <CreateOrder />,
  'orders/trading-grid': <TradingGridPosPage />,
  'fnb/pos': <FnbFloorPosPage />,
  'fnb/kds': <KdsDisplayPage />,
  'orders/formula-pos': <FormulaPosPage />,
  'orders/list': <OrderList />,
  'orders/invoices': <InvoicePage />,
  'orders/returns': <ReturnRefund />,
  'sales/promotions': <PromotionsManagementPage />,
  'orders/quarantine': <OrderQuarantinePage />,
  'master/products': <ProductManagement />,
  'master/quick-stock-in': <QuickStockInPage />,
  'master/categories': <CategoryManagement />,
  'pricing/management': <PricingManagementPage />,
  'pricing/daily-schedules': <DailyPriceSchedulePage />,
  'pricing/formulas': <FormulaManagementPage />,
  'pricing/cost-layers': <CostLayersPage />,
  'master/storefront-display': <StorefrontDisplayManagement />,
  'purchase/suppliers': <SupplierMgmt />,
  'purchase/orders': <PurchaseOrder />,
  'inventory/receipt': <GoodsReceipt />,
  'purchase/payables': <SupplierPayablesPage />,
  'inventory/dashboard': <InventoryDashboard />,
  'inventory/stock': <StockList />,
  'inventory/issue': <StockIssue />,
  'inventory/delivery-order': <DeliveryOrder />,
  'inventory/transfer': <StockTransfer />,
  'inventory/adjustment': <StockAdjustment />,
  'inventory/fnb-variance': <FnbWasteVariancePage />,
  'fnb/recipes': <RecipeBomManagementPage />,
  'master/warehouses': <WarehouseMgmt />,
  handheld: <HandheldScannerPage />,
  'crm/list': <CustomerList />,
  'crm/loyalty': <LoyaltyPoints />,
  'crm/debt': <DebtManagement />,
  'reports/sales': <SalesReport />,
  'reports/inventory': <InventoryReport />,
  'accounting/ledger': <AccountingLedger />,
  'accounting/fixed-assets': <FixedAssetsPage />,
  'accounting/budget-controlling': <BudgetControllingPage />,
  'accounting/bank-reconciliation': <BankReconciliationPage />,
  'reports/closing': <DailyClosing />,
  'system/departments': <DepartmentManagementPage />,
  'system/users': <UserManagement />,
  'system/roles': <RolePermission />,
  'platform/workflows': <WorkflowFilesPage />,
  'print/center': <PrintCenterPage />,
  'inventory/rma-assembly': <RmaAssemblyPage />,
  'inventory/manufacturing': <ManufacturingWorkOrdersPage />,
  'system/staff-shifts': <StaffShiftsAttendancePage />,
  'system/payroll': <PayrollManagementPage />,
  'system/settings': <Settings />,
  'settings/terminology': <TerminologyManagementPage />,
  'system/audit-logs': <AuditLogsPage />,
  'system/security': <SecurityCenterPage />,
  'system/subscription': <SubscriptionPage />,
};

const adminRoutes = ADMIN_ROUTE_DEFINITIONS.map((def) => ({
  path: def.routePath,
  group: def.legacyGroup,
  permission: def.permission,
  requiredFeature: def.requiredFeature || null,
  element: ROUTE_COMPONENT_MAP[def.routePath],
})).filter((r) => Boolean(r.element));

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
        <ErrorBoundary>
          <Suspense fallback={<RouteFallback />}>
            <Routes>
              <Route index element={<Navigate to="/admin/dashboard" replace />} />
              {adminRoutes.map(({ path, group, permission, requiredFeature, element }) => (
                <Route
                  key={path}
                  path={path}
                  element={
                    <AdminRoute requiredGroup={group} requiredPermission={permission} requiredFeature={requiredFeature}>
                      <ErrorBoundary>{element}</ErrorBoundary>
                    </AdminRoute>
                  }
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
        </ErrorBoundary>
      </Layout>
    </AdminRoute>
  );
}

function StorefrontShell() {
  const { activeOrg } = useTenantAuth();
  const storefrontMode = activeOrg?.storefrontMode || 'ECOMMERCE';

  if (storefrontMode === 'DISABLED') {
    return (
      <div className="card empty-state" style={{ maxWidth: 540, margin: '4rem auto', padding: '2rem', textAlign: 'center' }}>
        <h2>{activeOrg?.organizationName || 'Doanh nghiệp ERP ELITE'}</h2>
        <p className="text-muted">
          Doanh nghiệp này hiện chỉ sử dụng hệ thống Quản trị nội bộ &amp; Bán hàng tại quầy (Storefront công khai đang tắt).
        </p>
        <Link to="/admin/login" className="btn-primary">
          Đăng nhập trang Quản trị
        </Link>
      </div>
    );
  }

  return (
    <StorefrontLayout>
      <ErrorBoundary>
        <Suspense fallback={<RouteFallback />}>
          <Routes>
            <Route path="/" element={<HomePage />} />
            <Route path="/products" element={<ProductListingPage />} />
            <Route path="/products/:productId" element={<ProductDetailPage />} />
            <Route path="/account/login" element={<CustomerLoginPage />} />

            {/* Các tuyến bắt buộc Khách hàng đăng nhập — tự động khóa khi StorefrontMode = SHOWCASE_CATALOG */}
            <Route
              path="/cart"
              element={storefrontMode === 'SHOWCASE_CATALOG' ? <Navigate to="/" replace /> : <CustomerRoute><CartPage /></CustomerRoute>}
            />
            <Route
              path="/checkout"
              element={storefrontMode === 'SHOWCASE_CATALOG' ? <Navigate to="/" replace /> : <CustomerRoute><CheckoutPage /></CustomerRoute>}
            />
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
      </ErrorBoundary>
    </StorefrontLayout>
  );
}

function SlugStorefrontWrapper() {
  const { orgSlug } = useParams();
  const { resolveAndActivateSlug } = useTenantAuth();
  const [status, setStatus] = useState('loading');

  useEffect(() => {
    let alive = true;
    resolveAndActivateSlug(orgSlug).then((resolved) => {
      if (!alive) return;
      setStatus(resolved ? 'ready' : 'not_found');
    });
    return () => {
      alive = false;
    };
  }, [orgSlug, resolveAndActivateSlug]);

  if (status === 'loading') return <RouteFallback />;
  if (status === 'not_found') {
    return (
      <div className="card empty-state" style={{ maxWidth: 520, margin: '3rem auto', padding: '2rem', textAlign: 'center' }}>
        <h2>Không tìm thấy gian hàng &ldquo;{orgSlug}&rdquo;</h2>
        <p className="text-muted">Đường dẫn doanh nghiệp không tồn tại hoặc đã ngừng hoạt động.</p>
        <Link to="/" className="btn-primary">Quay về Trang chủ</Link>
      </div>
    );
  }
  return <StorefrontShell />;
}

function AppRouter() {
  const { portalMode } = useTenantAuth();

  if (portalMode === 'PLATFORM') {
    return (
      <SuperAdminAuthProvider>
        <Suspense fallback={<RouteFallback />}>
          <Routes>
            <Route path="/superadmin/*" element={<SuperAdminShell />} />
            <Route path="*" element={<Navigate to="/superadmin/tenants" replace />} />
          </Routes>
        </Suspense>
      </SuperAdminAuthProvider>
    );
  }

  if (portalMode === 'STOREFRONT') {
    return (
      <Suspense fallback={<RouteFallback />}>
        <Routes>
          <Route path="/price-board" element={<PublicPriceBoardPage />} />
          <Route path="/customer-display" element={<CustomerDisplayPage />} />
          <Route path="/qr/:qrToken" element={<QrTableMenuPage />} />
          <Route path="/s/:orgSlug/qr/:qrToken" element={<QrTableMenuPage />} />
          <Route path="/s/:orgSlug/*" element={<SlugStorefrontWrapper />} />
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
          <Route path="/price-board" element={<PublicPriceBoardPage />} />
          <Route path="/customer-display" element={<CustomerDisplayPage />} />
          <Route path="/qr/:qrToken" element={<QrTableMenuPage />} />
          <Route path="/s/:orgSlug/qr/:qrToken" element={<QrTableMenuPage />} />
          <Route path="/admin/login" element={<LoginPage />} />
          <Route path="/login" element={<Navigate to="/admin/login" replace />} />
          <Route path="/admin/*" element={<AdminShell />} />
          <Route path="*" element={<Navigate to="/admin/dashboard" replace />} />
        </Routes>
      </Suspense>
    );
  }

  // Dev Hub (:5173): hỗ trợ song song Storefront, Admin & SuperAdmin (/superadmin/*)
  return (
    <Suspense fallback={<RouteFallback />}>
      <Routes>
        <Route
          path="/superadmin/*"
          element={
            <SuperAdminAuthProvider>
              <SuperAdminShell />
            </SuperAdminAuthProvider>
          }
        />
        <Route path="/price-board" element={<PublicPriceBoardPage />} />
        <Route path="/customer-display" element={<CustomerDisplayPage />} />
        <Route path="/qr/:qrToken" element={<QrTableMenuPage />} />
        <Route path="/s/:orgSlug/qr/:qrToken" element={<QrTableMenuPage />} />
        <Route path="/s/:orgSlug/*" element={<SlugStorefrontWrapper />} />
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
      <TerminologyProvider>
        <AppearanceProvider>
          <Router>
            <AppearanceDrawer />
            <AppRouter />
          </Router>
        </AppearanceProvider>
      </TerminologyProvider>
    </TenantAuthProvider>
  );
}

export default App;
