import { apiRequest } from './apiClient';

export const purchaseService = {
  async getSupplierCategories(includeInactive = false) {
    const q = includeInactive ? '?includeInactive=true' : '';
    const res = await apiRequest(`/api/suppliers/categories${q}`);
    return res?.data ?? [];
  },

  createSupplierCategory(payload) {
    return apiRequest('/api/suppliers/categories', { method: 'POST', body: payload });
  },

  updateSupplierCategory(categoryId, payload) {
    return apiRequest(`/api/suppliers/categories/${encodeURIComponent(categoryId)}`, {
      method: 'PUT',
      body: payload,
    });
  },

  async getSuppliers(search = '', categoryId = '', cooperationStatus = '') {
    const params = new URLSearchParams();
    if (search) params.set('search', search);
    if (categoryId) params.set('categoryId', categoryId);
    if (cooperationStatus) params.set('cooperationStatus', cooperationStatus);
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/suppliers${q}`);
    return res?.data ?? [];
  },

  createSupplier(payload) {
    return apiRequest('/api/suppliers', { method: 'POST', body: payload });
  },

  updateSupplier(supplierId, payload) {
    return apiRequest(`/api/suppliers/${encodeURIComponent(supplierId)}`, {
      method: 'PUT',
      body: payload,
    });
  },

  async getPurchaseOrders(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/purchaseorders${q}`);
    return res?.data ?? { items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 };
  },

  createPurchaseOrder(payload) {
    return apiRequest('/api/purchaseorders', { method: 'POST', body: payload });
  },

  updatePoStatus(poId, poStatus) {
    return apiRequest(`/api/purchaseorders/${encodeURIComponent(poId)}/status`, {
      method: 'PATCH',
      body: { poStatus },
    });
  },

  async getPurchaseOrderById(poId) {
    const res = await apiRequest(`/api/purchaseorders/${encodeURIComponent(poId)}`);
    return res?.data ?? null;
  },

  recordPoReceipt(payload) {
    return apiRequest('/api/purchaseorders/record-receipt', { method: 'POST', body: payload });
  },

  async getSupplierDebts(status = '', page = 1, pageSize = 20) {
    const p = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (status) p.set('status', status);
    const res = await apiRequest(`/api/suppliers/debts?${p.toString()}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  paySupplierDebt(supplierDebtId, payAmount, paymentMethod = 'BANK_TRANSFER', referenceNo = '') {
    return apiRequest(`/api/suppliers/debts/${encodeURIComponent(supplierDebtId)}/pay`, {
      method: 'POST',
      body: { payAmount, paymentMethod, referenceNo },
    });
  },

  async getVendorInvoices(matchStatus = '', page = 1, pageSize = 25) {
    const p = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (matchStatus) p.set('matchStatus', matchStatus);
    const res = await apiRequest(`/api/suppliers/vendor-invoices?${p.toString()}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  createVendorInvoice(payload) {
    return apiRequest('/api/suppliers/vendor-invoices', { method: 'POST', body: payload });
  },

  approveVendorInvoiceVariance(vendorInvoiceId, approvalNote = '') {
    return apiRequest(`/api/suppliers/vendor-invoices/${encodeURIComponent(vendorInvoiceId)}/approve-variance`, {
      method: 'POST',
      body: { approvalNote },
    });
  },

  async getApAging(asOfDate = '') {
    const q = asOfDate ? `?asOfDate=${encodeURIComponent(asOfDate)}` : '';
    const res = await apiRequest(`/api/suppliers/reports/ap-aging${q}`);
    return Array.isArray(res?.data) ? res.data : [];
  },
};
