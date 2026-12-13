import { spawn } from 'node:child_process';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const WORKSPACE_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const QA_API_DLL = path.join(WORKSPACE_ROOT, 'QA/src/ERP.QA.Api/bin/Release/net8.0/ERP.QA.Api.dll');
const GATEWAY_DLL = path.join(WORKSPACE_ROOT, 'API/API_GATEWAY/ApiGateway/bin/Release/net8.0/ApiGateway.dll');
const WEB_SERVER_SCRIPT = path.join(WORKSPACE_ROOT, 'scripts/multi-port-web-server.mjs');
const QA_WEB_DIST = path.join(WORKSPACE_ROOT, 'QA/web/dist');
const PW_RUNNER_SCRIPT = path.join(WORKSPACE_ROOT, 'QA/automation/playwright-runner/run-playwright-scenario.mjs');

const QA_API_URL = 'http://127.0.0.1:5200';
const GATEWAY_URL = 'http://127.0.0.1:5199';
const QA_UI_PORT = 5273;
const REPORT_PATH = path.join(WORKSPACE_ROOT, 'QA/reports/qa_autonomous_engine_verification.json');
const DASHBOARD_SHOT_PATH = path.join(WORKSPACE_ROOT, 'QA/reports/qa_dashboard_live_screenshot.png');

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function waitForUrl(url, timeoutMs = 20000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    try {
      const res = await fetch(url);
      if (res.ok) return true;
    } catch { /* retry */ }
    await sleep(350);
  }
  return false;
}

async function apiCall(method, urlPath, { headers = {}, body = undefined } = {}) {
  const res = await fetch(`${QA_API_URL}${urlPath}`, {
    method,
    headers: {
      'Content-Type': 'application/json',
      'X-QA-User': 'autonomous-verifier',
      'X-QA-Role': 'QA_ARCHITECT',
      'X-QA-Account-Type': 'QA_STAFF',
      ...headers,
    },
    body: body !== undefined ? JSON.stringify(body) : undefined,
  });
  const text = await res.text();
  let json = null;
  try { json = text ? JSON.parse(text) : null; } catch { json = { raw: text }; }
  return { status: res.status, body: json };
}

// Lightweight static + reverse-proxy server for QA/web/dist on :5273 so Playwright captures real live QA Dashboard
function startQaDashboardServer() {
  const mime = { '.html': 'text/html', '.js': 'application/javascript', '.css': 'text/css', '.svg': 'image/svg+xml', '.png': 'image/png', '.json': 'application/json' };
  const server = http.createServer(async (req, res) => {
    try {
      if (req.url.startsWith('/api/') || req.url === '/health') {
        if (req.url.startsWith('/api/qa/stream/events')) {
          // Proxy SSE stream directly
          const upstream = await fetch(`${QA_API_URL}${req.url}`);
          res.writeHead(upstream.status, {
            'Content-Type': 'text/event-stream',
            'Cache-Control': 'no-cache',
            'Connection': 'keep-alive',
          });
          const reader = upstream.body.getReader();
          req.on('close', () => { try { reader.cancel(); } catch {} });
          while (true) {
            const { done, value } = await reader.read();
            if (done) break;
            res.write(value);
          }
          res.end();
          return;
        }
        const chunks = [];
        for await (const ch of req) chunks.push(ch);
        const bodyBuf = Buffer.concat(chunks);
        const upstream = await fetch(`${QA_API_URL}${req.url}`, {
          method: req.method,
          headers: {
            'Content-Type': req.headers['content-type'] || 'application/json',
            'X-QA-User': req.headers['x-qa-user'] || 'dashboard-viewer',
            'X-QA-Role': req.headers['x-qa-role'] || 'QA_ARCHITECT',
            'X-QA-Account-Type': req.headers['x-qa-account-type'] || 'QA_STAFF',
          },
          body: ['GET', 'HEAD'].includes(req.method) ? undefined : bodyBuf,
        });
        const ab = Buffer.from(await upstream.arrayBuffer());
        res.writeHead(upstream.status, { 'Content-Type': upstream.headers.get('content-type') || 'application/json' });
        res.end(ab);
        return;
      }

      let rel = (req.url || '/').split('?')[0];
      if (rel === '/') rel = '/index.html';
      let filePath = path.join(QA_WEB_DIST, rel);
      if (!fs.existsSync(filePath) || fs.statSync(filePath).isDirectory()) {
        filePath = path.join(QA_WEB_DIST, 'index.html');
      }
      const ext = path.extname(filePath).toLowerCase();
      res.writeHead(200, { 'Content-Type': mime[ext] || 'application/octet-stream' });
      fs.createReadStream(filePath).pipe(res);
    } catch (e) {
      res.writeHead(500);
      res.end(String(e));
    }
  });
  return new Promise((resolve) => server.listen(QA_UI_PORT, '127.0.0.1', () => resolve(server)));
}

function runNodeScript(scriptPath, args) {
  return new Promise((resolve) => {
    const p = spawn('node', [scriptPath, ...args], { cwd: WORKSPACE_ROOT, stdio: ['ignore', 'pipe', 'pipe'] });
    let out = ''; let err = '';
    p.stdout.on('data', (d) => { out += d.toString(); });
    p.stderr.on('data', (d) => { err += d.toString(); });
    p.on('close', (code) => resolve({ code, out, err }));
  });
}

async function waitRunTerminal(runId, timeoutMs = 60000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    const res = await apiCall('GET', `/api/qa/runs/${runId}`);
    const st = res.body?.data?.run?.state;
    if (['COMPLETED', 'CANCELLED', 'INFRASTRUCTURE_ERROR', 'TIMED_OUT'].includes(st)) {
      return res.body.data;
    }
    await sleep(600);
  }
  throw new Error(`Timed out waiting for run ${runId} to finish.`);
}

async function main() {
  const children = [];
  let uiServer = null;
  const checks = [];
  const rec = (id, title, ok, detail) => {
    checks.push({ id, title, status: ok ? 'PASS' : 'FAIL', detail });
    console.log(`[${ok ? 'PASS' : 'FAIL'}] ${id} — ${title}`);
  };

  const statePath = path.join(WORKSPACE_ROOT, 'QA/artifacts/qa-state.json');
  if (fs.existsSync(statePath)) fs.unlinkSync(statePath);

  const spawnQaApi = (autoSmoke) => {
    const p = spawn('dotnet', [QA_API_DLL, '--urls', QA_API_URL], {
      cwd: WORKSPACE_ROOT,
      env: {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: 'Development',
        QaPlatform__WorkspaceRoot: WORKSPACE_ROOT,
        QaPlatform__AutoStartSmokeTest: autoSmoke ? 'true' : 'false',
      },
      stdio: ['ignore', 'pipe', 'pipe'],
    });
    children.push(p);
    return p;
  };

  try {
    // 0. Start live ERP targets (ApiGateway on isolated :5199 + 16-port WEB/dist server on :4001..:4108)
    if (fs.existsSync(GATEWAY_DLL)) {
      const gw = spawn('dotnet', [GATEWAY_DLL, '--urls', GATEWAY_URL], {
        cwd: path.dirname(GATEWAY_DLL),
        env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development' },
        stdio: ['ignore', 'pipe', 'pipe'],
      });
      children.push(gw);
      await waitForUrl(`${GATEWAY_URL}/health`, 12000);
    }

    if (fs.existsSync(WEB_SERVER_SCRIPT)) {
      const webProc = spawn('node', [WEB_SERVER_SCRIPT], { cwd: WORKSPACE_ROOT, stdio: ['ignore', 'pipe', 'pipe'] });
      children.push(webProc);
      await waitForUrl('http://127.0.0.1:5001/', 12000);
    }

    // Start QA Control Plane API with AutoStartSmokeTest=true
    let qaProc = spawnQaApi(true);
    const apiUp = await waitForUrl(`${QA_API_URL}/health`, 20000);
    if (!apiUp) throw new Error('ERP.QA.Api failed to start.');

    uiServer = await startQaDashboardServer();

    // ACC-01: Worker auto-registration & ONLINE capabilities
    await sleep(1200);
    const workersRes = await apiCall('GET', '/api/qa/workers');
    const workers = workersRes.body?.data || [];
    const activeWorker = workers.find((w) => w.status === 'ONLINE' || w.status === 'BUSY');
    rec('ACC-01', 'Worker auto-registers ONLINE with real capabilities',
      Boolean(activeWorker && activeWorker.capabilities?.length >= 9 && activeWorker.browserDetected),
      activeWorker);

    // ACC-02: Real System Health Check detects live ERP services & honest offline blockers
    const healthRes = await apiCall('POST', '/api/qa/health/check');
    const hData = healthRes.body?.data;
    const sqlOnline = hData?.items?.some((x) => x.category === 'DATABASE' && x.status === 'ONLINE');
    const gwOnline = hData?.items?.some((x) => x.target.includes('5199') && x.status === 'ONLINE');
    const webOnline = hData?.items?.some((x) => x.target.includes('5001') && x.status === 'ONLINE');
    rec('ACC-02', 'Health Check detects real ERP SQL/Gateway/Web & offline blockers',
      Boolean(sqlOnline && gwOnline && webOnline && hData?.offlineCount > 0),
      { online: hData?.onlineCount, offline: hData?.offlineCount, total: hData?.totalChecked });

    // ACC-03: Real System Discovery finds APIs, SPs, Tables, Routes, Tests, Coverage Gaps
    const discRes = await apiCall('POST', '/api/qa/discovery/scan');
    const gapsRes = await apiCall('GET', '/api/qa/coverage-gaps');
    const ds = discRes.body?.data;
    const gp = gapsRes.body?.data;
    rec('ACC-03', 'System Discovery finds APIs, SPs, Tables, Routes & Coverage Gaps',
      Boolean(ds?.serviceCount >= 10 && ds?.endpointCount >= 168 && ds?.storedProcCount >= 180 && gp?.totalTables > 50 && gp?.totalExistingTests >= 2),
      { services: ds?.serviceCount, apis: ds?.endpointCount, sps: ds?.storedProcCount, tables: gp?.totalTables, routes: ds?.frontendRouteCount, existingTests: gp?.totalExistingTests, highRiskGaps: gp?.highRiskGaps?.length });

    // ACC-04 & ACC-05: Wait for AutoStartSmokeTest (or trigger Smoke) -> Worker picks job & runs xUnit + API + Playwright + SQL!
    await sleep(1500);
    let runsRes = await apiCall('GET', '/api/qa/runs');
    let autoRun = (runsRes.body?.data || []).find((r) => r.executionMode === 'QUICK_SMOKE');
    if (!autoRun) {
      const smokeTrig = await apiCall('POST', '/api/qa/autonomous/start', { body: { mode: 'QUICK_SMOKE', executeSynchronously: false } });
      autoRun = smokeTrig.body?.data?.run;
    }
    const smokeDetail = await waitRunTerminal(autoRun.testRunId, 90000);
    rec('ACC-04-05', 'Start Smoke Test creates real job & Background Worker executes it',
      smokeDetail.run.state === 'COMPLETED' && smokeDetail.results.length >= 75 && Boolean(smokeDetail.run.workerId),
      { runCode: smokeDetail.run.runCode, workerId: smokeDetail.run.workerId, passed: smokeDetail.run.passedCount, failed: smokeDetail.run.failedCount, blocked: smokeDetail.run.blockedCount, evidenceCount: smokeDetail.evidence.length });

    // ACC-06: xUnit Runner ran real ERP.UnitTests & produced .trx
    const hasTrx = smokeDetail.evidence.some((e) => e.evidenceType === 'TRX' && e.sizeBytes > 10000);
    rec('ACC-06', 'xUnit Runner executed real dotnet test & parsed TRX',
      hasTrx && smokeDetail.run.passedCount >= 74,
      { trxArtifacts: smokeDetail.evidence.filter((e) => e.evidenceType === 'TRX').map((e) => ({ file: e.fileName, bytes: e.sizeBytes, sha256: e.sha256Hash.slice(0, 16) })) });

    // ACC-07: API Runner sent real HTTP request to live ERP ApiGateway :5199/health
    const apiResult = smokeDetail.results.find((r) => r.testCaseCode === 'ERP-API-GW-HEALTH');
    rec('ACC-07', 'API Runner sent real HTTP request to live ERP ApiGateway',
      apiResult?.status === 'PASS',
      apiResult);

    // ACC-08: Playwright Runner launched real Chrome/Edge, interacted with ERP Storefront, saved Screenshot & Trace .zip
    const pwResult = smokeDetail.results.find((r) => r.testCaseCode === 'ERP-PW-STOREFRONT-01');
    const pwTrace = smokeDetail.evidence.find((e) => e.evidenceType === 'PLAYWRIGHT_TRACE');
    const pwShot = smokeDetail.evidence.find((e) => e.evidenceType === 'SCREENSHOT');
    rec('ACC-08', 'Playwright Runner drove real browser & produced Screenshot + .zip Trace',
      pwResult?.status === 'PASS' && Boolean(pwTrace) && Boolean(pwShot),
      { actual: pwResult?.actual, traceFile: pwTrace?.fileName, traceBytes: pwTrace?.sizeBytes, screenshotFile: pwShot?.fileName });

    // Copy Playwright trace to QA/reports for easy access deliverable
    if (pwTrace) {
      const traceSrc = path.join(WORKSPACE_ROOT, 'QA/artifacts', pwTrace.storageRef);
      if (fs.existsSync(traceSrc)) {
        fs.copyFileSync(traceSrc, path.join(WORKSPACE_ROOT, 'QA/reports/erp_storefront_playwright_trace.zip'));
      }
    }

    // ACC-09: SQL Runner executed real Read-Only SQL assertion against protected shared SQL
    const sqlResult = smokeDetail.results.find((r) => r.testCaseCode === 'ERP-DB-GL-BAL-001');
    rec('ACC-09', 'SQL Runner executed real SQL assertion against protected shared SQL',
      sqlResult?.status === 'PASS',
      sqlResult);

    // ACC-16 + ACC-11 + ACC-12: Full System Audit / Chained OrderToCash Business Scenario + Security RLS + AI Exploratory Agent
    const o2cRes = await apiCall('POST', '/api/qa/autonomous/start', {
      body: { mode: 'MODULE_AUDIT', suiteCode: 'OrderToCash', executeSynchronously: true },
    });
    const o2cRun = o2cRes.body?.data?.run;
    const o2cDetail = (await apiCall('GET', `/api/qa/runs/${o2cRun.testRunId}`)).body?.data;
    const bizRes = o2cDetail.results.find((r) => r.testCaseCode === 'ERP-BIZ-O2C-001');
    const sqlBizEv = o2cDetail.evidence.find((e) => e.evidenceType === 'SQL_BUSINESS_EVIDENCE');
    if (sqlBizEv) {
      const src = path.join(WORKSPACE_ROOT, 'QA/artifacts', sqlBizEv.storageRef);
      if (fs.existsSync(src)) fs.copyFileSync(src, path.join(WORKSPACE_ROOT, 'QA/reports/o2c_chained_sql_business_evidence.json'));
    }

    // Also execute AI Tester Agent (AUTONOMOUS_EXPLORATORY 9-step cycle)
    const aiRes = await apiCall('POST', '/api/qa/autonomous/start', {
      body: { mode: 'AUTONOMOUS_EXPLORATORY', executeSynchronously: true },
    });
    const aiRun = aiRes.body?.data?.run;
    const aiDetail = (await apiCall('GET', `/api/qa/runs/${aiRun.testRunId}`)).body?.data;

    const defects = (await apiCall('GET', '/api/qa/defects')).body?.data || [];
    rec('ACC-11-12-16', 'Chained O2C Business Scenario & AI Agent executed, produced SQL evidence & Defect Candidates',
      Boolean(bizRes && sqlBizEv && aiRun?.state === 'COMPLETED' && defects.length >= 1),
      {
        o2cStatus: bizRes?.status,
        o2cActual: bizRes?.actual,
        sqlBizEvidence: sqlBizEv?.fileName,
        aiRunCode: aiRun?.runCode,
        aiActual: aiDetail?.results?.[0]?.actual,
        defectCount: defects.length,
        sampleDefects: defects.slice(0, 3).map((d) => ({ code: d.defectCode, severity: d.severity, title: d.title })),
      });

    // ACC-10: Verify SSE stream + Live Execution snapshot + Capture REAL Playwright Screenshot of Live QA Dashboard!
    const liveSnap = (await apiCall('GET', '/api/qa/execution/live')).body?.data;
    let sseReceived = false;
    const sseAbort = new AbortController();
    setTimeout(() => sseAbort.abort(), 2000);
    try {
      const sseResp = await fetch(`${QA_API_URL}/api/qa/stream/events`, { signal: sseAbort.signal });
      const reader = sseResp.body.getReader();
      const { value } = await reader.read();
      const chunkText = new TextDecoder().decode(value || new Uint8Array());
      sseReceived = chunkText.includes('event: state') && chunkText.includes('data:');
    } catch { /* aborted after read */ }

    const dashCapture = await runNodeScript(PW_RUNNER_SCRIPT, [
      '--url', `http://127.0.0.1:${QA_UI_PORT}/`,
      '--scenario', 'qa-dashboard-capture',
      '--headless', 'true',
      '--artifactDir', path.join(WORKSPACE_ROOT, 'QA/reports'),
      '--runId', 'live',
      '--caseCode', 'DASHBOARD',
    ]);
    const generatedDashShot = path.join(WORKSPACE_ROOT, 'QA/reports/pw_screenshot_live_DASHBOARD.png');
    if (fs.existsSync(generatedDashShot)) {
      fs.copyFileSync(generatedDashShot, DASHBOARD_SHOT_PATH);
    }
    rec('ACC-10', 'Dashboard receives real SSE progress/logs & captured live UI screenshot',
      Boolean(sseReceived && (liveSnap?.logs?.length || 0) >= 5 && fs.existsSync(DASHBOARD_SHOT_PATH)),
      { sseReceived, liveLogsCount: liveSnap?.logs?.length, dashboardScreenshot: fs.existsSync(DASHBOARD_SHOT_PATH) ? DASHBOARD_SHOT_PATH : null });

    // ACC-13: Report accurately reflects execution results
    const repRes = await apiCall('GET', '/api/qa/report/summary');
    const rep = repRes.body?.data;
    rec('ACC-13', 'Report accurately reflects real execution & defect totals',
      Boolean(rep?.totals?.runs >= 3 && rep?.totals?.passed >= 75 && rep?.totals?.defectsOpen >= 1),
      rep?.totals);

    // ACC-14: Cancel, Pause, Resume, Emergency Stop work
    await apiCall('POST', '/api/qa/control/pause');
    const pausedLive = (await apiCall('GET', '/api/qa/execution/live')).body?.data;
    const cancelTrig = await apiCall('POST', '/api/qa/autonomous/start', { body: { mode: 'REGRESSION', executeSynchronously: false } });
    const cancelId = cancelTrig.body?.data?.run?.testRunId;
    const cancelRes = await apiCall('POST', `/api/qa/runs/${cancelId}/cancel`);
    await apiCall('POST', '/api/qa/control/resume');
    rec('ACC-14', 'Pause, Cancel & Resume controls operate cleanly',
      pausedLive?.state?.idleReason === 'EXECUTION_PAUSED' && cancelRes.body?.data?.state === 'CANCELLED',
      { pausedReason: pausedLive?.state?.idleReason, cancelledState: cancelRes.body?.data?.state });

    // ACC-17: EnvironmentGuard blocks destructive test on PROTECTED-SHARED-READONLY
    const envs = (await apiCall('GET', '/api/qa/environments')).body?.data || [];
    const adminEnv = envs.find((e) => e.envCode === 'PROTECTED-SHARED-READONLY');
    const destCase = (await apiCall('POST', '/api/qa/cases', {
      body: {
        caseCode: 'ERP-DESTRUCTIVE-ACC17',
        title: 'Destructive guard test',
        moduleName: 'DATABASE',
        requirementCode: 'SAFE-17',
        testType: 'DESTRUCTIVE',
        priority: 'P0',
        riskLevel: 'CRITICAL',
        adapterKey: 'financial-oracle',
        adapterConfig: { rule: 'journal-balance', linesJson: '[]' },
        expectedOutcome: 'Blocked by EnvironmentGuard',
      },
    })).body?.data;
    const guardRun = (await apiCall('POST', '/api/qa/runs', {
      body: { environmentId: adminEnv.environmentId, testCaseIds: [destCase.testCaseId], executeSynchronously: true },
    })).body?.data;
    rec('ACC-17', 'EnvironmentGuard blocks destructive test on PROTECTED-SHARED-READONLY',
      guardRun?.run?.blockedCount === 1 && guardRun?.results?.[0]?.status === 'BLOCKED',
      { blockedCount: guardRun?.run?.blockedCount, reason: guardRun?.results?.[0]?.actual });

    // ACC-18: Honest blocker reason when runner (k6) is not installed
    const allCases = (await apiCall('GET', '/api/qa/cases')).body?.data || [];
    const localEnv = envs.find((e) => e.envCode === 'LOCAL-QA-ISOLATED');
    const k6Case = allCases.find((c) => c.caseCode === 'ERP-PERF-K6-001');
    const k6Run = (await apiCall('POST', '/api/qa/runs', {
      body: { environmentId: localEnv.environmentId, testCaseIds: [k6Case.testCaseId], executeSynchronously: true },
    })).body?.data;
    rec('ACC-18', 'System honestly reports BLOCKED reason when runner (k6) is not installed',
      k6Run?.results?.[0]?.status === 'BLOCKED' && String(k6Run?.results?.[0]?.actual || '').includes('k6'),
      { status: k6Run?.results?.[0]?.status, reason: k6Run?.results?.[0]?.actual });

    // ACC-15: Worker restart preserves state & recovers interrupted RUNNING run
    const runsBeforeRestart = (await apiCall('GET', '/api/qa/runs')).body?.data?.length || 0;
    qaProc.kill('SIGTERM');
    await sleep(1000);
    // Inject an interrupted RUNNING run into qa-state.json to test crash recovery
    const stObj = JSON.parse(fs.readFileSync(statePath, 'utf8'));
    const finCase = stObj.TestCases.find((c) => c.CaseCode === 'ERP-FIN-GL-001');
    const recRunId = 'd9000000-0000-0000-0000-000000000015';
    stObj.TestRuns.push({
      TestRunId: recRunId,
      RunCode: 'CRASH-RECOVERY-TEST',
      TestCaseIds: [finCase.TestCaseId],
      EnvironmentId: localEnv.environmentId,
      EnvironmentCode: localEnv.envCode,
      State: 3, // RUNNING
      ExecutionMode: 'RECOVERY_TEST',
      CurrentPhase: 'EXECUTING',
      AttemptNo: 1,
      CommitHash: 'crash-sim',
      CorrelationId: 'QA-CRASH-15',
      TriggeredBy: 'crash-sim',
      CreatedAtUtc: new Date().toISOString(),
    });
    fs.writeFileSync(statePath, JSON.stringify(stObj, null, 2), 'utf8');

    qaProc = spawnQaApi(false);
    await waitForUrl(`${QA_API_URL}/health`, 20000);
    const recoveredDetail = await waitRunTerminal(recRunId, 30000);
    const runsAfterRestart = (await apiCall('GET', '/api/qa/runs')).body?.data?.length || 0;
    rec('ACC-15', 'Worker restart preserves state & automatically recovers interrupted run',
      runsAfterRestart >= runsBeforeRestart + 1 && recoveredDetail.run.state === 'COMPLETED' && recoveredDetail.run.passedCount === 1,
      { runsBeforeRestart, runsAfterRestart, recoveredState: recoveredDetail.run.state, recoveredAttempt: recoveredDetail.run.attemptNo });

    const passed = checks.filter((c) => c.status === 'PASS').length;
    const summaryReport = {
      executedAtUtc: new Date().toISOString(),
      summary: { total: checks.length, passed, failed: checks.length - passed },
      checks,
    };
    fs.writeFileSync(REPORT_PATH, JSON.stringify(summaryReport, null, 2), 'utf8');
    console.log('\nFINAL SUMMARY:', JSON.stringify(summaryReport.summary));
    if (passed !== checks.length) process.exitCode = 1;
  } finally {
    if (uiServer) uiServer.close();
    for (const p of children) {
      try { p.kill('SIGTERM'); } catch {}
    }
    await sleep(600);
    for (const p of children) {
      try { if (!p.killed) p.kill('SIGKILL'); } catch {}
    }
  }
}

main().catch((err) => {
  console.error('AUTONOMOUS VERIFICATION ERROR:', err);
  process.exit(1);
});
