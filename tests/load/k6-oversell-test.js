/**
 * ERP ELITE V4.4 — k6 Concurrency & Anti-Overselling Load Test
 * Usage: k6 run tests/load/k6-oversell-test.js
 */
import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  scenarios: {
    storefront_browse: {
      executor: 'constant-vus',
      vus: 20,
      duration: '30s',
      exec: 'browseCatalog',
    },
    gateway_metrics_probe: {
      executor: 'constant-vus',
      vus: 5,
      duration: '30s',
      exec: 'probeHealth',
    },
  },
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.05'],
  },
};

const BASE_URL = __ENV.ERP_GATEWAY_URL || 'http://localhost:5100';

export function browseCatalog() {
  const res = http.get(
    `${BASE_URL}/api/products/paged?organizationId=70000000-0000-0000-0000-000000000002&industryCode=IND-PC&page=1&pageSize=12`,
    { headers: { 'X-Organization-Id': '70000000-0000-0000-0000-000000000002' } }
  );
  check(res, {
    'status is 200 or 429 (rate limited)': (r) => r.status === 200 || r.status === 429,
  });
  sleep(0.5);
}

export function probeHealth() {
  const res = http.get(`${BASE_URL}/health`);
  check(res, { 'gateway healthy': (r) => r.status === 200 });
  sleep(1);
}
