/**
 * ERP ELITE — Multi-Port Single-Build Static SPA Server (16 Ports)
 * ------------------------------------------------------------------
 * Serve 1 single production build (WEB/dist) simultaneously across 16 ports:
 *   - Storefronts (Customer-only): http://localhost:5001 .. http://localhost:5008
 *   - Admin Portals (Staff-only) : http://localhost:6001 .. http://localhost:6008
 *
 * Each port maps 1-to-1 to a Single-Industry Store (OrganizationId + IndustryCode).
 * Frontend resolves active store & portal mode from window.location.port.
 *
 * Usage:
 *   cd WEB && npm run build
 *   node scripts/multi-port-web-server.mjs
 */

import http from 'node:http';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const ROOT_DIR = path.resolve(__dirname, '..');
const DIST_DIR = path.resolve(ROOT_DIR, 'WEB', 'dist');

const STORES = [
  { code: 'STORE-MOBILE', name: 'ELITE Mobile', industry: 'IND-MOBILE', authMode: 'ECOSYSTEM_SSO', shopPort: 5001, adminPort: 6001, adminUser: 'admin_mobile', customerUser: 'vip_0909123456' },
  { code: 'STORE-PC', name: 'ELITE PC & Gear', industry: 'IND-PC', authMode: 'ECOSYSTEM_SSO', shopPort: 5002, adminPort: 6002, adminUser: 'admin_pc', customerUser: 'vip_0909123456' },
  { code: 'STORE-APPLIANCE', name: 'ELITE Điện Máy', industry: 'IND-APPLIANCE', authMode: 'ECOSYSTEM_SSO', shopPort: 5003, adminPort: 6003, adminUser: 'admin_appliance', customerUser: 'vip_0909123456' },
  { code: 'STORE-FASHION', name: 'ELITE Fashion Studio', industry: 'IND-FASHION', authMode: 'ISOLATED', shopPort: 5004, adminPort: 6004, adminUser: 'admin_fashion', customerUser: 'cus_fashion01' },
  { code: 'STORE-FOOTWEAR', name: 'ELITE Shoes & Bags', industry: 'IND-FOOTWEAR', authMode: 'ISOLATED', shopPort: 5005, adminPort: 6005, adminUser: 'admin_footwear', customerUser: 'cus_footwear01' },
  { code: 'STORE-JEWELRY', name: 'ELITE Fine Jewelry', industry: 'IND-JEWELRY', authMode: 'ISOLATED', shopPort: 5006, adminPort: 6006, adminUser: 'admin_jewelry', customerUser: 'cus_jewelry01' },
  { code: 'STORE-BEAUTY', name: 'ELITE Beauty & Spa', industry: 'IND-BEAUTY', authMode: 'ISOLATED', shopPort: 5007, adminPort: 6007, adminUser: 'admin_beauty', customerUser: 'cus_beauty01' },
  { code: 'STORE-FNB', name: 'ELITE Gourmet F&B', industry: 'IND-FNB', authMode: 'ISOLATED', shopPort: 5008, adminPort: 6008, adminUser: 'admin_fnb', customerUser: 'cus_fnb01' },
  { code: 'STORE-GROCERY', name: 'ELITE FreshMart', industry: 'IND-GROCERY', authMode: 'ISOLATED', shopPort: 5009, adminPort: 6009, adminUser: 'admin_grocery', customerUser: 'cus_grocery01' },
];

const MIME_TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.mjs': 'application/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.webp': 'image/webp',
  '.ico': 'image/x-icon',
  '.woff': 'font/woff',
  '.woff2': 'font/woff2',
  '.ttf': 'font/ttf',
};

if (!fs.existsSync(path.join(DIST_DIR, 'index.html'))) {
  console.error(`[ERROR] Missing build output at ${DIST_DIR}.`);
  console.error('        Please run: cd WEB && npm run build');
  process.exit(1);
}

const indexHtmlBuffer = fs.readFileSync(path.join(DIST_DIR, 'index.html'));

function createSpaHandler(store, portalRole) {
  return (req, res) => {
    const reqUrl = new URL(req.url || '/', `http://${req.headers.host || 'localhost'}`);
    let pathname = decodeURIComponent(reqUrl.pathname);

    if (pathname === '/__store_info') {
      res.writeHead(200, { 'Content-Type': 'application/json; charset=utf-8' });
      res.end(JSON.stringify({ ...store, portalRole }));
      return;
    }

    if (pathname.endsWith('/')) pathname = `${pathname}index.html`;

    // Prevent path traversal outside DIST_DIR
    const safeRel = path.normalize(pathname).replace(/^(\.\.[/\\])+/, '').replace(/^[/\\]+/, '');
    const candidate = path.join(DIST_DIR, safeRel);

    const serveFile = (filePath) => {
      const ext = path.extname(filePath).toLowerCase();
      const contentType = MIME_TYPES[ext] || 'application/octet-stream';
      const cacheControl = ext === '.html' ? 'no-cache' : 'public, max-age=31536000, immutable';
      res.writeHead(200, {
        'Content-Type': contentType,
        'Cache-Control': cacheControl,
        'X-ERP-Store': store.code,
        'X-ERP-Portal': portalRole,
      });
      fs.createReadStream(filePath).pipe(res);
    };

    if (candidate.startsWith(DIST_DIR) && fs.existsSync(candidate) && fs.statSync(candidate).isFile()) {
      serveFile(candidate);
      return;
    }

    // SPA client-side route fallback -> index.html
    res.writeHead(200, {
      'Content-Type': 'text/html; charset=utf-8',
      'Cache-Control': 'no-cache',
      'X-ERP-Store': store.code,
      'X-ERP-Portal': portalRole,
    });
    res.end(indexHtmlBuffer);
  };
}

const servers = [];

async function startAllPorts() {
  const bindings = [];
  for (const store of STORES) {
    bindings.push({ port: store.shopPort, store, role: 'STOREFRONT' });
    bindings.push({ port: store.adminPort, store, role: 'ADMIN' });
  }
  bindings.push({
    port: 6100,
    store: { code: 'DYNAMIC-TENANT-HUB', name: 'ERP ELITE Multi-Tenant Dynamic Hub', industry: 'HUB', authMode: 'DYNAMIC' },
    role: 'HUB',
  });
  bindings.push({
    port: 7000,
    store: { code: 'PLATFORM-SUPERADMIN', name: 'ERP ELITE SaaS Control Plane', industry: 'PLATFORM', authMode: 'PLATFORM' },
    role: 'PLATFORM',
  });

  for (const b of bindings) {
    await new Promise((resolve, reject) => {
      const srv = http.createServer(createSpaHandler(b.store, b.role));
      srv.on('error', (err) => reject(new Error(`Port ${b.port} (${b.store.code} ${b.role}): ${err.message}`)));
      srv.listen(b.port, () => {
        servers.push(srv);
        resolve();
      });
    });
  }

  console.log('');
  console.log('=============================================================================================================');
  console.log('  ERP ELITE — MULTI-STORE SINGLE-INDUSTRY SERVER (16 PORTS · 1 BUILD · ZERO RAM OVERHEAD)');
  console.log('  Serving static bundle:', DIST_DIR);
  console.log('=============================================================================================================');
  console.log('  STORE           | INDUSTRY      | AUTH MODE      | STOREFRONT (KH)        | ADMIN (QUAN TRI)       | DEMO ACCOUNTS');
  console.log('  ----------------|---------------|----------------|------------------------|------------------------|-------------------------------');
  for (const s of STORES) {
    const col1 = s.code.padEnd(15);
    const col2 = s.industry.padEnd(13);
    const col3 = s.authMode.padEnd(14);
    const col4 = `http://localhost:${s.shopPort}`.padEnd(22);
    const col5 = `http://localhost:${s.adminPort}`.padEnd(22);
    console.log(`  ${col1} | ${col2} | ${col3} | ${col4} | ${col5} | ${s.adminUser} / ${s.customerUser}`);
  }
  console.log('=============================================================================================================');
  console.log('  Use credentials provisioned by your local SQL seed or env config. Press Ctrl+C to stop all 16 ports.');
  console.log('');
}

process.on('SIGINT', () => {
  console.log('\nStopping all 16 ERP ELITE web ports...');
  for (const s of servers) s.close();
  process.exit(0);
});

startAllPorts().catch((err) => {
  console.error('[FATAL]', err.message);
  process.exit(1);
});
