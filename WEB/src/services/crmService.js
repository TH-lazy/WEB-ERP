import { apiRequest } from './apiClient';

export const crmService = {
  async getCustomerGroups(includeInactive = false) {
    const q = includeInactive ? '?includeInactive=true' : '';
    const res = await apiRequest(`/api/customers/groups${q}`);
    return res?.data ?? [];
  },

  createCustomerGroup(payload) {
    return apiRequest('/api/customers/groups', { method: 'POST', body: payload });
  },

  updateCustomerGroup(groupId, payload) {
    return apiRequest(`/api/customers/groups/${encodeURIComponent(groupId)}`, {
      method: 'PUT',
      body: payload,
    });
  },

  async getCustomers(search = '', page = 1, pageSize = 50, groupId = '', customerType = '') {
    const params = new URLSearchParams({ search, page: String(page), pageSize: String(pageSize) });
    if (groupId) params.set('groupId', groupId);
    if (customerType) params.set('customerType', customerType);
    const res = await apiRequest(`/api/customers?${params.toString()}`);
    return res?.data ?? { items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 };
  },

  async lookupCustomerByIdentity(identityNo = '', phone = '') {
    const params = new URLSearchParams();
    if (identityNo) params.set('identityNo', String(identityNo).trim());
    if (phone) params.set('phone', String(phone).trim());
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/customers/lookup-identity${q}`);
    return res?.data ?? null;
  },

  createCustomer(payload) {
    return apiRequest('/api/customers', { method: 'POST', body: payload });
  },

  updateCustomer(customerId, payload) {
    return apiRequest(`/api/customers/${encodeURIComponent(customerId)}`, {
      method: 'PUT',
      body: payload,
    });
  },

  adjustLoyalty(customerId, payload) {
    return apiRequest(`/api/customers/${encodeURIComponent(customerId)}/loyalty`, {
      method: 'POST',
      body: payload,
    });
  },

  async getDebts(status = '') {
    const q = status ? `?status=${encodeURIComponent(status)}` : '';
    const res = await apiRequest(`/api/customers/debts${q}`);
    return res?.data ?? [];
  },

  payDebt(debtId, payAmount) {
    return apiRequest(`/api/customers/debts/${encodeURIComponent(debtId)}/pay`, {
      method: 'POST',
      body: { payAmount },
    });
  },

  async getEcosystemWallet(ecosystemId, identityRef = '') {
    const q = identityRef ? `?identityRef=${encodeURIComponent(identityRef)}` : '';
    const res = await apiRequest(`/api/loyalty/ecosystem/${encodeURIComponent(ecosystemId)}/wallet${q}`);
    return res?.data ?? null;
  },

  transactEcosystemLoyalty(payload) {
    return apiRequest('/api/loyalty/ecosystem/transact', {
      method: 'POST',
      body: payload,
    });
  },

  async getEcosystemSettlement(ecosystemId) {
    const res = await apiRequest(`/api/loyalty/ecosystem/${encodeURIComponent(ecosystemId)}/settlement`);
    return res?.data ?? [];
  },

  async getCustomerTradingSummary(customerId) {
    const res = await apiRequest(`/api/customers/${encodeURIComponent(customerId)}/trading-summary`);
    return res?.data ?? null;
  },

  async getMyAddresses() {
    const res = await apiRequest('/api/customers/me/addresses');
    return Array.isArray(res?.data) ? res.data : [];
  },

  upsertMyAddress(payload) {
    return apiRequest('/api/customers/me/addresses', { method: 'POST', body: payload });
  },

  deleteMyAddress(addressId) {
    return apiRequest(`/api/customers/me/addresses/${encodeURIComponent(addressId)}`, { method: 'DELETE' });
  },

  async getArAging(asOfDate = '') {
    const q = asOfDate ? `?asOfDate=${encodeURIComponent(asOfDate)}` : '';
    const res = await apiRequest(`/api/customers/reports/ar-aging${q}`);
    return Array.isArray(res?.data) ? res.data : [];
  },

  runDunningBatch() {
    return apiRequest('/api/customers/dunning/run', { method: 'POST' });
  },
};
