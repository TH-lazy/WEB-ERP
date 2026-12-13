import { apiRequest, generateMessageId } from './apiClient';

export const fnbService = {
  // === BOM / Recipes ===
  async getRecipes(onlyActive = true) {
    const res = await apiRequest(`/api/recipes?onlyActive=${onlyActive}`);
    return res?.data ?? [];
  },

  async getRecipeByVariant(variantId) {
    const res = await apiRequest(`/api/recipes/by-variant/${encodeURIComponent(variantId)}`);
    return res?.data ?? null;
  },

  upsertRecipe(payload) {
    return apiRequest('/api/recipes', { method: 'POST', body: payload });
  },

  explodeOrderBom(items) {
    return apiRequest('/api/recipes/explode', { method: 'POST', body: items });
  },

  // === Modifiers / Toppings ===
  async getModifierGroups() {
    const res = await apiRequest('/api/modifiers/groups');
    return res?.data ?? { groups: [], options: [] };
  },

  upsertModifierGroup(payload) {
    return apiRequest('/api/modifiers/groups', { method: 'POST', body: payload });
  },

  upsertModifierOption(payload) {
    return apiRequest('/api/modifiers/options', { method: 'POST', body: payload });
  },

  // === UoM Receipt, Backflush, Waste, Stocktake & Variance ===
  createUomReceipt(payload) {
    return apiRequest('/api/fnb-inventory/receipt-uom', {
      method: 'POST',
      body: { idempotencyKey: payload.idempotencyKey || generateMessageId(), ...payload },
    });
  },

  executeBackflush(payload) {
    return apiRequest('/api/fnb-inventory/backflush', {
      method: 'POST',
      body: { idempotencyKey: payload.idempotencyKey || generateMessageId(), ...payload },
    });
  },

  async getWasteDocuments(reasonCode = '') {
    const q = reasonCode ? `?reasonCode=${encodeURIComponent(reasonCode)}` : '';
    const res = await apiRequest(`/api/waste-documents${q}`);
    return res?.data ?? [];
  },

  createWasteDocument(payload) {
    return apiRequest('/api/waste-documents', {
      method: 'POST',
      body: { idempotencyKey: payload.idempotencyKey || generateMessageId(), ...payload },
    });
  },

  async getStocktakes() {
    const res = await apiRequest('/api/stocktakes');
    return res?.data ?? [];
  },

  createStocktakeSession(payload) {
    return apiRequest('/api/stocktakes/session', { method: 'POST', body: payload });
  },

  postStocktakeCounts(headerId, payload) {
    return apiRequest(`/api/stocktakes/${encodeURIComponent(headerId)}/post`, {
      method: 'POST',
      body: payload,
    });
  },

  async getIngredientVarianceReport({ warehouseCode = '', fromDateUtc = '', toDateUtc = '' } = {}) {
    const qs = new URLSearchParams();
    if (warehouseCode) qs.set('warehouseCode', warehouseCode);
    if (fromDateUtc) qs.set('fromDateUtc', fromDateUtc);
    if (toDateUtc) qs.set('toDateUtc', toDateUtc);
    const q = qs.toString() ? `?${qs.toString()}` : '';
    const res = await apiRequest(`/api/fnb-inventory/reports/ingredient-variance${q}`);
    return res?.data ?? [];
  },
};
