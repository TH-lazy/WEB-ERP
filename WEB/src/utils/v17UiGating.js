/**
 * V17.2 (GAP-P11 / DEF-V17-013): Pure UI gating & pricing helpers shared across Header, StorefrontLayout, CartPage & Admin pages.
 */

export function isShowcaseCartHidden(storefrontMode) {
  return String(storefrontMode || '').trim().toUpperCase() === 'SHOWCASE_CATALOG';
}

export function filterQuickJumpItems(items, { industryCode = '', adminUxMode = 'FULL_ERP', hasFeature, hasAccess } = {}) {
  const isFnb = String(industryCode || '').toUpperCase() === 'IND-FNB';
  const isLite = String(adminUxMode || '').toUpperCase() === 'LITE_CATALOG';

  return (Array.isArray(items) ? items : []).filter((item) => {
    if (!item) return false;
    if (typeof hasAccess === 'function' && !hasAccess(item)) return false;
    if ((item.requiresFnbIndustry || item.industryOnly === 'IND-FNB') && !isFnb) return false;
    if (item.requiredFeature && typeof hasFeature === 'function' && !hasFeature(item.requiredFeature)) return false;
    if (isLite && item.requiredFeature && item.requiredFeature !== 'MODULE_CATALOG' && item.requiredFeature !== 'MODULE_INBOUND_LITE') {
      return false;
    }
    return true;
  });
}

export function computeCartTotalsWithPromotion({
  subtotal = 0,
  baseShippingFee = 0,
  discountAmount = 0,
  shippingDiscount = 0,
  taxRatePct = 10,
}) {
  const safeSub = Math.max(0, Number(subtotal || 0));
  const safeShip = Math.max(0, Number(baseShippingFee || 0));
  const appliedDiscount = Math.min(Math.max(0, Number(discountAmount || 0)), safeSub);
  const appliedShippingDiscount = Math.min(Math.max(0, Number(shippingDiscount || 0)), safeShip);
  const netShippingFee = Math.max(0, safeShip - appliedShippingDiscount);
  const tax = Math.round(((safeSub - appliedDiscount) * Number(taxRatePct || 0)) / 100);
  const total = safeSub - appliedDiscount + tax + netShippingFee;

  return {
    subtotal: safeSub,
    discount: appliedDiscount,
    shippingDiscount: appliedShippingDiscount,
    netShippingFee,
    tax,
    total,
  };
}

export function normalizeLiveListResponse(items) {
  return Array.isArray(items) ? items : [];
}
