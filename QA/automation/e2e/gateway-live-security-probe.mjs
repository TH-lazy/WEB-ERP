/**
 * ERP ELITE V6.2 — Live ApiGateway Security, Chunked OOM-Bypass & Rate-Limit Probe
 * Starts compiled ApiGateway binary on an isolated test port (:5199), touches ZERO databases,
 * collects real sanitized HTTP Request/Response evidence, and stops the process cleanly.
 */

import { spawn } from 'node:child_process';
import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const ROOT = path.resolve(__dirname, '..', '..', '..');
const REPORTS_DIR = path.resolve(ROOT, 'QA', 'reports');
const TEST_PORT = 5199;
const BASE = `http://127.0.0.1:${TEST_PORT}`;

const report = {
  testRunId: `QA-GW-${new Date().toISOString().replace(/[:.]/g, '-')}`,
  executedAtUtc: new Date().toISOString(),
  target: BASE,
  checks: [],
};

function record(id, name, status, evidence) {
  report.checks.push({ id, name, status, evidence });
  console.log(`[${status}] ${id} — ${name} | ${JSON.stringify(evidence)}`);
}

async function waitReady(timeoutMs = 10000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    try {
      const res = await fetch(`${BASE}/health`);
      if (res.ok) return true;
    } catch { /* retry */ }
    await new Promise((r) => setTimeout(r, 250));
  }
  return false;
}

function sendChunkedBody(urlPath, totalBytes) {
  return new Promise((resolve, reject) => {
    const req = http.request({
      hostname: '127.0.0.1',
      port: TEST_PORT,
      path: urlPath,
      method: 'POST',
      headers: {
        'Content-Type': 'application/octet-stream',
        'Transfer-Encoding': 'chunked',
        'X-Correlation-Id': 'qa-chunked-probe',
      },
    }, (res) => {
      let body = '';
      res.on('data', (d) => { body += d.toString(); });
      res.on('end', () => resolve({ status: res.statusCode, headers: res.headers, body }));
    });
    req.on('error', reject);
    const chunk = Buffer.alloc(1024 * 1024, 0x41); // 1 MB chunk
    const chunks = Math.ceil(totalBytes / chunk.length);
    for (let i = 0; i < chunks; i++) {
      req.write(chunk);
    }
    req.end();
  });
}

async function main() {
  const gwDll = path.join(ROOT, 'API', 'API_GATEWAY', 'ApiGateway', 'bin', 'Release', 'net8.0', 'ApiGateway.dll');
  const gwDir = path.join(ROOT, 'API', 'API_GATEWAY', 'ApiGateway');
  const proc = spawn('dotnet', [gwDll, `--urls=${BASE}`], {
    cwd: gwDir,
    stdio: ['ignore', 'pipe', 'pipe'],
  });

  try {
    const ready = await waitReady(12000);
    if (!ready) {
      record('GW-BOOT', 'Start ApiGateway on isolated :5199', 'FAIL', { error: 'Timeout waiting for /health' });
      return;
    }

    // 1. Health + OWASP Headers + Correlation-Id
    const hRes = await fetch(`${BASE}/health`, { headers: { 'X-Correlation-Id': 'qa-cid-001' } });
    const hJson = await hRes.json();
    const owaspHeaders = {
      'x-content-type-options': hRes.headers.get('x-content-type-options'),
      'x-frame-options': hRes.headers.get('x-frame-options'),
      'referrer-policy': hRes.headers.get('referrer-policy'),
      'permissions-policy': hRes.headers.get('permissions-policy'),
      'x-correlation-id': hRes.headers.get('x-correlation-id'),
    };
    const headersOk =
      owaspHeaders['x-content-type-options'] === 'nosniff' &&
      owaspHeaders['x-frame-options'] === 'DENY' &&
      owaspHeaders['x-correlation-id'] === 'qa-cid-001';
    record('GW-HEALTH', 'GET /health + OWASP Headers + Correlation-Id', hRes.status === 200 && headersOk ? 'PASS' : 'FAIL', {
      status: hRes.status,
      clustersCount: Object.keys(hJson.clusters || {}).length,
      owaspHeaders,
    });

    // 2. Prometheus /metrics
    const mRes = await fetch(`${BASE}/metrics`);
    const mTxt = await mRes.text();
    record('GW-METRICS', 'GET /metrics exposes Prometheus counters', mRes.status === 200 && mTxt.includes('erp_http_requests_total') ? 'PASS' : 'FAIL', {
      status: mRes.status,
      hasMetric: mTxt.includes('erp_http_requests_total'),
    });

    // 3. Internal /events routes blocked with 403
    for (const p of ['/api/events/order-paid', '/api/accounting/events/order-paid', '/api/notifications/events']) {
      const eRes = await fetch(`${BASE}${p}`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{}' });
      const eBody = await eRes.json().catch(() => ({}));
      record(`GW-EVT-${p}`, `Block internal event route ${p}`, eRes.status === 403 && eBody.errorCode === 'ERR_INTERNAL_ROUTE_BLOCKED' ? 'PASS' : 'FAIL', {
        status: eRes.status,
        errorCode: eBody.errorCode,
      });
    }

    // 4. Content-Length > 15MB blocked with 413
    const bigClRes = await new Promise((resolve, reject) => {
      const req = http.request({
        hostname: '127.0.0.1',
        port: TEST_PORT,
        path: '/api/orders',
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'Content-Length': String(16 * 1024 * 1024) },
      }, (res) => {
        let body = '';
        res.on('data', (d) => { body += d.toString(); });
        res.on('end', () => resolve({ status: res.statusCode, body }));
      });
      req.on('error', reject);
      // Do not need to finish sending 16MB once server rejects 413 early, write small chunk then close if needed
      req.write('{}');
      setTimeout(() => req.destroy(), 1500);
    }).catch((err) => ({ status: 0, error: err.message }));
    record('GW-BODY-CL', 'Reject Content-Length > 15MB with HTTP 413', bigClRes.status === 413 ? 'PASS' : 'FAIL', bigClRes);

    // 5. LIVE REPRODUCTION of BUG-GW-01: Transfer-Encoding: chunked (16MB) BYPASSES 15MB limit!
    const chunkedRes = await sendChunkedBody('/api/orders', 16 * 1024 * 1024);
    const bypassed = chunkedRes.status !== 413;
    record('GW-BODY-CHUNKED', 'Reproduce BUG-GW-01: 16MB chunked body bypasses 15MB limit', bypassed ? 'FAIL' : 'PASS', {
      sentBytes: 16 * 1024 * 1024,
      expectedStatus: 413,
      actualStatus: chunkedRes.status,
      responseSnippet: chunkedRes.body.slice(0, 180),
    });

    // 6. Rate limiting on /api/auth/login (limit = 20/min -> 21st+ request must be 429)
    const loginReqs = Array.from({ length: 22 }, () =>
      fetch(`${BASE}/api/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: '{}',
      }).then((r) => r.status)
    );
    const statuses = await Promise.all(loginReqs);
    const count429 = statuses.filter((s) => s === 429).length;
    record('GW-RATELIMIT-LOGIN', 'Rate limit /api/auth/login at 20 req/min with HTTP 429', count429 >= 2 ? 'PASS' : 'FAIL', {
      totalSent: statuses.length,
      count429,
      statuses,
    });

    // 7. V17.0 DEF-V17-005 / IMP-QA-002: Spoofing CF-Connecting-IP & X-Forwarded-For MUST NOT bypass register-customer 5 req/min limit
    const spoofStatuses = [];
    for (let i = 0; i < 7; i++) {
      const r = await fetch(`${BASE}/api/auth/register-customer`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'CF-Connecting-IP': `198.51.100.${50 + i}`,
          'X-Forwarded-For': `203.0.113.${50 + i}`,
        },
        body: '{}',
      });
      spoofStatuses.push(r.status);
    }
    const spoof429 = spoofStatuses.filter((s) => s === 429).length;
    record('GW-V17-IP-SPOOF', 'Block CF-Connecting-IP / X-Forwarded-For rate-limit bypass on /api/auth/register-customer (5 req/min)', spoof429 >= 2 ? 'PASS' : 'FAIL', {
      totalSent: spoofStatuses.length,
      spoof429,
      spoofStatuses,
    });
  } finally {
    if (!proc.killed) proc.kill('SIGTERM');
    fs.writeFileSync(path.join(REPORTS_DIR, 'gateway_live_security_probe.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log('Saved QA/reports/gateway_live_security_probe.json');
  }
}

main().catch((err) => {
  console.error(err);
  process.exitCode = 1;
});
