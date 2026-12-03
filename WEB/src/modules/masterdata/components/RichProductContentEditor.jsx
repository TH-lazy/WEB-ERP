import { useState } from 'react';
import {
  ArrowDown,
  ArrowUp,
  Image as ImageIcon,
  Layers,
  Plus,
  Sparkles,
  Star,
  Table2,
  Trash2,
} from 'lucide-react';
import {
  IMAGE_TAG_OPTIONS,
  RICH_BLOCK_TYPES,
  getRichProfileTemplate,
  normalizeRichProfile,
  sanitizeSafeMediaUrl,
} from '../../../utils/productRichProfile';

function createNextItemId(prefix, items) {
  const existing = new Set((items || []).map((item) => item?.id).filter(Boolean));
  let seq = existing.size + 1;
  while (existing.has(`${prefix}_${seq}`)) {
    seq += 1;
  }
  return `${prefix}_${seq}`;
}

function RichProductContentEditor({
  richProfile,
  onChange,
  industryCode = 'IND-PC',
  productName = '',
  sections = ['gallery', 'highlights', 'tables', 'story', 'policies', 'sizeGuide'],
}) {
  const profile = normalizeRichProfile(richProfile);
  const [newImgUrl, setNewImgUrl] = useState('');
  const [newImgCaption, setNewImgCaption] = useState('');
  const [newImgTag, setNewImgTag] = useState('ANGLE');
  const [newHighlight, setNewHighlight] = useState('');
  const [urlError, setUrlError] = useState('');

  const update = (patch) => {
    onChange(normalizeRichProfile({ ...profile, ...patch }));
  };

  const applyIndustryTemplate = () => {
    const tpl = getRichProfileTemplate(industryCode, productName);
    onChange({
      ...profile,
      highlights: tpl.highlights,
      specGroups: tpl.specGroups,
      repeatingTables: tpl.repeatingTables,
      richBlocks: tpl.richBlocks,
      galleryImages: profile.galleryImages.length > 0 ? profile.galleryImages : tpl.galleryImages,
      sizeGuide: tpl.sizeGuide.rows.length > 0 ? tpl.sizeGuide : profile.sizeGuide,
      policies: {
        ...profile.policies,
        ...tpl.policies,
      },
      storefrontMeta: {
        ...profile.storefrontMeta,
        ...tpl.storefrontMeta,
      },
    });
  };

  // --- Gallery ---
  const handleAddImage = () => {
    const safe = sanitizeSafeMediaUrl(newImgUrl);
    if (!safe) {
      setUrlError('URL hình ảnh không hợp lệ (chỉ chấp nhận http://, https:// hoặc đường dẫn /...).');
      return;
    }
    setUrlError('');
    const next = [
      ...profile.galleryImages,
      {
        url: safe,
        caption: newImgCaption.trim(),
        tag: profile.galleryImages.length === 0 ? 'PRIMARY' : newImgTag,
        isPrimary: profile.galleryImages.length === 0,
      },
    ];
    update({ galleryImages: next });
    setNewImgUrl('');
    setNewImgCaption('');
  };

  const setPrimaryImage = (idx) => {
    const next = profile.galleryImages.map((img, i) => ({
      ...img,
      isPrimary: i === idx,
      tag: i === idx ? 'PRIMARY' : img.tag === 'PRIMARY' ? 'ANGLE' : img.tag,
    }));
    // Đưa ảnh chính lên đầu
    const [picked] = next.splice(idx, 1);
    next.unshift(picked);
    update({ galleryImages: next });
  };

  const moveItem = (arr, idx, dir) => {
    const target = idx + dir;
    if (target < 0 || target >= arr.length) return arr;
    const copy = [...arr];
    const tmp = copy[idx];
    copy[idx] = copy[target];
    copy[target] = tmp;
    return copy;
  };

  // --- Highlights ---
  const handleAddHighlight = () => {
    const text = newHighlight.trim();
    if (!text) return;
    update({ highlights: [...profile.highlights, text] });
    setNewHighlight('');
  };

  // --- Repeating Tables ---
  const addRepeatingTable = () => {
    const isJewelry = industryCode === 'IND-JEWELRY';
    const isPc = industryCode === 'IND-PC';
    const nextTableId = createNextItemId('tbl', profile.repeatingTables);
    const newTbl = isJewelry
      ? {
          id: nextTableId,
          title: 'Danh sách Đá tấm / Chi tiết đính kèm',
          subtitle: 'Ghi rõ loại đá, kích thước (mm) và số lượng viên',
          columns: ['Nhóm đá', 'Loại đá', 'Kích thước (mm)', 'Số viên', 'Trọng lượng'],
          rows: [['Đá tấm phụ', 'Kim cương tấm tự nhiên', '1.2 mm', '12 viên', '0.10 ct']],
        }
      : isPc
        ? {
            id: nextTableId,
            title: 'Bảng cấu hình chi tiết từng linh kiện',
            subtitle: 'Thông số và thời hạn bảo hành riêng theo từng linh kiện',
            columns: ['Hạng mục', 'Tên linh kiện', 'Tình trạng', 'Bảo hành'],
            rows: [['CPU', 'Intel Core i5 / i7 Chính hãng', 'Mới 100%', '36 tháng']],
          }
        : {
            id: nextTableId,
            title: 'Chi tiết thành phần / Phụ kiện',
            subtitle: '',
            columns: ['Hạng mục', 'Thông số chi tiết', 'Ghi chú'],
            rows: [['Thành phần chính', 'Theo tiêu chuẩn nhà sản xuất', 'Chính hãng']],
          };
    update({ repeatingTables: [...profile.repeatingTables, newTbl] });
  };

  const updateTable = (idx, patch) => {
    const next = [...profile.repeatingTables];
    next[idx] = { ...next[idx], ...patch };
    update({ repeatingTables: next });
  };

  const updateTableCell = (tIdx, rIdx, cIdx, val) => {
    const next = [...profile.repeatingTables];
    const rows = next[tIdx].rows.map((r, ri) => (ri === rIdx ? r.map((c, ci) => (ci === cIdx ? val : c)) : r));
    next[tIdx] = { ...next[tIdx], rows };
    update({ repeatingTables: next });
  };

  // --- Rich Story Blocks ---
  const addRichBlock = (type) => {
    const blk = {
      id: createNextItemId('blk', profile.richBlocks),
      type,
      title: type === 'heading' ? 'Tiêu đề mục nổi bật' : '',
      body: '',
      imageUrl: '',
      imageCaption: '',
      imageAlt: '',
      layout: 'image-left',
      tone: 'info',
      images: type === 'gallery_grid' ? [{ url: '', caption: '' }, { url: '', caption: '' }] : [],
    };
    update({ richBlocks: [...profile.richBlocks, blk] });
  };

  const updateBlock = (idx, patch) => {
    const next = [...profile.richBlocks];
    next[idx] = { ...next[idx], ...patch };
    update({ richBlocks: next });
  };

  const show = (key) => sections.includes(key);

  return (
    <div style={{ display: 'grid', gap: '1.1rem' }}>
      <div
        className="surface-muted"
        style={{
          padding: '0.75rem 0.95rem',
          borderRadius: 8,
          display: 'flex',
          justifyContent: 'space-between',
          alignItems: 'center',
          flexWrap: 'wrap',
          gap: 8,
        }}
      >
        <div style={{ fontSize: '0.82rem' }}>
          <strong>Hồ sơ hiển thị chi tiết theo ngành ({industryCode})</strong>
          <div className="text-muted">
            Hỗ trợ nhiều góc ảnh, bảng chi tiết lặp (Linh kiện PC / Đá tấm Nhẫn) và bài mô tả có hình ảnh xen kẽ chuẩn Storefront.
          </div>
        </div>
        <button type="button" className="btn-outline btn-sm" onClick={applyIndustryTemplate}>
          <Sparkles size={14} /> Nạp mẫu nội dung ngành hàng
        </button>
      </div>

      {/* 1. MULTI-IMAGE GALLERY */}
      {show('gallery') && (
        <div className="card" style={{ padding: '0.95rem', display: 'grid', gap: '0.75rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 6 }}>
            <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.9rem' }}>
              <ImageIcon size={16} className="text-primary" /> Thư viện nhiều hình ảnh sản phẩm ({profile.galleryImages.length})
            </strong>
            <span className="text-muted" style={{ fontSize: '0.76rem' }}>
              Ảnh đầu tiên sẽ làm ảnh đại diện trên danh sách & trang chi tiết.
            </span>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: '1.6fr 1fr 165px auto', gap: 8, alignItems: 'center' }}>
            <input
              placeholder="Dán URL hình ảnh (https://... hoặc /assets/...)"
              value={newImgUrl}
              onChange={(e) => setNewImgUrl(e.target.value)}
            />
            <input
              placeholder="Chú thích ảnh (VD: Góc cận cảnh ổ chấu)"
              value={newImgCaption}
              onChange={(e) => setNewImgCaption(e.target.value)}
            />
            <select value={newImgTag} onChange={(e) => setNewImgTag(e.target.value)}>
              {IMAGE_TAG_OPTIONS.map((t) => (
                <option key={t.value} value={t.value}>{t.label}</option>
              ))}
            </select>
            <button type="button" className="btn-primary btn-sm" onClick={handleAddImage}>
              <Plus size={14} /> Thêm ảnh
            </button>
          </div>
          {urlError && <small className="text-error">{urlError}</small>}

          {profile.galleryImages.length > 0 ? (
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(210px, 1fr))', gap: 10 }}>
              {profile.galleryImages.map((img, idx) => (
                <div
                  key={`${img.url}-${idx}`}
                  style={{
                    border: idx === 0 ? '1.5px solid var(--primary)' : '1px solid var(--border-subtle)',
                    borderRadius: 8,
                    padding: 8,
                    background: 'var(--bg-surface)',
                    display: 'grid',
                    gap: 6,
                  }}
                >
                  <div style={{ height: 112, background: '#fff', borderRadius: 6, overflow: 'hidden', display: 'grid', placeItems: 'center', border: '1px solid var(--border-subtle)' }}>
                    <img src={img.url} alt={img.caption || `Ảnh ${idx + 1}`} style={{ width: '100%', height: '100%', objectFit: 'contain' }} />
                  </div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 4 }}>
                    <span className={`badge ${idx === 0 ? 'badge-primary' : 'badge-neutral'}`} style={{ fontSize: '0.68rem' }}>
                      {idx === 0 ? 'Ảnh chính' : IMAGE_TAG_OPTIONS.find((x) => x.value === img.tag)?.label || img.tag}
                    </span>
                    <div style={{ display: 'inline-flex', gap: 3 }}>
                      {idx > 0 && (
                        <button type="button" className="btn-icon-sm" title="Đặt làm ảnh chính" onClick={() => setPrimaryImage(idx)}>
                          <Star size={12} />
                        </button>
                      )}
                      <button
                        type="button"
                        className="btn-icon-sm"
                        title="Lên trước"
                        disabled={idx === 0}
                        onClick={() => update({ galleryImages: moveItem(profile.galleryImages, idx, -1) })}
                      >
                        <ArrowUp size={12} />
                      </button>
                      <button
                        type="button"
                        className="btn-icon-sm"
                        title="Xuống sau"
                        disabled={idx === profile.galleryImages.length - 1}
                        onClick={() => update({ galleryImages: moveItem(profile.galleryImages, idx, 1) })}
                      >
                        <ArrowDown size={12} />
                      </button>
                      <button
                        type="button"
                        className="btn-icon-sm text-error"
                        title="Xóa ảnh"
                        onClick={() => update({ galleryImages: profile.galleryImages.filter((_, i) => i !== idx) })}
                      >
                        <Trash2 size={12} />
                      </button>
                    </div>
                  </div>
                  <input
                    style={{ fontSize: '0.78rem' }}
                    placeholder="Chú thích ảnh..."
                    value={img.caption || ''}
                    onChange={(e) => {
                      const next = [...profile.galleryImages];
                      next[idx] = { ...next[idx], caption: e.target.value };
                      update({ galleryImages: next });
                    }}
                  />
                </div>
              ))}
            </div>
          ) : (
            <div className="text-muted" style={{ fontSize: '0.8rem' }}>
              Chưa có ảnh bổ sung trong thư viện. Bạn có thể dán URL nhiều góc chụp hoặc bấm &quot;Nạp mẫu nội dung ngành hàng&quot;.
            </div>
          )}
        </div>
      )}

      {/* 2. HIGHLIGHTS */}
      {show('highlights') && (
        <div className="card" style={{ padding: '0.95rem', display: 'grid', gap: '0.65rem' }}>
          <strong style={{ fontSize: '0.9rem' }}>Điểm nổi bật hiển thị ngay vùng Mua hàng ({profile.highlights.length})</strong>
          <div style={{ display: 'flex', gap: 8 }}>
            <input
              style={{ flex: 1 }}
              placeholder="VD: Bảo hành từng linh kiện 36 tháng / Chỉnh ni & làm sáng trọn đời..."
              value={newHighlight}
              onChange={(e) => setNewHighlight(e.target.value)}
              onKeyDown={(e) => {
                if (e.key === 'Enter') {
                  e.preventDefault();
                  handleAddHighlight();
                }
              }}
            />
            <button type="button" className="btn-outline btn-sm" onClick={handleAddHighlight}>
              <Plus size={14} /> Thêm ý
            </button>
          </div>
          {profile.highlights.map((h, idx) => (
            <div key={idx} style={{ display: 'grid', gridTemplateColumns: '1fr 34px', gap: 6, alignItems: 'center' }}>
              <input
                value={h}
                onChange={(e) => {
                  const next = [...profile.highlights];
                  next[idx] = e.target.value;
                  update({ highlights: next });
                }}
              />
              <button
                type="button"
                className="btn-icon-sm text-error"
                onClick={() => update({ highlights: profile.highlights.filter((_, i) => i !== idx) })}
              >
                <Trash2 size={13} />
              </button>
            </div>
          ))}
        </div>
      )}

      {/* 3. REPEATING DETAIL TABLES */}
      {show('tables') && (
        <div className="card" style={{ padding: '0.95rem', display: 'grid', gap: '0.85rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
            <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.9rem' }}>
              <Table2 size={16} className="text-primary" /> Bảng chi tiết lặp theo ngành ({profile.repeatingTables.length})
            </strong>
            <button type="button" className="btn-outline btn-sm" onClick={addRepeatingTable}>
              <Plus size={14} /> Thêm bảng chi tiết
            </button>
          </div>

          {profile.repeatingTables.map((tbl, tIdx) => (
            <div key={tbl.id || tIdx} className="surface-muted" style={{ padding: '0.75rem', borderRadius: 8, display: 'grid', gap: 8 }}>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 34px', gap: 8, alignItems: 'center' }}>
                <input
                  placeholder="Tiêu đề bảng (VD: Bảng cấu hình linh kiện / Danh sách đá tấm)"
                  value={tbl.title}
                  onChange={(e) => updateTable(tIdx, { title: e.target.value })}
                />
                <input
                  placeholder="Mô tả ngắn dưới tiêu đề bảng"
                  value={tbl.subtitle || ''}
                  onChange={(e) => updateTable(tIdx, { subtitle: e.target.value })}
                />
                <button
                  type="button"
                  className="btn-icon-sm text-error"
                  title="Xóa bảng"
                  onClick={() => update({ repeatingTables: profile.repeatingTables.filter((_, i) => i !== tIdx) })}
                >
                  <Trash2 size={14} />
                </button>
              </div>

              <div style={{ overflowX: 'auto' }}>
                <table className="data-table" style={{ fontSize: '0.8rem' }}>
                  <thead>
                    <tr>
                      {tbl.columns.map((col, cIdx) => (
                        <th key={cIdx}>
                          <input
                            style={{ fontWeight: 600, fontSize: '0.78rem', width: '100%' }}
                            value={col}
                            onChange={(e) => {
                              const nextCols = [...tbl.columns];
                              nextCols[cIdx] = e.target.value;
                              updateTable(tIdx, { columns: nextCols });
                            }}
                          />
                        </th>
                      ))}
                      <th width="40" />
                    </tr>
                  </thead>
                  <tbody>
                    {tbl.rows.map((row, rIdx) => (
                      <tr key={rIdx}>
                        {tbl.columns.map((_, cIdx) => (
                          <td key={cIdx}>
                            <input
                              style={{ width: '100%', fontSize: '0.78rem' }}
                              value={row[cIdx] || ''}
                              onChange={(e) => updateTableCell(tIdx, rIdx, cIdx, e.target.value)}
                            />
                          </td>
                        ))}
                        <td>
                          <button
                            type="button"
                            className="btn-icon-sm text-error"
                            onClick={() => updateTable(tIdx, { rows: tbl.rows.filter((_, i) => i !== rIdx) })}
                          >
                            <Trash2 size={12} />
                          </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div>
                <button
                  type="button"
                  className="btn-outline btn-sm"
                  onClick={() => updateTable(tIdx, { rows: [...tbl.rows, tbl.columns.map(() => '')] })}
                >
                  <Plus size={13} /> Thêm dòng chi tiết
                </button>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* 4. RICH STORY BLOCKS (MÔ TẢ CHI TIẾT CÓ ẢNH XEN KẼ) */}
      {show('story') && (
        <div className="card" style={{ padding: '0.95rem', display: 'grid', gap: '0.85rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: 8 }}>
            <strong style={{ display: 'inline-flex', alignItems: 'center', gap: 6, fontSize: '0.9rem' }}>
              <Layers size={16} className="text-primary" /> Bài mô tả chi tiết có hình ảnh xen kẽ ({profile.richBlocks.length} khối)
            </strong>
            <div style={{ display: 'flex', gap: 5, flexWrap: 'wrap' }}>
              {RICH_BLOCK_TYPES.map((bt) => (
                <button
                  key={bt.value}
                  type="button"
                  className="btn-outline btn-sm"
                  style={{ fontSize: '0.74rem' }}
                  onClick={() => addRichBlock(bt.value)}
                >
                  + {bt.label.split(' (')[0]}
                </button>
              ))}
            </div>
          </div>

          {profile.richBlocks.map((blk, bIdx) => (
            <div key={blk.id || bIdx} className="surface-muted" style={{ padding: '0.8rem', borderRadius: 8, display: 'grid', gap: 8 }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
                <span className="badge badge-info" style={{ fontSize: '0.72rem' }}>
                  #{bIdx + 1} · {RICH_BLOCK_TYPES.find((x) => x.value === blk.type)?.label || blk.type}
                </span>
                <div style={{ display: 'inline-flex', gap: 4 }}>
                  <button
                    type="button"
                    className="btn-icon-sm"
                    disabled={bIdx === 0}
                    onClick={() => update({ richBlocks: moveItem(profile.richBlocks, bIdx, -1) })}
                  >
                    <ArrowUp size={13} />
                  </button>
                  <button
                    type="button"
                    className="btn-icon-sm"
                    disabled={bIdx === profile.richBlocks.length - 1}
                    onClick={() => update({ richBlocks: moveItem(profile.richBlocks, bIdx, 1) })}
                  >
                    <ArrowDown size={13} />
                  </button>
                  <button
                    type="button"
                    className="btn-icon-sm text-error"
                    onClick={() => update({ richBlocks: profile.richBlocks.filter((_, i) => i !== bIdx) })}
                  >
                    <Trash2 size={13} />
                  </button>
                </div>
              </div>

              <div className="input-group-grid">
                <div className="input-field">
                  <label>Tiêu đề khối</label>
                  <input
                    value={blk.title || ''}
                    onChange={(e) => updateBlock(bIdx, { title: e.target.value })}
                    placeholder="VD: Thiết kế tối ưu luồng gió / Cận cảnh ổ chấu đá chủ..."
                  />
                </div>
                {blk.type === 'image_text' && (
                  <div className="input-field">
                    <label>Vị trí ảnh</label>
                    <select value={blk.layout || 'image-left'} onChange={(e) => updateBlock(bIdx, { layout: e.target.value })}>
                      <option value="image-left">Ảnh bên trái — Chữ bên phải</option>
                      <option value="image-right">Chữ bên trái — Ảnh bên phải</option>
                    </select>
                  </div>
                )}
                {blk.type === 'callout' && (
                  <div className="input-field">
                    <label>Màu nhấn hộp cam kết</label>
                    <select value={blk.tone || 'info'} onChange={(e) => updateBlock(bIdx, { tone: e.target.value })}>
                      <option value="info">Thông tin kỹ thuật (Xanh dương)</option>
                      <option value="success">Cam kết / Bảo hành (Xanh lá)</option>
                      <option value="warning">Lưu ý sử dụng / Bảo quản (Vàng cam)</option>
                    </select>
                  </div>
                )}
              </div>

              {blk.type !== 'heading' && blk.type !== 'gallery_grid' && (
                <div className="input-field">
                  <label>Nội dung mô tả</label>
                  <textarea
                    rows={3}
                    value={blk.body || ''}
                    onChange={(e) => updateBlock(bIdx, { body: e.target.value })}
                    placeholder="Viết nội dung đánh giá chi tiết, thông số thực tế hoặc hướng dẫn sử dụng..."
                  />
                </div>
              )}

              {(blk.type === 'image' || blk.type === 'image_text') && (
                <div className="input-group-grid">
                  <div className="input-field">
                    <label>URL hình ảnh minh họa trong bài</label>
                    <input
                      value={blk.imageUrl || ''}
                      onChange={(e) => updateBlock(bIdx, { imageUrl: e.target.value })}
                      placeholder="https://..."
                    />
                  </div>
                  <div className="input-field">
                    <label>Chú thích dưới ảnh</label>
                    <input
                      value={blk.imageCaption || ''}
                      onChange={(e) => updateBlock(bIdx, { imageCaption: e.target.value })}
                      placeholder="VD: Hình ảnh chụp thực tế tại showroom"
                    />
                  </div>
                </div>
              )}

              {blk.type === 'gallery_grid' && (
                <div style={{ display: 'grid', gap: 6 }}>
                  {(blk.images || []).map((gImg, gIdx) => (
                    <div key={gIdx} style={{ display: 'grid', gridTemplateColumns: '1.4fr 1fr 34px', gap: 6 }}>
                      <input
                        placeholder={`URL ảnh #${gIdx + 1} (https://...)`}
                        value={gImg.url || ''}
                        onChange={(e) => {
                          const imgs = [...(blk.images || [])];
                          imgs[gIdx] = { ...imgs[gIdx], url: e.target.value };
                          updateBlock(bIdx, { images: imgs });
                        }}
                      />
                      <input
                        placeholder="Chú thích ảnh"
                        value={gImg.caption || ''}
                        onChange={(e) => {
                          const imgs = [...(blk.images || [])];
                          imgs[gIdx] = { ...imgs[gIdx], caption: e.target.value };
                          updateBlock(bIdx, { images: imgs });
                        }}
                      />
                      <button
                        type="button"
                        className="btn-icon-sm text-error"
                        onClick={() => updateBlock(bIdx, { images: (blk.images || []).filter((_, i) => i !== gIdx) })}
                      >
                        <Trash2 size={12} />
                      </button>
                    </div>
                  ))}
                  <div>
                    <button
                      type="button"
                      className="btn-outline btn-sm"
                      onClick={() => updateBlock(bIdx, { images: [...(blk.images || []), { url: '', caption: '' }] })}
                    >
                      <Plus size={12} /> Thêm ảnh vào lưới
                    </button>
                  </div>
                </div>
              )}
            </div>
          ))}
        </div>
      )}

      {/* 5. POLICIES & SIZE GUIDE */}
      {show('policies') && (
        <div className="card" style={{ padding: '0.95rem', display: 'grid', gap: '0.75rem' }}>
          <strong style={{ fontSize: '0.9rem' }}>Chính sách Bảo hành, Thu đổi, Giao nhận & Bảo quản hiển thị Storefront</strong>
          <div className="input-group-grid">
            <div className="input-field">
              <label>Tóm tắt bảo hành</label>
              <textarea
                rows={2}
                value={profile.policies.warrantySummary}
                onChange={(e) => update({ policies: { ...profile.policies, warrantySummary: e.target.value } })}
                placeholder="VD: Bảo hành chính hãng 36 tháng theo Serial từng linh kiện..."
              />
            </div>
            <div className="input-field">
              <label>Chính sách đổi trả / Thu đổi</label>
              <textarea
                rows={2}
                value={profile.policies.exchangePolicy}
                onChange={(e) => update({ policies: { ...profile.policies, exchangePolicy: e.target.value } })}
                placeholder="VD: Đổi mới 1-1 trong 30 ngày / Thu đổi vàng 70-85%..."
              />
            </div>
            <div className="input-field">
              <label>Thông tin đóng gói & Vận chuyển</label>
              <input
                value={profile.policies.shippingNote}
                onChange={(e) => update({ policies: { ...profile.policies, shippingNote: e.target.value } })}
                placeholder="VD: Giao nhanh 2-4h nội thành, đóng chống sốc 2 lớp..."
              />
            </div>
            <div className="input-field">
              <label>Hướng dẫn sử dụng & Bảo quản</label>
              <input
                value={profile.policies.careInstructions}
                onChange={(e) => update({ policies: { ...profile.policies, careInstructions: e.target.value } })}
                placeholder="VD: Tránh hóa chất mạnh, vệ sinh định kỳ 6 tháng..."
              />
            </div>
          </div>
        </div>
      )}

      {show('sizeGuide') && (
        <div className="card" style={{ padding: '0.95rem', display: 'grid', gap: '0.7rem' }}>
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
            <strong style={{ fontSize: '0.9rem' }}>Bảng hướng dẫn chọn Size / Đo ni tay ({profile.sizeGuide.rows.length} cỡ)</strong>
            <button
              type="button"
              className="btn-outline btn-sm"
              onClick={() =>
                update({
                  sizeGuide: {
                    ...profile.sizeGuide,
                    rows: [...profile.sizeGuide.rows, { size: '', metric: '', fitNote: '' }],
                  },
                })
              }
            >
              <Plus size={13} /> Thêm cỡ
            </button>
          </div>
          <div className="input-group-grid">
            <div className="input-field">
              <label>Tiêu đề hướng dẫn size</label>
              <input
                value={profile.sizeGuide.title}
                onChange={(e) => update({ sizeGuide: { ...profile.sizeGuide, title: e.target.value } })}
                placeholder="VD: Hướng dẫn đo ni nhẫn chuẩn tại nhà"
              />
            </div>
            <div className="input-field">
              <label>Cách đo nhanh</label>
              <input
                value={profile.sizeGuide.note}
                onChange={(e) => update({ sizeGuide: { ...profile.sizeGuide, note: e.target.value } })}
                placeholder="VD: Đo chu vi ngón tay bằng giấy bản nhỏ rồi đối chiếu bảng..."
              />
            </div>
          </div>
          {profile.sizeGuide.rows.map((r, rIdx) => (
            <div key={rIdx} style={{ display: 'grid', gridTemplateColumns: '120px 1.2fr 1fr 34px', gap: 6 }}>
              <input
                placeholder="Size / Ni"
                value={r.size}
                onChange={(e) => {
                  const rows = [...profile.sizeGuide.rows];
                  rows[rIdx] = { ...rows[rIdx], size: e.target.value };
                  update({ sizeGuide: { ...profile.sizeGuide, rows } });
                }}
              />
              <input
                placeholder="Thông số đo (VD: Đường kính 16.6mm)"
                value={r.metric}
                onChange={(e) => {
                  const rows = [...profile.sizeGuide.rows];
                  rows[rIdx] = { ...rows[rIdx], metric: e.target.value };
                  update({ sizeGuide: { ...profile.sizeGuide, rows } });
                }}
              />
              <input
                placeholder="Gợi ý phù hợp"
                value={r.fitNote}
                onChange={(e) => {
                  const rows = [...profile.sizeGuide.rows];
                  rows[rIdx] = { ...rows[rIdx], fitNote: e.target.value };
                  update({ sizeGuide: { ...profile.sizeGuide, rows } });
                }}
              />
              <button
                type="button"
                className="btn-icon-sm text-error"
                onClick={() =>
                  update({
                    sizeGuide: {
                      ...profile.sizeGuide,
                      rows: profile.sizeGuide.rows.filter((_, i) => i !== rIdx),
                    },
                  })
                }
              >
                <Trash2 size={12} />
              </button>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export default RichProductContentEditor;
