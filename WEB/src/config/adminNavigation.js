import {
  ArrowDownCircle,
  ArrowRightLeft,
  ArrowUpCircle,
  BadgeDollarSign,
  BarChart3,
  BookOpen,
  ChefHat,
  ClipboardList,
  CreditCard,
  Crown,
  FileBarChart,
  Flame,
  GitPullRequest,
  Home,
  Layers,
  LayoutDashboard,
  LayoutTemplate,
  Network,
  Package,
  Printer,
  Receipt,
  Scale,
  Settings,
  ShieldCheck,
  ShoppingCart,
  SlidersHorizontal,
  Smartphone,
  Star,
  Tag,
  Truck,
  Tv,
  Users,
  UtensilsCrossed,
  Wallet,
} from 'lucide-react';

/**
 * Chuẩn hóa chuỗi tiếng Việt không dấu để hỗ trợ lọc Sidebar & Ctrl+K thông minh.
 * VD: "gia von" khớp "Lịch sử Giá vốn & Lô nhập".
 */
export function normalizeVi(text = '') {
  return String(text || '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .replace(/Đ/g, 'D')
    .toLowerCase()
    .trim();
}

export function resolveFormulaPosLabel(activeOrg) {
  const primaryInd = activeOrg?.primaryIndustryCode || '';
  if (primaryInd === 'IND-JEWELRY') return 'Bán Vàng & Chế tác (Giá phiên)';
  if (primaryInd === 'IND-FNB') return 'Bán Cân ký & Giá chợ theo ngày';
  return 'Bán hàng Theo giá thời điểm';
}

/**
 * Single Source of Truth cho toàn bộ Điều hướng Quản trị ERP, Breadcrumb, Ctrl+K và RouteGuards (IMP-UX-001).
 * - Tương thích ngược 100% với 4 legacyGroup ('PURCHASE' | 'MANAGE' | 'REPORT' | 'SALES').
 * - Đồng bộ permission giữa Sidebar và AdminRoute trong App.jsx -> triệt tiêu hoàn toàn RBAC Drift.
 */
export const ADMIN_PINNED_ITEMS = [
  {
    id: 'dashboard',
    domainId: 'PINNED',
    label: 'Tổng quan điều hành',
    shortLabel: 'Tổng quan',
    path: '/admin/dashboard',
    routePath: 'dashboard',
    icon: LayoutDashboard,
    legacyGroup: 'REPORT',
    permission: 'report.analytics.view',
    keywords: 'dashboard tong quan bieu do bi kpi loi nhuan',
    pinned: true,
  },
  {
    id: 'pos-quick',
    domainId: 'PINNED',
    label: 'Bán hàng tại quầy (POS)',
    shortLabel: 'Mở POS',
    path: '/admin/orders/create',
    routePath: 'orders/create',
    icon: ShoppingCart,
    legacyGroup: 'SALES',
    permission: 'order.orders.create',
    keywords: 'pos ban hang quay thu ngan tao don',
    pinned: true,
    accent: true,
    duplicateOfRoute: true,
  },
];

export const ADMIN_DOMAIN_GROUPS = [
  {
    id: 'SALES_OPS',
    title: 'Bán hàng & Đơn hàng',
    shortTitle: 'Bán hàng',
    icon: ShoppingCart,
    defaultOpen: true,
    items: [
      {
        id: 'orders-create',
        label: 'Bán hàng tại quầy (POS)',
        path: '/admin/orders/create',
        routePath: 'orders/create',
        icon: ShoppingCart,
        legacyGroup: 'SALES',
        permission: 'order.orders.create',
        keywords: 'pos quay ban hang thanh toan',
      },
      {
        id: 'orders-trading-grid',
        label: 'Giao dịch Mua bán Dạng lưới',
        path: '/admin/orders/trading-grid',
        routePath: 'orders/trading-grid',
        icon: Layers,
        legacyGroup: 'SALES',
        permission: 'order.orders.create',
        keywords: 'luoi mua ban thu doi vang cu quyet toan trading grid excel pos',
      },
      {
        id: 'fnb-floor-pos',
        label: 'POS Nhà hàng / Cafe (Sơ đồ bàn)',
        path: '/admin/fnb/pos',
        routePath: 'fnb/pos',
        icon: UtensilsCrossed,
        legacyGroup: 'SALES',
        permission: 'order.orders.create',
        keywords: 'fnb so do ban nha hang cafe goi mon tach bill gop ban qr menu',
      },
      {
        id: 'fnb-kds',
        label: 'Màn hình Bếp & Quầy Bar (KDS)',
        path: '/admin/fnb/kds',
        routePath: 'fnb/kds',
        icon: Flame,
        legacyGroup: 'SALES',
        permission: 'order.orders.view',
        keywords: 'kds bep quay bar pha che kitchen display ticket sla',
      },
      {
        id: 'orders-formula-pos',
        label: 'Bán hàng công thức / Cân ký',
        dynamicLabel: resolveFormulaPosLabel,
        path: '/admin/orders/formula-pos',
        routePath: 'orders/formula-pos',
        icon: Scale,
        legacyGroup: 'SALES',
        permission: 'order.orders.create',
        requiresDailyPriceBoard: true,
        keywords: 'vang can ky cong thuc thoi diem thu doi',
      },
      {
        id: 'orders-list',
        label: 'Danh sách đơn hàng',
        path: '/admin/orders/list',
        routePath: 'orders/list',
        icon: ClipboardList,
        legacyGroup: 'SALES',
        permission: 'order.orders.view',
        keywords: 'don hang so sales order danh sach',
      },
      {
        id: 'orders-invoices',
        label: 'Hóa đơn GTGT',
        path: '/admin/orders/invoices',
        routePath: 'orders/invoices',
        icon: Receipt,
        legacyGroup: 'SALES',
        permission: 'order.orders.view',
        keywords: 'hoa don vat gtgt e-invoice',
      },
      {
        id: 'orders-returns',
        label: 'Trả hàng & Hoàn tiền',
        path: '/admin/orders/returns',
        routePath: 'orders/returns',
        icon: ArrowRightLeft,
        legacyGroup: 'SALES',
        permission: 'order.returns.manage',
        keywords: 'tra hang hoan tien return refund cogs',
      },
    ],
  },
  {
    id: 'CATALOG_PRICING',
    title: 'Sản phẩm & Quản lý Giá',
    shortTitle: 'Sản phẩm & Giá',
    icon: Tag,
    defaultOpen: true,
    items: [
      {
        id: 'master-products',
        label: 'Danh mục sản phẩm',
        path: '/admin/master/products',
        routePath: 'master/products',
        icon: Package,
        legacyGroup: 'MANAGE',
        permission: 'product.products.view',
        keywords: 'san pham sku barcode bien the danh muc',
      },
      {
        id: 'master-categories',
        label: 'Quản lý danh mục ngành',
        path: '/admin/master/categories',
        routePath: 'master/categories',
        icon: Layers,
        legacyGroup: 'MANAGE',
        permission: 'product.products.view',
        keywords: 'danh muc nganh hang category tree',
      },
      {
        id: 'pricing-management',
        label: 'Quản lý Giá & Biên lợi nhuận',
        path: '/admin/pricing/management',
        routePath: 'pricing/management',
        icon: BadgeDollarSign,
        legacyGroup: 'MANAGE',
        permission: 'pricing.prices.view',
        keywords: 'gia ban bien loi nhuan margin lo ban lo bang gia reprice',
        badgeKey: 'lossSkuCount',
        badgeTone: 'danger',
      },
      {
        id: 'pricing-daily-schedules',
        label: 'Bảng Giá Ngày & Bảng Giá TV',
        path: '/admin/pricing/daily-schedules',
        routePath: 'pricing/daily-schedules',
        icon: Tv,
        legacyGroup: 'MANAGE',
        permission: 'pricing.prices.view',
        requiresDailyPriceBoard: true,
        keywords: 'bang gia ngay phien vang tuoi song tv board carry forward',
      },
      {
        id: 'pricing-formulas',
        label: 'Công thức Tính giá & Nhóm hàng',
        path: '/admin/pricing/formulas',
        routePath: 'pricing/formulas',
        icon: SlidersHorizontal,
        legacyGroup: 'MANAGE',
        permission: 'pricing.prices.view',
        requiresDailyPriceBoard: true,
        keywords: 'cong thuc tinh gia vang tlt tlh tlv ly chi gram nhom hang',
      },
      {
        id: 'pricing-cost-layers',
        label: 'Lịch sử Giá vốn & Lô nhập',
        path: '/admin/pricing/cost-layers',
        routePath: 'pricing/cost-layers',
        icon: Layers,
        legacyGroup: 'MANAGE',
        permission: 'pricing.cost.view',
        keywords: 'gia von lop lo nhap fifo mwac fefo serial landed cost',
      },
      {
        id: 'master-storefront-display',
        label: 'Hiển thị Storefront',
        path: '/admin/master/storefront-display',
        routePath: 'master/storefront-display',
        icon: LayoutTemplate,
        legacyGroup: 'MANAGE',
        permission: 'product.products.view',
        keywords: 'storefront banner hien thi b2c',
      },
    ],
  },
  {
    id: 'PROCUREMENT',
    title: 'Mua hàng & Nhà cung cấp',
    shortTitle: 'Mua hàng',
    icon: Truck,
    defaultOpen: false,
    items: [
      {
        id: 'purchase-suppliers',
        label: 'Nhà cung cấp',
        path: '/admin/purchase/suppliers',
        routePath: 'purchase/suppliers',
        icon: Truck,
        legacyGroup: 'PURCHASE',
        permission: 'purchase.suppliers.view',
        keywords: 'nha cung cap supplier vendor ncc',
      },
      {
        id: 'purchase-orders',
        label: 'Đơn mua hàng (PO)',
        path: '/admin/purchase/orders',
        routePath: 'purchase/orders',
        icon: ClipboardList,
        legacyGroup: 'PURCHASE',
        permission: 'purchase.orders.view',
        keywords: 'don mua hang po purchase order',
      },
      {
        id: 'inventory-receipt',
        label: 'Nhập kho hàng mua (GRN)',
        path: '/admin/inventory/receipt',
        routePath: 'inventory/receipt',
        icon: ArrowDownCircle,
        legacyGroup: 'PURCHASE',
        permission: 'inventory.stock.receipt',
        keywords: 'nhap kho grn phieu nhap hang mua gia nhap',
      },
      {
        id: 'purchase-payables',
        label: 'Công nợ Phải trả NCC (AP)',
        path: '/admin/purchase/payables',
        routePath: 'purchase/payables',
        icon: Wallet,
        legacyGroup: 'PURCHASE',
        permission: 'purchase.ap.view',
        keywords: 'cong no phai tra nha cung cap ap 331 thanh toan ncc',
      },
    ],
  },
  {
    id: 'INVENTORY_OPS',
    title: 'Kho vận & Tồn kho',
    shortTitle: 'Kho vận',
    icon: Package,
    defaultOpen: false,
    items: [
      {
        id: 'inventory-dashboard',
        label: 'Tổng quan Chứng từ kho',
        path: '/admin/inventory/dashboard',
        routePath: 'inventory/dashboard',
        icon: LayoutDashboard,
        legacyGroup: 'REPORT',
        permission: 'inventory.stock.view',
        keywords: 'chung tu kho the kho nhap xuat',
      },
      {
        id: 'inventory-stock',
        label: 'Danh sách tồn kho & Lô/Serial',
        path: '/admin/inventory/stock',
        routePath: 'inventory/stock',
        icon: ClipboardList,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.view',
        keywords: 'ton kho stock imei serial lo fefo ton thap',
        badgeKey: 'lowStockCount',
        badgeTone: 'warning',
      },
      {
        id: 'inventory-issue',
        label: 'Xuất kho (Issue)',
        path: '/admin/inventory/issue',
        routePath: 'inventory/issue',
        icon: ArrowUpCircle,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.issue',
        keywords: 'xuat kho issue phieu xuat',
      },
      {
        id: 'inventory-delivery',
        label: 'Giao hàng (DO)',
        path: '/admin/inventory/delivery-order',
        routePath: 'inventory/delivery-order',
        icon: Truck,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.issue',
        keywords: 'giao hang van don delivery order do',
      },
      {
        id: 'inventory-transfer',
        label: 'Điều chuyển kho',
        path: '/admin/inventory/transfer',
        routePath: 'inventory/transfer',
        icon: ArrowRightLeft,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.transfer',
        keywords: 'dieu chuyen kho transfer',
      },
      {
        id: 'fnb-recipes',
        label: 'Định mức Pha chế (BOM) & Topping',
        path: '/admin/fnb/recipes',
        routePath: 'fnb/recipes',
        icon: ChefHat,
        legacyGroup: 'MANAGE',
        permission: 'product.products.view',
        keywords: 'fnb bom recipe cong thuc pha che dinh muc nguyen lieu topping ca phe',
      },
      {
        id: 'inventory-adjustment',
        label: 'Kiểm kê & Điều chỉnh',
        path: '/admin/inventory/adjustment',
        routePath: 'inventory/adjustment',
        icon: ShieldCheck,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.adjust',
        keywords: 'kiem ke dieu chinh ton kho adjustment',
      },
      {
        id: 'inventory-fnb-variance',
        label: 'Hao hụt, Hủy hàng & Kiểm kê F&B',
        path: '/admin/inventory/fnb-variance',
        routePath: 'inventory/fnb-variance',
        icon: BarChart3,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.view',
        keywords: 'hao hut huy hang waste kiem ke da dong stocktake variance that thoat fnb',
      },
      {
        id: 'master-warehouses',
        label: 'Kho hàng & Vị trí kệ',
        path: '/admin/master/warehouses',
        routePath: 'master/warehouses',
        icon: Home,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.view',
        keywords: 'kho hang vi tri ke bin warehouse',
      },
      {
        id: 'handheld',
        label: 'Handheld PWA (Quét mã)',
        path: '/admin/handheld',
        routePath: 'handheld',
        icon: Smartphone,
        legacyGroup: 'MANAGE',
        permission: 'inventory.stock.view',
        keywords: 'handheld pwa quet ma vach scanner',
      },
    ],
  },
  {
    id: 'CRM_OPS',
    title: 'Khách hàng (CRM)',
    shortTitle: 'Khách hàng',
    icon: Users,
    defaultOpen: false,
    items: [
      {
        id: 'crm-list',
        label: 'Danh sách khách hàng',
        path: '/admin/crm/list',
        routePath: 'crm/list',
        icon: Users,
        legacyGroup: 'SALES',
        permission: 'crm.customers.view',
        keywords: 'khach hang crm customer',
      },
      {
        id: 'crm-loyalty',
        label: 'Điểm thưởng Loyalty',
        path: '/admin/crm/loyalty',
        routePath: 'crm/loyalty',
        icon: Star,
        legacyGroup: 'SALES',
        permission: 'crm.customers.view',
        keywords: 'diem thuong tich diem loyalty hang thanh vien',
      },
      {
        id: 'crm-debt',
        label: 'Công nợ Phải thu (AR)',
        path: '/admin/crm/debt',
        routePath: 'crm/debt',
        icon: CreditCard,
        legacyGroup: 'SALES',
        permission: 'crm.debt.view',
        keywords: 'cong no phai thu khach hang ar 131',
      },
    ],
  },
  {
    id: 'FINANCE_BI',
    title: 'Tài chính & Báo cáo',
    shortTitle: 'Tài chính & BI',
    icon: BarChart3,
    defaultOpen: false,
    items: [
      {
        id: 'reports-sales',
        label: 'Báo cáo Doanh thu & Lời/Lỗ',
        path: '/admin/reports/sales',
        routePath: 'reports/sales',
        icon: BarChart3,
        legacyGroup: 'REPORT',
        permission: 'report.analytics.view',
        keywords: 'bao cao doanh thu lai gop loi lo margin cogs',
      },
      {
        id: 'reports-inventory',
        label: 'Báo cáo Giá trị Tồn kho',
        path: '/admin/reports/inventory',
        routePath: 'reports/inventory',
        icon: FileBarChart,
        legacyGroup: 'REPORT',
        permission: 'report.analytics.view',
        keywords: 'bao cao gia tri ton kho valuation',
      },
      {
        id: 'accounting-ledger',
        label: 'Sổ cái Kế toán (GL & P&L)',
        path: '/admin/accounting/ledger',
        routePath: 'accounting/ledger',
        icon: BookOpen,
        legacyGroup: 'REPORT',
        permission: 'accounting.ledger.view',
        keywords: 'so cai ke toan gl pnl but toan kep tt200',
      },
      {
        id: 'reports-closing',
        label: 'Kết ca ngày',
        path: '/admin/reports/closing',
        routePath: 'reports/closing',
        icon: ShieldCheck,
        legacyGroup: 'REPORT',
        permission: 'report.closing.view',
        keywords: 'ket ca ngay doi soat thu chi closing',
      },
    ],
  },
  {
    id: 'SYSTEM_ADMIN',
    title: 'Quản trị Hệ thống',
    shortTitle: 'Hệ thống',
    icon: Settings,
    defaultOpen: false,
    items: [
      {
        id: 'system-departments',
        label: 'Bộ phận, Chi nhánh & Tên miền',
        path: '/admin/system/departments',
        routePath: 'system/departments',
        icon: Network,
        legacyGroup: 'MANAGE',
        permission: 'iam.departments.read',
        keywords: 'bo phan phong ban chi nhanh ten mien department branch domain',
      },
      {
        id: 'platform-tenants',
        label: 'Quản trị Doanh nghiệp & License',
        path: '/admin/platform/tenants',
        routePath: 'platform/tenants',
        icon: Crown,
        legacyGroup: 'MANAGE',
        permission: 'platform.tenants.read',
        keywords: 'platform superadmin doanh nghiep tenant onboarding license goi',
      },
      {
        id: 'system-users',
        label: 'Người dùng & Phạm vi',
        path: '/admin/system/users',
        routePath: 'system/users',
        icon: Users,
        legacyGroup: 'MANAGE',
        permission: 'identity.users.manage',
        keywords: 'nguoi dung tai khoan nhan vien pham vi user',
      },
      {
        id: 'system-roles',
        label: 'Vai trò & Ma trận quyền',
        path: '/admin/system/roles',
        routePath: 'system/roles',
        icon: ShieldCheck,
        legacyGroup: 'MANAGE',
        permission: 'identity.roles.manage',
        keywords: 'vai tro phan quyen rbac role permission',
      },
      {
        id: 'platform-workflows',
        label: 'Phê duyệt & Kho Tài liệu',
        path: '/admin/platform/workflows',
        routePath: 'platform/workflows',
        icon: GitPullRequest,
        legacyGroup: 'MANAGE',
        permission: 'platform.workflows.view',
        keywords: 'phe duyet workflow tai lieu file',
      },
      {
        id: 'print-center',
        label: 'Quản trị In ấn & Tem nhãn',
        path: '/admin/print/center',
        routePath: 'print/center',
        icon: Printer,
        legacyGroup: 'MANAGE',
        permission: 'print.template.view',
        keywords: 'in an mau hoa don bao cao bartender tem nhan nhat ky in lai watermark',
      },
      {
        id: 'system-settings',
        label: 'Thiết lập & Tính năng',
        path: '/admin/system/settings',
        routePath: 'system/settings',
        icon: Settings,
        legacyGroup: 'MANAGE',
        permission: 'settings.system.view',
        keywords: 'thiet lap cau hinh tinh nang settings feature flags',
      },
      {
        id: 'settings-terminology',
        label: 'Từ điển Thuật ngữ Ngành',
        path: '/admin/settings/terminology',
        routePath: 'settings/terminology',
        icon: BookOpen,
        legacyGroup: 'MANAGE',
        permission: 'settings.system.view',
        keywords: 'tu dien thuat ngu nganh nhan hien thi terminology cms i18n',
      },
      {
        id: 'system-audit-logs',
        label: 'Nhật ký phân quyền',
        path: '/admin/system/audit-logs',
        routePath: 'system/audit-logs',
        icon: ClipboardList,
        legacyGroup: 'MANAGE',
        permission: 'identity.audit.view',
        keywords: 'nhat ky audit log lich su',
      },
      {
        id: 'system-security',
        label: 'Bảo mật, Phiên & MFA',
        path: '/admin/system/security',
        routePath: 'system/security',
        icon: ShieldCheck,
        legacyGroup: 'MANAGE',
        permission: 'identity.security.view',
        keywords: 'bao mat phien dang nhap mfa 2fa security',
      },
      {
        id: 'system-subscription',
        label: 'Gói thuê bao SaaS',
        path: '/admin/system/subscription',
        routePath: 'system/subscription',
        icon: Crown,
        legacyGroup: 'MANAGE',
        permission: 'settings.system.view',
        keywords: 'goi thue bao saas subscription plan',
      },
    ],
  },
];

/**
 * Danh sách phẳng các route quản trị duy nhất (1-1 cho App.jsx RouteGuards -> 0 RBAC Drift).
 */
export const ADMIN_ROUTE_DEFINITIONS = [
  ...ADMIN_PINNED_ITEMS.filter((it) => !it.duplicateOfRoute),
  ...ADMIN_DOMAIN_GROUPS.flatMap((group) =>
    group.items.map((item) => ({
      ...item,
      domainId: group.id,
      groupTitle: group.shortTitle,
    }))
  ),
];

export function canAccessNavItem(item, hasAdminGroup, hasPermission) {
  if (item.legacyGroup && !hasAdminGroup(item.legacyGroup)) return false;
  if (item.permission && !hasPermission(item.permission)) return false;
  return true;
}

export function findBreadcrumbByPath(pathname, activeOrg) {
  const pinned = ADMIN_PINNED_ITEMS.find((it) => pathname === it.path);
  if (pinned) {
    return { group: 'Điều hành nhanh', page: pinned.label };
  }
  for (const group of ADMIN_DOMAIN_GROUPS) {
    const found = group.items.find((it) => pathname === it.path);
    if (found) {
      return {
        group: group.shortTitle,
        page: found.dynamicLabel ? found.dynamicLabel(activeOrg) : found.label,
      };
    }
  }
  return { group: 'Quản trị ERP', page: 'Bảng điều khiển' };
}

export function findDomainIdByPath(pathname) {
  for (const group of ADMIN_DOMAIN_GROUPS) {
    if (group.items.some((it) => pathname === it.path)) {
      return group.id;
    }
  }
  return null;
}
