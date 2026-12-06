/**
 * Safe browser storage helpers preventing QuotaExceededError / SecurityError crashes
 * in strict privacy mode, sandboxed iframes, or full localStorage conditions.
 */

export function safeStorageGet(key, fallback = null) {
  try {
    if (typeof localStorage === 'undefined') return fallback;
    const val = localStorage.getItem(key);
    return val !== null ? val : fallback;
  } catch {
    return fallback;
  }
}

export function safeStorageSet(key, value) {
  try {
    if (typeof localStorage === 'undefined') return false;
    localStorage.setItem(key, value);
    return true;
  } catch (err) {
    if (typeof console !== 'undefined') {
      console.warn(`[safeStorage] Failed to write key "${key}":`, err?.message || err);
    }
    return false;
  }
}

export function safeStorageRemove(key) {
  try {
    if (typeof localStorage === 'undefined') return false;
    localStorage.removeItem(key);
    return true;
  } catch {
    return false;
  }
}

export function safeStorageGetJson(key, fallback = null) {
  try {
    const raw = safeStorageGet(key, null);
    if (!raw) return fallback;
    return JSON.parse(raw);
  } catch {
    return fallback;
  }
}

export function toSafeArray(value) {
  return Array.isArray(value) ? value.filter((item) => item !== null && item !== undefined) : [];
}
