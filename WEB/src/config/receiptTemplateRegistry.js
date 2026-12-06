import { getIndustryCapabilities } from './industryCapabilities.js';

/**
 * Registry tập trung cho các Mẫu In Hóa Đơn & Chứng Từ (ERP-SPEC-003 · DEF-UAT-004).
 * Mỗi mẫu khai báo rõ danh sách ngành được phép sử dụng — chống tuyệt đối rò rỉ
 * "Giấy Đảm Bảo Vàng" sang các ngành PC / Mobile / Fashion / F&B.
 */
export const RECEIPT_TEMPLATES = Object.freeze({
  K80_RETAIL: Object.freeze({
    code: 'K80_RETAIL',
    label: 'Khổ K80 (Bill nhiệt)',
    paperSize: 'K80',
    printWidthMm: '80mm',
    modalMaxWidth: 440,
    headerTitleFallback: 'HÓA ĐƠN BÁN HÀNG (POS)',
    showWeights: false,
    showFees: false,
    showWarrantyInfo: false,
    showSignatures: false,
    allowedIndustries: ['*'],
  }),
  K80_FRESH_WEIGHT: Object.freeze({
    code: 'K80_FRESH_WEIGHT',
    label: 'Khổ K80 (Cân ký & Sơ chế)',
    paperSize: 'K80',
    printWidthMm: '80mm',
    modalMaxWidth: 460,
    headerTitleFallback: 'PHIẾU TÍNH TIỀN THỰC PHẨM',
    showWeights: false,
    showFees: true,
    feeColumnLabel: 'Phí sơ chế',
    showWarrantyInfo: false,
    showSignatures: false,
    allowedIndustries: ['IND-FNB'],
  }),
  A5_TECH_WARRANTY: Object.freeze({
    code: 'A5_TECH_WARRANTY',
    label: 'Khổ A5 (Phiếu Giao Hàng & Bảo Hành)',
    paperSize: 'A5',
    printWidthMm: '148mm',
    modalMaxWidth: 740,
    headerTitleFallback: 'PHIẾU GIAO HÀNG & BẢO HÀNH THIẾT BỊ',
    showWeights: false,
    showFees: true,
    feeColumnLabel: 'Phí dịch vụ',
    showWarrantyInfo: true,
    showSignatures: true,
    buyerSignNote: '(Ký xác nhận đã nhận đủ hàng & nguyên tem)',
    sellerSignNote: '(Ký, đóng dấu & bảo hành)',
    allowedIndustries: ['IND-PC', 'IND-MOBILE', 'IND-APPLIANCE'],
  }),
  A5_RETAIL_EXCHANGE: Object.freeze({
    code: 'A5_RETAIL_EXCHANGE',
    label: 'Khổ A5 (Phiếu Mua Hàng & Đổi Trả)',
    paperSize: 'A5',
    printWidthMm: '148mm',
    modalMaxWidth: 740,
    headerTitleFallback: 'PHIẾU MUA HÀNG & CHÍNH SÁCH ĐỔI TRẢ',
    showWeights: false,
    showFees: false,
    showWarrantyInfo: false,
    showExchangePolicy: true,
    showSignatures: true,
    buyerSignNote: '(Ký, ghi rõ họ tên)',
    sellerSignNote: '(Ký, đóng dấu cửa hàng)',
    allowedIndustries: ['IND-FASHION', 'IND-FOOTWEAR', 'IND-BEAUTY', 'GENERIC'],
  }),
  A5_GOLD_GUARANTEE: Object.freeze({
    code: 'A5_GOLD_GUARANTEE',
    label: 'Khổ A5 (Giấy Đảm Bảo Vàng)',
    paperSize: 'A5',
    printWidthMm: '148mm',
    modalMaxWidth: 760,
    headerTitleFallback: 'GIẤY ĐẢM BẢO VÀNG BẠC & ĐÁ QUÝ',
    showWeights: true,
    showFees: true,
    feeColumnLabel: 'Tiền công / Đá',
    showWarrantyInfo: false,
    showSignatures: true,
    buyerSignNote: '(Ký, ghi rõ họ tên)',
    sellerSignNote: '(Ký, đóng dấu & bảo đảm)',
    allowedIndustries: ['IND-JEWELRY'],
  }),
});

export function getAllowedReceiptTemplates(industryCode) {
  const cap = getIndustryCapabilities(industryCode);
  return cap.allowedReceiptTemplates
    .map((code) => RECEIPT_TEMPLATES[code])
    .filter(Boolean);
}

export function resolveDefaultReceiptTemplate(industryCode, preferredCode) {
  const allowed = getAllowedReceiptTemplates(industryCode);
  if (preferredCode && allowed.some((t) => t.code === preferredCode)) {
    return preferredCode;
  }
  const cap = getIndustryCapabilities(industryCode);
  if (cap.defaultReceiptTemplate && allowed.some((t) => t.code === cap.defaultReceiptTemplate)) {
    return cap.defaultReceiptTemplate;
  }
  return allowed[0]?.code || 'K80_RETAIL';
}
