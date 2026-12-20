/**
 * ERP ELITE V20.0 - Toxiproxy Chaos Fault Injection Suite (GAP-N13)
 * Injects controlled network latency (2000ms), TCP reset between OrderService <-> InventoryService,
 * and Redis outage against an ISOLATED QA stack ONLY (fail-closed EnvironmentGuard).
 */
const TOXIPROXY_URL = process.env.TOXIPROXY_URL || 'http://localhost:8474';
const CHAOS_ENV_TIER = (process.env.ERP_CHAOS_ENV_TIER || '').trim().toUpperCase();
const DRY_RUN = process.argv.includes('--dry-run');

const FAULT_SCENARIOS = [
  {
    name: 'order-to-inventory-latency-2000ms',
    proxy: 'inventory_proxy',
    toxic: { name: 'latency_2000ms', type: 'latency', stream: 'downstream', toxicity: 1.0, attributes: { latency: 2000, jitter: 250 } },
    expectedBehavior: 'ResilientHttpDelegatingHandler retries/trips circuit breaker; OrphanReservationSweeperWorker reclaims stale holds.',
  },
  {
    name: 'order-to-inventory-tcp-reset',
    proxy: 'inventory_proxy',
    toxic: { name: 'reset_peer', type: 'reset_peer', stream: 'downstream', toxicity: 1.0, attributes: { timeout: 100 } },
    expectedBehavior: 'OrderSaga marks COMPENSATING and OutboxRelayWorker retries compensation with zero inventory drift.',
  },
  {
    name: 'redis-outage-failover',
    proxy: 'redis_proxy',
    toxic: { name: 'redis_blackhole', type: 'timeout', stream: 'downstream', toxicity: 1.0, attributes: { timeout: 0 } },
    expectedBehavior: 'HybridCacheService falls back to L1/DB and RedisDistributedLockProvider degrades safely without crash.',
  },
];

async function run() {
  if (!DRY_RUN && CHAOS_ENV_TIER !== 'QA_ISOLATED') {
    console.error(`ERR_ENV_GUARD_BLOCKED: Refusing chaos injection when ERP_CHAOS_ENV_TIER='${CHAOS_ENV_TIER}' (must be 'QA_ISOLATED').`);
    process.exit(2);
  }

  const report = {
    suite: 'toxiproxy-erp-faults',
    envTier: CHAOS_ENV_TIER || 'DRY_RUN',
    dryRun: DRY_RUN,
    executedAtUtc: new Date().toISOString(),
    scenarios: [],
  };

  for (const s of FAULT_SCENARIOS) {
    if (DRY_RUN) {
      report.scenarios.push({ name: s.name, status: 'DRY_RUN_PLANNED', expectedBehavior: s.expectedBehavior });
      continue;
    }

    const addRes = await fetch(`${TOXIPROXY_URL}/proxies/${encodeURIComponent(s.proxy)}/toxics`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(s.toxic),
    });
    if (!addRes.ok) {
      throw new Error(`Failed to inject toxic ${s.toxic.name} on ${s.proxy}: HTTP ${addRes.status}`);
    }

    await new Promise((r) => setTimeout(r, 3000));

    await fetch(`${TOXIPROXY_URL}/proxies/${encodeURIComponent(s.proxy)}/toxics/${encodeURIComponent(s.toxic.name)}`, {
      method: 'DELETE',
    });

    report.scenarios.push({ name: s.name, status: 'INJECTED_AND_CLEARED', expectedBehavior: s.expectedBehavior });
  }

  console.log(JSON.stringify(report, null, 2));
}

run().catch((err) => {
  console.error(err?.message || err);
  process.exit(1);
});
