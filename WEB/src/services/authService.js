import { apiRequest } from './apiClient';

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
      localStorage.setItem(TOKEN_KEY, res.data.accessToken);
      if (res.data.refreshToken) localStorage.setItem(REFRESH_KEY, res.data.refreshToken);
      localStorage.setItem(USER_KEY, JSON.stringify(res.data.user));
    }
    return res?.data;
  },

  async refreshToken() {
    const refreshToken = localStorage.getItem(REFRESH_KEY);
    if (!refreshToken) return null;
    const res = await apiRequest('/api/auth/refresh', {
      method: 'POST',
      body: { refreshToken },
    });
    if (res?.data?.accessToken) {
      localStorage.setItem(TOKEN_KEY, res.data.accessToken);
      if (res.data.refreshToken) localStorage.setItem(REFRESH_KEY, res.data.refreshToken);
      localStorage.setItem(USER_KEY, JSON.stringify(res.data.user));
    }
    return res?.data;
  },

  async logout() {
    const refreshToken = localStorage.getItem(REFRESH_KEY);
    if (refreshToken) {
      try {
        await apiRequest('/api/auth/logout', { method: 'POST', body: { refreshToken } });
      } catch {
        // Best-effort server revoke
      }
    }
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(REFRESH_KEY);
    localStorage.removeItem(USER_KEY);
  },

  getToken() {
    return localStorage.getItem(TOKEN_KEY);
  },

  getCurrentUser() {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? JSON.parse(raw) : null;
    } catch {
      return null;
    }
  },

  async getUserMenus(userId) {
    const res = await apiRequest(`/api/auth/menus/${encodeURIComponent(userId)}`);
    return res?.data ?? [];
  },
};
