/**
 * ERP ELITE V4.4 — Automated E2E Smoke Verification Script (16 Ports + Multi-Store Isolation + Ecosystem SSO)
 * Usage:
 *   1) Start stack: .\scripts\start-all-dev.ps1 -MultiPort
 *   2) Run: node tests/e2e/multi-store.spec.mjs
 */

const GATEWAY = process.env.ERP_GATEWAY_URL || 'http://localhost:5100';

async function expectOk(name, fn) {
  try {
    await fn();
    console.log(`[PASS] ${name}`);
  } catch (err) {
    console.error(`[FAIL] ${name}: ${err.message}`);
    process.exitCode = 1;
  }
}

async function fetchJson(url, opts = {}) {
  const res = await fetch(url, opts);
  const body = await res.json().catch(() => ({}));
  return { status: res.status, body };
}

async function main() {
  // 1. Gateway health + Prometheus metrics
  await expectOk('Gateway /health & /metrics available', async () => {
    const h = await fetchJson(`${GATEWAY}/health`);
    if (h.status !== 200) throw new Error(`Expected 200, got ${h.status}`);
    const m = await fetch(`${GATEWAY}/metrics`);
    const txt = await m.text();
    if (!txt.includes('erp_http_requests_total')) throw new Error('Missing Prometheus metric');
  });

  // 2. Single-Industry Catalog Isolation: search "nước" in ELITE Mobile -> 0; in ELITE F&B -> >0
  await expectOk('Catalog Isolation: search "nước" in STORE-MOBILE returns 0', async () => {
    const { body } = await fetchJson(
      `${GATEWAY}/api/products/paged?organizationId=70000000-0000-0000-0000-000000000001&industryCode=IND-MOBILE&search=${encodeURIComponent('nước')}`
    );
    const total = body?.data?.totalCount ?? -1;
    if (total !== 0) throw new Error(`Expected 0 mobile products for "nước", got ${total}`);
  });

  await expectOk('Catalog Isolation: search "nước" in STORE-FNB returns > 0', async () => {
    const { body } = await fetchJson(
      `${GATEWAY}/api/products/paged?organizationId=70000000-0000-0000-0000-000000000008&industryCode=IND-FNB&search=${encodeURIComponent('nước')}`
    );
    const total = body?.data?.totalCount ?? 0;
    if (total <= 0) throw new Error(`Expected >0 F&B products for "nước", got ${total}`);
  });

  // 3. Multi-Port SPA Server headers check (:5001 STOREFRONT vs :6001 ADMIN)
  await expectOk('Multi-Port Web Server serves :5001 (STOREFRONT) and :6001 (ADMIN)', async () => {
    const rShop = await fetch('http://127.0.0.1:5001/__store_info');
    const jShop = await rShop.json();
    if (jShop.code !== 'STORE-MOBILE' || jShop.portalRole !== 'STOREFRONT') throw new Error('Port 5001 mismatch');

    const rAdmin = await fetch('http://127.0.0.1:6001/__store_info');
    const jAdmin = await rAdmin.json();
    if (jAdmin.code !== 'STORE-MOBILE' || jAdmin.portalRole !== 'ADMIN') throw new Error('Port 6001 mismatch');
  });
}

main();
