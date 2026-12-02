import { apiRequest } from './apiClient';

export const iamAdminService = {
  async getOverview() {
    const res = await apiRequest('/api/iam/overview');
    return res?.data ?? null;
  },

  async getUsers(search = '') {
    const q = search ? `?search=${encodeURIComponent(search)}` : '';
    const res = await apiRequest(`/api/users${q}`);
    return res?.data ?? [];
  },

  async createUser(payload) {
    const res = await apiRequest('/api/users', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async updateUserRoles(userId, roleIds) {
    const res = await apiRequest(`/api/users/${encodeURIComponent(userId)}/roles`, {
      method: 'PUT',
      body: { roleIds },
    });
    return res?.data ?? null;
  },

  async setUserPermissionOverride(userId, payload) {
    const res = await apiRequest(`/api/users/${encodeURIComponent(userId)}/permissions/override`, {
      method: 'PUT',
      body: payload,
    });
    return res?.data ?? null;
  },

  async updateUserScopes(userId, warehouses, branches) {
    const res = await apiRequest(`/api/users/${encodeURIComponent(userId)}/scopes`, {
      method: 'PUT',
      body: { warehouses, branches },
    });
    return res?.data ?? null;
  },

  async getRoles() {
    const res = await apiRequest('/api/roles');
    return res?.data ?? [];
  },

  async createRole(payload) {
    const res = await apiRequest('/api/roles', { method: 'POST', body: payload });
    return res?.data ?? null;
  },

  async getRoleMatrix(roleId) {
    const res = await apiRequest(`/api/roles/${encodeURIComponent(roleId)}/matrix`);
    return res?.data ?? null;
  },

  async updateRolePermissions(roleId, permissionCodes) {
    const res = await apiRequest(`/api/roles/${encodeURIComponent(roleId)}/permissions`, {
      method: 'PUT',
      body: { permissionCodes },
    });
    return res?.data ?? null;
  },

  async updateRoleDataScopes(roleId, scopes) {
    const res = await apiRequest(`/api/roles/${encodeURIComponent(roleId)}/data-scopes`, {
      method: 'PUT',
      body: { scopes },
    });
    return res?.data ?? null;
  },

  async getPermissionCatalog() {
    const res = await apiRequest('/api/permissions');
    return res?.data ?? [];
  },

  async getDataScopeCatalog() {
    const res = await apiRequest('/api/data-scopes');
    return res?.data ?? [];
  },

  async getMyPermissions() {
    const res = await apiRequest('/api/me/permissions');
    return res?.data ?? null;
  },

  async getAuditLogs(page = 1, pageSize = 30, actionType = '') {
    const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
    if (actionType) params.set('actionType', actionType);
    const res = await apiRequest(`/api/audit-logs?${params.toString()}`);
    return res?.data ?? { items: [], totalCount: 0, page: 1, pageSize };
  },
};
