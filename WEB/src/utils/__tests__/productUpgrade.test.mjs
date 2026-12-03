import test from 'node:test';
import assert from 'node:assert/strict';

import {
  extractPublicDisplaySpecs,
  getRichProfileTemplate,
  parseProductSpecificationsEnvelope,
  sanitizeSafeMediaUrl,
  serializeProductSpecificationsEnvelope,
} from '../productRichProfile.js';
import {
  getDefaultStorefrontDisplayConfig,
  normalizeStorefrontDisplayConfig,
} from '../storefrontDisplayConfig.js';

test('sanitizeSafeMediaUrl accepts https, http, and local relative paths while blocking XSS schemes', () => {
  assert.equal(sanitizeSafeMediaUrl('https://cdn.example.com/a.jpg'), 'https://cdn.example.com/a.jpg');
  assert.equal(sanitizeSafeMediaUrl('http://localhost:5173/img.png'), 'http://localhost:5173/img.png');
  assert.equal(sanitizeSafeMediaUrl('/assets/ring.webp'), '/assets/ring.webp');

  assert.equal(sanitizeSafeMediaUrl('javascript:alert(1)'), '');
  assert.equal(sanitizeSafeMediaUrl('data:text/html,<script>alert(1)</script>'), '');
  assert.equal(sanitizeSafeMediaUrl('//evil.com/x.png'), '');
  assert.equal(sanitizeSafeMediaUrl('https://cdn.example.com/bad\n.jpg'), '');
});

test('parseProductSpecificationsEnvelope preserves legacy flat JSON and round-trips rich v2 envelope', () => {
  const legacy = parseProductSpecificationsEnvelope('{"cpu":"Core i3-12100F","ram":"16GB"}');
  assert.deepEqual(legacy.flatSpecs, { cpu: 'Core i3-12100F', ram: '16GB' });
  assert.equal(legacy.richProfile.version, 2);
  assert.equal(legacy.richProfile.richBlocks.length, 0);

  const pcTpl = getRichProfileTemplate('IND-PC', 'PC Storm E');
  pcTpl.defaultWarehouseBin = { warehouseCode: 'WH-PC', locationCode: 'KHU-A-KE01-T2', locationNote: 'Kệ VGA' };

  const serialized = serializeProductSpecificationsEnvelope({ cpu: 'Core i3-12100F', ram: '16GB' }, pcTpl);
  const parsed = parseProductSpecificationsEnvelope(serialized);

  assert.equal(parsed.flatSpecs.cpu, 'Core i3-12100F');
  assert.equal(parsed.flatSpecs.ram, '16GB');
  assert.equal(parsed.richProfile.repeatingTables.length, 1);
  assert.ok(parsed.richProfile.richBlocks.length >= 4);
  assert.equal(parsed.richProfile.defaultWarehouseBin.locationCode, 'KHU-A-KE01-T2');
});

test('extractPublicDisplaySpecs bridges SpecificationsJson to Storefront PDP and strips internal/forbidden keys', () => {
  const jewelryTpl = getRichProfileTemplate('IND-JEWELRY', 'Nhẫn Cầu Hôn 14K');
  jewelryTpl.defaultWarehouseBin = { warehouseCode: 'WH-JEW', locationCode: 'KET-01-NHAN', locationNote: 'Két bảo mật' };

  const specsJson = serializeProductSpecificationsEnvelope(
    {
      purity: 'Vàng 14K (Au 585)',
      weight: '0.72 chỉ',
      costPrice: '8500000',
      locationCode: 'KET-01-NHAN',
      binCode: 'VAULT-01',
    },
    jewelryTpl
  );

  const result = extractPublicDisplaySpecs({
    specificationsJson: specsJson,
    rawAttributes: [{ attributeName: 'Bảo hành', attributeValue: 'Trọn đời' }],
    hiddenSpecKeys: ['weight'],
  });

  // SpecificationsJson keys mapped to readable Vietnamese labels
  assert.equal(result.specs['Chất liệu & Tuổi vàng'], 'Vàng 14K (Au 585)');
  // Attribute from cat.ProductAttributeMappings merged
  assert.equal(result.specs['Bảo hành'], 'Trọn đời');
  // Hidden spec respected
  assert.equal(result.specs['Trọng lượng tham khảo'], undefined);
  // Forbidden internal fields NEVER exposed
  assert.equal(result.specs.costPrice, undefined);
  assert.equal(result.specs.locationCode, undefined);
  assert.equal(result.specs.binCode, undefined);
  assert.equal(result.richProfile.defaultWarehouseBin, undefined);
  // Repeating table (side stones) & ring size guide intact
  assert.equal(result.richProfile.repeatingTables.length, 1);
  assert.ok(result.richProfile.sizeGuide.rows.length >= 5);
});

test('normalizeStorefrontDisplayConfig always forces exposeInternalWarehouseBin=false and filters forbidden publicSpecKeys', () => {
  const defaultPc = getDefaultStorefrontDisplayConfig('IND-PC');
  assert.equal(defaultPc.layoutPreset, 'TECH_SHOWCASE');
  assert.equal(defaultPc.sections.exposeInternalWarehouseBin, false);

  const defaultJew = getDefaultStorefrontDisplayConfig('IND-JEWELRY');
  assert.equal(defaultJew.layoutPreset, 'LUXURY_ATELIER');

  const tampered = normalizeStorefrontDisplayConfig(
    {
      layoutPreset: 'INVALID_PRESET',
      sections: { exposeInternalWarehouseBin: true, showRichDescription: false },
      publicSpecKeys: ['cpu', 'locationCode', 'costPrice', 'ram'],
    },
    'IND-PC'
  );

  assert.equal(tampered.layoutPreset, 'TECH_SHOWCASE');
  assert.equal(tampered.sections.exposeInternalWarehouseBin, false);
  assert.equal(tampered.sections.showRichDescription, false);
  assert.deepEqual(tampered.publicSpecKeys, ['cpu', 'ram']);
});
