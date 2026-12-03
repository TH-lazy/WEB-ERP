// Quản lý Cấu hình Hiển thị Thông tin Sản phẩm trên Storefront theo Doanh nghiệp & Ngành hàng.
// Hỗ trợ đồng bộ hai chiều: ProductService API (/api/products/storefront-config) + bộ đệm localStorage.

import { isForbiddenPublicKey } from './productRichProfile.js';

export const STOREFRONT_LAYOUT_PRESETS = [
  {
    code: 'TECH_SHOWCASE',
    name: 'Tech Showcase (Phong cách Tin Học Ngôi Sao)',
    description: 'Nhấn mạnh bảng cấu hình linh kiện chi tiết, tóm tắt phần cứng ngay Buy Box và bài đánh giá dài xen ảnh lớn.',
    recommendedFor: ['IND-PC', 'IND-MOBILE', 'IND-APPLIANCE'],
  },
  {
    code: 'MARKETPLACE_FULL',
    name: 'Marketplace Full Detail (Phong cách Shopee Mall)',
    description: 'Hiển thị đầy đủ bảng chi tiết sản phẩm, điểm nổi bật, nhiều góc ảnh cận cảnh, mô tả giàu hình ảnh và hỏi đáp.',
    recommendedFor: ['IND-FASHION', 'IND-FOOTWEAR', 'IND-BEAUTY', 'IND-FNB'],
  },
  {
    code: 'LUXURY_ATELIER',
    name: 'Luxury Atelier (Phong cách Huy Thanh Jewelry)',
    description: 'Ưu tiên gallery sang trọng, chọn ni tay/tuổi vàng, bảng đá tấm chi tiết, hướng dẫn đo ni và cam kết thu đổi.',
    recommendedFor: ['IND-JEWELRY'],
  },
  {
    code: 'STANDARD',
    name: 'Tiêu chuẩn gọn nhẹ (Standard)',
    description: 'Bố cục tối giản gồm thư viện ảnh, thông số cốt lõi và mô tả cơ bản.',
    recommendedFor: [],
  },
];

export const STOREFRONT_SECTION_META = [
  { key: 'highlights', label: 'Điểm nổi bật (Highlights) cạnh nút mua', group: 'buybox' },
  { key: 'quickSpecs', label: 'Tóm tắt thông số nhanh trong Buy Box', group: 'buybox' },
  { key: 'branchAvailability', label: 'Tồn kho sẵn có tại chi nhánh / Showroom', group: 'buybox' },
  { key: 'repeatingTables', label: 'Bảng chi tiết lặp (Linh kiện PC / Danh sách đá tấm)', group: 'detail' },
  { key: 'specGroups', label: 'Bảng thông số kỹ thuật đầy đủ theo nhóm', group: 'detail' },
  { key: 'richDescription', label: 'Mô tả chi tiết có hình ảnh xen kẽ (Rich Story)', group: 'detail' },
  { key: 'sizeGuide', label: 'Hướng dẫn chọn Size / Đo ni tay', group: 'detail' },
  { key: 'warrantyPolicy', label: 'Chính sách bảo hành, đổi trả & bảo quản', group: 'detail' },
  { key: 'reviewsQa', label: 'Đánh giá & Hỏi đáp tư vấn khách hàng', group: 'detail' },
];

const STORAGE_PREFIX = 'erp_elite_storefront_display_cfg_v1';

export function getStorefrontConfigStorageKey(organizationId, industryCode) {
  return `${STORAGE_PREFIX}:${organizationId || 'DEFAULT'}:${industryCode || 'IND-PC'}`;
}

export function getDefaultStorefrontDisplayConfig(industryCode = 'IND-PC') {
  const isPc = industryCode === 'IND-PC';
  const isJewelry = industryCode === 'IND-JEWELRY';

  return {
    layoutPreset: isPc ? 'TECH_SHOWCASE' : isJewelry ? 'LUXURY_ATELIER' : 'MARKETPLACE_FULL',
    sections: {
      showBreadcrumb: true,
      showSkuAndMpn: true,
      showGalleryThumbnails: true,
      showGalleryCaptions: true,
      showGalleryLightbox: true,
      showHighlights: true,
      showQuickSpecs: true,
      showBranchAvailability: true,
      showRepeatingTables: true,
      showSpecGroups: true,
      showRichDescription: true,
      showSizeGuide: isJewelry || industryCode === 'IND-FASHION' || industryCode === 'IND-FOOTWEAR',
      showWarrantyPolicy: true,
      showReviewsQa: true,
      // Bảo mật: không bao giờ cho phép bật lộ vị trí kệ nội bộ trên Storefront
      exposeInternalWarehouseBin: false,
    },
    sectionOrder: [
      'repeatingTables',
      'specGroups',
      'richDescription',
      'sizeGuide',
      'warrantyPolicy',
      'reviewsQa',
    ],
    labels: {
      highlightsTitle: isJewelry
        ? 'Điểm nhấn Chế tác & Cam kết'
        : isPc
          ? 'Điểm nổi bật cấu hình'
          : 'Điểm nổi bật sản phẩm',
      specsSectionTitle: isJewelry
        ? 'Thông số Chế tác, Tuổi vàng & Kiểm định'
        : isPc
          ? 'Thông số kỹ thuật & Bảng cấu hình chi tiết'
          : 'Chi tiết sản phẩm',
      descriptionSectionTitle: isPc
        ? 'Đánh giá chi tiết & Hình ảnh thực tế'
        : isJewelry
          ? 'Câu chuyện thiết kế & Cận cảnh chế tác'
          : 'Mô tả chi tiết sản phẩm',
      policySectionTitle: isJewelry
        ? 'Chính sách Thu đổi, Bảo dưỡng & Giao nhận VIP'
        : 'Chính sách Bảo hành, Đổi trả & Vận chuyển',
      trustRibbonText: isJewelry
        ? 'Kiểm định minh bạch · Miễn phí chỉnh ni & làm sáng trọn đời'
        : isPc
          ? '100% linh kiện chính hãng · Bảo hành theo Serial từng linh kiện'
          : '100% chính hãng · Xuất hóa đơn GTGT đầy đủ',
    },
    maxCollapsedDescriptionHeight: 520,
    publicSpecKeys: [],
    hiddenSpecKeys: [],
  };
}

export function normalizeStorefrontDisplayConfig(raw, industryCode = 'IND-PC') {
  const defaults = getDefaultStorefrontDisplayConfig(industryCode);
  if (!raw || typeof raw !== 'object') return defaults;

  const validPresets = new Set(STOREFRONT_LAYOUT_PRESETS.map((p) => p.code));
  const layoutPreset = validPresets.has(String(raw.layoutPreset || '').toUpperCase())
    ? String(raw.layoutPreset).toUpperCase()
    : defaults.layoutPreset;

  const mergedSections = {
    ...defaults.sections,
    ...(raw.sections && typeof raw.sections === 'object' ? raw.sections : {}),
    // Cưỡng chế tắt ở mọi tầng để không bao giờ lộ bin kho ra Storefront công khai
    exposeInternalWarehouseBin: false,
  };

  const allowedOrderKeys = new Set(defaults.sectionOrder);
  const rawOrder = Array.isArray(raw.sectionOrder) ? raw.sectionOrder.filter((k) => allowedOrderKeys.has(k)) : [];
  const sectionOrder = [...new Set([...rawOrder, ...defaults.sectionOrder])];

  const publicSpecKeys = Array.isArray(raw.publicSpecKeys)
    ? raw.publicSpecKeys.map((k) => String(k || '').trim()).filter((k) => k && !isForbiddenPublicKey(k))
    : [];

  const hiddenSpecKeys = Array.isArray(raw.hiddenSpecKeys)
    ? raw.hiddenSpecKeys.map((k) => String(k || '').trim()).filter(Boolean)
    : [];

  const labels = {
    ...defaults.labels,
    ...(raw.labels && typeof raw.labels === 'object' ? raw.labels : {}),
  };

  return {
    layoutPreset,
    sections: mergedSections,
    sectionOrder,
    labels,
    maxCollapsedDescriptionHeight: Math.max(240, Math.min(2000, Number(raw.maxCollapsedDescriptionHeight) || defaults.maxCollapsedDescriptionHeight)),
    publicSpecKeys,
    hiddenSpecKeys,
  };
}

export function readLocalStorefrontConfig(organizationId, industryCode) {
  if (typeof localStorage === 'undefined') return null;
  try {
    const raw = localStorage.getItem(getStorefrontConfigStorageKey(organizationId, industryCode));
    if (!raw) return null;
    return normalizeStorefrontDisplayConfig(JSON.parse(raw), industryCode);
  } catch {
    return null;
  }
}

export function writeLocalStorefrontConfig(organizationId, industryCode, config) {
  const normalized = normalizeStorefrontDisplayConfig(config, industryCode);
  if (typeof localStorage !== 'undefined') {
    try {
      localStorage.setItem(getStorefrontConfigStorageKey(organizationId, industryCode), JSON.stringify(normalized));
    } catch {
      // ignore storage quota errors
    }
  }
  if (typeof window !== 'undefined' && typeof window.dispatchEvent === 'function') {
    window.dispatchEvent(
      new CustomEvent('erp:storefront-config-changed', {
        detail: { organizationId, industryCode, config: normalized },
      })
    );
  }
  return normalized;
}

export async function loadStorefrontDisplayConfig(organizationId, industryCode, apiFetcher) {
  const localCfg = readLocalStorefrontConfig(organizationId, industryCode);
  if (typeof apiFetcher === 'function') {
    try {
      const apiRes = await apiFetcher(organizationId, industryCode);
      const jsonText = apiRes?.configJson || apiRes?.ConfigJson;
      if (jsonText) {
        const parsed = typeof jsonText === 'string' ? JSON.parse(jsonText) : jsonText;
        const normalized = normalizeStorefrontDisplayConfig(parsed, industryCode);
        writeLocalStorefrontConfig(organizationId, industryCode, normalized);
        return { config: normalized, source: 'api', updatedBy: apiRes.updatedBy || apiRes.UpdatedBy || null };
      }
    } catch {
      // Fallback sang cấu hình cục bộ hoặc mặc định theo ngành
    }
  }
  if (localCfg) return { config: localCfg, source: 'local', updatedBy: null };
  return { config: getDefaultStorefrontDisplayConfig(industryCode), source: 'default', updatedBy: null };
}
