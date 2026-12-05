import { apiRequest } from './apiClient';

function qs(params) {
  const s = new URLSearchParams();
  Object.entries(params || {}).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') s.set(k, String(v));
  });
  const txt = s.toString();
  return txt ? `?${txt}` : '';
}

export const accountingService = {
  getAccounts: () => apiRequest('/api/accounting/accounts'),
  getJournals: (params = {}) => apiRequest(`/api/accounting/journals${qs(params)}`),
  postJournal: (payload) =>
    apiRequest('/api/accounting/journals', { method: 'POST', body: JSON.stringify(payload) }),
  getTrialBalance: (params = {}) => apiRequest(`/api/accounting/reports/trial-balance${qs(params)}`),
  getIncomeStatement: (params = {}) => apiRequest(`/api/accounting/reports/income-statement${qs(params)}`),
  getDashboardPnlTrend: (params = {}) => apiRequest(`/api/accounting/reports/dashboard-pnl-trend${qs(params)}`),
};
