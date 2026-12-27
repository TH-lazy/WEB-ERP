import { apiRequest } from './apiClient';

const get = (url, opts) => apiRequest(url, opts);
const post = (url, body, opts = {}) => apiRequest(url, { method: 'POST', body: JSON.stringify(body), ...opts });
const put = (url, body, opts = {}) => apiRequest(url, { method: 'PUT', body: JSON.stringify(body), ...opts });

export const v17Service = {
  // === 1. MULTI-THEME MARKETPLACE & STOREFRONT STUDIO ===
  getPlatformThemes: (category = '', includeInactive = true) =>
    get(`/api/platform/themes?includeInactive=${includeInactive}${category ? `&category=${encodeURIComponent(category)}` : ''}`, { authScope: 'platform' }),
  upsertPlatformTheme: (payload) => post('/api/platform/themes', payload, { authScope: 'platform' }),
  upsertTenantFeatureOverride: (orgId, payload) =>
    post(`/api/platform/tenants/${orgId}/feature-overrides`, payload, { authScope: 'platform' }),

  getTenantThemeCatalog: (category = '') =>
    get(`/api/themes/catalog${category ? `?category=${encodeURIComponent(category)}` : ''}`),
  getMyStorefront: (defaultTheme = '') =>
    get(`/api/storefronts/me${defaultTheme ? `?defaultTheme=${encodeURIComponent(defaultTheme)}` : ''}`),
  updateMyStorefront: (payload) => put('/api/storefronts/me', payload),
  saveLayoutDraft: (payload) => post('/api/storefronts/layouts/draft', payload),
  publishLayout: (layoutId) => post(`/api/storefronts/layouts/${layoutId}/publish`, {}),
  publicResolveStorefront: (orgId) => get(`/api/storefronts/public/resolve/${orgId}`),

  // === 2. SHOWCASE INQUIRIES (BÁO GIÁ GÓI CƠ BẢN) ===
  submitPublicInquiry: (payload) => post('/api/inquiries/public', payload),
  getInquiries: (status = '', page = 1, pageSize = 20) =>
    get(`/api/inquiries?page=${page}&pageSize=${pageSize}${status ? `&status=${encodeURIComponent(status)}` : ''}`),

  // === 3. QUICK STOCK-IN (LITE CATALOG), RMA & ASSEMBLY ===
  quickStockIn: (payload) => post('/api/InventoryBalance/quick-stock-in', payload),
  getRmaTickets: (status = '', page = 1, pageSize = 20) =>
    get(`/api/rma?page=${page}&pageSize=${pageSize}${status ? `&status=${encodeURIComponent(status)}` : ''}`),
  upsertRmaTicket: (payload) => post('/api/rma', payload),
  getAssemblies: (page = 1, pageSize = 20) => get(`/api/assemblies?page=${page}&pageSize=${pageSize}`),
  createAssembly: (payload) => post('/api/assemblies', payload),

  // === 4. SERVER-SIDE PROMOTIONS ===
  getPromotions: (includeInactive = true) => get(`/api/promotions?includeInactive=${includeInactive}`),
  upsertPromotion: (payload) => post('/api/promotions', payload),
  evaluatePromotion: (payload) => post('/api/promotions/evaluate', payload),

  // === 5. ANTI-ABUSE QUARANTINE & OUTBOX DLQ ===
  getQuarantineOrders: (page = 1, pageSize = 20) =>
    get(`/api/orders/quarantine?page=${page}&pageSize=${pageSize}`),
  decideQuarantineOrder: (orderId, decision, reason = '') =>
    post(`/api/orders/${orderId}/quarantine-decision`, { decision, reason }),
  getOutboxDeadLetters: (top = 50) => get(`/api/orders/outbox/dead-letters?top=${top}`),
  replayOutboxDeadLetter: (outboxMessageId) => post(`/api/orders/outbox/${outboxMessageId}/replay`, {}),

  // === 6. POS SHIFTS & CASH DRAWER ===
  openPosShift: (payload) => post('/api/shifts/open', payload),
  getCurrentPosShift: (allCashiers = false) => get(`/api/shifts/current?allCashiers=${allCashiers}`),
  addPosShiftCashMovement: (shiftId, payload) => post(`/api/shifts/${shiftId}/cash-movement`, payload),
  closePosShift: (shiftId, payload) => post(`/api/shifts/${shiftId}/close`, payload),
  getPosShiftHistory: (page = 1, pageSize = 20) => get(`/api/shifts/history?page=${page}&pageSize=${pageSize}`),

  // === 7. VAS ACCOUNTING: PERIODS, CASHBOOK OPEX & BALANCE SHEET ===
  getAccountingPeriods: () => get('/api/accounting/periods'),
  setAccountingPeriodStatus: (payload) => post('/api/accounting/periods', payload),
  getCashVouchers: (voucherType = '', page = 1, pageSize = 20) =>
    get(`/api/accounting/cash-vouchers?page=${page}&pageSize=${pageSize}${voucherType ? `&voucherType=${encodeURIComponent(voucherType)}` : ''}`),
  createCashVoucher: (payload) => post('/api/accounting/cash-vouchers', payload),
  getBalanceSheet: (asOfDate = '') =>
    get(`/api/accounting/reports/balance-sheet${asOfDate ? `?asOfDate=${encodeURIComponent(asOfDate)}` : ''}`),

  // === 8. PURCHASE RETURN & LANDED COST ===
  createPurchaseReturn: (payload) => post('/api/purchaseorders/returns', payload),
  allocateLandedCost: (payload) => post('/api/purchaseorders/landed-costs', payload),

  // === 9. HRM LITE: SHIFTS & ATTENDANCE ===
  getStaffShifts: (fromDate = '', toDate = '') =>
    get(`/api/hrm/shifts${fromDate || toDate ? `?fromDate=${fromDate}&toDate=${toDate}` : ''}`),
  upsertStaffShift: (payload) => post('/api/hrm/shifts', payload),
  attendanceCheckIn: (payload) => post('/api/hrm/attendance/check-in', payload),
  attendanceCheckOut: (payload = {}) => post('/api/hrm/attendance/check-out', payload),
  getAttendanceLogs: (page = 1, pageSize = 25) => get(`/api/hrm/attendance?page=${page}&pageSize=${pageSize}`),

  // === 10. 3PL SHIPPING QUOTE ===
  estimateShippingRate: (payload) => post('/api/integrations/shipping/quote', payload),
};
