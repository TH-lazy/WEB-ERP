/**
 * ERP ELITE V6.2 — QA Automated 16-Port UI/UX, PWA, Security Headers & Route Isolation Audit
 * Uses Node HTTP probes + Playwright Chromium (if installed) against static WEB/dist via multi-port-web-server.mjs.
 * ZERO database writes, ZERO production code mutations.
 *
 * Run: node QA/automation/e2e/playwright-16ports-audit.mjs
 */

import { spawn } from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const ROOT = path.resolve(__dirname, '..', '..', '..');
const REPORTS_DIR = path.resolve(ROOT, 'QA', 'reports');
const SCREENSHOTS_DIR = path.resolve(REPORTS_DIR, 'screenshots');

fs.mkdirSync(SCREENSHOTS_DIR, { recursive: true });

const TEST_RUN_ID = `QA-E2E-${new Date().toISOString().replace(/[:.]/g, '-')}`;

const STORES = [
  { code: 'STORE-MOBILE',    shopPort: 5001, adminPort: 6001, authMode: 'ECOSYSTEM_SSO' },
  { code: 'STORE-PC',        shopPort: 5002, adminPort: 6002, authMode: 'ECOSYSTEM_SSO' },
  { code: 'STORE-APPLIANCE', shopPort: 5003, adminPort: 6003, authMode: 'ECOSYSTEM_SSO' },
  { code: 'STORE-FASHION',   shopPort: 5004, adminPort: 6004, authMode: 'ISOLATED' },
  { code: 'STORE-FOOTWEAR',  shopPort: 5005, adminPort: 6005, authMode: 'ISOLATED' },
  { code: 'STORE-JEWELRY',   shopPort: 5006, adminPort: 6006, authMode: 'ISOLATED' },
  { code: 'STORE-BEAUTY',    shopPort: 5007, adminPort: 6007, authMode: 'ISOLATED' },
  { code: 'STORE-FNB',       shopPort: 5008, adminPort: 6008, authMode: 'ISOLATED' },
];

const results = {
  testRunId: TEST_RUN_ID,
  executedAtUtc: new Date().toISOString(),
  checks: [],
  findings: [],
  screenshots: [],
};

function record(id, name, status, detail = '') {
  results.checks.push({ id, name, status, detail });
  console.log(`[${status}] ${id} — ${name}${detail ? ' | ' + detail : ''}`);
}

async function waitForPort(url, timeoutMs = 10000) {
  const start = Date.now();
  while (Date.now() - start < timeoutMs) {
    try {
      const res = await fetch(url);
      if (res.ok) return true;
    } catch { /* retry */ }
    await new Promise((r) => setTimeout(r, 250));
  }
  return false;
}

async function runAudit() {
  const serverProc = spawn(process.execPath, [path.join(ROOT, 'scripts', 'multi-port-web-server.mjs')], {
    cwd: ROOT,
    stdio: ['ignore', 'pipe', 'pipe'],
  });

  let serverStderr = '';
  serverProc.stderr.on('data', (chunk) => { serverStderr += chunk.toString(); });

  try {
    const ready = await waitForPort('http://127.0.0.1:5001/__store_info', 12000);
    if (!ready) {
      record('WEB-BOOT', 'Start 16-port SPA server', 'FAIL', `Server did not bind :5001 within 12s. Stderr: ${serverStderr}`);
      return;
    }
    record('WEB-BOOT', 'Start 16-port SPA server (WEB/dist)', 'PASS', 'All 16 ports initialized');

    // 1. Verify all 16 ports metadata, headers, PWA manifest & service worker
    let missingSecurityHeadersPorts = 0;
    for (const s of STORES) {
      for (const [port, expectedRole] of [[s.shopPort, 'STOREFRONT'], [s.adminPort, 'ADMIN']]) {
        const res = await fetch(`http://127.0.0.1:${port}/__store_info`);
        const info = await res.json();
        const ok = res.status === 200 && info.code === s.code && info.portalRole === expectedRole;
        record(`PORT-${port}`, `Verify /__store_info on :${port} (${s.code} ${expectedRole})`, ok ? 'PASS' : 'FAIL', `code=${info.code}, role=${info.portalRole}`);

        const htmlRes = await fetch(`http://127.0.0.1:${port}/`);
        const hasXfo = htmlRes.headers.has('x-frame-options');
        const hasXcto = htmlRes.headers.has('x-content-type-options');
        const hasCsp = htmlRes.headers.has('content-security-policy');
        if (!hasXfo || !hasXcto || !hasCsp) missingSecurityHeadersPorts++;
      }
    }

    if (missingSecurityHeadersPorts > 0) {
      record('SEC-HDR-16PORTS', 'Check OWASP security headers on 16-port SPA server', 'FAIL', `Missing X-Frame-Options/X-Content-Type-Options/CSP on ${missingSecurityHeadersPorts}/16 ports (BUG-WEB-02)`);
      results.findings.push({
        bugId: 'BUG-WEB-02',
        detail: `multi-port-web-server.mjs serves ${missingSecurityHeadersPorts}/16 ports without X-Frame-Options, X-Content-Type-Options, or CSP headers.`,
      });
    } else {
      record('SEC-HDR-16PORTS', 'Check OWASP security headers on 16-port SPA server', 'PASS');
    }

    // 2. Verify PWA Manifest & Service Worker on Admin port :6001
    const manRes = await fetch('http://127.0.0.1:6001/manifest.webmanifest');
    const manJson = await manRes.json().catch(() => null);
    record('PWA-MANIFEST', 'Verify /manifest.webmanifest served & valid JSON', (manRes.ok && manJson?.start_url === '/admin/handheld') ? 'PASS' : 'FAIL', `status=${manRes.status}, start_url=${manJson?.start_url}`);

    const swRes = await fetch('http://127.0.0.1:6001/sw.js');
    const swText = await swRes.text();
    record('PWA-SW', 'Verify /sw.js Service Worker served', (swRes.ok && swText.includes('erp-elite-pwa')) ? 'PASS' : 'FAIL', `status=${swRes.status}, bytes=${swText.length}`);

    // 3. Real Browser E2E via Playwright (if playwright package is resolvable)
    let playwright = null;
    try {
      playwright = await import('playwright');
    } catch {
      // Try global npm cache / npx fallback info
      record('PW-BROWSER', 'Load Playwright Chromium module', 'BLOCKED', 'Playwright package is not installed in local node_modules; HTTP/PWA/header checks ran via native fetch.');
    }

    if (playwright?.chromium) {
      const browser = await playwright.chromium.launch({ headless: true });
      try {
        // Test Storefront :5001 (Mobile), :5006 (Jewelry), :5008 (F&B) and Admin :6001, :6006
        const targets = [
          { port: 5001, url: 'http://localhost:5001/', name: 'storefront_5001_mobile', expectAdminBlocked: true },
          { port: 5006, url: 'http://localhost:5006/', name: 'storefront_5006_jewelry', expectAdminBlocked: true },
          { port: 5008, url: 'http://localhost:5008/', name: 'storefront_5008_fnb', expectAdminBlocked: true },
          { port: 6001, url: 'http://localhost:6001/admin/login', name: 'admin_6001_login', expectAdminBlocked: false },
          { port: 6006, url: 'http://localhost:6006/admin/login', name: 'admin_6006_login', expectAdminBlocked: false },
        ];

        for (const t of targets) {
          const context = await browser.newContext({ viewport: { width: 1440, height: 900 } });
          const page = await context.newPage();
          const pageErrors = [];
          page.on('pageerror', (err) => pageErrors.push(err.message));

          await page.goto(t.url, { waitUntil: 'domcontentloaded', timeout: 15000 });
          await page.waitForTimeout(800);

          const shotPath = path.join(SCREENSHOTS_DIR, `${t.name}_desktop.png`);
          await page.screenshot({ path: shotPath, fullPage: false });
          results.screenshots.push(path.relative(ROOT, shotPath));

          const overflow = await page.evaluate(() => document.documentElement.scrollWidth > window.innerWidth + 2);
          record(`UI-${t.name}`, `Render ${t.url} (1440x900)`, pageErrors.length === 0 ? 'PASS' : 'FAIL', `pageErrors=${pageErrors.length}, horizOverflow=${overflow}`);

          if (t.expectAdminBlocked) {
            await page.goto(`http://localhost:${t.port}/admin/dashboard`, { waitUntil: 'domcontentloaded', timeout: 10000 });
            await page.waitForTimeout(400);
            const finalPath = new URL(page.url()).pathname;
            record(`UI-GUARD-${t.port}`, `Storefront :${t.port} redirects /admin/dashboard -> /`, finalPath === '/' ? 'PASS' : 'FAIL', `finalPath=${finalPath}`);
          }
          await context.close();
        }
      } finally {
        await browser.close();
      }
    }

    // 4. Safely reproduce BUG-WEB-01 (Remote DoS via malformed URI /%E0%A4%A) LAST before teardown!
    let serverExited = false;
    serverProc.once('exit', () => { serverExited = true; });
    try {
      await fetch('http://127.0.0.1:5001/%E0%A4%A');
    } catch {
      // Expected socket reset when unhandled URIError crashes the Node process
    }
    await new Promise((r) => setTimeout(r, 600));
    if (serverExited) {
      record('SEC-DOS-URI', 'Reproduce BUG-WEB-01: Malformed URI /%E0%A4%A crashes all 16 web ports', 'FAIL', 'CONFIRMED: Unhandled URIError in decodeURIComponent crashed entire 16-port Node server!');
      results.findings.push({
        bugId: 'BUG-WEB-01',
        detail: 'GET /%E0%A4%A triggered unhandled URIError in scripts/multi-port-web-server.mjs L65, terminating all 16 web servers simultaneously.',
      });
    } else {
      record('SEC-DOS-URI', 'Check malformed URI /%E0%A4%A resilience', 'PASS', 'Server stayed alive');
    }
  } finally {
    if (!serverProc.killed) {
      serverProc.kill('SIGTERM');
    }
    fs.writeFileSync(
      path.join(REPORTS_DIR, 'web_16ports_audit_report.json'),
      JSON.stringify(results, null, 2),
      'utf8'
    );
    console.log(`Saved JSON report to QA/reports/web_16ports_audit_report.json`);
  }
}

runAudit().catch((err) => {
  console.error('Audit script fatal error:', err);
  process.exitCode = 1;
});
