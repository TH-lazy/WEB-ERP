import { useState } from 'react';
import {
  ChevronDown,
  ChevronUp,
  Info,
  Ruler,
  ShieldCheck,
  Sparkles,
  Table2,
  Truck,
} from 'lucide-react';

const FALLBACK_IMG =
  'https://images.unsplash.com/photo-1517336714731-489689fd1ca8?w=800&auto=format&fit=crop&q=75';

/**
 * Bộ render chuẩn các khối nội dung chi tiết Storefront (dùng chung cho ProductDetailPage & Live Preview).
 * Không chèn raw HTML — mọi khối văn bản & hình ảnh đều render bằng React components an toàn chống XSS.
 */
export function RichStoryRenderer({
  blocks = [],
  fallbackDescription = '',
  productName = '',
  organizationName = '',
  collapsible = true,
  maxCollapsedHeight = 520,
}) {
  const [expanded, setExpanded] = useState(false);
  const hasBlocks = Array.isArray(blocks) && blocks.length > 0;

  return (
    <div className="sf-rich-story-wrap">
      {fallbackDescription && (
        <p className="sf-rich-lead text-secondary">{fallbackDescription}</p>
      )}

      {hasBlocks ? (
        <div
          className={`sf-rich-story ${collapsible && !expanded ? 'is-collapsed' : ''}`}
          style={collapsible && !expanded ? { maxHeight: `${maxCollapsedHeight}px` } : undefined}
        >
          {blocks.map((blk, idx) => {
            if (blk.type === 'heading') {
              return (
                <h3 key={blk.id || idx} className="sf-rich-heading">
                  {blk.title}
                </h3>
              );
            }

            if (blk.type === 'text') {
              return (
                <div key={blk.id || idx} className="sf-rich-text-block">
                  {blk.title && <h4>{blk.title}</h4>}
                  <p>{blk.body}</p>
                </div>
              );
            }

            if (blk.type === 'image') {
              return (
                <figure key={blk.id || idx} className="sf-rich-figure">
                  {blk.title && <h4 className="sf-rich-subhead">{blk.title}</h4>}
                  {blk.body && <p className="sf-rich-fig-intro">{blk.body}</p>}
                  {blk.imageUrl && (
                    <div className="sf-rich-img-frame">
                      <img
                        src={blk.imageUrl}
                        alt={blk.imageAlt || blk.imageCaption || blk.title || productName}
                        loading="lazy"
                        onError={(e) => {
                          if (e.currentTarget.src !== FALLBACK_IMG) e.currentTarget.src = FALLBACK_IMG;
                        }}
                      />
                    </div>
                  )}
                  {blk.imageCaption && <figcaption>{blk.imageCaption}</figcaption>}
                </figure>
              );
            }

            if (blk.type === 'image_text') {
              const reverse = blk.layout === 'image-right';
              return (
                <div key={blk.id || idx} className={`sf-rich-split ${reverse ? 'is-reverse' : ''}`}>
                  <div className="sf-rich-split-media">
                    {blk.imageUrl ? (
                      <img
                        src={blk.imageUrl}
                        alt={blk.imageAlt || blk.imageCaption || blk.title || productName}
                        loading="lazy"
                        onError={(e) => {
                          if (e.currentTarget.src !== FALLBACK_IMG) e.currentTarget.src = FALLBACK_IMG;
                        }}
                      />
                    ) : (
                      <div className="text-muted" style={{ padding: '2rem', textAlign: 'center', fontSize: '0.82rem' }}>
                        Chưa gắn URL ảnh minh họa
                      </div>
                    )}
                    {blk.imageCaption && <span className="sf-rich-caption-inline">{blk.imageCaption}</span>}
                  </div>
                  <div className="sf-rich-split-copy">
                    {blk.title && <h4>{blk.title}</h4>}
                    <p>{blk.body}</p>
                  </div>
                </div>
              );
            }

            if (blk.type === 'gallery_grid') {
              return (
                <div key={blk.id || idx} className="sf-rich-gallery-block">
                  {blk.title && <h4 className="sf-rich-subhead">{blk.title}</h4>}
                  <div className="sf-rich-gallery-grid">
                    {(blk.images || []).map((im, gIdx) => (
                      <figure key={gIdx} className="sf-rich-gallery-item">
                        <img
                          src={im.url || FALLBACK_IMG}
                          alt={im.caption || `${productName} ${gIdx + 1}`}
                          loading="lazy"
                          onError={(e) => {
                            if (e.currentTarget.src !== FALLBACK_IMG) e.currentTarget.src = FALLBACK_IMG;
                          }}
                        />
                        {im.caption && <figcaption>{im.caption}</figcaption>}
                      </figure>
                    ))}
                  </div>
                </div>
              );
            }

            if (blk.type === 'callout') {
              return (
                <div key={blk.id || idx} className={`sf-rich-callout tone-${blk.tone || 'info'}`}>
                  <div className="sf-rich-callout-head">
                    <Info size={16} />
                    <strong>{blk.title || 'Lưu ý quan trọng'}</strong>
                  </div>
                  {blk.body && <p>{blk.body}</p>}
                </div>
              );
            }

            return null;
          })}
          {collapsible && !expanded && <div className="sf-rich-fade" aria-hidden="true" />}
        </div>
      ) : (
        !fallbackDescription && (
          <p className="text-muted">
            {productName} — phân phối chính hãng bởi {organizationName}.
          </p>
        )
      )}

      {collapsible && hasBlocks && blocks.length >= 2 && (
        <div style={{ display: 'flex', justifyContent: 'center', marginTop: '0.85rem' }}>
          <button type="button" className="btn-outline" onClick={() => setExpanded((v) => !v)}>
            {expanded ? (
              <>
                <ChevronUp size={15} /> Thu gọn bài viết chi tiết
              </>
            ) : (
              <>
                <ChevronDown size={15} /> Xem đầy đủ bài viết & hình ảnh chi tiết
              </>
            )}
          </button>
        </div>
      )}
    </div>
  );
}

export function RepeatingTablesSection({ tables = [] }) {
  if (!Array.isArray(tables) || tables.length === 0) return null;
  return (
    <div style={{ display: 'grid', gap: '1rem' }}>
      {tables.map((tbl, idx) => (
        <div key={tbl.id || idx} className="sf-detail-panel">
          <div className="sf-detail-panel-head">
            <h3 style={{ margin: 0, display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: '1.02rem' }}>
              <Table2 size={17} className="text-primary" /> {tbl.title || 'Chi tiết cấu thành sản phẩm'}
            </h3>
            {tbl.subtitle && <p className="text-muted" style={{ margin: '0.2rem 0 0', fontSize: '0.82rem' }}>{tbl.subtitle}</p>}
          </div>
          <div className="table-container" style={{ border: '1px solid var(--border-subtle)', borderRadius: 'var(--radius-sm)' }}>
            <table className="data-table">
              <thead>
                <tr>
                  {(tbl.columns || []).map((col, cIdx) => (
                    <th key={cIdx}>{col}</th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {(tbl.rows || []).map((row, rIdx) => (
                  <tr key={rIdx}>
                    {(tbl.columns || []).map((_, cIdx) => (
                      <td key={cIdx} style={cIdx === 0 ? { fontWeight: 600, background: 'var(--bg-muted)' } : undefined}>
                        {row[cIdx] || '—'}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      ))}
    </div>
  );
}

export function SpecsGroupsSection({ specGroups = [], flatSpecs = {}, title = 'Thông số kỹ thuật chi tiết' }) {
  const flatEntries = Object.entries(flatSpecs || {});
  const hasGroups = Array.isArray(specGroups) && specGroups.length > 0;
  if (!hasGroups && flatEntries.length === 0) {
    return <p className="text-muted">Thông số chi tiết đang được cập nhật cho sản phẩm này.</p>;
  }

  return (
    <div style={{ display: 'grid', gap: '1rem' }}>
      {hasGroups && (
        <div style={{ display: 'grid', gap: '0.9rem' }}>
          {specGroups.map((grp, gIdx) => (
            <div key={`${grp.groupName}-${gIdx}`} className="table-container" style={{ border: '1px solid var(--border-subtle)', borderRadius: 'var(--radius-sm)' }}>
              <div style={{ padding: '0.6rem 0.9rem', background: 'var(--primary-soft)', color: 'var(--primary)', fontWeight: 700, fontSize: '0.84rem' }}>
                {grp.groupName || title}
              </div>
              <table className="data-table">
                <tbody>
                  {(grp.items || []).map((it, iIdx) => (
                    <tr key={`${it.key || it.label}-${iIdx}`}>
                      <td style={{ width: '34%', minWidth: 160, fontWeight: 600, background: 'var(--bg-muted)' }}>{it.label}</td>
                      <td>
                        {it.value}
                        {it.unit ? ` ${it.unit}` : ''}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ))}
        </div>
      )}

      {flatEntries.length > 0 && (
        <div className="table-container" style={{ border: '1px solid var(--border-subtle)', borderRadius: 'var(--radius-sm)' }}>
          {hasGroups && (
            <div style={{ padding: '0.55rem 0.9rem', background: 'var(--bg-muted)', fontWeight: 700, fontSize: '0.82rem' }}>
              Thông số bổ sung & thuộc tính danh mục
            </div>
          )}
          <table className="data-table">
            <tbody>
              {flatEntries.map(([k, v]) => (
                <tr key={k}>
                  <td style={{ width: '34%', minWidth: 160, fontWeight: 600, background: 'var(--bg-muted)' }}>{k}</td>
                  <td>{v}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

export function SizeGuideSection({ sizeGuide }) {
  if (!sizeGuide || (!sizeGuide.title && (!sizeGuide.rows || sizeGuide.rows.length === 0))) return null;
  return (
    <div className="sf-detail-panel">
      <div className="sf-detail-panel-head">
        <h3 style={{ margin: 0, display: 'inline-flex', alignItems: 'center', gap: 8, fontSize: '1.02rem' }}>
          <Ruler size={17} className="text-primary" /> {sizeGuide.title || 'Bảng hướng dẫn chọn Size / Đo ni tay'}
        </h3>
        {sizeGuide.note && <p className="text-secondary" style={{ margin: '0.3rem 0 0', fontSize: '0.84rem', lineHeight: 1.5 }}>{sizeGuide.note}</p>}
      </div>
      {sizeGuide.rows?.length > 0 && (
        <div className="table-container" style={{ border: '1px solid var(--border-subtle)', borderRadius: 'var(--radius-sm)' }}>
          <table className="data-table">
            <thead>
              <tr>
                <th width="130">Kích cỡ / Ni</th>
                <th>Thông số đo tiêu chuẩn</th>
                <th>Gợi ý phù hợp</th>
              </tr>
            </thead>
            <tbody>
              {sizeGuide.rows.map((r, i) => (
                <tr key={i}>
                  <td><strong>{r.size}</strong></td>
                  <td>{r.metric}</td>
                  <td className="text-secondary">{r.fitNote || '—'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

export function PoliciesSection({ policies, title = 'Chính sách Bảo hành, Đổi trả & Bảo quản' }) {
  const entries = [
    { key: 'warrantySummary', label: 'Bảo hành & Kiểm định', icon: ShieldCheck, value: policies?.warrantySummary },
    { key: 'exchangePolicy', label: 'Đổi trả & Thu đổi', icon: Sparkles, value: policies?.exchangePolicy },
    { key: 'shippingNote', label: 'Đóng gói & Giao nhận', icon: Truck, value: policies?.shippingNote },
    { key: 'careInstructions', label: 'Hướng dẫn bảo quản', icon: Info, value: policies?.careInstructions },
  ].filter((e) => Boolean(e.value));

  if (entries.length === 0) return null;

  return (
    <div className="sf-detail-panel">
      <h3 style={{ margin: '0 0 0.85rem', fontSize: '1.02rem' }}>{title}</h3>
      <div className="sf-policy-grid">
        {entries.map((item) => {
          const IconComp = item.icon;
          return (
            <div key={item.key} className="sf-policy-card">
              <div className="sf-policy-head">
                <IconComp size={16} className="text-primary" />
                <strong>{item.label}</strong>
              </div>
              <p>{item.value}</p>
            </div>
          );
        })}
      </div>
    </div>
  );
}
