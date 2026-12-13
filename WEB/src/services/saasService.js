import { apiRequest } from './apiClient';

export const saasService = {
  // === Hybrid Storefront Tenant Resolver (Public) ===
  resolveTenant({ host, slug } = {}) {
    const qs = new URLSearchParams();
    if (host) qs.set('host', host);
    if (slug) qs.set('slug', slug);
    return apiRequest(`/api/tenants/resolve?${qs.toString()}`, { timeoutMs: 4000 });
  },

  // === Platform SuperAdmin Control Plane (authScope: 'platform') ===
  getPlatformOrganizations({ keyword = '', industryCode = '', lifecycleStatus = '', page = 1, pageSize = 50 } = {}) {
    const qs = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (keyword) qs.set('keyword', keyword);
    if (industryCode) qs.set('industryCode', industryCode);
    if (lifecycleStatus) qs.set('lifecycleStatus', lifecycleStatus);
    return apiRequest(`/api/platform/organizations?${qs.toString()}`, { authScope: 'platform' });
  },

  provisionOrganization(payload) {
    return apiRequest('/api/platform/organizations/provision', {
      method: 'POST',
      authScope: 'platform',
      body: JSON.stringify(payload),
    });
  },

  updateOrganizationStatus(orgId, payload) {
    return apiRequest(`/api/platform/organizations/${orgId}/status`, {
      method: 'PATCH',
      authScope: 'platform',
      body: JSON.stringify(payload),
    });
  },

  // === Licenses & Entitlements ===
  getAllLicenses({ status = '', expiringWithinDays = '' } = {}) {
    const qs = new URLSearchParams();
    if (status) qs.set('status', status);
    if (expiringWithinDays) qs.set('expiringWithinDays', String(expiringWithinDays));
    const query = qs.toString();
    return apiRequest(`/api/platform/licenses${query ? `?${query}` : ''}`, { authScope: 'platform' });
  },

  getPlanEntitlements() {
    return apiRequest('/api/platform/entitlements', { authScope: 'platform' });
  },

  issueOrUpdateLicense(payload) {
    return apiRequest('/api/platform/licenses/issue', {
      method: 'POST',
      authScope: 'platform',
      body: JSON.stringify(payload),
    });
  },

  getPlatformPlans(includeInactive = true) {
    return apiRequest(`/api/platform/plans?includeInactive=${includeInactive ? 'true' : 'false'}`, { authScope: 'platform' });
  },

  upsertPlatformPlan(payload) {
    return apiRequest('/api/platform/plans', {
      method: 'POST',
      authScope: 'platform',
      body: JSON.stringify(payload),
    });
  },

  upsertPlanEntitlement(payload) {
    return apiRequest('/api/platform/entitlements', {
      method: 'PUT',
      authScope: 'platform',
      body: JSON.stringify(payload),
    });
  },

  getPlanRequests(status = '') {
    const q = status ? `?status=${encodeURIComponent(status)}` : '';
    return apiRequest(`/api/platform/plan-requests${q}`, { authScope: 'platform' });
  },

  reviewPlanRequest(requestId, payload) {
    return apiRequest(`/api/platform/plan-requests/${requestId}/review`, {
      method: 'POST',
      authScope: 'platform',
      body: JSON.stringify(payload),
    });
  },

  getPlatformAuditLogs(page = 1, pageSize = 30) {
    return apiRequest(`/api/platform/audit-logs?page=${page}&pageSize=${pageSize}`, { authScope: 'platform' });
  },

  triggerLicenseSweep() {
    return apiRequest('/api/platform/licenses/sweep', { method: 'POST', authScope: 'platform' });
  },

  requestPlanChange(payload) {
    return apiRequest('/api/subscriptions/request-change', {
      method: 'POST',
      authScope: 'admin',
      body: JSON.stringify(payload),
    });
  },

  getMyLicense() {
    return apiRequest('/api/licenses/me', { authScope: 'admin', timeoutMs: 4000 });
  },

  // === Tenant Admin: Departments, Branches & Custom Domains ===
  getDepartments() {
    return apiRequest('/api/departments', { authScope: 'admin' });
  },

  createDepartment(payload) {
    return apiRequest('/api/departments', {
      method: 'POST',
      authScope: 'admin',
      body: JSON.stringify(payload),
    });
  },

  updateDepartment(id, payload) {
    return apiRequest(`/api/departments/${id}`, {
      method: 'PUT',
      authScope: 'admin',
      body: JSON.stringify(payload),
    });
  },

  deleteDepartment(id) {
    return apiRequest(`/api/departments/${id}`, {
      method: 'DELETE',
      authScope: 'admin',
    });
  },

  assignUserOrgUnit(userId, payload) {
    return apiRequest(`/api/departments/assign-user/${userId}`, {
      method: 'PUT',
      authScope: 'admin',
      body: JSON.stringify(payload),
    });
  },

  getBranches() {
    return apiRequest('/api/branches', { authScope: 'admin' });
  },

  createBranch(payload) {
    return apiRequest('/api/branches', {
      method: 'POST',
      authScope: 'admin',
      body: JSON.stringify(payload),
    });
  },

  updateBranch(id, payload) {
    return apiRequest(`/api/branches/${id}`, {
      method: 'PUT',
      authScope: 'admin',
      body: JSON.stringify(payload),
    });
  },

  getTenantDomains() {
    return apiRequest('/api/tenant-domains', { authScope: 'admin' });
  },

  upsertTenantDomain(payload) {
    return apiRequest('/api/tenant-domains', {
      method: 'POST',
      authScope: 'admin',
      body: JSON.stringify(payload),
    });
  },
};
