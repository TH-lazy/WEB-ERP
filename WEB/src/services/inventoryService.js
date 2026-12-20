import { apiRequest, generateMessageId } from './apiClient';

export const inventoryService = {
  checkHealth() {
    return apiRequest('/health', { timeoutMs: 3000 });
  },

  async getWarehouses(includeInactive = false) {
    const q = includeInactive ? '?includeInactive=true' : '';
    const res = await apiRequest(`/api/InventoryBalance/warehouses${q}`);
    return res?.data ?? [];
  },

  async getAllBalances() {
    const res = await apiRequest('/api/InventoryBalance');
    return res?.data ?? [];
  },

  async getBalancesPaged(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/InventoryBalance/paged${q}`);
    return res?.data ?? { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
  },

  async getDocuments() {
    const res = await apiRequest('/api/InventoryBalance/documents');
    return res?.data ?? [];
  },

  async getDocumentsPaged(page = 1, pageSize = 20) {
    const res = await apiRequest(`/api/InventoryBalance/documents/paged?page=${page}&pageSize=${pageSize}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  async getBalancesByWarehouse(warehouseRef) {
    const res = await apiRequest(`/api/InventoryBalance/warehouse/${encodeURIComponent(warehouseRef)}`);
    return res?.data ?? [];
  },

  async getBalanceDetail(warehouseRef, variantRef) {
    const res = await apiRequest(
      `/api/InventoryBalance/warehouse/${encodeURIComponent(warehouseRef)}/variant/${encodeURIComponent(variantRef)}`
    );
    return res?.data ?? null;
  },

  reserveStock(payload) {
    return apiRequest('/api/InventoryBalance/reserve', {
      method: 'POST',
      body: {
        messageId: payload.messageId || generateMessageId(),
        ...payload,
      },
    });
  },

  releaseStock(payload) {
    return apiRequest('/api/InventoryBalance/release', {
      method: 'POST',
      body: {
        messageId: payload.messageId || generateMessageId(),
        ...payload,
      },
    });
  },

  issueStock(payload) {
    return apiRequest('/api/InventoryBalance/issue', {
      method: 'POST',
      body: {
        messageId: payload.messageId || generateMessageId(),
        ...payload,
      },
    });
  },

  createReceiptPo(payload) {
    return apiRequest('/api/InventoryBalance/receipt-po', {
      method: 'POST',
      body: payload,
    });
  },

  upsertWarehouse(payload) {
    return apiRequest('/api/InventoryBalance/warehouses', { method: 'POST', body: payload });
  },

  async getTransfers(page = 1, pageSize = 20) {
    const res = await apiRequest(`/api/InventoryBalance/transfers?page=${page}&pageSize=${pageSize}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  createTransferOut(payload) {
    return apiRequest('/api/InventoryBalance/transfers', { method: 'POST', body: payload });
  },

  completeTransferIn(transferId) {
    return apiRequest(`/api/InventoryBalance/transfers/${encodeURIComponent(transferId)}/complete`, { method: 'POST' });
  },

  async getAdjustments(page = 1, pageSize = 20) {
    const res = await apiRequest(`/api/InventoryBalance/adjustments?page=${page}&pageSize=${pageSize}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  createAdjustment(payload) {
    return apiRequest('/api/InventoryBalance/adjustments', { method: 'POST', body: payload });
  },

  submitHandheldCounts(payload) {
    const isUuid = (val) => typeof val === 'string' && /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(val);
    const idempotencyKey = isUuid(payload.idempotencyKey) ? payload.idempotencyKey : generateMessageId();
    return apiRequest('/api/InventoryBalance/adjustments', {
      method: 'POST',
      body: {
        idempotencyKey,
        warehouseId: isUuid(payload.warehouseId) ? payload.warehouseId : '00000000-0000-0000-0000-000000000000',
        warehouseRef: payload.warehouseRef || 'HCM-MAIN',
        variantRef: payload.variantRef,
        countedQty: Number(payload.countedQty || 0),
        reason: payload.reason || `Kiểm đếm Handheld PWA (${payload.skuCode || ''})`,
      },
    });
  },

  async getCustomerSerialWarranties(customerRef = '', page = 1, pageSize = 25) {
    const p = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (customerRef) p.set('search', customerRef);
    p.set('status', 'SOLD');
    const res = await apiRequest(`/api/InventoryBalance/serials?${p.toString()}`);
    return res?.data?.items || res?.data?.Items || (Array.isArray(res?.data) ? res.data : []);
  },

  async getSerials(search = '', status = '', page = 1, pageSize = 20) {
    const p = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (search) p.set('search', search);
    if (status) p.set('status', status);
    const res = await apiRequest(`/api/InventoryBalance/serials?${p.toString()}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  registerSerial(payload) {
    return apiRequest('/api/InventoryBalance/serials', { method: 'POST', body: payload });
  },

  assignSerial(payload) {
    return apiRequest('/api/InventoryBalance/serials/assign', { method: 'POST', body: payload });
  },

  async getFefoLots(variantRef = '', daysToExpire = 3650) {
    const p = new URLSearchParams({ daysToExpire: String(daysToExpire) });
    if (variantRef) p.set('variantRef', variantRef);
    const res = await apiRequest(`/api/InventoryBalance/lots/fefo?${p.toString()}`);
    return res?.data ?? [];
  },

  allocateFefo(payload) {
    return apiRequest('/api/InventoryBalance/lots/allocate-fefo', { method: 'POST', body: payload });
  },

  async getValuationReport() {
    const res = await apiRequest('/api/InventoryBalance/reports/valuation');
    return res?.data ?? { warehouses: [], topSkus: [] };
  },

  async getDashboardSummary(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/InventoryBalance/reports/dashboard-summary${q}`);
    return res?.data ?? { kpi: null, byWarehouse: [], lowStockItems: [] };
  },

  async getCostLayers(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/InventoryBalance/cost-layers${q}`);
    return res?.data ?? { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
  },

  async getCostSummary(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/InventoryBalance/cost-summary${q}`);
    return res?.data ?? [];
  },

  async getStorageLocations(warehouseId = '', includeInactive = false) {
    const p = new URLSearchParams();
    if (warehouseId) p.set('warehouseId', warehouseId);
    if (includeInactive) p.set('includeInactive', 'true');
    const q = p.toString() ? `?${p.toString()}` : '';
    const res = await apiRequest(`/api/InventoryBalance/locations${q}`);
    return res?.data ?? [];
  },

  async upsertStorageLocation(payload) {
    const res = await apiRequest('/api/InventoryBalance/locations', {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? null;
  },

  async getProductWarehouseLocations(productRef) {
    const res = await apiRequest(`/api/InventoryBalance/product/${encodeURIComponent(productRef)}/locations`);
    return res?.data ?? [];
  },

  async getVariantWarehouseLocations(variantRef) {
    const res = await apiRequest(`/api/InventoryBalance/variant/${encodeURIComponent(variantRef)}/locations`);
    return res?.data ?? [];
  },

  async assignStockLocation(payload) {
    const res = await apiRequest('/api/InventoryBalance/locations/assign', {
      method: 'POST',
      body: payload,
    });
    return res?.data ?? null;
  },
};
