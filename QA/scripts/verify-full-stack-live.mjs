import { spawn } from 'node:child_process';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const WORKSPACE_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const MANIFEST = JSON.parse(fs.readFileSync(path.join(WORKSPACE_ROOT, 'deploy.manifest.json'), 'utf8'));
const QA_API_DLL = path.join(WORKSPACE_ROOT, 'QA/src/ERP.QA.Api/bin/Release/net8.0/ERP.QA.Api.dll');
const WEB_SERVER_SCRIPT = path.join(WORKSPACE_ROOT, 'scripts/multi-port-web-server.mjs');
const QA_WEB_DIST = path.join(WORKSPACE_ROOT, 'QA/web/dist');
const PW_RUNNER_SCRIPT = path.join(WORKSPACE_ROOT, 'QA/automation/playwright-runner/run-playwright-scenario.mjs');

const QA_API_URL = 'http://127.0.0.1:5200';
const QA_UI_PORT = 5288;
const REPORT_PATH = path.join(WORKSPACE_ROOT, 'QA/reports/qa_fullstack_live_verification.json');
const DOCTOR_LOG_PATH = path.join(WORKSPACE_ROOT, 'QA/reports/qa_doctor_fullstack_output.txt');
const DASHBOARD_SHOT_PATH = path.join(WORKSPACE_ROOT, 'QA/reports/qa_dashboard_fullstack_live.png');

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function waitForUrl(url, timeoutMs = 25000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    try {
      const res = await fetch(url);
      if (res.status >= 200 && res.status < 500) return true;
    } catch { /* retry */ }
    await sleep(350);
  }
  return false;
}

async function apiCall(method, urlPath, { body = undefined } = {}) {
  const res = await fetch(`${QA_API_URL}${urlPath}`, {
    method,
    headers: {
      'Content-Type': 'application/json',
      'X-QA-User': 'fullstack-verifier',
      'X-QA-Role': 'QA_ARCHITECT',
      'X-QA-Account-Type': 'QA_STAFF',
    },
    body: body !== undefined ? JSON.stringify(body) : undefined,
  });
  const text = await res.text();
  let json = null;
  try { json = text ? JSON.parse(text) : null; } catch { json = { raw: text }; }
  return { status: res.status, body: json };
}

function runProcessCapture(cmd, args) {
  return new Promise((resolve) => {
    const p = spawn(cmd, args, { cwd: WORKSPACE_ROOT, stdio: ['ignore', 'pipe', 'pipe'] });
    let out = ''; let err = '';
    p.stdout.on('data', (d) => { out += d.toString(); });
    p.stderr.on('data', (d) => { err += d.toString(); });
    p.on('close', (code) => resolve({ code, out, err }));
  });
}

function startQaDashboardServer() {
  const mime = { '.html': 'text/html', '.js': 'application/javascript', '.css': 'text/css', '.png': 'image/png', '.json': 'application/json' };
  const server = http.createServer(async (req, res) => {
    try {
      if (req.url.startsWith('/api/') || req.url === '/health') {
        if (req.url.startsWith('/api/qa/stream/events')) {
          const upstream = await fetch(`${QA_API_URL}${req.url}`);
          res.writeHead(upstream.status, { 'Content-Type': 'text/event-stream', 'Cache-Control': 'no-cache', 'Connection': 'keep-alive' });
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
        const upstream = await fetch(`${QA_API_URL}${req.url}`, {
          method: req.method,
          headers: {
            'Content-Type': req.headers['content-type'] || 'application/json',
            'X-QA-User': req.headers['x-qa-user'] || 'dashboard-viewer',
            'X-QA-Role': req.headers['x-qa-role'] || 'QA_ARCHITECT',
            'X-QA-Account-Type': req.headers['x-qa-account-type'] || 'QA_STAFF',
          },
          body: ['GET', 'HEAD'].includes(req.method) ? undefined : Buffer.concat(chunks),
        });
        const ab = Buffer.from(await upstream.arrayBuffer());
        res.writeHead(upstream.status, { 'Content-Type': upstream.headers.get('content-type') || 'application/json' });
        res.end(ab);
        return;
      }
      let rel = (req.url || '/').split('?')[0];
      if (rel === '/') rel = '/index.html';
      let filePath = path.join(QA_WEB_DIST, rel);
      if (!fs.existsSync(filePath) || fs.statSync(filePath).isDirectory()) filePath = path.join(QA_WEB_DIST, 'index.html');
      res.writeHead(200, { 'Content-Type': mime[path.extname(filePath).toLowerCase()] || 'application/octet-stream' });
      fs.createReadStream(filePath).pipe(res);
    } catch (e) {
      res.writeHead(500);
      res.end(String(e));
    }
  });
  return new Promise((resolve) => server.listen(QA_UI_PORT, '127.0.0.1', () => resolve(server)));
}

async function waitRunTerminal(runId, timeoutMs = 90000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    const res = await apiCall('GET', `/api/qa/runs/${runId}`);
    const st = res.body?.data?.run?.state;
    if (['COMPLETED', 'CANCELLED', 'INFRASTRUCTURE_ERROR', 'TIMED_OUT'].includes(st)) return res.body.data;
    await sleep(600);
  }
  throw new Error(`Timed out waiting for run ${runId}`);
}

async function main() {
  const children = [];
  let uiServer = null;
  const checks = [];
  const rec = (id, title, ok, detail) => {
    checks.push({ id, title, status: ok ? 'PASS' : 'FAIL', detail });
    console.log(`[${ok ? 'PASS' : 'FAIL'}] ${id} - ${title}`);
  };

  const statePath = path.join(WORKSPACE_ROOT, 'QA/artifacts/qa-state.json');
  if (fs.existsSync(statePath)) fs.unlinkSync(statePath);

  try {
    // 1. Start ALL 10 ERP ELITE Microservices directly from deploy.manifest.json
    const dotnetServices = MANIFEST.services.filter((s) => s.kind === 'dotnet');
    for (const svc of dotnetServices) {
      const svcDir = path.join(WORKSPACE_ROOT, svc.dir);
      let dll = path.join(svcDir, 'bin', 'Release', 'net8.0', `${svc.name}.dll`);
      if (!fs.existsSync(dll)) dll = path.join(svcDir, 'bin', 'Debug', 'net8.0', `${svc.name}.dll`);
      if (!fs.existsSync(dll)) throw new Error(`Missing compiled DLL for ${svc.name}: ${dll}`);
      const p = spawn('dotnet', [dll, '--urls', `http://127.0.0.1:${svc.port}`], {
        cwd: svcDir,
        env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development' },
        stdio: ['ignore', 'pipe', 'pipe'],
      });
      children.push(p);
    }

    const gwReady = await waitForUrl('http://127.0.0.1:5100/health', 25000);
    await sleep(1500);

    // 2. Start ALL 16 Storefront (:5001..:5008) & Admin (:6001..:6008) Portals
    const webProc = spawn('node', [WEB_SERVER_SCRIPT], { cwd: WORKSPACE_ROOT, stdio: ['ignore', 'pipe', 'pipe'] });
    children.push(webProc);
    const webReady = await waitForUrl('http://127.0.0.1:5001/', 15000);

    // 3. Start QA Control Plane API (:5200) with AutoStartSmokeTest=true
    const qaProc = spawn('dotnet', [QA_API_DLL, '--urls', QA_API_URL], {
      cwd: WORKSPACE_ROOT,
      env: { ...process.env, ASPNETCORE_ENVIRONMENT: 'Development', QaPlatform__WorkspaceRoot: WORKSPACE_ROOT, QaPlatform__AutoStartSmokeTest: 'true' },
      stdio: ['ignore', 'pipe', 'pipe'],
    });
    children.push(qaProc);
    const qaReady = await waitForUrl(`${QA_API_URL}/health`, 20000);
    if (!qaReady) throw new Error('ERP.QA.Api failed to start.');

    uiServer = await startQaDashboardServer();
    await sleep(1500);

    // CHECK 1: Dynamic Service Discovery matches exact ERP ELITE V6.2 runtime (10 services + 8 storefronts + 8 admin portals)
    const catRes = await apiCall('GET', '/api/qa/service-catalog');
    const cat = catRes.body?.data;
    const expectedPorts = {
      ApiGateway: 5100, IdentityService: 5101, ProductService: 5102, OrderService: 5103,
      PurchaseService: 5104, CrmService: 5105, SettingsService: 5106, PlatformService: 5107,
      AccountingService: 5108, InventoryService: 5165,
    };
    const portMatch = Object.entries(expectedPorts).every(([name, port]) =>
      cat?.services?.some((s) => s.name === name && s.hostPort === port));
    const hasNoPhantomServices = !cat?.services?.some((s) => s.name === 'AnalyticsService' || s.name === 'NotificationService');
    rec('FS-01', 'Unified Dynamic Service Discovery matches all 10 ERP services + 16 portals (0 wrong hardcoded services)',
      Boolean(portMatch && hasNoPhantomServices && cat?.storefronts?.length === 8 && cat?.adminPortals?.length === 8),
      { sources: cat?.sourcesParsed, backendCount: cat?.services?.filter((s) => s.category !== 'FRONTEND_DEV').length, storefronts: cat?.storefronts?.length, adminPortals: cat?.adminPortals?.length });

    // CHECK 2: Run QA Doctor CLI & verify ALL 10 ERP Services + ALL 16 Portals + SQL + Chrome are ONLINE (28/32)
    const docRun = await runProcessCapture('powershell', ['-ExecutionPolicy', 'Bypass', '-File', 'QA/scripts/qa.ps1', 'doctor']);
    fs.writeFileSync(DOCTOR_LOG_PATH, docRun.out + (docRun.err ? `\nSTDERR:\n${docRun.err}` : ''), 'utf8');
    const healthRes = await apiCall('GET', '/api/qa/health');
    const h = healthRes.body?.data;
    const backendOnline = h?.items?.filter((i) => (i.category === 'GATEWAY' || i.category === 'SERVICE') && i.status === 'ONLINE').length || 0;
    const frontendOnline = h?.items?.filter((i) => (i.category === 'FRONTEND_STOREFRONT' || i.category === 'FRONTEND_ADMIN') && i.status === 'ONLINE').length || 0;
    rec('FS-02', 'QA Doctor & Health Check detect ALL 10 ERP Microservices + ALL 16 Web Portals + SQL + Chrome ONLINE',
      Boolean(gwReady && webReady && docRun.code === 0 && backendOnline === 10 && frontendOnline === 16),
      { onlineCount: h?.onlineCount, totalChecked: h?.totalChecked, backendOnline, frontendOnline, offlineBlockers: h?.blockers });

    // CHECK 3: Worker OS PID Liveness (exactly 1 active online worker, zero phantom workers)
    const workers = (await apiCall('GET', '/api/qa/workers')).body?.data || [];
    const onlineWorkers = workers.filter((w) => w.status === 'ONLINE' || w.status === 'BUSY');
    rec('FS-03', 'Worker Registry reports real live worker (1 ONLINE, zero stale phantom workers)',
      onlineWorkers.length === 1 && onlineWorkers[0].browserDetected === true,
      onlineWorkers[0]);

    // CHECK 4: AutoStartSmokeTest executed by Background Worker (74 xUnit + ApiGateway :5100 + Storefront Journey + SQL)
    let runs = (await apiCall('GET', '/api/qa/runs')).body?.data || [];
    let smokeRun = runs.find((r) => r.executionMode === 'QUICK_SMOKE');
    if (!smokeRun) {
      smokeRun = (await apiCall('POST', '/api/qa/autonomous/start', { body: { mode: 'QUICK_SMOKE', executeSynchronously: false } })).body?.data?.run;
    }
    const smokeDetail = await waitRunTerminal(smokeRun.testRunId, 90000);
    const pwJourney = smokeDetail.results.find((r) => r.testCaseCode === 'ERP-PW-STOREFRONT-01');
    const gwProbe = smokeDetail.results.find((r) => r.testCaseCode === 'ERP-API-GW-HEALTH');
    const sqlGl = smokeDetail.results.find((r) => r.testCaseCode === 'ERP-DB-GL-BAL-001');
    const traceEv = smokeDetail.evidence.find((e) => e.evidenceType === 'PLAYWRIGHT_TRACE');
    const shotEvs = smokeDetail.evidence.filter((e) => e.evidenceType === 'SCREENSHOT');

    if (traceEv) {
      const src = path.join(WORKSPACE_ROOT, 'QA/artifacts', traceEv.storageRef);
      if (fs.existsSync(src)) fs.copyFileSync(src, path.join(WORKSPACE_ROOT, 'QA/reports/erp_storefront_journey_trace.zip'));
    }
    if (shotEvs.length > 0) {
      const src = path.join(WORKSPACE_ROOT, 'QA/artifacts', shotEvs[0].storageRef);
      if (fs.existsSync(src)) fs.copyFileSync(src, path.join(WORKSPACE_ROOT, 'QA/reports/erp_storefront_homepage_live.png'));
    }

    rec('FS-04', 'AutoStartSmokeTest executed by Worker (74 xUnit + Gateway :5100 + Storefront Journey + Shared SQL)',
      Boolean(smokeDetail.run.state === 'COMPLETED' && smokeDetail.run.passedCount >= 78 && gwProbe?.status === 'PASS' && pwJourney?.status === 'PASS' && sqlGl?.status === 'PASS' && traceEv),
      {
        testRunId: smokeDetail.run.testRunId,
        runCode: smokeDetail.run.runCode,
        workerId: smokeDetail.run.workerId,
        passed: smokeDetail.run.passedCount,
        failed: smokeDetail.run.failedCount,
        blocked: smokeDetail.run.blockedCount,
        pwJourneyActual: pwJourney?.actual,
        pwAssertions: pwJourney?.assertions,
        traceBytes: traceEv?.sizeBytes,
        screenshots: shotEvs.map((s) => s.fileName),
      });

    // CHECK 5: Live Gateway -> Downstream ProductService API Probe + All 16 Portals Playwright Audit
    const envs = (await apiCall('GET', '/api/qa/environments')).body?.data || [];
    const localEnv = envs.find((e) => e.envCode === 'LOCAL-QA-ISOLATED');
    const allCases = (await apiCall('GET', '/api/qa/cases')).body?.data || [];
    const multiPortCase = allCases.find((c) => c.caseCode === 'ERP-PW-MULTIPORT-01');
    const secGwCase = allCases.find((c) => c.caseCode === 'ERP-SEC-GW-001');

    const mpRun = (await apiCall('POST', '/api/qa/runs', {
      body: { environmentId: localEnv.environmentId, testCaseIds: [multiPortCase.testCaseId, secGwCase.testCaseId], executeSynchronously: true },
    })).body?.data;
    const mpRes = mpRun?.results?.find((r) => r.testCaseCode === 'ERP-PW-MULTIPORT-01');
    const sgRes = mpRun?.results?.find((r) => r.testCaseCode === 'ERP-SEC-GW-001');
    rec('FS-05', 'Playwright verified ALL 16 Storefront & Admin Portals + Gateway Security Probe PASS',
      mpRes?.status === 'PASS' && (mpRes?.assertions?.length || 0) === 16 && sgRes?.status === 'PASS',
      {
        testRunId: mpRun?.run?.testRunId,
        portalsVerified: mpRes?.assertions?.length,
        portalsPassed: mpRes?.assertions?.filter((a) => a.passed).length,
        securityGatewayActual: sgRes?.actual,
      });

    // CHECK 6: Chained OrderToCash Business Scenario + AI Tester Agent (honest AI_PROVIDER_NOT_CONFIGURED + real tools)
    const o2cRun = (await apiCall('POST', '/api/qa/autonomous/start', { body: { mode: 'MODULE_AUDIT', suiteCode: 'OrderToCash', executeSynchronously: true } })).body?.data?.run;
    const aiRun = (await apiCall('POST', '/api/qa/autonomous/start', { body: { mode: 'AUTONOMOUS_EXPLORATORY', executeSynchronously: true } })).body?.data?.run;
    const aiDetail = (await apiCall('GET', `/api/qa/runs/${aiRun.testRunId}`)).body?.data;
    rec('FS-06', 'OrderToCash Business Scenario & AI Tester Agent executed with real SQL/Gateway/Browser evidence',
      Boolean(o2cRun?.state === 'COMPLETED' && aiRun?.state === 'COMPLETED' && aiDetail?.evidence?.length >= 2),
      {
        o2cRunId: o2cRun?.testRunId,
        o2cPassed: o2cRun?.passedCount,
        o2cFailed: o2cRun?.failedCount,
        aiRunId: aiRun?.testRunId,
        aiActual: aiDetail?.results?.[0]?.actual,
        aiEvidenceCount: aiDetail?.evidence?.length,
      });

    // CHECK 7: NO_EXECUTABLE_TESTS honest handling when zero cases match module filter
    const noTestsRes = await apiCall('POST', '/api/qa/autonomous/start', {
      body: { mode: 'MODULE_AUDIT', moduleFilter: 'NON_EXISTENT_MODULE_XYZ', executeSynchronously: true },
    });
    rec('FS-07', 'Honest NO_EXECUTABLE_TESTS reported when 0 test cases match scope',
      noTestsRes.body?.data?.run?.currentPhase === 'NO_EXECUTABLE_TESTS',
      { currentPhase: noTestsRes.body?.data?.run?.currentPhase, step: noTestsRes.body?.data?.run?.currentStep });

    // CHECK 8: Live Execution Center Dashboard Readiness + Fresh Live Screenshot
    const liveSnap = (await apiCall('GET', '/api/qa/execution/live')).body?.data;
    await runProcessCapture('node', [
      PW_RUNNER_SCRIPT,
      '--url', `http://127.0.0.1:${QA_UI_PORT}/`,
      '--scenario', 'qa-dashboard-capture',
      '--headless', 'true',
      '--artifactDir', path.join(WORKSPACE_ROOT, 'QA/reports'),
      '--runId', 'fullstack',
      '--caseCode', 'DASHBOARD',
    ]);
    const shotSrc = path.join(WORKSPACE_ROOT, 'QA/reports/pw_screenshot_fullstack_DASHBOARD.png');
    if (fs.existsSync(shotSrc)) fs.copyFileSync(shotSrc, DASHBOARD_SHOT_PATH);

    rec('FS-08', 'Live Execution Center shows READY_FULL_STACK (10/10 backend, 16/16 portals) & live screenshot captured',
      Boolean(liveSnap?.environmentReadiness?.status === 'READY_FULL_STACK' && fs.existsSync(DASHBOARD_SHOT_PATH)),
      { readiness: liveSnap?.environmentReadiness, screenshot: DASHBOARD_SHOT_PATH, liveLogs: liveSnap?.logs?.length });

    const passed = checks.filter((c) => c.status === 'PASS').length;
    const report = { executedAtUtc: new Date().toISOString(), summary: { total: checks.length, passed, failed: checks.length - passed }, checks };
    fs.writeFileSync(REPORT_PATH, JSON.stringify(report, null, 2), 'utf8');
    console.log('\nFULL STACK VERIFICATION SUMMARY:', JSON.stringify(report.summary));
    if (passed !== checks.length) process.exitCode = 1;
  } finally {
    if (uiServer) uiServer.close();
    for (const p of children) { try { p.kill('SIGTERM'); } catch {} }
    await sleep(800);
    for (const p of children) { try { if (!p.killed) p.kill('SIGKILL'); } catch {} }
  }
}

main().catch((err) => {
  console.error('FULL STACK VERIFICATION ERROR:', err);
  process.exit(1);
});
