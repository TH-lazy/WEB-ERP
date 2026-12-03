// Chuẩn hóa Hồ sơ hàng hóa chi tiết theo ngành (Rich Product Profile v2)
// Tương thích ngược 100% với SpecificationsJson phẳng (flat key-value) hiện hữu trên Shop_CatalogDb.

export const FORBIDDEN_PUBLIC_SPEC_KEYS = new Set([
  'costprice',
  'avgcost',
  'unitcost',
  'warehouselocation',
  'locationcode',
  'locationid',
  'bincode',
  'vaultcode',
  'suppliercost',
]);

export const IMAGE_TAG_OPTIONS = [
  { value: 'PRIMARY', label: 'Ảnh đại diện chính' },
  { value: 'ANGLE', label: 'Góc chụp sản phẩm' },
  { value: 'CLOSEUP', label: 'Cận cảnh chi tiết' },
  { value: 'SPEC_INFOGRAPHIC', label: 'Ảnh thông số / Cấu tạo' },
  { value: 'IN_BOX', label: 'Hộp & Phụ kiện đi kèm' },
  { value: 'LIFESTYLE', label: 'Ảnh thực tế / Trên tay' },
];

export const RICH_BLOCK_TYPES = [
  { value: 'heading', label: 'Tiêu đề mục (Heading)' },
  { value: 'text', label: 'Đoạn mô tả chi tiết' },
  { value: 'image', label: 'Ảnh lớn toàn khổ + Chú thích' },
  { value: 'image_text', label: 'Ảnh xen kẽ nội dung (2 cột)' },
  { value: 'gallery_grid', label: 'Lưới nhiều ảnh cận cảnh (2–3 ảnh)' },
  { value: 'callout', label: 'Hộp cam kết / Hướng dẫn nổi bật' },
];

export const KNOWN_SPEC_LABELS = {
  cpu: 'Bộ vi xử lý (CPU)',
  mainboard: 'Bo mạch chủ (Mainboard)',
  ram: 'Bộ nhớ RAM',
  storage: 'Ổ cứng lưu trữ (SSD/HDD)',
  gpu: 'Card đồ họa (GPU / VGA)',
  psu: 'Nguồn máy tính (PSU)',
  cooling: 'Hệ thống tản nhiệt',
  case: 'Vỏ máy tính (Case)',
  ports: 'Cổng kết nối & Mở rộng',
  display: 'Màn hình',
  os: 'Hệ điều hành',
  chipset: 'Chipset / Vi xử lý',
  memory: 'RAM / Bộ nhớ trong',
  screen: 'Màn hình',
  battery: 'Pin & Công nghệ sạc',
  camera: 'Hệ thống Camera',
  connectivity: 'Kết nối / SIM / 5G',
  power: 'Công suất',
  capacity: 'Dung tích / Kích thước',
  inverter: 'Công nghệ Inverter',
  energy_label: 'Nhãn năng lượng',
  origin: 'Xuất xứ',
  dimensions: 'Kích thước lắp đặt',
  material: 'Chất liệu',
  fit: 'Phom dáng (Fit)',
  sizes: 'Dải kích cỡ (Size)',
  color: 'Màu sắc',
  care: 'Hướng dẫn bảo quản / Giặt ủi',
  upper_sole: 'Chất liệu thân & đế',
  size_range: 'Dải kích cỡ (EU)',
  usage: 'Mục đích sử dụng',
  heel_weight: 'Độ cao đế / Trọng lượng',
  purity: 'Chất liệu & Tuổi vàng',
  weight: 'Trọng lượng tham khảo',
  gemstone: 'Đá chủ (4C / Kích thước)',
  certificate: 'Giấy kiểm định',
  ring_size: 'Ni nhẫn / Kích thước',
  gold_color: 'Màu vàng chế tác',
  volume: 'Dung tích / Khối lượng',
  skin_type: 'Loại da phù hợp',
  actives: 'Hoạt chất chính',
  spf: 'Chỉ số chống nắng (SPF/PA)',
  pao: 'Hạn dùng sau mở nắp (PAO)',
  pack_spec: 'Quy cách đóng gói',
  net_weight: 'Trọng lượng tịnh',
  storage_cond: 'Điều kiện bảo quản',
  shelf_life: 'Hạn sử dụng',
  origin_std: 'Xuất xứ & Chứng nhận',
};

export function sanitizeSafeMediaUrl(rawUrl) {
  if (!rawUrl || typeof rawUrl !== 'string') return '';
  const trimmed = rawUrl.trim();
  if (!trimmed || trimmed.length > 500) return '';
  // Chặn ký tự điều khiển
  for (let i = 0; i < trimmed.length; i += 1) {
    const code = trimmed.charCodeAt(i);
    if (code < 32 || code === 127) return '';
  }
  if (trimmed.startsWith('/') && !trimmed.startsWith('//')) return trimmed;
  try {
    const parsed = new URL(trimmed);
    if (parsed.protocol === 'https:' || parsed.protocol === 'http:') {
      return trimmed;
    }
    return '';
  } catch {
    return '';
  }
}

export function createEmptyRichProfile() {
  return {
    version: 2,
    highlights: [],
    specGroups: [],
    repeatingTables: [],
    richBlocks: [],
    galleryImages: [],
    sizeGuide: {
      title: '',
      note: '',
      rows: [],
    },
    policies: {
      warrantySummary: '',
      exchangePolicy: '',
      shippingNote: '',
      careInstructions: '',
    },
    defaultWarehouseBin: {
      warehouseCode: '',
      locationCode: '',
      locationNote: '',
    },
    storefrontMeta: {
      showOnStorefront: true,
      badgeText: '',
      videoUrl: '',
      customSpecsTitle: '',
      customDescriptionTitle: '',
    },
  };
}

export function normalizeRichProfile(raw) {
  const base = createEmptyRichProfile();
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return base;

  const highlights = Array.isArray(raw.highlights)
    ? raw.highlights.map((x) => String(x || '').trim()).filter(Boolean)
    : [];

  const specGroups = Array.isArray(raw.specGroups)
    ? raw.specGroups
        .filter((g) => g && typeof g === 'object')
        .map((g) => ({
          groupName: String(g.groupName || '').trim(),
          items: Array.isArray(g.items)
            ? g.items
                .filter((it) => it && typeof it === 'object')
                .map((it) => ({
                  key: String(it.key || '').trim(),
                  label: String(it.label || '').trim(),
                  value: String(it.value || '').trim(),
                  unit: String(it.unit || '').trim(),
                  isPublic: it.isPublic !== false,
                }))
                .filter((it) => it.label || it.value)
            : [],
        }))
        .filter((g) => g.groupName || g.items.length > 0)
    : [];

  const repeatingTables = Array.isArray(raw.repeatingTables)
    ? raw.repeatingTables
        .filter((tb) => tb && typeof tb === 'object')
        .map((tb) => ({
          id: String(tb.id || `tbl_${Math.random().toString(36).slice(2, 7)}`),
          title: String(tb.title || '').trim(),
          subtitle: String(tb.subtitle || '').trim(),
          columns: Array.isArray(tb.columns)
            ? tb.columns.map((c) => String(c || '').trim()).filter(Boolean)
            : [],
          rows: Array.isArray(tb.rows)
            ? tb.rows
                .filter((r) => Array.isArray(r))
                .map((r) => r.map((cell) => String(cell ?? '').trim()))
                .filter((r) => r.some(Boolean))
            : [],
        }))
        .filter((tb) => tb.title || tb.rows.length > 0)
    : [];

  const richBlocks = Array.isArray(raw.richBlocks)
    ? raw.richBlocks
        .filter((b) => b && typeof b === 'object')
        .map((b, idx) => ({
          id: String(b.id || `blk_${idx + 1}`),
          type: String(b.type || 'text').trim(),
          title: String(b.title || '').trim(),
          body: String(b.body || '').trim(),
          imageUrl: sanitizeSafeMediaUrl(b.imageUrl || ''),
          imageCaption: String(b.imageCaption || '').trim(),
          imageAlt: String(b.imageAlt || '').trim(),
          layout: b.layout === 'image-right' ? 'image-right' : 'image-left',
          tone: ['info', 'success', 'warning'].includes(b.tone) ? b.tone : 'info',
          images: Array.isArray(b.images)
            ? b.images
                .map((im) =>
                  typeof im === 'string'
                    ? { url: sanitizeSafeMediaUrl(im), caption: '' }
                    : {
                        url: sanitizeSafeMediaUrl(im?.url || ''),
                        caption: String(im?.caption || '').trim(),
                      }
                )
                .filter((im) => Boolean(im.url))
            : [],
        }))
    : [];

  const galleryImages = Array.isArray(raw.galleryImages)
    ? raw.galleryImages
        .map((im, idx) =>
          typeof im === 'string'
            ? { url: sanitizeSafeMediaUrl(im), caption: '', tag: idx === 0 ? 'PRIMARY' : 'ANGLE', isPrimary: idx === 0 }
            : {
                url: sanitizeSafeMediaUrl(im?.url || im?.imageUrl || ''),
                caption: String(im?.caption || '').trim(),
                tag: String(im?.tag || (idx === 0 ? 'PRIMARY' : 'ANGLE')),
                isPrimary: Boolean(im?.isPrimary ?? idx === 0),
              }
        )
        .filter((im) => Boolean(im.url))
    : [];

  const sizeGuide = raw.sizeGuide && typeof raw.sizeGuide === 'object'
    ? {
        title: String(raw.sizeGuide.title || '').trim(),
        note: String(raw.sizeGuide.note || '').trim(),
        rows: Array.isArray(raw.sizeGuide.rows)
          ? raw.sizeGuide.rows
              .filter((r) => r && typeof r === 'object')
              .map((r) => ({
                size: String(r.size || '').trim(),
                metric: String(r.metric || '').trim(),
                fitNote: String(r.fitNote || '').trim(),
              }))
              .filter((r) => r.size || r.metric)
          : [],
      }
    : base.sizeGuide;

  const policies = raw.policies && typeof raw.policies === 'object'
    ? {
        warrantySummary: String(raw.policies.warrantySummary || '').trim(),
        exchangePolicy: String(raw.policies.exchangePolicy || '').trim(),
        shippingNote: String(raw.policies.shippingNote || '').trim(),
        careInstructions: String(raw.policies.careInstructions || '').trim(),
      }
    : base.policies;

  const defaultWarehouseBin = raw.defaultWarehouseBin && typeof raw.defaultWarehouseBin === 'object'
    ? {
        warehouseCode: String(raw.defaultWarehouseBin.warehouseCode || '').trim().toUpperCase(),
        locationCode: String(raw.defaultWarehouseBin.locationCode || '').trim().toUpperCase(),
        locationNote: String(raw.defaultWarehouseBin.locationNote || '').trim(),
      }
    : base.defaultWarehouseBin;

  const storefrontMeta = raw.storefrontMeta && typeof raw.storefrontMeta === 'object'
    ? {
        showOnStorefront: raw.storefrontMeta.showOnStorefront !== false,
        badgeText: String(raw.storefrontMeta.badgeText || '').trim(),
        videoUrl: sanitizeSafeMediaUrl(raw.storefrontMeta.videoUrl || ''),
        customSpecsTitle: String(raw.storefrontMeta.customSpecsTitle || '').trim(),
        customDescriptionTitle: String(raw.storefrontMeta.customDescriptionTitle || '').trim(),
      }
    : base.storefrontMeta;

  return {
    version: 2,
    highlights,
    specGroups,
    repeatingTables,
    richBlocks,
    galleryImages,
    sizeGuide,
    policies,
    defaultWarehouseBin,
    storefrontMeta,
  };
}

export function parseProductSpecificationsEnvelope(rawSpecsJson) {
  if (!rawSpecsJson) {
    return { flatSpecs: {}, richProfile: createEmptyRichProfile() };
  }

  let parsed = rawSpecsJson;
  if (typeof rawSpecsJson === 'string') {
    try {
      parsed = JSON.parse(rawSpecsJson);
    } catch {
      return { flatSpecs: {}, richProfile: createEmptyRichProfile() };
    }
  }

  if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) {
    return { flatSpecs: {}, richProfile: createEmptyRichProfile() };
  }

  const flatSpecs = {};
  Object.entries(parsed).forEach(([k, v]) => {
    if (k === '_richProfile') return;
    if (v !== null && v !== undefined && typeof v !== 'object') {
      const str = String(v).trim();
      if (str) flatSpecs[k] = str;
    }
  });

  const richProfile = normalizeRichProfile(parsed._richProfile);
  return { flatSpecs, richProfile };
}

export function hasRichProfileContent(richProfile) {
  if (!richProfile) return false;
  return (
    (richProfile.highlights?.length || 0) > 0 ||
    (richProfile.specGroups?.length || 0) > 0 ||
    (richProfile.repeatingTables?.length || 0) > 0 ||
    (richProfile.richBlocks?.length || 0) > 0 ||
    (richProfile.galleryImages?.length || 0) > 0 ||
    (richProfile.sizeGuide?.rows?.length || 0) > 0 ||
    Boolean(richProfile.sizeGuide?.title) ||
    Boolean(richProfile.policies?.warrantySummary) ||
    Boolean(richProfile.policies?.exchangePolicy) ||
    Boolean(richProfile.policies?.shippingNote) ||
    Boolean(richProfile.policies?.careInstructions) ||
    Boolean(richProfile.defaultWarehouseBin?.locationCode) ||
    richProfile.storefrontMeta?.showOnStorefront === false ||
    Boolean(richProfile.storefrontMeta?.badgeText) ||
    Boolean(richProfile.storefrontMeta?.videoUrl)
  );
}

export function serializeProductSpecificationsEnvelope(flatSpecs = {}, richProfile = null) {
  const payload = {};
  Object.entries(flatSpecs || {}).forEach(([k, v]) => {
    const key = String(k || '').trim();
    if (!key || key === '_richProfile') return;
    const val = String(v ?? '').trim();
    if (val) payload[key] = val;
  });

  const normalizedRich = normalizeRichProfile(richProfile);
  if (hasRichProfileContent(normalizedRich)) {
    payload._richProfile = normalizedRich;
  }

  return Object.keys(payload).length > 0 ? JSON.stringify(payload) : null;
}

export function isForbiddenPublicKey(key) {
  return FORBIDDEN_PUBLIC_SPEC_KEYS.has(String(key || '').trim().toLowerCase());
}

/**
 * Hợp nhất và lọc thông số công khai hiển thị lên Storefront PDP.
 * - Khắc phục lỗi đứt gãy giữa cat.Products.SpecificationsJson (Backoffice) và Storefront PDP.
 * - Tuyệt đối chặn rò rỉ trường nội bộ (vị trí kho, giá vốn).
 * - Tôn trọng danh sách publicSpecKeys / hiddenSpecKeys từ Trang Quản lý hiển thị Storefront.
 */
export function extractPublicDisplaySpecs({
  specificationsJson,
  rawAttributes = [],
  seedSpecs = {},
  schemaFields = [],
  hiddenSpecKeys = [],
  publicSpecKeys = [],
}) {
  const { flatSpecs, richProfile } = parseProductSpecificationsEnvelope(specificationsJson);
  const labelMap = { ...KNOWN_SPEC_LABELS };
  (schemaFields || []).forEach((f) => {
    if (f?.key && f?.label) labelMap[f.key] = f.label;
  });

  const hiddenSet = new Set((hiddenSpecKeys || []).map((k) => String(k || '').trim().toLowerCase()));
  const allowList = Array.isArray(publicSpecKeys) && publicSpecKeys.length > 0
    ? new Set(publicSpecKeys.map((k) => String(k || '').trim().toLowerCase()))
    : null;

  const isAllowed = (rawKey, displayLabel) => {
    const kLow = String(rawKey || '').trim().toLowerCase();
    const lLow = String(displayLabel || '').trim().toLowerCase();
    if (!kLow && !lLow) return false;
    if (isForbiddenPublicKey(kLow) || isForbiddenPublicKey(lLow)) return false;
    if (hiddenSet.has(kLow) || hiddenSet.has(lLow)) return false;
    if (allowList && !allowList.has(kLow) && !allowList.has(lLow)) return false;
    return true;
  };

  const merged = {};

  // 1. Ưu tiên cao nhất: flatSpecs từ SpecificationsJson do Backoffice nhập
  Object.entries(flatSpecs).forEach(([k, v]) => {
    const label = labelMap[k] || k;
    if (isAllowed(k, label)) {
      merged[label] = v;
    }
  });

  // 2. Bổ sung từ cat.ProductAttributeMappings (detail.attributes)
  (rawAttributes || []).forEach((a) => {
    const k = a?.attributeCode || a?.AttributeCode || a?.attributeName || a?.AttributeName || '';
    const label = a?.attributeName || a?.AttributeName || labelMap[k] || k;
    const val = a?.attributeValue || a?.AttributeValue || a?.valueText || a?.ValueText;
    if (label && val && !merged[label] && isAllowed(k, label)) {
      merged[label] = String(val);
    }
  });

  // 3. Bổ sung fallback từ seedSpecs nếu API chưa có dữ liệu chi tiết
  Object.entries(seedSpecs || {}).forEach(([k, v]) => {
    const label = labelMap[k] || k;
    if (v && !merged[label] && isAllowed(k, label)) {
      merged[label] = String(v);
    }
  });

  // Lọc specGroups trong richProfile để đảm bảo không lộ thông số private/nội bộ
  const publicSpecGroups = (richProfile.specGroups || [])
    .map((g) => ({
      ...g,
      items: (g.items || []).filter((it) => it.isPublic !== false && isAllowed(it.key || it.label, it.label)),
    }))
    .filter((g) => g.items.length > 0);

  return {
    specs: merged,
    richProfile: {
      ...richProfile,
      specGroups: publicSpecGroups,
      // Bảo mật: TUYỆT ĐỐI không truyền thông tin vị trí kệ/két nội bộ ra Storefront
      defaultWarehouseBin: undefined,
    },
  };
}

/**
 * Mẫu nội dung chi tiết phong phú theo từng ngành (thí điểm sâu: PC lắp sẵn Tin Học Ngôi Sao & Nhẫn Huy Thanh Jewelry).
 */
export function getRichProfileTemplate(industryCode = 'IND-PC', productName = '') {
  const safeName = productName || (industryCode === 'IND-JEWELRY' ? 'Nhẫn Cầu Hôn Kim Cương 14K' : 'PC Gaming Storm Pro');

  if (industryCode === 'IND-PC') {
    return normalizeRichProfile({
      highlights: [
        'Cấu hình cân bằng hiệu năng Gaming Full HD / 2K & đồ họa 2D/3D chuyên dụng',
        '100% linh kiện chính hãng mới nguyên hộp, quản lý bảo hành điện tử theo từng Serial',
        'Đã kiểm thử burn-in nhiệt độ & ổn định điện áp 4 giờ trước khi bàn giao',
        'Hỗ trợ nâng cấp RAM/SSD trực tiếp, vệ sinh tra keo tản nhiệt miễn phí định kỳ',
      ],
      specGroups: [
        {
          groupName: 'Hiệu năng & Nền tảng xử lý',
          items: [
            { key: 'cpu', label: 'Bộ vi xử lý (CPU)', value: 'Intel Core i3-12100F (4 nhân 8 luồng, Turbo 4.3GHz)', isPublic: true },
            { key: 'mainboard', label: 'Bo mạch chủ (Mainboard)', value: 'H610M DDR4 Micro-ATX (Hỗ trợ PCIe 4.0, M.2 NVMe)', isPublic: true },
            { key: 'gpu', label: 'Card đồ họa (VGA)', value: 'NVIDIA GeForce RTX 3050 6GB/8GB GDDR6 Ray Tracing', isPublic: true },
          ],
        },
        {
          groupName: 'Bộ nhớ, Lưu trữ & Nguồn',
          items: [
            { key: 'ram', label: 'Bộ nhớ RAM', value: '16GB (2×8GB) DDR4 3200MHz Dual-Channel', isPublic: true },
            { key: 'storage', label: 'Ổ cứng SSD', value: '512GB NVMe PCIe Gen3/Gen4 tốc độ đọc 3500MB/s', isPublic: true },
            { key: 'psu', label: 'Nguồn máy tính (PSU)', value: '550W 80 Plus Bronze chuẩn công suất thực', isPublic: true },
            { key: 'cooling', label: 'Tản nhiệt & Vỏ Case', value: 'Tản khí tháp 4 ống đồng + Case kính cường lực 3 Fan ARGB', isPublic: true },
          ],
        },
      ],
      repeatingTables: [
        {
          id: 'pc_bom_components',
          title: 'Bảng Cấu Hình Chi Tiết Từng Linh Kiện (Theo Serial Bảo Hành)',
          subtitle: 'Mỗi linh kiện có thể nâng cấp linh hoạt và được bảo hành chính hãng riêng biệt.',
          columns: ['Hạng mục', 'Tên linh kiện chi tiết', 'Tình trạng', 'Bảo hành'],
          rows: [
            ['CPU', 'Intel Core i3-12100F (Tray / Box chính hãng)', 'Mới 100%', '36 tháng'],
            ['Mainboard', 'ASUS / MSI PRO H610M-E DDR4', 'Mới 100%', '36 tháng'],
            ['RAM', '16GB DDR4 3200MHz Tản nhiệt thép', 'Mới 100%', '36 tháng'],
            ['SSD', '512GB NVMe M.2 2280 PCIe Gen3x4', 'Mới 100%', '36 tháng'],
            ['VGA', 'GeForce RTX 3050 Dual Fan GDDR6', 'Mới 100%', '36 tháng'],
            ['Nguồn (PSU)', '550W Công suất thực 80 Plus', 'Mới 100%', '36 tháng'],
            ['Vỏ Case & Tản', 'Case Gaming mặt kính + 3 Fan LED + Tản khí tháp', 'Mới 100%', '12 tháng'],
          ],
        },
      ],
      richBlocks: [
        {
          id: 'pc_b1',
          type: 'heading',
          title: `Đánh giá chi tiết ${safeName} — Tối ưu hiệu năng trên từng ngân sách`,
        },
        {
          id: 'pc_b2',
          type: 'image_text',
          layout: 'image-left',
          title: 'Sức mạnh xử lý đa nhiệm & Gaming mượt mà chuẩn Full HD',
          body: 'Sự kết hợp giữa CPU Intel thế hệ mới xung nhịp cao và card đồ họa rời RTX mang lại mức khung hình ổn định trên các tựa game Esports (Valorant, CS2, Liên Minh Huyền Thoại) lẫn AAA ở thiết lập High, đồng thời tăng tốc dựng video ngắn và thiết kế đồ họa 2D.',
          imageUrl: 'https://images.unsplash.com/photo-1587202372775-e229f172b9d7?w=900&auto=format&fit=crop&q=80',
          imageCaption: 'Thiết kế thùng máy thoáng khí tối ưu luồng gió trước - sau',
          imageAlt: 'Cận cảnh bộ PC Gaming lắp ráp gọn gàng',
        },
        {
          id: 'pc_b3',
          type: 'image',
          title: 'Đi dây chuyên nghiệp & Kiểm thử nhiệt độ thực tế trước khi xuất kho',
          body: 'Mọi bộ PC lắp sẵn đều được kỹ thuật viên đi dây giấu cáp gọn gàng phía sau khay mainboard, tối ưu luồng gió và đo nhiệt độ CPU/GPU bằng phần mềm stress-test chuyên dụng.',
          imageUrl: 'https://images.unsplash.com/photo-1591488320449-011701bb6704?w=1100&auto=format&fit=crop&q=80',
          imageCaption: 'Minh họa không gian lắp đặt linh kiện & hiệu năng tản nhiệt thực tế',
          imageAlt: 'Cấu trúc linh kiện bên trong thùng PC',
        },
        {
          id: 'pc_b4',
          type: 'gallery_grid',
          title: 'Góc nhìn cận cảnh linh kiện & Cổng kết nối',
          images: [
            { url: 'https://images.unsplash.com/photo-1593640408182-31c70c8268f5?w=700&auto=format&fit=crop&q=80', caption: 'Góc setup bàn làm việc & gaming' },
            { url: 'https://images.unsplash.com/photo-1555680202-c86f0e12f086?w=700&auto=format&fit=crop&q=80', caption: 'Hệ thống linh kiện chính hãng đồng bộ' },
          ],
        },
        {
          id: 'pc_b5',
          type: 'callout',
          tone: 'info',
          title: 'Cam kết lắp ráp & Hậu mãi tại ELITE PC Lab',
          body: 'Hỗ trợ cài đặt hệ điều hành dùng thử, cập nhật BIOS/Driver mới nhất, xuất hóa đơn GTGT đầy đủ cho doanh nghiệp và cho mượn linh kiện thay thế khi gửi bảo hành hãng.',
        },
      ],
      galleryImages: [
        { url: 'https://images.unsplash.com/photo-1587202372775-e229f172b9d7?w=900&auto=format&fit=crop&q=80', caption: 'Góc chính diện mặt kính cường lực', tag: 'PRIMARY', isPrimary: true },
        { url: 'https://images.unsplash.com/photo-1591488320449-011701bb6704?w=900&auto=format&fit=crop&q=80', caption: 'Chi tiết bố trí linh kiện & tản nhiệt bên trong', tag: 'CLOSEUP', isPrimary: false },
        { url: 'https://images.unsplash.com/photo-1593640408182-31c70c8268f5?w=900&auto=format&fit=crop&q=80', caption: 'Không gian trải nghiệm thực tế trên bàn', tag: 'LIFESTYLE', isPrimary: false },
      ],
      policies: {
        warrantySummary: 'Bảo hành chính hãng 12–36 tháng theo Serial từng linh kiện (1 đổi 1 lỗi NSX trong 30 ngày đầu).',
        exchangePolicy: 'Hỗ trợ nâng cấp linh kiện bù chênh lệch trong 15 ngày đầu sử dụng.',
        shippingNote: 'Giao nhanh nội thành 2–4 giờ (đóng chống sốc 2 lớp chuyên dụng cho PC lắp sẵn).',
        careInstructions: 'Đặt thùng máy nơi thoáng khí, cách tường tối thiểu 10cm; vệ sinh bụi lọc gió định kỳ 6 tháng/lần.',
      },
      storefrontMeta: {
        showOnStorefront: true,
        badgeText: 'PC Lắp Sẵn · Bảo Hành Từng Linh Kiện',
        customSpecsTitle: 'Thông số kỹ thuật & Cấu hình linh kiện',
        customDescriptionTitle: 'Đánh giá chi tiết & Hình ảnh thực tế',
      },
    });
  }

  if (industryCode === 'IND-JEWELRY') {
    return normalizeRichProfile({
      highlights: [
        'Chế tác chuẩn tuổi vàng 14K / 18K (kiểm định quang phổ minh bạch từng sản phẩm)',
        'Đính đá chủ tuyển chọn giác cắt 3EX kết hợp dải đá tấm tinh xảo tạo hiệu ứng bắt sáng tối đa',
        'Miễn phí chỉnh ni tay, khắc tên laser cá nhân hóa & siêu âm làm sáng trọn đời',
        'Chính sách thu đổi – nâng cấp viên chủ minh bạch theo bảng giá niêm yết',
      ],
      specGroups: [
        {
          groupName: 'Thông tin Chất liệu & Chế tác',
          items: [
            { key: 'purity', label: 'Chất liệu & Tuổi vàng', value: 'Vàng 14K (Au 585) / Tùy chọn 18K (Au 750)', isPublic: true },
            { key: 'gold_color', label: 'Màu vàng chế tác', value: 'Vàng Trắng / Vàng Hồng / Vàng Vàng', isPublic: true },
            { key: 'weight', label: 'Trọng lượng tham khảo', value: '0.68 – 0.85 chỉ (thay đổi nhẹ theo ni tay thực tế)', isPublic: true },
          ],
        },
        {
          groupName: 'Thông số Đá chủ & Kiểm định',
          items: [
            { key: 'gemstone', label: 'Đá chủ (Center Stone)', value: 'Kim cương tự nhiên / CZ cao cấp 4.5mm – 5.4mm', isPublic: true },
            { key: 'certificate', label: 'Giấy kiểm định', value: 'Chứng thư kiểm định quốc tế GIA / Giấy đảm bảo vàng cửa hàng', isPublic: true },
            { key: 'ring_size', label: 'Dải ni nhẫn hỗ trợ', value: 'Ni 8 – Ni 16 (hỗ trợ đặt chế tác riêng 7–10 ngày)', isPublic: true },
          ],
        },
      ],
      repeatingTables: [
        {
          id: 'jewelry_side_stones',
          title: 'Bảng Chi Tiết Đá Chủ & Danh Sách Đá Tấm (Side Stones)',
          subtitle: 'Minh bạch số lượng viên, đường kính và tổng trọng lượng đá trên từng chế tác.',
          columns: ['Nhóm đá', 'Loại đá', 'Kích thước (mm)', 'Số lượng (viên)', 'Trọng lượng ước tính'],
          rows: [
            ['Đá chủ trung tâm', 'Kim cương tự nhiên Round Brilliant (3EX)', '4.5 mm', '1 viên', '0.35 ct'],
            ['Đá tấm vòng Halo', 'Kim cương tấm tự nhiên (F-G · VVS)', '1.2 mm', '14 viên', '0.11 ct'],
            ['Đá tấm đai nhẫn', 'Kim cương tấm tự nhiên (F-G · VVS)', '1.4 mm', '12 viên', '0.14 ct'],
          ],
        },
      ],
      richBlocks: [
        {
          id: 'jew_b1',
          type: 'heading',
          title: `Câu chuyện chế tác ${safeName}`,
        },
        {
          id: 'jew_b2',
          type: 'image_text',
          layout: 'image-left',
          title: 'Thiết kế chấu nâng thanh mảnh — Tôn trọn ánh lửa viên chủ',
          body: 'Phần ổ chấu được nghệ nhân hoàn thiện thủ công với độ mở ánh sáng tối ưu, giúp tia sáng đi qua toàn bộ các mặt cắt của viên chủ kết hợp dải đá tấm dọc thân nhẫn tạo cảm giác thon gọn trên bàn tay.',
          imageUrl: 'https://images.unsplash.com/photo-1605100804763-247f67b3557e?w=900&auto=format&fit=crop&q=80',
          imageCaption: 'Góc cận cảnh ổ chấu nâng & độ hoàn thiện bề mặt vàng',
          imageAlt: 'Cận cảnh nhẫn cầu hôn kim cương',
        },
        {
          id: 'jew_b3',
          type: 'image_text',
          layout: 'image-right',
          title: 'Hộp quà cầu hôn cao cấp & Bộ hồ sơ chứng thực đầy đủ',
          body: 'Mỗi chiếc nhẫn khi bàn giao đều đi kèm hộp nhung sang trọng, túi quà, giấy đảm bảo hàm lượng vàng, hóa đơn GTGT và chứng thư kiểm định GIA (đối với sản phẩm đính kim cương viên chủ).',
          imageUrl: 'https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?w=900&auto=format&fit=crop&q=80',
          imageCaption: 'Trọn bộ hộp trưng bày và phụ kiện bàn giao chính hãng',
          imageAlt: 'Hộp trang sức cao cấp',
        },
        {
          id: 'jew_b4',
          type: 'callout',
          tone: 'success',
          title: 'Dịch vụ chăm sóc & Thu đổi trọn đời',
          body: 'Miễn phí làm sạch siêu âm, đánh bóng, xi mới và kiểm tra độ chắc của chấu đá định kỳ 6 tháng/lần tại toàn bộ hệ thống showroom.',
        },
      ],
      galleryImages: [
        { url: 'https://images.unsplash.com/photo-1605100804763-247f67b3557e?w=900&auto=format&fit=crop&q=80', caption: 'Góc chính diện tôn viên đá chủ', tag: 'PRIMARY', isPrimary: true },
        { url: 'https://images.unsplash.com/photo-1515562141207-7a88fb7ce338?w=900&auto=format&fit=crop&q=80', caption: 'Cận cảnh đường nét chế tác & hộp nhẫn', tag: 'IN_BOX', isPrimary: false },
        { url: 'https://images.unsplash.com/photo-1599643478518-a784e5dc4c8f?w=900&auto=format&fit=crop&q=80', caption: 'Góc đeo thực tế trên tay', tag: 'LIFESTYLE', isPrimary: false },
      ],
      sizeGuide: {
        title: 'Hướng dẫn đo Ni nhẫn chuẩn tại nhà (Chuẩn Việt Nam)',
        note: 'Quấn một sợi giấy bản nhỏ quanh đốt ngón tay đeo nhẫn, đánh dấu điểm giao nhau và đo chiều dài bằng thước mm để đối chiếu bảng bên dưới.',
        rows: [
          { size: 'Ni 8', metric: 'Đường kính 15.3 mm · Chu vi 48.0 mm', fitNote: 'Ngón tay rất nhỏ / mảnh' },
          { size: 'Ni 10', metric: 'Đường kính 16.0 mm · Chu vi 50.3 mm', fitNote: 'Phổ biến nữ tay nhỏ' },
          { size: 'Ni 12', metric: 'Đường kính 16.6 mm · Chu vi 52.2 mm', fitNote: 'Phổ biến nhất cho nữ' },
          { size: 'Ni 14', metric: 'Đường kính 17.3 mm · Chu vi 54.4 mm', fitNote: 'Tay nữ trung bình – lớn' },
          { size: 'Ni 16', metric: 'Đường kính 18.0 mm · Chu vi 56.5 mm', fitNote: 'Tay lớn / nhẫn cặp nam' },
        ],
      },
      policies: {
        warrantySummary: 'Bảo hành đánh bóng, siêu âm làm sạch và kiểm tra chấu đá miễn phí trọn đời.',
        exchangePolicy: 'Thu đổi minh bạch 70%–85% đối với trang sức vàng và lên tới 90% khi nâng cấp kim cương viên chủ GIA.',
        shippingNote: 'Giao hàng niêm phong bảo hiểm 100% giá trị đơn hàng hoặc nhận trực tiếp tại phòng VIP Showroom.',
        careInstructions: 'Tránh tiếp xúc trực tiếp hóa chất tẩy rửa mạnh; cất riêng trong hộp nhung khi không sử dụng.',
      },
      storefrontMeta: {
        showOnStorefront: true,
        badgeText: 'Chế Tác Tinh Xảo · Kiểm Định Minh Bạch',
        customSpecsTitle: 'Thông số chế tác, Tuổi vàng & Đá đính',
        customDescriptionTitle: 'Chi tiết thiết kế & Bộ ảnh cận cảnh',
      },
    });
  }

  // Mẫu chuẩn Shopee Mall đầy đủ cho các ngành còn lại
  return normalizeRichProfile({
    highlights: [
      'Hàng chính hãng 100%, đầy đủ tem nhãn phụ và hóa đơn GTGT điện tử',
      'Thông số kỹ thuật & nguồn gốc được kiểm duyệt trước khi hiển thị lên Storefront',
      'Hỗ trợ đổi trả minh bạch và kiểm tra hàng trước khi nhận',
    ],
    specGroups: [],
    repeatingTables: [
      {
        id: 'standard_in_box',
        title: 'Quy cách đóng gói & Phụ kiện đi kèm',
        subtitle: 'Danh sách chi tiết thành phần khách hàng nhận được khi mở hộp.',
        columns: ['Thành phần', 'Số lượng', 'Ghi chú'],
        rows: [
          ['Sản phẩm chính hãng nguyên seal', '01', 'Kiểm tra tem chống giả'],
          ['Hướng dẫn sử dụng & Phiếu bảo hành điện tử', '01', 'Kích hoạt theo mã đơn hàng'],
        ],
      },
    ],
    richBlocks: [
      {
        id: 'std_b1',
        type: 'heading',
        title: `Thông tin chi tiết ${safeName}`,
      },
      {
        id: 'std_b2',
        type: 'text',
        title: 'Điểm nổi bật về thiết kế & trải nghiệm sử dụng',
        body: 'Mô tả chi tiết tính năng cốt lõi, vật liệu hoàn thiện, hướng dẫn bảo quản và những lưu ý quan trọng giúp khách hàng chọn đúng phiên bản phù hợp nhu cầu.',
      },
      {
        id: 'std_b3',
        type: 'callout',
        tone: 'info',
        title: 'Cam kết chính hãng & Hỗ trợ sau bán',
        body: 'Hỗ trợ tư vấn kỹ thuật trực tuyến, xuất hóa đơn VAT điện tử chuẩn NĐ 123/TT 78 và giao hàng nhanh toàn quốc.',
      },
    ],
    galleryImages: [],
    policies: {
      warrantySummary: 'Bảo hành điện tử chính hãng theo đúng chính sách của nhà sản xuất và hệ thống cửa hàng.',
      exchangePolicy: 'Hỗ trợ đổi mới theo quy định nếu phát sinh lỗi từ nhà sản xuất hoặc sai quy cách giao nhận.',
      shippingNote: 'Giao nhanh nội thành và vận chuyển toàn quốc có mã theo dõi đơn hàng.',
      careInstructions: 'Bảo quản nơi khô ráo, tuân thủ hướng dẫn sử dụng in trên bao bì sản phẩm.',
    },
    storefrontMeta: {
      showOnStorefront: true,
      badgeText: 'Chính Hãng 100%',
      customSpecsTitle: 'Chi tiết sản phẩm',
      customDescriptionTitle: 'Mô tả sản phẩm',
    },
  });
}
