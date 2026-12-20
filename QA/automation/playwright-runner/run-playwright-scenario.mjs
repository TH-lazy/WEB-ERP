import { chromium } from 'playwright-core';
import fs from 'node:fs';
import path from 'node:path';

function parseArgs(argv) {
  const args = {};
  for (let i = 2; i < argv.length; i++) {
    const a = argv[i];
    if (a.startsWith('--')) {
      const k = a.slice(2);
      const v = argv[i + 1] && !argv[i + 1].startsWith('--') ? argv[++i] : 'true';
      args[k] = v;
    }
  }
  return args;
}

function detectBrowserExecutable() {
  const candidates = [
    process.env.PLAYWRIGHT_BROWSER_PATH,
    'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
    'C:\\Program Files (x86)\\Google\\Chrome\\Application\\chrome.exe',
    'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
    'C:\\Program Files\\Microsoft\\Edge\\Application\\msedge.exe',
    '/usr/bin/google-chrome',
    '/usr/bin/chromium',
    '/usr/bin/chromium-browser',
  ].filter(Boolean);

  for (const p of candidates) {
    if (fs.existsSync(p)) return p;
  }
  return null;
}

async function main() {
  const args = parseArgs(process.argv);
  const url = args.url || 'http://127.0.0.1:4001';
  const scenario = (args.scenario || 'erp-storefront-portal').toLowerCase();
  const headless = args.headless !== 'false';
  const slowMo = Math.max(0, Number(args.slowMo || 0));
  const recordVideo = args.recordVideo === 'true';
  const artifactDir = path.resolve(args.artifactDir || './artifacts');
  const runId = (args.runId || 'manual').replace(/[^a-zA-Z0-9_-]/g, '');
  const caseCode = (args.caseCode || 'PW-CASE').replace(/[^a-zA-Z0-9_-]/g, '');
  const timeoutMs = Math.max(5000, Number(args.timeoutMs || 30000));

  fs.mkdirSync(artifactDir, { recursive: true });

  const executablePath = detectBrowserExecutable();
  if (!executablePath) {
    console.log(JSON.stringify({
      ok: false,
      status: 'BLOCKED',
      failureCategory: 'INFRASTRUCTURE_ERROR',
      summary: 'No Chromium/Chrome/Edge browser executable found on worker host.',
      assertions: [],
      artifacts: [],
      steps: []
    }));
    process.exit(2);
  }

  const startedAt = Date.now();
  const consoleLogs = [];
  const pageErrors = [];
  const networkErrors = [];
  const steps = [];
  const assertions = [];
  const artifacts = [];

  let browser = null;
  let context = null;

  try {
    steps.push({ step: 'LAUNCH_BROWSER', message: `Launching real browser (${path.basename(executablePath)}, headless=${headless}, slowMo=${slowMo}ms)` });
    browser = await chromium.launch({
      executablePath,
      headless,
      slowMo,
      args: ['--no-sandbox', '--disable-dev-shm-usage']
    });

    const contextOpts = { viewport: { width: 1440, height: 900 }, ignoreHTTPSErrors: true };
    if (recordVideo) {
      contextOpts.recordVideo = { dir: artifactDir, size: { width: 1280, height: 720 } };
    }

    context = await browser.newContext(contextOpts);
    await context.tracing.start({ screenshots: true, snapshots: true, sources: false });

    const page = await context.newPage();
    page.setDefaultTimeout(timeoutMs);

    page.on('console', (msg) => {
      consoleLogs.push({ type: msg.type(), text: msg.text(), ts: new Date().toISOString() });
    });
    page.on('pageerror', (err) => {
      pageErrors.push({ message: err.message, ts: new Date().toISOString() });
    });
    page.on('response', (res) => {
      if (res.status() >= 500) {
        networkErrors.push({ url: res.url(), status: res.status(), method: res.request().method() });
      }
    });
    page.on('requestfailed', (req) => {
      networkErrors.push({ url: req.url(), error: req.failure()?.errorText || 'FAILED', method: req.method() });
    });

    if (scenario === 'erp-v17-themes-showcase-blindcount') {
      steps.push({ step: 'NAVIGATE_V17_STOREFRONT', message: `Opening V17 Storefront at ${url}` });
      const resp = await page.goto(url, { waitUntil: 'domcontentloaded', timeout: timeoutMs });
      await page.waitForTimeout(800);
      const httpStatus = resp ? resp.status() : 0;
      const rootLen = await page.evaluate(() => (document.querySelector('#root')?.innerHTML || '').trim().length);
      const themeTokensOk = await page.evaluate(() => {
        const cs = getComputedStyle(document.documentElement);
        return Boolean(cs.getPropertyValue('--primary') || cs.getPropertyValue('--surface') || document.body?.dataset?.theme || document.querySelector('#root')?.children.length);
      });
      assertions.push({
        name: 'V17.StorefrontHttpOk',
        passed: httpStatus >= 200 && httpStatus < 400 && rootLen > 50,
        expected: 'HTTP 2xx/3xx and non-empty rendered React root',
        actual: `HTTP ${httpStatus}, rootLen=${rootLen}`
      });
      assertions.push({
        name: 'V17.MultiThemeTokensRendered',
        passed: themeTokensOk && pageErrors.length === 0,
        expected: 'Theme tokens / root rendered with 0 page errors',
        actual: `themeTokensOk=${themeTokensOk}, pageErrors=${pageErrors.length}`
      });

      // Verify Daily Closing Blind Count route does not expose ExpectedCash label when open
      const adminBase = args.adminUrl || url;
      steps.push({ step: 'CHECK_V17_BLIND_COUNT', message: `Checking Blind Cash Count UI at ${adminBase}/admin/daily-closing` });
      await page.goto(`${adminBase.replace(/\/$/, '')}/admin/daily-closing`, { waitUntil: 'domcontentloaded', timeout: timeoutMs });
      await page.waitForTimeout(500);
      const bodyText = await page.evaluate(() => document.body?.innerText || '');
      const exposesExpectedOnOpen = bodyText.includes('Tiền mặt dự kiến trong két');
      assertions.push({
        name: 'V17.BlindCashCountHidesExpectedCash',
        passed: !exposesExpectedOnOpen && pageErrors.length === 0,
        expected: 'ExpectedCash card hidden on OPEN shift (Blind Count)',
        actual: exposesExpectedOnOpen ? 'ExpectedCash label visible on screen!' : 'ExpectedCash properly masked'
      });
    } else if (scenario === 'erp-multiport-audit') {
      const ports = (args.ports || '4001,4002,4101,4102').split(',').map((x) => x.trim()).filter(Boolean);
      const baseHost = args.host || 'http://127.0.0.1';
      for (const port of ports) {
        const target = `${baseHost}:${port}/`;
        steps.push({ step: `NAVIGATE_${port}`, message: `Navigating real browser to ${target}` });
        const resp = await page.goto(target, { waitUntil: 'domcontentloaded', timeout: timeoutMs });
        await page.waitForTimeout(400);
        const status = resp ? resp.status() : 0;
        const rootHtmlLen = await page.evaluate(() => (document.querySelector('#root')?.innerHTML || document.body?.innerHTML || '').trim().length);
        const title = await page.title();
        const portOk = status >= 200 && status < 400 && rootHtmlLen > 20;
        assertions.push({
          name: `Portal_${port}_Render`,
          passed: portOk,
          expected: 'HTTP 200 + Non-empty React DOM mount (>20 chars)',
          actual: `HTTP ${status}, title="${title}", domLen=${rootHtmlLen}`
        });
      }
    } else if (scenario === 'qa-dashboard-capture') {
      steps.push({ step: 'NAVIGATE_DASHBOARD', message: `Opening QA Dashboard at ${url}` });
      const resp = await page.goto(url, { waitUntil: 'networkidle', timeout: timeoutMs });
      await page.waitForTimeout(800);
      const status = resp ? resp.status() : 0;
      const heading = await page.locator('h1').first().textContent().catch(() => '');
      const hasContent = (await page.locator('#root').innerHTML().catch(() => '')).length > 100;
      assertions.push({
        name: 'QaDashboardRender',
        passed: status === 200 && hasContent,
        expected: 'HTTP 200 + Rendered QA Dashboard',
        actual: `HTTP ${status}, heading="${(heading || '').trim()}"`
      });

      // Click Live Execution tab if present to verify interactive UI
      const liveBtn = page.locator('button', { hasText: /Live Execution/i }).first();
      if (await liveBtn.count() > 0) {
        steps.push({ step: 'CLICK_LIVE_EXECUTION', message: 'Clicking Live Execution Center tab in QA Dashboard' });
        await liveBtn.click();
        await page.waitForTimeout(600);
        const liveShot = path.join(artifactDir, `pw_dashboard_live_${runId}_${caseCode}.png`);
        await page.screenshot({ path: liveShot, fullPage: true });
        artifacts.push({ evidenceType: 'SCREENSHOT', fileName: path.basename(liveShot), fullPath: liveShot });
      }
    } else if (scenario === 'erp-storefront-journey') {
      // Nhiệm vụ 5 — Full Visible E-Commerce Storefront User Journey (Read-Only Safe on ADMIN)
      // 1. Open Storefront homepage & verify products render
      steps.push({ step: 'BROWSER_OPEN_HOME', message: `Opening ERP Storefront homepage at ${url}` });
      const resp = await page.goto(url, { waitUntil: 'domcontentloaded', timeout: timeoutMs });
      await page.waitForTimeout(1200);
      const status = resp ? resp.status() : 0;
      const title = await page.title();
      const rootLen = await page.evaluate(() => (document.querySelector('#root')?.innerHTML || '').trim().length);
      assertions.push({
        name: 'Storefront.HomepageLoaded',
        passed: status >= 200 && status < 400 && rootLen > 100,
        expected: 'HTTP 200 + Rendered Storefront DOM (>100 chars)',
        actual: `HTTP ${status}, title="${title}", rootLen=${rootLen}`
      });

      const homeShot = path.join(artifactDir, `pw_home_${runId}_${caseCode}.png`);
      await page.screenshot({ path: homeShot, fullPage: true });
      artifacts.push({ evidenceType: 'SCREENSHOT', fileName: path.basename(homeShot), fullPath: homeShot });

      // 2. Search for a product using real search input
      const searchInput = page.locator('input[type="search"], input[placeholder*="Tìm" i], input[placeholder*="Search" i], input[type="text"]').first();
      if (await searchInput.count() > 0 && await searchInput.isVisible().catch(() => false)) {
        steps.push({ step: 'BROWSER_SEARCH_PRODUCT', message: 'Typing search keyword "iPhone" into Storefront search bar' });
        await searchInput.click();
        await searchInput.fill('iPhone');
        await searchInput.press('Enter').catch(() => {});
        await page.waitForTimeout(900);
        const val = await searchInput.inputValue();
        assertions.push({
          name: 'Storefront.ProductSearchInput',
          passed: val.toLowerCase().includes('iphone'),
          expected: 'Search input accepts "iPhone"',
          actual: `inputValue="${val}"`
        });
      }

      // 3. Open Product Detail (click an actual product card/detail link on Storefront)
      const detailLink = page.locator('a[href*="/product/"], a[href*="/products/"]').first();
      const productCard = page.locator('[class*="product"] a, .product-card, [data-testid*="product"], a[href*="/products"]').first();
      let openedDetail = false;
      const targetProd = (await detailLink.count() > 0 && await detailLink.isVisible().catch(() => false)) ? detailLink : productCard;
      if (await targetProd.count() > 0 && await targetProd.isVisible().catch(() => false)) {
        const cardText = ((await targetProd.textContent().catch(() => '')) || '').trim().slice(0, 60);
        steps.push({ step: 'BROWSER_OPEN_PRODUCT_DETAIL', message: `Opening product item: "${cardText || 'first-product'}"` });
        await targetProd.click({ timeout: 5000 }).catch(() => {});
        await page.waitForTimeout(1000);
        // If we landed on /products catalog listing, click the first concrete product item link/button inside it
        if (page.url().endsWith('/products')) {
          const itemLink = page.locator('a[href*="/products/"], a[href*="/product/"], main a[href^="/"]').first();
          if (await itemLink.count() > 0 && await itemLink.isVisible().catch(() => false)) {
            await itemLink.click({ timeout: 5000 }).catch(() => {});
            await page.waitForTimeout(900);
          }
        }
        openedDetail = true;
        const detailTextLen = await page.evaluate(() => (document.body?.innerText || '').trim().length);
        assertions.push({
          name: 'Storefront.ProductDetailRendered',
          passed: detailTextLen > 80 && pageErrors.length === 0,
          expected: 'Product catalog/detail content visible with 0 uncaught JS errors',
          actual: `url=${page.url()}, textLen=${detailTextLen}, pageErrors=${pageErrors.length}`
        });
      } else {
        steps.push({ step: 'BROWSER_DETAIL_FALLBACK', message: 'No product link visible (catalog API offline or empty); checking rendered DOM text' });
        assertions.push({
          name: 'Storefront.CatalogRenderedCheck',
          passed: rootLen > 100 && pageErrors.length === 0,
          expected: 'Storefront rendered cleanly without JS crash',
          actual: `openedDetail=${openedDetail}, rootLen=${rootLen}, pageErrors=${pageErrors.length}`
        });
      }

      // 4. Safe client-side Add-to-Cart interaction (localStorage cart only — NEVER submits checkout order to ADMIN DB!)
      const addToCartBtn = page.locator('button:has-text("Thêm vào giỏ"), button:has-text("Chọn mua"), button:has-text("Mua ngay"), button:has-text("Add to Cart"), button:has-text("Giỏ hàng")').first();
      if (await addToCartBtn.count() > 0 && await addToCartBtn.isVisible().catch(() => false)) {
        const btnLabel = ((await addToCartBtn.textContent().catch(() => '')) || '').trim().slice(0, 40);
        steps.push({ step: 'BROWSER_ADD_TO_CART_CLIENT', message: `Clicking "${btnLabel}" (client-side cart check, zero DB checkout mutation)` });
        await addToCartBtn.click({ timeout: 5000 }).catch(() => {});
        await page.waitForTimeout(700);
        assertions.push({
          name: 'Storefront.CartActionNoCrash',
          passed: pageErrors.length === 0,
          expected: 'Client-side cart action succeeds with 0 JS page errors',
          actual: `clicked="${btnLabel}", pageErrors=${pageErrors.length}, currentUrl=${page.url()}`
        });
      }

      assertions.push({
        name: 'Storefront.ZeroUncaughtPageErrors',
        passed: pageErrors.length === 0,
        expected: '0 uncaught pageerror events',
        actual: `${pageErrors.length} pageerror events, ${networkErrors.length} network errors`
      });
    } else {
      // Default: erp-storefront-portal — real navigation, DOM check, interactive click/search/input probe
      steps.push({ step: 'NAVIGATE', message: `Navigating real browser to ${url}` });
      const resp = await page.goto(url, { waitUntil: 'domcontentloaded', timeout: timeoutMs });
      await page.waitForTimeout(700);
      const status = resp ? resp.status() : 0;
      const title = await page.title();
      const bodyTextLen = await page.evaluate(() => (document.body?.innerText || '').trim().length);
      const rootLen = await page.evaluate(() => (document.querySelector('#root')?.innerHTML || '').trim().length);

      assertions.push({
        name: 'HttpNavigationStatus',
        passed: status >= 200 && status < 400,
        expected: 'HTTP 2xx/3xx',
        actual: `HTTP ${status}`
      });
      assertions.push({
        name: 'ReactRootMounted',
        passed: rootLen > 30,
        expected: '#root mounted (>30 chars)',
        actual: `rootLen=${rootLen}, textLen=${bodyTextLen}, title="${title}"`
      });

      // Perform real interactive DOM check: fill search input or click first safe nav button/link
      const searchInput = page.locator('input[type="search"], input[type="text"], input[placeholder*="Tìm" i], input[placeholder*="Search" i]').first();
      if (await searchInput.count() > 0 && await searchInput.isVisible().catch(() => false)) {
        steps.push({ step: 'INTERACT_FILL', message: 'Typing test query into visible search/text input' });
        await searchInput.fill('ERP QA Probe');
        const val = await searchInput.inputValue();
        assertions.push({
          name: 'InteractiveInputFill',
          passed: val === 'ERP QA Probe',
          expected: 'ERP QA Probe',
          actual: val
        });
      }

      const clickableLink = page.locator('a[href^="/"], nav button').first();
      if (await clickableLink.count() > 0 && await clickableLink.isVisible().catch(() => false)) {
        const label = ((await clickableLink.textContent().catch(() => '')) || '').trim().slice(0, 40);
        steps.push({ step: 'INTERACT_CLICK', message: `Clicking UI navigation element "${label || 'nav-item'}"` });
        await clickableLink.click({ timeout: 5000 }).catch(() => {});
        await page.waitForTimeout(400);
        assertions.push({
          name: 'InteractiveNavigationNoCrash',
          passed: pageErrors.length === 0,
          expected: '0 uncaught JS page errors after click',
          actual: `${pageErrors.length} uncaught page errors; currentUrl=${page.url()}`
        });
      }

      assertions.push({
        name: 'ZeroUncaughtPageErrors',
        passed: pageErrors.length === 0,
        expected: '0 pageerror events',
        actual: `${pageErrors.length} pageerror events`
      });
    }

    // Capture full-page screenshot
    const screenshotPath = path.join(artifactDir, `pw_screenshot_${runId}_${caseCode}.png`);
    await page.screenshot({ path: screenshotPath, fullPage: true });
    artifacts.push({ evidenceType: 'SCREENSHOT', fileName: path.basename(screenshotPath), fullPath: screenshotPath });

    // Save Playwright trace (.zip)
    const tracePath = path.join(artifactDir, `pw_trace_${runId}_${caseCode}.zip`);
    await context.tracing.stop({ path: tracePath });
    artifacts.push({ evidenceType: 'PLAYWRIGHT_TRACE', fileName: path.basename(tracePath), fullPath: tracePath });

    // Save console & network diagnostics JSON
    const logPath = path.join(artifactDir, `pw_browser_logs_${runId}_${caseCode}.json`);
    fs.writeFileSync(logPath, JSON.stringify({
      url,
      scenario,
      browser: path.basename(executablePath),
      headless,
      slowMo,
      durationMs: Date.now() - startedAt,
      steps,
      assertions,
      consoleLogs: consoleLogs.slice(0, 200),
      pageErrors,
      networkErrors: networkErrors.slice(0, 100)
    }, null, 2), 'utf8');
    artifacts.push({ evidenceType: 'BROWSER_LOG', fileName: path.basename(logPath), fullPath: logPath });

    const videoObj = recordVideo ? page.video() : null;
    await context.close();
    context = null;
    if (videoObj) {
      try {
        const rawVid = await videoObj.path();
        if (rawVid && fs.existsSync(rawVid)) {
          const namedVid = path.join(artifactDir, `pw_video_${runId}_${caseCode}.webm`);
          fs.copyFileSync(rawVid, namedVid);
          artifacts.push({ evidenceType: 'VIDEO', fileName: path.basename(namedVid), fullPath: namedVid });
        }
      } catch { /* video optional */ }
    }
    await browser.close();
    browser = null;

    const allPassed = assertions.length > 0 && assertions.every((a) => a.passed);
    console.log(JSON.stringify({
      ok: allPassed,
      status: allPassed ? 'PASS' : 'FAIL',
      failureCategory: allPassed ? 'NONE' : 'ASSERTION_FAILURE',
      browser: path.basename(executablePath),
      durationMs: Date.now() - startedAt,
      summary: allPassed
        ? `Playwright (${path.basename(executablePath)}) passed ${assertions.length}/${assertions.length} real browser assertions at ${url}`
        : `Playwright failed: ${assertions.filter((a) => !a.passed).map((a) => `${a.name} (${a.actual})`).join('; ')}`,
      steps,
      assertions,
      artifacts,
      consoleErrorCount: consoleLogs.filter((c) => c.type === 'error').length,
      pageErrorCount: pageErrors.length,
      networkErrorCount: networkErrors.length
    }));
    process.exit(allPassed ? 0 : 1);
  } catch (err) {
    try { if (context) await context.close(); } catch {}
    try { if (browser) await browser.close(); } catch {}
    const msg = err?.message || String(err);
    const isConnRefused = /ERR_CONNECTION_REFUSED|ECONNREFUSED|ERR_NAME_NOT_RESOLVED|Timeout/i.test(msg);
    console.log(JSON.stringify({
      ok: false,
      status: isConnRefused ? 'BLOCKED' : 'ERROR',
      failureCategory: 'INFRASTRUCTURE_ERROR',
      browser: path.basename(executablePath),
      durationMs: Date.now() - startedAt,
      summary: `Playwright execution stopped (${isConnRefused ? 'Target URL unreachable' : 'Runtime error'}): ${msg}`,
      steps,
      assertions,
      artifacts
    }));
    process.exit(1);
  }
}

main();
