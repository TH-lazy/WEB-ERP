import { apiRequest, getApiBaseUrl } from './apiClient';

function qs(params) {
  const s = new URLSearchParams();
  Object.entries(params || {}).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') s.set(k, String(v));
  });
  const txt = s.toString();
  return txt ? `?${txt}` : '';
}

export const platformService = {
  getNotifications: (params = {}) => apiRequest(`/api/notifications${qs(params)}`),
  markNotificationRead: (id) => apiRequest(`/api/notifications/${id}/read`, { method: 'POST' }),
  markAllNotificationsRead: (organizationId) =>
    apiRequest(`/api/notifications/read-all${qs({ organizationId })}`, { method: 'POST' }),

  getPlans: () => apiRequest('/api/subscriptions/plans'),
  getCurrentSubscription: (organizationId) =>
    apiRequest(`/api/subscriptions/current${qs({ organizationId })}`),
  changePlan: (payload) =>
    apiRequest('/api/subscriptions/change-plan', { method: 'POST', body: JSON.stringify(payload) }),

  getWorkflowDefinitions: () => apiRequest('/api/workflows/definitions'),
  getApprovalRequests: (params = {}) => apiRequest(`/api/workflows/requests${qs(params)}`),
  submitApproval: (payload) =>
    apiRequest('/api/workflows/requests', { method: 'POST', body: JSON.stringify(payload) }),
  decideApproval: (id, payload) =>
    apiRequest(`/api/workflows/requests/${id}/decide`, { method: 'POST', body: JSON.stringify(payload) }),

  getFiles: (params = {}) => apiRequest(`/api/files${qs(params)}`),
  deleteFile: (id) => apiRequest(`/api/files/${id}`, { method: 'DELETE' }),
  getFileDownloadUrl: (id) => `${getApiBaseUrl()}/api/files/${id}/download`,
  uploadFile: async ({ file, category = 'DOCUMENT', referenceType = '', referenceId = '' }) => {
    const formData = new FormData();
    formData.append('file', file);
    formData.append('category', category);
    if (referenceType) formData.append('referenceType', referenceType);
    if (referenceId) formData.append('referenceId', referenceId);

    const token =
      localStorage.getItem('erp_elite_admin_token') ||
      localStorage.getItem('erp_elite_access_token') ||
      localStorage.getItem('erp_elite_customer_token') ||
      '';
    const orgId = localStorage.getItem('erp_elite_active_org_id') || '';
    const headers = {};
    if (token) headers.Authorization = `Bearer ${token}`;
    if (orgId) headers['X-Organization-Id'] = orgId;

    const res = await fetch(`${getApiBaseUrl()}/api/files/upload`, {
      method: 'POST',
      headers,
      body: formData,
    });
    const json = await res.json().catch(() => ({}));
    if (!res.ok || json.success === false) {
      throw new Error(json.message || `Upload thất bại (HTTP ${res.status})`);
    }
    return json.data ?? json;
  },
};
