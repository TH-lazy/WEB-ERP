// Cấu hình nghiệp vụ Master Data & quy tắc kiểm tra dữ liệu động theo 8 ngành nghề ERP ELITE
// Đảm bảo đăng nhập ngành nào chỉ hiển thị đúng thuật ngữ, mẫu gợi ý, thuộc tính kỹ thuật và nhóm đối tượng của ngành đó.

const CODE_REGEX = /^[A-Z0-9][A-Z0-9_-]{1,49}$/;
const TAX_CODE_REGEX = /^\d{10}(-\d{3})?$/;
const EMAIL_REGEX = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function validateMasterCode(raw, label = 'Mã') {
  const val = String(raw || '').trim().toUpperCase();
  if (!val) return `${label} không được để trống.`;
  if (!CODE_REGEX.test(val)) {
    return `${label} không hợp lệ: chỉ dùng chữ không dấu A-Z, số 0-9, '-' hoặc '_', không khoảng trắng (2–50 ký tự).`;
  }
  return null;
}

export function validateVietnameseTaxCode(raw) {
  const val = String(raw || '').trim();
  if (!val) return null;
  if (!TAX_CODE_REGEX.test(val)) {
    return 'Mã số thuế (MST) không đúng định dạng Việt Nam (10 chữ số hoặc 10-3 chữ số, VD: 0301445566).';
  }
  return null;
}

export function validateOptionalEmail(raw, label = 'Email') {
  const val = String(raw || '').trim();
  if (!val) return null;
  if (!EMAIL_REGEX.test(val)) {
    return `${label} không đúng định dạng.`;
  }
  return null;
}

export function parseJsonSafe(raw, fallback) {
  if (!raw) return fallback;
  if (typeof raw !== 'string') return raw;
  try {
    return JSON.parse(raw);
  } catch {
    return fallback;
  }
}

export const PAYMENT_METHOD_OPTIONS = [
  { value: 'BANK_TRANSFER', label: 'Chuyển khoản ngân hàng' },
  { value: 'CREDIT_TERM', label: 'Công nợ định kỳ (theo ngày)' },
  { value: 'COD', label: 'Thanh toán khi giao hàng (COD)' },
  { value: 'LC', label: 'Thư tín dụng (L/C · Nhập khẩu)' },
];

export const COOPERATION_STATUS_OPTIONS = [
  { value: 'ACTIVE', label: 'Đang hợp tác', badge: 'badge-success' },
  { value: 'SUSPENDED', label: 'Tạm ngưng', badge: 'badge-warning' },
  { value: 'TERMINATED', label: 'Ngừng hợp tác', badge: 'badge-danger' },
];

export const LOYALTY_TIER_OPTIONS = [
  { value: 'BRONZE', label: 'Hạng Đồng (Bronze)', badge: 'badge-neutral' },
  { value: 'SILVER', label: 'Hạng Bạc (Silver)', badge: 'badge-info' },
  { value: 'GOLD', label: 'Hạng Vàng (Gold)', badge: 'badge-warning' },
  { value: 'DIAMOND', label: 'Hạng Kim Cương (Diamond)', badge: 'badge-success' },
  { value: 'VIP', label: 'Khách VIP Đặc quyền', badge: 'badge-primary' },
];

export const TRACKING_TYPE_LABELS = {
  STANDARD: 'Số lượng thường (SKU)',
  SERIAL_IMEI: 'Quản lý theo Serial / IMEI',
  LOT_EXPIRY: 'Quản lý theo Lô & Hạn dùng (FEFO)',
  WEIGHT_FORMULA: 'Theo Trọng lượng / Công thức biến động',
  COMBO_BUNDLE: 'Combo / Bộ sản phẩm / Build trọn bộ',
};

export const WARRANTY_TYPE_LABELS = {
  MANUFACTURER: 'Chính hãng tại hãng',
  STORE: 'Bảo hành tại cửa hàng',
  EXCHANGE_1_1: 'Đổi mới 1-1',
  LIFETIME_CARE: 'Bảo dưỡng / Làm sạch trọn đời',
  NO_WARRANTY: 'Không áp dụng bảo hành (Tiêu hao)',
};

const BASE_WAREHOUSE_TYPES = [
  { value: 'SALES', label: 'Kho bán hàng / Showroom' },
  { value: 'WARRANTY_RMA', label: 'Kho bảo hành / RMA' },
  { value: 'DAMAGED_CLEARANCE', label: 'Kho hàng lỗi / Thanh lý' },
  { value: 'TRANSIT', label: 'Kho trung chuyển' },
];

export const INDUSTRY_MASTER_CONFIG = {
  'IND-PC': {
    industryName: 'PC, Laptop & Gaming Gear',
    supplier: {
      codePlaceholder: 'VD: NCC-PC-VIENSON',
      namePlaceholder: 'VD: Công ty TNHH Phân phối Công nghệ Viễn Sơn',
      catCodePlaceholder: 'VD: SUP-PC-COMP',
      catNamePlaceholder: 'VD: Phân phối Linh kiện PC & Laptop chính hãng',
      inspectionPlaceholder: 'VD: Kiểm tra nguyên seal hãng, đối chiếu Serial/MPN, đổi mới DOA trong 7 ngày.',
      warrantyPlaceholder: 'VD: Bảo hành theo Serial tại hãng (ASUS/MSI/Intel), hỗ trợ trả bảo hành trong 5 ngày làm việc.',
      defaultLeadTimeDays: 2,
    },
    product: {
      codePlaceholder: 'VD: PC-LAP-ASUS-01',
      namePlaceholder: 'VD: Laptop ASUS ROG Strix G16 i7-14650HX RTX 4060',
      mpnLabel: 'Part Number của hãng (MPN)',
      mpnPlaceholder: 'VD: G614JVR-N4115W / MZ-V9P2T0BW',
      defaultTrackingType: 'SERIAL_IMEI',
      trackingOptions: ['SERIAL_IMEI', 'STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 24,
      defaultWarrantyType: 'MANUFACTURER',
      warrantyOptions: ['MANUFACTURER', 'STORE', 'EXCHANGE_1_1'],
      defaultVatRate: 10,
      defaultAttributes: [
        { key: 'cpu', label: 'CPU', placeholder: 'VD: Intel Core i7-14700HX / AMD Ryzen 7 8845HS' },
        { key: 'ram', label: 'RAM', placeholder: 'VD: 16GB DDR5 5600MHz' },
        { key: 'storage', label: 'Ổ cứng', placeholder: 'VD: 1TB SSD NVMe PCIe Gen4' },
        { key: 'gpu', label: 'GPU / Card đồ họa', placeholder: 'VD: NVIDIA RTX 4060 8GB' },
        { key: 'display', label: 'Màn hình', placeholder: 'VD: 16 inch QHD+ 165Hz IPS' },
        { key: 'os', label: 'Hệ điều hành', placeholder: 'VD: Windows 11 Home' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-PC-SSD',
      namePlaceholder: 'VD: Ổ cứng SSD NVMe Gen4',
      defaultVatRate: 10,
      presets: [
        {
          name: 'Laptop / PC Nguyên bộ',
          fields: [
            { key: 'cpu', label: 'CPU', placeholder: 'VD: Intel Core Ultra 7 / Ryzen 7' },
            { key: 'ram', label: 'RAM', placeholder: 'VD: 16GB DDR5' },
            { key: 'storage', label: 'Ổ cứng', placeholder: 'VD: 1TB NVMe Gen4' },
            { key: 'gpu', label: 'GPU', placeholder: 'VD: RTX 4060 8GB' },
            { key: 'display', label: 'Màn hình', placeholder: 'VD: 15.6 inch 165Hz' },
            { key: 'os', label: 'Hệ điều hành', placeholder: 'VD: Windows 11 Home' },
          ],
        },
        {
          name: 'Linh kiện (Main / CPU / RAM / SSD / VGA)',
          fields: [
            { key: 'interface', label: 'Chuẩn kết nối / Giao tiếp', placeholder: 'VD: PCIe Gen4 x4 / DDR5 / SATA3' },
            { key: 'compatibility', label: 'Tương thích Socket / Kích thước', placeholder: 'VD: Socket AM5 / M.2 2280 / ATX' },
            { key: 'performance', label: 'Thông số hiệu năng', placeholder: 'VD: Đọc 7300MB/s / 6000MHz CL30' },
            { key: 'power_cooling', label: 'Công suất / Tản nhiệt', placeholder: 'VD: TDP 65W / Heatsink nhôm' },
          ],
        },
        {
          name: 'Gear (Phím / Chuột / Màn hình)',
          fields: [
            { key: 'connection', label: 'Chuẩn kết nối', placeholder: 'VD: USB-C / Wireless 2.4GHz / Bluetooth' },
            { key: 'switch_dpi', label: 'Switch / DPI', placeholder: 'VD: Linear Switch / 26.000 DPI' },
            { key: 'size_hz', label: 'Layout / Tần số quét', placeholder: 'VD: 75% / 27 inch 180Hz' },
            { key: 'battery_led', label: 'LED / Pin', placeholder: 'VD: RGB / Pin 80 giờ' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-PC-RMA01',
      namePlaceholder: 'VD: Kho Bảo hành & Trả RMA Linh kiện PC',
      types: BASE_WAREHOUSE_TYPES,
      negativeStockNote: 'Tắt để tránh xuất âm Serial linh kiện / Laptop.',
    },
    customer: {
      namePlaceholder: 'VD: Trần Minh Quân',
      companyPlaceholder: 'VD: Công ty TNHH Thiết kế Kiến trúc ABC',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách lẻ (Cá nhân)' },
        { value: 'BUSINESS', label: 'Khách doanh nghiệp (B2B / Xuất VAT)' },
        { value: 'DEALER_BUILDER', label: 'Đại lý / Thợ build PC' },
      ],
      preferenceLabel: 'Ghi chú cấu hình / nhu cầu build',
      preferencePlaceholder: 'VD: Ưu tiên vỏ trắng, chuyên dựng phim Premiere 4K, cần xuất hóa đơn công ty...',
    },
  },

  'IND-MOBILE': {
    industryName: 'Điện thoại, Tablet & Phụ kiện',
    supplier: {
      codePlaceholder: 'VD: NCC-MOB-DGW',
      namePlaceholder: 'VD: Công ty CP Thế Giới Số (Digiworld)',
      catCodePlaceholder: 'VD: SUP-MOB-AUTH',
      catNamePlaceholder: 'VD: Nhà phân phối Apple / Samsung Ủy quyền',
      inspectionPlaceholder: 'VD: Đối chiếu 100% mã IMEI theo danh sách PO, kiểm tra tem ICT & nguyên seal.',
      warrantyPlaceholder: 'VD: Bảo hành điện tử theo IMEI 12 tháng tại TTBH chính hãng toàn quốc.',
      defaultLeadTimeDays: 2,
    },
    product: {
      codePlaceholder: 'VD: MOB-IP16PM-256',
      namePlaceholder: 'VD: iPhone 16 Pro Max 256GB Titan Sa Mạc VN/A',
      mpnLabel: 'Mã máy / Model Part (MPN)',
      mpnPlaceholder: 'VD: MYX23VN/A / SM-S928B',
      defaultTrackingType: 'SERIAL_IMEI',
      trackingOptions: ['SERIAL_IMEI', 'STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 12,
      defaultWarrantyType: 'MANUFACTURER',
      warrantyOptions: ['MANUFACTURER', 'STORE', 'EXCHANGE_1_1'],
      defaultVatRate: 10,
      defaultAttributes: [
        { key: 'chipset', label: 'Chipset', placeholder: 'VD: Apple A18 Pro / Snapdragon 8 Gen 3' },
        { key: 'memory', label: 'RAM / Bộ nhớ trong', placeholder: 'VD: 8GB / 256GB' },
        { key: 'screen', label: 'Màn hình', placeholder: 'VD: 6.9 inch OLED 120Hz' },
        { key: 'battery', label: 'Pin & Sạc', placeholder: 'VD: 4685 mAh / Sạc nhanh 30W' },
        { key: 'camera', label: 'Camera', placeholder: 'VD: 48MP + 48MP + 12MP' },
        { key: 'connectivity', label: 'SIM / 5G', placeholder: 'VD: 1 Nano SIM + eSIM · 5G' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-MOB-PHONE',
      namePlaceholder: 'VD: Điện thoại Flagship 5G',
      defaultVatRate: 10,
      presets: [
        {
          name: 'Điện thoại / Máy tính bảng',
          fields: [
            { key: 'chipset', label: 'Chipset', placeholder: 'VD: Apple A18 Pro' },
            { key: 'memory', label: 'RAM / Bộ nhớ', placeholder: 'VD: 8GB / 256GB' },
            { key: 'screen', label: 'Màn hình', placeholder: 'VD: 6.7 inch OLED 120Hz' },
            { key: 'battery', label: 'Pin & Sạc', placeholder: 'VD: 5000mAh / 45W' },
            { key: 'camera', label: 'Camera', placeholder: 'VD: 50MP OIS' },
          ],
        },
        {
          name: 'Phụ kiện (Sạc / Cáp / Tai nghe)',
          fields: [
            { key: 'port', label: 'Cổng kết nối', placeholder: 'VD: USB-C PD 3.1 / MagSafe' },
            { key: 'output', label: 'Công suất sạc / Bluetooth', placeholder: 'VD: 65W GaN / Bluetooth 5.4' },
            { key: 'cert', label: 'Chứng nhận tương thích', placeholder: 'VD: Apple MFi / Qi2' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-MOB-RMA',
      namePlaceholder: 'VD: Kho Bảo hành & Đổi trả IMEI',
      types: BASE_WAREHOUSE_TYPES,
      negativeStockNote: 'Tắt để chặn tuyệt đối xuất âm máy quản lý theo IMEI.',
    },
    customer: {
      namePlaceholder: 'VD: Nguyễn Hoàng Minh',
      companyPlaceholder: 'VD: Công ty CP Truyền thông Á Châu',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách lẻ (Cá nhân)' },
        { value: 'BUSINESS', label: 'Khách doanh nghiệp (B2B)' },
        { value: 'DEALER_BUILDER', label: 'Đại lý / Cửa hàng đối tác' },
      ],
      preferenceLabel: 'Ghi chú dòng máy / nhu cầu thu cũ đổi mới',
      preferencePlaceholder: 'VD: Đang dùng iPhone 14 Pro, thích bản 256GB màu Titan, mua trả góp 0%...',
    },
  },

  'IND-APPLIANCE': {
    industryName: 'Điện máy & Gia dụng thông minh',
    supplier: {
      codePlaceholder: 'VD: NCC-APP-DAIKIN',
      namePlaceholder: 'VD: Công ty CP Daikin Air Conditioning Việt Nam',
      catCodePlaceholder: 'VD: SUP-APP-HVAC',
      catNamePlaceholder: 'VD: Hãng Điện lạnh & Gia dụng lớn',
      inspectionPlaceholder: 'VD: Kiểm tra thùng nguyên vẹn, tem năng lượng, phiếu bảo hành điện tử chính hãng.',
      warrantyPlaceholder: 'VD: Bảo hành tận nhà 24 tháng toàn máy, 10 năm máy nén Inverter.',
      defaultLeadTimeDays: 4,
    },
    product: {
      codePlaceholder: 'VD: APP-AC-DK15',
      namePlaceholder: 'VD: Máy lạnh Daikin Inverter 1.5 HP FTKB35YVMV',
      mpnLabel: 'Model máy (Part Number)',
      mpnPlaceholder: 'VD: FTKB35YVMV / QA65Q70D',
      defaultTrackingType: 'SERIAL_IMEI',
      trackingOptions: ['SERIAL_IMEI', 'STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 24,
      defaultWarrantyType: 'MANUFACTURER',
      warrantyOptions: ['MANUFACTURER', 'STORE', 'EXCHANGE_1_1'],
      defaultVatRate: 10,
      defaultAttributes: [
        { key: 'power', label: 'Công suất (W / HP)', placeholder: 'VD: 1.5 HP / 1200W' },
        { key: 'capacity', label: 'Dung tích / Kích thước', placeholder: 'VD: 450 Lít / 65 inch' },
        { key: 'inverter', label: 'Công nghệ Inverter', placeholder: 'VD: Dual Inverter tiết kiệm 45%' },
        { key: 'energy_label', label: 'Nhãn năng lượng', placeholder: 'VD: 5 Sao (Hiệu suất 5.3)' },
        { key: 'origin', label: 'Xuất xứ', placeholder: 'VD: Thái Lan / Việt Nam' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-APP-AC',
      namePlaceholder: 'VD: Máy lạnh & Điều hòa Inverter',
      defaultVatRate: 10,
      presets: [
        {
          name: 'Điện lạnh lớn (Tủ lạnh / Máy giặt / Điều hòa)',
          fields: [
            { key: 'power', label: 'Công suất', placeholder: 'VD: 1.5 HP / 10 kg' },
            { key: 'inverter', label: 'Công nghệ Inverter', placeholder: 'VD: Inverter tiết kiệm điện' },
            { key: 'energy_label', label: 'Nhãn năng lượng', placeholder: 'VD: 5 Sao' },
            { key: 'dimensions', label: 'Kích thước lắp đặt', placeholder: 'VD: 850 x 600 x 560 mm' },
            { key: 'origin', label: 'Xuất xứ', placeholder: 'VD: Thái Lan / Nhật Bản' },
          ],
        },
        {
          name: 'Tivi & Âm thanh',
          fields: [
            { key: 'screen_size', label: 'Kích thước màn hình', placeholder: 'VD: 65 inch 4K QLED' },
            { key: 'panel', label: 'Tấm nền / Tần số quét', placeholder: 'VD: Mini-LED 120Hz' },
            { key: 'audio', label: 'Công suất loa / Dolby', placeholder: 'VD: 40W Dolby Atmos' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-APP-HUB',
      namePlaceholder: 'VD: Kho Trung tâm Giao lắp Điện máy',
      types: BASE_WAREHOUSE_TYPES,
      negativeStockNote: 'Tắt để tránh xuất âm hàng cồng kềnh có Serial bảo hành.',
    },
    customer: {
      namePlaceholder: 'VD: Lê Quang Dũng',
      companyPlaceholder: 'VD: Công ty TNHH Xây dựng & M&E Phương Nam',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách hộ gia đình' },
        { value: 'BUSINESS', label: 'Khách doanh nghiệp (B2B / Xuất VAT)' },
        { value: 'DEALER_BUILDER', label: 'Nhà thầu / Kỹ sư dự án M&E' },
      ],
      preferenceLabel: 'Ghi chú lắp đặt / công trình',
      preferencePlaceholder: 'VD: Chung cư có thang máy hàng, lắp đặt cuối tuần, cần ống đồng 5m...',
    },
  },

  'IND-FASHION': {
    industryName: 'Thời trang & May mặc',
    supplier: {
      codePlaceholder: 'VD: NCC-FASH-COOL',
      namePlaceholder: 'VD: Xưởng May Thời Trang Việt Tiến / Coolmate',
      catCodePlaceholder: 'VD: SUP-FASH-GARMENT',
      catNamePlaceholder: 'VD: Xưởng gia công & Thương hiệu Thời trang',
      inspectionPlaceholder: 'VD: Kiểm tra chất vải, đường may, đúng bảng size/màu theo PO, đổi lô lỗi trong 7 ngày.',
      warrantyPlaceholder: 'VD: Hỗ trợ đổi trả hàng lỗi chỉ/phai màu trong 30 ngày kể từ ngày nhập kho.',
      defaultLeadTimeDays: 5,
    },
    product: {
      codePlaceholder: 'VD: FASH-POLO-01',
      namePlaceholder: 'VD: Áo Polo Cotton Pique Regular Fit',
      mpnLabel: 'Mã mẫu thiết kế (Style Code)',
      mpnPlaceholder: 'VD: FW26-PL018-NVY',
      defaultTrackingType: 'STANDARD',
      trackingOptions: ['STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 1,
      defaultWarrantyType: 'EXCHANGE_1_1',
      warrantyOptions: ['EXCHANGE_1_1', 'STORE', 'NO_WARRANTY'],
      defaultVatRate: 8,
      defaultAttributes: [
        { key: 'material', label: 'Chất liệu vải', placeholder: 'VD: 95% Cotton Compact, 5% Spandex' },
        { key: 'fit', label: 'Form dáng', placeholder: 'VD: Regular Fit / Slim / Oversize' },
        { key: 'sizes', label: 'Dải Size', placeholder: 'VD: S / M / L / XL / XXL' },
        { key: 'color', label: 'Màu sắc', placeholder: 'VD: Đen / Trắng / Xanh Navy' },
        { key: 'care', label: 'Hướng dẫn giặt ủi', placeholder: 'VD: Giặt máy chế độ nhẹ, không sấy nóng' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-FASH-POLO',
      namePlaceholder: 'VD: Áo Polo & Thun Nam Cao Cấp',
      defaultVatRate: 8,
      presets: [
        {
          name: 'Quần áo may mặc (Áo / Quần / Váy)',
          fields: [
            { key: 'material', label: 'Chất liệu vải', placeholder: 'VD: 100% Cotton / Linen' },
            { key: 'fit', label: 'Form dáng', placeholder: 'VD: Regular Fit / Relaxed' },
            { key: 'sizes', label: 'Bảng Size', placeholder: 'VD: S - M - L - XL' },
            { key: 'season', label: 'Mùa / Bộ sưu tập', placeholder: 'VD: Xuân Hè 2026' },
            { key: 'care', label: 'Bảo quản & Giặt ủi', placeholder: 'VD: Giặt lạnh 30°C' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-FASH-SHOW01',
      namePlaceholder: 'VD: Kho Showroom Thời trang Quận 1',
      types: BASE_WAREHOUSE_TYPES,
      negativeStockNote: 'Tắt để kiểm soát chính xác tồn theo từng Size & Màu.',
    },
    customer: {
      namePlaceholder: 'VD: Phạm Ngọc Anh',
      companyPlaceholder: 'VD: Công ty TNHH Đồng phục Doanh nghiệp Sài Gòn',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách lẻ (Cá nhân)' },
        { value: 'BUSINESS', label: 'Khách doanh nghiệp (Đặt đồng phục / B2B)' },
        { value: 'DEALER_BUILDER', label: 'Khách sỉ / Cộng tác viên (CTV)' },
      ],
      preferenceLabel: 'Ghi chú Size / gu thời trang',
      preferencePlaceholder: 'VD: Mặc size M (1m72 - 66kg), chuộng tông màu trung tính, hay mua áo sơ mi công sở...',
    },
  },

  'IND-FOOTWEAR': {
    industryName: 'Giày dép & Phụ kiện thể thao',
    supplier: {
      codePlaceholder: 'VD: NCC-FOO-BITIS',
      namePlaceholder: 'VD: Công ty TNHH Sản Xuất Hàng Tiêu Dùng Bình Tiên (Biti\'s)',
      catCodePlaceholder: 'VD: SUP-FOO-SPORT',
      catNamePlaceholder: 'VD: Hãng Giày Thể thao & Da Chính hãng',
      inspectionPlaceholder: 'VD: Kiểm tra đủ đôi trái/phải, đúng size EU, không bong keo, hộp nguyên vẹn.',
      warrantyPlaceholder: 'VD: Bảo hành keo chỉ 6 tháng, đổi size trong 14 ngày chưa qua sử dụng.',
      defaultLeadTimeDays: 4,
    },
    product: {
      codePlaceholder: 'VD: FOO-RUN-HTX01',
      namePlaceholder: 'VD: Giày Chạy Bộ Hunter X LiteFlex 2026',
      mpnLabel: 'Mã khuôn / Style Code',
      mpnPlaceholder: 'VD: DSMH09800DEN',
      defaultTrackingType: 'STANDARD',
      trackingOptions: ['STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 6,
      defaultWarrantyType: 'STORE',
      warrantyOptions: ['STORE', 'EXCHANGE_1_1', 'MANUFACTURER'],
      defaultVatRate: 8,
      defaultAttributes: [
        { key: 'upper_sole', label: 'Chất liệu thân & đế', placeholder: 'VD: Vải Mesh / Đế EVA siêu nhẹ' },
        { key: 'size_range', label: 'Dải Size (EU)', placeholder: 'VD: EU 38 – 44' },
        { key: 'usage', label: 'Mục đích sử dụng', placeholder: 'VD: Chạy bộ / Lifestyle / Công sở' },
        { key: 'heel_weight', label: 'Độ cao đế / Trọng lượng', placeholder: 'VD: 3.5 cm / 240g' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-FOO-RUN',
      namePlaceholder: 'VD: Giày Chạy Bộ & Sneaker',
      defaultVatRate: 8,
      presets: [
        {
          name: 'Giày Thể thao / Sneaker / Giày da',
          fields: [
            { key: 'upper_sole', label: 'Chất liệu thân & đế', placeholder: 'VD: Da bò thật / Đế cao su chống trượt' },
            { key: 'size_range', label: 'Bảng Size (EU)', placeholder: 'VD: EU 36 – 44' },
            { key: 'usage', label: 'Mục đích sử dụng', placeholder: 'VD: Chạy bộ / Công sở' },
            { key: 'heel_weight', label: 'Độ cao đế / Trọng lượng', placeholder: 'VD: 3cm / 260g' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-FOO-02',
      namePlaceholder: 'VD: Kho Giày dép & Bảo hành keo đế',
      types: BASE_WAREHOUSE_TYPES,
      negativeStockNote: 'Tắt để kiểm soát tồn kho chính xác từng Size EU.',
    },
    customer: {
      namePlaceholder: 'VD: Đặng Hữu Phúc',
      companyPlaceholder: 'VD: CLB Chạy bộ TP.HCM Runner',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách lẻ (Cá nhân)' },
        { value: 'BUSINESS', label: 'Doanh nghiệp / CLB Thể thao (B2B)' },
        { value: 'DEALER_BUILDER', label: 'Shop sỉ / Đại lý phân phối' },
      ],
      preferenceLabel: 'Ghi chú Size chân & nhu cầu vận động',
      preferencePlaceholder: 'VD: Size EU 42 chân bè, chạy 10km/tuần, thích đệm êm...',
    },
  },

  'IND-JEWELRY': {
    industryName: 'Vàng bạc, Kim cương & Đá quý',
    supplier: {
      codePlaceholder: 'VD: NCC-JEW-SJC',
      namePlaceholder: 'VD: Công ty TNHH MTV Vàng Bạc Đá Quý Sài Gòn (SJC)',
      catCodePlaceholder: 'VD: SUP-JEW-GOLD',
      catNamePlaceholder: 'VD: Nhà cung cấp Vàng nguyên liệu & Kim cương GIA',
      inspectionPlaceholder: 'VD: Cân kiểm định chính xác 0.001 chỉ, kiểm tra máy quang phổ tuổi vàng & mã cạnh GIA.',
      warrantyPlaceholder: 'VD: Thu đổi theo bảng giá niêm yết SJC/PNJ, làm sạch đánh bóng & gắn đá miễn phí trọn đời.',
      defaultLeadTimeDays: 2,
    },
    product: {
      codePlaceholder: 'VD: JEW-RING-18K-01',
      namePlaceholder: 'VD: Nhẫn Kim Cương Solitaire Vàng Trắng 18K 0.50ct GIA',
      mpnLabel: 'Mã Kiểm Định GIA / Mã Mẫu Chế Tác',
      mpnPlaceholder: 'VD: GIA-2481920144 / AUR-R18K-09',
      defaultTrackingType: 'WEIGHT_FORMULA',
      trackingOptions: ['WEIGHT_FORMULA', 'SERIAL_IMEI', 'STANDARD'],
      defaultWarrantyMonths: 0,
      defaultWarrantyType: 'LIFETIME_CARE',
      warrantyOptions: ['LIFETIME_CARE', 'STORE', 'MANUFACTURER'],
      defaultVatRate: 10,
      defaultAttributes: [
        { key: 'purity', label: 'Chất liệu & Tuổi vàng', placeholder: 'VD: Vàng 24K (9999) / Vàng 18K (750)' },
        { key: 'weight', label: 'Trọng lượng vàng (chỉ / gram)', placeholder: 'VD: 1.25 chỉ (4.6875g)' },
        { key: 'gemstone', label: 'Đá chủ / Kim cương (Carat · Nước · Độ sạch)', placeholder: 'VD: 0.50ct · Nước D · VVS1 · 3EX' },
        { key: 'certificate', label: 'Giấy kiểm định', placeholder: 'VD: GIA / SJC / PNJ Lab' },
        { key: 'ring_size', label: 'Ni nhẫn / Chiều dài dây', placeholder: 'VD: Ni 11–18 / 45cm' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-JEW-DIAMOND',
      namePlaceholder: 'VD: Nhẫn Kim Cương Kiểm Định GIA',
      defaultVatRate: 10,
      presets: [
        {
          name: 'Trang sức Kim cương & Đá quý',
          fields: [
            { key: 'purity', label: 'Tuổi vàng / Chất liệu vỏ', placeholder: 'VD: Vàng trắng 18K / Platinum' },
            { key: 'weight', label: 'Trọng lượng vỏ (chỉ)', placeholder: 'VD: 1.15 chỉ' },
            { key: 'gemstone', label: 'Thông số Kim cương (4C)', placeholder: 'VD: 0.50ct · D · VVS1 · Excellent' },
            { key: 'certificate', label: 'Giấy kiểm định', placeholder: 'VD: GIA Quốc tế' },
            { key: 'ring_size', label: 'Ni nhẫn / Chiều dài', placeholder: 'VD: Ni 12' },
          ],
        },
        {
          name: 'Vàng miếng / Nhẫn trơn 24K',
          fields: [
            { key: 'purity', label: 'Hàm lượng vàng', placeholder: 'VD: Vàng 9999 (24K)' },
            { key: 'weight', label: 'Trọng lượng chuẩn', placeholder: 'VD: 1 chỉ / 5 chỉ / 1 lượng' },
            { key: 'seal_type', label: 'Quy cách ép vỉ', placeholder: 'VD: Ép vỉ SJC chống giả có mã số' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-JEW-VAULT',
      namePlaceholder: 'VD: Két sắt Trung tâm & Phòng Chế tác Kiểm định',
      types: [
        { value: 'SALES', label: 'Két trưng bày / Showroom bán hàng' },
        { value: 'WARRANTY_RMA', label: 'Xưởng chế tác / Bảo dưỡng & Kiểm định' },
        { value: 'DAMAGED_CLEARANCE', label: 'Kho vàng thu đổi / Nấu chế tác lại' },
        { value: 'TRANSIT', label: 'Kho luân chuyển nội bộ niêm phong' },
      ],
      negativeStockNote: 'Bắt buộc TẮT để kiểm soát an ninh tuyệt đối tồn kho vàng & kim cương có mã kiểm định.',
    },
    customer: {
      namePlaceholder: 'VD: Nguyễn Thị Kim Chi',
      companyPlaceholder: 'VD: Công ty TNHH Quà tặng Doanh nghiệp Hoàng Gia',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách cá nhân (Trang sức / Cưới)' },
        { value: 'BUSINESS', label: 'Doanh nghiệp (Quà tặng vàng / B2B)' },
        { value: 'DEALER_BUILDER', label: 'Khách VIP / Nhà đầu tư vàng tích lũy' },
      ],
      preferenceLabel: 'Ghi chú ni nhẫn / gu trang sức / ngày kỷ niệm',
      preferencePlaceholder: 'VD: Ni nhẫn 12, thích vàng trắng 18K đính kim cương GIA, kỷ niệm ngày cưới 15/10...',
    },
  },

  'IND-BEAUTY': {
    industryName: 'Mỹ phẩm, Chăm sóc da & Sức khỏe',
    supplier: {
      codePlaceholder: 'VD: NCC-BEA-LOREAL',
      namePlaceholder: 'VD: Công ty TNHH L\'Oréal Việt Nam',
      catCodePlaceholder: 'VD: SUP-BEA-DERMA',
      catNamePlaceholder: 'VD: Dược Mỹ phẩm Nhập khẩu Chính ngạch',
      inspectionPlaceholder: 'VD: Kiểm tra số công bố Bộ Y Tế, tem phụ tiếng Việt, HSD còn tối thiểu 70% theo chuẩn FEFO.',
      warrantyPlaceholder: 'VD: Thu hồi/đổi mới 100% nếu sản phẩm bị biến chất, kích ứng lô hoặc lỗi bao bì từ NSX.',
      defaultLeadTimeDays: 3,
    },
    product: {
      codePlaceholder: 'VD: BEA-LRP-B5-30',
      namePlaceholder: 'VD: Serum La Roche-Posay Hyalu B5 Phục Hồi Da 30ml',
      mpnLabel: 'Số công bố Bộ Y Tế / Batch Code',
      mpnPlaceholder: 'VD: 184210/22/CBMP-QLD',
      defaultTrackingType: 'LOT_EXPIRY',
      trackingOptions: ['LOT_EXPIRY', 'STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 0,
      defaultWarrantyType: 'EXCHANGE_1_1',
      warrantyOptions: ['EXCHANGE_1_1', 'NO_WARRANTY', 'STORE'],
      defaultVatRate: 8,
      defaultAttributes: [
        { key: 'volume', label: 'Dung tích / Khối lượng', placeholder: 'VD: 30ml / 200ml' },
        { key: 'skin_type', label: 'Loại da phù hợp', placeholder: 'VD: Da nhạy cảm / Da dầu mụn' },
        { key: 'actives', label: 'Hoạt chất chính', placeholder: 'VD: Vitamin B5 5%, Hyaluronic Acid' },
        { key: 'spf', label: 'Chỉ số SPF / PA', placeholder: 'VD: SPF50+ PA++++' },
        { key: 'pao', label: 'Hạn dùng sau mở nắp (PAO)', placeholder: 'VD: 12M kể từ ngày mở nắp' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-BEA-SERUM',
      namePlaceholder: 'VD: Serum & Tinh chất Đặc trị',
      defaultVatRate: 8,
      presets: [
        {
          name: 'Chăm sóc da (Skincare / Dược mỹ phẩm)',
          fields: [
            { key: 'volume', label: 'Dung tích', placeholder: 'VD: 30ml / 50ml' },
            { key: 'skin_type', label: 'Loại da phù hợp', placeholder: 'VD: Mọi loại da / Da nhạy cảm' },
            { key: 'actives', label: 'Hoạt chất chính', placeholder: 'VD: Niacinamide 10%, Retinol 0.5%' },
            { key: 'pao', label: 'PAO & HSD', placeholder: 'VD: 12M / 36 tháng' },
          ],
        },
        {
          name: 'Chống nắng & Trang điểm',
          fields: [
            { key: 'shade', label: 'Tông màu / Finish', placeholder: 'VD: Nâng tông nhẹ / Kiềm dầu' },
            { key: 'spf', label: 'Chỉ số SPF / PA', placeholder: 'VD: SPF50+ PA++++' },
            { key: 'volume', label: 'Dung tích', placeholder: 'VD: 50ml' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-BEA-COOL',
      namePlaceholder: 'VD: Kho Mát Bảo quản Dược Mỹ phẩm (18–22°C)',
      types: [
        ...BASE_WAREHOUSE_TYPES,
        { value: 'COLD_STORAGE', label: 'Kho mát kiểm soát nhiệt độ (18–22°C)' },
      ],
      negativeStockNote: 'Tắt để bắt buộc xuất đúng Lô & Hạn sử dụng (FEFO).',
    },
    customer: {
      namePlaceholder: 'VD: Võ Thảo Vy',
      companyPlaceholder: 'VD: Phòng khám Da liễu & Spa Aurelia',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách cá nhân' },
        { value: 'BUSINESS', label: 'Doanh nghiệp / Phòng khám Da liễu (B2B)' },
        { value: 'DEALER_BUILDER', label: 'Spa / Thẩm mỹ viện / Đại lý' },
      ],
      preferenceLabel: 'Ghi chú loại da / dị ứng thành phần',
      preferencePlaceholder: 'VD: Da hỗn hợp thiên dầu, dị ứng cồn khô và hương liệu, đang dùng routine BHA + B5...',
    },
  },

  'IND-FNB': {
    industryName: 'Thực phẩm tươi sống, Đồ uống & Tạp hóa',
    supplier: {
      codePlaceholder: 'VD: NCC-FNB-CPVN',
      namePlaceholder: 'VD: Công ty CP Chăn Nuôi C.P. Việt Nam / DalatGAP',
      catCodePlaceholder: 'VD: SUP-FNB-FRESH',
      catNamePlaceholder: 'VD: Nhà cung cấp Thực phẩm Tươi sống & Nông sản sạch',
      inspectionPlaceholder: 'VD: Kiểm tra nhiệt độ xe lạnh (0–4°C), chứng nhận VietGAP/ATVSTP, HSD còn >= 75%.',
      warrantyPlaceholder: 'VD: Đổi trả trong ngày nếu hàng tươi không đạt cảm quan, hoàn tiền 100% hàng cận date.',
      defaultLeadTimeDays: 1,
    },
    product: {
      codePlaceholder: 'VD: FNB-PORK-BR01',
      namePlaceholder: 'VD: Thịt Ba Rọi Heo Sạch VietGAP (Cân ký)',
      mpnLabel: 'Mã chứng nhận VietGAP / Số tự công bố ATTP',
      mpnPlaceholder: 'VD: VGAP-LD-2026-019 / 05/CPVN/2026',
      defaultTrackingType: 'WEIGHT_FORMULA',
      trackingOptions: ['WEIGHT_FORMULA', 'LOT_EXPIRY', 'STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 0,
      defaultWarrantyType: 'NO_WARRANTY',
      warrantyOptions: ['NO_WARRANTY', 'EXCHANGE_1_1'],
      defaultVatRate: 8,
      defaultAttributes: [
        { key: 'pack_spec', label: 'Quy cách đóng gói', placeholder: 'VD: Khay 500g / Cân ký cắt theo yêu cầu / Thùng 24 lon' },
        { key: 'net_weight', label: 'Trọng lượng tịnh', placeholder: 'VD: 500g / 1kg / 330ml' },
        { key: 'storage_cond', label: 'Điều kiện bảo quản', placeholder: 'VD: Ngăn mát 0–4°C / Đông -18°C / Khô ráo' },
        { key: 'shelf_life', label: 'Hạn sử dụng', placeholder: 'VD: 3 ngày (tươi sống) / 12 tháng (đóng gói)' },
        { key: 'origin_std', label: 'Xuất xứ & Tiêu chuẩn', placeholder: 'VD: Đà Lạt · VietGAP / OCOP' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-FNB-MEAT',
      namePlaceholder: 'VD: Thịt, Cá & Hải sản Tươi sống',
      defaultVatRate: 8,
      presets: [
        {
          name: 'Thịt / Cá / Rau củ Tươi sống (Cân ký)',
          fields: [
            { key: 'storage_cond', label: 'Nhiệt độ bảo quản', placeholder: 'VD: Mát 0–4°C / Đông -18°C' },
            { key: 'shelf_life', label: 'Hạn dùng tối đa', placeholder: 'VD: 2–5 ngày' },
            { key: 'prep_options', label: 'Sơ chế hỗ trợ', placeholder: 'VD: Cắt lát / Làm sạch / Phi lê' },
            { key: 'origin_std', label: 'Nguồn gốc & Chứng nhận', placeholder: 'VD: VietGAP / GlobalGAP' },
          ],
        },
        {
          name: 'Đồ uống & Thực phẩm Đóng gói (Lốc/Thùng)',
          fields: [
            { key: 'pack_spec', label: 'Quy cách đóng gói', placeholder: 'VD: 1 Thùng = 4 Lốc = 24 Lon' },
            { key: 'net_weight', label: 'Thể tích / Khối lượng', placeholder: 'VD: 330ml / 5kg' },
            { key: 'shelf_life', label: 'Hạn sử dụng', placeholder: 'VD: 12 tháng kể từ NSX' },
          ],
        },
      ],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-FNB-COLD01',
      namePlaceholder: 'VD: Kho Lạnh Thực phẩm Tươi sống (-18°C / 0–4°C)',
      types: [
        { value: 'SALES', label: 'Cửa hàng / Siêu thị bán lẻ' },
        { value: 'COLD_STORAGE', label: 'Kho lạnh / Kho mát bảo quản tươi' },
        { value: 'DAMAGED_CLEARANCE', label: 'Kho hàng cận date / Hủy tiêu hủy' },
        { value: 'TRANSIT', label: 'Kho trung chuyển đầu mối' },
      ],
      negativeStockNote: 'Tắt để kiểm soát chặt hao hụt tươi sống và lô FEFO.',
    },
    customer: {
      namePlaceholder: 'VD: Chị Nguyễn Thị Lan',
      companyPlaceholder: 'VD: Nhà hàng Hải Sản Biển Đông',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách hộ gia đình' },
        { value: 'BUSINESS', label: 'Bếp ăn công nghiệp / Công ty (B2B)' },
        { value: 'DEALER_BUILDER', label: 'Nhà hàng / Quán ăn (HoReCa)' },
      ],
      preferenceLabel: 'Ghi chú khẩu vị / yêu cầu sơ chế & giờ giao',
      preferencePlaceholder: 'VD: Giao trước 7h sáng, thịt cắt lát mỏng 3mm, cá làm sạch bỏ ruột...',
    },
  },

  'IND-GROCERY': {
    industryName: 'Siêu thị & Tạp hóa (FMCG)',
    supplier: {
      codePlaceholder: 'VD: NCC-GROC-UNILEVER',
      namePlaceholder: 'VD: Công ty TNHH Quốc Tế Unilever Việt Nam',
      catCodePlaceholder: 'VD: SUP-GROC-FMCG',
      catNamePlaceholder: 'VD: Nhà phân phối Hàng tiêu dùng nhanh (FMCG) & Tươi sống',
      inspectionPlaceholder: 'VD: Kiểm tra nguyên đai nguyên kiện, HSD còn >= 70%, quét kiểm barcode thùng/lốc.',
      warrantyPlaceholder: 'VD: Đổi trả hàng lỗi bao bì / cận date trong 48h theo biên bản giao nhận.',
      defaultLeadTimeDays: 2,
    },
    product: {
      codePlaceholder: 'VD: GROC-SNACK-01',
      namePlaceholder: 'VD: Kẹo socola sữa M&M 40g / Nước giải khát thùng 24 lon',
      mpnLabel: 'Mã vạch nhà sản xuất / Số công bố',
      mpnPlaceholder: 'VD: 8934588012345',
      defaultTrackingType: 'LOT_EXPIRY',
      trackingOptions: ['LOT_EXPIRY', 'WEIGHT_FORMULA', 'STANDARD', 'COMBO_BUNDLE'],
      defaultWarrantyMonths: 0,
      defaultWarrantyType: 'NO_WARRANTY',
      warrantyOptions: ['NO_WARRANTY', 'EXCHANGE_1_1'],
      defaultVatRate: 8,
      defaultAttributes: [
        { key: 'pack_spec', label: 'Quy cách đóng gói', placeholder: 'VD: 1 Thùng = 4 Lốc = 24 Lon' },
        { key: 'net_weight', label: 'Khối lượng / Thể tích', placeholder: 'VD: 40g / 330ml / 1kg' },
        { key: 'storage_cond', label: 'Bảo quản', placeholder: 'VD: Nhiệt độ phòng / Ngăn mát 0–4°C' },
        { key: 'shelf_life', label: 'Hạn sử dụng', placeholder: 'VD: 12 tháng kể từ NSX' },
      ],
    },
    category: {
      codePlaceholder: 'VD: STD-GROC-SNACK',
      namePlaceholder: 'VD: Bánh kẹo & Đồ ăn vặt',
      defaultVatRate: 8,
      presets: [],
    },
    warehouse: {
      codePlaceholder: 'VD: WH-GROC-01',
      namePlaceholder: 'VD: Kho Tổng Siêu thị & Hàng tiêu dùng',
      types: BASE_WAREHOUSE_TYPES,
      negativeStockNote: 'Tắt để kiểm soát chặt tồn kho theo lô & hạn dùng FEFO.',
    },
    customer: {
      namePlaceholder: 'VD: Chị Trần Thu Hà',
      companyPlaceholder: 'VD: Cửa hàng Tạp hóa Minh Tâm',
      types: [
        { value: 'INDIVIDUAL', label: 'Khách mua lẻ siêu thị' },
        { value: 'BUSINESS', label: 'Khách doanh nghiệp / Tạp hóa sỉ' },
      ],
      preferenceLabel: 'Ghi chú giao hàng & tích điểm',
      preferencePlaceholder: 'VD: Giao giờ hành chính, xuất hóa đơn VAT tổng hợp cuối tháng...',
    },
  },
};

export function getIndustryMasterConfig(industryCode) {
  return INDUSTRY_MASTER_CONFIG[industryCode] || INDUSTRY_MASTER_CONFIG['IND-PC'];
}
