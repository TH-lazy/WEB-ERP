import React, { useEffect, useMemo, useRef, useState } from 'react';
import { createQaClient } from './services/qaApi';
import { AdvancedValidationViews } from './components/AdvancedValidationViews';

const SvgIcon = ({ d, size = 16 }) => (
  <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d={d} />
  </svg>
);

const Activity = (p) => <SvgIcon {...p} d="M22 12h-4l-3 9L9 3l-3 9H2" />;
const FolderSearch = (p) => <SvgIcon {...p} d="M3 7a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7z" />;
const Layers = (p) => <SvgIcon {...p} d="M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5" />;
const Play = (p) => <SvgIcon {...p} d="M5 3l14 9-14 9V3z" />;
const RefreshCw = (p) => <SvgIcon {...p} d="M23 4v6h-6M1 20v-6h6M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15" />;
const Server = (p) => <SvgIcon {...p} d="M2 5h20v6H2zM2 13h20v6H2z" />;
const ShieldAlert = (p) => <SvgIcon {...p} d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10zM12 8v4M12 16h.01" />;
const ShieldCheck = (p) => <SvgIcon {...p} d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10zM9 12l2 2 4-4" />;
const FileCheck2 = (p) => <SvgIcon {...p} d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8zM14 2v6h6M9 15l2 2 4-4" />;
const Terminal = (p) => <SvgIcon {...p} d="M4 17l6-6-6-6M12 19h8" />;

const ROLES = [
  { label: 'QA Architect (Full)', role: 'QA_ARCHITECT', accountType: 'QA_STAFF' },
  { label: 'QA Lead (Gate + Triage)', role: 'QA_LEAD', accountType: 'QA_STAFF' },
  { label: 'Automation Engineer', role: 'AUTOMATION_ENGINEER', accountType: 'QA_STAFF' },
  { label: 'Manual Tester (No Gate)', role: 'MANUAL_TESTER', accountType: 'QA_STAFF' },
  { label: 'Developer (Read + Triage)', role: 'DEVELOPER', accountType: 'QA_STAFF' },
  { label: 'Release Manager (Gate Only)', role: 'RELEASE_MANAGER', accountType: 'QA_STAFF' },
  { label: 'Read-Only Auditor', role: 'READ_ONLY_AUDITOR', accountType: 'QA_STAFF' },
  { label: 'Customer Account (Must 403)', role: 'CUSTOMER', accountType: 'CUSTOMER' },
];

const NAV_ITEMS = [
  { id: 'live', label: 'Live Execution Center', group: 'Autonomous Engine', icon: Terminal },
  { id: 'overview', label: 'Executive Overview', group: 'Autonomous Engine', icon: Activity },
  { id: 'adv-explorer', label: 'Test Generator & Explorer', group: 'Advanced Engine v3', icon: Layers },
  { id: 'adv-rules', label: 'Business Rules & States', group: 'Advanced Engine v3', icon: ShieldCheck },
  { id: 'adv-coverage', label: '19D Coverage & Techniques', group: 'Advanced Engine v3', icon: FolderSearch },
  { id: 'adv-reconcile', label: 'Reconcile & Assertions', group: 'Advanced Engine v3', icon: FileCheck2 },
  { id: 'catalog', label: 'Discovery & Gaps', group: 'Core QA', icon: FolderSearch },
  { id: 'cases', label: 'Test Management', group: 'Core QA', icon: Layers },
  { id: 'execution', label: 'Test Runs & Evidence', group: 'Core QA', icon: Play },
  { id: 'defects', label: 'Defect Management', group: 'Core QA', icon: ShieldAlert },
  { id: 'gates', label: 'Release Gates', group: 'Governance', icon: ShieldCheck },
  { id: 'environments', label: 'Environments & Health', group: 'Governance', icon: Server },
  { id: 'audit', label: 'Audit Trail', group: 'Governance', icon: FileCheck2 },
];

function statusBadgeClass(status) {
  const s = String(status || '').toUpperCase();
  if (['PASS', 'COMPLETED', 'GO', 'VERIFIED', 'CLOSED', 'APPROVED', 'HEALTHY', 'ONLINE', 'ACTIVE_RUNNING'].includes(s)) return 'qa-badge badge-pass';
  if (['FAIL', 'FAILED', 'NO_GO', 'S0_BLOCKER', 'S1_CRITICAL', 'OPEN', 'OFFLINE', 'EMERGENCY_STOPPED', 'ERROR', 'INFRASTRUCTURE_ERROR'].includes(s)) return 'qa-badge badge-fail';
  if (['BLOCKED', 'INSUFFICIENT_EVIDENCE', 'CONDITIONAL_GO', 'QUEUED', 'RUNNING', 'BUSY', 'PREPARING', 'S2_MAJOR', 'NEW', 'TRIAGED', 'NOT_INSTALLED', 'PAUSED', 'EXECUTION_PAUSED', 'DEGRADED'].includes(s)) return 'qa-badge badge-warn';
  if (['INFO', 'SAFE', 'READ_ONLY', 'ISOLATED_QA', 'LOCAL', 'QA'].includes(s)) return 'qa-badge badge-info';
  return 'qa-badge badge-neutral';
}

export default function App() {
  const [tab, setTab] = useState('live');
  const [principalIdx, setPrincipalIdx] = useState(0);
  const principal = useMemo(() => ({
    username: `ui-${ROLES[principalIdx].role.toLowerCase()}`,
    role: ROLES[principalIdx].role,
    accountType: ROLES[principalIdx].accountType,
  }), [principalIdx]);

  const api = useMemo(() => createQaClient(principal), [principal]);

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [sseConnected, setSseConnected] = useState(false);

  const [health, setHealth] = useState(null);
  const [serviceCatalog, setServiceCatalog] = useState(null);
  const [liveData, setLiveData] = useState(null);
  const [liveLogs, setLiveLogs] = useState([]);
  const [summary, setSummary] = useState(null);
  const [catalog, setCatalog] = useState([]);
  const [catalogFilter, setCatalogFilter] = useState('');
  const [coverageGaps, setCoverageGaps] = useState(null);
  const [environments, setEnvironments] = useState([]);
  const [cases, setCases] = useState([]);
  const [suites, setSuites] = useState([]);
  const [runs, setRuns] = useState([]);
  const [selectedRunDetail, setSelectedRunDetail] = useState(null);
  const [defects, setDefects] = useState([]);
  const [gates, setGates] = useState([]);
  const [auditLogs, setAuditLogs] = useState([]);

  // Autonomous options
  const [moduleFilter, setModuleFilter] = useState('OrderService');
  const [headedBrowser, setHeadedBrowser] = useState(false);
  const [slowMoMs, setSlowMoMs] = useState(0);

  // Forms
  const [newCase, setNewCase] = useState({
    caseCode: '',
    title: '',
    moduleName: 'FINANCIAL',
    requirementCode: 'REQ-FIN-CUSTOM',
    testType: 'FINANCIAL',
    priority: 'P1',
    riskLevel: 'HIGH',
    adapterKey: 'financial-oracle',
    expectedOutcome: 'Independent financial formula matches accounting rule.',
  });
  const [runEnvId, setRunEnvId] = useState('');
  const [runSuiteId, setRunSuiteId] = useState('');
  const [runSync, setRunSync] = useState(false);
  const [gateTag, setGateTag] = useState('ERP-ELITE-V6.2-RC1');
  const [gateMinPass, setGateMinPass] = useState(95);
  const [gateReqCodes, setGateReqCodes] = useState('ERP-FIN-GL-001,ERP-DB-GL-BAL-001');

  const logEndRef = useRef(null);

  async function refreshLive() {
    try {
      const res = await api.getLiveExecution();
      setLiveData(res.data);
      if (Array.isArray(res.data?.logs)) setLiveLogs(res.data.logs);
      if (res.data?.coverageGaps) setCoverageGaps(res.data.coverageGaps);
    } catch {
      // handled by refreshAll
    }
  }

  async function refreshAll() {
    setLoading(true);
    setError('');
    try {
      const h = await api.getHealth();
      setHealth(h);

      const [liveRes, sumRes, envRes, caseRes, suiteRes, runRes, defRes, gateRes, svcCatRes] = await Promise.all([
        api.getLiveExecution(),
        api.getSummary(),
        api.getEnvironments(),
        api.getCases(),
        api.getSuites(),
        api.getRuns(),
        api.getDefects(),
        api.getGates(),
        api.getServiceCatalog(),
      ]);

      setLiveData(liveRes.data);
      setLiveLogs(liveRes.data?.logs || []);
      setCoverageGaps(liveRes.data?.coverageGaps || null);
      setSummary(sumRes.data);
      setEnvironments(envRes.data || []);
      setCases(caseRes.data || []);
      setSuites(suiteRes.data || []);
      setRuns(runRes.data || []);
      setDefects(defRes.data || []);
      setGates(gateRes.data || []);
      setServiceCatalog(svcCatRes.data || null);

      if (!runEnvId && envRes.data?.length) setRunEnvId(envRes.data[0].environmentId);
      if (!runSuiteId && suiteRes.data?.length) setRunSuiteId(suiteRes.data[0].suiteId);

      try {
        const catRes = await api.getCatalog(catalogFilter);
        setCatalog(catRes.data || []);
      } catch { setCatalog([]); }

      try {
        const audRes = await api.getAuditLogs(100);
        setAuditLogs(audRes.data || []);
      } catch { setAuditLogs([]); }
    } catch (err) {
      setError(`${err.message}${err.status ? ` (HTTP ${err.status})` : ''}`);
      setSummary(null);
      setLiveData(null);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    refreshAll();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [principalIdx]);

  // Real-time Server-Sent Events subscription
  useEffect(() => {
    if (principal.accountType === 'CUSTOMER') return undefined;
    let es;
    try {
      es = new EventSource(api.sseStreamUrl());
      es.onopen = () => setSseConnected(true);
      es.onerror = () => setSseConnected(false);
      es.addEventListener('log', (ev) => {
        try {
          const env = JSON.parse(ev.data);
          if (env?.payload) {
            setLiveLogs((prev) => [...prev.slice(-249), env.payload]);
          }
        } catch { /* ignore */ }
      });
      es.addEventListener('state', (ev) => {
        try {
          const env = JSON.parse(ev.data);
          if (env?.payload) {
            setLiveData((prev) => prev ? { ...prev, state: env.payload } : prev);
          }
        } catch { /* ignore */ }
      });
      es.addEventListener('health', (ev) => {
        try {
          const env = JSON.parse(ev.data);
          if (env?.payload) {
            setLiveData((prev) => prev ? { ...prev, health: env.payload } : prev);
          }
        } catch { /* ignore */ }
      });
      es.addEventListener('run_finished', () => {
        refreshAll();
      });
    } catch {
      setSseConnected(false);
    }

    const timer = setInterval(() => { refreshLive(); }, 4000);
    return () => {
      clearInterval(timer);
      if (es) es.close();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [api, principal.accountType]);

  async function handleStartAutonomous(mode, extra = {}) {
    setLoading(true);
    setError('');
    setNotice('');
    try {
      const res = await api.startAutonomous({
        mode,
        headedBrowser,
        slowMoMs: Number(slowMoMs) || 0,
        executeSynchronously: false,
        ...extra,
      });
      setNotice(`Dispatched autonomous run ${res.data.run.runCode} (${mode}) to Execution Worker. Watch Live Execution Log below.`);
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleControl(action) {
    setLoading(true);
    setError('');
    setNotice('');
    try {
      if (action === 'pause') await api.pauseExecution();
      else if (action === 'resume') await api.resumeExecution();
      else if (action === 'stop') await api.emergencyStop();
      else if (action === 'cancel' && liveData?.state?.currentRunId) await api.cancelRun(liveData.state.currentRunId);
      else if (action === 'health') await api.recheckSystemHealth();
      setNotice(`Control action '${action}' executed.`);
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleRetryFailed(runId) {
    setLoading(true);
    setError('');
    try {
      const res = await api.retryFailedRun(runId);
      setNotice(`Queued retry run ${res.data.runCode} for failed/blocked cases.`);
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleDiscoveryScan() {
    setLoading(true);
    setError('');
    setNotice('');
    try {
      const res = await api.scanDiscovery();
      const s = res.data;
      setNotice(`Discovery complete: ${s.serviceCount} services, ${s.endpointCount} endpoints, ${s.storedProcCount} SPs, ${s.frontendRouteCount} routes.`);
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleCreateCase(e) {
    e.preventDefault();
    setLoading(true);
    setError('');
    setNotice('');
    try {
      await api.createCase({
        ...newCase,
        adapterConfig: {
          rule: 'journal-balance',
          linesJson: '[{"accountCode":"112","debit":100000,"credit":0},{"accountCode":"511","debit":0,"credit":100000}]',
        },
      });
      setNotice(`Created test case ${newCase.caseCode.toUpperCase()} (v1).`);
      setNewCase({ ...newCase, caseCode: '', title: '' });
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleTriggerRun(e) {
    e.preventDefault();
    setLoading(true);
    setError('');
    setNotice('');
    try {
      const res = await api.triggerRun({
        suiteId: runSuiteId || null,
        environmentId: runEnvId,
        executeSynchronously: runSync,
        commitHash: 'workspace-local',
      });
      if (runSync && res.data?.run) {
        setSelectedRunDetail(res.data);
        setNotice(`Run ${res.data.run.runCode} completed: Pass=${res.data.run.passedCount}, Fail=${res.data.run.failedCount}, Blocked=${res.data.run.blockedCount}`);
      } else {
        setNotice(`Run ${res.data?.runCode || ''} enqueued to Background Worker.`);
      }
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleViewRun(runId) {
    setLoading(true);
    setError('');
    try {
      const res = await api.getRunDetail(runId);
      setSelectedRunDetail(res.data);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleDefectStatus(defectId, status) {
    setLoading(true);
    setError('');
    try {
      await api.updateDefectStatus(defectId, status, `Updated via QA UI by ${principal.role}`);
      setNotice(`Defect transitioned to ${status}.`);
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleEvaluateGate(e) {
    e.preventDefault();
    setLoading(true);
    setError('');
    setNotice('');
    try {
      const reqList = gateReqCodes.split(',').map((s) => s.trim()).filter(Boolean);
      const res = await api.evaluateGate({
        releaseTag: gateTag,
        minPassRatePercent: Number(gateMinPass),
        requiredCriticalCaseCodes: reqList,
      });
      setNotice(`Release Gate verdict for ${res.data.releaseTag}: ${res.data.verdict}`);
      await refreshAll();
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  const liveState = liveData?.state;
  const workers = liveData?.workers || [];
  const sysHealth = liveData?.health;

  return (
    <div className="qa-shell">
      <aside className="qa-sidebar">
        <div className="qa-brand">
          <div className="qa-brand-title">
            <ShieldCheck size={18} />
            ERP ELITE QA Engine
          </div>
          <div className="qa-brand-sub">Autonomous QA &amp; Validation Engine v3.0</div>
        </div>

        {['Autonomous Engine', 'Advanced Engine v3', 'Core QA', 'Governance'].map((group) => (
          <div key={group}>
            <div className="qa-nav-group">{group}</div>
            {NAV_ITEMS.filter((i) => i.group === group).map((item) => {
              const Icon = item.icon;
              return (
                <button
                  key={item.id}
                  className={`qa-nav-item ${tab === item.id ? 'active' : ''}`}
                  onClick={() => setTab(item.id)}
                >
                  <Icon size={16} />
                  <span>{item.label}</span>
                  {item.id === 'defects' && summary?.defects?.open > 0 && (
                    <span className="qa-nav-pill">{summary.defects.open}</span>
                  )}
                  {item.id === 'live' && liveState?.runningJobs > 0 && (
                    <span className="qa-nav-pill">RUN</span>
                  )}
                </button>
              );
            })}
          </div>
        ))}
      </aside>

      <div className="qa-main">
        <header className="qa-topbar">
          <div className="qa-topbar-left">
            <h1 className="qa-topbar-title">
              {NAV_ITEMS.find((n) => n.id === tab)?.label || 'Live Execution Center'}
            </h1>
            {health && <span className={statusBadgeClass(health.status)}>{health.status}</span>}
            <span className={statusBadgeClass(sseConnected ? 'ONLINE' : 'WARN')}>
              SSE: {sseConnected ? 'CONNECTED' : 'POLLING'}
            </span>
          </div>

          <div className="qa-topbar-controls">
            <label style={{ fontSize: 12, color: 'var(--text-secondary)', fontWeight: 600 }}>Identity:</label>
            <select className="qa-select" value={principalIdx} onChange={(e) => setPrincipalIdx(Number(e.target.value))}>
              {ROLES.map((r, idx) => (
                <option key={r.role} value={idx}>{r.label}</option>
              ))}
            </select>
            <button className="qa-btn" onClick={refreshAll} disabled={loading}>
              <RefreshCw size={14} /> Refresh
            </button>
          </div>
        </header>

        <main className="qa-content">
          {error && <div className="qa-alert qa-alert-error"><strong>Error:</strong> {error}</div>}
          {notice && <div className="qa-alert qa-alert-info">{notice}</div>}

          {/* SECTION 10: LIVE EXECUTION CENTER */}
          {tab === 'live' && liveData && (
            <>
              <div className="qa-card">
                <div className="qa-card-header">
                  <h2 className="qa-card-title">One-Click Autonomous Execution Controls</h2>
                  <span className={statusBadgeClass(liveState?.idleReason)}>
                    {liveState?.idleReason || 'IDLE'}
                  </span>
                </div>

                <div className="qa-action-bar" style={{ marginBottom: 12 }}>
                  <button className="qa-btn qa-btn-primary" onClick={() => handleStartAutonomous('QUICK_SMOKE')} disabled={loading}>
                    <Play size={14} /> Start Quick Smoke
                  </button>
                  <button className="qa-btn qa-btn-success" onClick={() => handleStartAutonomous('FULL_SYSTEM_AUDIT')} disabled={loading}>
                    <Play size={14} /> Start Full System Audit
                  </button>
                  <button className="qa-btn" onClick={() => handleStartAutonomous('AUTONOMOUS_EXPLORATORY')} disabled={loading}>
                    <Terminal size={14} /> Start AI Exploratory
                  </button>
                  <button className="qa-btn" onClick={() => handleStartAutonomous('REGRESSION')} disabled={loading}>
                    Run Regression
                  </button>

                  <select className="qa-select" value={moduleFilter} onChange={(e) => setModuleFilter(e.target.value)}>
                    <option value="OrderService">Module: OrderService</option>
                    <option value="InventoryService">Module: InventoryService</option>
                    <option value="ACCOUNTING">Module: Accounting</option>
                    <option value="SECURITY">Module: Security</option>
                    <option value="WEB_SPA">Module: Web SPA</option>
                    <option value="API_GATEWAY">Module: ApiGateway</option>
                  </select>
                  <button className="qa-btn" onClick={() => handleStartAutonomous('MODULE_AUDIT', { moduleFilter })} disabled={loading}>
                    Run Selected Module
                  </button>
                </div>

                <div className="qa-action-bar">
                  <button className="qa-btn qa-btn-warn" onClick={() => handleControl('pause')} disabled={loading}>Pause Scheduling</button>
                  <button className="qa-btn" onClick={() => handleControl('resume')} disabled={loading}>Resume</button>
                  <button className="qa-btn" onClick={() => handleControl('cancel')} disabled={loading || !liveState?.currentRunId}>Cancel Current</button>
                  <button className="qa-btn qa-btn-danger" onClick={() => handleControl('stop')} disabled={loading}>Emergency Stop</button>
                  <button className="qa-btn" onClick={() => handleControl('health')} disabled={loading}>Re-check ERP Health</button>

                  <label style={{ fontSize: 12, display: 'flex', alignItems: 'center', gap: 5, marginLeft: 8 }}>
                    <input type="checkbox" checked={headedBrowser} onChange={(e) => setHeadedBrowser(e.target.checked)} />
                    Headed Browser
                  </label>
                  <label style={{ fontSize: 12, display: 'flex', alignItems: 'center', gap: 5 }}>
                    SlowMo(ms):
                    <input className="qa-input" style={{ width: 64 }} type="number" min="0" max="2000" value={slowMoMs} onChange={(e) => setSlowMoMs(e.target.value)} />
                  </label>
                </div>

                {liveState?.idleDetail && (
                  <div className="qa-alert qa-alert-warn" style={{ marginTop: 12, marginBottom: 0 }}>
                    <strong>Runtime Status ({liveState.idleReason}):</strong> {liveState.idleDetail}
                    {liveData?.environmentReadiness && (
                      <div style={{ marginTop: 6, fontSize: 12 }}>
                        <strong>Environment Readiness:</strong>{' '}
                        <span className={statusBadgeClass(liveData.environmentReadiness.status === 'READY_FULL_STACK' ? 'PASS' : 'WARN')}>
                          {liveData.environmentReadiness.status}
                        </span>{' '}
                        · SQL: {liveData.environmentReadiness.sqlOnline ? 'ONLINE' : 'OFFLINE'} · ERP Backend: {liveData.environmentReadiness.backendOnline}/{liveData.environmentReadiness.backendTotal} · ERP Portals: {liveData.environmentReadiness.frontendOnline}/{liveData.environmentReadiness.frontendTotal} · Pending Cases: {liveData.pendingCases ?? 0}
                      </div>
                    )}
                  </div>
                )}
              </div>

              {/* LIVE TELEMETRY GRID */}
              <div className="qa-grid-4">
                <div className="qa-card">
                  <div className="qa-kpi-label">Current Run &amp; Phase</div>
                  <div className="qa-kpi-value" style={{ fontSize: 17 }}>
                    {liveState?.currentRunCode || 'NONE'}
                  </div>
                  <div className="qa-kpi-sub">
                    Phase: <strong>{liveState?.currentPhase || 'IDLE'}</strong> · Mode: {liveState?.executionMode || '-'}
                  </div>
                </div>

                <div className="qa-card">
                  <div className="qa-kpi-label">Active Runner &amp; Target</div>
                  <div className="qa-kpi-value" style={{ fontSize: 17 }}>
                    {liveState?.activeRunner || 'IDLE'}
                  </div>
                  <div className="qa-kpi-sub">
                    Module: {liveState?.currentMicroservice || '-'} · Case: {liveState?.currentTestCase || '-'}
                  </div>
                </div>

                <div className="qa-card">
                  <div className="qa-kpi-label">Jobs &amp; Workers</div>
                  <div className="qa-kpi-value">
                    {workers.filter((w) => w.status === 'ONLINE' || w.status === 'BUSY').length} online
                  </div>
                  <div className="qa-kpi-sub">
                    Queued: {liveData.queuedJobs} · Running: {liveData.runningJobs} · Elapsed: {((liveState?.elapsedMs || 0) / 1000).toFixed(1)}s
                  </div>
                </div>

                <div className="qa-card">
                  <div className="qa-kpi-label">Live Execution Outcomes</div>
                  <div className="qa-kpi-value" style={{ fontSize: 20 }}>
                    <span style={{ color: '#166534' }}>{liveState?.passedTests || 0}P</span> /{' '}
                    <span style={{ color: '#991b1b' }}>{liveState?.failedTests || 0}F</span> /{' '}
                    <span style={{ color: '#92400e' }}>{liveState?.blockedTests || 0}B</span>
                  </div>
                  <div className="qa-kpi-sub">
                    Skipped: {liveState?.skippedTests || 0} · New Defects: {liveState?.discoveredDefects || 0}
                  </div>
                </div>
              </div>

              <div className="qa-card">
                <div className="qa-card-header">
                  <h2 className="qa-card-title">
                    Execution Progress ({liveState?.progressPercent ?? 0}%) — {liveState?.currentStep || 'Waiting for job'}
                  </h2>
                  <span className="qa-mono" style={{ color: 'var(--text-muted)' }}>
                    Worker: {liveState?.activeWorkerId || 'standby'}
                  </span>
                </div>
                <div className="qa-progress-track">
                  <div className="qa-progress-fill" style={{ width: `${Math.min(100, Math.max(0, liveState?.progressPercent || 0))}%` }} />
                </div>
                {(liveData?.recentEvidence || []).length > 0 && (
                  <div style={{ marginTop: 10, fontSize: 12 }}>
                    <strong>Latest Evidence References ({liveData.recentEvidence.length}):</strong>{' '}
                    {liveData.recentEvidence.slice(0, 6).map((ev) => (
                      <a key={ev.evidenceId} href={api.evidenceDownloadUrl(ev.evidenceId)} target="_blank" rel="noreferrer" className="qa-mono" style={{ marginRight: 10 }}>
                        [{ev.evidenceType}] {ev.fileName}
                      </a>
                    ))}
                  </div>
                )}
              </div>

              {/* LIVE EXECUTION LOG CONSOLE */}
              <div className="qa-card">
                <div className="qa-card-header">
                  <h2 className="qa-card-title">Live Execution Log Stream ({liveLogs.length} real runtime events)</h2>
                  <span className="qa-badge badge-info">Zero Simulated Logs</span>
                </div>
                <div className="qa-log-console">
                  {liveLogs.length === 0 ? (
                    <div style={{ color: '#94a3b8' }}>No execution events recorded yet. Trigger Smoke Test or Full System Audit above.</div>
                  ) : (
                    liveLogs.map((l, idx) => (
                      <div key={l.sequenceId || idx} className={`qa-log-line log-${l.level || 'INFO'}`}>
                        [{String(l.timestampUtc || '').slice(11, 19)}] [{l.level}] [{l.workerId}] {l.testCaseId ? `[${l.testCaseId}] ` : ''}[{l.step}] {l.message} ({l.result})
                      </div>
                    ))
                  )}
                  <div ref={logEndRef} />
                </div>
              </div>

              {/* ACTIVE WORKERS + SYSTEM HEALTH */}
              <div className="qa-grid-2">
                <div className="qa-card">
                  <div className="qa-card-header">
                    <h2 className="qa-card-title">Registered Execution Workers ({workers.length})</h2>
                  </div>
                  <div className="qa-table-wrap">
                    <table className="qa-table">
                      <thead>
                        <tr>
                          <th>Worker ID</th>
                          <th>Status</th>
                          <th>Browser / k6</th>
                          <th>Completed</th>
                          <th>Last Heartbeat</th>
                          <th>Step</th>
                        </tr>
                      </thead>
                      <tbody>
                        {workers.map((w) => (
                          <tr key={w.workerId}>
                            <td className="qa-mono">{w.workerId}</td>
                            <td><span className={statusBadgeClass(w.status)}>{w.status}</span></td>
                            <td>{w.browserDetected ? 'Chrome/Edge' : 'No Browser'} · {w.k6Installed ? 'k6 OK' : 'No k6'}</td>
                            <td>{w.completedJobs}</td>
                            <td className="qa-mono">{String(w.lastHeartbeatUtc || '').slice(11, 19)}Z</td>
                            <td>{w.currentStep || '-'}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>

                <div className="qa-card">
                  <div className="qa-card-header">
                    <h2 className="qa-card-title">
                      ERP Runtime Health ({sysHealth ? `${sysHealth.onlineCount}/${sysHealth.totalChecked} ONLINE` : 'Not Checked'})
                    </h2>
                    <button className="qa-btn" onClick={() => handleControl('health')} disabled={loading}>Probe Now</button>
                  </div>
                  <div className="qa-table-wrap" style={{ maxHeight: 280, overflowY: 'auto' }}>
                    <table className="qa-table">
                      <thead>
                        <tr>
                          <th>Component</th>
                          <th>Status</th>
                          <th>Target</th>
                          <th>Latency</th>
                        </tr>
                      </thead>
                      <tbody>
                        {(sysHealth?.items || []).map((it) => (
                          <tr key={`${it.componentName}-${it.target}`}>
                            <td>{it.componentName}</td>
                            <td><span className={statusBadgeClass(it.status)}>{it.status}</span></td>
                            <td className="qa-mono">{it.target}</td>
                            <td>{it.latencyMs}ms</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              </div>
            </>
          )}

          {tab === 'overview' && summary && (
            <>
              <div className="qa-grid-4">
                <div className="qa-card">
                  <div className="qa-kpi-label">Latest Release Gate</div>
                  <div className="qa-kpi-value">
                    {summary.latestGate ? (
                      <span className={statusBadgeClass(summary.latestGate.verdict)} style={{ fontSize: 16, padding: '6px 12px' }}>
                        {summary.latestGate.verdict}
                      </span>
                    ) : <span className="qa-badge badge-neutral">NOT EVALUATED</span>}
                  </div>
                  <div className="qa-kpi-sub">{summary.latestGate ? summary.latestGate.releaseTag : 'Run Gate Evaluator'}</div>
                </div>

                <div className="qa-card">
                  <div className="qa-kpi-label">Execution Pass Rate (Real)</div>
                  <div className="qa-kpi-value">
                    {summary.testing.executionPassRatePercent == null ? 'N/A' : `${summary.testing.executionPassRatePercent}%`}
                  </div>
                  <div className="qa-kpi-sub">
                    Pass: {summary.testing.passedResults} · Fail: {summary.testing.failedResults} · Blocked: {summary.testing.blockedResults}
                  </div>
                </div>

                <div className="qa-card">
                  <div className="qa-kpi-label">Open Defects (Blocker / Critical)</div>
                  <div className="qa-kpi-value">{summary.defects.openBlocker} / {summary.defects.openCritical}</div>
                  <div className="qa-kpi-sub">Total Open: {summary.defects.open} · Total Logged: {summary.defects.total}</div>
                </div>

                <div className="qa-card">
                  <div className="qa-kpi-label">Discovered ERP Components</div>
                  <div className="qa-kpi-value">{summary.catalog.services} svc · {summary.catalog.apis} APIs</div>
                  <div className="qa-kpi-sub">
                    {summary.catalog.storedProcedures} SPs · {summary.catalog.tables || 0} Tables · {summary.catalog.frontendRoutes} Routes
                  </div>
                </div>
              </div>

              <div className="qa-card">
                <div className="qa-card-header">
                  <h2 className="qa-card-title">Allowlisted Real Runner Adapters ({(summary.allowlistedAdapters || []).length})</h2>
                  <span className="qa-badge badge-info">Zero Raw Shell / Zero Mock Results</span>
                </div>
                <div className="qa-table-wrap">
                  <table className="qa-table">
                    <thead>
                      <tr>
                        <th>Adapter Key</th>
                        <th>Display Name</th>
                        <th>Supported Test Types</th>
                      </tr>
                    </thead>
                    <tbody>
                      {(summary.allowlistedAdapters || []).map((a) => (
                        <tr key={a.adapterKey}>
                          <td className="qa-mono">{a.adapterKey}</td>
                          <td>{a.displayName}</td>
                          <td className="qa-mono">{(a.supportedTestTypes || []).join(', ')}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}

          {tab === 'catalog' && (
            <>
              {coverageGaps && (
                <div className="qa-card">
                  <div className="qa-card-header">
                    <h2 className="qa-card-title">Autonomous Coverage Gap Analysis</h2>
                    <span className="qa-badge badge-warn">{coverageGaps.highRiskGaps?.length || 0} High-Risk Gaps</span>
                  </div>
                  <div className="qa-grid-4">
                    <div><strong>Tables:</strong> {coverageGaps.totalTables}</div>
                    <div><strong>Existing Tests:</strong> {coverageGaps.totalExistingTests}</div>
                    <div><strong>BG Workers:</strong> {coverageGaps.totalWorkersDiscovered}</div>
                    <div><strong>Events:</strong> {coverageGaps.totalEventsDiscovered}</div>
                  </div>
                </div>
              )}
              <div className="qa-card">
                <div className="qa-card-header">
                  <h2 className="qa-card-title">System Discovery Catalog ({catalog.length} items)</h2>
                  <div style={{ display: 'flex', gap: 8 }}>
                    <select className="qa-select" value={catalogFilter} onChange={async (e) => {
                      const val = e.target.value;
                      setCatalogFilter(val);
                      try { const res = await api.getCatalog(val); setCatalog(res.data || []); } catch (err) { setError(err.message); }
                    }}>
                      <option value="">All Types</option>
                      <option value="SERVICE">Services</option>
                      <option value="API">API Endpoints</option>
                      <option value="STORED_PROC">Stored Procedures</option>
                      <option value="TABLE">SQL Tables</option>
                      <option value="ROUTE">Frontend Routes</option>
                      <option value="EXISTING_TEST">Existing Tests</option>
                      <option value="BG_WORKER">Background Workers</option>
                      <option value="EVENT_CONTRACT">Event Contracts</option>
                    </select>
                    <button className="qa-btn qa-btn-primary" onClick={handleDiscoveryScan} disabled={loading}>
                      <FolderSearch size={14} /> Scan Workspace Now
                    </button>
                  </div>
                </div>
                <div className="qa-table-wrap">
                  <table className="qa-table">
                    <thead><tr><th>Type</th><th>Service</th><th>Component Code</th><th>Risk</th><th>Source Path</th></tr></thead>
                    <tbody>
                      {catalog.slice(0, 150).map((c) => (
                        <tr key={c.componentId}>
                          <td><span className="qa-badge badge-info">{c.componentType}</span></td>
                          <td>{c.serviceName}</td>
                          <td className="qa-mono">{c.componentCode}</td>
                          <td><span className={statusBadgeClass(c.riskLevel)}>{c.riskLevel}</span></td>
                          <td className="qa-mono" style={{ color: 'var(--text-muted)' }}>{c.sourcePath}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}

          {tab === 'cases' && (
            <>
              <div className="qa-card">
                <div className="qa-card-header"><h2 className="qa-card-title">Author New Test Case</h2></div>
                <form onSubmit={handleCreateCase}>
                  <div className="qa-form-grid">
                    <div className="qa-field">
                      <label>Case Code</label>
                      <input className="qa-input" required placeholder="ERP-FIN-CUSTOM-001" value={newCase.caseCode} onChange={(e) => setNewCase({ ...newCase, caseCode: e.target.value })} />
                    </div>
                    <div className="qa-field">
                      <label>Title</label>
                      <input className="qa-input" required placeholder="Verify GL balancing rule" value={newCase.title} onChange={(e) => setNewCase({ ...newCase, title: e.target.value })} />
                    </div>
                    <div className="qa-field">
                      <label>Adapter (Allowlisted)</label>
                      <select className="qa-select" value={newCase.adapterKey} onChange={(e) => setNewCase({ ...newCase, adapterKey: e.target.value })}>
                        <option value="financial-oracle">financial-oracle</option>
                        <option value="xunit-dotnet">xunit-dotnet</option>
                        <option value="http-api-probe">http-api-probe</option>
                        <option value="sql-readonly-assertion">sql-readonly-assertion</option>
                        <option value="playwright-e2e">playwright-e2e</option>
                        <option value="business-scenario">business-scenario</option>
                        <option value="security-probe">security-probe</option>
                        <option value="ai-tester-agent">ai-tester-agent</option>
                      </select>
                    </div>
                  </div>
                  <button className="qa-btn qa-btn-primary" type="submit" disabled={loading}>Create Test Case</button>
                </form>
              </div>
              <div className="qa-card">
                <div className="qa-card-header"><h2 className="qa-card-title">Registered Automated Test Cases ({cases.length})</h2></div>
                <div className="qa-table-wrap">
                  <table className="qa-table">
                    <thead><tr><th>Code</th><th>Title</th><th>Module</th><th>Adapter</th><th>Priority</th><th>Status</th></tr></thead>
                    <tbody>
                      {cases.map((tc) => (
                        <tr key={tc.testCaseId}>
                          <td className="qa-mono">{tc.caseCode}</td>
                          <td>{tc.title}</td>
                          <td>{tc.moduleName}</td>
                          <td className="qa-mono">{tc.adapterKey}</td>
                          <td>{tc.priority}</td>
                          <td><span className={statusBadgeClass(tc.status)}>{tc.status}</span></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}

          {tab === 'execution' && (
            <>
              <div className="qa-card">
                <div className="qa-card-header"><h2 className="qa-card-title">Trigger Specific Suite Run</h2></div>
                <form onSubmit={handleTriggerRun} style={{ display: 'flex', gap: 12, flexWrap: 'wrap', alignItems: 'flex-end' }}>
                  <div className="qa-field" style={{ minWidth: 260 }}>
                    <label>Suite</label>
                    <select className="qa-select" value={runSuiteId} onChange={(e) => setRunSuiteId(e.target.value)}>
                      {suites.map((s) => <option key={s.suiteId} value={s.suiteId}>{s.suiteCode} — {s.suiteName}</option>)}
                    </select>
                  </div>
                  <div className="qa-field" style={{ minWidth: 240 }}>
                    <label>Environment</label>
                    <select className="qa-select" value={runEnvId} onChange={(e) => setRunEnvId(e.target.value)}>
                      {environments.map((env) => <option key={env.environmentId} value={env.environmentId}>{env.envCode} ({env.envTier})</option>)}
                    </select>
                  </div>
                  <label style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: 13 }}>
                    <input type="checkbox" checked={runSync} onChange={(e) => setRunSync(e.target.checked)} />
                    Execute Synchronously
                  </label>
                  <button className="qa-btn qa-btn-primary" type="submit" disabled={loading || !runEnvId || !runSuiteId}>
                    <Play size={14} /> Run Suite
                  </button>
                </form>
              </div>

              <div className="qa-card">
                <div className="qa-card-header"><h2 className="qa-card-title">Execution History ({runs.length})</h2></div>
                <div className="qa-table-wrap">
                  <table className="qa-table">
                    <thead><tr><th>Run Code</th><th>Mode</th><th>Environment</th><th>State</th><th>Pass / Fail / Blk</th><th>Duration</th><th>Actions</th></tr></thead>
                    <tbody>
                      {runs.map((r) => (
                        <tr key={r.testRunId}>
                          <td className="qa-mono">{r.runCode}</td>
                          <td><span className="qa-badge badge-neutral">{r.executionMode || 'MANUAL'}</span></td>
                          <td className="qa-mono">{r.environmentCode}</td>
                          <td><span className={statusBadgeClass(r.state)}>{r.state}</span></td>
                          <td>{r.passedCount} / {r.failedCount} / {r.blockedCount}</td>
                          <td>{r.durationMs}ms</td>
                          <td style={{ display: 'flex', gap: 6 }}>
                            <button className="qa-btn" onClick={() => handleViewRun(r.testRunId)}>Inspect</button>
                            {(r.failedCount > 0 || r.blockedCount > 0) && (
                              <button className="qa-btn" onClick={() => handleRetryFailed(r.testRunId)}>Retry Failed</button>
                            )}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              {selectedRunDetail && (
                <div className="qa-card">
                  <div className="qa-card-header">
                    <h2 className="qa-card-title">Run Detail — {selectedRunDetail.run.runCode}</h2>
                    <span className={statusBadgeClass(selectedRunDetail.run.state)}>{selectedRunDetail.run.state}</span>
                  </div>
                  <div className="qa-table-wrap">
                    <table className="qa-table">
                      <thead><tr><th>Case Code</th><th>Status</th><th>Category</th><th>Duration</th><th>Actual Output</th></tr></thead>
                      <tbody>
                        {(selectedRunDetail.results || []).map((res) => (
                          <tr key={res.resultId}>
                            <td className="qa-mono">{res.testCaseCode}</td>
                            <td><span className={statusBadgeClass(res.status)}>{res.status}</span></td>
                            <td>{res.failureCategory || 'NONE'}</td>
                            <td>{res.durationMs} ms</td>
                            <td>{res.actual}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                  {(selectedRunDetail.evidence || []).length > 0 && (
                    <div style={{ marginTop: 14 }}>
                      <strong style={{ fontSize: 13 }}>SHA-256 Verified Evidence Artifacts ({selectedRunDetail.evidence.length}):</strong>
                      <ul style={{ marginTop: 6, paddingLeft: 18 }}>
                        {selectedRunDetail.evidence.map((ev) => (
                          <li key={ev.evidenceId} className="qa-mono" style={{ marginBottom: 4 }}>
                            <a href={api.evidenceDownloadUrl(ev.evidenceId)} target="_blank" rel="noreferrer">{ev.fileName}</a>{' '}
                            ({ev.evidenceType}, {ev.sizeBytes}B, sha256:{ev.sha256Hash.slice(0, 16)}...)
                          </li>
                        ))}
                      </ul>
                    </div>
                  )}
                </div>
              )}
            </>
          )}

          {tab === 'defects' && (
            <div className="qa-card">
              <div className="qa-card-header"><h2 className="qa-card-title">Defect Candidates &amp; Triage ({defects.length})</h2></div>
              {defects.length === 0 ? (
                <div className="qa-empty">No defect candidates recorded yet.</div>
              ) : (
                <div className="qa-table-wrap">
                  <table className="qa-table">
                    <thead><tr><th>Code</th><th>Title &amp; Actual Evidence</th><th>Severity</th><th>Category</th><th>Status</th><th>Case</th><th>Workflow</th></tr></thead>
                    <tbody>
                      {defects.map((d) => (
                        <tr key={d.defectId}>
                          <td className="qa-mono">{d.defectCode}</td>
                          <td>
                            <strong>{d.title}</strong>
                            <div style={{ fontSize: 12, color: 'var(--text-muted)', marginTop: 2 }}>{d.actualText}</div>
                          </td>
                          <td><span className={statusBadgeClass(d.severity)}>{d.severity}</span></td>
                          <td>{d.category}</td>
                          <td><span className={statusBadgeClass(d.status)}>{d.status}</span></td>
                          <td className="qa-mono">{d.testCaseCode || '-'}</td>
                          <td style={{ display: 'flex', gap: 6 }}>
                            <button className="qa-btn" onClick={() => handleDefectStatus(d.defectId, 'TRIAGED')}>Triage</button>
                            <button className="qa-btn" onClick={() => handleDefectStatus(d.defectId, 'VERIFIED')}>Verify</button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          )}

          {tab === 'gates' && (
            <>
              <div className="qa-card">
                <div className="qa-card-header"><h2 className="qa-card-title">Evaluate Release Quality Gate</h2></div>
                <form onSubmit={handleEvaluateGate} className="qa-form-grid">
                  <div className="qa-field">
                    <label>Release Tag</label>
                    <input className="qa-input" value={gateTag} onChange={(e) => setGateTag(e.target.value)} required />
                  </div>
                  <div className="qa-field">
                    <label>Min Pass Rate (%)</label>
                    <input className="qa-input" type="number" min="0" max="100" value={gateMinPass} onChange={(e) => setGateMinPass(e.target.value)} />
                  </div>
                  <div className="qa-field">
                    <label>Required Critical Case Codes</label>
                    <input className="qa-input" value={gateReqCodes} onChange={(e) => setGateReqCodes(e.target.value)} />
                  </div>
                  <div>
                    <button className="qa-btn qa-btn-primary" type="submit" disabled={loading}><ShieldCheck size={14} /> Compute Verdict</button>
                  </div>
                </form>
              </div>
              <div className="qa-card">
                <div className="qa-card-header"><h2 className="qa-card-title">Gate History ({gates.length})</h2></div>
                <div className="qa-table-wrap">
                  <table className="qa-table">
                    <thead><tr><th>Release Tag</th><th>Verdict</th><th>Blocker / Critical</th><th>Pass Rate</th><th>Failed Rules</th></tr></thead>
                    <tbody>
                      {gates.map((g) => (
                        <tr key={g.gateResultId}>
                          <td className="qa-mono">{g.releaseTag}</td>
                          <td><span className={statusBadgeClass(g.verdict)}>{g.verdict}</span></td>
                          <td>{g.openBlockerCount} / {g.openCriticalCount}</td>
                          <td>{g.executionPassRatePercent == null ? 'N/A' : `${g.executionPassRatePercent}%`}</td>
                          <td>{(g.rules || []).filter((r) => !r.passed).map((r) => `${r.ruleCode}: ${r.detail}`).join(' | ') || 'All rules passed'}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </>
          )}

          {tab === 'environments' && (
            <>
              <div className="qa-card">
                <div className="qa-card-header"><h2 className="qa-card-title">Environments (EnvironmentGuard Fail-Closed)</h2></div>
                <div className="qa-table-wrap">
                  <table className="qa-table">
                    <thead><tr><th>Code</th><th>Name</th><th>Tier</th><th>Base URL</th><th>Allowed Types</th><th>Protection</th></tr></thead>
                    <tbody>
                      {environments.map((env) => (
                        <tr key={env.environmentId}>
                          <td className="qa-mono">{env.envCode}</td>
                          <td>{env.envName}</td>
                          <td><span className={statusBadgeClass(env.envTier)}>{env.envTier}</span></td>
                          <td className="qa-mono">{env.baseUrl}</td>
                          <td className="qa-mono">{(env.allowedTestTypes || []).join(', ')}</td>
                          <td><span className={statusBadgeClass(env.isProductionLike ? 'FAIL' : 'PASS')}>{env.isProductionLike ? 'PROTECTED / READ-ONLY' : 'ISOLATED QA'}</span></td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>

              {serviceCatalog && (
                <div className="qa-card">
                  <div className="qa-card-header">
                    <h2 className="qa-card-title">Unified Dynamic Service Discovery Catalog (Single Source of Truth)</h2>
                    <span className="qa-badge badge-info">Sources: {(serviceCatalog.sourcesParsed || []).join(', ')}</span>
                  </div>
                  <div className="qa-table-wrap">
                    <table className="qa-table">
                      <thead><tr><th>Service / Portal</th><th>Category</th><th>Host Port</th><th>Container Port</th><th>Gateway Cluster / Store</th><th>Source</th></tr></thead>
                      <tbody>
                        {[...(serviceCatalog.services || []), ...(serviceCatalog.storefronts || []), ...(serviceCatalog.adminPortals || []), ...(serviceCatalog.infrastructure || [])].map((s, idx) => (
                          <tr key={`${s.name}-${idx}`}>
                            <td className="qa-mono">{s.name}</td>
                            <td><span className="qa-badge badge-neutral">{s.category}</span></td>
                            <td className="qa-mono">{s.hostPort}</td>
                            <td className="qa-mono">{s.containerPort ?? '-'}</td>
                            <td className="qa-mono">{s.gatewayCluster || s.storeCode || '-'}</td>
                            <td style={{ fontSize: 12, color: 'var(--text-muted)' }}>{s.sourceOfTruth}</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}
            </>
          )}

          {['adv-explorer', 'adv-rules', 'adv-coverage', 'adv-reconcile'].includes(tab) && (
            <AdvancedValidationViews
              tab={tab}
              api={api}
              statusBadgeClass={statusBadgeClass}
              setError={setError}
              setNotice={setNotice}
            />
          )}

          {tab === 'audit' && (
            <div className="qa-card">
              <div className="qa-card-header"><h2 className="qa-card-title">Immutable QA Audit Trail ({auditLogs.length})</h2></div>
              <div className="qa-table-wrap">
                <table className="qa-table">
                  <thead><tr><th>Time (UTC)</th><th>Actor</th><th>Role</th><th>Action</th><th>Target</th><th>Outcome</th></tr></thead>
                  <tbody>
                    {auditLogs.map((a) => (
                      <tr key={a.auditId}>
                        <td className="qa-mono">{a.occurredAtUtc}</td>
                        <td>{a.actor}</td>
                        <td><span className="qa-badge badge-neutral">{a.actorRole}</span></td>
                        <td className="qa-mono">{a.actionType}</td>
                        <td className="qa-mono">{a.targetType}:{a.targetId}</td>
                        <td><span className={statusBadgeClass(a.outcome)}>{a.outcome}</span></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </main>
      </div>
    </div>
  );
}
