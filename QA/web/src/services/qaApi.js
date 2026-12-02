const DEFAULT_API_BASE = import.meta.env.VITE_QA_API_BASE || '';

export function createQaClient(principal) {
  const headers = () => ({
    'Content-Type': 'application/json',
    'X-QA-User': principal.username || 'qa-architect',
    'X-QA-Role': principal.role || 'QA_ARCHITECT',
    'X-QA-Account-Type': principal.accountType || 'QA_STAFF',
  });

  async function request(path, options = {}) {
    const res = await fetch(`${DEFAULT_API_BASE}${path}`, {
      ...options,
      headers: {
        ...headers(),
        ...(options.headers || {}),
      },
    });
    const text = await res.text();
    let payload = null;
    try {
      payload = text ? JSON.parse(text) : null;
    } catch {
      payload = { raw: text };
    }
    if (!res.ok) {
      const msg = payload?.message || payload?.errorCode || `HTTP ${res.status}`;
      const err = new Error(msg);
      err.status = res.status;
      err.payload = payload;
      throw err;
    }
    return payload;
  }

  return {
    getHealth: () => request('/health'),
    getLiveExecution: () => request('/api/qa/execution/live'),
    getWorkers: () => request('/api/qa/workers'),
    getSystemHealth: () => request('/api/qa/health'),
    getServiceCatalog: () => request('/api/qa/service-catalog'),
    recheckSystemHealth: () => request('/api/qa/health/check', { method: 'POST' }),
    getCoverageGaps: () => request('/api/qa/coverage-gaps'),
    startAutonomous: (body) => request('/api/qa/autonomous/start', { method: 'POST', body: JSON.stringify(body) }),
    pauseExecution: () => request('/api/qa/control/pause', { method: 'POST' }),
    resumeExecution: () => request('/api/qa/control/resume', { method: 'POST' }),
    emergencyStop: () => request('/api/qa/control/emergency-stop', { method: 'POST' }),
    setContinuousQa: (enabled, intervalMinutes = 30) =>
      request('/api/qa/control/continuous', { method: 'POST', body: JSON.stringify({ enabled, intervalMinutes }) }),
    retryFailedRun: (runId) => request(`/api/qa/runs/${runId}/retry-failed`, { method: 'POST' }),
    getSummary: () => request('/api/qa/dashboard/summary'),
    scanDiscovery: () => request('/api/qa/discovery/scan', { method: 'POST' }),
    getCatalog: (type = '') => request(`/api/qa/catalog${type ? `?type=${encodeURIComponent(type)}` : ''}`),
    getEnvironments: () => request('/api/qa/environments'),
    createEnvironment: (body) => request('/api/qa/environments', { method: 'POST', body: JSON.stringify(body) }),
    getCases: () => request('/api/qa/cases'),
    createCase: (body) => request('/api/qa/cases', { method: 'POST', body: JSON.stringify(body) }),
    getSuites: () => request('/api/qa/suites'),
    createSuite: (body) => request('/api/qa/suites', { method: 'POST', body: JSON.stringify(body) }),
    getRuns: () => request('/api/qa/runs'),
    getRunDetail: (runId) => request(`/api/qa/runs/${runId}`),
    triggerRun: (body) => request('/api/qa/runs', { method: 'POST', body: JSON.stringify(body) }),
    cancelRun: (runId) => request(`/api/qa/runs/${runId}/cancel`, { method: 'POST' }),
    getDefects: () => request('/api/qa/defects'),
    createDefect: (body) => request('/api/qa/defects', { method: 'POST', body: JSON.stringify(body) }),
    updateDefectStatus: (defectId, status, note = '') =>
      request(`/api/qa/defects/${defectId}/status`, { method: 'PATCH', body: JSON.stringify({ status, note }) }),
    getGates: () => request('/api/qa/gates'),
    evaluateGate: (body) => request('/api/qa/gates/evaluate', { method: 'POST', body: JSON.stringify(body) }),
    getAuditLogs: (top = 100) => request(`/api/qa/audit-logs?top=${top}`),
    evidenceDownloadUrl: (evidenceId) => `${DEFAULT_API_BASE}/api/qa/evidence/${evidenceId}`,
    sseStreamUrl: () => `${DEFAULT_API_BASE}/api/qa/stream/events`,

    // v3.0 Advanced Test Case & Multi-Layer Validation Engine APIs
    generateAdvancedCases: (maxPerModule = 6) =>
      request(`/api/qa/advanced/generate-cases?maxPerModule=${maxPerModule}`, { method: 'POST' }),
    getGeneratedCases: (module = '', technique = '') => {
      const params = new URLSearchParams();
      if (module) params.set('module', module);
      if (technique) params.set('technique', technique);
      const q = params.toString();
      return request(`/api/qa/advanced/generated-cases${q ? `?${q}` : ''}`);
    },
    getValidationPayloads: () => request('/api/qa/advanced/validation-payloads'),
    generateBoundaryValues: (body) =>
      request('/api/qa/advanced/boundary-values', { method: 'POST', body: JSON.stringify(body) }),
    getBusinessRules: (module = '') =>
      request(`/api/qa/advanced/business-rules${module ? `?module=${encodeURIComponent(module)}` : ''}`),
    getBusinessRuleImpact: (ruleCode) =>
      request(`/api/qa/advanced/business-rules/${encodeURIComponent(ruleCode)}/impact`),
    getStateMachines: () => request('/api/qa/advanced/state-machines'),
    evaluateStateTransition: (body) =>
      request('/api/qa/advanced/state-machines/evaluate', { method: 'POST', body: JSON.stringify(body) }),
    runCrossDbReconciliation: (pollEventual = false) =>
      request(`/api/qa/advanced/reconcile?pollEventual=${pollEventual}`, { method: 'POST' }),
    getReconciliations: () => request('/api/qa/advanced/reconciliations'),
    evaluateAssertions: (body) =>
      request('/api/qa/advanced/assertions/evaluate', { method: 'POST', body: JSON.stringify(body) }),
    getAssertions: (category = '', status = '', top = 150) => {
      const params = new URLSearchParams({ top: String(top) });
      if (category) params.set('category', category);
      if (status) params.set('status', status);
      return request(`/api/qa/advanced/assertions?${params.toString()}`);
    },
    runAdvancedTechniques: () => request('/api/qa/advanced/techniques/run', { method: 'POST' }),
    getCoverageIntelligence: () => request('/api/qa/advanced/coverage-intelligence'),
    getRegressionCandidates: () => request('/api/qa/advanced/regression-candidates'),
  };
}
