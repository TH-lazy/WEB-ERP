import { apiRequest } from './apiClient';

export const catalogService = {
  async getProducts(search = '', filters = {}) {
    const params = new URLSearchParams();
    if (search) params.set('search', search);
    if (filters.categoryId) params.set('categoryId', filters.categoryId);
    if (filters.brandId) params.set('brandId', filters.brandId);
    if (filters.industryCode) params.set('industryCode', filters.industryCode);
    if (filters.isActive !== undefined) params.set('isActive', String(filters.isActive));
    if (filters.page) params.set('page', String(filters.page));
    if (filters.pageSize) params.set('pageSize', String(filters.pageSize));
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/products${q}`);
    return res?.data ?? [];
  },

  async getProductsPaged(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/products/paged${q}`);
    return res?.data ?? { items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 };
  },

  async getProductById(productId, options = {}) {
    const params = new URLSearchParams();
    if (options.branchCode) params.set('branchCode', options.branchCode);
    if (options.organizationId) params.set('organizationId', options.organizationId);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}${q}`);
    return res?.data ?? null;
  },

  async lookupByCode(code, options = {}) {
    const params = new URLSearchParams({ code });
    if (options.branchCode) params.set('branchCode', options.branchCode);
    if (options.organizationId) params.set('organizationId', options.organizationId);
    if (options.atUtc) params.set('atUtc', options.atUtc);
    const res = await apiRequest(`/api/products/lookup?${params.toString()}`);
    return res?.data ?? null;
  },

  syncMeilisearch() {
    return apiRequest('/api/products/sync-search', { method: 'POST' });
  },

  async createProduct(payload) {
    const res = await apiRequest('/api/products', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async updateProduct(productId, payload) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}`, { method: 'PUT', body: payload });
    return res?.data ?? null;
  },

  async deactivateProduct(productId) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}`, { method: 'DELETE' });
    return res?.data ?? null;
  },

  async updateProductLifecycle(productId, payload) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/lifecycle`, {
      method: 'PATCH',
      body: payload,
    });
    return res?.data ?? null;
  },

  async createVariant(productId, payload) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/variants`, { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async setVariantPrice(variantId, price, options = {}) {
    const res = await apiRequest(`/api/variants/${encodeURIComponent(variantId)}/price`, {
      method: 'POST',
      body: {
        price,
        ...(options.branchCode ? { branchCode: options.branchCode } : {}),
        ...(options.buyPrice !== undefined ? { buyPrice: options.buyPrice } : {}),
        ...(options.originalPrice !== undefined ? { originalPrice: options.originalPrice } : {}),
      },
    });
    return res?.data ?? null;
  },

  async upsertBranchVariantCatalog(variantId, payload) {
    const res = await apiRequest(`/api/variants/${encodeURIComponent(variantId)}/branch-catalog`, {
      method: 'PUT',
      body: payload,
    });
    return res?.data ?? null;
  },

  async getBranchCatalog(productId, branchCode = '') {
    const q = branchCode ? `?branchCode=${encodeURIComponent(branchCode)}` : '';
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/branch-catalog${q}`);
    return res?.data ?? [];
  },

  async listCatalogCodes(options = {}) {
    const params = new URLSearchParams();
    if (options.branchCode) params.set('branchCode', options.branchCode);
    if (options.productId) params.set('productId', options.productId);
    if (options.codeValue) params.set('codeValue', options.codeValue);
    if (options.includeRetired !== undefined) params.set('includeRetired', String(options.includeRetired));
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/products/codes${q}`);
    return res?.data ?? [];
  },

  async assignCatalogCode(payload) {
    const res = await apiRequest('/api/products/codes', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async retireCatalogCode(codeAssignmentId, payload = {}) {
    const res = await apiRequest(`/api/products/codes/${encodeURIComponent(codeAssignmentId)}/retire`, {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? null;
  },

  async getVariantPriceHistory(variantId) {
    const res = await apiRequest(`/api/variants/${encodeURIComponent(variantId)}/price-history`);
    return res?.data ?? [];
  },

  async convertUnit(productId, fromUnitCode, toUnitCode, qty = 1) {
    const q = new URLSearchParams({ fromUnitCode, toUnitCode, qty: String(qty) }).toString();
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/convert-unit?${q}`);
    return res?.data ?? null;
  },

  async getAllowedUnits(productId, options = {}) {
    const params = new URLSearchParams();
    if (options.organizationId) params.set('organizationId', options.organizationId);
    if (options.branchCode) params.set('branchCode', options.branchCode);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/allowed-units${q}`);
    return res?.data ?? null;
  },

  async upsertUnitPrice(productId, payload) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/unit-prices`, {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? [];
  },

  async deleteUnitConversion(productId, conversionId) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/unit-conversions/${encodeURIComponent(conversionId)}`, {
      method: 'DELETE',
    });
    return res?.data ?? null;
  },

  async upsertUnitConversion(productId, payload) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/unit-conversions`, {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? null;
  },

  async getProductImages(productId) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/images`);
    return res?.data ?? [];
  },

  async addProductImage(productId, payload) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/images`, {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? null;
  },

  async reorderProductImages(productId, orderedImageIds) {
    const res = await apiRequest(`/api/products/${encodeURIComponent(productId)}/images/reorder`, {
      method: 'PUT',
      body: { orderedImageIds },
    });
    return res?.data ?? [];
  },

  async deleteProductImage(productId, imageId) {
    const res = await apiRequest(
      `/api/products/${encodeURIComponent(productId)}/images/${encodeURIComponent(imageId)}`,
      { method: 'DELETE' }
    );
    return res?.data ?? null;
  },

  async getStorefrontDisplayConfig(organizationId, industryCode) {
    const params = new URLSearchParams();
    if (organizationId) params.set('organizationId', organizationId);
    if (industryCode) params.set('industryCode', industryCode);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/products/storefront-config${q}`);
    return res?.data ?? null;
  },

  async saveStorefrontDisplayConfig(payload) {
    const res = await apiRequest('/api/products/storefront-config', {
      method: 'PUT',
      body: payload,
    });
    return res?.data ?? null;
  },

  async getCategories(options = false) {
    const opts = typeof options === 'boolean' ? { includeInactive: options } : options || {};
    const params = new URLSearchParams();
    if (opts.includeInactive) params.set('includeInactive', 'true');
    if (opts.industryCode) params.set('industryCode', opts.industryCode);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/categories${q}`);
    return res?.data ?? [];
  },

  async createCategory(payload) {
    const res = await apiRequest('/api/categories', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async updateCategory(categoryId, payload) {
    const res = await apiRequest(`/api/categories/${encodeURIComponent(categoryId)}`, { method: 'PUT', body: payload });
    return res?.data ?? null;
  },

  async mergeCategories(payload) {
    const res = await apiRequest('/api/categories/merge', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async getPriceSchedules(options = {}) {
    const params = new URLSearchParams();
    if (options.industryCode) params.set('industryCode', options.industryCode);
    if (options.includeHistory) params.set('includeHistory', 'true');
    if (options.atUtc) params.set('atUtc', options.atUtc);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/pricing/schedules${q}`);
    return res?.data ?? [];
  },

  async upsertPriceSchedule(payload) {
    const res = await apiRequest('/api/pricing/schedules', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async deactivatePriceSchedule(scheduleId) {
    const res = await apiRequest(`/api/pricing/schedules/${encodeURIComponent(scheduleId)}`, { method: 'DELETE' });
    return res?.data ?? null;
  },

  async getPricingFormulas(options = {}) {
    const params = new URLSearchParams();
    if (options.industryCode) params.set('industryCode', options.industryCode);
    if (options.includeInactive) params.set('includeInactive', 'true');
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/pricing/formulas${q}`);
    return res?.data ?? [];
  },

  async upsertPricingFormula(payload) {
    const res = await apiRequest('/api/pricing/formulas', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async bindFormulaCategories(formulaId, payload) {
    const res = await apiRequest(`/api/pricing/formulas/${encodeURIComponent(formulaId)}/bind-categories`, {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? null;
  },

  async getDailyPriceBoard(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/pricing/daily-board${q}`);
    return res?.data ?? { organization: null, items: [], updatedTodayCount: 0, carriedForwardCount: 0, publishedCount: 0 };
  },

  async bulkPublishPriceSchedules(payload) {
    const res = await apiRequest('/api/pricing/schedules/bulk-publish', {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? null;
  },

  async getPublicPriceBoard(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/pricing/public/price-board${q}`);
    return res?.data ?? { organization: null, items: [], updatedTodayCount: 0, carriedForwardCount: 0 };
  },

  async calculateFormulaPrice(payload) {
    const res = await apiRequest('/api/pricing/calculate', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async calculateBuybackPrice(payload) {
    const res = await apiRequest('/api/pricing/calculate-buyback', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async calculateTradeInPrice(payload) {
    const res = await apiRequest('/api/pricing/calculate-trade-in', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async getPricingMatrix(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/pricing/matrix${q}`);
    return res?.data ?? { items: [], page: 1, pageSize: 20, totalCount: 0, summary: null };
  },

  async bulkUpdatePricing(payload) {
    const res = await apiRequest('/api/pricing/bulk-update', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async getPriceLists(includeInactive = false) {
    const q = includeInactive ? '?includeInactive=true' : '';
    const res = await apiRequest(`/api/pricing/price-lists${q}`);
    return res?.data ?? [];
  },

  async upsertPriceList(payload) {
    const res = await apiRequest('/api/pricing/price-lists', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async resolvePrice(payload) {
    const res = await apiRequest('/api/pricing/resolve-price', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async getCategoryTree(includeInactive = false) {
    const q = includeInactive ? '?includeInactive=true' : '';
    const res = await apiRequest(`/api/categories/tree${q}`);
    return res?.data ?? [];
  },

  async getBrands(options = {}) {
    const opts = typeof options === 'boolean' ? { includeInactive: options } : options || {};
    const params = new URLSearchParams();
    if (opts.includeInactive) params.set('includeInactive', 'true');
    if (opts.industryCode) params.set('industryCode', opts.industryCode);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/brands${q}`);
    return res?.data ?? [];
  },

  async getUnits(options = {}) {
    const opts = typeof options === 'boolean' ? { includeInactive: options } : options || {};
    const params = new URLSearchParams();
    if (opts.includeInactive) params.set('includeInactive', 'true');
    if (opts.industryCode) params.set('industryCode', opts.industryCode);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/units${q}`);
    return res?.data ?? [];
  },
};
