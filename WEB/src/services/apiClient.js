import { safeStorageGet, safeStorageRemove, safeStorageSet } from '../utils/safeStorage';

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

async function tryRefreshAccessToken(scope) {
  const refreshKey =
    scope === 'platform'
      ? 'erp_superadmin_refresh'
      : scope === 'admin'
        ? 'erp_elite_admin_refresh'
        : 'erp_elite_customer_refresh';
  const tokenKey =
    scope === 'platform'
      ? 'erp_superadmin_token'
      : scope === 'admin'
        ? 'erp_elite_admin_token'
        : 'erp_elite_customer_token';
  const refreshToken = safeStorageGet(refreshKey);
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
          safeStorageRemove(refreshKey);
          return null;
        }
        const json = await res.json();
        const data = json?.data;
        if (data?.accessToken) {
          safeStorageSet(tokenKey, data.accessToken);
          if (data.refreshToken) safeStorageSet(refreshKey, data.refreshToken);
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
  const pathname = typeof window !== 'undefined' ? window.location.pathname : '';
  const isPlatformScope =
    options.authScope === 'platform' ||
    currentPort === 7000 ||
    pathname.startsWith('/superadmin');
  const isAdminScope =
    !isPlatformScope &&
    (options.authScope === 'admin' || pathname.startsWith('/admin') || (currentPort >= 6001 && currentPort <= 6099));
  const scope = isPlatformScope ? 'platform' : isAdminScope ? 'admin' : 'customer';

  const token = isPlatformScope
    ? safeStorageGet('erp_superadmin_token')
    : (safeStorageGet(isAdminScope ? 'erp_elite_admin_token' : 'erp_elite_customer_token') ||
       safeStorageGet('erp_elite_access_token'));
  const orgId = (isPlatformScope || options.skipOrgHeader) ? null : safeStorageGet('erp_elite_active_org_id');
  const branchCode = (isPlatformScope || options.skipOrgHeader) ? null : safeStorageGet('erp_elite_active_branch_code');

  try {
    let response;
    try {
      response = await fetch(`${API_BASE_URL}${path}`, {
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
    } catch (fetchErr) {
      if (fetchErr?.name === 'AbortError') {
        throw new ApiError('Yêu cầu quá thời gian chờ phản hồi từ máy chủ.', 408, 'ERR_TIMEOUT');
      }
      throw new ApiError('Không thể kết nối tới máy chủ API. Vui lòng kiểm tra mạng hoặc dịch vụ.', 0, 'ERR_NETWORK');
    }

    // Tự động gia hạn Access Token (15 phút) bằng Refresh Token Rotation khi gặp HTTP 401
    if (
      response.status === 401 &&
      !_retried &&
      !path.startsWith('/api/auth/login') &&
      !path.startsWith('/api/auth/refresh')
    ) {
      const freshToken = await tryRefreshAccessToken(scope);
      if (freshToken) {
        return apiRequest(path, {
          ...options,
          _retried: true,
          headers: { ...headers, Authorization: `Bearer ${freshToken}` },
        });
      }
    }

    if (typeof window !== 'undefined') {
      const licStatus = response.headers.get('X-License-Status') || response.headers.get('X-License-Warning');
      const licDays = response.headers.get('X-License-Days-Remaining');
      if (licStatus || response.status === 402) {
        window.dispatchEvent(
          new CustomEvent('erp:license-status', {
            detail: { status: response.status === 402 ? 'BLOCKED' : licStatus, daysRemaining: licDays ? Number(licDays) : null },
          })
        );
      }
    }

    const contentType = response.headers.get('content-type') || '';
    let payload = null;
    if (response.status !== 204 && contentType.includes('application/json')) {
      const text = await response.text();
      if (text) {
        try {
          payload = JSON.parse(text);
        } catch {
          throw new ApiError(
            `Phản hồi JSON từ máy chủ không hợp lệ (HTTP ${response.status}).`,
            response.status,
            'ERR_INVALID_JSON'
          );
        }
      }
    }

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
