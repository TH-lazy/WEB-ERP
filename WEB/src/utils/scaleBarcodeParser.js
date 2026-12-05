/**
 * Parser mã vạch cân điện tử EAN-13 (Benchmark B1, ERP-SPEC-002 §11.1, AC-P09).
 * Chuẩn siêu thị / thực phẩm tươi sống:
 *   [2-digit Prefix (default "20")] [5-digit PLU] [5-digit Weight/Qty] [1-digit EAN-13 Checksum]
 * VD: "2000105012505" -> prefix="20", plu="00105", weightKg=1.250 (chia cho 1000).
 */

export function computeEan13CheckDigit(first12Digits) {
  const s = String(first12Digits || '');
  if (!/^\d{12}$/.test(s)) return -1;
  let sum = 0;
  for (let i = 0; i < 12; i += 1) {
    const digit = Number(s[i]);
    sum += i % 2 === 0 ? digit : digit * 3;
  }
  return (10 - (sum % 10)) % 10;
}

export function isValidEan13(code) {
  const s = String(code || '').trim();
  if (!/^\d{13}$/.test(s)) return false;
  const expected = computeEan13CheckDigit(s.slice(0, 12));
  return expected === Number(s[12]);
}

export function parseScaleEan13(rawCode, options = {}) {
  const code = String(rawCode || '').trim();
  const prefix = String(options.prefix || '20').trim();
  const pluLength = Number(options.pluLength || 5);
  const weightDivisor = Number(options.weightDivisor || 1000);

  if (!/^\d{13}$/.test(code)) {
    return { isScaleBarcode: false };
  }

  if (!code.startsWith(prefix)) {
    return { isScaleBarcode: false };
  }

  if (!isValidEan13(code)) {
    return { isScaleBarcode: false, invalidChecksum: true };
  }

  const pluStart = prefix.length;
  const pluEnd = pluStart + pluLength;
  if (pluEnd >= 12) {
    return { isScaleBarcode: false };
  }

  const pluCode = code.slice(pluStart, pluEnd);
  const rawWeightStr = code.slice(pluEnd, 12);
  const rawWeightInt = Number(rawWeightStr);
  if (!Number.isFinite(rawWeightInt) || rawWeightInt <= 0 || weightDivisor <= 0) {
    return { isScaleBarcode: false };
  }

  const weight = Number((rawWeightInt / weightDivisor).toFixed(4));
  return {
    isScaleBarcode: true,
    prefix,
    pluCode,
    pluTrimmed: pluCode.replace(/^0+/, '') || pluCode,
    rawWeightInt,
    weight,
    unitCode: weightDivisor === 1000 ? 'KG' : 'GRAM',
    rawBarcode: code,
  };
}
