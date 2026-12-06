/**
 * H6 (BUG-LIVE-006): Chuẩn hóa parse & hiển thị ngày giờ UTC từ SQL Server / .NET API
 * sang giờ Việt Nam (Asia/Ho_Chi_Minh, UTC+7), tránh lệch -7 giờ khi chuỗi ISO thiếu hậu tố 'Z'.
 */

const HAS_TZ_REGEX = /(Z|[+-]\d{2}:?\d{2})$/i;

export function parseUtcDate(value) {
  if (!value) return null;
  if (value instanceof Date) {
    return Number.isNaN(value.getTime()) ? null : value;
  }
  if (typeof value === 'number') {
    const d = new Date(value);
    return Number.isNaN(d.getTime()) ? null : d;
  }
  const raw = String(value).trim();
  if (!raw) return null;

  // Chuẩn hóa "YYYY-MM-DD HH:mm:ss" -> "YYYY-MM-DDTHH:mm:ssZ"
  let normalized = raw.includes('T') ? raw : raw.replace(' ', 'T');
  if (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/.test(normalized) && !HAS_TZ_REGEX.test(normalized)) {
    normalized = `${normalized}Z`;
  }

  const parsed = new Date(normalized);
  return Number.isNaN(parsed.getTime()) ? null : parsed;
}

export function formatDateTimeVN(value, fallback = '') {
  const d = parseUtcDate(value);
  if (!d) return fallback;
  return d.toLocaleString('vi-VN', {
    timeZone: 'Asia/Ho_Chi_Minh',
    hour12: false,
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  });
}

export function formatDateVN(value, fallback = '') {
  const d = parseUtcDate(value);
  if (!d) return fallback;
  return d.toLocaleDateString('vi-VN', {
    timeZone: 'Asia/Ho_Chi_Minh',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  });
}
