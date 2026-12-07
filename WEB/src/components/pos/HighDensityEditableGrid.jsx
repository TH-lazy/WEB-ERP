import { useCallback, useMemo, useRef } from 'react';
import { Plus, Trash2 } from 'lucide-react';
import { computeColumnSums, formatGridNumber } from '../../utils/tradingGridEngine';

/**
 * HighDensityEditableGrid (V13.0)
 * Lưới nhập liệu inline mật độ cao kiểu Excel:
 *  - Enter -> nhảy sang ô editable tiếp theo bên phải; ở ô cuối cùng tự tạo dòng mới
 *  - Shift+Enter -> nhảy lùi
 *  - ArrowUp / ArrowDown -> di chuyển trực tiếp giữa các dòng trên cùng một cột
 *  - Footer tổng cộng cố định dưới từng cột số liệu
 */
export default function HighDensityEditableGrid({
  gridId,
  title,
  badgeText,
  columns,
  rows,
  onChangeCell,
  onAddRow,
  onDeleteRow,
  emptyPlaceholder = 'Click vào đây để thêm dòng mới...',
  accentTone = 'sale', // 'sale' | 'buyback'
  minHeight = 200,
}) {
  const cellRefs = useRef(new Map());

  const editableCols = useMemo(
    () => columns.map((c, idx) => ({ ...c, colIndex: idx })).filter((c) => c.editable),
    [columns]
  );

  const sums = useMemo(() => computeColumnSums(rows, columns), [rows, columns]);

  const setCellRef = useCallback((rowIdx, colKey, el) => {
    const key = `${rowIdx}:${colKey}`;
    if (el) cellRefs.current.set(key, el);
    else cellRefs.current.delete(key);
  }, []);

  const focusCell = useCallback((rowIdx, colKey) => {
    const el = cellRefs.current.get(`${rowIdx}:${colKey}`);
    if (el && typeof el.focus === 'function') {
      el.focus();
      if (typeof el.select === 'function') el.select();
    }
  }, []);

  const handleKeyDown = useCallback(
    (e, rowIdx, colKey) => {
      const editPos = editableCols.findIndex((c) => c.key === colKey);
      if (editPos < 0) return;

      if (e.key === 'Enter') {
        e.preventDefault();
        if (e.shiftKey) {
          if (editPos > 0) {
            focusCell(rowIdx, editableCols[editPos - 1].key);
          } else if (rowIdx > 0) {
            focusCell(rowIdx - 1, editableCols[editableCols.length - 1].key);
          }
          return;
        }
        if (editPos < editableCols.length - 1) {
          focusCell(rowIdx, editableCols[editPos + 1].key);
        } else if (rowIdx < rows.length - 1) {
          focusCell(rowIdx + 1, editableCols[0].key);
        } else {
          onAddRow();
          setTimeout(() => focusCell(rows.length, editableCols[0].key), 30);
        }
        return;
      }

      if (e.key === 'ArrowDown') {
        e.preventDefault();
        if (rowIdx < rows.length - 1) focusCell(rowIdx + 1, colKey);
        return;
      }

      if (e.key === 'ArrowUp') {
        e.preventDefault();
        if (rowIdx > 0) focusCell(rowIdx - 1, colKey);
      }
    },
    [editableCols, rows.length, focusCell, onAddRow]
  );

  return (
    <section className={`tg-grid-panel tg-grid-panel--${accentTone}`} aria-label={title}>
      <div className="tg-grid-panel__header">
        <div className="tg-grid-panel__title">
          <span>{title}</span>
          {badgeText && <span className="tg-grid-panel__badge">{badgeText}</span>}
        </div>
        <button type="button" className="tg-btn-mini" onClick={onAddRow}>
          <Plus size={13} /> Thêm dòng
        </button>
      </div>

      <div className="tg-grid-scroll" style={{ minHeight }}>
        <table className="tg-table" id={gridId}>
          <thead>
            <tr>
              <th className="tg-col-idx">#</th>
              {columns.map((col) => (
                <th
                  key={col.key}
                  style={{ minWidth: col.width, textAlign: col.align || 'left' }}
                >
                  {col.label}
                </th>
              ))}
              <th className="tg-col-act" aria-label="Xóa dòng" />
            </tr>
          </thead>

          <tbody>
            {rows.map((row, rowIdx) => (
              <tr key={row.id}>
                <td className="tg-col-idx">{rowIdx + 1}</td>
                {columns.map((col) => {
                  const rawVal = row[col.key];
                  if (!col.editable) {
                    return (
                      <td
                        key={col.key}
                        className={`tg-cell-computed ${col.emphasis ? 'tg-cell-emphasis' : ''}`}
                        style={{ textAlign: col.align || 'right' }}
                      >
                        {formatGridNumber(rawVal, col.decimals ?? 0)}
                      </td>
                    );
                  }

                  const isNum = col.type === 'number';
                  return (
                    <td key={col.key} className="tg-cell-edit">
                      <input
                        ref={(el) => setCellRef(rowIdx, col.key, el)}
                        type={isNum ? 'number' : 'text'}
                        step={isNum ? col.step || 'any' : undefined}
                        className={`tg-cell-input ${isNum ? 'tg-cell-input--num' : ''}`}
                        value={rawVal ?? (isNum ? 0 : '')}
                        onChange={(e) => {
                          const nextVal = isNum ? (e.target.value === '' ? 0 : Number(e.target.value)) : e.target.value;
                          onChangeCell(row.id, col.key, nextVal);
                        }}
                        onKeyDown={(e) => handleKeyDown(e, rowIdx, col.key)}
                      />
                    </td>
                  );
                })}
                <td className="tg-col-act">
                  <button
                    type="button"
                    className="tg-row-del"
                    onClick={() => onDeleteRow(row.id)}
                    title="Xóa dòng"
                  >
                    <Trash2 size={13} />
                  </button>
                </td>
              </tr>
            ))}

            <tr className="tg-add-row-trigger" onClick={onAddRow}>
              <td colSpan={columns.length + 2}>{emptyPlaceholder}</td>
            </tr>
          </tbody>

          <tfoot>
            <tr>
              <td className="tg-col-idx">Σ</td>
              {columns.map((col) => (
                <td
                  key={col.key}
                  className={col.emphasis ? 'tg-foot-emphasis' : ''}
                  style={{ textAlign: col.align || 'right' }}
                >
                  {col.sum ? formatGridNumber(sums[col.key] || 0, col.decimals ?? 0) : ''}
                </td>
              ))}
              <td />
            </tr>
          </tfoot>
        </table>
      </div>
    </section>
  );
}
