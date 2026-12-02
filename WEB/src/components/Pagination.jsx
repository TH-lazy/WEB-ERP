import { memo, useMemo } from 'react';
import { ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight } from 'lucide-react';
import './Pagination.css';

function buildPageNumbers(currentPage, totalPages) {
  if (totalPages <= 7) {
    return Array.from({ length: totalPages }, (_, idx) => idx + 1);
  }
  const pages = [1];
  const start = Math.max(2, currentPage - 1);
  const end = Math.min(totalPages - 1, currentPage + 1);

  if (start > 2) pages.push('left-ellipsis');
  for (let p = start; p <= end; p += 1) pages.push(p);
  if (end < totalPages - 1) pages.push('right-ellipsis');
  pages.push(totalPages);
  return pages;
}

function Pagination({
  page = 1,
  pageSize = 20,
  totalCount = 0,
  onPageChange,
  onPageSizeChange,
  pageSizeOptions = [10, 20, 50, 100],
  itemLabel = 'bản ghi',
}) {
  const safeTotal = Math.max(0, Number(totalCount) || 0);
  const safeSize = Math.max(1, Number(pageSize) || 20);
  const totalPages = Math.max(1, Math.ceil(safeTotal / safeSize));
  const safePage = Math.min(Math.max(1, Number(page) || 1), totalPages);

  const from = safeTotal === 0 ? 0 : (safePage - 1) * safeSize + 1;
  const to = Math.min(safeTotal, safePage * safeSize);

  const pageNumbers = useMemo(() => buildPageNumbers(safePage, totalPages), [safePage, totalPages]);

  return (
    <div className="erp-pagination">
      <div className="erp-pagination__info">
        <span>
          Hiển thị <strong>{from.toLocaleString('vi-VN')}</strong>–<strong>{to.toLocaleString('vi-VN')}</strong> /{' '}
          <strong>{safeTotal.toLocaleString('vi-VN')}</strong> {itemLabel}
        </span>

        {onPageSizeChange && (
          <label className="erp-pagination__size">
            <span>Mỗi trang:</span>
            <select
              className="filter-select erp-pagination__select"
              value={safeSize}
              onChange={(e) => {
                const nextSize = Number(e.target.value);
                onPageSizeChange(nextSize);
              }}
            >
              {pageSizeOptions.map((opt) => (
                <option key={opt} value={opt}>
                  {opt}
                </option>
              ))}
            </select>
          </label>
        )}
      </div>

      <div className="erp-pagination__controls" role="navigation" aria-label="Phân trang dữ liệu">
        <button
          type="button"
          className="erp-page-btn"
          title="Trang đầu"
          disabled={safePage <= 1}
          onClick={() => onPageChange(1)}
        >
          <ChevronsLeft size={15} />
        </button>
        <button
          type="button"
          className="erp-page-btn"
          title="Trang trước"
          disabled={safePage <= 1}
          onClick={() => onPageChange(safePage - 1)}
        >
          <ChevronLeft size={15} />
        </button>

        {pageNumbers.map((item) =>
          typeof item === 'string' ? (
            <span key={item} className="erp-page-ellipsis">
              …
            </span>
          ) : (
            <button
              key={item}
              type="button"
              className={`erp-page-btn ${item === safePage ? 'active' : ''}`}
              onClick={() => onPageChange(item)}
            >
              {item}
            </button>
          )
        )}

        <button
          type="button"
          className="erp-page-btn"
          title="Trang sau"
          disabled={safePage >= totalPages}
          onClick={() => onPageChange(safePage + 1)}
        >
          <ChevronRight size={15} />
        </button>
        <button
          type="button"
          className="erp-page-btn"
          title="Trang cuối"
          disabled={safePage >= totalPages}
          onClick={() => onPageChange(totalPages)}
        >
          <ChevronsRight size={15} />
        </button>
      </div>
    </div>
  );
}

export default memo(Pagination);
