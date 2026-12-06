/**
 * Parser mã QR CCCD gắn chip Việt Nam chuẩn Bộ Công An (IMP-UX-004, AC-P07).
 * Chạy 100% cục bộ tại trình duyệt (Zero image upload — tuân thủ NĐ 13/2023/NĐ-CP).
 *
 * Cấu trúc chuẩn:
 * - 7 trường: identityNo | oldIdentityNo | fullName | ddMMyyyy (DOB) | gender | permanentAddress | ddMMyyyy (issuedDate)
 * - 6 trường (bỏ trống oldIdentityNo): identityNo | fullName | ddMMyyyy | gender | permanentAddress | ddMMyyyy
 */

function parseDdMmYyyy(raw, allowFuture = false) {
  const s = String(raw || '').trim();
  if (!/^\d{8}$/.test(s)) return null;
  const dd = Number(s.slice(0, 2));
  const mm = Number(s.slice(2, 4));
  const yyyy = Number(s.slice(4, 8));
  if (yyyy < 1900 || yyyy > 2100 || mm < 1 || mm > 12 || dd < 1 || dd > 31) return null;
  const d = new Date(Date.UTC(yyyy, mm - 1, dd));
  if (d.getUTCFullYear() !== yyyy || d.getUTCMonth() !== mm - 1 || d.getUTCDate() !== dd) return null;
  if (!allowFuture) {
    const today = new Date();
    const todayUtc = Date.UTC(today.getUTCFullYear(), today.getUTCMonth(), today.getUTCDate());
    if (d.getTime() > todayUtc) return null;
  }
  return `${String(yyyy).padStart(4, '0')}-${String(mm).padStart(2, '0')}-${String(dd).padStart(2, '0')}`;
}

function normalizeGender(raw) {
  const g = String(raw || '').trim().toLowerCase();
  if (g === 'nam' || g === 'male' || g === 'm') return 'MALE';
  if (g === 'nữ' || g === 'nu' || g === 'female' || g === 'f') return 'FEMALE';
  if (!g) return '';
  return 'OTHER';
}

export function isLikelyCccdQrString(rawText) {
  const s = String(rawText || '').trim();
  if (!s.includes('|')) return false;
  const parts = s.split('|');
  return parts.length >= 6 && /^\d{9,12}$/.test(parts[0].trim());
}

export function parseVietnameseCccdQr(rawText) {
  const text = String(rawText || '').trim();
  if (!text) {
    return { ok: false, error: 'Chuỗi QR trống.' };
  }

  const parts = text.split('|').map((p) => p.trim());
  if (parts.length < 6) {
    return { ok: false, error: 'Định dạng QR không khớp chuẩn CCCD Việt Nam (cần tối thiểu 6 trường phân tách bởi dấu "|").' };
  }

  const identityNo = parts[0];
  if (!/^\d{12}$/.test(identityNo) && !/^\d{9}$/.test(identityNo)) {
    return { ok: false, error: 'Số CCCD/CMND phải gồm đúng 12 chữ số (CCCD) hoặc 9 chữ số (CMND cũ).' };
  }

  let oldIdentityNo = '';
  let fullName = '';
  let dobRaw = '';
  let genderRaw = '';
  let permanentAddress = '';
  let issuedDateRaw = '';

  if (parts.length >= 7) {
    oldIdentityNo = parts[1];
    fullName = parts[2];
    dobRaw = parts[3];
    genderRaw = parts[4];
    permanentAddress = parts[5];
    issuedDateRaw = parts[6];
  } else {
    // 6-field variant (no oldIdentityNo slot)
    fullName = parts[1];
    dobRaw = parts[2];
    genderRaw = parts[3];
    permanentAddress = parts[4];
    issuedDateRaw = parts[5];
  }

  if (!fullName || fullName.length < 2) {
    return { ok: false, error: 'Không trích xuất được Họ tên hợp lệ từ mã QR CCCD.' };
  }

  const dateOfBirth = parseDdMmYyyy(dobRaw, false);
  if (dobRaw && !dateOfBirth) {
    return { ok: false, error: `Ngày sinh "${dobRaw}" không hợp lệ hoặc nằm ở tương lai.` };
  }

  const identityIssuedDate = parseDdMmYyyy(issuedDateRaw, false);
  if (issuedDateRaw && !identityIssuedDate) {
    return { ok: false, error: `Ngày cấp CCCD "${issuedDateRaw}" không hợp lệ hoặc nằm ở tương lai.` };
  }

  const gender = normalizeGender(genderRaw);

  return {
    ok: true,
    data: {
      identityNo,
      oldIdentityNo: /^\d{9,12}$/.test(oldIdentityNo) ? oldIdentityNo : '',
      fullName,
      dateOfBirth: dateOfBirth || '',
      gender,
      permanentAddress,
      addressLine: permanentAddress,
      identityIssuedDate: identityIssuedDate || '',
      identityIssuedPlace: 'Cục Cảnh sát QLHC về TTXH',
    },
  };
}
