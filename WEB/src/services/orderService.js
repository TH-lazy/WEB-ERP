import { apiRequest, generateMessageId } from './apiClient';

export const orderService = {
  async getOrders() {
    const res = await apiRequest('/api/orders');
    return res?.data ?? [];
  },

  async getOrdersPaged(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/orders/paged${q}`);
    return res?.data ?? { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
  },

  async getOrderById(orderId) {
    const res = await apiRequest(`/api/orders/${encodeURIComponent(orderId)}`);
    return res?.data ?? null;
  },

  async getMyOrders(page = 1, pageSize = 20) {
    const res = await apiRequest(`/api/orders/my-orders?page=${page}&pageSize=${pageSize}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  async getMyOrderById(orderId) {
    const res = await apiRequest(`/api/orders/my-orders/${encodeURIComponent(orderId)}`);
    return res?.data ?? null;
  },

  cancelMyOrder(orderId, reason = 'Khách hàng tự hủy yêu cầu đặt hàng') {
    return apiRequest(`/api/orders/my-orders/${encodeURIComponent(orderId)}/cancel`, {
      method: 'POST',
      body: { reason },
    });
  },

  confirmOrder(orderId, payload = {}) {
    return apiRequest(`/api/orders/${encodeURIComponent(orderId)}/confirm`, {
      method: 'POST',
      body: payload,
    });
  },

  completeOrder(orderId, payload = {}) {
    return apiRequest(`/api/orders/${encodeURIComponent(orderId)}/complete`, {
      method: 'POST',
      body: payload,
    });
  },

  createOrder(payload) {
    return apiRequest('/api/orders', {
      method: 'POST',
      body: {
        idempotencyKey: payload.idempotencyKey || generateMessageId(),
        ...payload,
      },
    });
  },

  settleTradingOrder(payload) {
    return apiRequest('/api/orders/trading-settle', {
      method: 'POST',
      body: {
        idempotencyKey: payload.idempotencyKey || generateMessageId(),
        ...payload,
      },
    });
  },

  async getRecentTradingOrders(top = 50) {
    const res = await apiRequest(`/api/orders/trading-recent?top=${top}`);
    return res?.data ?? [];
  },

  cancelOrder(orderId, reason = 'Khách yêu cầu hủy', actor = 'system') {
    return apiRequest(`/api/orders/${encodeURIComponent(orderId)}/cancel`, {
      method: 'POST',
      body: { reason, actor },
    });
  },

  shipOrder(orderId, payload) {
    return apiRequest(`/api/orders/${encodeURIComponent(orderId)}/ship`, {
      method: 'POST',
      body: payload,
    });
  },

  createReturn(orderId, payload) {
    return apiRequest(`/api/orders/${encodeURIComponent(orderId)}/returns`, {
      method: 'POST',
      body: payload,
    });
  },

  recordPayment(payload) {
    return apiRequest('/api/payments', {
      method: 'POST',
      body: {
        idempotencyKey: payload.idempotencyKey || generateMessageId(),
        ...payload,
      },
    });
  },

  createRefund(paymentId, payload) {
    return apiRequest(`/api/payments/${encodeURIComponent(paymentId)}/refunds`, {
      method: 'POST',
      body: {
        idempotencyKey: payload.idempotencyKey || generateMessageId(),
        ...payload,
      },
    });
  },

  async getDeliveries(page = 1, pageSize = 20) {
    const res = await apiRequest(`/api/orders/deliveries?page=${page}&pageSize=${pageSize}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  async getInvoices(page = 1, pageSize = 20) {
    const res = await apiRequest(`/api/orders/invoices?page=${page}&pageSize=${pageSize}`);
    return res?.data ?? { items: [], page: 1, pageSize, totalCount: 0, totalPages: 0 };
  },

  issueInvoice(orderId, buyerTaxCode = '') {
    const q = buyerTaxCode ? `?buyerTaxCode=${encodeURIComponent(buyerTaxCode)}` : '';
    return apiRequest(`/api/orders/${encodeURIComponent(orderId)}/invoice${q}`, { method: 'POST' });
  },

  async getSalesReport(days = 30) {
    const res = await apiRequest(`/api/orders/reports/sales?days=${days}`);
    return res?.data ?? { summary: null, byChannel: [] };
  },

  async getDashboardOverview(paramsObj = {}) {
    const params = new URLSearchParams();
    Object.entries(paramsObj).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') params.set(k, String(v));
    });
    const q = params.toString() ? `?${params.toString()}` : '';
    const res = await apiRequest(`/api/orders/reports/dashboard-overview${q}`);
    return res?.data ?? { kpi: null, trend: [], byChannel: [], topProfitSkus: [], lossOrLowMarginSkus: [] };
  },

  async getDailyClosing(date = '') {
    const q = date ? `?date=${encodeURIComponent(date)}` : '';
    const res = await apiRequest(`/api/orders/reports/daily-closing${q}`);
    return res?.data ?? { byMethod: [], refunds: null };
  },
};
