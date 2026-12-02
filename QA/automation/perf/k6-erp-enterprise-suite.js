/**
 * ERP ELITE V6.2 — Enterprise k6 Performance, Concurrency & Anti-Overselling Suite
 * -------------------------------------------------------------------------------
 * Covers: Smoke, Baseline, Load, Stress, Spike, and True Concurrent Anti-Oversell Reserve/Checkout.
 *
 * SAFETY: Run ONLY against an isolated QA environment (never Production DB).
 * Usage:
 *   k6 run -e ERP_GATEWAY_URL=http://localhost:5100 -e QA_MODE=smoke QA/automation/perf/k6-erp-enterprise-suite.js
 *   k6 run -e ERP_GATEWAY_URL=http://localhost:5100 -e QA_MODE=oversell -e QA_BEARER_TOKEN=<jwt> \
 *          -e QA_VARIANT_REF=<guid> -e QA_WAREHOUSE_REF=HCM-MOBILE QA/automation/perf/k6-erp-enterprise-suite.js
 */

import http from 'k6/http';
import { check, sleep } from 'k6';
import { Counter, Trend } from 'k6/metrics';

const BASE_URL = __ENV.ERP_GATEWAY_URL || 'http://localhost:5100';
const MODE = (__ENV.QA_MODE || 'smoke').toLowerCase();
const TEST_RUN_ID = __ENV.QA_TEST_RUN_ID || `QA-K6-${Date.now()}`;
const ORG_ID = __ENV.QA_ORG_ID || '70000000-0000-0000-0000-000000000001';

const oversellSuccesses = new Counter('erp_oversell_reserve_success');
const oversellRejected = new Counter('erp_oversell_reserve_rejected_400');
const oversellErrors5xx = new Counter('erp_oversell_errors_5xx');
const orderCreateLatency = new Trend('erp_order_create_duration_ms');

const SCENARIOS = {
  smoke: {
    smoke_health_and_catalog: { executor: 'constant-vus', vus: 2, duration: '15s', exec: 'catalogBrowse' },
  },
  baseline: {
    baseline_catalog: { executor: 'constant-vus', vus: 10, duration: '60s', exec: 'catalogBrowse' },
    baseline_health: { executor: 'constant-vus', vus: 2, duration: '60s', exec: 'healthProbe' },
  },
  load: {
    load_catalog: {
      executor: 'ramping-vus',
      startVUs: 5,
      stages: [
        { duration: '1m', target: 30 },
        { duration: '3m', target: 50 },
        { duration: '1m', target: 0 },
      ],
      exec: 'catalogBrowse',
    },
  },
  stress: {
    stress_gateway: {
      executor: 'ramping-vus',
      startVUs: 10,
      stages: [
        { duration: '1m', target: 50 },
        { duration: '2m', target: 120 },
        { duration: '1m', target: 200 },
        { duration: '1m', target: 0 },
      ],
      exec: 'catalogBrowse',
    },
  },
  spike: {
    spike_flash_sale: {
      executor: 'ramping-vus',
      startVUs: 5,
      stages: [
        { duration: '10s', target: 150 },
        { duration: '30s', target: 150 },
        { duration: '10s', target: 5 },
      ],
      exec: 'catalogBrowse',
    },
  },
  oversell: {
    // 50 concurrent buyers competing for limited stock (e.g., QtyAvailable = 5)
    concurrent_checkout_race: {
      executor: 'per-vu-iterations',
      vus: 50,
      iterations: 1,
      maxDuration: '30s',
      exec: 'concurrentOrderRace',
    },
  },
};

export const options = {
  scenarios: SCENARIOS[MODE] || SCENARIOS.smoke,
  // Note: Thresholds are proposed QA baseline targets pending formal SLA sign-off.
  thresholds: {
    http_req_duration: ['p(95)<500', 'p(99)<1200'],
    erp_oversell_errors_5xx: ['count==0'],
  },
};

function commonHeaders() {
  const headers = {
    'Content-Type': 'application/json',
    'X-Organization-Id': ORG_ID,
    'X-Correlation-Id': `${TEST_RUN_ID}-${__VU}-${__ITER}`,
  };
  if (__ENV.QA_BEARER_TOKEN) {
    headers.Authorization = `Bearer ${__ENV.QA_BEARER_TOKEN}`;
  }
  return headers;
}

export function healthProbe() {
  const res = http.get(`${BASE_URL}/health`, { headers: commonHeaders() });
  check(res, { 'health HTTP 200': (r) => r.status === 200 });
  sleep(1);
}

export function catalogBrowse() {
  const res = http.get(
    `${BASE_URL}/api/products/paged?organizationId=${ORG_ID}&page=1&pageSize=12`,
    { headers: commonHeaders() }
  );
  check(res, {
    'catalog HTTP 200 or 429': (r) => r.status === 200 || r.status === 429,
  });
  sleep(0.3);
}

export function concurrentOrderRace() {
  const variantRef = __ENV.QA_VARIANT_REF;
  const productRef = __ENV.QA_PRODUCT_REF || variantRef;
  const warehouseRef = __ENV.QA_WAREHOUSE_REF || 'HCM-MOBILE';
  if (!variantRef || !__ENV.QA_BEARER_TOKEN) {
    throw new Error('QA_VARIANT_REF and QA_BEARER_TOKEN are required for oversell scenario.');
  }

  const idemKey = `00000000-0000-4000-8000-${String(__VU).padStart(12, '0')}`;
  const payload = JSON.stringify({
    idempotencyKey: idemKey,
    channel: 'WEB',
    organizationId: ORG_ID,
    warehouseRef,
    customerName: `QA Load Buyer ${__VU}`,
    orderDiscountAmount: 0,
    shippingFee: 0,
    notes: `TestRunId=${TEST_RUN_ID}`,
    lines: [
      {
        warehouseRef,
        productRef,
        variantRef,
        skuCode: __ENV.QA_SKU_CODE || 'QA-LIMITED-SKU',
        productNameSnapshot: 'QA Limited Stock Item',
        unitCodeSnapshot: 'PCS',
        qty: 1,
        originalUnitPrice: 1000000,
        unitPrice: 1000000,
        lineDiscount: 0,
        taxRate: 10,
      },
    ],
  });

  const start = Date.now();
  const res = http.post(`${BASE_URL}/api/orders`, payload, { headers: commonHeaders() });
  orderCreateLatency.add(Date.now() - start);

  if (res.status === 200) oversellSuccesses.add(1);
  else if (res.status === 400 || res.status === 409) oversellRejected.add(1);
  else if (res.status >= 500) oversellErrors5xx.add(1);

  check(res, {
    'no 5xx under concurrency': (r) => r.status < 500,
  });
}
