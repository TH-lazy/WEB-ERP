/* eslint-disable react-refresh/only-export-components */
import { createContext, useCallback, useContext, useMemo, useState } from 'react';
import { apiRequest } from '../services/apiClient';
import { safeStorageGet, safeStorageGetJson, safeStorageRemove, safeStorageSet } from '../utils/safeStorage';

const SA_USER_KEY = 'erp_superadmin_user';
const SA_TOKEN_KEY = 'erp_superadmin_token';
const SA_REFRESH_KEY = 'erp_superadmin_refresh';

const SuperAdminAuthContext = createContext(null);

export function SuperAdminAuthProvider({ children }) {
  const [superAdminUser, setSuperAdminUser] = useState(() => safeStorageGetJson(SA_USER_KEY, null));

  const loginSuperAdmin = useCallback(async (username, password) => {
    const res = await apiRequest('/api/auth/login', {
      method: 'POST',
      authScope: 'platform',
      body: { username: String(username || '').trim(), password },
    });
    const data = res?.data;
    const roles = Array.isArray(data?.roles) ? data.roles : [];
    const isPlat = Boolean(data?.user?.isPlatformAdmin) || roles.includes('SYS_ADMIN');
    if (!isPlat || !data?.accessToken) {
      throw new Error('Tài khoản này không có quyền Quản trị Nền tảng (Platform SuperAdmin).');
    }

    const profile = {
      ...data.user,
      roles,
      permissions: Array.isArray(data.permissions) ? data.permissions : [],
    };
    safeStorageSet(SA_TOKEN_KEY, data.accessToken);
    if (data.refreshToken) safeStorageSet(SA_REFRESH_KEY, data.refreshToken);
    safeStorageSet(SA_USER_KEY, JSON.stringify(profile));
    setSuperAdminUser(profile);
    return profile;
  }, []);

  const logoutSuperAdmin = useCallback(async () => {
    const refreshToken = safeStorageGet(SA_REFRESH_KEY);
    if (refreshToken) {
      try {
        await apiRequest('/api/auth/logout', { method: 'POST', authScope: 'platform', body: { refreshToken } });
      } catch {
        // ignore network error on logout
      }
    }
    safeStorageRemove(SA_TOKEN_KEY);
    safeStorageRemove(SA_REFRESH_KEY);
    safeStorageRemove(SA_USER_KEY);
    setSuperAdminUser(null);
  }, []);

  const value = useMemo(
    () => ({
      superAdminUser,
      isAuthenticated: Boolean(superAdminUser && safeStorageGet(SA_TOKEN_KEY)),
      loginSuperAdmin,
      logoutSuperAdmin,
    }),
    [superAdminUser, loginSuperAdmin, logoutSuperAdmin]
  );

  return <SuperAdminAuthContext.Provider value={value}>{children}</SuperAdminAuthContext.Provider>;
}

export function useSuperAdminAuth() {
  const ctx = useContext(SuperAdminAuthContext);
  if (!ctx) throw new Error('useSuperAdminAuth phải nằm trong SuperAdminAuthProvider');
  return ctx;
}
