import { describe, expect, it } from 'vitest';
import {
  computeCartTotalsWithPromotion,
  filterQuickJumpItems,
  isShowcaseCartHidden,
  normalizeLiveListResponse,
} from '../../utils/v17UiGating';

describe('HeaderAndShowcaseGating (GAP-P11 / DEF-V17-013)', () => {
  it('Ctrl+K filter excludes F&B routes for non-F&B tenants and LITE_CATALOG hidden routes', () => {
    const items = [
      { path: '/admin/products', label: 'Sản phẩm', requiredFeature: null },
      { path: '/admin/fnb/floor-plan', label: 'Sơ đồ bàn F&B', requiredFeature: 'MODULE_FNB_KDS', industryOnly: 'IND-FNB' },
      { path: '/admin/accounting/ledger', label: 'Kế toán VAS', requiredFeature: 'MODULE_ACCOUNTING' },
    ];

    const nonFnbLite = filterQuickJumpItems(items, {
      industryCode: 'IND-MOBILE',
      adminUxMode: 'LITE_CATALOG',
      hasFeature: (code) => code !== 'MODULE_ACCOUNTING',
      hasAccess: () => true,
    });

    expect(nonFnbLite.map((x) => x.path)).toEqual(['/admin/products']);
  });

  it('CartPage totals display shippingDiscount=30000 when FREESHIP promo evaluates', () => {
    const summary = computeCartTotalsWithPromotion({
      subtotal: 400000,
      baseShippingFee: 30000,
      discountAmount: 0,
      shippingDiscount: 30000,
      taxRatePct: 10,
    });

    expect(summary.shippingDiscount).toBe(30000);
    expect(summary.netShippingFee).toBe(0);
    expect(summary.total).toBe(440000);
  });

  it('Empty live API response [] returns [] without falling back to seed/mock rows', () => {
    const result = normalizeLiveListResponse([]);
    expect(result).toEqual([]);
    expect(result.length).toBe(0);
  });

  it('Showcase mode hides cart & checkout cleanly', () => {
    expect(isShowcaseCartHidden('SHOWCASE_CATALOG')).toBe(true);
    expect(isShowcaseCartHidden('ECOMMERCE')).toBe(false);
  });
});
