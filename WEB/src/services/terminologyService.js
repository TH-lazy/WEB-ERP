import { apiRequest } from './apiClient';

function qs(params) {
  const sp = new URLSearchParams();
  Object.entries(params || {}).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') {
      sp.set(k, String(v));
    }
  });
  const str = sp.toString();
  return str ? `?${str}` : '';
}

export const terminologyService = {
  async getEffective({ industryCode, organizationId } = {}) {
    const res = await apiRequest(`/api/settings/terminology/effective${qs({ industryCode, organizationId })}`, {
      timeoutMs: 4000,
    });
    return res?.data || { dictionary: {}, items: [] };
  },

  async getManageList({ industryCode, moduleCode } = {}) {
    const res = await apiRequest(`/api/settings/terminology/manage${qs({ industryCode, moduleCode })}`, {
      authScope: 'admin',
      timeoutMs: 6000,
    });
    return Array.isArray(res?.data) ? res.data : [];
  },

  async upsertTenant(items) {
    const res = await apiRequest('/api/settings/terminology/tenant', {
      method: 'PUT',
      authScope: 'admin',
      body: { items },
      timeoutMs: 8000,
    });
    return res?.data;
  },

  async resetTenant(moduleCode = null) {
    const res = await apiRequest('/api/settings/terminology/reset', {
      method: 'POST',
      authScope: 'admin',
      body: { moduleCode },
      timeoutMs: 8000,
    });
    return res?.data;
  },
};
