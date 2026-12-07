import { apiRequest } from './apiClient';
import { safeStorageGet, safeStorageGetJson, safeStorageRemove, safeStorageSet } from '../utils/safeStorage';

const TOKEN_KEY = 'erp_elite_access_token';
const REFRESH_KEY = 'erp_elite_refresh_token';
const USER_KEY = 'erp_elite_user';

export const authService = {
  async login(username, password) {
    const res = await apiRequest('/api/auth/login', {
      method: 'POST',
      body: { username, password },
    });
    if (res?.data?.accessToken) {
      safeStorageSet(TOKEN_KEY, res.data.accessToken);
      if (res.data.refreshToken) safeStorageSet(REFRESH_KEY, res.data.refreshToken);
      safeStorageSet(USER_KEY, JSON.stringify(res.data.user));
    }
    return res?.data;
  },

  async refreshToken() {
    const refreshToken = safeStorageGet(REFRESH_KEY);
    if (!refreshToken) return null;
    const res = await apiRequest('/api/auth/refresh', {
      method: 'POST',
      body: { refreshToken },
    });
    if (res?.data?.accessToken) {
      safeStorageSet(TOKEN_KEY, res.data.accessToken);
      if (res.data.refreshToken) safeStorageSet(REFRESH_KEY, res.data.refreshToken);
      safeStorageSet(USER_KEY, JSON.stringify(res.data.user));
    }
    return res?.data;
  },

  async logout() {
    const refreshToken = safeStorageGet(REFRESH_KEY);
    if (refreshToken) {
      try {
        await apiRequest('/api/auth/logout', { method: 'POST', body: { refreshToken } });
      } catch (err) {
        console.warn('[authService] Best-effort logout revoke failed:', err?.message || err);
      }
    }
    safeStorageRemove(TOKEN_KEY);
    safeStorageRemove(REFRESH_KEY);
    safeStorageRemove(USER_KEY);
  },

  getToken() {
    return safeStorageGet(TOKEN_KEY);
  },

  getCurrentUser() {
    return safeStorageGetJson(USER_KEY, null);
  },

  async getUserMenus(userId) {
    const res = await apiRequest(`/api/auth/menus/${encodeURIComponent(userId)}`);
    return res?.data ?? [];
  },
};
