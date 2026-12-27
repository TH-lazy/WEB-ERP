import { describe, expect, test } from 'vitest';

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

describe('Product Rich Profile & Storefront Display Config', () => {
  test('sanitizeSafeMediaUrl accepts https, http, and local relative paths while blocking XSS schemes', () => {
    expect(sanitizeSafeMediaUrl('https://cdn.example.com/a.jpg')).toBe('https://cdn.example.com/a.jpg');
    expect(sanitizeSafeMediaUrl('http://localhost:5173/img.png')).toBe('http://localhost:5173/img.png');
    expect(sanitizeSafeMediaUrl('/assets/ring.webp')).toBe('/assets/ring.webp');

    expect(sanitizeSafeMediaUrl('javascript:alert(1)')).toBe('');
    expect(sanitizeSafeMediaUrl('data:text/html,<script>alert(1)</script>')).toBe('');
    expect(sanitizeSafeMediaUrl('//evil.com/x.png')).toBe('');
    expect(sanitizeSafeMediaUrl('https://cdn.example.com/bad\n.jpg')).toBe('');
  });

  test('parseProductSpecificationsEnvelope preserves legacy flat JSON and round-trips rich v2 envelope', () => {
    const legacy = parseProductSpecificationsEnvelope('{"cpu":"Core i3-12100F","ram":"16GB"}');
    expect(legacy.flatSpecs).toEqual({ cpu: 'Core i3-12100F', ram: '16GB' });
    expect(legacy.richProfile.version).toBe(2);
    expect(legacy.richProfile.richBlocks.length).toBe(0);

    const pcTpl = getRichProfileTemplate('IND-PC', 'PC Storm E');
    pcTpl.defaultWarehouseBin = { warehouseCode: 'WH-PC', locationCode: 'KHU-A-KE01-T2', locationNote: 'Kệ VGA' };

    const serialized = serializeProductSpecificationsEnvelope({ cpu: 'Core i3-12100F', ram: '16GB' }, pcTpl);
    const parsed = parseProductSpecificationsEnvelope(serialized);

    expect(parsed.flatSpecs.cpu).toBe('Core i3-12100F');
    expect(parsed.flatSpecs.ram).toBe('16GB');
    expect(parsed.richProfile.repeatingTables.length).toBe(1);
    expect(parsed.richProfile.richBlocks.length).toBeGreaterThanOrEqual(4);
    expect(parsed.richProfile.defaultWarehouseBin.locationCode).toBe('KHU-A-KE01-T2');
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

    expect(result.specs['Chất liệu & Tuổi vàng']).toBe('Vàng 14K (Au 585)');
    expect(result.specs['Bảo hành']).toBe('Trọn đời');
    expect(result.specs['Trọng lượng tham khảo']).toBeUndefined();
    expect(result.specs.costPrice).toBeUndefined();
    expect(result.specs.locationCode).toBeUndefined();
    expect(result.specs.binCode).toBeUndefined();
    expect(result.richProfile.defaultWarehouseBin).toBeUndefined();
    expect(result.richProfile.repeatingTables.length).toBe(1);
    expect(result.richProfile.sizeGuide.rows.length).toBeGreaterThanOrEqual(5);
  });

  test('normalizeStorefrontDisplayConfig always forces exposeInternalWarehouseBin=false and filters forbidden publicSpecKeys', () => {
    const defaultPc = getDefaultStorefrontDisplayConfig('IND-PC');
    expect(defaultPc.layoutPreset).toBe('TECH_SHOWCASE');
    expect(defaultPc.sections.exposeInternalWarehouseBin).toBe(false);

    const defaultJew = getDefaultStorefrontDisplayConfig('IND-JEWELRY');
    expect(defaultJew.layoutPreset).toBe('LUXURY_ATELIER');

    const tampered = normalizeStorefrontDisplayConfig(
      {
        layoutPreset: 'INVALID_PRESET',
        sections: { exposeInternalWarehouseBin: true, showRichDescription: false },
        publicSpecKeys: ['cpu', 'locationCode', 'costPrice', 'ram'],
      },
      'IND-PC'
    );

    expect(tampered.layoutPreset).toBe('TECH_SHOWCASE');
    expect(tampered.sections.exposeInternalWarehouseBin).toBe(false);
    expect(tampered.sections.showRichDescription).toBe(false);
    expect(tampered.publicSpecKeys).toEqual(['cpu', 'ram']);
  });
});
