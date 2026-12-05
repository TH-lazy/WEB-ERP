const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL || 'http://localhost:5100').replace(/\/$/, '');

export function getApiBaseUrl() {
  return API_BASE_URL;
}

export function generateMessageId() {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0;
    const v = c === 'x' ? r : (r & 0x3) | 0x8;
    return v.toString(16);
  });
}

export class ApiError extends Error {
  constructor(message, status, errorCode = 'ERR_UNKNOWN', payload = null) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.errorCode = errorCode;
    this.payload = payload;
  }
}

let inFlightRefresh = null;

async function tryRefreshAccessToken(isAdminPath) {
  if (typeof localStorage === 'undefined') return null;
  const refreshKey = isAdminPath ? 'erp_elite_admin_refresh' : 'erp_elite_customer_refresh';
  const tokenKey = isAdminPath ? 'erp_elite_admin_token' : 'erp_elite_customer_token';
  const refreshToken = localStorage.getItem(refreshKey);
  if (!refreshToken) return null;

  if (!inFlightRefresh) {
    inFlightRefresh = (async () => {
      try {
        const res = await fetch(`${API_BASE_URL}/api/auth/refresh`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ refreshToken }),
        });
        if (!res.ok) {
          localStorage.removeItem(refreshKey);
          return null;
        }
        const json = await res.json();
        const data = json?.data;
        if (data?.accessToken) {
          localStorage.setItem(tokenKey, data.accessToken);
          if (data.refreshToken) localStorage.setItem(refreshKey, data.refreshToken);
          return data.accessToken;
        }
        return null;
      } catch {
        return null;
      } finally {
        inFlightRefresh = null;
      }
    })();
  }
  return inFlightRefresh;
}

export async function apiRequest(path, options = {}) {
  const { method = 'GET', body, headers = {}, timeoutMs = 8000, _retried = false } = options;
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);

  const currentPort = typeof window !== 'undefined' ? Number(window.location.port || 0) : 0;
  const isAdminPath =
    typeof window !== 'undefined' &&
    (window.location.pathname.startsWith('/admin') || (currentPort >= 6001 && currentPort <= 6008));
  const token =
    typeof localStorage !== 'undefined'
      ? localStorage.getItem(isAdminPath ? 'erp_elite_admin_token' : 'erp_elite_customer_token') ||
        localStorage.getItem('erp_elite_access_token')
      : null;
  const orgId = typeof localStorage !== 'undefined' ? localStorage.getItem('erp_elite_active_org_id') : null;
  const branchCode = typeof localStorage !== 'undefined' ? localStorage.getItem('erp_elite_active_branch_code') : null;

  try {
    const response = await fetch(`${API_BASE_URL}${path}`, {
      method,
      headers: {
        'Content-Type': 'application/json',
        ...(orgId ? { 'X-Organization-Id': orgId } : {}),
        ...(branchCode ? { 'X-Branch-Code': branchCode } : {}),
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...headers,
      },
      body: body !== undefined ? (typeof body === 'string' ? body : JSON.stringify(body)) : undefined,
      signal: controller.signal,
    });

    // Tự động gia hạn Access Token (15 phút) bằng Refresh Token Rotation khi gặp HTTP 401
    if (
      response.status === 401 &&
      !_retried &&
      !path.startsWith('/api/auth/login') &&
      !path.startsWith('/api/auth/refresh')
    ) {
      const freshToken = await tryRefreshAccessToken(isAdminPath);
      if (freshToken) {
        return apiRequest(path, {
          ...options,
          _retried: true,
          headers: { ...headers, Authorization: `Bearer ${freshToken}` },
        });
      }
    }

    const contentType = response.headers.get('content-type') || '';
    const payload = contentType.includes('application/json') ? await response.json() : null;

    if (!response.ok || (payload && payload.success === false)) {
      throw new ApiError(
        payload?.message || `Yêu cầu thất bại (HTTP ${response.status})`,
        response.status,
        payload?.errorCode || 'ERR_HTTP',
        payload
      );
    }

    return payload;
  } finally {
    clearTimeout(timer);
  }
}

export { API_BASE_URL };
