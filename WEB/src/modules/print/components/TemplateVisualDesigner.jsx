import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import {
  ArrowDown,
  ArrowUp,
  Copy,
  Eye,
  EyeOff,
  GripVertical,
  Image as ImageIcon,
  Lock,
  Plus,
  RefreshCw,
  Save,
  Shield,
  Tag,
  Trash2,
  UploadCloud,
  X,
} from 'lucide-react';
import { printService } from '../../../services/printService';

const BLOCK_CATALOG = [
  { type: 'TEXT', label: 'Đoạn văn bản tự do', desc: 'Hỗ trợ biến {{Field.Path}}' },
  { type: 'FIELD_GRID', label: 'Lưới thông tin (1–3 cột)', desc: 'Cặp Nhãn : Giá trị động' },
  { type: 'ITEMS_TABLE', label: 'Bảng chi tiết dòng hàng', desc: 'Thêm/sắp xếp cột từ Dataset' },
  { type: 'SUMMARY', label: 'Tổng thanh toán & Bằng chữ', desc: 'Cộng tiền, VAT, chiết khấu' },
  { type: 'SIGNATURES', label: 'Khối chữ ký (1–3 bên)', desc: 'Khách hàng / Thủ kho / Kế toán' },
  { type: 'IMAGE', label: 'Logo / Hình ảnh', desc: 'Upload PNG/JPG ≤ 150KB hoặc HTTPS' },
  { type: 'DIVIDER', label: 'Đường kẻ phân cách', desc: 'Nét đứt hoặc nét liền' },
];

const BLOCK_TYPE_NAMES = {
  HEADER: 'Tiêu đề chứng từ',
  IMAGE: 'Logo / Hình ảnh',
  FIELD_GRID: 'Lưới thông tin',
  TEXT: 'Văn bản tự do',
  ITEMS_TABLE: 'Bảng chi tiết hàng',
  SUMMARY: 'Tổng hợp thanh toán',
  SIGNATURES: 'Khối chữ ký',
  QR_VERIFY: 'Mã xác thực & Kiểm soát in',
  DIVIDER: 'Đường kẻ phân cách',
};

function safeParseJson(str, fallback = {}) {
  try {
    return str ? JSON.parse(str) : fallback;
  } catch {
    return fallback;
  }
}

function makeBlockId(prefix) {
  return `${prefix}-${Math.random().toString(36).slice(2, 8)}`;
}

function upgradeV1ToV2Layout(v1) {
  if (v1 && v1.schemaVersion === '2.0' && Array.isArray(v1.blocks)) {
    return v1;
  }
  const src = v1 || {};
  const cols = Array.isArray(src.columns) && src.columns.length > 0
    ? src.columns.map((c) => ({
        key: c.key || 'ProductName',
        label: c.label || c.key || 'Cột',
        align: c.align || 'left',
        visible: c.visible !== false,
        widthPct: Number(c.widthPct) || 0,
      }))
    : [
        { key: 'RowIndex', label: 'STT', align: 'center', visible: true, widthPct: 8 },
        { key: 'ProductName', label: 'Hàng hóa', align: 'left', visible: true, widthPct: 42 },
        { key: 'Qty', label: 'SL', align: 'right', visible: true, widthPct: 12 },
        { key: 'UnitPrice', label: 'Đơn giá', align: 'right', visible: true, widthPct: 18 },
        { key: 'LineTotal', label: 'Thành tiền', align: 'right', visible: true, widthPct: 20 },
      ];

  const blocks = [
    {
      id: 'blk-header',
      type: 'HEADER',
      visible: true,
      props: {
        showOrgName: true,
        showTaxCode: src.showTaxCode !== false,
        showAddress: true,
        showHotline: true,
        title: src.title || 'CHỨNG TỪ / HÓA ĐƠN',
        subtitle: src.subtitle || '',
        showDocMeta: true,
        align: 'center',
      },
    },
    {
      id: 'blk-meta',
      type: 'FIELD_GRID',
      visible: src.showCustomer !== false,
      props: {
        columns: 2,
        fields: [
          { label: 'Khách hàng', path: 'Customer.FullName' },
          { label: 'Điện thoại', path: 'Customer.Phone' },
          { label: 'MST người mua', path: 'Customer.TaxCode' },
          { label: 'Nhân viên', path: 'Order.CashierName' },
        ],
      },
    },
    {
      id: 'blk-items',
      type: 'ITEMS_TABLE',
      visible: true,
      props: {
        showHeader: true,
        showSkuSubline: true,
        showSerialSubline: Boolean(src.showWarrantyInfo),
        columns: cols,
      },
    },
    {
      id: 'blk-summary',
      type: 'SUMMARY',
      visible: true,
      props: {
        showSubTotal: true,
        showDiscount: true,
        showTax: true,
        showBuyback: true,
        showGrandTotal: true,
        showAmountWords: true,
        grandTotalLabel: 'TỔNG THANH TOÁN',
      },
    },
  ];

  if (src.showSignatures) {
    blocks.push({
      id: 'blk-sigs',
      type: 'SIGNATURES',
      visible: true,
      props: {
        slots: [
          { title: 'KHÁCH HÀNG', note: src.buyerSignNote || '(Ký, ghi rõ họ tên)' },
          { title: 'ĐẠI DIỆN ĐƠN VỊ', note: src.sellerSignNote || '(Ký, đóng dấu)' },
        ],
      },
    });
  }

  blocks.push({
    id: 'blk-verify',
    type: 'QR_VERIFY',
    visible: src.showQrVerify !== false,
    complianceLocked: true,
    props: { showHash: true, showActor: true },
  });

  if (src.footerNote) {
    blocks.push({
      id: 'blk-footer',
      type: 'TEXT',
      visible: true,
      props: {
        content: src.footerNote,
        align: 'center',
        fontSizePx: 10,
        bold: false,
        italic: true,
        boxed: false,
      },
    });
  }

  return {
    schemaVersion: '2.0',
    theme: {
      fontFamily: 'sans',
      baseFontSizePx: 12,
      primaryColor: '#0f172a',
      accentColor: '#1e3a8a',
    },
    blocks,
  };
}

function createDefaultBlock(type) {
  switch (type) {
    case 'TEXT':
      return {
        id: makeBlockId('txt'),
        type: 'TEXT',
        visible: true,
        props: {
          content: 'Ghi chú chứng từ {{Order.OrderNo}} — Khách hàng: {{Customer.FullName}}',
          align: 'left',
          fontSizePx: 11,
          bold: false,
          italic: false,
          boxed: true,
        },
      };
    case 'FIELD_GRID':
      return {
        id: makeBlockId('grid'),
        type: 'FIELD_GRID',
        visible: true,
        props: {
          columns: 2,
          fields: [
            { label: 'Khách hàng', path: 'Customer.FullName' },
            { label: 'Số điện thoại', path: 'Customer.Phone' },
          ],
        },
      };
    case 'ITEMS_TABLE':
      return {
        id: makeBlockId('tbl'),
        type: 'ITEMS_TABLE',
        visible: true,
        props: {
          showHeader: true,
          showSkuSubline: true,
          showSerialSubline: true,
          columns: [
            { key: 'RowIndex', label: 'STT', align: 'center', visible: true, widthPct: 8 },
            { key: 'ProductName', label: 'Hàng hóa', align: 'left', visible: true, widthPct: 42 },
            { key: 'Qty', label: 'SL', align: 'right', visible: true, widthPct: 12 },
            { key: 'UnitPrice', label: 'Đơn giá', align: 'right', visible: true, widthPct: 18 },
            { key: 'LineTotal', label: 'Thành tiền', align: 'right', visible: true, widthPct: 20 },
          ],
        },
      };
    case 'SUMMARY':
      return {
        id: makeBlockId('sum'),
        type: 'SUMMARY',
        visible: true,
        props: {
          showSubTotal: true,
          showDiscount: true,
          showTax: true,
          showBuyback: true,
          showGrandTotal: true,
          showAmountWords: true,
          grandTotalLabel: 'TỔNG THANH TOÁN',
        },
      };
    case 'SIGNATURES':
      return {
        id: makeBlockId('sig'),
        type: 'SIGNATURES',
        visible: true,
        props: {
          slots: [
            { title: 'NGƯỜI LẬP PHIẾU', note: '(Ký, ghi rõ họ tên)' },
            { title: 'THỦ KHO / KẾ TOÁN', note: '(Ký, đóng dấu)' },
          ],
        },
      };
    case 'IMAGE':
      return {
        id: makeBlockId('img'),
        type: 'IMAGE',
        visible: true,
        props: { src: '', alt: 'Logo cửa hàng', widthMm: 28, align: 'center' },
      };
    case 'DIVIDER':
    default:
      return {
        id: makeBlockId('div'),
        type: 'DIVIDER',
        visible: true,
        props: { style: 'dashed', marginPx: 8 },
      };
  }
}

export default function TemplateVisualDesigner({
  template,
  version,
  dataset,
  isReadOnly,
  canSave,
  canPublish,
  onClose,
  onSaved,
}) {
  const isBarTender = template?.engineType === 'BARTENDER_BTW';
  const rawLayout = useMemo(() => safeParseJson(version?.layoutJson, {}), [version?.layoutJson]);
  const rawPaper = useMemo(() => safeParseJson(version?.paperConfigJson, { size: template?.paperSize || 'A5', widthMm: 148 }), [version?.paperConfigJson, template?.paperSize]);
  const schemaFields = useMemo(() => safeParseJson(dataset?.schemaFieldsJson, []), [dataset?.schemaFieldsJson]);
  const samplePayload = useMemo(() => safeParseJson(dataset?.samplePayloadJson, {}), [dataset?.samplePayloadJson]);

  const [templateName, setTemplateName] = useState(template?.templateName || '');
  const [paperSize, setPaperSize] = useState(template?.paperSize || rawPaper.size || 'A5');
  const [paperWidthMm, setPaperWidthMm] = useState(
    rawPaper.widthMm || (template?.paperSize === 'K80' ? 80 : template?.paperSize === 'A4' ? 210 : 148)
  );
  const [setAsDefaultOnPublish, setSetAsDefaultOnPublish] = useState(true);
  const [busy, setBusy] = useState(false);
  const [errorMsg, setErrorMsg] = useState('');

  // Report IR v2 State
  const [layoutV2, setLayoutV2] = useState(() => upgradeV1ToV2Layout(rawLayout));
  const [selectedBlockId, setSelectedBlockId] = useState(() => upgradeV1ToV2Layout(rawLayout).blocks?.[0]?.id || '');
  const [dragBlockIndex, setDragBlockIndex] = useState(null);
  const [previewHtml, setPreviewHtml] = useState('');
  const [previewLoading, setPreviewLoading] = useState(false);

  // BarTender 2021 Enterprise State (OBS-V11-001 dedicated editor)
  const [btwFileName, setBtwFileName] = useState(version?.btwFileName || rawLayout.btwFileName || 'TEM_35X22_3COL.btw');
  const [btPaper, setBtPaper] = useState({
    labelWidthMm: rawPaper.labelWidthMm || 35,
    labelHeightMm: rawPaper.labelHeightMm || 22,
    columnsPerRow: rawPaper.columnsPerRow || 3,
    horizontalGapMm: rawPaper.horizontalGapMm || 2,
    verticalGapMm: rawPaper.verticalGapMm || 2,
    dpi: rawPaper.dpi || 203,
  });
  const [btMappedFields, setBtMappedFields] = useState(() =>
    Array.isArray(rawLayout.mappedFields)
      ? rawLayout.mappedFields
      : ['SKU', 'ProductName', 'Barcode', 'SalePrice', 'SerialNo', 'BatchNo', 'ExpiryDate', 'CompanyName']
  );

  const previewTimerRef = useRef(null);

  const groupedFields = useMemo(() => {
    const groups = {};
    (Array.isArray(schemaFields) ? schemaFields : []).forEach((f) => {
      const g = f.group || 'Chung';
      if (!groups[g]) groups[g] = [];
      groups[g].push(f);
    });
    return groups;
  }, [schemaFields]);

  const lineDatasetFields = useMemo(
    () => (Array.isArray(schemaFields) ? schemaFields : []).filter((f) => String(f.path || '').startsWith('Lines[].')),
    [schemaFields]
  );

  const selectedBlock = useMemo(
    () => layoutV2.blocks.find((b) => b.id === selectedBlockId) || layoutV2.blocks[0] || null,
    [layoutV2.blocks, selectedBlockId]
  );

  const buildPayloadStrings = useCallback(() => {
    if (isBarTender) {
      return {
        paperConfigJson: JSON.stringify({ ...btPaper, printerEngine: 'BARTENDER_2021_ENTERPRISE' }),
        layoutJson: JSON.stringify({
          schemaVersion: '1.0',
          engine: 'BARTENDER_2021_ENTERPRISE',
          btwFileName,
          dataBindingMode: 'NAMED_SUBSTRINGS_OR_CSV_OVERRIDE',
          mappedFields: btMappedFields,
        }),
        paperSizeValue: `${btPaper.labelWidthMm}x${btPaper.labelHeightMm}mmx${btPaper.columnsPerRow}`,
        btwFileNameValue: btwFileName,
      };
    }

    return {
      paperConfigJson: JSON.stringify({
        ...rawPaper,
        size: paperSize,
        widthMm: Number(paperWidthMm) || 148,
        marginsMm: rawPaper.marginsMm || (Number(paperWidthMm) <= 85 ? { top: 4, right: 4, bottom: 4, left: 4 } : { top: 8, right: 8, bottom: 8, left: 8 }),
      }),
      layoutJson: JSON.stringify(layoutV2),
      paperSizeValue: paperSize,
      btwFileNameValue: null,
    };
  }, [isBarTender, btPaper, btwFileName, btMappedFields, rawPaper, paperSize, paperWidthMm, layoutV2]);

  const runServerPreview = useCallback(async () => {
    if (isBarTender) return;
    setPreviewLoading(true);
    try {
      const { layoutJson, paperConfigJson } = buildPayloadStrings();
      const res = await printService.previewTemplate({
        templateId: template.templateId,
        layoutJson,
        paperConfigJson,
        payload: samplePayload,
      });
      setPreviewHtml(res?.data?.renderedHtml || res?.renderedHtml || '');
      setErrorMsg('');
    } catch (err) {
      setErrorMsg(err.message || 'Không thể render xem trước từ PrintService.');
    } finally {
      setPreviewLoading(false);
    }
  }, [isBarTender, buildPayloadStrings, template.templateId, samplePayload]);

  // Debounced auto-preview (450ms) cho Report IR v2
  useEffect(() => {
    if (isBarTender) return undefined;
    if (previewTimerRef.current) clearTimeout(previewTimerRef.current);
    previewTimerRef.current = setTimeout(() => {
      runServerPreview();
    }, 450);
    return () => {
      if (previewTimerRef.current) clearTimeout(previewTimerRef.current);
    };
  }, [isBarTender, layoutV2, paperSize, paperWidthMm, runServerPreview]);

  const updateBlock = (blockId, updater) => {
    setLayoutV2((prev) => ({
      ...prev,
      blocks: prev.blocks.map((b) => (b.id === blockId ? updater(b) : b)),
    }));
  };

  const addBlock = (type) => {
    if (isReadOnly) return;
    const blk = createDefaultBlock(type);
    setLayoutV2((prev) => ({ ...prev, blocks: [...prev.blocks, blk] }));
    setSelectedBlockId(blk.id);
  };

  const moveBlock = (index, delta) => {
    if (isReadOnly) return;
    setLayoutV2((prev) => {
      const target = index + delta;
      if (target < 0 || target >= prev.blocks.length) return prev;
      const arr = [...prev.blocks];
      const [item] = arr.splice(index, 1);
      arr.splice(target, 0, item);
      return { ...prev, blocks: arr };
    });
  };

  const duplicateBlock = (blk) => {
    if (isReadOnly || blk.complianceLocked) return;
    const copy = JSON.parse(JSON.stringify(blk));
    copy.id = makeBlockId(blk.type.toLowerCase());
    setLayoutV2((prev) => ({ ...prev, blocks: [...prev.blocks, copy] }));
    setSelectedBlockId(copy.id);
  };

  const removeBlock = (blk) => {
    if (isReadOnly || blk.complianceLocked) return;
    setLayoutV2((prev) => {
      const next = prev.blocks.filter((b) => b.id !== blk.id);
      if (selectedBlockId === blk.id) setSelectedBlockId(next[0]?.id || '');
      return { ...prev, blocks: next };
    });
  };

  const insertDatasetField = (field, targetBlockId = null) => {
    if (isReadOnly || !field?.path) return;
    const isLineField = String(field.path).startsWith('Lines[].');
    const cleanKey = isLineField ? field.path.replace(/^Lines\[\]\./, '') : field.path;

    if (isLineField) {
      const tblBlock =
        layoutV2.blocks.find((b) => b.id === (targetBlockId || selectedBlockId) && b.type === 'ITEMS_TABLE') ||
        layoutV2.blocks.find((b) => b.type === 'ITEMS_TABLE');
      if (!tblBlock) {
        const created = createDefaultBlock('ITEMS_TABLE');
        created.props.columns.push({ key: cleanKey, label: field.label || cleanKey, align: 'left', visible: true, widthPct: 14 });
        setLayoutV2((prev) => ({ ...prev, blocks: [...prev.blocks, created] }));
        setSelectedBlockId(created.id);
        return;
      }
      updateBlock(tblBlock.id, (b) => ({
        ...b,
        props: {
          ...b.props,
          columns: [
            ...(b.props.columns || []),
            {
              key: cleanKey,
              label: field.label || cleanKey,
              align: field.type === 'CURRENCY' || field.type === 'NUMBER' ? 'right' : 'left',
              visible: true,
              widthPct: 15,
            },
          ],
        },
      }));
      setSelectedBlockId(tblBlock.id);
      return;
    }

    const activeBlk = layoutV2.blocks.find((b) => b.id === (targetBlockId || selectedBlockId));
    if (activeBlk?.type === 'TEXT') {
      updateBlock(activeBlk.id, (b) => ({
        ...b,
        props: { ...b.props, content: `${b.props.content || ''}${b.props.content ? ' ' : ''}{{${field.path}}}` },
      }));
      return;
    }
    if (activeBlk?.type === 'HEADER') {
      updateBlock(activeBlk.id, (b) => ({
        ...b,
        props: { ...b.props, subtitle: `${b.props.subtitle || ''}${b.props.subtitle ? ' · ' : ''}{{${field.path}}}` },
      }));
      return;
    }
    const gridBlk =
      (activeBlk?.type === 'FIELD_GRID' ? activeBlk : null) ||
      layoutV2.blocks.find((b) => b.type === 'FIELD_GRID');
    if (gridBlk) {
      updateBlock(gridBlk.id, (b) => ({
        ...b,
        props: {
          ...b.props,
          fields: [...(b.props.fields || []), { label: field.label || field.path, path: field.path }],
        },
      }));
      setSelectedBlockId(gridBlk.id);
    } else {
      const created = createDefaultBlock('FIELD_GRID');
      created.props.fields = [{ label: field.label || field.path, path: field.path }];
      setLayoutV2((prev) => ({ ...prev, blocks: [...prev.blocks, created] }));
      setSelectedBlockId(created.id);
    }
  };

  const handleBlockDrop = (targetIdx, e) => {
    e.preventDefault();
    if (isReadOnly) return;
    const fieldJson = e.dataTransfer.getData('application/x-erp-field');
    if (fieldJson) {
      const field = safeParseJson(fieldJson, null);
      if (field) insertDatasetField(field, layoutV2.blocks[targetIdx]?.id);
      return;
    }
    const newBlkType = e.dataTransfer.getData('application/x-erp-new-block');
    if (newBlkType) {
      const blk = createDefaultBlock(newBlkType);
      setLayoutV2((prev) => {
        const arr = [...prev.blocks];
        arr.splice(targetIdx, 0, blk);
        return { ...prev, blocks: arr };
      });
      setSelectedBlockId(blk.id);
      return;
    }
    if (dragBlockIndex !== null && dragBlockIndex !== targetIdx) {
      setLayoutV2((prev) => {
        const arr = [...prev.blocks];
        const [moved] = arr.splice(dragBlockIndex, 1);
        arr.splice(targetIdx, 0, moved);
        return { ...prev, blocks: arr };
      });
    }
    setDragBlockIndex(null);
  };

  const handleImageFileUpload = (blockId, file) => {
    if (!file) return;
    const allowed = ['image/png', 'image/jpeg', 'image/webp'];
    if (!allowed.includes(file.type)) {
      setErrorMsg('Chỉ chấp nhận ảnh PNG, JPEG hoặc WEBP.');
      return;
    }
    if (file.size > 150 * 1024) {
      setErrorMsg('Dung lượng ảnh phải ≤ 150 KB để đảm bảo tốc độ in nhanh.');
      return;
    }
    const reader = new FileReader();
    reader.onload = () => {
      updateBlock(blockId, (b) => ({ ...b, props: { ...b.props, src: String(reader.result || '') } }));
      setErrorMsg('');
    };
    reader.readAsDataURL(file);
  };

  const handleSave = async (andPublish = false) => {
    setBusy(true);
    setErrorMsg('');
    try {
      const { layoutJson, paperConfigJson, paperSizeValue, btwFileNameValue } = buildPayloadStrings();
      await printService.saveDraftVersion(template.templateId, version.versionId, {
        templateName: templateName.trim() || template.templateName,
        paperSize: paperSizeValue,
        paperConfigJson,
        layoutJson,
        btwFileName: btwFileNameValue,
        changeSummary: isBarTender
          ? `Cập nhật cấu hình BarTender 2021 (${btwFileNameValue})`
          : 'Cập nhật bố cục Visual Designer v2.0',
      });
      if (andPublish) {
        await printService.publishVersion(template.templateId, version.versionId, setAsDefaultOnPublish);
      }
      onSaved?.(andPublish, templateName);
    } catch (err) {
      setErrorMsg(err.message || 'Không thể lưu/xuất bản mẫu in.');
    } finally {
      setBusy(false);
    }
  };

  return (
    <div
      role="dialog"
      aria-modal="true"
      aria-label="Trình thiết kế mẫu in động"
      style={{
        position: 'fixed',
        inset: 0,
        zIndex: 1300,
        background: 'rgba(15, 23, 42, 0.75)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        padding: '0.75rem',
      }}
    >
      <div
        className="card"
        style={{
          width: '100%',
          maxWidth: 1380,
          height: '94vh',
          display: 'flex',
          flexDirection: 'column',
          padding: '1rem',
          background: 'var(--bg-surface)',
          border: '1px solid var(--border-subtle)',
          overflow: 'hidden',
        }}
      >
        {/* TOP TOOLBAR */}
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 10, flexWrap: 'wrap', paddingBottom: '0.7rem', borderBottom: '1px solid var(--border-subtle)' }}>
          <div>
            <h3 style={{ margin: 0, display: 'flex', alignItems: 'center', gap: 8 }}>
              {isBarTender ? <Tag size={17} /> : null}
              {isBarTender ? 'Cấu hình Tem BarTender 2021 (.btw):' : 'Trình Thiết kế Kéo-Thả (IR v2.0):'}{' '}
              <code>{template.templateCode}</code>
              <span className="badge badge-info">v{version.versionNo} · {version.status}</span>
              <span className="badge badge-secondary">{template.scopeLevel}</span>
            </h3>
            {isReadOnly && (
              <small style={{ color: 'var(--warning)' }}>
                Chế độ chỉ đọc (mẫu SYSTEM hoặc phiên bản đã xuất bản). Hãy bấm &quot;Nhân bản&quot; để tạo bản tùy biến của riêng bạn hoặc cửa hàng.
              </small>
            )}
          </div>

          <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
            {!isBarTender && (
              <button type="button" className="btn-outline" onClick={runServerPreview} disabled={previewLoading}>
                <RefreshCw size={14} /> {previewLoading ? 'Đang render...' : 'Cập nhật xem trước'}
              </button>
            )}
            {!isReadOnly && canSave && (
              <button type="button" className="btn-outline" disabled={busy} onClick={() => handleSave(false)}>
                <Save size={14} /> Lưu nháp
              </button>
            )}
            {!isReadOnly && canPublish && (
              <>
                <label style={{ display: 'inline-flex', alignItems: 'center', gap: 5, fontSize: '0.8rem' }}>
                  <input type="checkbox" checked={setAsDefaultOnPublish} onChange={(e) => setSetAsDefaultOnPublish(e.target.checked)} />
                  Đặt làm mặc định
                </label>
                <button type="button" className="btn-primary" disabled={busy} onClick={() => handleSave(true)}>
                  <UploadCloud size={14} /> Xuất bản chính thức
                </button>
              </>
            )}
            <button type="button" className="btn-outline" onClick={onClose}><X size={16} /></button>
          </div>
        </div>

        {errorMsg && (
          <div className="alert-banner error" style={{ marginTop: '0.6rem', fontSize: '0.83rem' }}>
            <span>{errorMsg}</span>
          </div>
        )}

        {/* DEDICATED BARTENDER 2021 ENTERPRISE EDITOR */}
        {isBarTender ? (
          <div style={{ flex: 1, overflowY: 'auto', display: 'grid', gridTemplateColumns: '1.1fr 0.9fr', gap: '1rem', paddingTop: '0.9rem' }}>
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.65rem' }}>
                <div className="input-field">
                  <label>Tên hiển thị mẫu tem</label>
                  <input disabled={isReadOnly} value={templateName} onChange={(e) => setTemplateName(e.target.value)} />
                </div>
                <div className="input-field">
                  <label>Tên tệp BarTender (.btw)</label>
                  <input disabled={isReadOnly} value={btwFileName} onChange={(e) => setBtwFileName(e.target.value)} placeholder="VD: TEM_35X22_3COL.btw" />
                </div>
              </div>

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(3, 1fr)', gap: '0.6rem' }}>
                <div className="input-field">
                  <label>Rộng tem (mm)</label>
                  <input type="number" disabled={isReadOnly} value={btPaper.labelWidthMm} onChange={(e) => setBtPaper((p) => ({ ...p, labelWidthMm: Number(e.target.value) }))} />
                </div>
                <div className="input-field">
                  <label>Cao tem (mm)</label>
                  <input type="number" disabled={isReadOnly} value={btPaper.labelHeightMm} onChange={(e) => setBtPaper((p) => ({ ...p, labelHeightMm: Number(e.target.value) }))} />
                </div>
                <div className="input-field">
                  <label>Số cột / hàng</label>
                  <input type="number" min={1} max={10} disabled={isReadOnly} value={btPaper.columnsPerRow} onChange={(e) => setBtPaper((p) => ({ ...p, columnsPerRow: Number(e.target.value) }))} />
                </div>
                <div className="input-field">
                  <label>Khe ngang (mm)</label>
                  <input type="number" disabled={isReadOnly} value={btPaper.horizontalGapMm} onChange={(e) => setBtPaper((p) => ({ ...p, horizontalGapMm: Number(e.target.value) }))} />
                </div>
                <div className="input-field">
                  <label>Khe dọc (mm)</label>
                  <input type="number" disabled={isReadOnly} value={btPaper.verticalGapMm} onChange={(e) => setBtPaper((p) => ({ ...p, verticalGapMm: Number(e.target.value) }))} />
                </div>
                <div className="input-field">
                  <label>Độ phân giải (DPI)</label>
                  <select disabled={isReadOnly} value={btPaper.dpi} onChange={(e) => setBtPaper((p) => ({ ...p, dpi: Number(e.target.value) }))}>
                    <option value={203}>203 DPI</option>
                    <option value={300}>300 DPI</option>
                    <option value={600}>600 DPI</option>
                  </select>
                </div>
              </div>

              <div className="card" style={{ padding: '0.85rem', background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)' }}>
                <strong style={{ display: 'block', marginBottom: '0.5rem' }}>
                  Ánh xạ Named Data Sources (<code>{template.datasetCode}</code> → tệp <code>.btw</code>)
                </strong>
                <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(210px, 1fr))', gap: '0.45rem' }}>
                  {schemaFields.map((f) => {
                    const checked = btMappedFields.includes(f.path);
                    return (
                      <label key={f.path} style={{ display: 'flex', alignItems: 'center', gap: 6, fontSize: '0.82rem', cursor: isReadOnly ? 'default' : 'pointer' }}>
                        <input
                          type="checkbox"
                          disabled={isReadOnly}
                          checked={checked}
                          onChange={(e) => {
                            if (e.target.checked) setBtMappedFields((prev) => [...new Set([...prev, f.path])]);
                            else setBtMappedFields((prev) => prev.filter((x) => x !== f.path));
                          }}
                        />
                        <span>
                          <code>{f.path}</code> — {f.label}
                          {f.requiredPermission ? ' 🛡️' : ''}
                        </span>
                      </label>
                    );
                  })}
                </div>
              </div>
            </div>

            <div className="card" style={{ padding: '0.9rem', background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)', overflow: 'auto' }}>
              <h4 style={{ marginTop: 0 }}>Gói dữ liệu mẫu đẩy sang BarTender 2021 Enterprise</h4>
              <p className="text-muted" style={{ fontSize: '0.8rem' }}>
                Các Named SubStrings dưới đây sẽ được ánh xạ tự động khi in đơn lẻ hoặc xuất CSV UTF-8 Database Override khi in hàng loạt theo Serial/IMEI.
              </p>
              <pre style={{ fontSize: '0.78rem', background: 'var(--bg-surface)', padding: '0.75rem', borderRadius: 8, overflowX: 'auto' }}>
                {JSON.stringify(
                  {
                    engine: 'BARTENDER_2021_ENTERPRISE',
                    btwFileName,
                    paper: btPaper,
                    namedSubStrings: Object.fromEntries(
                      btMappedFields.map((k) => [k, samplePayload?.[k] ?? `{{${k}}}`])
                    ),
                  },
                  null,
                  2
                )}
              </pre>
            </div>
          </div>
        ) : (
          /* 3-COLUMN VISUAL DRAG-AND-DROP REPORT DESIGNER */
          <div style={{ flex: 1, minHeight: 0, display: 'grid', gridTemplateColumns: '275px 1fr 410px', gap: '0.85rem', paddingTop: '0.75rem' }}>
            {/* COLUMN 1: BLOCK CATALOG & DATASET FIELDS */}
            <div style={{ overflowY: 'auto', paddingRight: 4, display: 'flex', flexDirection: 'column', gap: '0.75rem', borderRight: '1px solid var(--border-subtle)' }}>
              <div>
                <div style={{ fontSize: '0.78rem', fontWeight: 700, textTransform: 'uppercase', marginBottom: '0.4rem', color: 'var(--text-secondary)' }}>
                  1. Thêm Khối Nội dung (Kéo hoặc Bấm +)
                </div>
                <div style={{ display: 'flex', flexDirection: 'column', gap: '0.35rem' }}>
                  {BLOCK_CATALOG.map((item) => (
                    <div
                      key={item.type}
                      draggable={!isReadOnly}
                      onDragStart={(e) => e.dataTransfer.setData('application/x-erp-new-block', item.type)}
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        padding: '0.45rem 0.55rem',
                        borderRadius: 8,
                        background: 'var(--bg-muted)',
                        border: '1px solid var(--border-subtle)',
                        cursor: isReadOnly ? 'default' : 'grab',
                      }}
                    >
                      <div>
                        <div style={{ fontSize: '0.8rem', fontWeight: 600 }}>{item.label}</div>
                        <div style={{ fontSize: '0.7rem', color: 'var(--text-secondary)' }}>{item.desc}</div>
                      </div>
                      {!isReadOnly && (
                        <button type="button" className="btn-outline" style={{ padding: '0.2rem 0.35rem' }} onClick={() => addBlock(item.type)} title="Thêm vào cuối mẫu">
                          <Plus size={13} />
                        </button>
                      )}
                    </div>
                  ))}
                </div>
              </div>

              <div>
                <div style={{ fontSize: '0.78rem', fontWeight: 700, textTransform: 'uppercase', marginBottom: '0.4rem', color: 'var(--text-secondary)' }}>
                  2. Kho Trường Dữ liệu (<code>{template.datasetCode}</code>)
                </div>
                <div style={{ fontSize: '0.72rem', color: 'var(--text-secondary)', marginBottom: '0.45rem' }}>
                  Kéo trường thả vào Block giữa hoặc bấm <strong>+</strong> để chèn nhanh (<code>Lines[].*</code> tự thêm cột bảng).
                </div>
                {Object.entries(groupedFields).map(([groupName, fields]) => (
                  <div key={groupName} style={{ marginBottom: '0.6rem' }}>
                    <div style={{ fontSize: '0.74rem', fontWeight: 700, marginBottom: '0.25rem', color: 'var(--primary)' }}>{groupName}</div>
                    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.25rem' }}>
                      {fields.map((f) => (
                        <div
                          key={f.path}
                          draggable={!isReadOnly}
                          onDragStart={(e) => e.dataTransfer.setData('application/x-erp-field', JSON.stringify(f))}
                          style={{
                            display: 'flex',
                            justifyContent: 'space-between',
                            alignItems: 'center',
                            gap: 4,
                            padding: '0.32rem 0.48rem',
                            borderRadius: 6,
                            background: 'var(--bg-muted)',
                            border: '1px solid var(--border-subtle)',
                            fontSize: '0.76rem',
                            cursor: isReadOnly ? 'default' : 'grab',
                          }}
                        >
                          <div style={{ minWidth: 0 }}>
                            <div style={{ fontWeight: 600, display: 'flex', alignItems: 'center', gap: 4 }}>
                              <span>{f.label}</span>
                              {f.complianceLocked && <Lock size={11} title="Trường pháp lý bắt buộc" />}
                              {f.requiredPermission && <Shield size={11} style={{ color: 'var(--warning)' }} title={`Yêu cầu quyền ${f.requiredPermission}`} />}
                            </div>
                            <code style={{ fontSize: '0.69rem', color: 'var(--text-secondary)' }}>{`{{${f.path}}}`}</code>
                          </div>
                          {!isReadOnly && (
                            <button type="button" className="btn-outline" style={{ padding: '0.16rem 0.32rem' }} onClick={() => insertDatasetField(f)} title="Chèn trường vào khối đang chọn">
                              <Plus size={12} />
                            </button>
                          )}
                        </div>
                      ))}
                    </div>
                  </div>
                ))}
              </div>
            </div>

            {/* COLUMN 2: CANVAS BLOCK STACK + SELECTED BLOCK INSPECTOR */}
            <div style={{ overflowY: 'auto', paddingRight: 4, display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
              {/* Paper & Theme Config */}
              <div style={{ display: 'grid', gridTemplateColumns: '1.6fr 100px 85px 80px 95px', gap: '0.45rem', alignItems: 'end', padding: '0.6rem', borderRadius: 8, background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)' }}>
                <div className="input-field" style={{ margin: 0 }}>
                  <label style={{ fontSize: '0.73rem' }}>Tên mẫu in</label>
                  <input disabled={isReadOnly} value={templateName} onChange={(e) => setTemplateName(e.target.value)} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label style={{ fontSize: '0.73rem' }}>Khổ giấy</label>
                  <select disabled={isReadOnly} value={paperSize} onChange={(e) => {
                    const sz = e.target.value;
                    setPaperSize(sz);
                    setPaperWidthMm(sz === 'K80' ? 80 : sz === 'K58' ? 58 : sz === 'A4' ? 210 : 148);
                  }}>
                    <option value="K80">K80</option>
                    <option value="K58">K58</option>
                    <option value="A5">A5</option>
                    <option value="A4">A4</option>
                  </select>
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label style={{ fontSize: '0.73rem' }}>Rộng (mm)</label>
                  <input type="number" disabled={isReadOnly} value={paperWidthMm} onChange={(e) => setPaperWidthMm(Number(e.target.value))} />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label style={{ fontSize: '0.73rem' }}>Cỡ chữ</label>
                  <input
                    type="number"
                    min={8}
                    max={20}
                    disabled={isReadOnly}
                    value={layoutV2.theme?.baseFontSizePx || 12}
                    onChange={(e) => setLayoutV2((p) => ({ ...p, theme: { ...p.theme, baseFontSizePx: Number(e.target.value) || 12 } }))}
                  />
                </div>
                <div className="input-field" style={{ margin: 0 }}>
                  <label style={{ fontSize: '0.73rem' }}>Font chữ</label>
                  <select
                    disabled={isReadOnly}
                    value={layoutV2.theme?.fontFamily || 'sans'}
                    onChange={(e) => setLayoutV2((p) => ({ ...p, theme: { ...p.theme, fontFamily: e.target.value } }))}
                  >
                    <option value="sans">Sans</option>
                    <option value="serif">Serif</option>
                    <option value="mono">Mono</option>
                  </select>
                </div>
              </div>

              {/* Draggable Block List */}
              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
                <div style={{ fontSize: '0.78rem', fontWeight: 700, color: 'var(--text-secondary)' }}>
                  CẤU TRÚC KHỐI TRÊN PHIẾU IN ({layoutV2.blocks.length} khối — kéo thả hoặc bấm ↑/↓ để đổi thứ tự)
                </div>
                {layoutV2.blocks.map((blk, idx) => {
                  const isSel = blk.id === selectedBlock?.id;
                  return (
                    <div
                      key={blk.id}
                      draggable={!isReadOnly}
                      onDragStart={() => setDragBlockIndex(idx)}
                      onDragOver={(e) => e.preventDefault()}
                      onDrop={(e) => handleBlockDrop(idx, e)}
                      onClick={() => setSelectedBlockId(blk.id)}
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        padding: '0.48rem 0.65rem',
                        borderRadius: 8,
                        border: isSel ? '2px solid var(--primary)' : '1px solid var(--border-subtle)',
                        background: isSel ? 'var(--bg-muted)' : 'var(--bg-surface)',
                        opacity: blk.visible === false ? 0.55 : 1,
                        cursor: 'pointer',
                      }}
                    >
                      <div style={{ display: 'flex', alignItems: 'center', gap: 7 }}>
                        <GripVertical size={14} style={{ color: 'var(--text-secondary)' }} />
                        <span className="badge badge-secondary" style={{ fontSize: '0.7rem' }}>{blk.type}</span>
                        <strong style={{ fontSize: '0.83rem' }}>{BLOCK_TYPE_NAMES[blk.type] || blk.type}</strong>
                        {blk.complianceLocked && <Lock size={12} title="Khối kiểm soát pháp lý (không được xóa)" />}
                      </div>
                      <div style={{ display: 'flex', gap: 3 }} onClick={(e) => e.stopPropagation()}>
                        {!isReadOnly && (
                          <>
                            <button type="button" className="btn-outline" style={{ padding: '0.18rem 0.3rem' }} disabled={idx === 0} onClick={() => moveBlock(idx, -1)} title="Đẩy lên">
                              <ArrowUp size={12} />
                            </button>
                            <button type="button" className="btn-outline" style={{ padding: '0.18rem 0.3rem' }} disabled={idx === layoutV2.blocks.length - 1} onClick={() => moveBlock(idx, 1)} title="Đẩy xuống">
                              <ArrowDown size={12} />
                            </button>
                            <button
                              type="button"
                              className="btn-outline"
                              style={{ padding: '0.18rem 0.3rem' }}
                              onClick={() => updateBlock(blk.id, (b) => ({ ...b, visible: b.visible === false }))}
                              title="Ẩn/Hiện khối"
                            >
                              {blk.visible === false ? <EyeOff size={12} /> : <Eye size={12} />}
                            </button>
                            {!blk.complianceLocked && (
                              <>
                                <button type="button" className="btn-outline" style={{ padding: '0.18rem 0.3rem' }} onClick={() => duplicateBlock(blk)} title="Nhân bản khối">
                                  <Copy size={12} />
                                </button>
                                <button type="button" className="btn-outline" style={{ padding: '0.18rem 0.3rem' }} onClick={() => removeBlock(blk)} title="Xóa khối">
                                  <Trash2 size={12} />
                                </button>
                              </>
                            )}
                          </>
                        )}
                      </div>
                    </div>
                  );
                })}
              </div>

              {/* SELECTED BLOCK PROPERTY INSPECTOR */}
              {selectedBlock && (
                <div style={{ padding: '0.85rem', borderRadius: 10, background: 'var(--bg-muted)', border: '1px solid var(--border-subtle)', display: 'flex', flexDirection: 'column', gap: '0.65rem' }}>
                  <div style={{ fontWeight: 700, fontSize: '0.85rem' }}>
                    Thuộc tính khối đang chọn: {BLOCK_TYPE_NAMES[selectedBlock.type] || selectedBlock.type}
                  </div>

                  {selectedBlock.type === 'HEADER' && (
                    <>
                      <div className="input-field" style={{ margin: 0 }}>
                        <label>Tiêu đề chính (hỗ trợ biến {'{{Company.Name}}'})</label>
                        <input
                          disabled={isReadOnly}
                          value={selectedBlock.props.title || ''}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, title: e.target.value } }))}
                        />
                      </div>
                      <div className="input-field" style={{ margin: 0 }}>
                        <label>Dòng phụ đề (Subtitle)</label>
                        <input
                          disabled={isReadOnly}
                          value={selectedBlock.props.subtitle || ''}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, subtitle: e.target.value } }))}
                        />
                      </div>
                      <div style={{ display: 'flex', gap: '0.9rem', flexWrap: 'wrap', fontSize: '0.8rem' }}>
                        {[
                          ['showOrgName', 'Tên cửa hàng'],
                          ['showTaxCode', 'MST'],
                          ['showAddress', 'Địa chỉ'],
                          ['showHotline', 'Hotline'],
                          ['showDocMeta', 'Số phiếu & ngày'],
                        ].map(([k, lbl]) => (
                          <label key={k} style={{ display: 'inline-flex', alignItems: 'center', gap: 5 }}>
                            <input
                              type="checkbox"
                              disabled={isReadOnly}
                              checked={selectedBlock.props[k] !== false}
                              onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, [k]: e.target.checked } }))}
                            />
                            {lbl}
                          </label>
                        ))}
                      </div>
                    </>
                  )}

                  {selectedBlock.type === 'TEXT' && (
                    <>
                      <div className="input-field" style={{ margin: 0 }}>
                        <label>Nội dung văn bản (bấm + bên cột trái để chèn biến {'{{Field.Path}}'})</label>
                        <textarea
                          rows={3}
                          disabled={isReadOnly}
                          value={selectedBlock.props.content || ''}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, content: e.target.value } }))}
                        />
                      </div>
                      <div style={{ display: 'flex', gap: '0.65rem', flexWrap: 'wrap', alignItems: 'center', fontSize: '0.8rem' }}>
                        <select
                          className="table-input"
                          disabled={isReadOnly}
                          value={selectedBlock.props.align || 'left'}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, align: e.target.value } }))}
                        >
                          <option value="left">Căn trái</option>
                          <option value="center">Căn giữa</option>
                          <option value="right">Căn phải</option>
                        </select>
                        <input
                          type="number"
                          className="table-input"
                          style={{ width: 72 }}
                          min={8}
                          max={26}
                          disabled={isReadOnly}
                          value={selectedBlock.props.fontSizePx || 11}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, fontSizePx: Number(e.target.value) || 11 } }))}
                        />
                        {[['bold', 'In đậm'], ['italic', 'In nghiêng'], ['boxed', 'Đóng khung']].map(([k, lbl]) => (
                          <label key={k} style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                            <input
                              type="checkbox"
                              disabled={isReadOnly}
                              checked={Boolean(selectedBlock.props[k])}
                              onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, [k]: e.target.checked } }))}
                            />
                            {lbl}
                          </label>
                        ))}
                      </div>
                    </>
                  )}

                  {selectedBlock.type === 'FIELD_GRID' && (
                    <>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        <label style={{ fontSize: '0.8rem' }}>
                          Số cột lưới:{' '}
                          <select
                            className="table-input"
                            disabled={isReadOnly}
                            value={selectedBlock.props.columns || 2}
                            onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, columns: Number(e.target.value) } }))}
                          >
                            <option value={1}>1 cột</option>
                            <option value={2}>2 cột</option>
                            <option value={3}>3 cột</option>
                          </select>
                        </label>
                        <small className="text-muted">Kéo trường từ cột trái vào khối này để thêm</small>
                      </div>
                      {(selectedBlock.props.fields || []).map((f, fIdx) => (
                        <div key={`${f.path}-${fIdx}`} style={{ display: 'grid', gridTemplateColumns: '1fr 1fr auto', gap: 6, alignItems: 'center' }}>
                          <input
                            className="table-input"
                            disabled={isReadOnly}
                            value={f.label}
                            placeholder="Nhãn hiển thị"
                            onChange={(e) => {
                              const next = selectedBlock.props.fields.map((x, i) => (i === fIdx ? { ...x, label: e.target.value } : x));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, fields: next } }));
                            }}
                          />
                          <input
                            className="table-input"
                            disabled={isReadOnly}
                            value={f.path}
                            placeholder="VD: Customer.IdentityNo"
                            onChange={(e) => {
                              const next = selectedBlock.props.fields.map((x, i) => (i === fIdx ? { ...x, path: e.target.value } : x));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, fields: next } }));
                            }}
                          />
                          {!isReadOnly && (
                            <button
                              type="button"
                              className="btn-outline"
                              style={{ padding: '0.25rem 0.4rem' }}
                              onClick={() => {
                                const next = selectedBlock.props.fields.filter((_, i) => i !== fIdx);
                                updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, fields: next } }));
                              }}
                            >
                              <Trash2 size={13} />
                            </button>
                          )}
                        </div>
                      ))}
                    </>
                  )}

                  {selectedBlock.type === 'ITEMS_TABLE' && (
                    <>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 6 }}>
                        <div style={{ display: 'flex', gap: 10, fontSize: '0.78rem' }}>
                          <label style={{ display: 'inline-flex', gap: 4, alignItems: 'center' }}>
                            <input
                              type="checkbox"
                              disabled={isReadOnly}
                              checked={selectedBlock.props.showSkuSubline !== false}
                              onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, showSkuSubline: e.target.checked } }))}
                            />
                            Hiện dòng phụ SKU
                          </label>
                          <label style={{ display: 'inline-flex', gap: 4, alignItems: 'center' }}>
                            <input
                              type="checkbox"
                              disabled={isReadOnly}
                              checked={selectedBlock.props.showSerialSubline !== false}
                              onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, showSerialSubline: e.target.checked } }))}
                            />
                            Hiện dòng phụ Serial/IMEI
                          </label>
                        </div>
                        {!isReadOnly && lineDatasetFields.length > 0 && (
                          <select
                            className="table-input"
                            value=""
                            onChange={(e) => {
                              const picked = lineDatasetFields.find((x) => x.path === e.target.value);
                              if (picked) insertDatasetField(picked, selectedBlock.id);
                            }}
                          >
                            <option value="">+ Thêm cột từ Dataset...</option>
                            {lineDatasetFields.map((lf) => (
                              <option key={lf.path} value={lf.path}>{lf.label} ({lf.path})</option>
                            ))}
                          </select>
                        )}
                      </div>

                      {(selectedBlock.props.columns || []).map((col, cIdx) => (
                        <div key={`${col.key}-${cIdx}`} style={{ display: 'grid', gridTemplateColumns: '22px 110px 1fr 78px 56px auto', gap: 5, alignItems: 'center' }}>
                          <input
                            type="checkbox"
                            disabled={isReadOnly}
                            checked={col.visible !== false}
                            onChange={(e) => {
                              const next = selectedBlock.props.columns.map((c, i) => (i === cIdx ? { ...c, visible: e.target.checked } : c));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, columns: next } }));
                            }}
                          />
                          <code style={{ fontSize: '0.73rem', overflow: 'hidden', textOverflow: 'ellipsis' }}>{col.key}</code>
                          <input
                            className="table-input"
                            disabled={isReadOnly}
                            value={col.label}
                            onChange={(e) => {
                              const next = selectedBlock.props.columns.map((c, i) => (i === cIdx ? { ...c, label: e.target.value } : c));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, columns: next } }));
                            }}
                          />
                          <select
                            className="table-input"
                            disabled={isReadOnly}
                            value={col.align || 'left'}
                            onChange={(e) => {
                              const next = selectedBlock.props.columns.map((c, i) => (i === cIdx ? { ...c, align: e.target.value } : c));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, columns: next } }));
                            }}
                          >
                            <option value="left">Trái</option>
                            <option value="center">Giữa</option>
                            <option value="right">Phải</option>
                          </select>
                          <input
                            type="number"
                            className="table-input"
                            disabled={isReadOnly}
                            title="Độ rộng %"
                            value={col.widthPct || 0}
                            onChange={(e) => {
                              const next = selectedBlock.props.columns.map((c, i) => (i === cIdx ? { ...c, widthPct: Number(e.target.value) || 0 } : c));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, columns: next } }));
                            }}
                          />
                          {!isReadOnly && (
                            <div style={{ display: 'flex', gap: 2 }}>
                              <button
                                type="button"
                                className="btn-outline"
                                style={{ padding: '0.18rem 0.25rem' }}
                                disabled={cIdx === 0}
                                onClick={() => {
                                  const arr = [...selectedBlock.props.columns];
                                  [arr[cIdx - 1], arr[cIdx]] = [arr[cIdx], arr[cIdx - 1]];
                                  updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, columns: arr } }));
                                }}
                              >
                                <ArrowUp size={11} />
                              </button>
                              <button
                                type="button"
                                className="btn-outline"
                                style={{ padding: '0.18rem 0.25rem' }}
                                onClick={() => {
                                  const next = selectedBlock.props.columns.filter((_, i) => i !== cIdx);
                                  updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, columns: next } }));
                                }}
                              >
                                <Trash2 size={11} />
                              </button>
                            </div>
                          )}
                        </div>
                      ))}
                    </>
                  )}

                  {selectedBlock.type === 'SUMMARY' && (
                    <>
                      <div className="input-field" style={{ margin: 0 }}>
                        <label>Nhãn dòng tổng thanh toán</label>
                        <input
                          disabled={isReadOnly}
                          value={selectedBlock.props.grandTotalLabel || 'TỔNG THANH TOÁN'}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, grandTotalLabel: e.target.value } }))}
                        />
                      </div>
                      <div style={{ display: 'flex', gap: '0.9rem', flexWrap: 'wrap', fontSize: '0.8rem' }}>
                        {[
                          ['showSubTotal', 'Cộng tiền hàng'],
                          ['showDiscount', 'Chiết khấu'],
                          ['showTax', 'Thuế VAT'],
                          ['showBuyback', 'Thu đổi cũ'],
                          ['showGrandTotal', 'Tổng thanh toán'],
                          ['showAmountWords', 'Đọc tiền bằng chữ'],
                        ].map(([k, lbl]) => (
                          <label key={k} style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                            <input
                              type="checkbox"
                              disabled={isReadOnly}
                              checked={selectedBlock.props[k] !== false}
                              onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, [k]: e.target.checked } }))}
                            />
                            {lbl}
                          </label>
                        ))}
                      </div>
                    </>
                  )}

                  {selectedBlock.type === 'SIGNATURES' && (
                    <>
                      {(selectedBlock.props.slots || []).map((slot, sIdx) => (
                        <div key={sIdx} style={{ display: 'grid', gridTemplateColumns: '1fr 1fr auto', gap: 6 }}>
                          <input
                            className="table-input"
                            disabled={isReadOnly}
                            value={slot.title}
                            placeholder="Chức danh ký"
                            onChange={(e) => {
                              const next = selectedBlock.props.slots.map((x, i) => (i === sIdx ? { ...x, title: e.target.value } : x));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, slots: next } }));
                            }}
                          />
                          <input
                            className="table-input"
                            disabled={isReadOnly}
                            value={slot.note}
                            placeholder="Ghi chú dưới chữ ký"
                            onChange={(e) => {
                              const next = selectedBlock.props.slots.map((x, i) => (i === sIdx ? { ...x, note: e.target.value } : x));
                              updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, slots: next } }));
                            }}
                          />
                          {!isReadOnly && (selectedBlock.props.slots || []).length > 1 && (
                            <button
                              type="button"
                              className="btn-outline"
                              onClick={() => {
                                const next = selectedBlock.props.slots.filter((_, i) => i !== sIdx);
                                updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, slots: next } }));
                              }}
                            >
                              <Trash2 size={13} />
                            </button>
                          )}
                        </div>
                      ))}
                      {!isReadOnly && (selectedBlock.props.slots || []).length < 3 && (
                        <button
                          type="button"
                          className="btn-outline"
                          style={{ alignSelf: 'flex-start', fontSize: '0.78rem' }}
                          onClick={() => updateBlock(selectedBlock.id, (b) => ({
                            ...b,
                            props: { ...b.props, slots: [...(b.props.slots || []), { title: 'KẾ TOÁN', note: '(Ký, đóng dấu)' }] },
                          }))}
                        >
                          <Plus size={13} /> Thêm ô chữ ký (tối đa 3 bên)
                        </button>
                      )}
                    </>
                  )}

                  {selectedBlock.type === 'IMAGE' && (
                    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.55rem' }}>
                      <div className="input-field" style={{ margin: 0 }}>
                        <label>URL hình ảnh HTTPS công khai (hoặc chọn file bên dưới ≤ 150 KB)</label>
                        <input
                          disabled={isReadOnly}
                          value={selectedBlock.props.src || ''}
                          placeholder="https://... hoặc tải tệp PNG/JPG"
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, src: e.target.value } }))}
                        />
                      </div>
                      {!isReadOnly && (
                        <label className="btn-outline" style={{ display: 'inline-flex', alignItems: 'center', gap: 6, width: 'fit-content', cursor: 'pointer', fontSize: '0.8rem' }}>
                          <ImageIcon size={14} /> Tải ảnh Logo từ máy tính (PNG/JPG/WEBP ≤ 150KB)
                          <input
                            type="file"
                            accept="image/png,image/jpeg,image/webp"
                            style={{ display: 'none' }}
                            onChange={(e) => handleImageFileUpload(selectedBlock.id, e.target.files?.[0])}
                          />
                        </label>
                      )}
                      <div style={{ display: 'flex', gap: '0.6rem' }}>
                        <input
                          type="number"
                          className="table-input"
                          style={{ width: 95 }}
                          disabled={isReadOnly}
                          value={selectedBlock.props.widthMm || 28}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, widthMm: Number(e.target.value) || 28 } }))}
                        />
                        <select
                          className="table-input"
                          disabled={isReadOnly}
                          value={selectedBlock.props.align || 'center'}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, align: e.target.value } }))}
                        >
                          <option value="left">Trái</option>
                          <option value="center">Giữa</option>
                          <option value="right">Phải</option>
                        </select>
                      </div>
                    </div>
                  )}

                  {selectedBlock.type === 'DIVIDER' && (
                    <div style={{ display: 'flex', gap: '0.6rem' }}>
                      <select
                        className="table-input"
                        disabled={isReadOnly}
                        value={selectedBlock.props.style || 'dashed'}
                        onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, style: e.target.value } }))}
                      >
                        <option value="dashed">Nét đứt (Dashed)</option>
                        <option value="solid">Nét liền (Solid)</option>
                      </select>
                    </div>
                  )}

                  {selectedBlock.type === 'QR_VERIFY' && (
                    <div style={{ display: 'flex', gap: '1rem', fontSize: '0.8rem' }}>
                      <label style={{ display: 'inline-flex', gap: 5, alignItems: 'center' }}>
                        <input
                          type="checkbox"
                          disabled={isReadOnly}
                          checked={selectedBlock.props.showActor !== false}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, showActor: e.target.checked } }))}
                        />
                        Hiện tên người in
                      </label>
                      <label style={{ display: 'inline-flex', gap: 5, alignItems: 'center' }}>
                        <input
                          type="checkbox"
                          disabled={isReadOnly}
                          checked={selectedBlock.props.showHash !== false}
                          onChange={(e) => updateBlock(selectedBlock.id, (b) => ({ ...b, props: { ...b.props, showHash: e.target.checked } }))}
                        />
                        Hiện dấu vân tay SHA-256
                      </label>
                    </div>
                  )}
                </div>
              )}
            </div>

            {/* COLUMN 3: LIVE SERVER PREVIEW (SANDBOXED IFRAME - OBS-V11-001) */}
            <div style={{ display: 'flex', flexDirection: 'column', borderLeft: '1px solid var(--border-subtle)', paddingLeft: '0.75rem', minHeight: 0 }}>
              <div style={{ fontSize: '0.78rem', fontWeight: 700, marginBottom: '0.4rem', color: 'var(--text-secondary)', display: 'flex', justifyContent: 'space-between' }}>
                <span>XEM TRƯỚC TRỰC TIẾP (SERVER RENDER)</span>
                <span>{paperSize} · {paperWidthMm}mm</span>
              </div>
              <div style={{ flex: 1, minHeight: 0, border: '1px solid var(--border-subtle)', borderRadius: 8, overflow: 'hidden', background: '#fff' }}>
                <iframe
                  title="Xem trước mẫu in từ PrintService"
                  srcDoc={previewHtml}
                  sandbox=""
                  style={{ width: '100%', height: '100%', border: 'none', background: '#fff' }}
                />
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
