// Cấu hình 8 Ngành nghề chuẩn, 8 Cửa hàng Đơn ngành (16 Cổng: 5001..5008 Storefront & 6001..6008 Admin)
// Hỗ trợ song song 2 cơ chế khách hàng: ECOSYSTEM_SSO (Liên chuỗi tích điểm) & ISOLATED (Cô lập hoàn toàn)
import scrapedCatalogFallback from './scrapedCatalogFallback.json';
import { buildIndustryExtraCatalog } from './industryExtraCatalog';

export const ECOSYSTEM_ELITE_GROUP = {
  ecosystemId: '79000000-0000-0000-0000-000000000001',
  ecosystemCode: 'ECO-ELITE-GROUP',
  ecosystemName: 'ELITE Retail Group (Ví Điểm Liên Chuỗi)',
  pointValueVnd: 100,
};

export const INDUSTRY_CATALOG = {
  'IND-MOBILE': {
    code: 'IND-MOBILE',
    order: 1,
    name: 'Điện thoại, máy tính bảng',
    shortName: 'Điện thoại & Tablet',
    workflowTag: 'Quản lý IMEI / Serial & Bảo hành điện tử',
    filters: [
      { key: 'ram', label: 'RAM', options: ['8GB', '12GB', '16GB'] },
      { key: 'storage', label: 'Bộ nhớ trong', options: ['128GB', '256GB', '512GB', '1TB'] },
    ],
  },
  'IND-PC': {
    code: 'IND-PC',
    order: 2,
    name: 'Máy tính, laptop, linh kiện',
    shortName: 'Laptop & PC',
    workflowTag: 'Quản lý Serial linh kiện & Cấu hình',
    filters: [
      { key: 'cpu', label: 'Vi xử lý (CPU)', options: ['Apple M3', 'Intel Core i5', 'Intel Core i7', 'Core Ultra 9'] },
      { key: 'ram', label: 'RAM', options: ['16GB', '32GB'] },
      { key: 'gpu', label: 'Card đồ họa (VGA)', options: ['Tích hợp', 'RTX 4070'] },
    ],
  },
  'IND-APPLIANCE': {
    code: 'IND-APPLIANCE',
    order: 3,
    name: 'Điện máy, điện lạnh',
    shortName: 'Điện máy & Lạnh',
    workflowTag: 'Giao hàng cồng kềnh + Lịch lắp đặt tận nhà',
    filters: [
      { key: 'power', label: 'Công suất / Dung tích', options: ['1.5HP', '519L'] },
      { key: 'tech', label: 'Công nghệ', options: ['Inverter', 'DoorCooling+'] },
    ],
  },
  'IND-FASHION': {
    code: 'IND-FASHION',
    order: 4,
    name: 'Thời trang nam nữ',
    shortName: 'Thời trang',
    workflowTag: 'Ma trận Size × Màu & Đổi size 30 ngày',
    filters: [
      { key: 'size', label: 'Kích cỡ (Size)', options: ['S', 'M', 'L', 'XL'] },
      { key: 'color', label: 'Màu sắc', options: ['Đen', 'Trắng', 'Xanh Navy'] },
    ],
  },
  'IND-FOOTWEAR': {
    code: 'IND-FOOTWEAR',
    order: 5,
    name: 'Giày dép, túi xách',
    shortName: 'Giày dép & Balo',
    workflowTag: 'Biến thể kích cỡ & Bảo hành keo/khóa',
    filters: [
      { key: 'size', label: 'Cỡ / Kích thước', options: ['39', '40', '41', '42', '43', '15.6 inch'] },
      { key: 'material', label: 'Chất liệu', options: ['LiteFlex', 'Da thật', 'Chống thấm nước'] },
    ],
  },
  'IND-JEWELRY': {
    code: 'IND-JEWELRY',
    order: 6,
    name: 'Vàng bạc, đá quý',
    shortName: 'Vàng bạc & Đá quý',
    workflowTag: 'Mã định danh + Giấy kiểm định GIA & Thu đổi',
    filters: [
      { key: 'purity', label: 'Tuổi vàng', options: ['Vàng trắng 18K', 'Vàng hồng 18K', 'Vàng 24K (9999)'] },
      { key: 'stone', label: 'Đá đính', options: ['Kim cương GIA', 'Ngọc trai Akoya', 'Không đính đá'] },
    ],
  },
  'IND-BEAUTY': {
    code: 'IND-BEAUTY',
    order: 7,
    name: 'Mỹ phẩm, chăm sóc sắc đẹp',
    shortName: 'Mỹ phẩm & Làm đẹp',
    workflowTag: 'Quản lý Số lô (Batch) & Hạn sử dụng FEFO',
    filters: [
      { key: 'skinType', label: 'Loại da phù hợp', options: ['Da nhạy cảm', 'Da dầu / Hỗn hợp', 'Mọi loại da'] },
      { key: 'origin', label: 'Xuất xứ', options: ['Pháp', 'Việt Nam'] },
    ],
  },
  'IND-FNB': {
    code: 'IND-FNB',
    order: 8,
    name: 'Nhà hàng, Cafe & Đồ uống',
    shortName: 'Nhà hàng & Cafe',
    workflowTag: 'Sơ đồ bàn, Bếp KDS, QR Menu & Định mức BOM',
    filters: [
      { key: 'pack', label: 'Phân loại món', options: ['Đồ uống pha chế', 'Món ăn chế biến', 'Hải sản cân ký'] },
    ],
  },
  'IND-GROCERY': {
    code: 'IND-GROCERY',
    order: 9,
    name: 'Siêu thị & Tạp hóa (FMCG)',
    shortName: 'Siêu thị & Tạp hóa',
    workflowTag: 'Quy đổi Thùng/Lốc/Gói, Cân ký tươi sống & FEFO',
    filters: [
      { key: 'pack', label: 'Đóng gói', options: ['Lon / Thùng 24', 'Gói / Lốc', 'Túi 5kg', 'Cân ký (KG)'] },
    ],
  },
};

function buildSingleIndustryStore({
  organizationId,
  organizationCode,
  organizationName,
  slug,
  tagline,
  primaryColor,
  hotline,
  headquarters,
  primaryIndustryCode,
  customerAuthMode,
  storefrontPort,
  adminPort,
  demoAdminUsername,
  demoCustomerUsername,
  showrooms,
}) {
  const ind = INDUSTRY_CATALOG[primaryIndustryCode];
  const isEco = customerAuthMode === 'ECOSYSTEM_SSO';
  return {
    organizationId,
    organizationCode,
    organizationName,
    slug,
    tagline,
    primaryColor,
    hotline,
    headquarters,
    primaryIndustryCode,
    customerAuthMode,
    ecosystemId: isEco ? ECOSYSTEM_ELITE_GROUP.ecosystemId : null,
    ecosystemCode: isEco ? ECOSYSTEM_ELITE_GROUP.ecosystemCode : null,
    ecosystemName: isEco ? ECOSYSTEM_ELITE_GROUP.ecosystemName : null,
    storefrontPort,
    adminPort,
    demoAdminUsername,
    demoCustomerUsername,
    industries: ind
      ? [{ industryCode: ind.code, industryName: ind.name, displayOrder: 1 }]
      : [],
    showrooms,
  };
}

export const DEFAULT_ORGANIZATIONS = [
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000001',
    organizationCode: 'STORE-MOBILE',
    organizationName: 'ELITE Mobile — Điện thoại & Tablet',
    slug: 'elite-mobile',
    tagline: 'Flagship chính hãng VN/A · Bảo hành IMEI điện tử 24 tháng · Tích điểm ELITE Group',
    primaryColor: '#2563eb',
    hotline: '1800-5001',
    headquarters: '120 Nguyễn Huệ, Q.1, TP.HCM',
    primaryIndustryCode: 'IND-MOBILE',
    customerAuthMode: 'ECOSYSTEM_SSO',
    storefrontPort: 5001,
    adminPort: 6001,
    demoAdminUsername: 'admin_mobile',
    demoCustomerUsername: 'vip_0909123456',
    showrooms: [
      { code: 'WH-MOBILE', name: 'Flagship ELITE Mobile Q.1', address: '120 Nguyễn Huệ, Q.1, TP.HCM', hours: '08:00 – 22:00' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000002',
    organizationCode: 'STORE-PC',
    organizationName: 'ELITE PC & Gear — Laptop & Linh kiện',
    slug: 'elite-pc',
    tagline: 'Chuyên gia Workstation, MacBook & PC Gaming · Tích điểm chung ELITE Group',
    primaryColor: '#4f46e5',
    hotline: '1800-5002',
    headquarters: '268 Lý Thường Kiệt, Q.10, TP.HCM',
    primaryIndustryCode: 'IND-PC',
    customerAuthMode: 'ECOSYSTEM_SSO',
    storefrontPort: 5002,
    adminPort: 6002,
    demoAdminUsername: 'admin_pc',
    demoCustomerUsername: 'vip_0909123456',
    showrooms: [
      { code: 'WH-PC', name: 'Trung tâm ELITE PC & Gear Q.10', address: '268 Lý Thường Kiệt, Q.10, TP.HCM', hours: '08:30 – 21:30' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000003',
    organizationCode: 'STORE-APPLIANCE',
    organizationName: 'ELITE Điện Máy — Điện lạnh & Gia dụng',
    slug: 'elite-appliance',
    tagline: 'Giao lắp miễn phí trong 4 giờ · Đổi điểm liên chuỗi ELITE Group',
    primaryColor: '#0284c7',
    hotline: '1800-5003',
    headquarters: '450 Điện Biên Phủ, Bình Thạnh, TP.HCM',
    primaryIndustryCode: 'IND-APPLIANCE',
    customerAuthMode: 'ECOSYSTEM_SSO',
    storefrontPort: 5003,
    adminPort: 6003,
    demoAdminUsername: 'admin_appliance',
    demoCustomerUsername: 'vip_0909123456',
    showrooms: [
      { code: 'WH-APPLIANCE', name: 'Siêu thị ELITE Điện Máy Bình Thạnh', address: '450 Điện Biên Phủ, TP.HCM', hours: '08:00 – 21:30' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000004',
    organizationCode: 'STORE-FASHION',
    organizationName: 'ELITE Fashion Studio — Thời trang Nam Nữ',
    slug: 'elite-fashion',
    tagline: 'Bộ sưu tập tối giản & thể thao · Tài khoản khách hàng cô lập độc lập',
    primaryColor: '#db2777',
    hotline: '1800-5004',
    headquarters: '88 Đồng Khởi, Q.1, TP.HCM',
    primaryIndustryCode: 'IND-FASHION',
    customerAuthMode: 'ISOLATED',
    storefrontPort: 5004,
    adminPort: 6004,
    demoAdminUsername: 'admin_fashion',
    demoCustomerUsername: 'cus_fashion01',
    showrooms: [
      { code: 'WH-FASHION', name: 'Boutique ELITE Fashion Đồng Khởi', address: '88 Đồng Khởi, Q.1, TP.HCM', hours: '09:00 – 22:00' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000005',
    organizationCode: 'STORE-FOOTWEAR',
    organizationName: 'ELITE Shoes & Bags — Giày dép & Túi xách',
    slug: 'elite-footwear',
    tagline: 'Sneaker chính hãng & Balo cao cấp · Tài khoản hội viên độc lập',
    primaryColor: '#ea580c',
    hotline: '1800-5005',
    headquarters: '215 Cách Mạng Tháng 8, Q.3, TP.HCM',
    primaryIndustryCode: 'IND-FOOTWEAR',
    customerAuthMode: 'ISOLATED',
    storefrontPort: 5005,
    adminPort: 6005,
    demoAdminUsername: 'admin_footwear',
    demoCustomerUsername: 'cus_footwear01',
    showrooms: [
      { code: 'WH-FOOTWEAR', name: 'Showroom ELITE Shoes Q.3', address: '215 CMT8, Q.3, TP.HCM', hours: '09:00 – 21:30' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000006',
    organizationCode: 'STORE-JEWELRY',
    organizationName: 'ELITE Fine Jewelry — Vàng bạc & Đá quý',
    slug: 'elite-jewelry',
    tagline: 'Kim cương kiểm định GIA & Vàng 24K · Bảo mật tài khoản riêng biệt tuyệt đối',
    primaryColor: '#b45309',
    hotline: '1800-5006',
    headquarters: '102 Lê Lợi, Q.1, TP.HCM',
    primaryIndustryCode: 'IND-JEWELRY',
    customerAuthMode: 'ISOLATED',
    storefrontPort: 5006,
    adminPort: 6006,
    demoAdminUsername: 'admin_jewelry',
    demoCustomerUsername: 'cus_jewelry01',
    showrooms: [
      { code: 'WH-JEWELRY', name: 'ELITE Fine Jewelry Flagship', address: '102 Lê Lợi, Q.1, TP.HCM', hours: '09:00 – 20:30' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000007',
    organizationCode: 'STORE-BEAUTY',
    organizationName: 'ELITE Beauty & Spa — Mỹ phẩm Chính hãng',
    slug: 'elite-beauty',
    tagline: 'Dược mỹ phẩm chuẩn FEFO · Dữ liệu chăm sóc da cô lập riêng cửa hàng',
    primaryColor: '#9333ea',
    hotline: '1800-5007',
    headquarters: '64 Hai Bà Trưng, Q.1, TP.HCM',
    primaryIndustryCode: 'IND-BEAUTY',
    customerAuthMode: 'ISOLATED',
    storefrontPort: 5007,
    adminPort: 6007,
    demoAdminUsername: 'admin_beauty',
    demoCustomerUsername: 'cus_beauty01',
    showrooms: [
      { code: 'WH-BEAUTY', name: 'ELITE Beauty Lounge Q.1', address: '64 Hai Bà Trưng, Q.1, TP.HCM', hours: '08:30 – 21:30' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000008',
    organizationCode: 'STORE-FNB',
    organizationName: 'ELITE Gourmet F&B — Nhà hàng & Cafe',
    slug: 'elite-fnb',
    tagline: 'Sơ đồ bàn thông minh · Bếp KDS & Định mức BOM chính xác',
    primaryColor: '#059669',
    hotline: '1800-5008',
    headquarters: '800 Nguyễn Văn Linh, Q.7, TP.HCM',
    primaryIndustryCode: 'IND-FNB',
    customerAuthMode: 'ISOLATED',
    storefrontPort: 5008,
    adminPort: 6008,
    demoAdminUsername: 'admin_fnb',
    demoCustomerUsername: 'cus_fnb01',
    showrooms: [
      { code: 'WH-FNB', name: 'Nhà hàng ELITE Gourmet Phú Mỹ Hưng', address: '800 Nguyễn Văn Linh, Q.7, TP.HCM', hours: '06:30 – 22:30' },
    ],
  }),
  buildSingleIndustryStore({
    organizationId: '70000000-0000-0000-0000-000000000009',
    organizationCode: 'STORE-GROCERY',
    organizationName: 'ELITE FreshMart — Siêu thị & Tạp hóa',
    slug: 'elite-grocery',
    tagline: 'Siêu thị tiện lợi · Quy đổi Thùng/Lốc/Lon, Cân ký tươi sống & FEFO',
    primaryColor: '#16a34a',
    hotline: '1800-5009',
    headquarters: '125 Nguyễn Thị Thập, Q.7, TP.HCM',
    primaryIndustryCode: 'IND-GROCERY',
    customerAuthMode: 'ISOLATED',
    storefrontPort: 5009,
    adminPort: 6009,
    demoAdminUsername: 'admin_grocery',
    demoCustomerUsername: 'cus_grocery01',
    showrooms: [
      { code: 'WH-GROCERY', name: 'Siêu thị ELITE FreshMart Q.7', address: '125 Nguyễn Thị Thập, Q.7, TP.HCM', hours: '06:00 – 23:00' },
    ],
  }),
];

export const INDUSTRY_TO_STORE_ID = Object.fromEntries(
  DEFAULT_ORGANIZATIONS.map((s) => [s.primaryIndustryCode, s.organizationId])
);

export function resolveRuntimePortContext() {
  if (typeof window === 'undefined') {
    return { mode: 'HUB', lockedStore: null, isPortLocked: false, port: 5173 };
  }
  const portNum = Number(window.location.port || 0);
  if (portNum === 7000) {
    return { mode: 'PLATFORM', lockedStore: null, isPortLocked: true, port: 7000 };
  }
  const shopStore = DEFAULT_ORGANIZATIONS.find((s) => s.storefrontPort === portNum);
  if (shopStore) {
    return { mode: 'STOREFRONT', lockedStore: shopStore, isPortLocked: true, port: portNum };
  }
  const adminStore = DEFAULT_ORGANIZATIONS.find((s) => s.adminPort === portNum);
  if (adminStore) {
    return { mode: 'ADMIN', lockedStore: adminStore, isPortLocked: true, port: portNum };
  }
  return { mode: 'HUB', lockedStore: null, isPortLocked: false, port: portNum || 5173 };
}

// 8 tài khoản Quản trị riêng biệt cho 8 cửa hàng (1 Store = 1 Admin)
export const DEMO_ADMIN_ACCOUNTS = DEFAULT_ORGANIZATIONS.map((store) => ({
  username: store.demoAdminUsername,
  displayName: `Quản trị ${store.organizationName.split('—')[0].trim()}`,
  organizationId: store.organizationId,
  organizationCode: store.organizationCode,
  organizationName: store.organizationName,
  primaryIndustryCode: store.primaryIndustryCode,
  adminPort: store.adminPort,
  storefrontPort: store.storefrontPort,
  customerAuthMode: store.customerAuthMode,
  ecosystemId: store.ecosystemId,
  ecosystemCode: store.ecosystemCode,
  ecosystemName: store.ecosystemName,
  accountType: 'STAFF',
  roles: ['ORG_ADMIN'],
  groups: ['PURCHASE', 'MANAGE', 'REPORT', 'SALES'],
}));

// Tài khoản khách hàng mẫu: 1 tài khoản Ecosystem VIP dùng chung cho 5001/5002/5003 + 5 tài khoản cô lập cho 5004..5008
export const DEMO_CUSTOMER_ACCOUNTS = [
  {
    userId: 'b7000000-0000-0000-0000-000000000001',
    username: 'vip_0909123456',
    displayName: 'Nguyễn Hoàng Minh (VIP Liên chuỗi)',
    email: 'minh.vip@elitegroup.vn',
    phone: '0909123456',
    accountType: 'CUSTOMER',
    organizationId: '70000000-0000-0000-0000-000000000001',
    ecosystemId: ECOSYSTEM_ELITE_GROUP.ecosystemId,
    ecosystemCode: ECOSYSTEM_ELITE_GROUP.ecosystemCode,
    ecosystemName: ECOSYSTEM_ELITE_GROUP.ecosystemName,
    tier: 'DIAMOND · ELITE Group VIP',
    loyaltyPoints: 7250,
  },
  ...DEFAULT_ORGANIZATIONS.filter((s) => s.customerAuthMode === 'ISOLATED').map((s, idx) => ({
    userId: `b7000000-0000-0000-0000-00000000000${idx + 2}`,
    username: s.demoCustomerUsername,
    displayName: `Khách hàng ${s.organizationName.split('—')[0].trim()}`,
    email: `${s.demoCustomerUsername}@${s.slug}.vn`,
    phone: `091200000${idx + 4}`,
    accountType: 'CUSTOMER',
    organizationId: s.organizationId,
    ecosystemId: null,
    ecosystemCode: null,
    ecosystemName: null,
    tier: 'Thành viên Cửa hàng',
    loyaltyPoints: 1200 + idx * 350,
  })),
];

export const DEMO_ECOSYSTEM_WALLET = {
  wallet: {
    ecosystemId: ECOSYSTEM_ELITE_GROUP.ecosystemId,
    userId: 'b7000000-0000-0000-0000-000000000001',
    currentPoints: 7250,
    lifetimeEarned: 9250,
    lifetimeRedeemed: 2000,
    tierCode: 'DIAMOND',
    tierName: 'ELITE Group Kim Cương',
  },
  transactions: [
    {
      ledgerId: 'demo-eco-1',
      sourceOrganizationCode: 'STORE-MOBILE',
      txnType: 'EARN',
      pointsDelta: 3500,
      orderAmountVnd: 35000000,
      refOrderNo: 'SO-MOB-2026-001',
      notes: 'Tích điểm mua iPhone 15 Pro Max tại ELITE Mobile (:5001)',
      createdAtUtc: '2026-11-18T09:15:00Z',
    },
    {
      ledgerId: 'demo-eco-2',
      sourceOrganizationCode: 'STORE-PC',
      txnType: 'EARN',
      pointsDelta: 5750,
      orderAmountVnd: 57500000,
      refOrderNo: 'SO-PC-2026-009',
      notes: 'Tích điểm mua MacBook Pro M3 tại ELITE PC & Gear (:5002)',
      createdAtUtc: '2026-11-21T14:40:00Z',
    },
    {
      ledgerId: 'demo-eco-3',
      sourceOrganizationCode: 'STORE-APPLIANCE',
      txnType: 'REDEEM',
      pointsDelta: -2000,
      orderAmountVnd: 11490000,
      refOrderNo: 'SO-APP-2026-004',
      notes: 'Đổi 2.000 điểm (-200.000₫) mua Máy lạnh Daikin tại ELITE Điện Máy (:5003)',
      createdAtUtc: '2026-11-24T10:20:00Z',
    },
  ],
};

export const DEMO_ECOSYSTEM_SETTLEMENT = [
  {
    sourceOrganizationId: '70000000-0000-0000-0000-000000000001',
    sourceOrganizationCode: 'STORE-MOBILE',
    pointsIssued: 3500,
    pointsRedeemed: 0,
    netPointsDelta: 3500,
    netSettlementVnd: -350000,
    settlementStatus: 'PAYABLE_TO_POOL',
  },
  {
    sourceOrganizationId: '70000000-0000-0000-0000-000000000002',
    sourceOrganizationCode: 'STORE-PC',
    pointsIssued: 5750,
    pointsRedeemed: 0,
    netPointsDelta: 5750,
    netSettlementVnd: -575000,
    settlementStatus: 'PAYABLE_TO_POOL',
  },
  {
    sourceOrganizationId: '70000000-0000-0000-0000-000000000003',
    sourceOrganizationCode: 'STORE-APPLIANCE',
    pointsIssued: 0,
    pointsRedeemed: 2000,
    netPointsDelta: -2000,
    netSettlementVnd: 200000,
    settlementStatus: 'RECEIVABLE_FROM_POOL',
  },
];

export function evaluateClientLoginScope(user, targetStore) {
  if (!targetStore) return { allowed: true, isCrossStoreSso: false };
  if (user.accountType !== 'CUSTOMER') {
    if (user.organizationId === targetStore.organizationId) {
      return { allowed: true, isCrossStoreSso: false };
    }
    return {
      allowed: false,
      reason: `Tài khoản quản trị '${user.username}' không thuộc '${targetStore.organizationName}'. Vui lòng đăng nhập đúng cổng quản trị :${user.adminPort || '600x'}.`,
    };
  }
  if (user.organizationId === targetStore.organizationId) {
    return { allowed: true, isCrossStoreSso: false };
  }
  if (
    targetStore.customerAuthMode === 'ECOSYSTEM_SSO' &&
    user.ecosystemId &&
    user.ecosystemId === targetStore.ecosystemId
  ) {
    return { allowed: true, isCrossStoreSso: true };
  }
  return {
    allowed: false,
    reason: `Cửa hàng '${targetStore.organizationName}' áp dụng cơ chế cô lập khách hàng (ISOLATED) hoặc khác hệ sinh thái. Hãy dùng tài khoản đăng ký tại cửa hàng này (VD: ${targetStore.demoCustomerUsername}).`,
  };
}

export const BASE_ORG_CATALOG_SEED = [
  {
    productId: '40000000-0000-0000-0000-000000000103',
    organizationId: INDUSTRY_TO_STORE_ID['IND-MOBILE'],
    industryCode: 'IND-MOBILE',
    productCode: 'P-IPH15PM',
    productName: 'iPhone 15 Pro Max VN/A',
    sku: 'IPH15PM-256-TI',
    brandName: 'Apple',
    baseUnitCode: 'PCS',
    minPrice: 29490000,
    originalPrice: 34990000,
    flashSale: true,
    rating: 4.9,
    soldCount: 412,
    warehouseRef: 'WH-MOBILE',
    taxRate: 10,
    attrs: { ram: '8GB', storage: '256GB' },
    specs: { 'Màn hình': '6.7" Super Retina XDR 120Hz', Chip: 'Apple A17 Pro 3nm', Camera: '48MP + Zoom quang 5x', 'Bảo hành': '12 tháng chính hãng VN/A' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000105', sku: 'IPH15PM-256-TI', name: '256GB Titan Tự Nhiên', price: 29490000, stock: 28 },
      { variantId: '50000000-0000-0000-0000-000000000106', sku: 'IPH15PM-512-BLK', name: '512GB Titan Đen', price: 35490000, stock: 6 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1696446701796-da61225697cc?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '41000000-0000-0000-0000-000000000001',
    organizationId: INDUSTRY_TO_STORE_ID['IND-MOBILE'],
    industryCode: 'IND-MOBILE',
    productCode: 'TZ-S24U-512',
    productName: 'Samsung Galaxy S24 Ultra 512GB Chính hãng',
    sku: 'TZ-S24U-512',
    brandName: 'Samsung',
    baseUnitCode: 'PCS',
    minPrice: 31990000,
    originalPrice: 37490000,
    flashSale: true,
    rating: 4.9,
    soldCount: 275,
    warehouseRef: 'WH-MOBILE',
    taxRate: 10,
    attrs: { ram: '12GB', storage: '512GB' },
    specs: { Chip: 'Snapdragon 8 Gen 3 for Galaxy', Camera: '200MP + Galaxy AI', 'Bảo hành': '24 tháng điện tử theo IMEI' },
    variants: [
      { variantId: '51000000-0000-0000-0000-000000000901', sku: 'TZ-S24U-512', name: '512GB Titan Xám', price: 31990000, stock: 19 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1610945265064-0e34e5519bbf?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '40000000-0000-0000-0000-000000000101',
    organizationId: INDUSTRY_TO_STORE_ID['IND-PC'],
    industryCode: 'IND-PC',
    productCode: 'P-MBP14-M3',
    productName: 'MacBook Pro 14 inch M3',
    sku: 'MBP14-M3-16-512',
    brandName: 'Apple',
    baseUnitCode: 'PCS',
    minPrice: 42990000,
    originalPrice: 45990000,
    flashSale: true,
    rating: 4.9,
    soldCount: 189,
    warehouseRef: 'WH-PC',
    taxRate: 10,
    attrs: { cpu: 'Apple M3', ram: '16GB', gpu: 'Tích hợp' },
    specs: { CPU: 'Apple M3 8-Core', RAM: '16GB Unified', SSD: '512GB NVMe', 'Màn hình': '14.2" Liquid Retina XDR' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000101', sku: 'MBP14-M3-16-512', name: '16GB / 512GB Space Gray', price: 42990000, stock: 16 },
      { variantId: '50000000-0000-0000-0000-000000000102', sku: 'MBP14-M3-16-1TB', name: '16GB / 1TB Silver', price: 48990000, stock: 8 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '41000000-0000-0000-0000-000000000002',
    organizationId: INDUSTRY_TO_STORE_ID['IND-PC'],
    industryCode: 'IND-PC',
    productCode: 'TZ-ROG-G16',
    productName: 'ASUS ROG Zephyrus G16 RTX 4070',
    sku: 'TZ-ROG-G16',
    brandName: 'ASUS ROG',
    baseUnitCode: 'PCS',
    minPrice: 54990000,
    originalPrice: 58990000,
    flashSale: true,
    rating: 5.0,
    soldCount: 64,
    warehouseRef: 'WH-PC',
    taxRate: 10,
    attrs: { cpu: 'Core Ultra 9', ram: '32GB', gpu: 'RTX 4070' },
    specs: { CPU: 'Intel Core Ultra 9 185H', VGA: 'NVIDIA RTX 4070 8GB', 'Màn hình': '16" OLED 2.5K 240Hz' },
    variants: [
      { variantId: '51000000-0000-0000-0000-000000000902', sku: 'TZ-ROG-G16', name: '32GB / 1TB SSD / RTX 4070', price: 54990000, stock: 9 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1603302576837-37561b2e2302?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '40000000-0000-0000-0000-000000000501',
    organizationId: INDUSTRY_TO_STORE_ID['IND-APPLIANCE'],
    industryCode: 'IND-APPLIANCE',
    productCode: 'P-DAIKIN-15HP',
    productName: 'Máy lạnh Daikin Inverter 1.5HP FTKB35',
    sku: 'DAIKIN-15HP',
    brandName: 'Daikin Inverter',
    baseUnitCode: 'PCS',
    minPrice: 11490000,
    originalPrice: 13290000,
    flashSale: true,
    rating: 4.8,
    soldCount: 95,
    warehouseRef: 'WH-APPLIANCE',
    taxRate: 10,
    attrs: { power: '1.5HP', tech: 'Inverter' },
    specs: { 'Công suất': '1.5 HP (11.900 BTU)', 'Tiết kiệm điện': 'Inverter 5 sao', 'Gas lạnh': 'R-32 thân thiện môi trường', 'Lắp đặt': 'Miễn phí công lắp đặt nội thành' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000501', sku: 'DAIKIN-15HP', name: '1.5HP Inverter Tiêu chuẩn', price: 11490000, stock: 22 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1585338107529-13afc5f02586?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '41000000-0000-0000-0000-000000000003',
    organizationId: INDUSTRY_TO_STORE_ID['IND-APPLIANCE'],
    industryCode: 'IND-APPLIANCE',
    productCode: 'TZ-FRIDGE-LG',
    productName: 'Tủ lạnh LG Inverter 519L Side-by-Side',
    sku: 'TZ-LG-519L',
    brandName: 'LG Electronics',
    baseUnitCode: 'PCS',
    minPrice: 16490000,
    originalPrice: 19900000,
    flashSale: false,
    rating: 4.8,
    soldCount: 41,
    warehouseRef: 'WH-APPLIANCE',
    taxRate: 10,
    attrs: { power: '519L', tech: 'DoorCooling+' },
    specs: { 'Dung tích': '519 Lít', 'Công nghệ': 'Linear Inverter + DoorCooling+', 'Giao lắp': 'Miễn phí vận chuyển & lắp đặt trong 4h' },
    variants: [
      { variantId: '51000000-0000-0000-0000-000000000903', sku: 'TZ-LG-519L', name: '519L Đen nhám', price: 16490000, stock: 11 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1571175443880-49e1d25b2bc5?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '40000000-0000-0000-0000-000000000201',
    organizationId: INDUSTRY_TO_STORE_ID['IND-FASHION'],
    industryCode: 'IND-FASHION',
    productCode: 'P-POLO-CM',
    productName: 'Áo Polo Thể Thao Coolmax Kháng Khuẩn',
    sku: 'POLO-CM-M-BLK',
    brandName: 'Coolmate',
    baseUnitCode: 'PCS',
    minPrice: 299000,
    originalPrice: 389000,
    flashSale: true,
    rating: 4.8,
    soldCount: 1240,
    warehouseRef: 'WH-FASHION',
    taxRate: 8,
    attrs: { size: 'M', color: 'Đen' },
    specs: { 'Chất liệu': '100% Polyester Coolmax co giãn 4 chiều', 'Form dáng': 'Regular Fit', 'Đổi trả': 'Đổi size miễn phí trong 30 ngày' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000201', sku: 'POLO-CM-M-BLK', name: 'Size M - Đen', price: 299000, stock: 228 },
      { variantId: '50000000-0000-0000-0000-000000000202', sku: 'POLO-CM-L-WHT', name: 'Size L - Trắng', price: 299000, stock: 180 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1521572163474-6864f9cf17ab?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '40000000-0000-0000-0000-000000000202',
    organizationId: INDUSTRY_TO_STORE_ID['IND-FOOTWEAR'],
    industryCode: 'IND-FOOTWEAR',
    productCode: 'P-SNEAKER',
    productName: "Giày Sneaker Biti's Hunter Street",
    sku: 'SNK-HUNTER-41',
    brandName: "Biti's Hunter",
    baseUnitCode: 'PAIR',
    minPrice: 890000,
    originalPrice: 1050000,
    flashSale: false,
    rating: 4.7,
    soldCount: 540,
    warehouseRef: 'WH-FOOTWEAR',
    taxRate: 8,
    attrs: { size: '41', material: 'LiteFlex' },
    specs: { 'Đế giày': 'LiteFlex siêu nhẹ chống trượt', 'Bảo hành': 'Bảo hành keo trọn đời tại showroom' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000203', sku: 'SNK-HUNTER-41', name: 'Size 41', price: 890000, stock: 60 },
      { variantId: '50000000-0000-0000-0000-000000000204', sku: 'SNK-HUNTER-42', name: 'Size 42', price: 890000, stock: 45 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1542291026-7eec264c27ff?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '40000000-0000-0000-0000-000000000601',
    organizationId: INDUSTRY_TO_STORE_ID['IND-JEWELRY'],
    industryCode: 'IND-JEWELRY',
    productCode: 'P-PNJ-18K',
    productName: 'Nhẫn Kim Cương Vàng Trắng 18K PNJ',
    sku: 'PNJ-RING-18K',
    brandName: 'PNJ Vàng bạc Đá quý',
    baseUnitCode: 'PCS',
    minPrice: 28900000,
    originalPrice: 31500000,
    flashSale: false,
    rating: 5.0,
    soldCount: 38,
    warehouseRef: 'WH-JEWELRY',
    taxRate: 10,
    attrs: { purity: 'Vàng trắng 18K', stone: 'Kim cương GIA' },
    specs: { 'Chất liệu': 'Vàng trắng 18K (750)', 'Đá chính': 'Kim cương tự nhiên 4.5ly chuẩn GIA', 'Thu đổi': 'Hỗ trợ thu đổi theo bảng giá niêm yết PNJ' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000601', sku: 'PNJ-RING-18K', name: 'Size 12 - Kèm kiểm định GIA', price: 28900000, stock: 7 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1605100804763-247f67b3557e?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '40000000-0000-0000-0000-000000000701',
    organizationId: INDUSTRY_TO_STORE_ID['IND-BEAUTY'],
    industryCode: 'IND-BEAUTY',
    productCode: 'P-LRP-B5',
    productName: 'Serum La Roche-Posay Hyalu B5 30ml',
    sku: 'LRP-HYALUB5',
    brandName: 'La Roche-Posay',
    baseUnitCode: 'BOX',
    minPrice: 985000,
    originalPrice: 1150000,
    flashSale: true,
    rating: 4.9,
    soldCount: 830,
    warehouseRef: 'WH-BEAUTY',
    taxRate: 8,
    attrs: { skinType: 'Da nhạy cảm', origin: 'Pháp' },
    specs: { 'Hoạt chất': 'Hyaluronic Acid + Vitamin B5 + Madecassoside', 'Dung tích': '30ml', 'Xuất xứ': 'Pháp (Quản lý Lô/HSD FEFO)' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000701', sku: 'LRP-HYALUB5', name: 'Chai 30ml Chính hãng', price: 985000, stock: 64 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1620916566398-39f1143ab7be?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '42000000-0000-0000-0000-000000000001',
    organizationId: INDUSTRY_TO_STORE_ID['IND-BEAUTY'],
    industryCode: 'IND-BEAUTY',
    productCode: 'FM-LOREAL-SUN',
    productName: "Kem chống nắng L'Oréal UV Defender 50ml",
    sku: 'FM-LOREAL-50',
    brandName: "L'Oréal Paris",
    baseUnitCode: 'TUBE',
    minPrice: 319000,
    originalPrice: 399000,
    flashSale: true,
    rating: 4.8,
    soldCount: 620,
    warehouseRef: 'WH-BEAUTY',
    taxRate: 8,
    attrs: { skinType: 'Da dầu / Hỗn hợp', origin: 'Pháp' },
    specs: { 'Chỉ số chống nắng': 'SPF 50+ PA++++', 'Dung tích': '50ml', 'Hạn sử dụng': '24 tháng (FEFO)' },
    variants: [
      { variantId: '52000000-0000-0000-0000-000000000901', sku: 'FM-LOREAL-50', name: 'Tuýp 50ml Kiềm dầu', price: 319000, stock: 145 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1556228720-195a672e8a03?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '40000000-0000-0000-0000-000000000301',
    organizationId: INDUSTRY_TO_STORE_ID['IND-FNB'],
    industryCode: 'IND-FNB',
    productCode: 'P-TIGER-330',
    productName: 'Bia Tiger Lon 330ml (1 Thùng = 4 Lốc = 24 Lon)',
    sku: 'TIGER-330-CAN',
    brandName: 'Tiger / Heineken VN',
    baseUnitCode: 'CAN',
    minPrice: 18500,
    originalPrice: 20000,
    flashSale: false,
    rating: 4.9,
    soldCount: 4500,
    warehouseRef: 'WH-FNB',
    taxRate: 10,
    attrs: { pack: 'Lon / Thùng 24' },
    specs: { 'Quy đổi UoM': '1 Lốc = 6 Lon · 1 Thùng = 4 Lốc = 24 Lon', 'Xuất kho': 'FEFO theo lô hạn sử dụng' },
    variants: [
      { variantId: '50000000-0000-0000-0000-000000000301', sku: 'TIGER-330-CAN', name: 'Đơn vị Lon 330ml', price: 18500, stock: 936 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1608270586620-248524c67de9?w=560&auto=format&fit=crop&q=75',
  },
  {
    productId: '42000000-0000-0000-0000-000000000002',
    organizationId: INDUSTRY_TO_STORE_ID['IND-FNB'],
    industryCode: 'IND-FNB',
    productCode: 'FM-LAVIE-500',
    productName: 'Nước khoáng thiên nhiên LaVie 500ml',
    sku: 'FM-LAVIE-500',
    brandName: 'LaVie',
    baseUnitCode: 'CAN',
    minPrice: 5500,
    originalPrice: 6500,
    flashSale: true,
    rating: 4.9,
    soldCount: 3800,
    warehouseRef: 'WH-FNB',
    taxRate: 8,
    attrs: { pack: 'Lon / Thùng 24' },
    specs: { 'Quy cách': '1 Thùng = 24 Chai 500ml', 'Nguồn nước': 'Khoáng thiên nhiên Long An' },
    variants: [
      { variantId: '52000000-0000-0000-0000-000000000902', sku: 'FM-LAVIE-500', name: 'Chai 500ml (Lẻ / Sỉ thùng)', price: 5500, stock: 1200 },
    ],
    primaryImageUrl: 'https://images.unsplash.com/photo-1548839140-29a749e1cf4d?w=560&auto=format&fit=crop&q=75',
  },
];

// Tự động định tuyến toàn bộ sản phẩm seed + sản phẩm bổ sung + sản phẩm cào về đúng cửa hàng đơn ngành tương ứng
const DEFAULT_BASE_CATEGORIES = {
  '40000000-0000-0000-0000-000000000103': 'iPhone Chính Hãng VN/A',
  '41000000-0000-0000-0000-000000000001': 'Samsung Galaxy',
  '40000000-0000-0000-0000-000000000101': 'Laptop & Máy tính xách tay',
  '41000000-0000-0000-0000-000000000002': 'Laptop & Máy tính xách tay',
  '40000000-0000-0000-0000-000000000501': 'Máy lạnh & Điều hòa',
  '41000000-0000-0000-0000-000000000003': 'Tủ lạnh & Tủ đông',
  '40000000-0000-0000-0000-000000000201': 'Áo Polo & Áo Thun',
  '40000000-0000-0000-0000-000000000202': 'Sneaker Đường Phố',
  '40000000-0000-0000-0000-000000000601': 'Nhẫn Kim Cương',
  '40000000-0000-0000-0000-000000000701': 'Serum & Tinh Chất Đặc Trị',
  '42000000-0000-0000-0000-000000000001': 'Chống Nắng Bảo Vệ Da',
  '40000000-0000-0000-0000-000000000301': 'Bia & Nước giải khát',
  '42000000-0000-0000-0000-000000000002': 'Bia & Nước giải khát',
};

export const ORG_CATALOG_SEED = (() => {
  const baseWithCategories = BASE_ORG_CATALOG_SEED.map((p) => ({
    ...p,
    categoryName: p.categoryName || DEFAULT_BASE_CATEGORIES[p.productId] || '',
  }));
  const extraItems = buildIndustryExtraCatalog(INDUSTRY_TO_STORE_ID);
  const initial = [...baseWithCategories, ...extraItems];
  const seen = new Set(initial.map((p) => p.productId));
  const merged = [...initial];
  for (const item of scrapedCatalogFallback) {
    if (item?.productId && !seen.has(item.productId)) {
      seen.add(item.productId);
      const mappedOrgId = INDUSTRY_TO_STORE_ID[item.industryCode] || item.organizationId;
      merged.push({ ...item, organizationId: mappedOrgId });
    }
  }
  return merged;
})();

export function normalizeVi(str) {
  return String(str || '')
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/đ/g, 'd')
    .trim();
}
