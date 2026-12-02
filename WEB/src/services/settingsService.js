import { apiRequest } from './apiClient';

export const settingsService = {
  async getEffective(branchCode = '') {
    const q = branchCode ? `?branchCode=${encodeURIComponent(branchCode)}` : '';
    const res = await apiRequest(`/api/settings/effective${q}`);
    return res?.data ?? [];
  },

  async updateSystem(items) {
    const res = await apiRequest('/api/settings/system', { method: 'PUT', body: { items } });
    return res?.data ?? null;
  },

  async updateTenant(items) {
    const res = await apiRequest('/api/settings/tenant', { method: 'PUT', body: { items } });
    return res?.data ?? null;
  },

  async updateBranch(branchCode, items) {
    const res = await apiRequest(`/api/settings/branch/${encodeURIComponent(branchCode)}`, {
      method: 'PUT',
      body: { items },
    });
    return res?.data ?? null;
  },

  async updatePreferences(items) {
    const res = await apiRequest('/api/settings/preferences', { method: 'PUT', body: { items } });
    return res?.data ?? null;
  },

  async getFeatureFlags() {
    const res = await apiRequest('/api/features');
    return res?.data ?? [];
  },

  async toggleFeatureFlag(featureKey, isEnabled) {
    const res = await apiRequest(`/api/features/${encodeURIComponent(featureKey)}`, {
      method: 'PUT',
      body: { isEnabled },
    });
    return res?.data ?? null;
  },

  async getHistory(page = 1, pageSize = 30) {
    const res = await apiRequest(`/api/settings/history?page=${page}&pageSize=${pageSize}`);
    return res?.data ?? { items: [], totalCount: 0, page: 1, pageSize };
  },
};
