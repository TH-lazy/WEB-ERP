// Danh mục lựa chọn phong cách giao diện — dùng chung cho AppearanceDrawer & trang Thiết lập

export const ADMIN_THEME_OPTIONS = [
  {
    id: 'slate',
    label: 'Enterprise Slate (Mặc định)',
    desc: 'Sidebar than chì tối kết hợp vùng làm việc sáng sắc nét',
    sidebarColor: '#0f172a',
    canvasColor: '#f1f5f9',
    cardColor: '#ffffff',
  },
  {
    id: 'light',
    label: 'Pure Light',
    desc: 'Toàn bộ Sidebar và bàn làm việc sáng tối giản, thoáng mắt',
    sidebarColor: '#ffffff',
    canvasColor: '#f8fafc',
    cardColor: '#ffffff',
  },
  {
    id: 'carbon',
    label: 'Carbon Dark Ops',
    desc: 'Bề mặt tối phẳng kỷ luật cho ca đêm & kỹ thuật hệ thống',
    sidebarColor: '#080b12',
    canvasColor: '#0b0f17',
    cardColor: '#111827',
  },
];

export const STOREFRONT_THEME_OPTIONS = [
  {
    id: 'auto',
    label: 'Theo khí chất ngành (Mặc định)',
    desc: 'Tự tối ưu nền & sắc thái theo đặc thù cửa hàng (VD: Nhung tối Vàng bạc, Sáng tươi Tạp hóa)',
  },
  {
    id: 'light',
    label: 'Bright Retail (Sáng)',
    desc: 'Sàn bán lẻ sáng sủa, tôn ảnh sản phẩm thật & màu thương hiệu',
  },
  {
    id: 'dark',
    label: 'Dark Luxe (Tối)',
    desc: 'Giao diện mua sắm nền tối sang trọng, dịu mắt ban đêm',
  },
];

export const ACCENT_OPTIONS = [
  { id: 'org', label: 'Theo Cửa hàng / Ngành', swatch: 'linear-gradient(135deg, #c89b3c 0%, #059669 50%, #2563eb 100%)' },
  { id: 'cobalt', label: 'Hoàng Gia', swatch: '#2563eb' },
  { id: 'cyan', label: 'Đại Dương', swatch: '#0284c7' },
  { id: 'emerald', label: 'Ngọc Lục Bảo', swatch: '#059669' },
  { id: 'gold', label: 'Vàng Champagne', swatch: '#b8860b' },
  { id: 'indigo', label: 'Kỹ thuật Indigo', swatch: '#4f46e5' },
  { id: 'orange', label: 'Cam Cháy', swatch: '#ea580c' },
  { id: 'rose', label: 'Hồng Ruby', swatch: '#be185d' },
  { id: 'plum', label: 'Mận Botanical', swatch: '#7e22ce' },
];
