import { apiRequest, generateMessageId } from './apiClient';

function qs(params) {
  const s = new URLSearchParams();
  Object.entries(params || {}).forEach(([k, v]) => {
    if (v !== undefined && v !== null && v !== '') s.set(k, String(v));
  });
  const txt = s.toString();
  return txt ? `?${txt}` : '';
}

export const printService = {
  getDatasets: (params = {}) => apiRequest(`/api/print/datasets${qs(params)}`),

  getTemplates: (params = {}) => apiRequest(`/api/print/templates${qs(params)}`),

  getTemplateById: (templateId) => apiRequest(`/api/print/templates/${encodeURIComponent(templateId)}`),

  cloneTemplate: (sourceTemplateId, payload) =>
    apiRequest(`/api/print/templates/${encodeURIComponent(sourceTemplateId)}/clone`, {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  createDraftVersion: (templateId, changeSummary = '') =>
    apiRequest(`/api/print/templates/${encodeURIComponent(templateId)}/drafts`, {
      method: 'POST',
      body: JSON.stringify({ changeSummary }),
    }),

  saveDraftVersion: (templateId, versionId, payload) =>
    apiRequest(`/api/print/templates/${encodeURIComponent(templateId)}/versions/${encodeURIComponent(versionId)}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),

  publishVersion: (templateId, versionId, setAsDefault = false) =>
    apiRequest(
      `/api/print/templates/${encodeURIComponent(templateId)}/versions/${encodeURIComponent(versionId)}/publish`,
      {
        method: 'POST',
        body: JSON.stringify({ setAsDefault }),
      }
    ),

  getPolicies: () => apiRequest('/api/print/policies'),

  upsertPolicy: (documentType, payload) =>
    apiRequest(`/api/print/policies/${encodeURIComponent(documentType)}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),

  previewTemplate: (payload) =>
    apiRequest('/api/print/preview', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  executePrintJob: (payload) => {
    const idempotencyKey = payload?.idempotencyKey || generateMessageId();
    return apiRequest('/api/print/jobs', {
      method: 'POST',
      headers: { 'Idempotency-Key': idempotencyKey },
      body: JSON.stringify({ ...payload, idempotencyKey }),
    });
  },

  decideReprint: (printJobId, decision, comment = '') =>
    apiRequest(`/api/print/jobs/${encodeURIComponent(printJobId)}/decide-reprint`, {
      method: 'POST',
      body: JSON.stringify({ decision, comment }),
    }),

  getAuditLogs: (params = {}) => apiRequest(`/api/print/audit-logs${qs(params)}`),

  getDocumentHistory: (documentType, documentId) =>
    apiRequest(`/api/print/documents/${encodeURIComponent(documentType)}/${encodeURIComponent(documentId)}/history`),

  verifyPrintCode: (verificationCode) =>
    apiRequest(`/api/print/verify/${encodeURIComponent(verificationCode)}`),

  getPrinters: () => apiRequest('/api/print/printers'),

  upsertPrinter: (payload) =>
    apiRequest('/api/print/printers', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
};
