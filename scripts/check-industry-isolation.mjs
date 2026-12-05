#!/usr/bin/env node
/**
 * ERP ELITE — CI Gate [7/7]: Industry Anti-Leakage, Terminology Dictionary & CSS Token Guard
 * Enforces ERP-SPEC-003 v1.1.0 (IMP-ARCH-003 + DEF-UAT-001..004):
 *  1. Zero industry-biased fallbacks (|| 'IND-JEWELRY', || 'STORE-JEWELRY', || 'CHI', etc.) in shared POS/Pricing UI
 *  2. Zero hardcoded industry-specific Vietnamese strings in shared POS/Pricing/Receipt UI
 *  3. Cross-Dictionary Forbidden Lexicon & TermKey completeness across COMMON + 8 Industry Packs + Receipt Registry
 *  4. Zero ghost CSS variables (var(--surface), var(--surface-2), var(--border)) across WEB/src
 */

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const ROOT = path.resolve(__dirname, '..');
const WEB_SRC = path.join(ROOT, 'WEB', 'src');

const violations = [];

function walkFiles(dir, exts) {
  const results = [];
  if (!fs.existsSync(dir)) return results;
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      results.push(...walkFiles(full, exts));
    } else if (exts.includes(path.extname(entry.name))) {
      results.push(full);
    }
  }
  return results;
}

function rel(p) {
  return path.relative(ROOT, p).replace(/\\/g, '/');
}

// =========================================================================
// RULE 1: No industry-biased fallback expressions in shared POS / Pricing UI
// =========================================================================
const sharedDirs = [
  path.join(WEB_SRC, 'modules', 'pricing'),
  path.join(WEB_SRC, 'modules', 'sales'),
  path.join(WEB_SRC, 'components', 'pos'),
];
const fallbackPatterns = [
  { regex: /\|\|\s*['"]IND-JEWELRY['"]/g, desc: "Industry-biased fallback || 'IND-JEWELRY'" },
  { regex: /\|\|\s*['"]STORE-JEWELRY['"]/g, desc: "Store-biased fallback || 'STORE-JEWELRY'" },
  { regex: /\|\|\s*['"]CHI['"]/g, desc: "Jewelry-unit fallback || 'CHI'" },
  { regex: /(\|\||\?[^:\n]+:)\s*['"]GOLD_TLV_PLUS_LABOR['"]/g, desc: "Non-jewelry fallback to 'GOLD_TLV_PLUS_LABOR'" },
];

for (const dir of sharedDirs) {
  for (const file of walkFiles(dir, ['.js', '.jsx'])) {
    const content = fs.readFileSync(file, 'utf8');
    const lines = content.split(/\r?\n/);
    lines.forEach((line, idx) => {
      for (const pat of fallbackPatterns) {
        pat.regex.lastIndex = 0;
        if (pat.regex.test(line)) {
          violations.push(`[RULE-1] ${rel(file)}:${idx + 1} -> ${pat.desc}: ${line.trim()}`);
        }
      }
    });
  }
}

// =========================================================================
// RULE 2: No hardcoded industry Vietnamese labels in shared POS/Receipt/Board files
// =========================================================================
const guardedSharedFiles = [
  path.join(WEB_SRC, 'components', 'pos', 'ReceiptPrintModal.jsx'),
  path.join(WEB_SRC, 'components', 'pos', 'CustomerCombobox.jsx'),
  path.join(WEB_SRC, 'modules', 'pricing', 'pages', 'PublicPriceBoardPage.jsx'),
  path.join(WEB_SRC, 'modules', 'pricing', 'pages', 'DailyPriceSchedulePage.jsx'),
  path.join(WEB_SRC, 'modules', 'pricing', 'pages', 'FormulaManagementPage.jsx'),
  path.join(WEB_SRC, 'modules', 'sales', 'pages', 'FormulaPosPage.jsx'),
  path.join(WEB_SRC, 'modules', 'sales', 'pages', 'CustomerDisplayPage.jsx'),
];

const forbiddenSharedStrings = [
  'Giấy Đảm Bảo Vàng',
  'GIẤY ĐẢM BẢO VÀNG',
  'BẢNG GIÁ VÀNG & TRANG SỨC',
  'Tuổi vàng',
  'Tiền hột/đá',
  'POS Vàng & Chế tác',
];

for (const file of guardedSharedFiles) {
  if (!fs.existsSync(file)) continue;
  const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/);
  lines.forEach((line, idx) => {
    const trimmed = line.trim();
    if (trimmed.startsWith('//') || trimmed.startsWith('*')) return;
    for (const term of forbiddenSharedStrings) {
      if (line.includes(term)) {
        violations.push(`[RULE-2] ${rel(file)}:${idx + 1} -> Hardcoded industry term "${term}" in shared UI`);
      }
    }
  });
}

// =========================================================================
// RULE 3: Cross-Dictionary Forbidden Lexicon, Key Completeness & Receipt Registry
// =========================================================================
const { COMMON_TERMINOLOGY } = await import(pathToFileURL(path.join(WEB_SRC, 'i18n', 'common.js')).href);
const { INDUSTRY_TERMINOLOGY_PACKS, FORBIDDEN_LEXICON_BY_INDUSTRY } = await import(
  pathToFileURL(path.join(WEB_SRC, 'i18n', 'industries', 'index.js')).href
);
const { RECEIPT_TEMPLATES, getAllowedReceiptTemplates } = await import(
  pathToFileURL(path.join(WEB_SRC, 'config', 'receiptTemplateRegistry.js')).href
);

const coreForbidden = ['Giấy Đảm Bảo Vàng', 'Tuổi vàng', 'TLT', 'TLH', 'TLV', 'Tiền hột', 'Phí sơ chế', 'Thực phẩm tươi sống'];
for (const [k, v] of Object.entries(COMMON_TERMINOLOGY)) {
  for (const bad of coreForbidden) {
    if (String(v).toLowerCase().includes(bad.toLowerCase())) {
      violations.push(`[RULE-3] WEB/src/i18n/common.js -> Neutral key "${k}" contains forbidden industry term "${bad}"`);
    }
  }
}

for (const [ind, pack] of Object.entries(INDUSTRY_TERMINOLOGY_PACKS)) {
  const forbidden = FORBIDDEN_LEXICON_BY_INDUSTRY[ind] || [];
  for (const [k, v] of Object.entries(pack)) {
    if (!Object.prototype.hasOwnProperty.call(COMMON_TERMINOLOGY, k)) {
      violations.push(`[RULE-3] Industry pack ${ind} defines unknown TermKey "${k}" missing from common.js`);
    }
    for (const bad of forbidden) {
      if (String(v).toLowerCase().includes(bad.toLowerCase())) {
        violations.push(`[RULE-3] Industry pack ${ind} key "${k}" leaks forbidden term "${bad}"`);
      }
    }
  }
}

const goldTpl = RECEIPT_TEMPLATES.A5_GOLD_GUARANTEE;
if (!goldTpl || goldTpl.allowedIndustries.length !== 1 || goldTpl.allowedIndustries[0] !== 'IND-JEWELRY') {
  violations.push('[RULE-3] RECEIPT_TEMPLATES.A5_GOLD_GUARANTEE must only allow IND-JEWELRY');
}
const pcTemplates = getAllowedReceiptTemplates('IND-PC').map((x) => x.code);
if (pcTemplates.includes('A5_GOLD_GUARANTEE')) {
  violations.push('[RULE-3] IND-PC receipt templates must NEVER include A5_GOLD_GUARANTEE');
}

// =========================================================================
// RULE 4: Zero Ghost CSS Tokens (var(--surface), var(--surface-2), var(--border))
// =========================================================================
const ghostTokenRegex = /var\(--(?:surface|surface-2|border)\s*[,)]/g;
for (const file of walkFiles(WEB_SRC, ['.js', '.jsx', '.css'])) {
  const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/);
  lines.forEach((line, idx) => {
    ghostTokenRegex.lastIndex = 0;
    const match = line.match(ghostTokenRegex);
    if (match) {
      violations.push(`[RULE-4] ${rel(file)}:${idx + 1} -> Ghost CSS token ${match.join(', ')} (use --bg-surface / --bg-muted / --border-subtle)`);
    }
  });
}

if (violations.length > 0) {
  console.error(`FAIL: Industry Isolation & CSS Token Guard detected ${violations.length} violation(s):`);
  for (const v of violations) {
    console.error(`  - ${v}`);
  }
  process.exit(1);
}

console.log('PASS: Industry Isolation, Terminology Dictionary (8 industries + core) & CSS Token Guard passed (0 violations).');
